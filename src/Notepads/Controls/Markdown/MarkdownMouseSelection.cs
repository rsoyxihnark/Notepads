namespace Notepads.Controls.Markdown
{
    using System;
    using Notepads.Utilities;
    using Windows.Devices.Input;
    using Windows.Foundation;
    using Windows.UI.Core;
    using Windows.UI.ViewManagement;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Controls.Primitives;
    using Windows.UI.Xaml.Input;
    using Windows.UI.Xaml.Media;

    public sealed class MarkdownMouseSelection : IDisposable
    {
        private const double MinDragDistance = 4;
        private const double MinScrollSpeed = 4;
        private const double MaxScrollSpeed = 60;
        private const double ScrollSpeedPerPixel = 0.4;
        private const double FrameEdgeWidth = 12;

        private static readonly CoreCursor TextCursor = new CoreCursor(CoreCursorType.IBeam, 0);
        private static readonly CoreCursor DefaultCursor = new CoreCursor(CoreCursorType.Arrow, 0);

        private readonly UIElement _view;
        private readonly ScrollViewer _scrollViewer;
        private readonly Canvas _canvas;
        private readonly MarkdownCaret _caret;
        private readonly MiddleClickScroller _middleClickScroller;
        private readonly PointerEventHandler _pressedHandler;
        private readonly PointerEventHandler _movedHandler;
        private readonly PointerEventHandler _releasedHandler;
        private readonly DispatcherTimer _scrollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        private readonly ulong _doubleClickTime = new UISettings().DoubleClickTime * 1000UL;

        private bool _isPressed;
        private bool _isDragging;
        private bool _isTextCursorShown;
        private Point _pressPoint;
        private Point _dragPoint;
        private ulong _pressTime;
        private int _clickCount;
        private int _rangeStart;
        private int _rangeEnd;

        public MarkdownMouseSelection(UIElement view, ScrollViewer scrollViewer, Canvas canvas, MarkdownCaret caret, MiddleClickScroller middleClickScroller)
        {
            _view = view;
            _scrollViewer = scrollViewer;
            _canvas = canvas;
            _caret = caret;
            _middleClickScroller = middleClickScroller;

            _pressedHandler = View_OnPointerPressed;
            _movedHandler = View_OnPointerMoved;
            _releasedHandler = View_OnPointerReleased;

            _view.AddHandler(UIElement.PointerPressedEvent, _pressedHandler, true);
            _view.AddHandler(UIElement.PointerMovedEvent, _movedHandler, true);
            _view.AddHandler(UIElement.PointerReleasedEvent, _releasedHandler, true);
            _view.PointerCaptureLost += View_OnPointerCaptureLost;
            _view.PointerExited += View_OnPointerExited;
            _view.RightTapped += View_OnRightTapped;
            _scrollTimer.Tick += ScrollTimer_OnTick;
        }

        public void Dispose()
        {
            StopSelecting();
            _view.RemoveHandler(UIElement.PointerPressedEvent, _pressedHandler);
            _view.RemoveHandler(UIElement.PointerMovedEvent, _movedHandler);
            _view.RemoveHandler(UIElement.PointerReleasedEvent, _releasedHandler);
            _view.PointerCaptureLost -= View_OnPointerCaptureLost;
            _view.PointerExited -= View_OnPointerExited;
            _view.RightTapped -= View_OnRightTapped;
            _scrollTimer.Tick -= ScrollTimer_OnTick;
        }

        private void View_OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            var pointerPoint = e.GetCurrentPoint(_canvas);

            if (e.Pointer.PointerDeviceType != PointerDeviceType.Mouse || !pointerPoint.Properties.IsLeftButtonPressed || IsOnControl(e.OriginalSource)) return;
            if (!_caret.TryGetPosition(pointerPoint.Position, out var position)) return;

            var isRepeatedClick = pointerPoint.Timestamp - _pressTime <= _doubleClickTime && GetDistance(pointerPoint.Position, _pressPoint) <= MinDragDistance;
            _clickCount = isRepeatedClick ? _clickCount + 1 : 1;
            _pressTime = pointerPoint.Timestamp;
            _pressPoint = pointerPoint.Position;
            _isPressed = true;
            _isDragging = false;

            if (!_caret.IsLinkAt(pointerPoint.Position)) _scrollViewer.Focus(FocusState.Pointer);

            if (_clickCount == 1 && Window.Current.CoreWindow.GetKeyState(Windows.System.VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down))
            {
                _caret.ExtendTo(position);
                _rangeStart = _caret.Anchor;
                _rangeEnd = _caret.Anchor;
                return;
            }

            _caret.GetRange(position, _clickCount, out _rangeStart, out _rangeEnd);
            _caret.Select(_rangeStart, _rangeEnd);
        }

        private void View_OnPointerMoved(object sender, PointerRoutedEventArgs e)
        {
            var pointerPoint = e.GetCurrentPoint(_canvas);

            if (!_isPressed)
            {
                UpdateCursor(e, pointerPoint.Position);
                return;
            }

            if (!pointerPoint.Properties.IsLeftButtonPressed)
            {
                StopSelecting();
                return;
            }

            _dragPoint = e.GetCurrentPoint(_scrollViewer).Position;

            if (!_isDragging)
            {
                if (GetDistance(pointerPoint.Position, _pressPoint) <= MinDragDistance) return;

                _isDragging = true;
                _view.CapturePointer(e.Pointer);
                _scrollViewer.Focus(FocusState.Pointer);
                _scrollTimer.Start();
            }

            ShowTextCursor(true);
            SelectToDragPoint();
        }

        private void View_OnPointerReleased(object sender, PointerRoutedEventArgs e)
        {
            if (!_isPressed) return;

            var wasDragging = _isDragging;
            StopSelecting();

            if (wasDragging)
            {
                _view.ReleasePointerCapture(e.Pointer);
                e.Handled = true;
            }
        }

        private void View_OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, _view)) StopSelecting();
        }

        private void View_OnPointerExited(object sender, PointerRoutedEventArgs e)
        {
            if (!_isDragging) ShowTextCursor(false);
        }

        private void View_OnRightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            if (e.PointerDeviceType == PointerDeviceType.Mouse || _caret.HasSelection) return;
            if (!_caret.TryGetPosition(e.GetPosition(_canvas), out var position)) return;

            _caret.GetRange(position, 2, out var start, out var end);
            _caret.Select(start, end);
        }

        private void StopSelecting()
        {
            _isPressed = false;
            _isDragging = false;
            _scrollTimer.Stop();
        }

        private void SelectToDragPoint()
        {
            var point = _scrollViewer.TransformToVisual(_canvas).TransformPoint(_dragPoint);

            if (!_caret.TryGetPosition(point, out var position)) return;

            _caret.GetRange(position, _clickCount, out var start, out var end);

            if (start >= _rangeStart)
            {
                _caret.Select(_rangeStart, Math.Max(end, _rangeEnd));
            }
            else
            {
                _caret.Select(_rangeEnd, start);
            }
        }

        private void ScrollTimer_OnTick(object sender, object e)
        {
            if (!_isDragging) return;

            var verticalSpeed = GetScrollSpeed(_dragPoint.Y, _scrollViewer.ActualHeight);
            var horizontalSpeed = _scrollViewer.ScrollableWidth > 0 ? GetScrollSpeed(_dragPoint.X, _scrollViewer.ActualWidth) : 0;

            if (verticalSpeed != 0 || horizontalSpeed != 0)
            {
                _scrollViewer.ChangeView(_scrollViewer.HorizontalOffset + horizontalSpeed, _scrollViewer.VerticalOffset + verticalSpeed, null, true);
            }

            ScrollFrame();
            SelectToDragPoint();
        }

        private void ScrollFrame()
        {
            var frame = _caret.GetFrame();

            if (frame == null || frame.ScrollableWidth <= 0) return;

            var position = _scrollViewer.TransformToVisual(frame).TransformPoint(_dragPoint).X;
            var speed = GetScrollSpeed(position - FrameEdgeWidth, frame.ActualWidth - (FrameEdgeWidth * 2));

            if (speed != 0) frame.ChangeView(frame.HorizontalOffset + speed, null, null, true);
        }

        private static double GetScrollSpeed(double position, double length)
        {
            var distance = position < 0 ? position : Math.Max(position - length, 0);
            if (distance == 0) return 0;
            return Math.Sign(distance) * Math.Max(MinScrollSpeed, Math.Min(Math.Abs(distance) * ScrollSpeedPerPixel, MaxScrollSpeed));
        }

        private void UpdateCursor(PointerRoutedEventArgs e, Point point)
        {
            if (_middleClickScroller.IsScrolling) return;

            var isOnText = (e.OriginalSource is RichTextBlock || e.OriginalSource is TextBlock) && !IsOnControl(e.OriginalSource);

            if (isOnText && _caret.IsLinkAt(point))
            {
                _isTextCursorShown = false;
                return;
            }

            ShowTextCursor(isOnText);
        }

        private void ShowTextCursor(bool isShown)
        {
            if (!isShown && !_isTextCursorShown) return;
            _isTextCursorShown = isShown;
            Window.Current.CoreWindow.PointerCursor = isShown ? TextCursor : DefaultCursor;
        }

        private bool IsOnControl(object source)
        {
            var element = source as DependencyObject;

            while (element != null && !ReferenceEquals(element, _view))
            {
                if (element is ScrollBar || element is ButtonBase) return true;
                element = VisualTreeHelper.GetParent(element);
            }

            return false;
        }

        private static double GetDistance(Point first, Point second)
        {
            return Math.Max(Math.Abs(first.X - second.X), Math.Abs(first.Y - second.Y));
        }
    }
}

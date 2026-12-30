namespace Notepads.Controls.DiffViewer
{
    using System;
    using Notepads.Utilities;
    using Windows.Devices.Input;
    using Windows.Foundation;
    using Windows.System;
    using Windows.UI.Core;
    using Windows.UI.ViewManagement;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Controls.Primitives;
    using Windows.UI.Xaml.Input;
    using Windows.UI.Xaml.Media;

    public sealed class DiffMouseSelection : IDisposable
    {
        private const double MinDragDistance = 4;
        private const double MinScrollSpeed = 4;
        private const double MaxScrollSpeed = 60;
        private const double ScrollSpeedPerPixel = 0.4;

        private static readonly CoreCursor TextCursor = new CoreCursor(CoreCursorType.IBeam, 0);
        private static readonly CoreCursor DefaultCursor = new CoreCursor(CoreCursorType.Arrow, 0);

        private readonly Control _view;
        private readonly ListView _rowsListView;
        private readonly ScrollViewer _scrollViewer;
        private readonly DiffTextSelection _selection;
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

        public DiffMouseSelection(Control view, ListView rowsListView, ScrollViewer scrollViewer, DiffTextSelection selection, MiddleClickScroller middleClickScroller)
        {
            _view = view;
            _rowsListView = rowsListView;
            _scrollViewer = scrollViewer;
            _selection = selection;
            _middleClickScroller = middleClickScroller;

            _pressedHandler = RowsListView_OnPointerPressed;
            _movedHandler = RowsListView_OnPointerMoved;
            _releasedHandler = RowsListView_OnPointerReleased;

            _rowsListView.AddHandler(UIElement.PointerPressedEvent, _pressedHandler, true);
            _rowsListView.AddHandler(UIElement.PointerMovedEvent, _movedHandler, true);
            _rowsListView.AddHandler(UIElement.PointerReleasedEvent, _releasedHandler, true);
            _rowsListView.PointerCaptureLost += RowsListView_OnPointerCaptureLost;
            _rowsListView.PointerExited += RowsListView_OnPointerExited;
            _rowsListView.RightTapped += RowsListView_OnRightTapped;
            _scrollTimer.Tick += ScrollTimer_OnTick;
        }

        public void Stop()
        {
            StopSelecting();
            ShowTextCursor(false);
        }

        public void Dispose()
        {
            Stop();
            _rowsListView.RemoveHandler(UIElement.PointerPressedEvent, _pressedHandler);
            _rowsListView.RemoveHandler(UIElement.PointerMovedEvent, _movedHandler);
            _rowsListView.RemoveHandler(UIElement.PointerReleasedEvent, _releasedHandler);
            _rowsListView.PointerCaptureLost -= RowsListView_OnPointerCaptureLost;
            _rowsListView.PointerExited -= RowsListView_OnPointerExited;
            _rowsListView.RightTapped -= RowsListView_OnRightTapped;
            _scrollTimer.Tick -= ScrollTimer_OnTick;
        }

        private void RowsListView_OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            var pointerPoint = e.GetCurrentPoint(_scrollViewer);
            var point = pointerPoint.Position;

            if (e.Pointer.PointerDeviceType != PointerDeviceType.Mouse || IsOnScrollBar(e.OriginalSource)) return;
            if (!TryGetSide(point, out var isLeft) || !TryGetPosition(point, isLeft, out var position)) return;

            if (pointerPoint.Properties.IsRightButtonPressed)
            {
                if (_selection.IsEmpty || _selection.IsLeft != isLeft) _selection.Begin(isLeft, position, 1);
                return;
            }

            if (!pointerPoint.Properties.IsLeftButtonPressed) return;

            var isRepeatedClick = pointerPoint.Timestamp - _pressTime <= _doubleClickTime && GetDistance(point, _pressPoint) <= MinDragDistance;
            _clickCount = isRepeatedClick ? _clickCount + 1 : 1;
            _pressTime = pointerPoint.Timestamp;
            _pressPoint = point;
            _isPressed = true;
            _isDragging = false;

            _view.Focus(FocusState.Pointer);

            var isShiftDown = Window.Current.CoreWindow.GetKeyState(VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down);

            if (isShiftDown && _clickCount == 1 && _selection.IsLeft == isLeft)
            {
                _selection.ExtendTo(position);
                return;
            }

            _selection.Begin(isLeft, position, _clickCount);
        }

        private void RowsListView_OnPointerMoved(object sender, PointerRoutedEventArgs e)
        {
            var pointerPoint = e.GetCurrentPoint(_scrollViewer);

            if (!_isPressed)
            {
                if (!_middleClickScroller.IsScrolling) ShowTextCursor(!IsOnScrollBar(e.OriginalSource) && TryGetSide(pointerPoint.Position, out _));
                return;
            }

            if (!pointerPoint.Properties.IsLeftButtonPressed)
            {
                StopSelecting();
                return;
            }

            _dragPoint = pointerPoint.Position;

            if (!_isDragging)
            {
                if (GetDistance(_dragPoint, _pressPoint) <= MinDragDistance) return;

                _isDragging = true;
                _rowsListView.CapturePointer(e.Pointer);
                _scrollTimer.Start();
            }

            ShowTextCursor(true);
            SelectToDragPoint();
        }

        private void RowsListView_OnPointerReleased(object sender, PointerRoutedEventArgs e)
        {
            if (!_isPressed) return;

            var wasDragging = _isDragging;
            StopSelecting();

            if (wasDragging)
            {
                _rowsListView.ReleasePointerCapture(e.Pointer);
                e.Handled = true;
            }
        }

        private void RowsListView_OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, _rowsListView)) StopSelecting();
        }

        private void RowsListView_OnPointerExited(object sender, PointerRoutedEventArgs e)
        {
            if (!_isDragging) ShowTextCursor(false);
        }

        private void RowsListView_OnRightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            var point = e.GetPosition(_scrollViewer);

            if (e.PointerDeviceType == PointerDeviceType.Mouse || !TryGetSide(point, out var isLeft)) return;
            if (!_selection.IsEmpty && _selection.IsLeft == isLeft) return;
            if (TryGetPosition(point, isLeft, out var position)) _selection.Begin(isLeft, position, 2);
        }

        private void StopSelecting()
        {
            _isPressed = false;
            _isDragging = false;
            _scrollTimer.Stop();
        }

        private void SelectToDragPoint()
        {
            if (TryGetPosition(_dragPoint, _selection.IsLeft, out var position)) _selection.ExtendTo(position);
        }

        private void ScrollTimer_OnTick(object sender, object e)
        {
            if (!_isDragging) return;

            var speed = GetScrollSpeed(_dragPoint.Y, _scrollViewer.ActualHeight);

            if (speed == 0) return;

            _scrollViewer.ChangeView(null, _scrollViewer.VerticalOffset + speed, null, true);
            SelectToDragPoint();
        }

        private bool TryGetSide(Point point, out bool isLeft)
        {
            isLeft = false;

            return TryFindRow(point, out _, out var rowView, out var rowPoint) &&
                   rowPoint.Y >= 0 &&
                   rowPoint.Y < rowView.ActualHeight &&
                   rowView.TryGetSide(rowPoint.X, out isLeft);
        }

        private bool TryGetPosition(Point point, bool isLeft, out DiffTextPosition position)
        {
            var isFound = TryFindRow(point, out var row, out var rowView, out var rowPoint);
            position = isFound ? new DiffTextPosition(row, rowView.GetOffset(isLeft, rowPoint)) : new DiffTextPosition(0, 0);
            return isFound;
        }

        private bool TryFindRow(Point point, out int row, out DiffRowView rowView, out Point rowPoint)
        {
            row = 0;
            rowView = null;
            rowPoint = point;

            if (!(_rowsListView.ItemsPanelRoot is ItemsStackPanel panel) || panel.FirstVisibleIndex < 0) return false;

            for (var i = panel.FirstVisibleIndex; i <= panel.LastVisibleIndex; i++)
            {
                if (!((_rowsListView.ContainerFromIndex(i) as SelectorItem)?.ContentTemplateRoot is DiffRowView visibleRowView)) continue;

                row = i;
                rowView = visibleRowView;
                rowPoint = _scrollViewer.TransformToVisual(visibleRowView).TransformPoint(point);

                if (rowPoint.Y < visibleRowView.ActualHeight) break;
            }

            return rowView != null;
        }

        private void ShowTextCursor(bool isShown)
        {
            if (!isShown && !_isTextCursorShown) return;
            _isTextCursorShown = isShown;
            Window.Current.CoreWindow.PointerCursor = isShown ? TextCursor : DefaultCursor;
        }

        private static double GetScrollSpeed(double position, double length)
        {
            var distance = position < 0 ? position : Math.Max(position - length, 0);
            if (distance == 0) return 0;
            return Math.Sign(distance) * Math.Max(MinScrollSpeed, Math.Min(Math.Abs(distance) * ScrollSpeedPerPixel, MaxScrollSpeed));
        }

        private static bool IsOnScrollBar(object source)
        {
            var element = source as DependencyObject;

            while (element != null && !(element is ListView))
            {
                if (element is ScrollBar) return true;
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

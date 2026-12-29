namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;
    using Notepads.Services;
    using Windows.ApplicationModel.DataTransfer;
    using Windows.Foundation;
    using Windows.System;
    using Windows.UI;
    using Windows.UI.Core;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Media;
    using Windows.UI.Xaml.Shapes;

    public sealed class MarkdownCaret : IDisposable
    {
        private const double CaretWidth = 2;
        private const double SpaceAroundCaret = 24;
        private const byte SelectionOpacity = 0x66;

        private readonly ScrollViewer _scrollViewer;
        private readonly MarkdownTextBlock _markdownTextBlock;
        private readonly Canvas _canvas;
        private readonly Rectangle _caret = new Rectangle { Width = CaretWidth, Visibility = Visibility.Collapsed };
        private readonly Windows.UI.Xaml.Shapes.Path _selection = new Windows.UI.Xaml.Shapes.Path();
        private readonly DispatcherTimer _blinkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(530) };
        private readonly List<ScrollViewer> _frames = new List<ScrollViewer>();

        private MarkdownTextMap _map;
        private int _position;
        private int _anchor;
        private bool _isAtLineEnd;
        private double? _verticalMoveX;
        private bool _hasFocus;
        private RichTextBlock _mousePressedHost;
        private RichTextBlock _mouseSelectionHost;

        public MarkdownCaret(ScrollViewer scrollViewer, MarkdownTextBlock markdownTextBlock, Canvas canvas)
        {
            _scrollViewer = scrollViewer;
            _markdownTextBlock = markdownTextBlock;
            _canvas = canvas;

            _canvas.Children.Add(_selection);
            _canvas.Children.Add(_caret);

            _blinkTimer.Tick += BlinkTimer_OnTick;
            _scrollViewer.ViewChanged += ScrollViewer_OnViewChanged;
            _markdownTextBlock.MarkdownRendered += MarkdownTextBlock_OnMarkdownRendered;
            _markdownTextBlock.SizeChanged += MarkdownTextBlock_OnSizeChanged;
        }

        public void Dispose()
        {
            _blinkTimer.Stop();
            _blinkTimer.Tick -= BlinkTimer_OnTick;
            _scrollViewer.ViewChanged -= ScrollViewer_OnViewChanged;
            _markdownTextBlock.MarkdownRendered -= MarkdownTextBlock_OnMarkdownRendered;
            _markdownTextBlock.SizeChanged -= MarkdownTextBlock_OnSizeChanged;
            ForgetMap();
        }

        public void ShowFocus(bool hasFocus)
        {
            _hasFocus = hasFocus;
            Draw();
        }

        public bool HandleKey(VirtualKey key, bool isControlDown, bool isShiftDown)
        {
            if (!EnsureMap()) return false;

            switch (key)
            {
                case VirtualKey.Left:
                    MoveLeft(isControlDown, isShiftDown);
                    return true;
                case VirtualKey.Right:
                    MoveRight(isControlDown, isShiftDown);
                    return true;
                case VirtualKey.Up when !isControlDown:
                    MoveVertically(isDown: false, distance: 0, isShiftDown);
                    return true;
                case VirtualKey.Down when !isControlDown:
                    MoveVertically(isDown: true, distance: 0, isShiftDown);
                    return true;
                case VirtualKey.PageUp when !isControlDown:
                    MoveVertically(isDown: false, _scrollViewer.ViewportHeight * 0.9, isShiftDown);
                    return true;
                case VirtualKey.PageDown when !isControlDown:
                    MoveVertically(isDown: true, _scrollViewer.ViewportHeight * 0.9, isShiftDown);
                    return true;
                case VirtualKey.Home:
                    MoveTo(isControlDown ? CaretNavigator.GetFirstPosition(_map) : CaretNavigator.GetLineStart(_map, _position, _isAtLineEnd), isShiftDown);
                    return true;
                case VirtualKey.End:
                    MoveTo(isControlDown ? CaretNavigator.GetLastPosition(_map) : CaretNavigator.GetLineEnd(_map, _position, _isAtLineEnd), isShiftDown, isAtLineEnd: true);
                    return true;
                case VirtualKey.A when isControlDown && !isShiftDown:
                    SelectAll();
                    return true;
                case VirtualKey.C when isControlDown && !isShiftDown:
                    return Copy();
                case VirtualKey.Escape when _anchor != _position:
                    ClearMouseSelection();
                    _anchor = _position;
                    Draw();
                    return true;
                default:
                    return false;
            }
        }

        public void OnMousePressed(RichTextBlock host)
        {
            if (_mouseSelectionHost != host) ClearMouseSelection();
            _mousePressedHost = host;
            _mouseSelectionHost = null;
            _anchor = _position;
            Draw();
        }

        public void OnMouseReleased(Point point)
        {
            if (!EnsureMap()) return;

            _map.ForgetOffsets();
            _verticalMoveX = null;

            if (TryGetMouseSelection(_mousePressedHost, out var start, out var end))
            {
                _anchor = start;
                _position = end;
                _isAtLineEnd = true;
                _mouseSelectionHost = _mousePressedHost;
            }
            else
            {
                _position = _map.GetPosition(point);
                _anchor = _position;
                _isAtLineEnd = false;
            }

            Draw();
        }

        private bool TryGetMouseSelection(RichTextBlock host, out int start, out int end)
        {
            start = -1;
            end = -1;

            if (host?.SelectionStart == null || host.SelectionEnd == null || host.SelectionStart.Offset == host.SelectionEnd.Offset) return false;

            start = _map.GetPosition(host, host.SelectionStart);
            end = _map.GetPosition(host, host.SelectionEnd);
            return start >= 0 && end >= 0 && start != end;
        }

        private void MoveLeft(bool isByWord, bool isSelecting)
        {
            if (!isSelecting && !isByWord && _anchor != _position)
            {
                MoveTo(Math.Min(_anchor, _position), false);
                return;
            }

            MoveTo(isByWord ? CaretNavigator.GetPreviousWord(_map, _position) : CaretNavigator.GetPreviousPosition(_map, _position), isSelecting);
        }

        private void MoveRight(bool isByWord, bool isSelecting)
        {
            if (!isSelecting && !isByWord && _anchor != _position)
            {
                MoveTo(Math.Max(_anchor, _position), false, isAtLineEnd: true);
                return;
            }

            MoveTo(isByWord ? CaretNavigator.GetNextWord(_map, _position) : CaretNavigator.GetNextPosition(_map, _position), isSelecting);
        }

        private void MoveVertically(bool isDown, double distance, bool isSelecting)
        {
            var x = _verticalMoveX ?? _map.GetCaretRect(_position, _isAtLineEnd).X;
            var position = isDown
                ? CaretNavigator.GetPositionBelow(_map, _position, _isAtLineEnd, x, distance)
                : CaretNavigator.GetPositionAbove(_map, _position, _isAtLineEnd, x, distance);

            MoveTo(position, isSelecting, position == _position && _isAtLineEnd);
            _verticalMoveX = x;
        }

        private void MoveTo(int position, bool isSelecting, bool isAtLineEnd = false)
        {
            ClearMouseSelection();
            _position = position;
            _isAtLineEnd = isAtLineEnd;
            _verticalMoveX = null;
            if (!isSelecting) _anchor = position;
            Draw();
            ScrollToCaret();
        }

        private void SelectAll()
        {
            ClearMouseSelection();
            _anchor = CaretNavigator.GetFirstPosition(_map);
            _position = CaretNavigator.GetLastPosition(_map);
            _isAtLineEnd = true;
            _verticalMoveX = null;
            Draw();
        }

        private bool Copy()
        {
            if (_mouseSelectionHost != null || _anchor == _position) return false;

            try
            {
                var start = Math.Min(_anchor, _position);
                var text = _map.Text.Substring(start, Math.Abs(_anchor - _position)).Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                var dataPackage = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
                dataPackage.SetText(text);
                Clipboard.SetContent(dataPackage);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(MarkdownCaret)}] Failed to copy text: {ex.Message}");
            }

            return true;
        }

        private void ClearMouseSelection()
        {
            if (_mouseSelectionHost == null) return;
            _mouseSelectionHost.Select(_mouseSelectionHost.ContentStart, _mouseSelectionHost.ContentStart);
            _mouseSelectionHost = null;
        }

        private bool EnsureMap()
        {
            if (_map == null)
            {
                _map = new MarkdownTextMap(_markdownTextBlock.RenderedContent, _canvas);

                foreach (var frame in _map.Frames)
                {
                    frame.ViewChanged += Frame_OnViewChanged;
                    _frames.Add(frame);
                }

                _position = CaretNavigator.GetNearestPosition(_map, _position);
                _anchor = CaretNavigator.GetNearestPosition(_map, _anchor);
            }

            return _map.SegmentCount > 0;
        }

        private void ForgetMap()
        {
            foreach (var frame in _frames)
            {
                frame.ViewChanged -= Frame_OnViewChanged;
            }

            _frames.Clear();
            _map = null;
        }

        private void Draw()
        {
            if (!_hasFocus || _canvas.ActualHeight <= 0 || !EnsureMap())
            {
                _blinkTimer.Stop();
                _caret.Visibility = Visibility.Collapsed;
                if (_map == null || _map.SegmentCount == 0) _selection.Data = null;
                return;
            }

            _map.ForgetOffsets();
            DrawSelection();
            DrawCaret();
        }

        private void DrawCaret()
        {
            var rect = _map.GetCaretRect(_position, _isAtLineEnd);
            var frame = _map.GetFrame(_position);

            if (rect.Height <= 0 || (frame != null && Clip(rect, _map.GetBounds(frame)) == null))
            {
                _caret.Visibility = Visibility.Collapsed;
                return;
            }

            _caret.Fill = _markdownTextBlock.Foreground;
            _caret.Height = rect.Height;
            _caret.Opacity = 1;
            _caret.Visibility = Visibility.Visible;
            Canvas.SetLeft(_caret, rect.X);
            Canvas.SetTop(_caret, rect.Y);

            _blinkTimer.Stop();
            _blinkTimer.Start();
        }

        private void DrawSelection()
        {
            if (_mouseSelectionHost != null || _anchor == _position)
            {
                _selection.Data = null;
                return;
            }

            var top = _scrollViewer.VerticalOffset - _scrollViewer.ViewportHeight;
            var bottom = _scrollViewer.VerticalOffset + (_scrollViewer.ViewportHeight * 2);
            var geometry = new GeometryGroup();

            foreach (var rect in CaretNavigator.GetSelectionRects(_map, Math.Min(_anchor, _position), Math.Max(_anchor, _position), top, bottom))
            {
                geometry.Children.Add(new RectangleGeometry { Rect = rect });
            }

            var accentColor = ThemeSettingsService.AppAccentColor;
            _selection.Fill = new SolidColorBrush(Color.FromArgb(SelectionOpacity, accentColor.R, accentColor.G, accentColor.B));
            _selection.Data = geometry;
        }

        private static Rect? Clip(Rect rect, Rect bounds)
        {
            var isInside = rect.X >= bounds.X && rect.X <= bounds.X + bounds.Width &&
                           rect.Y + rect.Height >= bounds.Y && rect.Y <= bounds.Y + bounds.Height;
            return isInside ? rect : (Rect?)null;
        }

        private void ScrollToCaret()
        {
            var rect = _map.GetCaretRect(_position, _isAtLineEnd);
            if (rect.Height <= 0) return;

            var frame = _map.GetFrame(_position);

            if (frame != null && frame.ScrollableWidth > 0)
            {
                var offset = GetOffsetToShow(rect.X - _map.GetBounds(frame).X, 0, 0, frame.ViewportWidth, frame.HorizontalOffset);
                if (offset.HasValue) frame.ChangeView(offset, null, null, true);
            }

            var verticalOffset = GetOffsetToShow(rect.Y - _scrollViewer.VerticalOffset, rect.Height, 0, _scrollViewer.ViewportHeight, _scrollViewer.VerticalOffset);
            var horizontalOffset = frame == null && _scrollViewer.ScrollableWidth > 0
                ? GetOffsetToShow(rect.X - _scrollViewer.HorizontalOffset, 0, 0, _scrollViewer.ViewportWidth, _scrollViewer.HorizontalOffset)
                : null;

            if (verticalOffset.HasValue || horizontalOffset.HasValue)
            {
                _scrollViewer.ChangeView(horizontalOffset, verticalOffset, null, true);
            }
        }

        private static double? GetOffsetToShow(double start, double length, double visibleStart, double visibleEnd, double currentOffset)
        {
            if (start < visibleStart + SpaceAroundCaret && currentOffset > 0)
            {
                return Math.Max(currentOffset + start - visibleStart - SpaceAroundCaret, 0);
            }

            if (start + length > visibleEnd - SpaceAroundCaret)
            {
                return currentOffset + start + length - visibleEnd + SpaceAroundCaret;
            }

            return null;
        }

        private void BlinkTimer_OnTick(object sender, object e)
        {
            _caret.Opacity = _caret.Opacity > 0 ? 0 : 1;
        }

        private void ScrollViewer_OnViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (_map != null && _hasFocus && _anchor != _position && _mouseSelectionHost == null) Draw();
        }

        private void Frame_OnViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (_hasFocus) Draw();
        }

        private void MarkdownTextBlock_OnMarkdownRendered(object sender, MarkdownRenderedEventArgs e)
        {
            _mousePressedHost = null;
            _mouseSelectionHost = null;
            ForgetMap();
            _ = _canvas.Dispatcher.RunAsync(CoreDispatcherPriority.Low, Draw);
        }

        private void MarkdownTextBlock_OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ForgetMap();
            Draw();
        }
    }
}

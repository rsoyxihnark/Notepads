namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using Notepads.Controls.FindAndReplace;
    using Notepads.Extensions;
    using Notepads.Services;
    using Windows.ApplicationModel.DataTransfer;
    using Windows.Foundation;
    using Windows.Graphics.Display;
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
        private const double LinkDistance = 24;
        private const byte SelectionOpacity = 0x66;

        private readonly ScrollViewer _scrollViewer;
        private readonly MarkdownTextBlock _markdownTextBlock;
        private readonly Canvas _canvas;
        private readonly Rectangle _caret = new Rectangle { Width = CaretWidth, Visibility = Visibility.Collapsed };
        private readonly Canvas _selection = new Canvas();
        private readonly SolidColorBrush _selectionBrush = new SolidColorBrush();
        private readonly DispatcherTimer _blinkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(530) };
        private readonly List<ScrollViewer> _frames = new List<ScrollViewer>();

        private MarkdownTextMap _map;
        private int _position;
        private int _anchor;
        private bool _isAtLineEnd;
        private double? _verticalMoveX;
        private bool _hasFocus;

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
                case VirtualKey.Up when isControlDown && isShiftDown:
                    MoveTo(CaretNavigator.GetPreviousBlock(_map, _position), isSelecting: true);
                    return true;
                case VirtualKey.Down when isControlDown && isShiftDown:
                    MoveTo(CaretNavigator.GetNextBlock(_map, _position), isSelecting: true);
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
                    _anchor = _position;
                    Draw();
                    return true;
                default:
                    return false;
            }
        }

        public string GetSearchString()
        {
            if (!EnsureMap()) return string.Empty;

            var text = _map.Text;
            var start = Math.Min(_anchor, _position);
            var end = Math.Max(_anchor, _position);
            var searchString = end > start ? text.Substring(start, end - start).Trim() : string.Empty;

            if (searchString.IndexOf('\n') >= 0 || searchString.IndexOf('\r') >= 0) return string.Empty;

            if (string.IsNullOrEmpty(searchString) && start < text.Length)
            {
                var startIndex = start;
                var endIndex = start;

                for (; startIndex >= 0; startIndex--)
                {
                    if (!char.IsLetterOrDigit(text[startIndex])) break;
                }

                for (; endIndex < text.Length; endIndex++)
                {
                    if (!char.IsLetterOrDigit(text[endIndex])) break;
                }

                if (startIndex != endIndex) return text.Substring(startIndex + 1, endIndex - startIndex - 1);
            }

            return searchString;
        }

        public bool TryFindAndSelect(SearchContext searchContext, SearchDirection direction, out bool regexError)
        {
            regexError = false;

            if (searchContext == null || string.IsNullOrEmpty(searchContext.SearchText) || !EnsureMap()) return false;

            var text = _map.Text;
            if (string.IsNullOrEmpty(text)) return false;

            var index = -1;
            var length = 0;

            if (searchContext.UseRegex)
            {
                try
                {
                    var options = RegexOptions.Multiline | (searchContext.MatchCase ? RegexOptions.None : RegexOptions.IgnoreCase);
                    Match match;

                    if (direction == SearchDirection.Next)
                    {
                        var regex = new Regex(searchContext.SearchText, options);
                        match = regex.Match(text, Math.Max(_anchor, _position));
                        if (!match.Success) match = regex.Match(text, 0);
                    }
                    else
                    {
                        var regex = new Regex(searchContext.SearchText, options | RegexOptions.RightToLeft);
                        match = regex.Match(text, Math.Min(_anchor, _position));
                        if (!match.Success) match = regex.Match(text, text.Length);
                    }

                    if (match.Success)
                    {
                        index = match.Index;
                        length = match.Length;
                    }
                }
                catch (Exception)
                {
                    regexError = true;
                    return false;
                }
            }
            else
            {
                var comparison = searchContext.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

                if (direction == SearchDirection.Next)
                {
                    var start = Math.Min(Math.Max(_anchor, _position), text.Length);
                    index = searchContext.MatchWholeWord
                        ? text.IndexOfWholeWord(searchContext.SearchText, start, comparison)
                        : text.IndexOf(searchContext.SearchText, start, comparison);

                    if (index == -1)
                    {
                        index = searchContext.MatchWholeWord
                            ? text.IndexOfWholeWord(searchContext.SearchText, 0, comparison)
                            : text.IndexOf(searchContext.SearchText, 0, comparison);
                    }
                }
                else
                {
                    var start = Math.Min(_anchor, _position) - 1;
                    if (start < 0 || start >= text.Length) start = text.Length - 1;

                    index = searchContext.MatchWholeWord
                        ? text.LastIndexOfWholeWord(searchContext.SearchText, start, comparison)
                        : text.LastIndexOf(searchContext.SearchText, start, comparison);

                    if (index == -1)
                    {
                        index = searchContext.MatchWholeWord
                            ? text.LastIndexOfWholeWord(searchContext.SearchText, text.Length - 1, comparison)
                            : text.LastIndexOf(searchContext.SearchText, text.Length - 1, comparison);
                    }
                }

                length = searchContext.SearchText.Length;
            }

            if (index == -1)
            {
                var end = Math.Max(_anchor, _position);
                Select(end, end);
                return false;
            }

            Select(index, index + length);
            ScrollToCaret();
            return true;
        }

        public bool HasSelection => _anchor != _position;

        public int Anchor => _anchor;

        public bool TryGetPosition(Point point, out int position)
        {
            position = 0;

            if (_canvas.ActualHeight <= 0 || !EnsureMap()) return false;

            position = _map.GetPosition(point);
            return true;
        }

        public bool IsLinkAt(Point point)
        {
            if (!TryGetPosition(point, out var position) || !_map.IsLink(position)) return false;

            var rect = _map.GetCaretRect(position, true);
            return Math.Abs(rect.X - point.X) <= LinkDistance && point.Y >= rect.Y && point.Y <= rect.Y + rect.Height;
        }

        public ScrollViewer GetFrame()
        {
            return _map?.GetFrame(_position);
        }

        public void GetRange(int position, int clickCount, out int start, out int end)
        {
            start = position;
            end = position;

            if (!EnsureMap()) return;

            if (clickCount == 2)
            {
                CaretNavigator.GetWordRange(_map, position, out start, out end);
            }
            else if (clickCount > 2)
            {
                CaretNavigator.GetParagraphRange(_map, position, out start, out end);
            }
        }

        public void ExtendTo(int position)
        {
            Select(_anchor, position);
        }

        public void Select(int anchor, int position)
        {
            _anchor = anchor;
            _position = position;
            _isAtLineEnd = position > anchor;
            _verticalMoveX = null;
            Draw();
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
            _position = position;
            _isAtLineEnd = isAtLineEnd;
            _verticalMoveX = null;
            if (!isSelecting) _anchor = position;
            Draw();
            ScrollToCaret();
        }

        public void SelectAll()
        {
            if (!EnsureMap()) return;

            _anchor = CaretNavigator.GetFirstPosition(_map);
            _position = CaretNavigator.GetLastPosition(_map);
            _isAtLineEnd = true;
            _verticalMoveX = null;
            Draw();
        }

        public bool Copy()
        {
            if (!HasSelection || !EnsureMap()) return false;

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
            if (_canvas.ActualHeight <= 0 || (!_hasFocus && !HasSelection) || !EnsureMap())
            {
                HideCaret();
                HideSelection();
                return;
            }

            DrawSelection();

            if (_hasFocus)
            {
                DrawCaret();
            }
            else
            {
                HideCaret();
            }
        }

        private void HideCaret()
        {
            _blinkTimer.Stop();
            _caret.Visibility = Visibility.Collapsed;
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
            if (!HasSelection)
            {
                HideSelection();
                return;
            }

            var top = _scrollViewer.VerticalOffset - _scrollViewer.ViewportHeight;
            var bottom = _scrollViewer.VerticalOffset + (_scrollViewer.ViewportHeight * 2);
            var rects = CaretNavigator.GetSelectionRects(_map, Math.Min(_anchor, _position), Math.Max(_anchor, _position), top, bottom);
            var scale = DisplayInformation.GetForCurrentView().RawPixelsPerViewPixel;
            var accentColor = ThemeSettingsService.AppAccentColor;
            _selectionBrush.Color = Color.FromArgb(SelectionOpacity, accentColor.R, accentColor.G, accentColor.B);

            while (_selection.Children.Count > rects.Count) _selection.Children.RemoveAt(_selection.Children.Count - 1);
            while (_selection.Children.Count < rects.Count) _selection.Children.Add(new Rectangle { Fill = _selectionBrush });

            for (var i = 0; i < rects.Count; i++)
            {
                var rectangle = (Rectangle)_selection.Children[i];
                var left = RoundToPixel(rects[i].X, scale);
                var rectTop = RoundToPixel(rects[i].Y, scale);
                rectangle.Width = RoundToPixel(rects[i].X + rects[i].Width, scale) - left;
                rectangle.Height = RoundToPixel(rects[i].Y + rects[i].Height, scale) - rectTop;
                Canvas.SetLeft(rectangle, left);
                Canvas.SetTop(rectangle, rectTop);
            }
        }

        private static double RoundToPixel(double value, double scale)
        {
            return Math.Round(value * scale) / scale;
        }

        private void HideSelection()
        {
            _selection.Children.Clear();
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
            if (_map != null && HasSelection) Draw();
        }

        private void Frame_OnViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            _map?.ForgetOffsets();
            Draw();
        }

        private void MarkdownTextBlock_OnMarkdownRendered(object sender, MarkdownRenderedEventArgs e)
        {
            ForgetMap();
            _ = _canvas.Dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
            {
                ForgetMap();
                Draw();
            });
        }

        private void MarkdownTextBlock_OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ForgetMap();
            Draw();
        }
    }
}

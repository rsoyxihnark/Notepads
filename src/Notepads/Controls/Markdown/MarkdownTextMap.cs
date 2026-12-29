namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Windows.Foundation;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Documents;

    public sealed class MarkdownTextMap : ICaretLayout
    {
        private readonly UIElement _origin;
        private readonly StringBuilder _text = new StringBuilder();
        private readonly List<Segment> _segments = new List<Segment>();
        private readonly List<int> _blockStarts = new List<int>();
        private readonly List<Host> _hosts = new List<Host>();
        private readonly Dictionary<FrameworkElement, Host> _hostsByElement = new Dictionary<FrameworkElement, Host>();
        private readonly Dictionary<FrameworkElement, Point> _hostOffsets = new Dictionary<FrameworkElement, Point>();

        private bool _isBlockStartPending;
        private bool _isInStartedBlock;

        public MarkdownTextMap(UIElement content, UIElement origin)
        {
            _origin = origin;
            AddElement(content, null, isInline: false);
            Text = _text.ToString();
        }

        public string Text { get; }

        public IReadOnlyList<int> BlockStarts => _blockStarts;

        public int SegmentCount => _segments.Count;

        public IEnumerable<ScrollViewer> Frames => _segments.Select(segment => segment.Frame).Where(frame => frame != null).Distinct();

        public int GetSegmentStart(int segment)
        {
            return _segments[segment].Start;
        }

        public int GetSegmentEnd(int segment)
        {
            return _segments[segment].Start + _segments[segment].Length;
        }

        public ScrollViewer GetFrame(int position)
        {
            return _segments.Count == 0 ? null : _segments[CaretNavigator.FindSegment(this, position)].Frame;
        }

        public Rect GetCaretRect(int position, bool isAtLineEnd)
        {
            if (_segments.Count == 0) return new Rect(0, 0, 0, 0);

            var index = CaretNavigator.FindSegment(this, position);
            var segment = _segments[index];

            if (!isAtLineEnd && position == segment.Start + segment.Length && index + 1 < _segments.Count && _segments[index + 1].Start == position)
            {
                segment = _segments[index + 1];
            }

            var isAtSegmentEnd = position == segment.Start + segment.Length;
            var isAtSegmentStart = position == segment.Start;
            var direction = (isAtLineEnd && !isAtSegmentStart) || isAtSegmentEnd ? LogicalDirection.Backward : LogicalDirection.Forward;
            var pointer = segment.Run.ContentStart.GetPositionAtOffset(position - segment.Start, direction);

            if (pointer == null) return new Rect(0, 0, 0, 0);

            var rect = pointer.GetCharacterRect(direction);
            var offset = GetHostOffset(segment.Host);
            return new Rect(rect.X + offset.X, rect.Y + offset.Y, Math.Max(rect.Width, 0), Math.Max(rect.Height, 0));
        }

        public void ForgetOffsets()
        {
            _hostOffsets.Clear();
        }

        public Rect GetBounds(FrameworkElement element)
        {
            var offset = GetHostOffset(element);
            return new Rect(offset.X, offset.Y, element.ActualWidth, element.ActualHeight);
        }

        public int GetPosition(Point point)
        {
            Host nearestHost = null;
            var nearestDistance = double.MaxValue;

            foreach (var host in _hosts)
            {
                var bounds = GetVisibleBounds(host);
                var horizontalDistance = Math.Max(Math.Max(bounds.X - point.X, point.X - bounds.X - bounds.Width), 0);
                var verticalDistance = Math.Max(Math.Max(bounds.Y - point.Y, point.Y - bounds.Y - bounds.Height), 0);
                var distance = (verticalDistance * 1000) + horizontalDistance;

                if (distance > nearestDistance) continue;

                nearestHost = host;
                nearestDistance = distance;
            }

            return nearestHost == null ? 0 : GetPositionInHost(nearestHost, point);
        }

        public bool IsLink(int position)
        {
            return _segments.Count > 0 && _segments[CaretNavigator.FindSegment(this, position)].IsLink;
        }

        private Rect GetVisibleBounds(Host host)
        {
            var bounds = GetBounds(host.Element);
            if (host.Frame == null) return bounds;

            var frameBounds = GetBounds(host.Frame);
            bounds.Intersect(frameBounds);
            return bounds.IsEmpty ? frameBounds : bounds;
        }

        private int GetPositionInHost(Host host, Point point)
        {
            var first = _segments[host.FirstSegment];
            var last = _segments[host.LastSegment];

            if (host.Element is RichTextBlock richTextBlock)
            {
                var offset = GetHostOffset(host.Element);
                var pointer = richTextBlock.GetPositionFromPoint(new Point(point.X - offset.X, point.Y - offset.Y));
                return pointer == null ? first.Start : GetPosition(host, pointer);
            }

            var nearest = first.Start;
            var nearestDistance = double.MaxValue;

            for (var position = first.Start; position <= last.Start + last.Length; position++)
            {
                var rect = GetCaretRect(position, true);
                var verticalDistance = Math.Max(Math.Max(rect.Y - point.Y, point.Y - rect.Y - rect.Height), 0);
                var distance = (verticalDistance * 1000) + Math.Abs(rect.X - point.X);

                if (distance >= nearestDistance) continue;

                nearest = position;
                nearestDistance = distance;
            }

            return nearest;
        }

        private int GetPosition(Host host, TextPointer pointer)
        {
            var nearest = _segments[host.FirstSegment].Start;

            for (var i = host.FirstSegment; i <= host.LastSegment; i++)
            {
                var segment = _segments[i];

                if (segment.Host != host.Element) continue;

                var start = segment.Run.ContentStart.Offset;

                if (pointer.Offset < start && i > host.FirstSegment) break;

                nearest = segment.Start + Math.Max(0, Math.Min(pointer.Offset - start, segment.Length));

                if (pointer.Offset <= start + segment.Length) break;
            }

            return nearest;
        }

        private Point GetHostOffset(FrameworkElement host)
        {
            if (_hostOffsets.TryGetValue(host, out var offset)) return offset;

            try
            {
                offset = host.TransformToVisual(_origin).TransformPoint(new Point(0, 0));
            }
            catch (ArgumentException)
            {
                offset = new Point(0, 0);
            }

            _hostOffsets[host] = offset;
            return offset;
        }

        private void AddElement(UIElement element, ScrollViewer frame, bool isInline)
        {
            switch (element)
            {
                case RichTextBlock richTextBlock:
                    foreach (var paragraph in richTextBlock.Blocks.OfType<Paragraph>())
                    {
                        if (!isInline) StartBlock();
                        AddInlines(paragraph.Inlines, richTextBlock, frame, isLink: false);
                        if (!isInline) AddLineBreak();
                    }
                    break;
                case TextBlock textBlock:
                    _ = textBlock.ContentStart;
                    AddInlines(textBlock.Inlines, textBlock, frame, isLink: false);
                    break;
                case StackPanel stackPanel:
                    foreach (var child in stackPanel.Children)
                    {
                        AddElement(child, frame, isInline: false);
                        AddLineBreak();
                    }
                    break;
                case Panel panel:
                    AddRows(panel, frame);
                    break;
                case Border border:
                    AddElement(border.Child, frame, isInline);
                    break;
                case ScrollViewer scrollViewer:
                    AddElement(scrollViewer.Content as UIElement, scrollViewer, isInline);
                    break;
            }
        }

        private void AddRows(Panel panel, ScrollViewer frame)
        {
            var isList = panel is Grid;
            var separator = isList ? " " : "\t";
            var rows = panel.Children
                .OfType<FrameworkElement>()
                .Where(child => child is RichTextBlock || child is TextBlock || child is Panel)
                .GroupBy(Grid.GetRow)
                .OrderBy(row => row.Key);

            if (!isList) StartBlock();

            foreach (var row in rows)
            {
                var isFirst = true;

                if (isList) StartBlock();

                foreach (var cell in row.OrderBy(Grid.GetColumn))
                {
                    if (!isFirst) _text.Append(separator);
                    _isInStartedBlock = isList && !isFirst;
                    AddElement(cell, frame, isInline: true);
                    isFirst = false;
                }

                _isInStartedBlock = false;

                AddLineBreak();
            }
        }

        private void AddInlines(IEnumerable<Inline> inlines, FrameworkElement host, ScrollViewer frame, bool isLink)
        {
            foreach (var inline in inlines)
            {
                switch (inline)
                {
                    case Run run when !string.IsNullOrEmpty(run.Text):
                        AddSegment(new Segment { Start = _text.Length, Length = run.Text.Length, Run = run, Host = host, Frame = frame, IsLink = isLink });
                        _text.Append(run.Text);
                        break;
                    case Span span:
                        AddInlines(span.Inlines, host, frame, isLink || span is Hyperlink);
                        break;
                    case LineBreak _:
                        _text.Append('\n');
                        break;
                    case InlineUIContainer container:
                        AddElement(container.Child, frame, isInline: true);
                        break;
                }
            }
        }

        private void StartBlock()
        {
            if (!_isInStartedBlock) _isBlockStartPending = true;
            _isInStartedBlock = false;
        }

        private void AddSegment(Segment segment)
        {
            if (_isBlockStartPending)
            {
                _blockStarts.Add(segment.Start);
                _isBlockStartPending = false;
            }

            if (!_hostsByElement.TryGetValue(segment.Host, out var host))
            {
                host = new Host { Element = segment.Host, Frame = segment.Frame, FirstSegment = _segments.Count };
                _hostsByElement[segment.Host] = host;
                _hosts.Add(host);
            }

            host.LastSegment = _segments.Count;
            _segments.Add(segment);
        }

        private void AddLineBreak()
        {
            if (_text.Length > 0 && _text[_text.Length - 1] != '\n') _text.Append('\n');
        }

        private sealed class Host
        {
            public FrameworkElement Element { get; set; }

            public ScrollViewer Frame { get; set; }

            public int FirstSegment { get; set; }

            public int LastSegment { get; set; }
        }

        private sealed class Segment
        {
            public int Start { get; set; }

            public int Length { get; set; }

            public Run Run { get; set; }

            public FrameworkElement Host { get; set; }

            public ScrollViewer Frame { get; set; }

            public bool IsLink { get; set; }
        }
    }
}

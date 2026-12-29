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
        private readonly Dictionary<FrameworkElement, Point> _hostOffsets = new Dictionary<FrameworkElement, Point>();

        public MarkdownTextMap(UIElement content, UIElement origin)
        {
            _origin = origin;
            AddElement(content, null, isInline: false);
            Text = _text.ToString();
        }

        public string Text { get; }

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

        public int GetPosition(FrameworkElement host, TextPointer pointer)
        {
            var nearest = -1;

            foreach (var segment in _segments)
            {
                if (segment.Host != host) continue;

                var start = segment.Run.ContentStart.Offset;
                nearest = segment.Start + Math.Max(0, Math.Min(pointer.Offset - start, segment.Length));

                if (pointer.Offset <= start + segment.Length) break;
            }

            return nearest;
        }

        public int GetPosition(Point point)
        {
            var nearest = 0;
            var nearestDistance = double.MaxValue;

            foreach (var host in _segments.Select(segment => segment.Host).Distinct())
            {
                var bounds = GetBounds(host);
                var horizontalDistance = Math.Max(Math.Max(bounds.X - point.X, point.X - bounds.X - bounds.Width), 0);
                var verticalDistance = Math.Max(Math.Max(bounds.Y - point.Y, point.Y - bounds.Y - bounds.Height), 0);
                var distance = (verticalDistance * 1000) + horizontalDistance;

                if (distance > nearestDistance) continue;

                var position = GetPositionInHost(host, new Point(point.X - bounds.X, point.Y - bounds.Y));

                if (position < 0) continue;

                nearest = position;
                nearestDistance = distance;
            }

            return nearest;
        }

        private int GetPositionInHost(FrameworkElement host, Point point)
        {
            if (host is RichTextBlock richTextBlock)
            {
                var pointer = richTextBlock.GetPositionFromPoint(point);
                return pointer == null ? -1 : GetPosition(host, pointer);
            }

            var first = _segments.First(segment => segment.Host == host);
            return point.X < host.ActualWidth / 2 ? first.Start : first.Start + first.Length;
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
                        AddInlines(paragraph.Inlines, richTextBlock, frame);
                        if (!isInline) AddLineBreak();
                    }
                    break;
                case TextBlock textBlock:
                    AddInlines(textBlock.Inlines, textBlock, frame);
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
            var separator = panel is Grid ? " " : "\t";
            var rows = panel.Children
                .OfType<FrameworkElement>()
                .Where(child => child is RichTextBlock || child is TextBlock || child is Panel)
                .GroupBy(Grid.GetRow)
                .OrderBy(row => row.Key);

            foreach (var row in rows)
            {
                var isFirst = true;

                foreach (var cell in row.OrderBy(Grid.GetColumn))
                {
                    if (!isFirst) _text.Append(separator);
                    AddElement(cell, frame, isInline: true);
                    isFirst = false;
                }

                AddLineBreak();
            }
        }

        private void AddInlines(IEnumerable<Inline> inlines, FrameworkElement host, ScrollViewer frame)
        {
            foreach (var inline in inlines)
            {
                switch (inline)
                {
                    case Run run when !string.IsNullOrEmpty(run.Text):
                        _segments.Add(new Segment { Start = _text.Length, Length = run.Text.Length, Run = run, Host = host, Frame = frame });
                        _text.Append(run.Text);
                        break;
                    case Span span:
                        AddInlines(span.Inlines, host, frame);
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

        private void AddLineBreak()
        {
            if (_text.Length > 0 && _text[_text.Length - 1] != '\n') _text.Append('\n');
        }

        private sealed class Segment
        {
            public int Start { get; set; }

            public int Length { get; set; }

            public Run Run { get; set; }

            public FrameworkElement Host { get; set; }

            public ScrollViewer Frame { get; set; }
        }
    }
}

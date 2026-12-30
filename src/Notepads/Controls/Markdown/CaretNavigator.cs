namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;
    using Windows.Foundation;

    public static class CaretNavigator
    {
        private const double SameLineTolerance = 4;
        private const double TouchingTolerance = 0.5;

        public static int GetFirstPosition(ICaretLayout layout)
        {
            return layout.SegmentCount == 0 ? 0 : layout.GetSegmentStart(0);
        }

        public static int GetLastPosition(ICaretLayout layout)
        {
            return layout.SegmentCount == 0 ? 0 : layout.GetSegmentEnd(layout.SegmentCount - 1);
        }

        public static int GetNearestPosition(ICaretLayout layout, int position)
        {
            if (layout.SegmentCount == 0) return 0;
            var segment = FindSegment(layout, position);
            return Math.Max(layout.GetSegmentStart(segment), Math.Min(position, layout.GetSegmentEnd(segment)));
        }

        public static int FindSegment(ICaretLayout layout, int position)
        {
            var low = 0;
            var high = layout.SegmentCount - 1;

            while (low < high)
            {
                var middle = (low + high) / 2;

                if (layout.GetSegmentEnd(middle) < position)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            return low;
        }

        public static int GetNextPosition(ICaretLayout layout, int position)
        {
            if (position >= GetLastPosition(layout)) return GetLastPosition(layout);

            var segment = FindSegment(layout, position);

            if (position == layout.GetSegmentEnd(segment))
            {
                var nextStart = layout.GetSegmentStart(segment + 1);
                if (nextStart > position) return nextStart;
            }

            return Math.Min(position + GetCharacterLength(layout.Text, position), GetLastPosition(layout));
        }

        public static int GetPreviousPosition(ICaretLayout layout, int position)
        {
            if (position <= GetFirstPosition(layout)) return GetFirstPosition(layout);

            var segment = FindSegment(layout, position);

            if (position == layout.GetSegmentStart(segment))
            {
                return layout.GetSegmentEnd(segment - 1);
            }

            var isPair = position >= 2 && GetCharacterLength(layout.Text, position - 2) == 2;
            return position - (isPair ? 2 : 1);
        }

        public static int GetNextWord(ICaretLayout layout, int position)
        {
            var text = layout.Text;
            var end = GetLastPosition(layout);

            if (position >= end) return end;

            var category = GetCategory(text[position]);

            while (position < end && category != CharacterCategory.Space && GetCategory(text[position]) == category) position++;
            while (position < end && GetCategory(text[position]) == CharacterCategory.Space) position++;

            return GetNearestPosition(layout, position);
        }

        public static int GetPreviousWord(ICaretLayout layout, int position)
        {
            var text = layout.Text;
            var start = GetFirstPosition(layout);

            while (position > start && GetCategory(text[position - 1]) == CharacterCategory.Space) position--;

            if (position <= start) return start;

            var category = GetCategory(text[position - 1]);

            while (position > start && GetCategory(text[position - 1]) == category) position--;

            return GetNearestPosition(layout, position);
        }

        public static int GetNextBlock(ICaretLayout layout, int position)
        {
            foreach (var blockStart in layout.BlockStarts)
            {
                if (blockStart > position) return blockStart;
            }

            return GetLastPosition(layout);
        }

        public static int GetPreviousBlock(ICaretLayout layout, int position)
        {
            var previous = GetFirstPosition(layout);

            foreach (var blockStart in layout.BlockStarts)
            {
                if (blockStart >= position) break;
                previous = blockStart;
            }

            return previous;
        }

        public static void GetWordRange(ICaretLayout layout, int position, out int start, out int end)
        {
            var text = layout.Text;
            var first = GetFirstPosition(layout);
            var last = GetLastPosition(layout);

            start = GetNearestPosition(layout, position);
            end = start;

            if (first == last) return;

            var isAtRunEnd = end == last || IsLineSeparator(text[end]);

            if (isAtRunEnd && (start == first || IsLineSeparator(text[start - 1]))) return;

            var category = GetCategory(text[isAtRunEnd ? start - 1 : start]);

            while (start > first && !IsLineSeparator(text[start - 1]) && GetCategory(text[start - 1]) == category) start--;
            while (end < last && !IsLineSeparator(text[end]) && GetCategory(text[end]) == category) end++;

            start = GetNearestPosition(layout, start);
            end = GetNearestPosition(layout, end);
        }

        public static void GetParagraphRange(ICaretLayout layout, int position, out int start, out int end)
        {
            var text = layout.Text;
            var first = GetFirstPosition(layout);
            var last = GetLastPosition(layout);

            start = GetNearestPosition(layout, position);
            end = start;

            while (start > first && text[start - 1] != '\n') start--;
            while (end < last && text[end] != '\n') end++;
        }

        public static int GetLineStart(ICaretLayout layout, int position, bool isAtLineEnd)
        {
            var top = layout.GetCaretRect(position, isAtLineEnd).Y;

            while (position > GetFirstPosition(layout))
            {
                var previous = GetPreviousPosition(layout, position);
                if (IsSeparatedFromNext(layout, previous, position) || !IsSameLine(layout.GetCaretRect(previous, false).Y, top)) break;
                position = previous;
            }

            return position;
        }

        public static int GetLineEnd(ICaretLayout layout, int position, bool isAtLineEnd)
        {
            var top = layout.GetCaretRect(position, isAtLineEnd).Y;

            while (position < GetLastPosition(layout))
            {
                var next = GetNextPosition(layout, position);
                if (IsSeparatedFromNext(layout, position, next) || !IsSameLine(layout.GetCaretRect(next, true).Y, top)) break;
                position = next;
            }

            return position;
        }

        public static int GetPositionBelow(ICaretLayout layout, int position, bool isAtLineEnd, double x, double distance)
        {
            var top = layout.GetCaretRect(position, isAtLineEnd).Y;
            var limit = top + Math.Max(distance, SameLineTolerance);
            var found = -1;

            for (var segment = FindSegment(layout, position); segment < layout.SegmentCount; segment++)
            {
                var low = Math.Max(layout.GetSegmentStart(segment), position);
                var high = layout.GetSegmentEnd(segment);

                if (low > high || layout.GetCaretRect(high, true).Y <= limit) continue;

                while (low < high)
                {
                    var middle = (low + high) / 2;

                    if (layout.GetCaretRect(middle, false).Y > limit)
                    {
                        high = middle;
                    }
                    else
                    {
                        low = middle + 1;
                    }
                }

                found = low;
                break;
            }

            if (found >= 0) return GetNearestInLine(layout, found, x);

            var last = GetLastPosition(layout);
            return layout.GetCaretRect(last, false).Y > top + SameLineTolerance ? GetNearestInLine(layout, last, x) : position;
        }

        public static int GetPositionAbove(ICaretLayout layout, int position, bool isAtLineEnd, double x, double distance)
        {
            var top = layout.GetCaretRect(position, isAtLineEnd).Y;
            var limit = top - Math.Max(distance, SameLineTolerance);
            var found = -1;

            for (var segment = FindSegment(layout, position); segment >= 0; segment--)
            {
                var low = layout.GetSegmentStart(segment);
                var high = Math.Min(layout.GetSegmentEnd(segment), position);

                if (low > high || layout.GetCaretRect(low, false).Y >= limit) continue;

                while (low < high)
                {
                    var middle = (low + high + 1) / 2;

                    if (layout.GetCaretRect(middle, false).Y < limit)
                    {
                        low = middle;
                    }
                    else
                    {
                        high = middle - 1;
                    }
                }

                found = low;
                break;
            }

            if (found >= 0) return GetNearestInLine(layout, found, x);

            var first = GetFirstPosition(layout);
            return layout.GetCaretRect(first, false).Y < top - SameLineTolerance ? GetNearestInLine(layout, first, x) : position;
        }

        public static IList<Rect> GetSelectionRects(ICaretLayout layout, int start, int end, double top, double bottom)
        {
            var rects = new List<Rect>();

            if (layout.SegmentCount == 0 || end <= start) return rects;

            for (var segment = FindSegment(layout, start); segment < layout.SegmentCount && layout.GetSegmentStart(segment) < end; segment++)
            {
                var from = Math.Max(start, layout.GetSegmentStart(segment));
                var to = Math.Min(end, layout.GetSegmentEnd(segment));
                if (from < to) AddSelectionRects(layout, from, to, top, bottom, rects);
            }

            return rects;
        }

        private static void AddSelectionRects(ICaretLayout layout, int from, int to, double top, double bottom, IList<Rect> rects)
        {
            var first = layout.GetCaretRect(from, false);
            var last = layout.GetCaretRect(to, true);

            if (last.Y + last.Height < top || first.Y > bottom) return;

            if (IsSameLine(first.Y, last.Y))
            {
                if (last.X > first.X) AddOrExtendRect(rects, new Rect(first.X, Math.Min(first.Y, last.Y), last.X - first.X, Math.Max(first.Height, last.Height)));
                return;
            }

            if (to - from <= 1) return;

            var middle = (from + to) / 2;
            AddSelectionRects(layout, from, middle, top, bottom, rects);
            AddSelectionRects(layout, middle, to, top, bottom, rects);
        }

        private static void AddOrExtendRect(IList<Rect> rects, Rect rect)
        {
            if (rects.Count > 0)
            {
                var last = rects[rects.Count - 1];

                if (IsTouching(last.Y, rect.Y) && IsTouching(last.Height, rect.Height) && IsTouching(last.X + last.Width, rect.X))
                {
                    rects[rects.Count - 1] = new Rect(last.X, last.Y, Math.Max(rect.X + rect.Width - last.X, last.Width), last.Height);
                    return;
                }
            }

            rects.Add(rect);
        }

        private static bool IsTouching(double first, double second)
        {
            return Math.Abs(first - second) <= TouchingTolerance;
        }

        private static int GetNearestInLine(ICaretLayout layout, int position, double x)
        {
            var rect = layout.GetCaretRect(position, false);
            var top = rect.Y;
            var nearest = position;
            var nearestDistance = Math.Abs(rect.X - x);

            void Consider(int candidate, Rect candidateRect)
            {
                var distance = Math.Abs(candidateRect.X - x);
                if (distance >= nearestDistance) return;
                nearest = candidate;
                nearestDistance = distance;
            }

            for (var i = position; i > GetFirstPosition(layout);)
            {
                i = GetPreviousPosition(layout, i);
                var candidateRect = layout.GetCaretRect(i, false);
                if (!IsSameLine(candidateRect.Y, top)) break;
                Consider(i, candidateRect);
            }

            for (var i = position; i < GetLastPosition(layout);)
            {
                i = GetNextPosition(layout, i);
                var candidateRect = layout.GetCaretRect(i, false);
                if (!IsSameLine(candidateRect.Y, top)) break;
                Consider(i, candidateRect);
            }

            return nearest;
        }

        private static bool IsSeparatedFromNext(ICaretLayout layout, int position, int next)
        {
            if (layout.Text[position] == '\n') return true;
            var segment = FindSegment(layout, position);
            return position == layout.GetSegmentEnd(segment) && layout.GetSegmentStart(segment + 1) == next && next > position;
        }

        private static bool IsLineSeparator(char character)
        {
            return character == '\n' || character == '\r' || character == '\t';
        }

        private static bool IsSameLine(double firstTop, double secondTop)
        {
            return Math.Abs(firstTop - secondTop) <= SameLineTolerance;
        }

        private static int GetCharacterLength(string text, int position)
        {
            if (position + 1 >= text.Length) return 1;
            if (char.IsSurrogatePair(text[position], text[position + 1])) return 2;
            return text[position] == '\r' && text[position + 1] == '\n' ? 2 : 1;
        }

        private static CharacterCategory GetCategory(char character)
        {
            if (char.IsWhiteSpace(character)) return CharacterCategory.Space;
            return char.IsLetterOrDigit(character) || character == '_' || char.IsSurrogate(character) ? CharacterCategory.Word : CharacterCategory.Symbol;
        }

        private enum CharacterCategory
        {
            Space,

            Word,

            Symbol
        }
    }
}

namespace Notepads.Controls.DiffViewer
{
    using System;
    using System.Collections.Generic;
    using System.Text;

    public sealed class DiffTextSelection
    {
        public event EventHandler Changed;

        private const char LineEnding = '\r';

        private IReadOnlyList<DiffRow> _rows = Array.Empty<DiffRow>();
        private DiffTextPosition _anchorStart;
        private DiffTextPosition _anchorEnd;
        private DiffTextPosition _start;
        private DiffTextPosition _end;
        private int _clickCount = 1;

        public bool IsLeft { get; private set; }

        public bool IsEmpty => !_start.IsBefore(_end);

        public void Reset(IReadOnlyList<DiffRow> rows)
        {
            _rows = rows;
            Begin(IsLeft, new DiffTextPosition(0, 0), 1);
        }

        public void Begin(bool isLeft, DiffTextPosition position, int clickCount)
        {
            IsLeft = isLeft;
            _clickCount = clickCount;
            GetRange(position, out _anchorStart, out _anchorEnd);
            Select(_anchorStart, _anchorEnd);
        }

        public void ExtendTo(DiffTextPosition position)
        {
            GetRange(position, out var start, out var end);

            if (!start.IsBefore(_anchorStart)) start = _anchorStart;
            if (!_anchorEnd.IsBefore(end)) end = _anchorEnd;
            if (start.IsAt(_start) && end.IsAt(_end)) return;

            Select(start, end);
        }

        public void SelectAll()
        {
            if (_rows.Count == 0) return;

            _clickCount = 1;
            _anchorStart = new DiffTextPosition(0, 0);
            _anchorEnd = _anchorStart;
            ExtendTo(new DiffTextPosition(_rows.Count - 1, GetRowText(_rows.Count - 1).Length));
        }

        public DiffSpan GetSpan(int row, bool isLeft)
        {
            if (isLeft != IsLeft || IsEmpty || row < _start.Row || row > _end.Row) return new DiffSpan(0, 0);

            var start = row == _start.Row ? _start.Offset : 0;
            var end = row == _end.Row ? _end.Offset : GetRowText(row).Length;
            return end > start ? new DiffSpan(start, end - start) : new DiffSpan(0, 0);
        }

        public string GetText()
        {
            if (IsEmpty) return null;

            var text = new StringBuilder();
            var isFirstLine = true;

            for (var row = _start.Row; row <= _end.Row; row++)
            {
                if ((IsLeft ? _rows[row].LeftText : _rows[row].RightText) == null) continue;

                if (!isFirstLine) text.Append(LineEnding);

                var span = GetSpan(row, IsLeft);
                text.Append(GetRowText(row), span.Start, span.Length);
                isFirstLine = false;
            }

            return text.Length == 0 ? null : text.ToString();
        }

        private void Select(DiffTextPosition start, DiffTextPosition end)
        {
            _start = start;
            _end = end;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private string GetRowText(int row)
        {
            return (IsLeft ? _rows[row].LeftText : _rows[row].RightText) ?? string.Empty;
        }

        private void GetRange(DiffTextPosition position, out DiffTextPosition start, out DiffTextPosition end)
        {
            start = position;
            end = position;

            if (_clickCount == 1) return;

            var text = GetRowText(position.Row);
            var startOffset = 0;
            var endOffset = text.Length;

            if (_clickCount == 2) GetWordRange(text, position.Offset, out startOffset, out endOffset);

            start = new DiffTextPosition(position.Row, startOffset);
            end = new DiffTextPosition(position.Row, endOffset);
        }

        private static void GetWordRange(string text, int offset, out int start, out int end)
        {
            start = offset;
            end = offset;

            if (text.Length == 0) return;

            var isAfterWord = offset > 0 && TextDiff.IsWordCharacter(text[offset - 1]) &&
                              (offset == text.Length || !TextDiff.IsWordCharacter(text[offset]));
            var category = GetCategory(text[isAfterWord || offset == text.Length ? offset - 1 : offset]);

            while (start > 0 && GetCategory(text[start - 1]) == category) start--;
            while (end < text.Length && GetCategory(text[end]) == category) end++;
        }

        private static int GetCategory(char character)
        {
            if (TextDiff.IsWordCharacter(character)) return 0;
            return char.IsWhiteSpace(character) ? 1 : 2;
        }
    }
}

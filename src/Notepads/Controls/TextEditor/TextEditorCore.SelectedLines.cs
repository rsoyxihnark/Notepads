namespace Notepads.Controls.TextEditor
{
    using System;
    using System.Globalization;
    using Notepads.Utilities;
    using Windows.UI.Text;

    public partial class TextEditorCore
    {
        public bool HasMultipleSelectedLines()
        {
            return !IsReadOnly && TryGetSelectedLines(out _, out _);
        }

        public void SortSelectedLines()
        {
            if (IsReadOnly || !TryGetSelectedLines(out var start, out var end)) return;

            var lines = GetText().Substring(start, end - start);
            ReplaceLines(start, end, lines, SelectedLinesUtility.Sort(lines, RichEditBoxDefaultLineEnding, GetSortCulture()));
        }

        public int RemoveDuplicateSelectedLines()
        {
            if (IsReadOnly || !TryGetSelectedLines(out var start, out var end)) return 0;

            var lines = GetText().Substring(start, end - start);
            var uniqueLines = SelectedLinesUtility.RemoveDuplicates(lines, RichEditBoxDefaultLineEnding, out var removedCount);
            ReplaceLines(start, end, lines, uniqueLines);
            return removedCount;
        }

        public void ReplaceText(int start, int length, string newText)
        {
            if (IsReadOnly) return;

            var isEnabled = IsEnabled;
            IsEnabled = true;
            Document.BeginUndoGroup();
            try
            {
                Document.GetRange(start, start + length).SetText(TextSetOptions.None, newText);
            }
            finally
            {
                Document.EndUndoGroup();
                IsEnabled = isEnabled;
            }
        }

        private bool TryGetSelectedLines(out int start, out int end)
        {
            GetTextSelectionPosition(out var selectionStart, out var selectionEnd);
            return SelectedLinesUtility.TryGetWholeLines(GetText(), selectionStart, selectionEnd, RichEditBoxDefaultLineEnding, out start, out end);
        }

        private static CultureInfo GetSortCulture()
        {
            var culture = GetCaseConversionCulture();
            return culture.Equals(CultureInfo.InvariantCulture) ? CultureInfo.CurrentCulture : culture;
        }

        private void ReplaceLines(int start, int end, string oldLines, string newLines)
        {
            if (string.Equals(oldLines, newLines, StringComparison.Ordinal)) return;

            Document.BeginUndoGroup();
            try
            {
                SetTextSelectionPosition(start, end);
                Document.Selection.SetText(TextSetOptions.None, newLines);
                SetTextSelectionPosition(start, start + newLines.Length);
            }
            finally
            {
                Document.EndUndoGroup();
            }
        }
    }
}

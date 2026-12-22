namespace Notepads.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;

    public static class SelectedLinesUtility
    {
        public static bool TryGetWholeLines(string text, int selectionStart, int selectionEnd, char lineEnding, out int start, out int end)
        {
            selectionStart = Math.Max(0, Math.Min(selectionStart, text.Length));
            selectionEnd = Math.Max(selectionStart, Math.Min(selectionEnd, text.Length));
            start = selectionStart;
            end = selectionEnd;

            if (selectionEnd - selectionStart < 2) return false;
            if (text.IndexOf(lineEnding, selectionStart, selectionEnd - selectionStart - 1) < 0) return false;

            start = selectionStart == 0 ? 0 : text.LastIndexOf(lineEnding, selectionStart - 1) + 1;

            if (text[selectionEnd - 1] == lineEnding)
            {
                end = selectionEnd - 1;
            }
            else
            {
                var nextLineEnding = text.IndexOf(lineEnding, selectionEnd);
                end = nextLineEnding < 0 ? text.Length : nextLineEnding;
            }

            return true;
        }

        public static string Sort(string lines, char lineEnding, CultureInfo culture)
        {
            return string.Join(lineEnding.ToString(), lines
                .Split(lineEnding)
                .OrderBy(string.IsNullOrWhiteSpace)
                .ThenBy(line => line, StringComparer.Create(culture, ignoreCase: true)));
        }

        public static string RemoveDuplicates(string lines, char lineEnding, out int removedCount)
        {
            var allLines = lines.Split(lineEnding);
            var knownLines = new HashSet<string>(StringComparer.Ordinal);
            var uniqueLines = allLines.Where(knownLines.Add).ToList();
            removedCount = allLines.Length - uniqueLines.Count;
            return string.Join(lineEnding.ToString(), uniqueLines);
        }
    }
}

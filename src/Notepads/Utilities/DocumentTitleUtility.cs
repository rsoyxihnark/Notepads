namespace Notepads.Utilities
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Text;

    public static class DocumentTitleUtility
    {
        private const int MaxTitleLength = 40;
        private const int MaxScanLength = 1024;
        private const string Ellipsis = "...";
        private const string InvalidFileNameCharacters = "<>:\"/\\|?*;\u00A5";

        public static string GetTitle(string text)
        {
            var title = GetFirstLine(text, out var isShortened);
            return title.Length == 0 ? null : isShortened ? title + Ellipsis : title;
        }

        public static string GetFileName(string text, string defaultFileName)
        {
            var name = new string(GetFirstLine(text, out _)
                .Where(c => InvalidFileNameCharacters.IndexOf(c) < 0)
                .ToArray())
                .Trim(' ')
                .TrimEnd('.', ' ');

            if (name.Length == 0) return defaultFileName;

            var fileName = name + Path.GetExtension(defaultFileName);
            return FileSystemUtility.IsFilenameValid(fileName, out _) ? fileName : defaultFileName;
        }

        private static string GetFirstLine(string text, out bool isShortened)
        {
            isShortened = false;
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var line = new StringBuilder();
            var hasPendingSpace = false;

            for (var i = 0; i < text.Length && i < MaxScanLength; i++)
            {
                var c = text[i];

                if (IsLineEnding(c))
                {
                    if (line.Length > 0) break;
                    continue;
                }

                if (char.IsWhiteSpace(c))
                {
                    hasPendingSpace = line.Length > 0;
                    continue;
                }

                if (char.IsControl(c) || IsInvisible(c)) continue;

                if (hasPendingSpace)
                {
                    line.Append(' ');
                    hasPendingSpace = false;
                }

                line.Append(c);

                if (line.Length > MaxTitleLength)
                {
                    isShortened = true;
                    break;
                }
            }

            if (!isShortened) return line.ToString();

            var length = char.IsHighSurrogate(line[MaxTitleLength - 1]) ? MaxTitleLength - 1 : MaxTitleLength;
            return line.ToString(0, length).TrimEnd();
        }

        private static bool IsLineEnding(char c)
        {
            return c == '\r' || c == '\n' || c == '\v' || c == '\u0085' || c == '\u2028' || c == '\u2029';
        }

        private static bool IsInvisible(char c)
        {
            return c == '\u061C' || c == '\u200B' || c == '\u200E' || c == '\u200F' || c == '\uFEFF' ||
                   (c >= '\u202A' && c <= '\u202E') ||
                   (c >= '\u2066' && c <= '\u2069');
        }
    }
}

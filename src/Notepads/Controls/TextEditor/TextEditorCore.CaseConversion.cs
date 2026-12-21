namespace Notepads.Controls.TextEditor
{
    using System;
    using System.Globalization;
    using System.Text;
    using Windows.UI.Text;

    public enum TextCaseConversion
    {
        Upper,
        Lower,
        Title,
        Sentence,
        Toggle
    }

    public partial class TextEditorCore
    {
        public void ConvertSelectionCase(TextCaseConversion conversion)
        {
            if (IsReadOnly) return;

            var selection = Document.Selection;
            if (selection.Length == 0) return;

            var startPosition = Math.Min(selection.StartPosition, selection.EndPosition);
            var endPosition = Math.Max(selection.StartPosition, selection.EndPosition);
            if (startPosition == endPosition) return;

            selection.GetText(TextGetOptions.None, out var selectedText);
            if (string.IsNullOrEmpty(selectedText)) return;

            var convertedText = ConvertCase(selectedText, conversion, GetCaseConversionCulture());
            if (string.Equals(selectedText, convertedText, StringComparison.Ordinal)) return;

            Document.BeginUndoGroup();
            try
            {
                selection.SetText(TextSetOptions.None, convertedText);
                SetTextSelectionPosition(startPosition, startPosition + convertedText.Length);
            }
            finally
            {
                Document.EndUndoGroup();
            }
        }

        private static CultureInfo GetCaseConversionCulture()
        {
            try
            {
                var culture = new CultureInfo(global::Windows.Globalization.Language.CurrentInputMethodLanguageTag);
                if (culture.TwoLetterISOLanguageName == "tr" || culture.TwoLetterISOLanguageName == "az")
                {
                    return culture;
                }
            }
            catch (ArgumentException)
            {
            }

            return CultureInfo.InvariantCulture;
        }

        private static string ConvertCase(string text, TextCaseConversion conversion, CultureInfo culture)
        {
            switch (conversion)
            {
                case TextCaseConversion.Upper:
                    return ConvertPerCharacter(text, c => char.ToUpper(c, culture));
                case TextCaseConversion.Lower:
                    return ConvertPerCharacter(text, c => char.ToLower(c, culture));
                case TextCaseConversion.Toggle:
                    return ConvertPerCharacter(text, c => ToggleCharacter(c, culture));
                case TextCaseConversion.Title:
                    return ToTitleCase(text, culture);
                case TextCaseConversion.Sentence:
                    return ToSentenceCase(text, culture);
                default:
                    return text;
            }
        }

        private static string ConvertPerCharacter(string text, Func<char, char> converter)
        {
            var sb = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                sb.Append(converter(text[i]));
            }
            return sb.ToString();
        }

        private static char ToggleCharacter(char c, CultureInfo culture)
        {
            if (char.IsUpper(c)) return char.ToLower(c, culture);
            if (char.IsLower(c)) return char.ToUpper(c, culture);
            return c;
        }

        private static string ToTitleCase(string text, CultureInfo culture)
        {
            var sb = new StringBuilder(text.Length);
            var capitalizeNext = true;

            foreach (var c in text)
            {
                if (char.IsLetter(c))
                {
                    sb.Append(capitalizeNext ? char.ToUpper(c, culture) : char.ToLower(c, culture));
                    capitalizeNext = false;
                }
                else
                {
                    sb.Append(c);
                    if (char.IsDigit(c))
                    {
                        capitalizeNext = false;
                    }
                    else if (c != '\'' && c != '\u2019')
                    {
                        capitalizeNext = true;
                    }
                }
            }

            return sb.ToString();
        }

        private static string ToSentenceCase(string text, CultureInfo culture)
        {
            var sb = new StringBuilder(text.Length);
            var capitalizeNext = true;

            foreach (var c in text)
            {
                if (char.IsLetter(c))
                {
                    sb.Append(capitalizeNext ? char.ToUpper(c, culture) : char.ToLower(c, culture));
                    capitalizeNext = false;
                }
                else
                {
                    sb.Append(c);
                    if (c == '.' || c == '!' || c == '?')
                    {
                        capitalizeNext = true;
                    }
                    else if (char.IsDigit(c))
                    {
                        capitalizeNext = false;
                    }
                }
            }

            return sb.ToString();
        }
    }
}

namespace Notepads.Controls.TextEditor
{
    using System;
    using System.Globalization;
    using Windows.UI.Text;

    public partial class TextEditorCore
    {
        private const string LogDocumentHeader = ".LOG";

        private bool _hasAddedLogEntry = false;

        private void InsertDateTimeString()
        {
            var dateStr = DateTime.Now.ToString(CultureInfo.CurrentCulture);
            Document.Selection.SetText(TextSetOptions.None, dateStr);
            Document.Selection.StartPosition = Document.Selection.EndPosition;
        }

        public void TryInsertNewLogEntry()
        {
            if (_hasAddedLogEntry) return;

            var docText = GetText();

            if (!IsLogDocument(docText)) return;

            _hasAddedLogEntry = true;

            Document.Selection.StartPosition = docText.Length;

            Document.Selection.SetText(TextSetOptions.None, RichEditBoxDefaultLineEnding
                + DateTime.Now.ToString("h:mm tt M/dd/yyyy")
                + RichEditBoxDefaultLineEnding);

            Document.Selection.StartPosition = Document.Selection.EndPosition;
        }

        private static bool IsLogDocument(string text)
        {
            return text.StartsWith(LogDocumentHeader, StringComparison.Ordinal) &&
                   (text.Length == LogDocumentHeader.Length || text[LogDocumentHeader.Length] == RichEditBoxDefaultLineEnding);
        }
    }
}
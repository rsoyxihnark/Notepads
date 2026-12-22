namespace Notepads.Core
{
    using Notepads.Controls.TextEditor;

    internal sealed class TextEditorTransferData
    {
        public TextEditorStateMetaData StateMetaData { get; set; }

        public string LastSavedText { get; set; }

        public string PendingText { get; set; }

        public string EditingFilePath { get; set; }

        public string EditingFileToken { get; set; }
    }
}

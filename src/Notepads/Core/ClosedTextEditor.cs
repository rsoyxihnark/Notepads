namespace Notepads.Core
{
    using Notepads.Controls.TextEditor;
    using Windows.Storage;

    public sealed class ClosedTextEditor
    {
        public TextEditorStateMetaData StateMetaData { get; set; }

        public string LastSavedText { get; set; }

        public string PendingText { get; set; }

        public StorageFile EditingFile { get; set; }

        public int Index { get; set; }
    }
}

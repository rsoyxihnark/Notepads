namespace Notepads.Models
{
    using Notepads.Controls.TextEditor;
    using Windows.Storage;

    public sealed class ComparedText
    {
        private readonly string _text;

        public ComparedText(string path, string text, ITextEditor tab, StorageFile file)
        {
            _text = text;
            Path = path;
            Title = path;
            Tab = tab;
            File = file ?? tab?.EditingFile;
        }

        public string Path { get; }

        public string Title { get; set; }

        public ITextEditor Tab { get; set; }

        public StorageFile File { get; }

        public string GetText()
        {
            return Tab?.GetText() ?? _text;
        }
    }
}

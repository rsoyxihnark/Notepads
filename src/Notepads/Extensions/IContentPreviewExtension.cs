namespace Notepads.Extensions
{
    using System;
    using Controls.TextEditor;

    public interface IContentPreviewExtension : IDisposable
    {
        void Bind(TextEditorCore editor, Func<string> getEditingFilePath);

        bool IsExtensionEnabled { get; set; }

        void Focus();
    }
}
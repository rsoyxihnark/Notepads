namespace Notepads.Extensions
{
    using System;
    using Controls.TextEditor;

    public interface IContentPreviewExtension : IDisposable
    {
        void Bind(TextEditorCore editor);

        bool IsExtensionEnabled { get; set; }

        void Focus();
    }
}
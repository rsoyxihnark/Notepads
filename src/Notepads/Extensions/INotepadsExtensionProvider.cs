namespace Notepads.Extensions
{
    using Utilities;

    public interface INotepadsExtensionProvider
    {
        IContentPreviewExtension GetContentPreviewExtension(FileType fileType);
    }
}
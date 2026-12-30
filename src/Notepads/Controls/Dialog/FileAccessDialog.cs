namespace Notepads.Controls.Dialog
{
    public sealed class FileAccessDialog : NotepadsDialog
    {
        public FileAccessDialog(string filePath)
        {
            Title = ResourceLoader.GetString("FileAccessDialog_Title");
            Content = string.Format(ResourceLoader.GetString("FileAccessDialog_Content"), filePath);
            PrimaryButtonText = ResourceLoader.GetString("FileAccessDialog_PrimaryButtonText");
            CloseButtonText = ResourceLoader.GetString("FileAccessDialog_CloseButtonText");
        }
    }
}

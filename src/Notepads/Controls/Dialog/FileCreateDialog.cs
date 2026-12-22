namespace Notepads.Controls.Dialog
{
    public sealed class FileCreateDialog : NotepadsDialog
    {
        public FileCreateDialog(string filePath)
        {
            Title = ResourceLoader.GetString("FileCreateDialog_Title");
            Content = string.Format(ResourceLoader.GetString("FileCreateDialog_Content"), filePath);
            PrimaryButtonText = ResourceLoader.GetString("FileCreateDialog_PrimaryButtonText");
            CloseButtonText = ResourceLoader.GetString("FileCreateDialog_CloseButtonText");
        }
    }
}

namespace Notepads.Controls.Dialog
{
    public sealed class NetworkFileOpenDialog : NotepadsDialog
    {
        public NetworkFileOpenDialog(string filePath)
        {
            Title = ResourceLoader.GetString("NetworkFileOpenDialog_Title");
            Content = string.Format(ResourceLoader.GetString("NetworkFileOpenDialog_Content"), filePath);
            PrimaryButtonText = ResourceLoader.GetString("NetworkFileOpenDialog_PrimaryButtonText");
            CloseButtonText = ResourceLoader.GetString("NetworkFileOpenDialog_CloseButtonText");
        }
    }
}

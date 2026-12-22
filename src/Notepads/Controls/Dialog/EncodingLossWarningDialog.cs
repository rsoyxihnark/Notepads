namespace Notepads.Controls.Dialog
{
    public sealed class EncodingLossWarningDialog : NotepadsDialog
    {
        public EncodingLossWarningDialog(string fileNameOrPath, string encodingName, string unsupportedCharacter)
        {
            Title = ResourceLoader.GetString("EncodingLossWarningDialog_Title");
            Content = string.Format(ResourceLoader.GetString("EncodingLossWarningDialog_Content"), fileNameOrPath, encodingName, unsupportedCharacter);
            PrimaryButtonText = ResourceLoader.GetString("EncodingLossWarningDialog_PrimaryButtonText");
            SecondaryButtonText = ResourceLoader.GetString("EncodingLossWarningDialog_SecondaryButtonText");
            CloseButtonText = ResourceLoader.GetString("EncodingLossWarningDialog_CloseButtonText");
        }
    }
}

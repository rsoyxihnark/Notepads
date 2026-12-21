namespace Notepads.Controls.Dialog
{
    using System;
    using Windows.UI.Xaml;

    public sealed class AppCloseSaveReminderDialog : NotepadsDialog
    {
        public AppCloseSaveReminderDialog(Action saveAndExitAction, Action discardAndExitAction, Action cancelAction)
        {
            Title = ResourceLoader.GetString("AppCloseSaveReminderDialog_Title");
            HorizontalAlignment = HorizontalAlignment.Center;
            Content = ResourceLoader.GetString("AppCloseSaveReminderDialog_Content");
            PrimaryButtonText = ResourceLoader.GetString("AppCloseSaveReminderDialog_PrimaryButtonText");
            SecondaryButtonText = ResourceLoader.GetString("AppCloseSaveReminderDialog_SecondaryButtonText");
            CloseButtonText = ResourceLoader.GetString("AppCloseSaveReminderDialog_CloseButtonText");

            PrimaryButtonClick += (dialog, eventArgs) => saveAndExitAction();
            SecondaryButtonClick += (dialog, eventArgs) => discardAndExitAction();
            CloseButtonClick += (dialog, eventArgs) => cancelAction();
        }
    }
}
namespace Notepads.Views.MainPage
{
    using Notepads.Services;
    using Notepads.Utilities;

    public sealed partial class NotepadsMainPage : INotificationDelegate
    {
        private void InitializeNotificationCenter()
        {
            NotificationCenter.Instance.SetNotificationDelegate(this);
        }

        public void PostNotification(string message, int duration)
        {
            if (StatusNotification == null)
            {
                FindName("StatusNotification");
            }

            var textSize = FontUtility.GetTextSize(StatusNotification.FontFamily, StatusNotification.FontSize, message);
            StatusNotification.Width = textSize.Width + 100;
            StatusNotification.Height = textSize.Height + 50;
            StatusNotification.Show(message, duration);
        }
    }
}
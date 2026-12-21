// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Automation;
    using Windows.UI.Xaml.Automation.Peers;

    public partial class InAppNotification
    {
        public event InAppNotificationOpeningEventHandler Opening;

        public event EventHandler Opened;

        public event InAppNotificationClosingEventHandler Closing;

        public event InAppNotificationClosedEventHandler Closed;

        private AutomationPeer peer;

        private void DismissButton_Click(object sender, RoutedEventArgs e)
        {
            Dismiss(InAppNotificationDismissKind.User);
        }

        private void DismissTimer_Tick(object sender, object e)
        {
            Dismiss(InAppNotificationDismissKind.Timeout);
        }

        private void OpenAnimationTimer_Tick(object sender, object e)
        {
            lock (_openAnimationTimer)
            {
                _openAnimationTimer.Stop();
                Opened?.Invoke(this, EventArgs.Empty);
                SetValue(AutomationProperties.NameProperty, "Notification");
                peer = FrameworkElementAutomationPeer.CreatePeerForElement(ContentTemplateRoot);
                if (Content?.GetType() == typeof(string))
                {
                    AutomateTextNotification(Content.ToString());
                }
            }
        }

        private void AutomateTextNotification(string message)
        {
            if (peer != null)
            {
                peer.SetFocus();
                peer.RaiseNotificationEvent(
                    AutomationNotificationKind.Other,
                    AutomationNotificationProcessing.ImportantMostRecent,
                    "New notification" + message,
                    Guid.NewGuid().ToString());
            }
        }

        private void ClosingAnimationTimer_Tick(object sender, object e)
        {
            lock (_closingAnimationTimer)
            {
                _closingAnimationTimer.Stop();
                Closed?.Invoke(this, new InAppNotificationClosedEventArgs(_lastDismissKind));
            }
        }
    }
}
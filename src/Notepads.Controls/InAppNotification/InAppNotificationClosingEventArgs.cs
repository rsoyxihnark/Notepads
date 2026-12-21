// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;

    public delegate void InAppNotificationClosingEventHandler(object sender, InAppNotificationClosingEventArgs e);

    public class InAppNotificationClosingEventArgs : EventArgs
    {
        public InAppNotificationClosingEventArgs(InAppNotificationDismissKind dismissKind)
        {
            DismissKind = dismissKind;
        }

        public InAppNotificationDismissKind DismissKind { get; private set; }

        public bool Cancel { get; set; }
    }
}
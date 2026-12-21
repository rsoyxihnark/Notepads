// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;

    public delegate void InAppNotificationClosedEventHandler(object sender, InAppNotificationClosedEventArgs e);

    public class InAppNotificationClosedEventArgs : EventArgs
    {
        public InAppNotificationClosedEventArgs(InAppNotificationDismissKind dismissKind)
        {
            DismissKind = dismissKind;
        }

        public InAppNotificationDismissKind DismissKind { get; private set; }
    }
}
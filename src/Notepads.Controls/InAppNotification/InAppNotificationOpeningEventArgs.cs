// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;

    public delegate void InAppNotificationOpeningEventHandler(object sender, InAppNotificationOpeningEventArgs e);

    public class InAppNotificationOpeningEventArgs : EventArgs
    {
        public InAppNotificationOpeningEventArgs()
        {
        }

        public bool Cancel { get; set; }
    }
}
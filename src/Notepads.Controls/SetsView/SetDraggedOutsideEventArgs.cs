// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;

    public class SetDraggedOutsideEventArgs : EventArgs
    {
        public SetDraggedOutsideEventArgs(object item, SetsViewItem set)
        {
            Item = item;
            Set = set;
        }

        public object Item { get; set; }

        public SetsViewItem Set { get; }
    }
}
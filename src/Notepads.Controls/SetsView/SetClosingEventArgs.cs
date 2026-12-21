// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;

    public class SetClosingEventArgs : EventArgs
    {
        public SetClosingEventArgs(object item, SetsViewItem set)
        {
            Item = item;
            Set = set;
        }

        public object Item { get; }

        public SetsViewItem Set { get; }

        public bool Cancel { get; set; }
    }
}
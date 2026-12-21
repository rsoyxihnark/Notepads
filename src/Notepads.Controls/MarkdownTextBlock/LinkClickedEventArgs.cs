// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;

    public class LinkClickedEventArgs : EventArgs
    {
        internal LinkClickedEventArgs(string link)
        {
            Link = link;
        }

        public string Link { get; }
    }
}
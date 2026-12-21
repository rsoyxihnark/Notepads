// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;

    public class MarkdownRenderedEventArgs : EventArgs
    {
        internal MarkdownRenderedEventArgs(Exception ex)
        {
            Exception = ex;
        }

        public Exception Exception { get; }
    }
}
// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;

    public class RenderContextIncorrectException : Exception
    {
        internal RenderContextIncorrectException() : base("Markdown Render Context missing or incorrect.")
        {
        }

        public RenderContextIncorrectException(string message) : base(message)
        {
        }

        public RenderContextIncorrectException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
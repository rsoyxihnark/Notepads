// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public interface IRenderContext
    {
        bool TrimLeadingWhitespace { get; set; }

        object Parent { get; set; }

        IRenderContext Clone();
    }
}
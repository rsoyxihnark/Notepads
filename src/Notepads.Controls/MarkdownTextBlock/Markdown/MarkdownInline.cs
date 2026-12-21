// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public abstract class MarkdownInline : MarkdownElement
    {
        public MarkdownInlineType Type { get; set; }

        internal MarkdownInline(MarkdownInlineType type)
        {
            Type = type;
        }
    }
}
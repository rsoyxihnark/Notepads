// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public abstract class MarkdownBlock : MarkdownElement
    {
        public MarkdownBlockType Type { get; set; }

        internal MarkdownBlock(MarkdownBlockType type)
        {
            Type = type;
        }

        public override bool Equals(object obj)
        {
            if (!base.Equals(obj) || !(obj is MarkdownBlock))
            {
                return false;
            }

            return Type == ((MarkdownBlock)obj).Type;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode() ^ Type.GetHashCode();
        }
    }
}
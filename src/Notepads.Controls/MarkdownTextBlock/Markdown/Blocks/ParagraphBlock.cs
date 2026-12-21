// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;

    public class ParagraphBlock : MarkdownBlock
    {
        public ParagraphBlock()
            : base(MarkdownBlockType.Paragraph)
        {
        }

        public IList<MarkdownInline> Inlines { get; set; }

        internal static ParagraphBlock Parse(string markdown)
        {
            return new ParagraphBlock { Inlines = Common.ParseInlineChildren(markdown, 0, markdown.Length) };
        }

        public override string ToString()
        {
            if (Inlines == null)
            {
                return base.ToString();
            }

            return string.Join(string.Empty, Inlines);
        }
    }
}
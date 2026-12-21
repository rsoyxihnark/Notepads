// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;

    public class QuoteBlock : MarkdownBlock
    {
        public QuoteBlock()
            : base(MarkdownBlockType.Quote)
        {
        }

        public IList<MarkdownBlock> Blocks { get; set; }

        internal static QuoteBlock Parse(string markdown, int startOfLine, int maxEnd, int quoteDepth, out int actualEnd)
        {
            var result = new QuoteBlock
            {
                Blocks = MarkdownDocument.Parse(markdown, startOfLine, maxEnd, quoteDepth: quoteDepth + 1, actualEnd: out actualEnd)
            };

            return result;
        }
    }
}
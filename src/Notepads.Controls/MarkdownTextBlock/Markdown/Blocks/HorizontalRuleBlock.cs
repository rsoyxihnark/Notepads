// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public class HorizontalRuleBlock : MarkdownBlock
    {
        public HorizontalRuleBlock()
            : base(MarkdownBlockType.HorizontalRule)
        {
        }

        internal static HorizontalRuleBlock Parse(string markdown, int start, int end)
        {
            char hrChar = '\0';
            int hrCharCount = 0;
            int pos = start;
            while (pos < end)
            {
                char c = markdown[pos++];
                if (c == '*' || c == '-' || c == '_')
                {
                    if (hrCharCount > 0 && c != hrChar)
                    {
                        return null;
                    }

                    hrChar = c;
                    hrCharCount++;
                }
                else if (c == '\n')
                {
                    break;
                }
                else if (!ParseHelpers.IsMarkdownWhiteSpace(c))
                {
                    return null;
                }
            }

            return hrCharCount >= 3 ? new HorizontalRuleBlock() : null;
        }

        public override string ToString()
        {
            return "---";
        }
    }
}
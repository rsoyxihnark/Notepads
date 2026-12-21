// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;

    public class CodeInline : MarkdownInline, IInlineLeaf
    {
        public CodeInline()
            : base(MarkdownInlineType.Code)
        {
        }

        public string Text { get; set; }

        internal static void AddTripChars(List<InlineTripCharHelper> tripCharHelpers)
        {
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '`', Method = InlineParseMethod.Code });
        }

        internal static InlineParseResult Parse(string markdown, int start, int maxEnd)
        {
            if (start == maxEnd || markdown[start] != '`')
            {
                return null;
            }

            int innerStart = start + 1;
            int innerEnd, end;
            if (innerStart < maxEnd && markdown[innerStart] == '`')
            {
                innerStart++;

                innerEnd = Common.IndexOf(markdown, "``", innerStart, maxEnd);
                if (innerEnd == -1)
                {
                    return null;
                }

                end = innerEnd + 2;
            }
            else
            {
                innerEnd = Common.IndexOf(markdown, '`', innerStart, maxEnd);
                if (innerEnd == -1)
                {
                    return null;
                }

                end = innerEnd + 1;
            }

            if (innerStart == innerEnd)
            {
                return null;
            }

            var result = new CodeInline
            {
                Text = markdown.Substring(innerStart, innerEnd - innerStart).Trim(' ', '\t', '\r', '\n')
            };
            return new InlineParseResult(result, start, end);
        }

        public override string ToString()
        {
            if (Text == null)
            {
                return base.ToString();
            }

            return "`" + Text + "`";
        }
    }
}
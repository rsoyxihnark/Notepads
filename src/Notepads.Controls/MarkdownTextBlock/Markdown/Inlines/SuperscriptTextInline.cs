// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;

    public class SuperscriptTextInline : MarkdownInline, IInlineContainer
    {
        public SuperscriptTextInline()
            : base(MarkdownInlineType.Superscript)
        {
        }

        public IList<MarkdownInline> Inlines { get; set; }

        internal static void AddTripChars(List<InlineTripCharHelper> tripCharHelpers)
        {
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '^', Method = InlineParseMethod.Superscript });
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '<', Method = InlineParseMethod.Superscript });
        }

        internal static InlineParseResult Parse(string markdown, int start, int maxEnd)
        {
            bool isHTMLSequence = false;
            if (start == maxEnd || (markdown[start] != '^' && markdown[start] != '<'))
            {
                return null;
            }

            if (markdown[start] != '^')
            {
                if (maxEnd - start < 5)
                {
                    return null;
                }
                else if (markdown.Substring(start, 5) != "<sup>")
                {
                    return null;
                }
                else
                {
                    isHTMLSequence = true;
                }
            }

            if (isHTMLSequence)
            {
                int innerStart = start + 5;
                int innerEnd, end;
                innerEnd = Common.IndexOf(markdown, "</sup>", innerStart, maxEnd);
                if (innerEnd == -1)
                {
                    return null;
                }

                if (innerEnd == innerStart)
                {
                    return null;
                }

                if (ParseHelpers.IsMarkdownWhiteSpace(markdown[innerStart]) || ParseHelpers.IsMarkdownWhiteSpace(markdown[innerEnd - 1]))
                {
                    return null;
                }

                end = innerEnd + 6;
                var result = new SuperscriptTextInline
                {
                    Inlines = Common.ParseInlineChildren(markdown, innerStart, innerEnd)
                };
                return new InlineParseResult(result, start, end);
            }
            else
            {
                int innerStart = start + 1;
                int innerEnd, end;
                if (innerStart < maxEnd && markdown[innerStart] == '(')
                {
                    innerStart++;
                    innerEnd = Common.IndexOf(markdown, ')', innerStart, maxEnd);
                    if (innerEnd == -1)
                    {
                        return null;
                    }

                    end = innerEnd + 1;
                }
                else
                {
                    innerEnd = Common.FindNextWhiteSpace(markdown, innerStart, maxEnd, ifNotFoundReturnLength: true);
                    if (innerEnd == innerStart)
                    {
                        return null;
                    }

                    end = innerEnd;
                }

                var result = new SuperscriptTextInline
                {
                    Inlines = Common.ParseInlineChildren(markdown, innerStart, innerEnd)
                };
                return new InlineParseResult(result, start, end);
            }
        }

        public override string ToString()
        {
            if (Inlines == null)
            {
                return base.ToString();
            }

            return "^(" + string.Join(string.Empty, Inlines) + ")";
        }
    }
}
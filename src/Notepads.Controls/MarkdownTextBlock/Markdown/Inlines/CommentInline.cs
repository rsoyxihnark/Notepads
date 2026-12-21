// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;

    internal class CommentInline : MarkdownInline, IInlineLeaf
    {
        public CommentInline()
            : base(MarkdownInlineType.Comment)
        {
        }

        public string Text { get; set; }

        internal static void AddTripChars(List<InlineTripCharHelper> tripCharHelpers)
        {
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '<', Method = InlineParseMethod.Comment });
        }

        internal static InlineParseResult Parse(string markdown, int start, int maxEnd)
        {
            if (start >= maxEnd - 1)
            {
                return null;
            }

            string startSequence = markdown.Substring(start);
            if (!startSequence.StartsWith("<!--", StringComparison.Ordinal))
            {
                return null;
            }

            var innerStart = start + 4;
            int innerEnd = Common.IndexOf(markdown, "-->", innerStart, maxEnd);
            if (innerEnd == -1)
            {
                return null;
            }

            var length = innerEnd - innerStart;
            var contents = markdown.Substring(innerStart, length);

            var result = new CommentInline
            {
                Text = contents
            };

            return new InlineParseResult(result, start, innerEnd + 3);
        }

        public override string ToString()
        {
            return "<!--" + Text + "-->";
        }
    }
}
// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;

    public class HeaderBlock : MarkdownBlock
    {
        public HeaderBlock()
            : base(MarkdownBlockType.Header)
        {
        }

        private int _headerLevel;

        public int HeaderLevel
        {
            get => _headerLevel;

            set
            {
                if (value < 1 || value > 6)
                {
                    throw new ArgumentOutOfRangeException("HeaderLevel", "The header level must be between 1 and 6 (inclusive).");
                }

                _headerLevel = value;
            }
        }

        public IList<MarkdownInline> Inlines { get; set; }

        internal static HeaderBlock ParseHashPrefixedHeader(string markdown, int start, int end)
        {
            var result = new HeaderBlock();

            int pos = start;
            while (pos < end && markdown[pos] == '#' && pos - start < 6)
            {
                pos++;
            }

            result.HeaderLevel = pos - start;
            if (result.HeaderLevel == 0)
            {
                return null;
            }

            while (pos < end && markdown[end - 1] == '#')
            {
                end--;
            }

            result.Inlines = Common.ParseInlineChildren(markdown, pos, end);
            return result;
        }

        internal static HeaderBlock ParseUnderlineStyleHeader(string markdown, int firstLineStart, int firstLineEnd, int secondLineStart, int secondLineEnd)
        {
            if (secondLineEnd <= secondLineStart)
            {
                return null;
            }

            char underlineChar = markdown[secondLineStart];
            if (underlineChar != '=' && underlineChar != '-')
            {
                return null;
            }

            int pos = secondLineStart + 1;
            for (; pos < secondLineEnd; pos++)
            {
                char c = markdown[pos];
                if (c != underlineChar)
                {
                    break;
                }

                pos++;
            }

            for (; pos < secondLineEnd; pos++)
            {
                char c = markdown[pos];
                if (c != ' ' && c != '\t')
                {
                    return null;
                }

                pos++;
            }

            var result = new HeaderBlock
            {
                HeaderLevel = underlineChar == '=' ? 1 : 2,

                Inlines = Common.ParseInlineChildren(markdown, firstLineStart, firstLineEnd)
            };
            return result;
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
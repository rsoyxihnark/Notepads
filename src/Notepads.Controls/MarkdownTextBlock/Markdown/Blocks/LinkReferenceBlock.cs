// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public class LinkReferenceBlock : MarkdownBlock
    {
        public LinkReferenceBlock()
            : base(MarkdownBlockType.LinkReference)
        {
        }

        public string Id { get; set; }

        public string Url { get; set; }

        public string Tooltip { get; set; }

        internal static LinkReferenceBlock Parse(string markdown, int start, int end)
        {
            if (start >= end || markdown[start] != '[')
            {
                return null;
            }

            int pos = start + 1;
            while (pos < end)
            {
                if (markdown[pos] == ']')
                {
                    break;
                }

                pos++;
            }

            if (pos == end)
            {
                return null;
            }

            string id = markdown.Substring(start + 1, pos - (start + 1));

            pos++;
            if (pos == end || markdown[pos] != ':')
            {
                return null;
            }

            pos++;
            while (pos < end && ParseHelpers.IsMarkdownWhiteSpace(markdown[pos]))
            {
                pos++;
            }

            if (pos == end)
            {
                return null;
            }

            int urlStart = pos;
            while (pos < end && !ParseHelpers.IsMarkdownWhiteSpace(markdown[pos]))
            {
                pos++;
            }

            string url = TextRunInline.ResolveEscapeSequences(markdown, urlStart, pos);

            url = url.TrimStart('<').TrimEnd('>');

            pos++;
            while (pos < end && ParseHelpers.IsMarkdownWhiteSpace(markdown[pos]))
            {
                pos++;
            }

            string tooltip = null;
            if (pos < end)
            {
                char tooltipEndChar;
                switch (markdown[pos])
                {
                    case '(':
                        tooltipEndChar = ')';
                        break;

                    case '"':
                    case '\'':
                        tooltipEndChar = markdown[pos];
                        break;

                    default:
                        return null;
                }

                pos++;
                int tooltipStart = pos;
                while (pos < end && markdown[pos] != tooltipEndChar)
                {
                    pos++;
                }

                if (pos == end)
                {
                    return null;
                }

                tooltip = markdown.Substring(tooltipStart, pos - tooltipStart);

                pos++;
                while (pos < end && ParseHelpers.IsMarkdownWhiteSpace(markdown[pos]))
                {
                    pos++;
                }

                if (pos < end)
                {
                    return null;
                }
            }

            var result = new LinkReferenceBlock { Id = id, Url = url, Tooltip = tooltip };
            return result;
        }

        public override string ToString()
        {
            return $"[{Id}]: {Url} {Tooltip}";
        }
    }
}
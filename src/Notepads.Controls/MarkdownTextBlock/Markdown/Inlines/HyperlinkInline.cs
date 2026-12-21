// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class HyperlinkInline : MarkdownInline, IInlineLeaf, ILinkElement
    {
        public HyperlinkInline()
            : base(MarkdownInlineType.RawHyperlink)
        {
        }

        public string Text { get; set; }

        public string Url { get; set; }

        string ILinkElement.Tooltip => null;

        public HyperlinkType LinkType { get; set; }

        internal static void AddTripChars(List<InlineTripCharHelper> tripCharHelpers)
        {
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '<', Method = InlineParseMethod.AngleBracketLink });
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = ':', Method = InlineParseMethod.Url });
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '/', Method = InlineParseMethod.RedditLink });
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '.', Method = InlineParseMethod.PartialLink });
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '@', Method = InlineParseMethod.Email });
        }

        internal static InlineParseResult ParseAngleBracketLink(string markdown, int start, int maxEnd)
        {
            int innerStart = start + 1;

            int pos = -1;
            foreach (var scheme in MarkdownDocument.KnownSchemes)
            {
                if (maxEnd - innerStart >= scheme.Length && string.Equals(markdown.Substring(innerStart, scheme.Length), scheme, StringComparison.OrdinalIgnoreCase))
                {
                    pos = innerStart + scheme.Length;
                    break;
                }
            }

            if (pos == -1)
            {
                return null;
            }

            int innerEnd = markdown.IndexOfAny(new char[] { ' ', '\t', '\r', '\n', '>' }, pos, maxEnd - pos);
            if (innerEnd == -1 || markdown[innerEnd] != '>')
            {
                return null;
            }

            if (innerEnd == pos)
            {
                return null;
            }

            var url = markdown.Substring(innerStart, innerEnd - innerStart);
            return new InlineParseResult(new HyperlinkInline { Url = url, Text = url, LinkType = HyperlinkType.BracketedUrl }, start, innerEnd + 1);
        }

        internal static InlineParseResult ParseUrl(string markdown, int tripPos, int maxEnd)
        {
            int start = -1;

            foreach (var scheme in MarkdownDocument.KnownSchemes)
            {
                int schemeStart = tripPos - scheme.Length;
                if (schemeStart >= 0 && schemeStart <= maxEnd - scheme.Length && string.Equals(markdown.Substring(schemeStart, scheme.Length), scheme, StringComparison.OrdinalIgnoreCase))
                {
                    start = schemeStart;
                    break;
                }
            }

            if (start == -1)
            {
                return null;
            }

            if (start > 0 && char.IsLetter(markdown[start - 1]))
            {
                return null;
            }

            int pos = tripPos + 3;
            if (pos > maxEnd)
            {
                return null;
            }

            int dotIndex = markdown.IndexOf('.', pos, maxEnd - pos);
            if (dotIndex == -1 || dotIndex == pos)
            {
                return null;
            }

            int end = FindUrlEnd(markdown, dotIndex + 1, maxEnd);

            var url = markdown.Substring(start, end - start);
            return new InlineParseResult(new HyperlinkInline { Url = url, Text = url, LinkType = HyperlinkType.FullUrl }, start, end);
        }

        internal static InlineParseResult ParseRedditLink(string markdown, int start, int maxEnd)
        {
            var result = ParseDoubleSlashLink(markdown, start, maxEnd);
            if (result != null)
            {
                return result;
            }

            return ParseSingleSlashLink(markdown, start, maxEnd);
        }

        private static InlineParseResult ParseDoubleSlashLink(string markdown, int start, int maxEnd)
        {
            if (start > maxEnd - 4)
            {
                return null;
            }

            HyperlinkType linkType;
            if (markdown[start + 1] == 'r')
            {
                linkType = HyperlinkType.Subreddit;
            }
            else if (markdown[start + 1] == 'u')
            {
                linkType = HyperlinkType.User;
            }
            else
            {
                return null;
            }

            if (markdown[start + 2] != '/')
            {
                return null;
            }

            int end = FindEndOfRedditLink(markdown, start + 3, maxEnd);

            if (end - start < (linkType == HyperlinkType.User ? 4 : 5))
            {
                return null;
            }

            var text = markdown.Substring(start, end - start);
            return new InlineParseResult(new HyperlinkInline { Text = text, Url = text, LinkType = linkType }, start, end);
        }

        private static InlineParseResult ParseSingleSlashLink(string markdown, int start, int maxEnd)
        {
            start--;
            if (start < 0 || start > maxEnd - 3)
            {
                return null;
            }

            HyperlinkType linkType;
            if (markdown[start] == 'r')
            {
                linkType = HyperlinkType.Subreddit;
            }
            else if (markdown[start] == 'u')
            {
                linkType = HyperlinkType.User;
            }
            else
            {
                return null;
            }

            if (start >= 1 && (char.IsLetterOrDigit(markdown[start - 1]) || markdown[start - 1] == '/'))
            {
                return null;
            }

            int end = FindEndOfRedditLink(markdown, start + 2, maxEnd);

            if (end - start < (linkType == HyperlinkType.User ? 3 : 4))
            {
                return null;
            }

            var text = markdown.Substring(start, end - start);
            return new InlineParseResult(new HyperlinkInline { Text = text, Url = "/" + text, LinkType = linkType }, start, end);
        }

        internal static InlineParseResult ParsePartialLink(string markdown, int tripPos, int maxEnd)
        {
            int start = tripPos - 3;
            if (start < 0 || markdown[start] != 'w' || markdown[start + 1] != 'w' || markdown[start + 2] != 'w')
            {
                return null;
            }

            if (start >= 1 && (char.IsLetterOrDigit(markdown[start - 1]) || markdown[start - 1] == '<'))
            {
                return null;
            }

            if (start >= maxEnd - 4)
            {
                return null;
            }

            int end = FindUrlEnd(markdown, start + 4, maxEnd);

            var url = markdown.Substring(start, end - start);
            return new InlineParseResult(new HyperlinkInline { Url = "http://" + url, Text = url, LinkType = HyperlinkType.PartialUrl }, start, end);
        }

        internal static InlineParseResult ParseEmailAddress(string markdown, int minStart, int tripPos, int maxEnd)
        {
            char[] allowedchars = new char[] { '!', '#', '$', '%', '&', '\'', '*', '+', '-', '/', '=', '?', '^', '_', '`', '{', '|', '}', '~' };

            int start = tripPos;
            while (start > minStart)
            {
                char c = markdown[start - 1];
                if ((c < 'a' || c > 'z') &&
                    (c < 'A' || c > 'Z') &&
                    (c < '0' || c > '9') &&
                    !allowedchars.Contains(c))
                {
                    break;
                }

                start--;
            }

            if (start == tripPos)
            {
                return null;
            }

            int dotIndex = tripPos + 1;
            while (dotIndex < maxEnd)
            {
                char c = markdown[dotIndex];
                if ((c < 'a' || c > 'z') &&
                    (c < 'A' || c > 'Z') &&
                    (c < '0' || c > '9') &&
                    c != '-' && c != '_')
                {
                    break;
                }

                dotIndex++;
            }

            if (dotIndex == maxEnd || markdown[dotIndex] != '.')
            {
                return null;
            }

            int end = dotIndex + 1;
            while (end < maxEnd)
            {
                char c = markdown[end];
                if ((c < 'a' || c > 'z') &&
                    (c < 'A' || c > 'Z') &&
                    (c < '0' || c > '9') &&
                    c != '.' && c != '-' && c != '_')
                {
                    break;
                }

                end++;
            }

            if (end == dotIndex + 1)
            {
                return null;
            }

            var emailAddress = markdown.Substring(start, end - start);
            return new InlineParseResult(new HyperlinkInline { Url = "mailto:" + emailAddress, Text = emailAddress, LinkType = HyperlinkType.Email }, start, end);
        }

        public override string ToString()
        {
            if (Text == null)
            {
                return base.ToString();
            }

            return Text;
        }

        private static int FindEndOfRedditLink(string markdown, int start, int end)
        {
            int pos = start;
            while (pos < markdown.Length && pos < end)
            {
                char c = markdown[pos];
                if ((c < 'a' || c > 'z') &&
                    (c < 'A' || c > 'Z') &&
                    (c < '0' || c > '9') &&
                    c != '_' && c != '/')
                {
                    return pos;
                }

                pos++;
            }

            return end;
        }

        private static int FindUrlEnd(string markdown, int start, int maxEnd)
        {
            int end = markdown.IndexOfAny(new char[] { ' ', '\t', '\r', '\n', '<' }, start, maxEnd - start);
            if (end == -1)
            {
                end = maxEnd;
            }

            while (end - 1 > start)
            {
                if (Array.IndexOf(new char[] { ')', '}', ']', '!', ';', '.', '?', ',' }, markdown[end - 1]) < 0)
                {
                    break;
                }

                end--;
            }

            return end;
        }
    }
}
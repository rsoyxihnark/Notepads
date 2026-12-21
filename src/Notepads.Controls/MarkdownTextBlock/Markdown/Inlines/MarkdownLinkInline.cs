// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using Microsoft.Toolkit;
    using System;
    using System.Collections.Generic;

    public class MarkdownLinkInline : MarkdownInline, IInlineContainer, ILinkElement
    {
        public MarkdownLinkInline()
            : base(MarkdownInlineType.MarkdownLink)
        {
        }

        public IList<MarkdownInline> Inlines { get; set; }

        public string Url { get; set; }

        public string Tooltip { get; set; }

        public string ReferenceId { get; set; }

        internal static void AddTripChars(List<InlineTripCharHelper> tripCharHelpers)
        {
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '[', Method = InlineParseMethod.MarkdownLink });
        }

        internal static InlineParseResult Parse(string markdown, int start, int maxEnd)
        {
            if (start == maxEnd || markdown[start] != '[')
            {
                return null;
            }

            int linkTextOpen = start + 1;
            int pos = linkTextOpen;
            int linkTextClose;
            int openSquareBracketCount = 0;
            while (true)
            {
                linkTextClose = markdown.IndexOfAny(new char[] { '[', ']' }, pos, maxEnd - pos);
                if (linkTextClose == -1)
                {
                    return null;
                }

                if (markdown[linkTextClose] == '[')
                {
                    openSquareBracketCount++;
                }
                else if (openSquareBracketCount > 0)
                {
                    openSquareBracketCount--;
                }
                else
                {
                    break;
                }

                pos = linkTextClose + 1;
            }

            pos = linkTextClose + 1;
            while (pos < maxEnd && ParseHelpers.IsMarkdownWhiteSpace(markdown[pos]))
            {
                pos++;
            }

            if (pos == maxEnd)
            {
                return null;
            }

            int linkOpen = pos;
            if (markdown[pos] == '(')
            {
                linkOpen++;
                while (linkOpen < maxEnd && ParseHelpers.IsMarkdownWhiteSpace(markdown[linkOpen]))
                {
                    linkOpen++;
                }

                pos = linkOpen;
                int linkClose = -1;
                var openParenthesis = 0;
                while (pos < maxEnd)
                {
                    if (markdown[pos] == ')')
                    {
                        if (openParenthesis == 0)
                        {
                            linkClose = pos;
                            break;
                        }
                        else
                        {
                            openParenthesis--;
                        }
                    }

                    if (markdown[pos] == '(')
                    {
                        openParenthesis++;
                    }

                    pos++;
                }

                if (pos >= maxEnd)
                {
                    return null;
                }

                int end = linkClose + 1;

                while (linkClose > linkOpen && ParseHelpers.IsMarkdownWhiteSpace(markdown[linkClose - 1]))
                {
                    linkClose--;
                }

                if (linkOpen == linkClose)
                {
                    return null;
                }

                string url;
                string tooltip = null;
                bool lastUrlCharIsDoubleQuote = markdown[linkClose - 1] == '"';
                int tooltipStart = Common.IndexOf(markdown, " \"", linkOpen, linkClose - 1);
                if (tooltipStart == linkOpen)
                {
                    return null;
                }

                if (lastUrlCharIsDoubleQuote && tooltipStart != -1)
                {
                    url = TextRunInline.ResolveEscapeSequences(markdown, linkOpen, tooltipStart).TrimEnd(' ', '\t', '\r', '\n');
                    tooltip = markdown.Substring(tooltipStart + 2, (linkClose - 1) - (tooltipStart + 2));
                }
                else
                {
                    url = TextRunInline.ResolveEscapeSequences(markdown, linkOpen, linkClose);
                }

                if (!url.IsEmail())
                {
                    if (!Common.IsUrlValid(url))
                    {
                        return null;
                    }
                }
                else
                {
                    tooltip = url = $"mailto:{url}";
                }

                var result = new MarkdownLinkInline
                {
                    Inlines = Common.ParseInlineChildren(markdown, linkTextOpen, linkTextClose, ignoreLinks: true),
                    Url = url.Replace(" ", "%20", StringComparison.Ordinal),
                    Tooltip = tooltip
                };
                return new InlineParseResult(result, start, end);
            }
            else if (markdown[pos] == '[')
            {
                int linkClose = Common.IndexOf(markdown, ']', pos + 1, maxEnd);
                if (linkClose == -1)
                {
                    return null;
                }

                var result = new MarkdownLinkInline
                {
                    Inlines = Common.ParseInlineChildren(markdown, linkTextOpen, linkTextClose, ignoreLinks: true),
                    ReferenceId = markdown.Substring(linkOpen + 1, linkClose - (linkOpen + 1))
                };
                if (string.IsNullOrEmpty(result.ReferenceId))
                {
                    result.ReferenceId = markdown.Substring(linkTextOpen, linkTextClose - linkTextOpen);
                }

                return new InlineParseResult(result, start, linkClose + 1);
            }

            return null;
        }

        internal void ResolveReference(MarkdownDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            if (ReferenceId == null)
            {
                return;
            }

            var reference = document.LookUpReference(ReferenceId);
            if (reference == null)
            {
                return;
            }

            if (!Common.IsUrlValid(reference.Url))
            {
                return;
            }

            Url = reference.Url;
            Tooltip = reference.Tooltip;
            ReferenceId = null;
        }

        public override string ToString()
        {
            if (Inlines == null || Url == null)
            {
                return base.ToString();
            }

            if (ReferenceId != null)
            {
                return $"[{string.Join(string.Empty, Inlines)}][{ReferenceId}]";
            }

            return $"[{string.Join(string.Empty, Inlines)}]({Url})";
        }
    }
}
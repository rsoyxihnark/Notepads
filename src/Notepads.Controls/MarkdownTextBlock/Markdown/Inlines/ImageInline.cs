// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;

    public class ImageInline : MarkdownInline, IInlineLeaf
    {
        public ImageInline()
            : base(MarkdownInlineType.Image)
        {
        }

        public string Url { get; set; }

        public string RenderUrl { get; set; }

        public string Tooltip { get; set; }

        public string Text { get; set; } = string.Empty;

        public string ReferenceId { get; set; }

        public int ImageWidth { get; internal set; }

        public int ImageHeight { get; internal set; }

        internal static void AddTripChars(List<InlineTripCharHelper> tripCharHelpers)
        {
            tripCharHelpers.Add(new InlineTripCharHelper() { FirstChar = '!', Method = InlineParseMethod.Image });
        }

        internal static InlineParseResult Parse(string markdown, int start, int end)
        {
            if (start >= end || markdown[start] != '!')
            {
                return null;
            }

            int pos = start + 1;

            if (pos >= end || markdown[pos] != '[')
            {
                return null;
            }

            pos++;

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

            string tooltip = markdown.Substring(start + 2, pos - (start + 2));

            pos++;

            string reference = string.Empty;
            string url = string.Empty;
            int imageWidth = 0;
            int imageHeight = 0;

            if (pos < end && markdown[pos] == '[')
            {
                int refstart = pos;

                while (pos < end)
                {
                    if (markdown[pos] == ']')
                    {
                        break;
                    }

                    pos++;
                }

                reference = markdown.Substring(refstart + 1, pos - refstart - 1);
            }
            else if (pos < end && markdown[pos] == '(')
            {
                while (pos < end && ParseHelpers.IsMarkdownWhiteSpace(markdown[pos]))
                {
                    pos++;
                }

                int urlStart = pos;
                while (pos < end && markdown[pos] != ')')
                {
                    pos++;
                }

                var imageDimensionsPos = markdown.IndexOf(" =", urlStart, pos - urlStart, StringComparison.Ordinal);

                url = imageDimensionsPos > 0
                    ? TextRunInline.ResolveEscapeSequences(markdown, urlStart + 1, imageDimensionsPos)
                    : TextRunInline.ResolveEscapeSequences(markdown, urlStart + 1, pos);

                if (imageDimensionsPos > 0)
                {
                    var dimensionsSepatorPos = markdown.IndexOf("x", imageDimensionsPos + 2, pos - imageDimensionsPos - 1, StringComparison.Ordinal);

                    if (dimensionsSepatorPos == -1)
                    {
                        var imageWidthStr = markdown.Substring(imageDimensionsPos + 2, pos - imageDimensionsPos - 2);

                        _ = int.TryParse(imageWidthStr, out imageWidth);
                    }
                    else
                    {
                        var dimensions = markdown.Substring(imageDimensionsPos + 2, pos - imageDimensionsPos - 2).Split('x');

                        if (dimensions.Length == 2)
                        {
                            _ = int.TryParse(dimensions[0], out imageWidth);
                            _ = int.TryParse(dimensions[1], out imageHeight);
                        }
                    }
                }
            }

            if (pos == end)
            {
                return null;
            }

            var result = new ImageInline
            {
                Tooltip = tooltip,
                RenderUrl = url,
                ReferenceId = reference,
                Url = url,
                Text = markdown.Substring(start, pos + 1 - start),
                ImageWidth = imageWidth,
                ImageHeight = imageHeight
            };
            return new InlineParseResult(result, start, pos + 1);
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

            RenderUrl = reference.Url;
            ReferenceId = null;
        }

        public override string ToString()
        {
            if (ImageWidth > 0 && ImageHeight > 0)
            {
                return $"![{Tooltip}]: {Url} (Width: {ImageWidth}, Height: {ImageHeight})";
            }

            if (ImageWidth > 0)
            {
                return $"![{Tooltip}]: {Url} (Width: {ImageWidth})";
            }

            if (ImageHeight > 0)
            {
                return $"![{Tooltip}]: {Url} (Height: {ImageHeight})";
            }

            return $"![{Tooltip}]: {Url}";
        }
    }
}
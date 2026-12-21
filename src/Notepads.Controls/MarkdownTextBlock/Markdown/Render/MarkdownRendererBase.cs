// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;
    using System.Text;

    public abstract partial class MarkdownRendererBase
    {
        protected MarkdownRendererBase(MarkdownDocument document)
        {
            Document = document;
        }

        public virtual void Render(IRenderContext context)
        {
            RenderBlocks(Document.Blocks, context);
        }

        protected virtual void RenderBlocks(IEnumerable<MarkdownBlock> blockElements, IRenderContext context)
        {
            foreach (MarkdownBlock element in blockElements)
            {
                RenderBlock(element, context);
            }
        }

        protected void RenderBlock(MarkdownBlock element, IRenderContext context)
        {
            {
                switch (element.Type)
                {
                    case MarkdownBlockType.Paragraph:
                        RenderParagraph((ParagraphBlock)element, context);
                        break;

                    case MarkdownBlockType.Quote:
                        RenderQuote((QuoteBlock)element, context);
                        break;

                    case MarkdownBlockType.Code:
                        RenderCode((CodeBlock)element, context);
                        break;

                    case MarkdownBlockType.Header:
                        RenderHeader((HeaderBlock)element, context);
                        break;

                    case MarkdownBlockType.List:
                        RenderListElement((ListBlock)element, context);
                        break;

                    case MarkdownBlockType.HorizontalRule:
                        RenderHorizontalRule(context);
                        break;

                    case MarkdownBlockType.Table:
                        RenderTable((TableBlock)element, context);
                        break;

                    case MarkdownBlockType.YamlHeader:
                        RenderYamlHeader((YamlHeaderBlock)element, context);
                        break;
                }
            }
        }

        protected void RenderInlineChildren(IList<MarkdownInline> inlineElements, IRenderContext context)
        {
            foreach (MarkdownInline element in inlineElements)
            {
                switch (element.Type)
                {
                    case MarkdownInlineType.Comment:
                    case MarkdownInlineType.LinkReference:
                        break;

                    default:
                        RenderInline(element, context);
                        break;
                }
            }
        }

        protected void RenderInline(MarkdownInline element, IRenderContext context)
        {
            switch (element.Type)
            {
                case MarkdownInlineType.TextRun:
                    RenderTextRun((TextRunInline)element, context);
                    break;

                case MarkdownInlineType.Italic:
                    RenderItalicRun((ItalicTextInline)element, context);
                    break;

                case MarkdownInlineType.Bold:
                    RenderBoldRun((BoldTextInline)element, context);
                    break;

                case MarkdownInlineType.MarkdownLink:
                    CheckRenderMarkdownLink((MarkdownLinkInline)element, context);
                    break;

                case MarkdownInlineType.RawHyperlink:
                    RenderHyperlink((HyperlinkInline)element, context);
                    break;

                case MarkdownInlineType.Strikethrough:
                    RenderStrikethroughRun((StrikethroughTextInline)element, context);
                    break;

                case MarkdownInlineType.Superscript:
                    RenderSuperscriptRun((SuperscriptTextInline)element, context);
                    break;

                case MarkdownInlineType.Subscript:
                    RenderSubscriptRun((SubscriptTextInline)element, context);
                    break;

                case MarkdownInlineType.Code:
                    RenderCodeRun((CodeInline)element, context);
                    break;

                case MarkdownInlineType.Image:
                    RenderImage((ImageInline)element, context);
                    break;

                case MarkdownInlineType.Emoji:
                    RenderEmoji((EmojiInline)element, context);
                    break;
            }
        }

        protected static string CollapseWhitespace(IRenderContext context, string text)
        {
            bool dontOutputWhitespace = context.TrimLeadingWhitespace;
            StringBuilder result = null;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ' || c == '\t')
                {
                    if (dontOutputWhitespace)
                    {
                        if (result == null)
                        {
                            result = new StringBuilder(text.Substring(0, i), text.Length);
                        }
                    }
                    else
                    {
                        result?.Append(c);

                        dontOutputWhitespace = true;
                    }
                }
                else
                {
                    result?.Append(c);

                    dontOutputWhitespace = false;
                }
            }

            context.TrimLeadingWhitespace = false;
            return result == null ? text : result.ToString();
        }

        protected void CheckRenderMarkdownLink(MarkdownLinkInline element, IRenderContext context)
        {
            if (element.Inlines.Count == 0)
            {
                return;
            }

            element.ResolveReference(Document);
            if (element.Url == null)
            {
                RenderInlineChildren(element.Inlines, context);
                return;
            }

            foreach (MarkdownInline inline in element.Inlines)
            {
                if (inline is ImageInline imageInline)
                {
                    if (!string.IsNullOrEmpty(imageInline.ReferenceId))
                    {
                        imageInline.ResolveReference(Document);
                    }

                    imageInline.Url = element.Url;
                    RenderImage(imageInline, context);
                    return;
                }
            }

            RenderMarkdownLink(element, context);
        }

        protected MarkdownDocument Document { get; }
    }
}
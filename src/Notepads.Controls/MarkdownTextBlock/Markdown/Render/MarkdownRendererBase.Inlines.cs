// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public partial class MarkdownRendererBase
    {
        protected abstract void RenderEmoji(EmojiInline element, IRenderContext context);

        protected abstract void RenderTextRun(TextRunInline element, IRenderContext context);

        protected abstract void RenderBoldRun(BoldTextInline element, IRenderContext context);

        protected abstract void RenderMarkdownLink(MarkdownLinkInline element, IRenderContext context);

        protected abstract void RenderImage(ImageInline element, IRenderContext context);

        protected abstract void RenderHyperlink(HyperlinkInline element, IRenderContext context);

        protected abstract void RenderItalicRun(ItalicTextInline element, IRenderContext context);

        protected abstract void RenderStrikethroughRun(StrikethroughTextInline element, IRenderContext context);

        protected abstract void RenderSuperscriptRun(SuperscriptTextInline element, IRenderContext context);

        protected abstract void RenderSubscriptRun(SubscriptTextInline element, IRenderContext context);

        protected abstract void RenderCodeRun(CodeInline element, IRenderContext context);
    }
}
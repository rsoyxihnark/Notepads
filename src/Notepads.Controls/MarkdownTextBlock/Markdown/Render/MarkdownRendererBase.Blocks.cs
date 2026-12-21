// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public partial class MarkdownRendererBase
    {
        protected abstract void RenderParagraph(ParagraphBlock element, IRenderContext context);

        protected abstract void RenderYamlHeader(YamlHeaderBlock element, IRenderContext context);

        protected abstract void RenderHeader(HeaderBlock element, IRenderContext context);

        protected abstract void RenderListElement(ListBlock element, IRenderContext context);

        protected abstract void RenderHorizontalRule(IRenderContext context);

        protected abstract void RenderQuote(QuoteBlock element, IRenderContext context);

        protected abstract void RenderCode(CodeBlock element, IRenderContext context);

        protected abstract void RenderTable(TableBlock element, IRenderContext context);
    }
}
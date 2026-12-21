// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using Windows.UI.Xaml.Documents;

    public class InlineRenderContext : RenderContext
    {
        internal InlineRenderContext(InlineCollection inlineCollection, IRenderContext context)
        {
            InlineCollection = inlineCollection;
            TrimLeadingWhitespace = context.TrimLeadingWhitespace;
            Parent = context.Parent;

            if (context is RenderContext localcontext)
            {
                Foreground = localcontext.Foreground;
                OverrideForeground = localcontext.OverrideForeground;
            }

            if (context is InlineRenderContext inlinecontext)
            {
                WithinBold = inlinecontext.WithinBold;
                WithinItalics = inlinecontext.WithinItalics;
                WithinHyperlink = inlinecontext.WithinHyperlink;
            }
        }

        public bool WithinItalics { get; set; }

        public bool WithinBold { get; set; }

        public bool WithinHyperlink { get; set; }

        public InlineCollection InlineCollection { get; set; }
    }
}
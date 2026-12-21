// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;

    public interface IInlineContainer
    {
        IList<MarkdownInline> Inlines { get; set; }
    }
}
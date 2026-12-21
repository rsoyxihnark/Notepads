// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;

    public class ListItemBlock
    {
        public IList<MarkdownBlock> Blocks { get; set; }

        internal ListItemBlock()
        {
        }
    }
}
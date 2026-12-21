// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Text;

    internal class ListItemBuilder : MarkdownBlock
    {
        public StringBuilder Builder { get; } = new StringBuilder();

        public ListItemBuilder()
            : base(MarkdownBlockType.ListItemBuilder)
        {
        }
    }
}
// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    internal class InlineParseResult
    {
        public InlineParseResult(MarkdownInline parsedElement, int start, int end)
        {
            ParsedElement = parsedElement;
            Start = start;
            End = end;
        }

        public MarkdownInline ParsedElement { get; }

        public int Start { get; }

        public int End { get; }
    }
}
// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    internal class LineInfo
    {
        public int StartOfLine { get; set; }

        public int FirstNonWhitespaceChar { get; set; }

        public int EndOfLine { get; set; }

        public bool IsLineBlank => FirstNonWhitespaceChar == EndOfLine;

        public int StartOfNextLine { get; set; }
    }
}
namespace Notepads.Controls.DiffViewer
{
    public sealed class DiffChange
    {
        public int FirstRow { get; set; }

        public int RowCount { get; set; }

        public int LeftStartLine { get; set; }

        public int LeftLineCount { get; set; }

        public int RightStartLine { get; set; }

        public int RightLineCount { get; set; }
    }
}

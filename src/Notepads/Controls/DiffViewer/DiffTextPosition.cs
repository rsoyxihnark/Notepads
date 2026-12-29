namespace Notepads.Controls.DiffViewer
{
    public struct DiffTextPosition
    {
        public DiffTextPosition(int row, int offset)
        {
            Row = row;
            Offset = offset;
        }

        public int Row { get; }

        public int Offset { get; }

        public bool IsAt(DiffTextPosition other)
        {
            return Row == other.Row && Offset == other.Offset;
        }

        public bool IsBefore(DiffTextPosition other)
        {
            return Row < other.Row || (Row == other.Row && Offset < other.Offset);
        }
    }
}

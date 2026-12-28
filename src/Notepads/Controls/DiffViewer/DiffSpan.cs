namespace Notepads.Controls.DiffViewer
{
    public struct DiffSpan
    {
        public DiffSpan(int start, int length)
        {
            Start = start;
            Length = length;
        }

        public int Start { get; }

        public int Length { get; }
    }
}

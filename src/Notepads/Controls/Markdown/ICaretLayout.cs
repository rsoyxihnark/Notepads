namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;
    using Windows.Foundation;

    public interface ICaretLayout
    {
        string Text { get; }

        IReadOnlyList<int> BlockStarts { get; }

        int SegmentCount { get; }

        int GetSegmentStart(int segment);

        int GetSegmentEnd(int segment);

        Rect GetCaretRect(int position, bool isAtLineEnd);
    }
}

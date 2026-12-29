namespace Notepads.Controls.Markdown
{
    using Windows.Foundation;

    public interface ICaretLayout
    {
        string Text { get; }

        int SegmentCount { get; }

        int GetSegmentStart(int segment);

        int GetSegmentEnd(int segment);

        Rect GetCaretRect(int position, bool isAtLineEnd);
    }
}

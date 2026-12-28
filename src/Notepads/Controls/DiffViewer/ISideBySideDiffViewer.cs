namespace Notepads.Controls.DiffViewer
{
    using Windows.UI.Xaml;

    public interface ISideBySideDiffViewer
    {
        void SetTitles(string left, string right);

        void RenderDiff(string left, string right, ElementTheme theme, bool canMergeIntoLeft);
    }
}
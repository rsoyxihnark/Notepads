namespace Notepads.Controls.DiffViewer
{
    public sealed class TextMerge
    {
        public bool IsIntoLeft { get; set; }

        public string TargetText { get; set; }

        public int Start { get; set; }

        public int Length { get; set; }

        public string NewText { get; set; }
    }
}

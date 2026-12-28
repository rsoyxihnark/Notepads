namespace Notepads.Models
{
    using System;
    using System.Threading.Tasks;
    using Notepads.Controls.DiffViewer;

    public sealed class FileComparison
    {
        public ComparedText First { get; set; }

        public ComparedText Second { get; set; }

        public Func<TextMerge, Task> MergeAsync { get; set; }
    }
}

namespace Notepads.Controls.DiffViewer
{
    using System.Collections.Generic;

    public sealed class DiffRow
    {
        public const int NoChange = -1;

        public int ChangeIndex { get; set; } = NoChange;

        public int? LeftLineNumber { get; set; }

        public string LeftText { get; set; }

        public IList<DiffSpan> LeftSpans { get; set; }

        public int? RightLineNumber { get; set; }

        public string RightText { get; set; }

        public IList<DiffSpan> RightSpans { get; set; }
    }
}

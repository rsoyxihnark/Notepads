// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;

    public class TableBlock : MarkdownBlock
    {
        public TableBlock()
            : base(MarkdownBlockType.Table)
        {
        }

        public IList<TableRow> Rows { get; set; }

        public IList<TableColumnDefinition> ColumnDefinitions { get; set; }

        internal static TableBlock Parse(string markdown, int start, int endOfFirstLine, int maxEnd, int quoteDepth, out int actualEnd)
        {
            actualEnd = start;

            var barSections = markdown.Substring(start, endOfFirstLine - start).Split('|');

            var allBarsEscaped = true;

            for (var i = 0; i < barSections.Length - 1; i++)
            {
                var barSection = barSections[i];
                if (!barSection.EndsWith("\\", StringComparison.Ordinal))
                {
                    allBarsEscaped = false;
                    break;
                }
            }

            if (allBarsEscaped)
            {
                return null;
            }

            var rows = new List<TableRow>();

            var firstRow = new TableRow();
            start = firstRow.Parse(markdown, start, maxEnd, quoteDepth);
            rows.Add(firstRow);

            var secondRowContents = new List<string>();
            start = TableRow.ParseContents(
                markdown,
                start,
                maxEnd,
                quoteDepth,
                requireVerticalBar: false,
                contentParser: (start2, end2) => secondRowContents.Add(markdown.Substring(start2, end2 - start2)));

            if (secondRowContents.Count < firstRow.Cells.Count)
            {
                return null;
            }

            var columnDefinitions = new List<TableColumnDefinition>(firstRow.Cells.Count);
            for (int i = 0; i < firstRow.Cells.Count; i++)
            {
                var cellContent = secondRowContents[i];
                if (cellContent.Length == 0)
                {
                    return null;
                }

                if (cellContent[0] != ':' && cellContent[0] != '-')
                {
                    return null;
                }

                if (cellContent[cellContent.Length - 1] != ':' && cellContent[cellContent.Length - 1] != '-')
                {
                    return null;
                }

                for (int j = 1; j < cellContent.Length - 1; j++)
                {
                    if (cellContent[j] != '-')
                    {
                        return null;
                    }
                }

                var columnDefinition = new TableColumnDefinition();
                if (cellContent.Length > 1 && cellContent[0] == ':' && cellContent[cellContent.Length - 1] == ':')
                {
                    columnDefinition.Alignment = ColumnAlignment.Center;
                }
                else if (cellContent[0] == ':')
                {
                    columnDefinition.Alignment = ColumnAlignment.Left;
                }
                else if (cellContent[cellContent.Length - 1] == ':')
                {
                    columnDefinition.Alignment = ColumnAlignment.Right;
                }

                columnDefinitions.Add(columnDefinition);
            }

            while (start < maxEnd)
            {
                var row = new TableRow();
                start = row.Parse(markdown, start, maxEnd, quoteDepth);
                if (row.Cells.Count == 0)
                {
                    break;
                }

                rows.Add(row);
            }

            actualEnd = start;
            return new TableBlock { ColumnDefinitions = columnDefinitions, Rows = rows };
        }

        public class TableColumnDefinition
        {
            public ColumnAlignment Alignment { get; set; }
        }

        public class TableRow
        {
            public IList<TableCell> Cells { get; set; }

            internal static int ParseContents(string markdown, int startingPos, int maxEndingPos, int quoteDepth, bool requireVerticalBar, Action<int, int> contentParser)
            {
                int pos = Common.SkipQuoteCharacters(markdown, startingPos, maxEndingPos, quoteDepth);

                bool lineHasVerticalBar = false;
                if (pos < maxEndingPos && markdown[pos] == '|')
                {
                    lineHasVerticalBar = true;
                    pos++;
                }

                while (pos < maxEndingPos)
                {
                    while (pos < maxEndingPos && ParseHelpers.IsMarkdownWhiteSpace(markdown[pos]) && markdown[pos] != '\n' && markdown[pos] != '\r')
                    {
                        pos++;
                    }

                    int startOfCellContent = pos;

                    bool endOfLineFound = true;
                    while (pos < maxEndingPos)
                    {
                        char c = markdown[pos];
                        if (c == '|' && (pos == 0 || markdown[pos - 1] != '\\'))
                        {
                            lineHasVerticalBar = true;
                            endOfLineFound = false;
                            break;
                        }

                        if (c == '\n')
                        {
                            break;
                        }

                        if (c == '\r')
                        {
                            if (pos + 1 < maxEndingPos && markdown[pos + 1] == '\n')
                            {
                                pos++;
                            }

                            break;
                        }

                        pos++;
                    }

                    int endOfCell = pos;

                    if (endOfLineFound && !lineHasVerticalBar && requireVerticalBar)
                    {
                        return startingPos;
                    }

                    if (endOfCell > startOfCellContent)
                    {
                        while (ParseHelpers.IsMarkdownWhiteSpace(markdown[pos - 1]))
                        {
                            pos--;
                        }
                    }

                    int endOfCellContent = pos;

                    if (endOfLineFound == false || endOfCellContent > startOfCellContent)
                    {
                        contentParser(startOfCellContent, endOfCellContent);
                    }

                    if (pos == maxEndingPos)
                    {
                        break;
                    }

                    pos = endOfCell + 1;

                    if (endOfLineFound)
                    {
                        break;
                    }
                }

                return pos;
            }

            internal int Parse(string markdown, int startingPos, int maxEndingPos, int quoteDepth)
            {
                Cells = new List<TableCell>();
                return ParseContents(
                    markdown,
                    startingPos,
                    maxEndingPos,
                    quoteDepth,
                    requireVerticalBar: true,
                    contentParser: (startingPos2, maxEndingPos2) =>
                    {
                        var cell = new TableCell
                        {
                            Inlines = Common.ParseInlineChildren(markdown, startingPos2, maxEndingPos2)
                        };
                        Cells.Add(cell);
                    });
            }
        }

        public class TableCell
        {
            public IList<MarkdownInline> Inlines { get; set; }
        }
    }
}
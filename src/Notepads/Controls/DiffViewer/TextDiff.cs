namespace Notepads.Controls.DiffViewer
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using DiffPlex;
    using DiffPlex.Model;

    public sealed class TextDiff
    {
        private const char LineEnding = '\r';
        private const int MaxTokensToCompareInLine = 4000;
        private const int MaxGapBetweenSpans = 3;

        private static readonly IChunker LineChunker = new DiffChunker(SplitIntoLines);
        private static readonly IChunker TokenChunker = new DiffChunker(SplitIntoTokens);

        private readonly string[] _leftLines;
        private readonly string[] _rightLines;

        private TextDiff(string leftText, string rightText)
        {
            LeftText = leftText;
            RightText = rightText;
            _leftLines = SplitIntoLines(leftText);
            _rightLines = SplitIntoLines(rightText);
        }

        public string LeftText { get; }

        public string RightText { get; }

        public List<DiffRow> Rows { get; } = new List<DiffRow>();

        public List<DiffChange> Changes { get; } = new List<DiffChange>();

        public int LeftLineCount => _leftLines.Length;

        public int RightLineCount => _rightLines.Length;

        public int RemovedLineCount { get; private set; }

        public int AddedLineCount { get; private set; }

        public static TextDiff Create(string leftText, string rightText)
        {
            var diff = new TextDiff(leftText ?? string.Empty, rightText ?? string.Empty);
            diff.Build();
            return diff;
        }

        public TextMerge GetMerge(DiffChange change, bool isIntoLeft)
        {
            var sourceLines = isIntoLeft
                ? _rightLines.Skip(change.RightStartLine).Take(change.RightLineCount).ToArray()
                : _leftLines.Skip(change.LeftStartLine).Take(change.LeftLineCount).ToArray();
            var targetLines = isIntoLeft ? _leftLines : _rightLines;
            var targetText = isIntoLeft ? LeftText : RightText;
            var startLine = isIntoLeft ? change.LeftStartLine : change.RightStartLine;
            var lineCount = isIntoLeft ? change.LeftLineCount : change.RightLineCount;

            var newText = string.Join(LineEnding.ToString(), sourceLines);
            var start = 0;

            for (var i = 0; i < startLine; i++)
            {
                start += targetLines[i].Length + 1;
            }

            var end = start;

            for (var i = startLine; i < startLine + lineCount; i++)
            {
                end += targetLines[i].Length + 1;
            }

            var isUpToLastLine = startLine + lineCount == targetLines.Length;

            if (targetLines.Length == 0)
            {
                end = start;
            }
            else if (lineCount > 0 && sourceLines.Length > 0)
            {
                end--;
            }
            else if (lineCount > 0 && isUpToLastLine)
            {
                start = Math.Max(start - 1, 0);
                end--;
            }
            else if (sourceLines.Length > 0 && isUpToLastLine)
            {
                start--;
                end--;
                newText = LineEnding + newText;
            }
            else if (sourceLines.Length > 0)
            {
                newText += LineEnding;
            }

            return new TextMerge
            {
                IsIntoLeft = isIntoLeft,
                TargetText = targetText,
                Start = start,
                Length = end - start,
                NewText = newText
            };
        }

        private void Build()
        {
            var differ = new Differ();
            var blocks = differ.CreateDiffs(LeftText, RightText, false, false, LineChunker).DiffBlocks;
            var leftLine = 0;
            var rightLine = 0;

            foreach (var block in blocks)
            {
                AddUnchangedRows(ref leftLine, ref rightLine, block.DeleteStartA);
                AddChange(differ, block);
                leftLine = block.DeleteStartA + block.DeleteCountA;
                rightLine = block.InsertStartB + block.InsertCountB;
            }

            AddUnchangedRows(ref leftLine, ref rightLine, _leftLines.Length);
        }

        private void AddUnchangedRows(ref int leftLine, ref int rightLine, int leftEndLine)
        {
            while (leftLine < leftEndLine)
            {
                Rows.Add(new DiffRow
                {
                    LeftLineNumber = leftLine + 1,
                    LeftText = _leftLines[leftLine],
                    RightLineNumber = rightLine + 1,
                    RightText = _rightLines[rightLine]
                });

                leftLine++;
                rightLine++;
            }
        }

        private void AddChange(IDiffer differ, DiffBlock block)
        {
            var change = new DiffChange
            {
                FirstRow = Rows.Count,
                RowCount = Math.Max(block.DeleteCountA, block.InsertCountB),
                LeftStartLine = block.DeleteStartA,
                LeftLineCount = block.DeleteCountA,
                RightStartLine = block.InsertStartB,
                RightLineCount = block.InsertCountB
            };

            for (var i = 0; i < change.RowCount; i++)
            {
                var row = new DiffRow { ChangeIndex = Changes.Count };

                if (i < change.LeftLineCount)
                {
                    row.LeftLineNumber = change.LeftStartLine + i + 1;
                    row.LeftText = _leftLines[change.LeftStartLine + i];
                    row.LeftSpans = GetWholeLine(row.LeftText);
                }

                if (i < change.RightLineCount)
                {
                    row.RightLineNumber = change.RightStartLine + i + 1;
                    row.RightText = _rightLines[change.RightStartLine + i];
                    row.RightSpans = GetWholeLine(row.RightText);
                }

                if (row.LeftText != null && row.RightText != null)
                {
                    CompareInLine(differ, row);
                }

                Rows.Add(row);
            }

            RemovedLineCount += change.LeftLineCount;
            AddedLineCount += change.RightLineCount;
            Changes.Add(change);
        }

        private static IList<DiffSpan> GetWholeLine(string text)
        {
            return text.Length == 0 ? new List<DiffSpan>() : new List<DiffSpan> { new DiffSpan(0, text.Length) };
        }

        private static void CompareInLine(IDiffer differ, DiffRow row)
        {
            if (row.LeftText.Length == 0 || row.RightText.Length == 0) return;

            var leftOffsets = GetTokenOffsets(row.LeftText);
            var rightOffsets = GetTokenOffsets(row.RightText);

            if (leftOffsets.Count > MaxTokensToCompareInLine || rightOffsets.Count > MaxTokensToCompareInLine) return;

            var leftSpans = new List<DiffSpan>();
            var rightSpans = new List<DiffSpan>();

            foreach (var block in differ.CreateDiffs(row.LeftText, row.RightText, false, false, TokenChunker).DiffBlocks)
            {
                var leftSpan = GetSpan(leftOffsets, block.DeleteStartA, block.DeleteCountA);
                var rightSpan = GetSpan(rightOffsets, block.InsertStartB, block.InsertCountB);

                if (leftSpans.Count > 0 && IsSmallGap(row.LeftText, leftSpans[leftSpans.Count - 1], leftSpan))
                {
                    leftSpans[leftSpans.Count - 1] = Join(leftSpans[leftSpans.Count - 1], leftSpan);
                    rightSpans[rightSpans.Count - 1] = Join(rightSpans[rightSpans.Count - 1], rightSpan);
                }
                else
                {
                    leftSpans.Add(leftSpan);
                    rightSpans.Add(rightSpan);
                }
            }

            row.LeftSpans = leftSpans.Where(span => span.Length > 0).ToList();
            row.RightSpans = rightSpans.Where(span => span.Length > 0).ToList();
        }

        private static DiffSpan GetSpan(IList<int> offsets, int startToken, int tokenCount)
        {
            return new DiffSpan(offsets[startToken], offsets[startToken + tokenCount] - offsets[startToken]);
        }

        private static DiffSpan Join(DiffSpan first, DiffSpan second)
        {
            return new DiffSpan(first.Start, second.Start + second.Length - first.Start);
        }

        private static bool IsSmallGap(string text, DiffSpan first, DiffSpan second)
        {
            var gapStart = first.Start + first.Length;

            if (second.Start - gapStart > MaxGapBetweenSpans) return false;

            for (var i = gapStart; i < second.Start; i++)
            {
                if (IsWordCharacter(text[i])) return false;
            }

            return true;
        }

        private static string[] SplitIntoLines(string text)
        {
            return text.Length == 0 ? Array.Empty<string>() : text.Split(LineEnding);
        }

        private static List<int> GetTokenOffsets(string text)
        {
            var offsets = new List<int> { 0 };

            for (var i = 1; i < text.Length; i++)
            {
                if (!IsWordCharacter(text[i]) || !IsWordCharacter(text[i - 1])) offsets.Add(i);
            }

            offsets.Add(text.Length);
            return offsets;
        }

        private static string[] SplitIntoTokens(string text)
        {
            var offsets = GetTokenOffsets(text);
            var tokens = new string[offsets.Count - 1];

            for (var i = 0; i < tokens.Length; i++)
            {
                tokens[i] = text.Substring(offsets[i], offsets[i + 1] - offsets[i]);
            }

            return tokens;
        }

        internal static bool IsWordCharacter(char character)
        {
            return char.IsLetterOrDigit(character) || character == '_';
        }

        private sealed class DiffChunker : IChunker
        {
            private readonly Func<string, string[]> _split;

            public DiffChunker(Func<string, string[]> split)
            {
                _split = split;
            }

            public IReadOnlyList<string> Chunk(string text)
            {
                return _split(text);
            }
        }
    }
}

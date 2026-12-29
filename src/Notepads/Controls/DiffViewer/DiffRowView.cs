namespace Notepads.Controls.DiffViewer
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Notepads.Services;
    using Windows.Devices.Input;
    using Windows.Foundation;
    using Windows.UI;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Documents;
    using Windows.UI.Xaml.Input;
    using Windows.UI.Xaml.Media;

    public sealed class DiffRowView : Grid
    {
        private const double LineHeight = 20;
        private const double LineNumberWidth = 56;

        private static readonly FontFamily TextFontFamily = new FontFamily("Consolas");

        private readonly Border _leftBackground = new Border();
        private readonly Border _rightBackground = new Border();
        private readonly Border _leftDivider = CreateDivider();
        private readonly Border _rightDivider = CreateDivider();
        private readonly Border _currentChangeFrame = new Border { IsHitTestVisible = false };
        private readonly TextBlock _leftLineNumber = CreateLineNumber();
        private readonly TextBlock _rightLineNumber = CreateLineNumber();
        private readonly TextBlock _leftText = CreateText();
        private readonly TextBlock _rightText = CreateText();
        private readonly Run _leftRun = new Run();
        private readonly Run _rightRun = new Run();

        private DiffRow _row;
        private DiffPalette _palette;
        private DiffSpan _leftSelection;
        private DiffSpan _rightSelection;

        public DiffRowView()
        {
            MinHeight = LineHeight;
            Background = new SolidColorBrush(Colors.Transparent);

            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(LineNumberWidth) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(LineNumberWidth) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Add(_leftBackground, 0, 2);
            Add(_rightBackground, 2, 2);
            Add(_leftDivider, 0, 1);
            Add(_rightDivider, 2, 1);
            Add(_leftLineNumber, 0, 1);
            Add(_leftText, 1, 1);
            Add(_rightLineNumber, 2, 1);
            Add(_rightText, 3, 1);
            Add(_currentChangeFrame, 0, 4);

            _leftText.Inlines.Add(_leftRun);
            _rightText.Inlines.Add(_rightRun);

            PointerPressed += OnPointerPressed;
        }

        public void Show(DiffRow row, DiffPalette palette, DiffSpan leftSelection, DiffSpan rightSelection)
        {
            var isChanged = row.ChangeIndex != DiffRow.NoChange;

            _row = row;
            _palette = palette;
            _leftSelection = leftSelection;
            _rightSelection = rightSelection;

            ShowSide(_leftBackground, _leftDivider, _leftLineNumber, _leftText, _leftRun, row.LeftLineNumber, row.LeftText,
                palette, isChanged ? palette.RemovedLine : null, isChanged ? palette.RemovedMark : palette.LineNumber);
            ShowSide(_rightBackground, _rightDivider, _rightLineNumber, _rightText, _rightRun, row.RightLineNumber, row.RightText,
                palette, isChanged ? palette.AddedLine : null, isChanged ? palette.AddedMark : palette.LineNumber);

            Highlight(_leftText, row.LeftSpans, palette.RemovedText, leftSelection, palette.Text);
            Highlight(_rightText, row.RightSpans, palette.AddedText, rightSelection, palette.Text);
        }

        public void ShowSelection(DiffSpan leftSelection, DiffSpan rightSelection)
        {
            if (_row == null) return;

            if (!leftSelection.IsSameAs(_leftSelection))
            {
                _leftSelection = leftSelection;
                Highlight(_leftText, _row.LeftSpans, _palette.RemovedText, leftSelection, _palette.Text);
            }

            if (!rightSelection.IsSameAs(_rightSelection))
            {
                _rightSelection = rightSelection;
                Highlight(_rightText, _row.RightSpans, _palette.AddedText, rightSelection, _palette.Text);
            }
        }

        public bool TryGetSide(double x, out bool isLeft)
        {
            var sideWidth = ActualWidth / 2;
            isLeft = x < sideWidth;
            return x >= (isLeft ? LineNumberWidth : sideWidth + LineNumberWidth) && x < ActualWidth;
        }

        public int GetOffset(bool isLeft, Point point)
        {
            var textBlock = isLeft ? _leftText : _rightText;
            var run = isLeft ? _leftRun : _rightRun;
            var text = run.Text;
            var length = text.Length;

            if (length == 0) return 0;

            var textPoint = TransformToVisual(textBlock).TransformPoint(point);
            var lastLine = GetLine(run, length - 1);
            var line = Math.Max(0, Math.Min((int)(textPoint.Y / LineHeight), lastLine));
            var lineStart = GetLineStart(run, length, line);
            var lineEnd = line == lastLine ? length : GetLineStart(run, length, line + 1);
            var nearestOffset = lineStart;
            var nearestDistance = double.MaxValue;

            for (var offset = lineStart; offset <= lineEnd; offset++)
            {
                if (offset < length && char.IsLowSurrogate(text[offset])) continue;

                var rect = GetCharacterRect(run, offset, offset == lineEnd ? LogicalDirection.Backward : LogicalDirection.Forward);
                var distance = Math.Abs(rect.X - textPoint.X);

                if (distance >= nearestDistance) continue;

                nearestOffset = offset;
                nearestDistance = distance;
            }

            return nearestOffset;
        }

        public void ShowCurrentChangeFrame(bool isCurrentChange, bool isFirstRow, bool isLastRow)
        {
            if (!isCurrentChange)
            {
                _currentChangeFrame.BorderThickness = new Thickness(0);
                return;
            }

            _currentChangeFrame.BorderBrush = new SolidColorBrush(ThemeSettingsService.AppAccentColor);
            _currentChangeFrame.BorderThickness = new Thickness(2, isFirstRow ? 1 : 0, 2, isLastRow ? 1 : 0);
        }

        private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            var pointerPoint = e.GetCurrentPoint(this);

            if (e.Pointer.PointerDeviceType == PointerDeviceType.Mouse &&
                pointerPoint.Properties.IsLeftButtonPressed &&
                TryGetSide(pointerPoint.Position.X, out _))
            {
                e.Handled = true;
            }
        }

        private static int GetLineStart(Run run, int length, int line)
        {
            var low = 0;
            var high = length - 1;

            while (low < high)
            {
                var middle = (low + high) / 2;

                if (GetLine(run, middle) < line)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            return low;
        }

        private static int GetLine(Run run, int offset)
        {
            var rect = GetCharacterRect(run, offset, LogicalDirection.Forward);
            return (int)((rect.Y + (rect.Height / 2)) / LineHeight);
        }

        private static Rect GetCharacterRect(Run run, int offset, LogicalDirection direction)
        {
            return run.ContentStart.GetPositionAtOffset(offset, direction)?.GetCharacterRect(direction) ?? new Rect(0, 0, 0, 0);
        }

        private static void ShowSide(
            Border background,
            Border divider,
            TextBlock lineNumberTextBlock,
            TextBlock textBlock,
            Run run,
            int? lineNumber,
            string text,
            DiffPalette palette,
            Brush lineBrush,
            Brush lineNumberBrush)
        {
            background.Background = lineNumber.HasValue ? lineBrush : palette.NoLine;
            divider.BorderBrush = palette.Divider;

            lineNumberTextBlock.Text = lineNumber?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            lineNumberTextBlock.Foreground = lineNumberBrush;

            textBlock.TextHighlighters.Clear();
            run.Text = text ?? string.Empty;
            textBlock.Foreground = palette.Text;
        }

        private static void Highlight(TextBlock textBlock, IList<DiffSpan> spans, Brush spanBrush, DiffSpan selection, Brush textBrush)
        {
            textBlock.TextHighlighters.Clear();

            var spanHighlighter = new TextHighlighter { Background = spanBrush, Foreground = textBrush };

            foreach (var span in spans ?? Array.Empty<DiffSpan>())
            {
                AddRange(spanHighlighter, span.Start, Math.Min(span.End, selection.Length == 0 ? span.End : selection.Start));
                if (selection.Length > 0) AddRange(spanHighlighter, Math.Max(span.Start, selection.End), span.End);
            }

            if (spanHighlighter.Ranges.Count > 0) textBlock.TextHighlighters.Add(spanHighlighter);

            if (selection.Length == 0) return;

            var selectionHighlighter = new TextHighlighter
            {
                Background = new SolidColorBrush(ThemeSettingsService.AppAccentColor),
                Foreground = new SolidColorBrush(Colors.White)
            };

            AddRange(selectionHighlighter, selection.Start, selection.End);
            textBlock.TextHighlighters.Add(selectionHighlighter);
        }

        private static void AddRange(TextHighlighter textHighlighter, int start, int end)
        {
            if (end > start) textHighlighter.Ranges.Add(new TextRange { StartIndex = start, Length = end - start });
        }

        private void Add(FrameworkElement element, int column, int columnSpan)
        {
            SetColumn(element, column);
            SetColumnSpan(element, columnSpan);
            Children.Add(element);
        }

        private static Border CreateDivider()
        {
            return new Border { BorderThickness = new Thickness(0, 0, 1, 0), IsHitTestVisible = false };
        }

        private static TextBlock CreateLineNumber()
        {
            return new TextBlock
            {
                FontFamily = TextFontFamily,
                FontSize = 12,
                LineHeight = LineHeight,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0, 10, 0),
                IsHitTestVisible = false
            };
        }

        private static TextBlock CreateText()
        {
            return new TextBlock
            {
                FontFamily = TextFontFamily,
                FontSize = 14,
                LineHeight = LineHeight,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(10, 0, 10, 0)
            };
        }
    }
}

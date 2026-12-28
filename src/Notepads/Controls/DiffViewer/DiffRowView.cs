namespace Notepads.Controls.DiffViewer
{
    using System.Collections.Generic;
    using System.Globalization;
    using Notepads.Services;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Documents;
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

        public DiffRowView()
        {
            MinHeight = LineHeight;
            Background = new SolidColorBrush(Windows.UI.Colors.Transparent);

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
        }

        public void Show(DiffRow row, DiffPalette palette)
        {
            var isChanged = row.ChangeIndex != DiffRow.NoChange;

            ShowSide(_leftBackground, _leftDivider, _leftLineNumber, _leftText, row.LeftLineNumber, row.LeftText, row.LeftSpans,
                palette, isChanged ? palette.RemovedLine : null, palette.RemovedText, isChanged ? palette.RemovedMark : palette.LineNumber);
            ShowSide(_rightBackground, _rightDivider, _rightLineNumber, _rightText, row.RightLineNumber, row.RightText, row.RightSpans,
                palette, isChanged ? palette.AddedLine : null, palette.AddedText, isChanged ? palette.AddedMark : palette.LineNumber);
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

        private static void ShowSide(
            Border background,
            Border divider,
            TextBlock lineNumberTextBlock,
            TextBlock textBlock,
            int? lineNumber,
            string text,
            IList<DiffSpan> spans,
            DiffPalette palette,
            Brush lineBrush,
            Brush spanBrush,
            Brush lineNumberBrush)
        {
            background.Background = lineNumber.HasValue ? lineBrush : palette.NoLine;
            divider.BorderBrush = palette.Divider;

            lineNumberTextBlock.Text = lineNumber?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            lineNumberTextBlock.Foreground = lineNumberBrush;

            textBlock.TextHighlighters.Clear();
            textBlock.Text = text ?? string.Empty;
            textBlock.Foreground = palette.Text;
            textBlock.SelectionHighlightColor = new SolidColorBrush(ThemeSettingsService.AppAccentColor);

            if (spans == null || spans.Count == 0) return;

            var textHighlighter = new TextHighlighter { Background = spanBrush, Foreground = palette.Text };

            foreach (var span in spans)
            {
                textHighlighter.Ranges.Add(new TextRange { StartIndex = span.Start, Length = span.Length });
            }

            textBlock.TextHighlighters.Add(textHighlighter);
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
                IsTextSelectionEnabled = true,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(10, 0, 10, 0)
            };
        }
    }
}

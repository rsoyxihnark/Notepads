namespace Notepads.Controls.TextEditor
{
    using System;
    using System.Collections.Generic;
    using Windows.Foundation;
    using Windows.UI.Text;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Media;
    using Notepads.Utilities;
    using Microsoft.Toolkit.Uwp.Helpers;

    public partial class TextEditorCore
    {
        private bool _displayLineNumbers;

        public bool DisplayLineNumbers
        {
            get => _displayLineNumbers;
            set
            {
                if (_displayLineNumbers != value)
                {
                    _displayLineNumbers = value;

                    if (value)
                    {
                        ShowLineNumbers();
                    }
                    else
                    {
                        HideLineNumbers();
                    }
                }
            }
        }

        private readonly IList<TextBlock> _renderedLineNumberBlocks = new List<TextBlock>();
        private readonly Dictionary<string, double> _minRequisiteIntegerTextRenderingWidthCache = new Dictionary<string, double>();
        private readonly SolidColorBrush _lineNumberDarkModeForegroundBrush = new SolidColorBrush("#99EEEEEE".ToColor());
        private readonly SolidColorBrush _lineNumberLightModeForegroundBrush = new SolidColorBrush("#99000000".ToColor());

        private void ShowLineNumbers()
        {
            if (!_loaded) return;

            ResetLineNumberCanvasClipping();
            UpdateLineNumbersRendering();

            UpdateLineHighlighterAndIndicator();
        }

        private void HideLineNumbers()
        {
            if (!_loaded) return;

            foreach (var lineNumberBlock in _renderedLineNumberBlocks)
            {
                lineNumberBlock.Visibility = Visibility.Collapsed;
            }

            _lineNumberGrid.BorderThickness = new Thickness(0, 0, 0, 0);
            _lineNumberGrid.Margin = new Thickness(0, 0, 0, 0);
            _lineNumberGrid.Width = .0f;

            UpdateLineHighlighterAndIndicator();
        }

        private void OnLineNumberGridSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ResetLineNumberCanvasClipping();
        }

        private void ResetLineNumberCanvasClipping()
        {
            if (!_loaded || !DisplayLineNumbers) return;

            _lineNumberGrid.Margin = new Thickness(0, 0, (-1 * Padding.Left) + 1, 0);
            _lineNumberGrid.Clip = new RectangleGeometry
            {
                Rect = new Rect(
                    0,
                    Padding.Top,
                    _lineNumberGrid.ActualWidth,
                    Math.Clamp(_lineNumberGrid.ActualHeight - (Padding.Top + Padding.Bottom), .0f, Double.PositiveInfinity))
            };
        }

        private void UpdateLineNumbersRendering()
        {
            if (!_loaded || !DisplayLineNumbers) return;

            var startRange = Document.GetRangeFromPoint(
                new Point(_contentScrollViewer.HorizontalOffset, _contentScrollViewer.VerticalOffset),
                PointOptions.ClientCoordinates);

            var endRange = Document.GetRangeFromPoint(
                new Point(_contentScrollViewer.HorizontalOffset + _contentScrollViewer.ViewportWidth,
                    _contentScrollViewer.VerticalOffset + _contentScrollViewer.ViewportHeight),
                PointOptions.ClientCoordinates);

            var document = GetDocumentLinesCache();

            Dictionary<int, Rect> lineNumberTextRenderingPositions = CalculateLineNumberTextRenderingPositions(document, startRange, endRange);

            var minLineNumberTextRenderingWidth = CalculateMinimumRequisiteIntegerTextRenderingWidth(FontFamily,
                FontSize, (document.Length - 1).ToString().Length);

            RenderLineNumbersInternal(lineNumberTextRenderingPositions, minLineNumberTextRenderingWidth);
        }

        private double CalculateMinimumRequisiteIntegerTextRenderingWidth(FontFamily fontFamily, double fontSize, int numberTextLength)
        {
            var cacheKey = $"{fontFamily.Source}-{(int)fontSize}-{numberTextLength}";

            if (_minRequisiteIntegerTextRenderingWidthCache.ContainsKey(cacheKey))
            {
                return _minRequisiteIntegerTextRenderingWidthCache[cacheKey];
            }

            double minRequisiteWidth = 0;

            for (int i = 0; i < 10; i++)
            {
                var str = new string((char)('0' + i), numberTextLength);
                var width = FontUtility.GetTextSize(fontFamily, fontSize, str).Width;
                if (width > minRequisiteWidth)
                {
                    minRequisiteWidth = width;
                }
            }

            _minRequisiteIntegerTextRenderingWidthCache[cacheKey] = minRequisiteWidth;
            return minRequisiteWidth;
        }

        private Dictionary<int, Rect> CalculateLineNumberTextRenderingPositions(string[] lines, ITextRange startRange, ITextRange endRange)
        {
            var lineRects = new Dictionary<int, Rect>();
            var firstLineIndex = Math.Max(0, FindDocumentLineIndex(startRange.StartPosition) - 1);

            for (int i = firstLineIndex; i < lines.Length - 1; i++)
            {
                var line = lines[i];
                var offset = _documentLineStartOffsets[i];

                if (offset + line.Length + 1 >= startRange.StartPosition && offset <= endRange.EndPosition)
                {
                    Document.GetRange(offset, offset + line.Length)
                        .GetRect(PointOptions.ClientCoordinates, out var rect, out _);

                    lineRects[i + 1] = rect;
                }
                else if (offset > endRange.EndPosition)
                {
                    break;
                }
            }

            return lineRects;
        }

        private void RenderLineNumbersInternal(Dictionary<int, Rect> lineNumberTextRenderingPositions, double minLineNumberTextRenderingWidth)
        {
            var padding = FontSize / 2;
            var lineNumberPadding = new Thickness(padding, 2, padding + 2, 2);
            var lineHeight = GetSingleLineHeight();
            var lineNumberTextBlockHeight = lineHeight + Padding.Top + lineNumberPadding.Top;
            var lineNumberForeground = (ActualTheme == ElementTheme.Dark)
                ? _lineNumberDarkModeForegroundBrush
                : _lineNumberLightModeForegroundBrush;

            var numOfReusableLineNumberBlocks = _renderedLineNumberBlocks.Count;

            foreach (var (lineNumber, rect) in lineNumberTextRenderingPositions)
            {
                var margin = new Thickness(lineNumberPadding.Left,
                    rect.Top + lineNumberPadding.Top + Padding.Top,
                    lineNumberPadding.Right,
                    lineNumberPadding.Bottom);

                if (numOfReusableLineNumberBlocks > 0)
                {
                    var index = numOfReusableLineNumberBlocks - 1;
                    _renderedLineNumberBlocks[index].Text = lineNumber.ToString();
                    _renderedLineNumberBlocks[index].Margin = margin;
                    _renderedLineNumberBlocks[index].Height = lineNumberTextBlockHeight;
                    _renderedLineNumberBlocks[index].Width = minLineNumberTextRenderingWidth;
                    _renderedLineNumberBlocks[index].Visibility = Visibility.Visible;
                    _renderedLineNumberBlocks[index].Foreground = lineNumberForeground;

                    numOfReusableLineNumberBlocks--;
                }
                else
                {
                    var lineNumberBlock = new TextBlock()
                    {
                        Text = lineNumber.ToString(),
                        Height = lineNumberTextBlockHeight,
                        Width = minLineNumberTextRenderingWidth,
                        Margin = margin,
                        TextAlignment = TextAlignment.Right,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        HorizontalTextAlignment = TextAlignment.Right,
                        Foreground = lineNumberForeground
                    };

                    _lineNumberCanvas.Children.Add(lineNumberBlock);
                    _renderedLineNumberBlocks.Add(lineNumberBlock);
                }
            }

            for (int i = 0; i < numOfReusableLineNumberBlocks; i++)
            {
                _renderedLineNumberBlocks[i].Visibility = Visibility.Collapsed;
            }

            _lineNumberGrid.BorderThickness = new Thickness(0, 0, 0.08 * lineHeight, 0);
            _lineNumberGrid.Width = lineNumberPadding.Left + minLineNumberTextRenderingWidth + lineNumberPadding.Right;
        }
    }
}
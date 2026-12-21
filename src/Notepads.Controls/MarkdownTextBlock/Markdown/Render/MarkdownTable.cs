// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Windows.Foundation;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Media;
    using Windows.UI.Xaml.Shapes;

    internal class MarkdownTable : Panel
    {
        private readonly int _columnCount;
        private readonly int _rowCount;
        private readonly double _borderThickness;
        private double[] _columnWidths;
        private double[] _rowHeights;

        public MarkdownTable(int columnCount, int rowCount, double borderThickness, Brush borderBrush)
        {
            _columnCount = columnCount;
            _rowCount = rowCount;
            _borderThickness = borderThickness;
            for (int col = 0; col < columnCount + 1; col++)
            {
                Children.Add(new Rectangle { Fill = borderBrush });
            }

            for (int row = 0; row < rowCount + 1; row++)
            {
                Children.Add(new Rectangle { Fill = borderBrush });
            }
        }

        private IEnumerable<FrameworkElement> ContentChildren
        {
            get
            {
                for (int i = _columnCount + _rowCount + 2; i < Children.Count; i++)
                {
                    yield return (FrameworkElement)Children[i];
                }
            }
        }

        private IEnumerable<Rectangle> VerticalLines
        {
            get
            {
                for (int i = 0; i < _columnCount + 1; i++)
                {
                    yield return (Rectangle)Children[i];
                }
            }
        }

        private IEnumerable<Rectangle> HorizontalLines
        {
            get
            {
                for (int i = _columnCount + 1; i < _columnCount + _rowCount + 2; i++)
                {
                    yield return (Rectangle)Children[i];
                }
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var naturalColumnWidths = new double[_columnCount];
            foreach (var child in ContentChildren)
            {
                var columnIndex = Grid.GetColumn(child);
                child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                naturalColumnWidths[columnIndex] = Math.Max(naturalColumnWidths[columnIndex], child.DesiredSize.Width);
            }

            var remainingContentWidth = availableSize.Width - ((_columnCount + 1) * _borderThickness);
            _columnWidths = new double[_columnCount];
            int remainingColumnCount = _columnCount;
            while (remainingColumnCount > 0)
            {
                double fairWidth = Math.Max(0, remainingContentWidth / remainingColumnCount);

                bool recalculationNeeded = false;
                for (int i = 0; i < _columnCount; i++)
                {
                    if (_columnWidths[i] == 0 && naturalColumnWidths[i] < fairWidth)
                    {
                        _columnWidths[i] = naturalColumnWidths[i];
                        remainingColumnCount--;
                        remainingContentWidth -= _columnWidths[i];
                        recalculationNeeded = true;
                    }
                }

                if (recalculationNeeded == false)
                {
                    for (int i = 0; i < _columnCount; i++)
                    {
                        if (_columnWidths[i] == 0)
                        {
                            _columnWidths[i] = fairWidth;
                        }
                    }

                    break;
                }
            }

            _rowHeights = new double[_rowCount];
            foreach (var child in ContentChildren)
            {
                var columnIndex = Grid.GetColumn(child);
                var rowIndex = Grid.GetRow(child);
                child.Measure(new Size(_columnWidths[columnIndex], double.PositiveInfinity));
                _rowHeights[rowIndex] = Math.Max(_rowHeights[rowIndex], child.DesiredSize.Height);
            }

            return new Size(
                _columnWidths.Sum() + (_borderThickness * (_columnCount + 1)),
                _rowHeights.Sum() + ((_rowCount + 1) * _borderThickness));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_columnWidths == null || _rowHeights == null)
            {
                throw new InvalidOperationException("Expected Measure to be called first.");
            }

            foreach (var child in ContentChildren)
            {
                var columnIndex = Grid.GetColumn(child);
                var rowIndex = Grid.GetRow(child);

                var rect = new Rect(0, 0, 0, 0)
                {
                    X = _borderThickness
                };

                for (int col = 0; col < columnIndex; col++)
                {
                    rect.X += _borderThickness + _columnWidths[col];
                }

                rect.Y = _borderThickness;
                for (int row = 0; row < rowIndex; row++)
                {
                    rect.Y += _borderThickness + _rowHeights[row];
                }

                rect.Width = _columnWidths[columnIndex];
                rect.Height = _rowHeights[rowIndex];
                child.Arrange(rect);
            }

            {
                int colIndex = 0;
                double x = 0;
                foreach (var borderLine in VerticalLines)
                {
                    borderLine.Arrange(new Rect(x, 0, _borderThickness, finalSize.Height));
                    if (colIndex >= _columnWidths.Length)
                    {
                        break;
                    }

                    x += _borderThickness + _columnWidths[colIndex];
                    colIndex++;
                }
            }

            {
                int rowIndex = 0;
                double y = 0;
                foreach (var borderLine in HorizontalLines)
                {
                    borderLine.Arrange(new Rect(0, y, finalSize.Width, _borderThickness));
                    if (rowIndex >= _rowHeights.Length)
                    {
                        break;
                    }

                    y += _borderThickness + _rowHeights[rowIndex];
                    rowIndex++;
                }
            }

            return finalSize;
        }
    }
}
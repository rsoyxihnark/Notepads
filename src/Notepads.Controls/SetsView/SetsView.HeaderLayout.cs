// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Windows.Foundation;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;

    public partial class SetsView
    {
        private const double PreferredSetWidth = 210;
        private const double SetWidthAroundHeader = 48;
        private const double MinDragAreaWidth = 60;

        private readonly TextBlock _headerMeasureTextBlock = new TextBlock();

        private static double GetOriginalWidth(SetsViewItem obj)
        {
            return (double)obj.GetValue(OriginalWidthProperty);
        }

        private static void SetOriginalWidth(SetsViewItem obj, double value)
        {
            obj.SetValue(OriginalWidthProperty, value);
        }

        private static readonly DependencyProperty OriginalWidthProperty =
            DependencyProperty.RegisterAttached("OriginalWidth", typeof(double), typeof(SetsView), new PropertyMetadata(null));

        private static void OnLayoutEffectingPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (sender is SetsView setsView && setsView._hasLoaded)
            {
                setsView.SetsView_SizeChanged(setsView, null);
            }
        }

        private void SetsView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_hasLoaded && _setsViewContainer != null)
            {
                var taken = _setsViewContainer.ColumnDefinitions.Sum(cd => GetIgnoreColumn(cd) ? 0 : cd.ActualWidth);

                var setc = _setsViewContainer.ColumnDefinitions.FirstOrDefault(cd => GetConstrainColumn(cd));
                if (setc != null)
                {
                    var available = ActualWidth - taken;
                    var required = 0.0;
                    var minsetwidth = double.MaxValue;

                    if (SetsWidthBehavior == SetsWidthMode.Actual)
                    {
                        if (_setsScroller != null)
                        {
                            required = _setsScroller.ExtentWidth;
                        }

                        foreach (var item in Items)
                        {
                            if (!(ContainerFromItem(item) is SetsViewItem set))
                            {
                                continue;
                            }

                            if (set.ReadLocalValue(OriginalWidthProperty) != DependencyProperty.UnsetValue)
                            {
                                set.Width = GetOriginalWidth(set);
                            }
                        }
                    }
                    else if (available > 0)
                    {
                        var equalWidths = SetsWidthBehavior == SetsWidthMode.Equal ? GetEqualWidths(available) : null;

                        foreach (var item in Items)
                        {
                            if (!(ContainerFromItem(item) is SetsViewItem set))
                            {
                                continue;
                            }

                            minsetwidth = Math.Min(minsetwidth, set.MinWidth);

                            double width = double.NaN;

                            switch (SetsWidthBehavior)
                            {
                                case SetsWidthMode.Equal:
                                    width = ProvideEqualWidth(set, available, equalWidths);
                                    break;
                                case SetsWidthMode.Compact:
                                    width = ProvideCompactWidth(set);
                                    break;
                            }

                            if (set.ReadLocalValue(OriginalWidthProperty) == DependencyProperty.UnsetValue)
                            {
                                SetOriginalWidth(set, set.Width);
                            }

                            if (width > double.Epsilon)
                            {
                                set.Width = width;
                                required += Math.Max(Math.Min(width, set.MaxWidth), set.MinWidth);
                            }
                            else
                            {
                                set.Width = GetOriginalWidth(set);
                                required += set.ActualWidth;
                            }
                        }
                    }
                    else
                    {
                        available = 0.0;

                        foreach (var item in Items)
                        {
                            if (!(ContainerFromItem(item) is SetsViewItem set))
                            {
                                continue;
                            }

                            minsetwidth = Math.Min(minsetwidth, set.MinWidth);
                        }
                    }

                    if (!(minsetwidth < double.MaxValue))
                    {
                        minsetwidth = 0.0;
                    }

                    if (available > minsetwidth)
                    {
                        setc.MaxWidth = available;
                    }

                    if (available <= minsetwidth || Math.Abs(available - minsetwidth) < double.Epsilon)
                    {
                        setc.Width = new GridLength(minsetwidth);
                    }
                    else if (required >= available)
                    {
                        setc.Width = new GridLength(available);
                    }
                    else
                    {
                        setc.Width = GridLength.Auto;
                    }
                }
                UpdateScrollViewerShadows();
                UpdateScrollViewerNavigateButtons();
                UpdateSetSeparators();
            }
        }

        private Dictionary<SetsViewItem, double> GetEqualWidths(double availableWidth)
        {
            var sets = Items.Select(item => ContainerFromItem(item)).OfType<SetsViewItem>().ToList();

            if (sets.Count == 0) return new Dictionary<SetsViewItem, double>();

            var headerWidths = sets.Select(GetWidthForWholeHeader).ToList();
            var minWidth = sets.Max(set => set.MinWidth);
            var maxWidth = Math.Max(sets.Max(set => set.MaxWidth), minWidth);
            var widths = SetsWidthCalculator.GetWidths(headerWidths, availableWidth - MinDragAreaWidth, minWidth, PreferredSetWidth, maxWidth);

            if (widths.Any(width => width < PreferredSetWidth))
            {
                widths = SetsWidthCalculator.GetWidths(headerWidths, availableWidth, minWidth, PreferredSetWidth, maxWidth);
            }

            return sets.Zip(widths, (set, width) => new { set, width }).ToDictionary(pair => pair.set, pair => Math.Floor(pair.width));
        }

        private double GetWidthForWholeHeader(SetsViewItem set)
        {
            _headerMeasureTextBlock.FontFamily = set.FontFamily;
            _headerMeasureTextBlock.FontSize = set.FontSize;
            _headerMeasureTextBlock.FontWeight = set.FontWeight;
            _headerMeasureTextBlock.Text = set.Header as string ?? string.Empty;
            _headerMeasureTextBlock.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return Math.Ceiling(_headerMeasureTextBlock.DesiredSize.Width) + SetWidthAroundHeader;
        }

        private double ProvideEqualWidth(SetsViewItem set, double availableWidth, IDictionary<SetsViewItem, double> equalWidths)
        {
            if (double.IsNaN(SelectedSetWidth))
            {
                return equalWidths.TryGetValue(set, out var width) ? width : set.MinWidth;
            }
            else if (Items.Count() <= 1)
            {
                return Math.Min(SelectedSetWidth, availableWidth);
            }
            else
            {
                var width = (availableWidth - SelectedSetWidth) / (Items.Count - 1);

                if (width < set.MinWidth)
                {
                    width = set.MinWidth;
                }
                else if (width > SelectedSetWidth)
                {
                    width = SelectedSetWidth;
                }

                return set.IsSelected
                    ? Math.Min(SelectedSetWidth, availableWidth)
                    : width;
            }
        }

        private double ProvideCompactWidth(SetsViewItem set)
        {
            if (set.IsSelected && !double.IsNaN(SelectedSetWidth))
            {
                return SelectedSetWidth;
            }

            return set.MinWidth;
        }
    }
}
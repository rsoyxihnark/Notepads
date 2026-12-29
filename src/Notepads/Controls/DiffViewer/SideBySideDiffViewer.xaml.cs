namespace Notepads.Controls.DiffViewer
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Toolkit.Uwp.UI;
    using Notepads.Commands;
    using Notepads.Extensions;
    using Notepads.Services;
    using Notepads.Utilities;
    using Windows.ApplicationModel.DataTransfer;
    using Windows.ApplicationModel.Resources;
    using Windows.System;
    using Windows.UI;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Controls.Primitives;
    using Windows.UI.Xaml.Input;
    using Windows.UI.Xaml.Media;
    using Windows.UI.Xaml.Shapes;

    public sealed partial class SideBySideDiffViewer : UserControl, ISideBySideDiffViewer, IDisposable
    {
        public event EventHandler OnCloseEvent;

        public event EventHandler<TextMerge> MergeRequested;

        private const int RowsAboveChange = 3;
        private const double MinOverviewMarkHeight = 3;
        private const double MinWidthForLineCounts = 900;

        private readonly ResourceLoader _resourceLoader = ResourceLoader.GetForCurrentView();

        private readonly ICommandHandler<KeyRoutedEventArgs> _keyboardCommandHandler;

        private readonly string _defaultLeftTitle;
        private readonly string _defaultRightTitle;

        private readonly Rectangle _visiblePart = new Rectangle { IsHitTestVisible = false };

        private readonly DiffTextSelection _selection = new DiffTextSelection();

        private CancellationTokenSource _cancellationTokenSource;

        private DiffPalette _palette = new DiffPalette(ThemeSettingsService.ThemeMode);
        private TextDiff _diff;
        private int _currentChange = DiffRow.NoChange;
        private bool _canMergeIntoLeft;
        private ScrollViewer _rowsScrollViewer;
        private MiddleClickScroller _middleClickScroller;
        private DiffMouseSelection _mouseSelection;

        public SideBySideDiffViewer()
        {
            InitializeComponent();

            _defaultLeftTitle = LeftTitle.Text;
            _defaultRightTitle = RightTitle.Text;

            _keyboardCommandHandler = GetKeyboardCommandHandler();

            ToolTipService.SetToolTip(LeftCopyButton, _resourceLoader.GetString("DiffViewer_CopyButton_ToolTip"));
            ToolTipService.SetToolTip(RightCopyButton, _resourceLoader.GetString("DiffViewer_CopyButton_ToolTip"));
            ToolTipService.SetToolTip(MergeIntoRightButton, _resourceLoader.GetString("DiffViewer_MergeIntoRightButton_ToolTip"));
            ToolTipService.SetToolTip(MergeIntoLeftButton, _resourceLoader.GetString("DiffViewer_MergeIntoLeftButton_ToolTip"));

            ThemeSettingsService.OnAccentColorChanged += ThemeSettingsService_OnAccentColorChanged;

            DismissButton.Click += DismissButton_OnClick;
            LeftCopyButton.Click += LeftCopyButton_OnClick;
            RightCopyButton.Click += RightCopyButton_OnClick;
            PreviousChangeButton.Click += PreviousChangeButton_OnClick;
            NextChangeButton.Click += NextChangeButton_OnClick;
            MergeIntoRightButton.Click += MergeIntoRightButton_OnClick;
            MergeIntoLeftButton.Click += MergeIntoLeftButton_OnClick;
            RowsListView.ContainerContentChanging += RowsListView_OnContainerContentChanging;
            RowsListView.ItemClick += RowsListView_OnItemClick;
            RowsListView.ContextFlyout = CreateContextFlyout();
            _selection.Changed += Selection_OnChanged;
            OverviewCanvas.SizeChanged += OverviewCanvas_OnSizeChanged;
            OverviewCanvas.PointerPressed += OverviewCanvas_OnPointerPressed;
            OverviewCanvas.PointerMoved += OverviewCanvas_OnPointerMoved;
            KeyDown += OnKeyDown;
            SizeChanged += OnSizeChanged;
            Loaded += SideBySideDiffViewer_Loaded;
        }

        public void Dispose()
        {
            StopRenderingAndClearCache();

            ThemeSettingsService.OnAccentColorChanged -= ThemeSettingsService_OnAccentColorChanged;

            DismissButton.Click -= DismissButton_OnClick;
            LeftCopyButton.Click -= LeftCopyButton_OnClick;
            RightCopyButton.Click -= RightCopyButton_OnClick;
            PreviousChangeButton.Click -= PreviousChangeButton_OnClick;
            NextChangeButton.Click -= NextChangeButton_OnClick;
            MergeIntoRightButton.Click -= MergeIntoRightButton_OnClick;
            MergeIntoLeftButton.Click -= MergeIntoLeftButton_OnClick;
            RowsListView.ContainerContentChanging -= RowsListView_OnContainerContentChanging;
            RowsListView.ItemClick -= RowsListView_OnItemClick;
            _selection.Changed -= Selection_OnChanged;
            OverviewCanvas.SizeChanged -= OverviewCanvas_OnSizeChanged;
            OverviewCanvas.PointerPressed -= OverviewCanvas_OnPointerPressed;
            OverviewCanvas.PointerMoved -= OverviewCanvas_OnPointerMoved;
            KeyDown -= OnKeyDown;
            SizeChanged -= OnSizeChanged;
            Loaded -= SideBySideDiffViewer_Loaded;

            if (_rowsScrollViewer != null)
            {
                _rowsScrollViewer.ViewChanged -= RowsScrollViewer_OnViewChanged;
                _mouseSelection.Dispose();
                _middleClickScroller.Dispose();
            }
        }

        private void SideBySideDiffViewer_Loaded(object sender, RoutedEventArgs e)
        {
            if (_rowsScrollViewer == null)
            {
                RowsListView.ApplyTemplate();
                _rowsScrollViewer = RowsListView.FindDescendant<ScrollViewer>();

                if (_rowsScrollViewer != null)
                {
                    _rowsScrollViewer.ViewChanged += RowsScrollViewer_OnViewChanged;
                    _middleClickScroller = new MiddleClickScroller(_rowsScrollViewer);
                    _mouseSelection = new DiffMouseSelection(this, RowsListView, _rowsScrollViewer, _selection, _middleClickScroller);
                }
            }

            Focus();
        }

        private async void ThemeSettingsService_OnAccentColorChanged(object sender, Color color)
        {
            await Dispatcher.CallOnUIThreadAsync(ShowLoadedRows);
        }

        private MenuFlyout CreateContextFlyout()
        {
            var copyItem = new MenuFlyoutItem
            {
                Icon = new SymbolIcon(Symbol.Copy),
                Text = _resourceLoader.GetString("TextEditor_ContextFlyout_CopyButtonDisplayText")
            };
            copyItem.Click += (sender, args) => CopyText(_selection.GetText());

            var selectAllItem = new MenuFlyoutItem
            {
                Icon = new SymbolIcon(Symbol.SelectAll),
                Text = _resourceLoader.GetString("TextEditor_ContextFlyout_SelectAllButtonDisplayText")
            };
            selectAllItem.Click += (sender, args) => _selection.SelectAll();

            var contextFlyout = new MenuFlyout { Items = { copyItem, selectAllItem } };
            contextFlyout.Opening += (sender, args) => copyItem.IsEnabled = !_selection.IsEmpty;
            return contextFlyout;
        }

        private KeyboardCommandHandler GetKeyboardCommandHandler()
        {
            return new KeyboardCommandHandler(new List<IKeyboardCommand<KeyRoutedEventArgs>>
            {
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.Escape, (args) => Close()),
                new KeyboardCommand<KeyRoutedEventArgs>(false, true, false, VirtualKey.D, (args) => Close()),
                new KeyboardCommand<KeyRoutedEventArgs>(true, false, false, VirtualKey.C, (args) => CopyText(_selection.GetText())),
                new KeyboardCommand<KeyRoutedEventArgs>(true, false, false, VirtualKey.A, (args) => _selection.SelectAll()),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.Up, (args) => ScrollBy(-60)),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.Down, (args) => ScrollBy(60)),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.PageUp, (args) => ScrollBy(-RowsListView.ActualHeight)),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.PageDown, (args) => ScrollBy(RowsListView.ActualHeight)),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.Home, (args) => ScrollToRow(0)),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.End, (args) => ScrollToRow(int.MaxValue)),
            });
        }

        private void OnKeyDown(object sender, KeyRoutedEventArgs args)
        {
            var result = _keyboardCommandHandler.Handle(args);
            if (result.ShouldHandle)
            {
                args.Handled = true;
            }
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            var lineCountVisibility = e.NewSize.Width < MinWidthForLineCounts ? Visibility.Collapsed : Visibility.Visible;
            LeftLineCount.Visibility = lineCountVisibility;
            RightLineCount.Visibility = lineCountVisibility;
        }

        public void Focus()
        {
            Focus(FocusState.Programmatic);
        }

        public void SetTitles(string left, string right)
        {
            LeftTitle.Text = left ?? _defaultLeftTitle;
            RightTitle.Text = right ?? _defaultRightTitle;
        }

        public void StopRenderingAndClearCache()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = null;
            _diff = null;
            _currentChange = DiffRow.NoChange;
            _mouseSelection?.Stop();
            _selection.Reset(Array.Empty<DiffRow>());
            RowsListView.ItemsSource = null;
            UpdateHeader();
            UpdateChangeBar();
            DrawOverview();
        }

        public async void RenderDiff(string left, string right, ElementTheme theme, bool canMergeIntoLeft)
        {
            _cancellationTokenSource?.Cancel();
            _canMergeIntoLeft = canMergeIntoLeft;

            if (_palette.Theme != theme)
            {
                _palette = new DiffPalette(theme);
                ShowLoadedRows();
                DrawOverview();
            }

            if (_diff != null &&
                string.Equals(_diff.LeftText, left, StringComparison.Ordinal) &&
                string.Equals(_diff.RightText, right, StringComparison.Ordinal))
            {
                UpdateChangeBar();
                return;
            }

            var cancellationTokenSource = new CancellationTokenSource();
            _cancellationTokenSource = cancellationTokenSource;

            if (_diff == null) ChangePosition.Text = _resourceLoader.GetString("DiffViewer_ChangePosition_Comparing");

            var diff = await Task.Run(() => TextDiff.Create(left, right));

            if (cancellationTokenSource.IsCancellationRequested) return;

            ShowDiff(diff);
        }

        private void ShowDiff(TextDiff diff)
        {
            var firstVisibleRow = GetFirstVisibleRow();

            _diff = diff;
            _currentChange = diff.Changes.Count == 0 ? DiffRow.NoChange : Math.Min(Math.Max(_currentChange, 0), diff.Changes.Count - 1);

            _mouseSelection?.Stop();
            _selection.Reset(diff.Rows);
            RowsListView.ItemsSource = diff.Rows;

            UpdateHeader();
            UpdateChangeBar();
            DrawOverview();

            RowsListView.UpdateLayout();

            if (_currentChange == DiffRow.NoChange)
            {
                ScrollToRow(firstVisibleRow);
            }
            else
            {
                ScrollToCurrentChange();
            }
        }

        private void UpdateHeader()
        {
            LeftRemovedLines.Text = GetCountText("DiffViewer_RemovalCount", _diff?.RemovedLineCount ?? 0);
            RightAddedLines.Text = GetCountText("DiffViewer_AdditionCount", _diff?.AddedLineCount ?? 0);
            LeftLineCount.Text = GetCountText("DiffViewer_LineCount", _diff?.LeftLineCount ?? 0);
            RightLineCount.Text = GetCountText("DiffViewer_LineCount", _diff?.RightLineCount ?? 0);
        }

        private string GetCountText(string resourceName, int count)
        {
            var format = _resourceLoader.GetString(count == 1 ? $"{resourceName}_Singular" : $"{resourceName}_Plural");
            return string.Format(format, count.ToString("N0", CultureInfo.CurrentCulture));
        }

        private void UpdateChangeBar()
        {
            var changeCount = _diff?.Changes.Count ?? 0;
            var hasCurrentChange = _currentChange != DiffRow.NoChange;

            ChangePosition.Text = hasCurrentChange
                ? string.Format(_resourceLoader.GetString("DiffViewer_ChangePosition"),
                    (_currentChange + 1).ToString("N0", CultureInfo.CurrentCulture),
                    changeCount.ToString("N0", CultureInfo.CurrentCulture))
                : _resourceLoader.GetString("DiffViewer_ChangePosition_NoDifferences");

            PreviousChangeButton.IsEnabled = _currentChange > 0;
            NextChangeButton.IsEnabled = hasCurrentChange && _currentChange < changeCount - 1;
            MergeIntoRightButton.IsEnabled = hasCurrentChange;
            MergeIntoLeftButton.IsEnabled = hasCurrentChange;
            MergeIntoLeftButton.Visibility = _canMergeIntoLeft ? Visibility.Visible : Visibility.Collapsed;
        }

        private void GoToChange(int change, bool scroll)
        {
            if (_diff == null || change < 0 || change >= _diff.Changes.Count) return;

            _currentChange = change;
            UpdateChangeBar();
            ShowLoadedRows();

            if (scroll) ScrollToCurrentChange();

            Focus();
        }

        private void ScrollToCurrentChange()
        {
            ScrollToRow(_diff.Changes[_currentChange].FirstRow - RowsAboveChange);
        }

        private void ScrollToRow(int row)
        {
            if (_diff == null || _diff.Rows.Count == 0) return;
            RowsListView.ScrollIntoView(_diff.Rows[Math.Max(0, Math.Min(row, _diff.Rows.Count - 1))], ScrollIntoViewAlignment.Leading);
        }

        private void ScrollBy(double distance)
        {
            if (_rowsScrollViewer == null) return;
            _rowsScrollViewer.ChangeView(null, _rowsScrollViewer.VerticalOffset + distance, null);
        }

        private int GetFirstVisibleRow()
        {
            return RowsListView.ItemsPanelRoot is ItemsStackPanel panel ? Math.Max(panel.FirstVisibleIndex, 0) : 0;
        }

        private void RowsListView_OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
        {
            args.Handled = true;

            if (args.InRecycleQueue) return;

            ShowRow(args.ItemContainer, args.Item as DiffRow, args.ItemIndex);
        }

        private void ShowLoadedRows()
        {
            if (_diff == null || !(RowsListView.ItemsPanelRoot is ItemsStackPanel panel) || panel.FirstCacheIndex < 0) return;

            for (var i = panel.FirstCacheIndex; i <= panel.LastCacheIndex && i < _diff.Rows.Count; i++)
            {
                ShowRow(RowsListView.ContainerFromIndex(i) as SelectorItem, _diff.Rows[i], i);
            }
        }

        private void ShowRow(SelectorItem container, DiffRow row, int index)
        {
            if (_diff == null || row == null || !(container?.ContentTemplateRoot is DiffRowView rowView)) return;

            rowView.Show(row, _palette, _selection.GetSpan(index, isLeft: true), _selection.GetSpan(index, isLeft: false));

            if (row.ChangeIndex == DiffRow.NoChange || row.ChangeIndex != _currentChange)
            {
                rowView.ShowCurrentChangeFrame(false, false, false);
                return;
            }

            var change = _diff.Changes[row.ChangeIndex];
            rowView.ShowCurrentChangeFrame(true, index == change.FirstRow, index == change.FirstRow + change.RowCount - 1);
        }

        private void Selection_OnChanged(object sender, EventArgs e)
        {
            if (!(RowsListView.ItemsPanelRoot is ItemsStackPanel panel) || panel.FirstCacheIndex < 0) return;

            for (var i = panel.FirstCacheIndex; i <= panel.LastCacheIndex; i++)
            {
                if ((RowsListView.ContainerFromIndex(i) as SelectorItem)?.ContentTemplateRoot is DiffRowView rowView)
                {
                    rowView.ShowSelection(_selection.GetSpan(i, isLeft: true), _selection.GetSpan(i, isLeft: false));
                }
            }
        }

        private void RowsListView_OnItemClick(object sender, ItemClickEventArgs e)
        {
            if (e.ClickedItem is DiffRow row && row.ChangeIndex != DiffRow.NoChange)
            {
                GoToChange(row.ChangeIndex, scroll: false);
            }
        }

        private void RowsScrollViewer_OnViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            UpdateVisiblePart();
        }

        private void DrawOverview()
        {
            OverviewCanvas.Children.Clear();

            if (_diff == null || _diff.Rows.Count == 0 || OverviewCanvas.ActualHeight <= 0) return;

            DrawOverviewMarks(change => change.LeftLineCount > 0, _palette.RemovedMark, 0);
            DrawOverviewMarks(change => change.RightLineCount > 0, _palette.AddedMark, OverviewCanvas.ActualWidth / 2);

            _visiblePart.Fill = _palette.VisiblePart;
            _visiblePart.Width = OverviewCanvas.ActualWidth;
            OverviewCanvas.Children.Add(_visiblePart);
            UpdateVisiblePart();
        }

        private void DrawOverviewMarks(Func<DiffChange, bool> isShown, Brush brush, double left)
        {
            var rowHeight = OverviewCanvas.ActualHeight / _diff.Rows.Count;
            Rectangle lastMark = null;
            var lastTop = 0.0;
            var lastBottom = 0.0;

            foreach (var change in _diff.Changes)
            {
                if (!isShown(change)) continue;

                var top = Math.Min(change.FirstRow * rowHeight, OverviewCanvas.ActualHeight - MinOverviewMarkHeight);
                var bottom = Math.Max(top + MinOverviewMarkHeight, (change.FirstRow + change.RowCount) * rowHeight);

                if (lastMark != null && top <= lastBottom)
                {
                    lastBottom = Math.Max(bottom, lastBottom);
                    lastMark.Height = lastBottom - lastTop;
                    continue;
                }

                lastMark = new Rectangle
                {
                    Width = OverviewCanvas.ActualWidth / 2,
                    Height = bottom - top,
                    Fill = brush,
                    IsHitTestVisible = false
                };
                lastTop = top;
                lastBottom = bottom;

                Canvas.SetLeft(lastMark, left);
                Canvas.SetTop(lastMark, top);
                OverviewCanvas.Children.Add(lastMark);
            }
        }

        private void UpdateVisiblePart()
        {
            if (_diff == null || _diff.Rows.Count == 0 || !(RowsListView.ItemsPanelRoot is ItemsStackPanel panel) || panel.FirstVisibleIndex < 0) return;

            var rowHeight = OverviewCanvas.ActualHeight / _diff.Rows.Count;
            _visiblePart.Height = Math.Max((panel.LastVisibleIndex - panel.FirstVisibleIndex + 1) * rowHeight, MinOverviewMarkHeight);
            Canvas.SetTop(_visiblePart, panel.FirstVisibleIndex * rowHeight);
        }

        private void OverviewCanvas_OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            DrawOverview();
        }

        private void OverviewCanvas_OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            OverviewCanvas.CapturePointer(e.Pointer);
            ScrollToOverviewPosition(e);
            e.Handled = true;
        }

        private void OverviewCanvas_OnPointerMoved(object sender, PointerRoutedEventArgs e)
        {
            if (e.GetCurrentPoint(OverviewCanvas).Properties.IsLeftButtonPressed) ScrollToOverviewPosition(e);
        }

        private void ScrollToOverviewPosition(PointerRoutedEventArgs e)
        {
            if (_diff == null || OverviewCanvas.ActualHeight <= 0) return;

            var visibleRowCount = RowsListView.ItemsPanelRoot is ItemsStackPanel panel ? panel.LastVisibleIndex - panel.FirstVisibleIndex : 0;
            var row = (int)(e.GetCurrentPoint(OverviewCanvas).Position.Y / OverviewCanvas.ActualHeight * _diff.Rows.Count);
            ScrollToRow(row - (visibleRowCount / 2));
        }

        private void RequestMerge(bool isIntoLeft)
        {
            if (_diff == null || _currentChange == DiffRow.NoChange) return;

            var merge = _diff.GetMerge(_diff.Changes[_currentChange], isIntoLeft);

            MergeIntoRightButton.IsEnabled = false;
            MergeIntoLeftButton.IsEnabled = false;
            Focus();

            MergeRequested?.Invoke(this, merge);
        }

        private void CopyText(string text)
        {
            if (text == null) return;

            try
            {
                var dataPackage = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
                dataPackage.SetText(text.Replace("\r", Environment.NewLine));
                Clipboard.SetContent(dataPackage);
                NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("TextEditor_NotificationMsg_FileNameOrPathCopied"), 1500);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(SideBySideDiffViewer)}] Failed to copy text: {ex.Message}");
            }
        }

        private void Close()
        {
            StopRenderingAndClearCache();
            OnCloseEvent?.Invoke(this, EventArgs.Empty);
        }

        private void DismissButton_OnClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void LeftCopyButton_OnClick(object sender, RoutedEventArgs e)
        {
            CopyText(_diff?.LeftText);
        }

        private void RightCopyButton_OnClick(object sender, RoutedEventArgs e)
        {
            CopyText(_diff?.RightText);
        }

        private void PreviousChangeButton_OnClick(object sender, RoutedEventArgs e)
        {
            GoToChange(_currentChange - 1, scroll: true);
        }

        private void NextChangeButton_OnClick(object sender, RoutedEventArgs e)
        {
            GoToChange(_currentChange + 1, scroll: true);
        }

        private void MergeIntoRightButton_OnClick(object sender, RoutedEventArgs e)
        {
            RequestMerge(isIntoLeft: false);
        }

        private void MergeIntoLeftButton_OnClick(object sender, RoutedEventArgs e)
        {
            RequestMerge(isIntoLeft: true);
        }
    }
}

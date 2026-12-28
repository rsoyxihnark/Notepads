namespace Notepads.Controls.DiffViewer
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using DiffPlex.DiffBuilder.Model;
    using Notepads.Commands;
    using Notepads.Extensions;
    using Notepads.Services;
    using Windows.Foundation;
    using Windows.System;
    using Windows.UI;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Input;
    using Windows.UI.Xaml.Media;

    public sealed partial class SideBySideDiffViewer : UserControl, ISideBySideDiffViewer, IDisposable
    {
        public event EventHandler OnCloseEvent;

        private readonly RichTextBlockDiffRenderer _diffRenderer;

        private readonly ICommandHandler<KeyRoutedEventArgs> _keyboardCommandHandler;
        private readonly ICommandHandler<PointerRoutedEventArgs> _mouseCommandHandler;

        private const int MaxLinesToRenderAtOnce = 500;
        private const int LinesToRenderAroundVisibleLines = 150;
        private const int MinLinesAroundVisibleLines = 50;

        private CancellationTokenSource _cancellationTokenSource;

        private SideBySideDiffModel _diff;
        private SolidColorBrush _foregroundBrush;
        private int _lineCount;
        private int _renderedStartLine;
        private int _renderedEndLine;

        private readonly ScrollViewerSynchronizer _scrollSynchronizer;

        private readonly string _defaultLeftTitle;
        private readonly string _defaultRightTitle;

        public SideBySideDiffViewer()
        {
            InitializeComponent();

            _defaultLeftTitle = LeftTitle.Text;
            _defaultRightTitle = RightTitle.Text;

            _scrollSynchronizer = new ScrollViewerSynchronizer(new List<ScrollViewer> { LeftScroller, RightScroller });

            _diffRenderer = new RichTextBlockDiffRenderer();

            _keyboardCommandHandler = GetKeyboardCommandHandler();
            _mouseCommandHandler = GetMouseCommandHandler();

            LeftTextBlock.SelectionHighlightColor = new SolidColorBrush(ThemeSettingsService.AppAccentColor);
            RightTextBlock.SelectionHighlightColor = new SolidColorBrush(ThemeSettingsService.AppAccentColor);

            LeftTextBlockBorder.PointerWheelChanged += LeftTextBlockBorder_PointerWheelChanged;
            RightTextBlockBorder.PointerWheelChanged += RightTextBlockBorder_PointerWheelChanged;

            RightScroller.ViewChanged += RightScroller_ViewChanged;
            RightScroller.SizeChanged += RightScroller_SizeChanged;

            ThemeSettingsService.OnAccentColorChanged += ThemeSettingsService_OnAccentColorChanged;

            DismissButton.Click += DismissButton_OnClick;
            LayoutRoot.KeyDown += OnKeyDown;
            KeyDown += OnKeyDown;
            LeftTextBlock.KeyDown += OnKeyDown;
            RightTextBlock.KeyDown += OnKeyDown;
            Loaded += SideBySideDiffViewer_Loaded;
        }

        public void Dispose()
        {
            StopRenderingAndClearCache();

            ThemeSettingsService.OnAccentColorChanged -= ThemeSettingsService_OnAccentColorChanged;

            DismissButton.Click -= DismissButton_OnClick;
            LayoutRoot.KeyDown -= OnKeyDown;
            KeyDown -= OnKeyDown;
            LeftTextBlock.KeyDown -= OnKeyDown;
            RightTextBlock.KeyDown -= OnKeyDown;
            Loaded -= SideBySideDiffViewer_Loaded;

            LeftTextBlockBorder.PointerWheelChanged -= LeftTextBlockBorder_PointerWheelChanged;
            RightTextBlockBorder.PointerWheelChanged -= RightTextBlockBorder_PointerWheelChanged;

            RightScroller.ViewChanged -= RightScroller_ViewChanged;
            RightScroller.SizeChanged -= RightScroller_SizeChanged;

            _scrollSynchronizer.Dispose();
        }

        private void SideBySideDiffViewer_Loaded(object sender, RoutedEventArgs e)
        {
            Focus();
        }

        private async void ThemeSettingsService_OnAccentColorChanged(object sender, Color color)
        {
            await Dispatcher.CallOnUIThreadAsync(() =>
            {
                LeftTextBlock.SelectionHighlightColor = new SolidColorBrush(color);
                RightTextBlock.SelectionHighlightColor = new SolidColorBrush(color);
            });
        }

        private KeyboardCommandHandler GetKeyboardCommandHandler()
        {
            return new KeyboardCommandHandler(new List<IKeyboardCommand<KeyRoutedEventArgs>>
            {
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.Escape, (args) =>
                {
                    DismissButton_OnClick(this, new RoutedEventArgs());
                }),
                new KeyboardCommand<KeyRoutedEventArgs>(false, true, false, VirtualKey.D, (args) =>
                {
                    DismissButton_OnClick(this, new RoutedEventArgs());
                }),
            });
        }

        private ICommandHandler<PointerRoutedEventArgs> GetMouseCommandHandler()
        {
            return new MouseCommandHandler(new List<IMouseCommand<PointerRoutedEventArgs>>()
            {
                new MouseCommand<PointerRoutedEventArgs>(false, false, false, ChangeVerticalScrollingBasedOnMouseInput),
                new MouseCommand<PointerRoutedEventArgs>(true, false, true, false, false, false, ChangeHorizontalScrollingBasedOnMouseInput),
                new MouseCommand<PointerRoutedEventArgs>(false, false, true, false, false, false, ChangeHorizontalScrollingBasedOnMouseInput),
                new MouseCommand<PointerRoutedEventArgs>(false, true, false, ChangeHorizontalScrollingBasedOnMouseInput)
            }, this);
        }

        private void ChangeVerticalScrollingBasedOnMouseInput(PointerRoutedEventArgs args)
        {
            var mouseWheelDelta = args.GetCurrentPoint(this).Properties.MouseWheelDelta;
            RightScroller.ChangeView(null, RightScroller.VerticalOffset + (-1 * mouseWheelDelta), null, false);
        }

        private void ChangeHorizontalScrollingBasedOnMouseInput(PointerRoutedEventArgs args)
        {
            var mouseWheelDelta = args.GetCurrentPoint(this).Properties.MouseWheelDelta;
            RightScroller.ChangeView(RightScroller.HorizontalOffset + (-1 * mouseWheelDelta), null, null, false);
        }

        private void OnKeyDown(object sender, Windows.UI.Xaml.Input.KeyRoutedEventArgs args)
        {
            var result = _keyboardCommandHandler.Handle(args);
            if (result.ShouldHandle)
            {
                args.Handled = true;
            }
        }

        public void Focus()
        {
            RightTextBlock.Focus(FocusState.Programmatic);
        }

        public void SetTitles(string left, string right)
        {
            LeftTitle.Text = left ?? _defaultLeftTitle;
            RightTitle.Text = right ?? _defaultRightTitle;
        }

        public void StopRenderingAndClearCache()
        {
            if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
            {
                _cancellationTokenSource.Cancel();
            }

            _diff = null;
            _renderedStartLine = 0;
            _renderedEndLine = 0;

            RenderLines(LeftTextBlock, null);
            RenderLines(RightTextBlock, null);
            SetContentSize(0, 0);
        }

        public async void RenderDiff(string left, string right, ElementTheme theme)
        {
            StopRenderingAndClearCache();

            _foregroundBrush = (theme == ElementTheme.Dark)
                ? new SolidColorBrush(Colors.White)
                : new SolidColorBrush(Colors.Black);

            var cancellationTokenSource = new CancellationTokenSource();
            _cancellationTokenSource = cancellationTokenSource;

            var diff = await Task.Run(() => _diffRenderer.BuildDiff(left, right));

            if (cancellationTokenSource.IsCancellationRequested) return;

            _diff = diff;
            _lineCount = Math.Min(diff.OldText.Lines.Count, diff.NewText.Lines.Count);

            SetContentSize(0, _lineCount * _diffRenderer.LineHeight);
            RenderVisibleLines();
        }

        private void RenderVisibleLines()
        {
            if (_diff == null) return;

            var firstVisibleLine = Math.Clamp((int)(RightScroller.VerticalOffset / _diffRenderer.LineHeight), 0, _lineCount);
            var visibleLineCount = (int)Math.Ceiling(RightScroller.ViewportHeight / _diffRenderer.LineHeight) + 1;
            var lastVisibleLine = Math.Min(firstVisibleLine + visibleLineCount, _lineCount);

            if (_renderedStartLine <= Math.Max(firstVisibleLine - MinLinesAroundVisibleLines, 0) &&
                _renderedEndLine >= Math.Min(lastVisibleLine + MinLinesAroundVisibleLines, _lineCount))
            {
                return;
            }

            if (_lineCount <= MaxLinesToRenderAtOnce)
            {
                _renderedStartLine = 0;
                _renderedEndLine = _lineCount;
            }
            else
            {
                _renderedStartLine = Math.Max(firstVisibleLine - LinesToRenderAroundVisibleLines, 0);
                _renderedEndLine = Math.Min(lastVisibleLine + LinesToRenderAroundVisibleLines, _lineCount);
            }

            var diffContext = _diffRenderer.GenerateDiffViewData(_diff, _renderedStartLine, _renderedEndLine - _renderedStartLine, _foregroundBrush);

            RenderLines(LeftTextBlock, diffContext.Item1);
            RenderLines(RightTextBlock, diffContext.Item2);

            var contentWidth = Math.Max(LeftTextBlock.DesiredSize.Width, RightTextBlock.DesiredSize.Width);
            SetContentSize(Math.Max(contentWidth, RightTextBlockBorder.MinWidth), _lineCount * _diffRenderer.LineHeight);
        }

        private void RenderLines(RichTextBlock textBlock, RichTextBlockDiffContext diffContext)
        {
            textBlock.TextHighlighters.Clear();
            textBlock.Blocks.Clear();
            textBlock.Margin = new Thickness(0, _renderedStartLine * _diffRenderer.LineHeight, 0, 0);

            if (diffContext == null) return;

            foreach (var block in diffContext.Blocks)
            {
                textBlock.Blocks.Add(block);
            }

            foreach (var textHighlighter in diffContext.GetTextHighlighters())
            {
                textBlock.TextHighlighters.Add(textHighlighter);
            }

            textBlock.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        private void SetContentSize(double minWidth, double height)
        {
            LeftTextBlockBorder.MinWidth = minWidth;
            LeftTextBlockBorder.Height = height;
            RightTextBlockBorder.MinWidth = minWidth;
            RightTextBlockBorder.Height = height;
        }

        private void RightScroller_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            RenderVisibleLines();
        }

        private void RightScroller_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RenderVisibleLines();
        }

        private void DismissButton_OnClick(object sender, RoutedEventArgs e)
        {
            StopRenderingAndClearCache();
            OnCloseEvent?.Invoke(this, EventArgs.Empty);
        }

        private void LeftTextBlockBorder_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
        {
            _mouseCommandHandler.Handle(e);

            e.Handled = true;
        }

        private void RightTextBlockBorder_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
        {
            _mouseCommandHandler.Handle(e);

            e.Handled = true;
        }
    }
}
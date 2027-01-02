namespace Notepads.Controls.Markdown
{
    using Controls;
    using Controls.FindAndReplace;
    using Extensions;
    using Microsoft.Toolkit.Uwp.UI;
    using Services;
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using TextEditor;
    using Utilities;
    using Windows.ApplicationModel.Resources;
    using Windows.Storage;
    using Windows.System;
    using Windows.UI.Core;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Input;
    using Windows.UI.Xaml.Media;
    using Windows.UI.Xaml.Media.Imaging;

    public sealed partial class MarkdownExtensionView : UserControl, IContentPreviewExtension
    {
        private readonly ImageCache _imageCache = new ImageCache();

        private readonly MarkdownCaret _caret;

        private readonly MiddleClickScroller _middleClickScroller;

        private readonly MarkdownMouseSelection _mouseSelection;

        private bool _isExtensionEnabled;

        public bool IsExtensionEnabled
        {
            get => _isExtensionEnabled;
            set
            {
                _isExtensionEnabled = value;
                if (_isExtensionEnabled)
                {
                    UpdateFontSize();
                    UpdateTextWrapping();
                    UpdateText();
                }
            }
        }

        private TextEditorCore _editorCore;

        private Func<string> _getEditingFilePath;

        public MarkdownExtensionView()
        {
            InitializeComponent();

            MarkdownTextBlock.LinkClicked += MarkdownTextBlock_OnLinkClicked;
            MarkdownTextBlock.ImageClicked += MarkdownTextBlock_OnLinkClicked;
            MarkdownTextBlock.ImageResolving += MarkdownTextBlock_ImageResolving;

            ThemeSettingsService.OnThemeChanged += OnThemeChanged;

            _caret = new MarkdownCaret(MarkdownScrollViewer, MarkdownTextBlock, CaretCanvas);
            _middleClickScroller = new MiddleClickScroller(MarkdownScrollViewer);
            _mouseSelection = new MarkdownMouseSelection(this, MarkdownScrollViewer, CaretCanvas, _caret, _middleClickScroller);

            PreviewKeyDown += OnPreviewKeyDown;
            GotFocus += OnGotFocus;
            LostFocus += OnLostFocus;

            MarkdownScrollViewer.ContextFlyout = CreateContextFlyout();
        }

        private MenuFlyout CreateContextFlyout()
        {
            var resourceLoader = ResourceLoader.GetForCurrentView();

            var copyItem = new MenuFlyoutItem
            {
                Icon = new SymbolIcon(Symbol.Copy),
                Text = resourceLoader.GetString("TextEditor_ContextFlyout_CopyButtonDisplayText")
            };
            copyItem.Click += (sender, args) => _caret.Copy();

            var selectAllItem = new MenuFlyoutItem
            {
                Icon = new SymbolIcon(Symbol.SelectAll),
                Text = resourceLoader.GetString("TextEditor_ContextFlyout_SelectAllButtonDisplayText")
            };
            selectAllItem.Click += (sender, args) => _caret.SelectAll();

            var contextFlyout = new MenuFlyout { Items = { copyItem, selectAllItem } };
            contextFlyout.Opening += (sender, args) => copyItem.IsEnabled = _caret.HasSelection;
            return contextFlyout;
        }

        private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (IsKeyDown(VirtualKey.Menu)) return;
            if (_caret.HandleKey(e.Key, IsKeyDown(VirtualKey.Control), IsKeyDown(VirtualKey.Shift))) e.Handled = true;
        }

        private static bool IsKeyDown(VirtualKey key)
        {
            return Window.Current.CoreWindow.GetKeyState(key).HasFlag(CoreVirtualKeyStates.Down);
        }

        private void OnGotFocus(object sender, RoutedEventArgs e)
        {
            _caret.ShowFocus(true);
        }

        private void OnLostFocus(object sender, RoutedEventArgs e)
        {
            _caret.ShowFocus(false);
        }

        private async void OnThemeChanged(object sender, ElementTheme theme)
        {
            await Dispatcher.CallOnUIThreadAsync(() =>
            {
                MarkdownTextBlock.RequestedTheme = theme;
            });
        }

        public void Dispose()
        {
            IsExtensionEnabled = false;

            PreviewKeyDown -= OnPreviewKeyDown;
            GotFocus -= OnGotFocus;
            LostFocus -= OnLostFocus;
            _mouseSelection.Dispose();
            _caret.Dispose();
            _middleClickScroller.Dispose();

            MarkdownTextBlock.LinkClicked -= MarkdownTextBlock_OnLinkClicked;
            MarkdownTextBlock.ImageClicked -= MarkdownTextBlock_OnLinkClicked;
            MarkdownTextBlock.ImageResolving -= MarkdownTextBlock_ImageResolving;
            MarkdownTextBlock.Text = string.Empty;

            _editorCore.TextChanged -= OnTextChanged;
            _editorCore.TextWrappingChanged -= OnTextWrappingChanged;
            _editorCore.FontSizeChanged -= OnFontSizeChanged;

            ThemeSettingsService.OnThemeChanged -= OnThemeChanged;

            Task.Run(async () => { await _imageCache.ClearAsync(); });
        }

        private async void MarkdownTextBlock_ImageResolving(object sender, ImageResolvingEventArgs e)
        {
            var deferral = e.GetDeferral();
            var documentPath = _getEditingFilePath?.Invoke();
            var isLocalImage = LocalLinkUtility.TryGetLocalPath(e.Url, documentPath, out var imagePath);

            try
            {
                if (isLocalImage)
                {
                    e.Image = await GetLocalImageAsync(imagePath, documentPath);
                    e.Handled = true;
                    return;
                }

                var imageUri = new Uri(e.Url);
                if (Path.GetExtension(imageUri.AbsolutePath)?.ToLowerInvariant() == ".svg")
                {
                    e.Handled = true;
                }
                else
                {
                    e.Image = await GetImageAsync(e.Url);
                    e.Handled = true;
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(MarkdownExtensionView)}] Failed to resolve Markdown image [{e.Url}]: {ex.Message}");
                e.Handled = isLocalImage;
            }
            finally
            {
                deferral.Complete();
            }
        }

        private static async Task<ImageSource> GetLocalImageAsync(string imagePath, string documentPath)
        {
            if (LocalLinkUtility.IsOnUnrelatedNetworkShare(imagePath, documentPath) ||
                string.Equals(Path.GetExtension(imagePath), ".svg", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var file = await StorageFile.GetFileFromPathAsync(imagePath);
            var image = new BitmapImage();

            using (var stream = await file.OpenReadAsync())
            {
                await image.SetSourceAsync(stream);
            }

            return image;
        }

        private async Task<ImageSource> GetImageAsync(string url)
        {
            var imageUri = new Uri(url);

            return await _imageCache.GetFromCacheAsync(imageUri);

        }

        public void Bind(TextEditorCore editorCore, Func<string> getEditingFilePath)
        {
            _getEditingFilePath = getEditingFilePath;

            if (_editorCore != null)
            {
                _editorCore.TextChanged -= OnTextChanged;
                _editorCore.TextWrappingChanged -= OnTextWrappingChanged;
                _editorCore.FontSizeChanged -= OnFontSizeChanged;
            }

            _editorCore = editorCore;
            _editorCore.TextChanged += OnTextChanged;
            _editorCore.TextWrappingChanged += OnTextWrappingChanged;
            _editorCore.FontSizeChanged += OnFontSizeChanged;
        }

        private void OnTextChanged(object sender, RoutedEventArgs e)
        {
            if (IsExtensionEnabled)
            {
                UpdateText();
            }
        }

        private void OnTextWrappingChanged(object sender, TextWrapping textWrapping)
        {
            if (IsExtensionEnabled)
            {
                UpdateTextWrapping();
            }
        }

        private void OnFontSizeChanged(object sender, double fontSize)
        {
            if (IsExtensionEnabled)
            {
                UpdateFontSize();
            }
        }

        private void UpdateFontSize()
        {
            if (_editorCore != null)
            {
                MarkdownTextBlock.FontSize = _editorCore.FontSize;
                MarkdownTextBlock.Header1FontSize = MarkdownTextBlock.FontSize + 5;
                MarkdownTextBlock.Header2FontSize = MarkdownTextBlock.FontSize + 5;
                MarkdownTextBlock.Header3FontSize = MarkdownTextBlock.FontSize + 2;
                MarkdownTextBlock.Header4FontSize = MarkdownTextBlock.FontSize + 2;
                MarkdownTextBlock.Header5FontSize = MarkdownTextBlock.FontSize + 1;
                MarkdownTextBlock.Header6FontSize = MarkdownTextBlock.FontSize + 1;
            }
        }

        public void Focus()
        {
            MarkdownScrollViewer.Focus(FocusState.Programmatic);
        }

        public string GetSearchString()
        {
            return _caret.GetSearchString();
        }

        public bool TryFindAndSelect(SearchContext searchContext, SearchDirection direction, out bool regexError)
        {
            return _caret.TryFindAndSelect(searchContext, direction, out regexError);
        }

        private void UpdateText()
        {
            if (_editorCore != null)
            {
                MarkdownTextBlock.ImageMaxWidth = ActualWidth;
                var text = _editorCore.GetText();
                if (!string.IsNullOrEmpty(text) && text.IndexOf('\r') >= 0)
                {
                    text = text.Replace("\r\n", "\n").Replace('\r', '\n');
                }
                MarkdownTextBlock.Text = text;
            }
        }

        private void UpdateTextWrapping()
        {
            if (_editorCore != null)
            {
                MarkdownTextBlock.TextWrapping = _editorCore.TextWrapping;
                MarkdownScrollViewer.HorizontalScrollBarVisibility = MarkdownTextBlock.TextWrapping == TextWrapping.Wrap ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Visible;
            }
        }

        private async void MarkdownTextBlock_OnLinkClicked(object sender, LinkClickedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Link))
            {
                return;
            }

            try
            {
                if (LocalLinkUtility.TryGetLocalPath(e.Link, _getEditingFilePath?.Invoke(), out var path))
                {
                    await Windows.System.Launcher.LaunchFileAsync(await StorageFile.GetFileFromPathAsync(path));
                    return;
                }

                var uri = new Uri(e.Link);
                await Windows.System.Launcher.LaunchUriAsync(uri);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(MarkdownExtensionView)}] Failed to open Markdown Link: {ex.Message}");
            }
        }
    }
}

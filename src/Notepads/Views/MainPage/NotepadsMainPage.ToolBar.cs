namespace Notepads.Views.MainPage
{
    using Windows.UI.Xaml.Automation;
    using Windows.UI.Xaml.Controls;
    using Notepads.Controls.TextEditor;
    using Notepads.Services;
    using Notepads.Utilities;
    using Windows.UI.Xaml;

    public sealed partial class NotepadsMainPage
    {
        private void InitializeToolBar()
        {
            AutomationProperties.SetName(SortLinesButton, SortLinesButtonText.Text);
            AutomationProperties.SetName(RemoveDuplicateLinesButton, RemoveDuplicateLinesButtonText.Text);
            AutomationProperties.SetName(CompareFilesButton, CompareFilesButtonText.Text);

            ToolTipService.SetToolTip(SortLinesButton, _resourceLoader.GetString("ToolBar_Button_SortLines_ToolTip"));
            ToolTipService.SetToolTip(RemoveDuplicateLinesButton, _resourceLoader.GetString("ToolBar_Button_RemoveDuplicateLines_ToolTip"));
            ToolTipService.SetToolTip(CompareFilesButton, _resourceLoader.GetString("ToolBar_Button_CompareFiles_ToolTip"));

            SortLinesButton.Click += (sender, args) => SortSelectedLines(NotepadsCore.GetSelectedTextEditor());
            RemoveDuplicateLinesButton.Click += (sender, args) => RemoveDuplicateSelectedLines(NotepadsCore.GetSelectedTextEditor());
            CompareFilesButton.Click += async (sender, args) => await CompareFilesAsync(NotepadsCore.GetSelectedTextEditor());

            ToolTipService.SetToolTip(PreviewToggleButton, _resourceLoader.GetString("ToolBar_PreviewToggleButton_ToolTip"));
            PreviewToggleButton.Click += (sender, args) => SwitchPreview(NotepadsCore.GetSelectedTextEditor());

            UpdateToolBar(null);
        }

        private void UpdateToolBar(ITextEditor textEditor)
        {
            var canEditSelectedLines = textEditor != null && textEditor.CanEditSelectedLines();
            SortLinesButton.IsEnabled = canEditSelectedLines;
            RemoveDuplicateLinesButton.IsEnabled = canEditSelectedLines;
            UpdatePreviewToggleButton(textEditor);
        }

        private void UpdatePreviewToggleButton(ITextEditor textEditor)
        {
            var isPreviewSupported = textEditor != null && FileTypeUtility.IsPreviewSupported(textEditor.FileType);
            var isPreviewOpen = isPreviewSupported && textEditor.IsContentPreviewOpen;
            var text = _resourceLoader.GetString(isPreviewOpen ? "ToolBar_PreviewToggleButton_On" : "ToolBar_PreviewToggleButton_Off");

            PreviewToggleButton.Visibility = isPreviewSupported ? Visibility.Visible : Visibility.Collapsed;
            PreviewToggleButton.IsChecked = isPreviewOpen;
            PreviewToggleButton.IsEnabled = isPreviewSupported && textEditor.Mode == TextEditorMode.Editing;
            PreviewToggleButton.Content = text;
            AutomationProperties.SetName(PreviewToggleButton, text);
        }

        private void SwitchPreview(ITextEditor textEditor)
        {
            if (textEditor != null && FileTypeUtility.IsPreviewSupported(textEditor.FileType))
            {
                textEditor.ShowHideContentPreview();
            }

            UpdatePreviewToggleButton(textEditor);
        }

        private void SortSelectedLines(ITextEditor textEditor)
        {
            if (textEditor == null) return;
            textEditor.SortSelectedLines();
            NotepadsCore.FocusOnTextEditor(textEditor);
        }

        private void RemoveDuplicateSelectedLines(ITextEditor textEditor)
        {
            if (textEditor == null) return;
            var removedCount = textEditor.RemoveDuplicateSelectedLines();
            NotepadsCore.FocusOnTextEditor(textEditor);

            var message = removedCount == 0
                ? _resourceLoader.GetString("TextEditor_NotificationMsg_NoDuplicateLines")
                : removedCount == 1
                    ? _resourceLoader.GetString("TextEditor_NotificationMsg_DuplicateLineRemoved")
                    : string.Format(_resourceLoader.GetString("TextEditor_NotificationMsg_DuplicateLinesRemoved"), removedCount);

            NotificationCenter.Instance.PostNotification(message, 2500);
        }
    }
}

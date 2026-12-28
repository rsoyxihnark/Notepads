namespace Notepads.Views.MainPage
{
    using Windows.UI.Xaml.Automation;
    using Windows.UI.Xaml.Controls;
    using Notepads.Controls.TextEditor;
    using Notepads.Services;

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

            UpdateToolBar(null);
        }

        private void UpdateToolBar(ITextEditor textEditor)
        {
            var canEditSelectedLines = textEditor != null && textEditor.CanEditSelectedLines();
            SortLinesButton.IsEnabled = canEditSelectedLines;
            RemoveDuplicateLinesButton.IsEnabled = canEditSelectedLines;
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

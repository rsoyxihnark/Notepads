namespace Notepads.Controls.Dialog
{
    using System;
    using System.Threading.Tasks;
    using Notepads.Controls.FilePicker;
    using Notepads.Services;
    using Windows.Storage;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Automation;
    using Windows.UI.Xaml.Controls;

    public sealed class CompareFilesDialog : NotepadsDialog
    {
        private const double DialogMaxWidth = 1200;

        private readonly bool _isFirstTabOffered;
        private readonly bool _isSecondTabOffered;

        public StorageFile FirstFile { get; private set; }

        public StorageFile SecondFile { get; private set; }

        public CompareFilesDialog(string firstTabTitle, string secondTabTitle)
        {
            _isFirstTabOffered = firstTabTitle != null;
            _isSecondTabOffered = secondTabTitle != null;

            Resources["ContentDialogMaxWidth"] = DialogMaxWidth;

            var contentStack = new StackPanel { Spacing = 12 };

            contentStack.Children.Add(CreateFileRow(
                ResourceLoader.GetString("CompareFilesDialog_FirstFile"),
                firstTabTitle,
                file => FirstFile = file));

            contentStack.Children.Add(CreateFileRow(
                ResourceLoader.GetString("CompareFilesDialog_SecondFile"),
                secondTabTitle,
                file => SecondFile = file));

            Title = ResourceLoader.GetString("CompareFilesDialog_Title");
            Content = contentStack;
            PrimaryButtonText = ResourceLoader.GetString("CompareFilesDialog_PrimaryButtonText");
            CloseButtonText = ResourceLoader.GetString("CompareFilesDialog_CloseButtonText");
            UpdatePrimaryButton();
        }

        private void UpdatePrimaryButton()
        {
            IsPrimaryButtonEnabled = (FirstFile != null || _isFirstTabOffered) && (SecondFile != null || _isSecondTabOffered);
        }

        private Grid CreateFileRow(string label, string fileNameOrPath, Action<StorageFile> fileChosenAction)
        {
            var row = new Grid { ColumnSpacing = 12 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var labelTextBlock = new TextBlock
            {
                Text = label,
                FontSize = 12,
                Opacity = 0.7
            };

            var fileTextBlock = new TextBlock
            {
                Text = fileNameOrPath ?? ResourceLoader.GetString("CompareFilesDialog_NoFileChosen"),
                TextWrapping = TextWrapping.Wrap
            };

            var fileStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            fileStack.Children.Add(labelTextBlock);
            fileStack.Children.Add(fileTextBlock);

            var browseButton = new Button { Content = ResourceLoader.GetString("CompareFilesDialog_BrowseButtonText") };
            AutomationProperties.SetName(browseButton, $"{browseButton.Content} {label}");
            browseButton.Click += async (sender, args) =>
            {
                var file = await PickFileAsync();
                if (file == null) return;

                fileTextBlock.Text = file.Path;
                fileChosenAction(file);
                UpdatePrimaryButton();
            };
            Grid.SetColumn(browseButton, 1);

            row.Children.Add(fileStack);
            row.Children.Add(browseButton);
            return row;
        }

        private static async Task<StorageFile> PickFileAsync()
        {
            try
            {
                return await FilePickerFactory.GetFileOpenPicker().PickSingleFileAsync();
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(CompareFilesDialog)}] Failed to pick a file: {ex.Message}");
                return null;
            }
        }
    }
}

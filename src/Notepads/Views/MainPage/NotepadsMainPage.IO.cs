namespace Notepads.Views.MainPage
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Windows.Graphics.Printing;
    using Windows.Storage;
    using Windows.UI.Xaml.Controls;
    using Notepads.Controls.Dialog;
    using Notepads.Controls.DiffViewer;
    using Notepads.Controls.FilePicker;
    using Notepads.Controls.Print;
    using Notepads.Controls.TextEditor;
    using Notepads.Models;
    using Notepads.Services;
    using Notepads.Utilities;

    public sealed partial class NotepadsMainPage
    {
        private async Task OpenNewFilesAsync()
        {
            IReadOnlyList<StorageFile> files;

            try
            {
                files = await FilePickerFactory.GetFileOpenPicker().PickMultipleFilesAsync();
            }
            catch (Exception ex)
            {
                var fileOpenErrorDialog = new FileOpenErrorDialog(filePath: null, ex.Message);
                await DialogManager.OpenDialogAsync(fileOpenErrorDialog, awaitPreviousDialog: false);
                if (!fileOpenErrorDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
                return;
            }

            if (files == null || files.Count == 0)
            {
                NotepadsCore.FocusOnSelectedTextEditor();
                return;
            }

            foreach (var file in files)
            {
                await OpenFileAsync(file);
            }
        }

        public async Task<bool> OpenFileAsync(StorageFile file, bool rebuildOpenRecentItems = true)
        {
            try
            {
                if (file == null) return false;
                var openedEditor = NotepadsCore.GetTextEditor(file);
                if (openedEditor != null)
                {
                    NotepadsCore.SwitchTo(openedEditor);
                    NotificationCenter.Instance.PostNotification(
                        _resourceLoader.GetString("TextEditor_NotificationMsg_FileAlreadyOpened"), 2500);
                    return false;
                }

                var editor = await NotepadsCore.CreateTextEditorAsync(Guid.NewGuid(), file);
                NotepadsCore.OpenTextEditor(editor);
                NotepadsCore.FocusOnSelectedTextEditor();
                var success = MRUService.TryAdd(file);
                if (success && rebuildOpenRecentItems)
                {
                    await BuildOpenRecentButtonSubItemsAsync();
                }

                TrackFileExtensionIfNotSupported(file);

                return true;
            }
            catch (Exception ex)
            {
                var fileOpenErrorDialog = new FileOpenErrorDialog(file.Path, ex.Message);
                await DialogManager.OpenDialogAsync(fileOpenErrorDialog, awaitPreviousDialog: false);
                if (!fileOpenErrorDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
                return false;
            }
        }

        private async Task ReopenClosedTabAsync()
        {
            if (!NotepadsCore.TryTakeLastClosedTextEditor(out var closedTextEditor)) return;

            try
            {
                await NotepadsCore.ReopenTextEditorAsync(closedTextEditor);
                NotepadsCore.FocusOnSelectedTextEditor();
            }
            catch (Exception ex)
            {
                var fileOpenErrorDialog = new FileOpenErrorDialog(closedTextEditor.EditingFile?.Path, ex.Message);
                await DialogManager.OpenDialogAsync(fileOpenErrorDialog, awaitPreviousDialog: false);
                if (!fileOpenErrorDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
            }
        }

        public async Task<bool> OpenFileFromCommandLineAsync(string dir, string args)
        {
            var path = FileSystemUtility.GetFilePathFromCommandLine(dir, args);
            if (path == null) return false;

            StorageFile file = null;

            try
            {
                file = await HiddenFileUtility.GetFileFromPathAsync(path);
            }
            catch (FileNotFoundException)
            {
                file = await CreateFileAsync(path);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(NotepadsMainPage)}] Failed to open file from command line: {ex.Message}");
            }

            return file != null && await OpenFileAsync(file);
        }

        private async Task<bool> OpenFileFromProtocolAsync(string protocolPath)
        {
            var path = FileSystemUtility.GetFilePathFromProtocol(protocolPath);

            try
            {
                if (LocalLinkUtility.IsNetworkPath(path) &&
                    await DialogManager.OpenDialogAsync(new NetworkFileOpenDialog(path), awaitPreviousDialog: true) != ContentDialogResult.Primary)
                {
                    return false;
                }

                return await OpenFileAsync(await HiddenFileUtility.GetFileFromPathAsync(path));
            }
            catch (Exception ex)
            {
                var fileOpenErrorDialog = new FileOpenErrorDialog(path, ex.Message);
                await DialogManager.OpenDialogAsync(fileOpenErrorDialog, awaitPreviousDialog: false);
                if (!fileOpenErrorDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
                return false;
            }
        }

        private async Task<StorageFile> CreateFileAsync(string path)
        {
            try
            {
                var folder = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(path));
                var fileCreateDialog = new FileCreateDialog(path);

                if (await DialogManager.OpenDialogAsync(fileCreateDialog, awaitPreviousDialog: true) != ContentDialogResult.Primary)
                {
                    if (!fileCreateDialog.IsAborted)
                    {
                        NotepadsCore.FocusOnSelectedTextEditor();
                    }
                    return null;
                }

                return await folder.CreateFileAsync(Path.GetFileName(path), CreationCollisionOption.OpenIfExists);
            }
            catch (Exception ex)
            {
                var fileOpenErrorDialog = new FileOpenErrorDialog(path, ex.Message);
                await DialogManager.OpenDialogAsync(fileOpenErrorDialog, awaitPreviousDialog: false);
                if (!fileOpenErrorDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
                return null;
            }
        }

        private async Task CompareFilesAsync(ITextEditor textEditor)
        {
            if (textEditor == null) return;

            GetTabsToCompare(textEditor, out var firstTab, out var secondTab);
            var compareFilesDialog = new CompareFilesDialog(GetTitleToCompare(firstTab), GetTitleToCompare(secondTab));
            var result = await DialogManager.OpenDialogAsync(compareFilesDialog, awaitPreviousDialog: false);

            if (result != ContentDialogResult.Primary || !NotepadsCore.GetAllTextEditors().Contains(textEditor))
            {
                if (!compareFilesDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
                return;
            }

            var file = compareFilesDialog.FirstFile;

            try
            {
                var first = await GetTextToCompareAsync(file, firstTab);

                file = compareFilesDialog.SecondFile;
                var second = await GetTextToCompareAsync(file, secondTab);

                if (string.Equals(first.GetText(), second.GetText(), StringComparison.Ordinal))
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                    NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("CompareFiles_NotificationMsg_NoDifferences"), 2500);
                    return;
                }

                var firstName = Path.GetFileName(first.Path);
                var secondName = Path.GetFileName(second.Path);

                if (!string.Equals(firstName, secondName, StringComparison.OrdinalIgnoreCase))
                {
                    first.Title = firstName;
                    second.Title = secondName;
                }

                var fileComparison = new FileComparison { First = first, Second = second };
                fileComparison.MergeAsync = merge => MergeAsync(textEditor, merge.IsIntoLeft ? first : second, merge);

                NotepadsCore.SwitchTo(textEditor);
                textEditor.OpenSideBySideDiffViewer(fileComparison);
            }
            catch (Exception ex)
            {
                var fileOpenErrorDialog = new FileOpenErrorDialog(file?.Path, ex.Message);
                await DialogManager.OpenDialogAsync(fileOpenErrorDialog, awaitPreviousDialog: false);
                if (!fileOpenErrorDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
            }
        }

        private void GetTabsToCompare(ITextEditor currentTab, out ITextEditor firstTab, out ITextEditor secondTab)
        {
            var tabs = NotepadsCore.GetAllTextEditors()
                .Where(tab => tab.EditingFile != null || !string.IsNullOrEmpty(tab.GetText()))
                .ToList();
            var currentIndex = tabs.IndexOf(currentTab);

            if (currentIndex >= 0 && tabs.Count > 1)
            {
                var firstIndex = Math.Min(currentIndex, tabs.Count - 2);
                firstTab = tabs[firstIndex];
                secondTab = tabs[firstIndex + 1];
            }
            else
            {
                firstTab = tabs.FirstOrDefault();
                secondTab = tabs.Skip(1).FirstOrDefault();
            }
        }

        private static string GetTitleToCompare(ITextEditor tab)
        {
            return tab?.EditingFilePath ?? tab?.DisplayName;
        }

        private async Task<ComparedText> GetTextToCompareAsync(StorageFile file, ITextEditor tab)
        {
            if (file != null) tab = NotepadsCore.GetTextEditor(file);
            if (tab != null) return new ComparedText(GetTitleToCompare(tab), tab.GetText(), tab, tab.EditingFile);

            char? nullCharacterSymbol = null;
            var textFile = await FileSystemUtility.ReadFileAsync(file);
            var text = NullCharacterUtility.Hide(LineEndingUtility.ApplyLineEnding(textFile.Content, LineEnding.Cr), ref nullCharacterSymbol);
            return new ComparedText(file.Path, text, null, file);
        }

        private async Task MergeAsync(ITextEditor comparingTab, ComparedText target, TextMerge merge)
        {
            try
            {
                if (!await TryOpenTabToMergeIntoAsync(comparingTab, target))
                {
                    NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("CompareFiles_NotificationMsg_TabClosed"), 3500);
                    return;
                }

                NotificationCenter.Instance.PostNotification(target.Tab.TryMerge(merge)
                    ? string.Format(_resourceLoader.GetString("CompareFiles_NotificationMsg_Merged"), target.Tab.DisplayName)
                    : _resourceLoader.GetString("CompareFiles_NotificationMsg_TextChanged"), 2500);
            }
            catch (Exception ex)
            {
                var fileOpenErrorDialog = new FileOpenErrorDialog(target.Path, ex.Message);
                await DialogManager.OpenDialogAsync(fileOpenErrorDialog, awaitPreviousDialog: false);
            }
        }

        private async Task<bool> TryOpenTabToMergeIntoAsync(ITextEditor comparingTab, ComparedText target)
        {
            if (target.Tab != null && NotepadsCore.GetAllTextEditors().Contains(target.Tab)) return true;
            if (target.File == null) return false;

            var tab = NotepadsCore.GetTextEditor(target.File);

            if (tab == null)
            {
                tab = await NotepadsCore.CreateTextEditorAsync(Guid.NewGuid(), target.File);
                NotepadsCore.OpenTextEditor(tab, NotepadsCore.GetNumberOfOpenedTextEditors());
                NotepadsCore.SwitchTo(comparingTab);
            }

            target.Tab = tab;
            return true;
        }

        private void TrackFileExtensionIfNotSupported(StorageFile file)
        {
            try
            {
                var extension = FileTypeUtility.GetFileExtension(file.Name).ToLower();
                if (!FileExtensionProvider.AllSupportedFileExtensions.Contains(extension))
                {
                    if (string.IsNullOrEmpty(extension))
                    {
                        extension = "<NoExtension>";
                    }
                    AnalyticsService.TrackEvent("UnsupportedFileExtension", new Dictionary<string, string>()
                    {
                        { "Extension", extension },
                    });
                }
            }
            catch (Exception)
            {
            }
        }

        public async Task<int> OpenFilesAsync(IReadOnlyList<IStorageItem> storageItems)
        {
            if (storageItems == null || storageItems.Count == 0) return 0;
            int successCount = 0;
            foreach (var storageItem in storageItems)
            {
                if (storageItem is StorageFile file)
                {
                    if (await OpenFileAsync(file, rebuildOpenRecentItems: false))
                    {
                        successCount++;
                    }
                }
            }
            if (successCount > 0)
            {
                await BuildOpenRecentButtonSubItemsAsync();
            }
            return successCount;
        }

        private async Task<StorageFile> OpenFileUsingFileSavePickerAsync(ITextEditor textEditor)
        {
            NotepadsCore.SwitchTo(textEditor);
            StorageFile file = await FilePickerFactory.GetFileSavePicker(textEditor).PickSaveFileAsync();
            NotepadsCore.FocusOnTextEditor(textEditor);
            return file;
        }

        private async Task SaveInternalAsync(ITextEditor textEditor, StorageFile file, bool rebuildOpenRecentItems)
        {
            await NotepadsCore.SaveContentToFileAndUpdateEditorStateAsync(textEditor, file);
            var success = MRUService.TryAdd(file);
            if (success && rebuildOpenRecentItems)
            {
                await BuildOpenRecentButtonSubItemsAsync();
            }
        }

        private async Task<bool> SaveAsync(ITextEditor textEditor, bool saveAs, bool ignoreUnmodifiedDocument = false, bool rebuildOpenRecentItems = true)
        {
            if (textEditor == null) return false;

            if (ignoreUnmodifiedDocument && !textEditor.IsModified)
            {
                return true;
            }

            if (!await ConfirmEncodingAsync(textEditor)) return false;

            StorageFile file = null;

            try
            {
                if (textEditor.EditingFile == null || saveAs)
                {
                    file = await OpenFileUsingFileSavePickerAsync(textEditor);
                    if (file == null) return false;
                }
                else
                {
                    file = textEditor.EditingFile;
                }

                bool promptSaveAs = false;
                try
                {
                    await SaveInternalAsync(textEditor, file, rebuildOpenRecentItems);
                }
                catch (UnauthorizedAccessException)
                {
                    promptSaveAs = true;
                }
                catch (FileNotFoundException)
                {
                    promptSaveAs = true;
                }

                if (promptSaveAs)
                {
                    file = await OpenFileUsingFileSavePickerAsync(textEditor);
                    if (file == null) return false;

                    await SaveInternalAsync(textEditor, file, rebuildOpenRecentItems);
                    return true;
                }

                return true;
            }
            catch (Exception ex)
            {
                var fileSaveErrorDialog = new FileSaveErrorDialog((file == null) ? string.Empty : file.Path, ex.Message);
                await DialogManager.OpenDialogAsync(fileSaveErrorDialog, awaitPreviousDialog: false);
                if (!fileSaveErrorDialog.IsAborted)
                {
                    NotepadsCore.FocusOnSelectedTextEditor();
                }
                return false;
            }
        }

        private async Task<bool> ConfirmEncodingAsync(ITextEditor textEditor)
        {
            var encoding = textEditor.GetEncoding();

            if (EncodingUtility.CanHoldText(encoding, textEditor.RestoreNullCharacters(textEditor.GetText()), out var unsupportedCharacter))
            {
                return true;
            }

            NotepadsCore.SwitchTo(textEditor);

            var encodingLossWarningDialog = new EncodingLossWarningDialog(
                textEditor.EditingFilePath ?? textEditor.DisplayName,
                EncodingUtility.GetEncodingName(encoding),
                unsupportedCharacter);

            var result = await DialogManager.OpenDialogAsync(encodingLossWarningDialog, awaitPreviousDialog: true);

            if (!encodingLossWarningDialog.IsAborted)
            {
                NotepadsCore.FocusOnSelectedTextEditor();
            }

            if (result == ContentDialogResult.Primary)
            {
                textEditor.TryChangeEncoding(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                return true;
            }

            return result == ContentDialogResult.Secondary;
        }

        private async Task<bool> SaveAllAsync(ITextEditor[] textEditors)
        {
            var success = false;

            foreach (var textEditor in textEditors)
            {
                if (await SaveAsync(textEditor, saveAs: false, ignoreUnmodifiedDocument: true, rebuildOpenRecentItems: false)) success = true;
            }

            if (success)
            {
                await BuildOpenRecentButtonSubItemsAsync();
            }

            return success;
        }

        private async Task RenameFileAsync(ITextEditor textEditor)
        {
            if (textEditor == null) return;

            if (textEditor.FileModificationState == FileModificationState.RenamedMovedOrDeleted) return;

            if (textEditor.EditingFile != null && FileSystemUtility.IsFileReadOnly(textEditor.EditingFile)) return;

            var fileRenameDialog = new FileRenameDialog(textEditor.EditingFileName ?? textEditor.FileNamePlaceholder,
                textEditor.SuggestedFileName,
                fileExists: textEditor.EditingFile != null,
                confirmedAction: async (newFilename) =>
                {
                    try
                    {
                        await textEditor.RenameAsync(newFilename);
                        NotepadsCore.FocusOnSelectedTextEditor();
                        NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("TextEditor_NotificationMsg_FileRenamed"), 1500);
                    }
                    catch (Exception ex)
                    {
                        var errorMessage = ex.Message?.TrimEnd('\r', '\n');
                        NotificationCenter.Instance.PostNotification(errorMessage, 3500);
                    }
                });

            await DialogManager.OpenDialogAsync(fileRenameDialog, awaitPreviousDialog: false);
        }

        public async Task PrintAsync(ITextEditor textEditor)
        {
            if (App.IsGameBarWidget) return;
            if (textEditor == null) return;
            await PrintAllAsync(new[] { textEditor });
        }

        public async Task PrintAllAsync(ITextEditor[] textEditors)
        {
            if (App.IsGameBarWidget) return;
            if (textEditors == null || textEditors.Length == 0) return;

            PrintArgs.PreparePrintContent(textEditors);

            if (PrintManager.IsSupported() && HaveNonemptyTextEditor(textEditors))
            {
                await PrintArgs.ShowPrintUIAsync();
            }
            else if (!PrintManager.IsSupported())
            {
                NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("Print_NotificationMsg_PrintNotSupported"), 1500);
            }
        }

        private static bool HaveNonemptyTextEditor(ITextEditor[] textEditors)
        {
            foreach (ITextEditor textEditor in textEditors)
            {
                if (string.IsNullOrEmpty(textEditor.GetText())) continue;
                return true;
            }
            return false;
        }
    }
}
namespace Notepads.Controls.TextEditor
{
    using System;
    using System.Text;
    using System.Threading.Tasks;
    using Notepads.Controls.DiffViewer;
    using Notepads.Models;
    using Notepads.Utilities;
    using Windows.Storage;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Controls.Primitives;
    using Windows.UI.Xaml.Input;

    public interface ITextEditor
    {
        event RoutedEventHandler Loaded;
        event RoutedEventHandler Unloaded;

        event KeyEventHandler KeyDown;
        event EventHandler ModeChanged;
        event EventHandler ModificationStateChanged;
        event EventHandler FileModificationStateChanged;
        event EventHandler LineEndingChanged;
        event EventHandler EncodingChanged;
        event EventHandler SelectionChanged;
        event EventHandler FontZoomFactorChanged;
        event EventHandler TextChanging;
        event EventHandler ChangeReverted;
        event EventHandler FileSaved;
        event EventHandler FileReloaded;
        event EventHandler FileRenamed;
        event EventHandler ReloadFileRequested;

        Guid Id { get; set; }

        FileType FileType { get; }

        TextFile LastSavedSnapshot { get; }

        LineEnding? RequestedLineEnding { get; }

        Encoding RequestedEncoding { get; }

        string FileNamePlaceholder { get; set; }

        string DisplayName { get; }

        string SuggestedFileName { get; }

        string EditingFileName { get; }

        string EditingFilePath { get; }

        StorageFile EditingFile { get; }

        bool IsModified { get; }

        FileModificationState FileModificationState { get; }

        TextEditorMode Mode { get; }

        bool DisplayLineNumbers { get; set; }

        bool DisplayLineHighlighter { get; set; }

        void Init(TextFile textFile,
            StorageFile file,
            bool resetLastSavedSnapshot = true,
            bool clearUndoQueue = true,
            bool isModified = false,
            bool resetText = true);

        Task RenameAsync(string newFileName);

        string GetText();

        string GetSelectedText();

        string RestoreNullCharacters(string text);

        bool CanEditSelectedLines();

        void SortSelectedLines();

        int RemoveDuplicateSelectedLines();

        void StartCheckingFileStatusPeriodically();

        void StopCheckingFileStatus();

        TextEditorStateMetaData GetTextEditorStateMetaData();

        void ResetEditorState(TextEditorStateMetaData metadata, string newText = null);

        Task ReloadFromEditingFileAsync(Encoding encoding = null);

        LineEnding GetLineEnding();

        Encoding GetEncoding();

        void CopyTextToWindowsClipboard(TextControlCopyingToClipboardEventArgs args);

        void RevertAllChanges();

        bool TryChangeEncoding(Encoding encoding);

        bool TryChangeLineEnding(LineEnding lineEnding);

        bool IsContentPreviewOpen { get; }

        void ShowHideContentPreview();

        void OpenContentPreview();

        void CloseContentPreview();

        void OpenSideBySideDiffViewer();

        void OpenSideBySideDiffViewer(FileComparison fileComparison);

        void CloseSideBySideDiffViewer();

        bool TryMerge(TextMerge merge);

        void GetLineColumnSelection(
            out int startLineIndex,
            out int endLineIndex,
            out int startColumnIndex,
            out int endColumnIndex,
            out int selectedCount,
            out int lineCount);

        double GetFontZoomFactor();

        void SetFontZoomFactor(double fontZoomFactor);

        bool IsEditorEnabled();

        Task SaveContentToFileAndUpdateEditorStateAsync(StorageFile file);

        string GetContentForSharing();

        void TypeText(string text);

        void Focus();

        bool NoChangesSinceLastSaved(bool compareTextOnly = false);

        void ShowFindAndReplaceControl(bool showReplaceBar);

        void HideFindAndReplaceControl();

        void ShowGoToControl();

        void HideGoToControl();

        void Dispose();

        FlyoutBase GetContextFlyout();
    }
}
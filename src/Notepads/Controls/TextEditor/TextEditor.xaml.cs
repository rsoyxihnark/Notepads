namespace Notepads.Controls.TextEditor
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Notepads.Commands;
    using Notepads.Controls.DiffViewer;
    using Notepads.Controls.FindAndReplace;
    using Notepads.Controls.GoTo;
    using Notepads.Extensions;
    using Notepads.Models;
    using Notepads.Services;
    using Notepads.Utilities;
    using Windows.ApplicationModel.DataTransfer;
    using Windows.ApplicationModel.Resources;
    using Windows.Storage;
    using Windows.System;
    using Windows.UI.Core;
    using Windows.UI.Text;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Controls.Primitives;
    using Windows.UI.Xaml.Input;

    public enum TextEditorMode
    {
        Editing = 0,
        DiffPreview
    }

    public enum FileModificationState
    {
        Untouched,
        Modified,
        RenamedMovedOrDeleted
    }

    public sealed partial class TextEditor : ITextEditor, IDisposable
    {
        public new event RoutedEventHandler Loaded;
        public new event RoutedEventHandler Unloaded;
        public new event KeyEventHandler KeyDown;
        public event EventHandler ModeChanged;
        public event EventHandler ModificationStateChanged;
        public event EventHandler FileModificationStateChanged;
        public event EventHandler LineEndingChanged;
        public event EventHandler EncodingChanged;
        public event EventHandler TextChanging;
        public event EventHandler ChangeReverted;
        public event EventHandler SelectionChanged;
        public event EventHandler FontZoomFactorChanged;
        public event EventHandler FileSaved;
        public event EventHandler FileReloaded;
        public event EventHandler FileRenamed;
        public event EventHandler ReloadFileRequested;

        public Guid Id { get; set; }

        public INotepadsExtensionProvider ExtensionProvider;

        public string FileNamePlaceholder { get; set; } = string.Empty;

        public FileType FileType { get; private set; }

        public TextFile LastSavedSnapshot { get; private set; }

        public LineEnding? RequestedLineEnding { get; private set; }

        public Encoding RequestedEncoding { get; private set; }

        public string DisplayName => EditingFileName ?? GetUntitledDocumentTitle() ?? FileNamePlaceholder;

        public string SuggestedFileName => EditingFileName ??
            (IsUntitledDocument() ? DocumentTitleUtility.GetFileName(GetText(), FileNamePlaceholder) : FileNamePlaceholder);

        public string EditingFileName { get; private set; }

        public string EditingFilePath { get; private set; }

        private StorageFile _editingFile;

        public StorageFile EditingFile
        {
            get => _editingFile;
            private set
            {
                _editingFile = value;
                UpdateDocumentInfo();
            }
        }

        private void UpdateDocumentInfo()
        {
            if (EditingFile == null)
            {
                EditingFileName = null;
                EditingFilePath = null;
                FileType = FileTypeUtility.GetFileTypeByFileName(FileNamePlaceholder);
            }
            else
            {
                EditingFileName = EditingFile.Name;
                EditingFilePath = EditingFile.Path;
                FileType = FileTypeUtility.GetFileTypeByFileName(EditingFile.Name);
            }

            if (!FileTypeUtility.IsPreviewSupported(FileType))
            {
                CloseContentPreview();
            }
        }

        private bool _isModified;

        public bool IsModified
        {
            get => _isModified;
            private set
            {
                if (_isModified != value)
                {
                    _isModified = value;
                    ModificationStateChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public FileModificationState FileModificationState
        {
            get => _fileModificationState;
            private set
            {
                if (_fileModificationState != value)
                {
                    _fileModificationState = value;
                    FileModificationStateChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private bool _loaded;

        private FileModificationState _fileModificationState;

        private bool _isContentPreviewPanelOpened;

        public bool IsContentPreviewOpen => _isContentPreviewPanelOpened;

        private readonly ResourceLoader _resourceLoader = ResourceLoader.GetForCurrentView();

        private CancellationTokenSource _fileStatusCheckerCancellationTokenSource;

        private readonly int _fileStatusCheckerPollingRateInSec = 6;

        private readonly double _fileStatusCheckerDelayInSec = 0.3;

        private readonly SemaphoreSlim _fileStatusSemaphoreSlim = new SemaphoreSlim(1, 1);

        private readonly string _defaultNewFileName;

        private char? _nullCharacterSymbol;

        private FileComparison _fileComparison;

        private TextEditorMode _mode = TextEditorMode.Editing;

        private readonly ICommandHandler<KeyRoutedEventArgs> _keyboardCommandHandler;

        private IContentPreviewExtension _contentPreviewExtension;

        private SearchContext _lastSearchContext = new SearchContext(string.Empty);

        public TextEditorMode Mode
        {
            get => _mode;
            private set
            {
                if (_mode != value)
                {
                    _mode = value;
                    ModeChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public bool DisplayLineNumbers
        {
            get => TextEditorCore.DisplayLineNumbers;
            set => TextEditorCore.DisplayLineNumbers = value;
        }

        public bool DisplayLineHighlighter
        {
            get => TextEditorCore.DisplayLineHighlighter;
            set => TextEditorCore.DisplayLineHighlighter = value;
        }

        public TextEditor()
        {
            InitializeComponent();

            _defaultNewFileName = _resourceLoader.GetString("TextEditor_DefaultNewFileName");

            TextEditorCore.TextChanging += TextEditorCore_OnTextChanging;
            TextEditorCore.SelectionChanged += TextEditorCore_OnSelectionChanged;
            TextEditorCore.KeyDown += TextEditorCore_OnKeyDown;
            TextEditorCore.CopyTextToWindowsClipboardRequested += TextEditorCore_CopyTextToWindowsClipboardRequested;
            TextEditorCore.CutSelectedTextToWindowsClipboardRequested += TextEditorCore_CutSelectedTextToWindowsClipboardRequested;
            TextEditorCore.ReloadFileRequested += TextEditorCore_OnReloadFileRequested;
            TextEditorCore.ContextFlyout = new TextEditorContextFlyout(this, TextEditorCore);

            _keyboardCommandHandler = GetKeyboardCommandHandler();

            ThemeSettingsService.OnThemeChanged += ThemeSettingsService_OnThemeChanged;

            base.Loaded += TextEditor_Loaded;
            base.Unloaded += TextEditor_Unloaded;
            base.KeyDown += TextEditor_KeyDown;

            TextEditorCore.FontZoomFactorChanged += TextEditorCore_OnFontZoomFactorChanged;
        }

        private void TextEditor_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            KeyDown?.Invoke(this, e);
        }

        public void Dispose()
        {
            StopCheckingFileStatus();

            TextEditorCore.TextChanging -= TextEditorCore_OnTextChanging;
            TextEditorCore.SelectionChanged -= TextEditorCore_OnSelectionChanged;
            TextEditorCore.KeyDown -= TextEditorCore_OnKeyDown;
            TextEditorCore.CopyTextToWindowsClipboardRequested -= TextEditorCore_CopyTextToWindowsClipboardRequested;
            TextEditorCore.CutSelectedTextToWindowsClipboardRequested -= TextEditorCore_CutSelectedTextToWindowsClipboardRequested;
            TextEditorCore.ReloadFileRequested -= TextEditorCore_OnReloadFileRequested;

            if (TextEditorCore.ContextFlyout is TextEditorContextFlyout contextFlyout)
            {
                contextFlyout.Dispose();
            }

            ThemeSettingsService.OnThemeChanged -= ThemeSettingsService_OnThemeChanged;

            Unloaded?.Invoke(this, new RoutedEventArgs());

            base.Loaded -= TextEditor_Loaded;
            base.Unloaded -= TextEditor_Unloaded;
            base.KeyDown -= TextEditor_KeyDown;

            TextEditorCore.FontZoomFactorChanged -= TextEditorCore_OnFontZoomFactorChanged;

            _contentPreviewExtension?.Dispose();

            if (SplitPanel != null)
            {
                SplitPanel.KeyDown -= SplitPanel_OnKeyDown;
                UnloadObject(SplitPanel);
            }

            if (SideBySideDiffViewer != null)
            {
                SideBySideDiffViewer.OnCloseEvent -= SideBySideDiffViewer_OnCloseEvent;
                SideBySideDiffViewer.MergeRequested -= SideBySideDiffViewer_OnMergeRequested;
                SideBySideDiffViewer.Dispose();
                UnloadObject(SideBySideDiffViewer);
            }

            if (FindAndReplacePlaceholder != null && FindAndReplacePlaceholder.Content is FindAndReplaceControl findAndReplaceControl)
            {
                findAndReplaceControl.Dispose();
                UnloadObject(FindAndReplacePlaceholder);
            }

            if (GoToPlaceholder != null && GoToPlaceholder.Content is GoToControl goToControl)
            {
                goToControl.Dispose();
                UnloadObject(GoToPlaceholder);
            }

            _fileStatusSemaphoreSlim.Dispose();
            TextEditorCore.Dispose();
        }

        private async void ThemeSettingsService_OnThemeChanged(object sender, ElementTheme theme)
        {
            await Dispatcher.CallOnUIThreadAsync(() =>
            {
                if (Mode == TextEditorMode.DiffPreview)
                {
                    RenderSideBySideDiff(theme);
                    Task.Factory.StartNew(async () =>
                    {
                        await Dispatcher.CallOnUIThreadAsync(() => { SideBySideDiffViewer.Focus(); });
                    });
                }
            });
        }

        public async Task RenameAsync(string newFileName)
        {
            if (EditingFile == null)
            {
                FileNamePlaceholder = newFileName;
            }
            else
            {
                await EditingFile.RenameAsync(newFileName);
            }

            UpdateDocumentInfo();

            FileRenamed?.Invoke(this, EventArgs.Empty);
        }

        public string GetText()
        {
            return TextEditorCore.GetText();
        }

        public string GetSelectedText()
        {
            var selection = TextEditorCore.Document.Selection;
            return selection.StartPosition == selection.EndPosition ? string.Empty : selection.Text;
        }

        public string RestoreNullCharacters(string text)
        {
            return NullCharacterUtility.Restore(text, _nullCharacterSymbol);
        }

        public bool CanEditSelectedLines()
        {
            return Mode == TextEditorMode.Editing &&
                   !_isContentPreviewPanelOpened &&
                   TextEditorCore.IsEnabled &&
                   TextEditorCore.HasMultipleSelectedLines();
        }

        public void SortSelectedLines()
        {
            if (!CanEditSelectedLines()) return;
            TextEditorCore.SortSelectedLines();
        }

        public int RemoveDuplicateSelectedLines()
        {
            return CanEditSelectedLines() ? TextEditorCore.RemoveDuplicateSelectedLines() : 0;
        }

        private bool IsUntitledDocument()
        {
            return EditingFile == null && string.Equals(FileNamePlaceholder, _defaultNewFileName, StringComparison.Ordinal);
        }

        private string GetUntitledDocumentTitle()
        {
            return IsUntitledDocument() ? DocumentTitleUtility.GetTitle(GetText()) : null;
        }

        public TextEditorStateMetaData GetTextEditorStateMetaData()
        {
            TextEditorCore.GetScrollViewerPosition(out var horizontalOffset, out var verticalOffset);
            TextEditorCore.GetTextSelectionPosition(out var textSelectionStartPosition, out var textSelectionEndPosition);

            var metaData = new TextEditorStateMetaData
            {
                FileNamePlaceholder = FileNamePlaceholder,
                LastSavedEncoding = EncodingUtility.GetEncodingName(LastSavedSnapshot.Encoding),
                LastSavedLineEnding = LineEndingUtility.GetLineEndingName(LastSavedSnapshot.LineEnding),
                DateModifiedFileTime = LastSavedSnapshot.DateModifiedFileTime,
                HasEditingFile = EditingFile != null,
                IsModified = IsModified,
                SelectionStartPosition = textSelectionStartPosition,
                SelectionEndPosition = textSelectionEndPosition,
                WrapWord = TextEditorCore.TextWrapping == TextWrapping.Wrap ||
                           TextEditorCore.TextWrapping == TextWrapping.WrapWholeWords,
                ScrollViewerHorizontalOffset = horizontalOffset,
                ScrollViewerVerticalOffset = verticalOffset,
                FontZoomFactor = TextEditorCore.GetFontZoomFactor() / 100,
                IsContentPreviewPanelOpened = _isContentPreviewPanelOpened,
                IsInDiffPreviewMode = Mode == TextEditorMode.DiffPreview && _fileComparison == null
            };

            if (RequestedEncoding != null)
            {
                metaData.RequestedEncoding = EncodingUtility.GetEncodingName(RequestedEncoding);
            }

            if (RequestedLineEnding != null)
            {
                metaData.RequestedLineEnding = LineEndingUtility.GetLineEndingName(RequestedLineEnding.Value);
            }

            return metaData;
        }

        private void TextEditor_Loaded(object sender, RoutedEventArgs e)
        {
            Loaded?.Invoke(this, e);

            StartCheckingFileStatusPeriodically();

            TextEditorCore.TryInsertNewLogEntry();

            if (Mode == TextEditorMode.DiffPreview) RenderSideBySideDiff(ThemeSettingsService.ThemeMode);
        }

        private void TextEditor_Unloaded(object sender, RoutedEventArgs e)
        {
            Unloaded?.Invoke(this, e);
            StopCheckingFileStatus();
        }

        public async void StartCheckingFileStatusPeriodically()
        {
            if (EditingFile == null) return;
            StopCheckingFileStatus();
            var cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;
            _fileStatusCheckerCancellationTokenSource = cancellationTokenSource;

            try
            {
                await Task.Run(async () =>
                {
                    while (!cancellationToken.IsCancellationRequested)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(_fileStatusCheckerDelayInSec), cancellationToken);
                        LoggingService.LogInfo($"[{nameof(TextEditor)}] Checking file status for \"{EditingFile.Path}\".", consoleOnly: true);
                        await CheckAndUpdateFileStatusAsync(cancellationToken);
                        await Task.Delay(TimeSpan.FromSeconds(_fileStatusCheckerPollingRateInSec), cancellationToken);
                    }
                }, cancellationToken);
            }
            catch (TaskCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(TextEditor)}] Failed to check status for file [{EditingFile?.Path}]: {ex.Message}");
            }
        }

        public void StopCheckingFileStatus()
        {
            if (_fileStatusCheckerCancellationTokenSource?.IsCancellationRequested == false)
            {
                _fileStatusCheckerCancellationTokenSource.Cancel();
            }
        }

        private async Task CheckAndUpdateFileStatusAsync(CancellationToken cancellationToken)
        {
            if (EditingFile == null) return;

            await _fileStatusSemaphoreSlim.WaitAsync(cancellationToken);

            try
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                FileModificationState? newState = null;

                if (!await FileSystemUtility.FileExistsAsync(EditingFile))
                {
                    newState = FileModificationState.RenamedMovedOrDeleted;
                }
                else
                {
                    long fileModifiedTime = await FileSystemUtility.GetDateModifiedAsync(EditingFile);
                    newState = fileModifiedTime != LastSavedSnapshot.DateModifiedFileTime ?
                        FileModificationState.Modified :
                        FileModificationState.Untouched;
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                await Dispatcher.CallOnUIThreadAsync(() =>
                {
                    FileModificationState = newState.Value;
                });
            }
            finally
            {
                _fileStatusSemaphoreSlim.Release();
            }
        }

        private KeyboardCommandHandler GetKeyboardCommandHandler()
        {
            return new KeyboardCommandHandler(new List<IKeyboardCommand<KeyRoutedEventArgs>>
            {
                new KeyboardCommand<KeyRoutedEventArgs>(true, false, false, VirtualKey.F, (args) => ShowFindAndReplaceControl(showReplaceBar: false)),
                new KeyboardCommand<KeyRoutedEventArgs>(true, false, true, VirtualKey.F, (args) => ShowFindAndReplaceControl(showReplaceBar: true)),
                new KeyboardCommand<KeyRoutedEventArgs>(true, false, false, VirtualKey.H, (args) => ShowFindAndReplaceControl(showReplaceBar: true)),
                new KeyboardCommand<KeyRoutedEventArgs>(true, false, false, VirtualKey.G, (args) => ShowGoToControl()),
                new KeyboardCommand<KeyRoutedEventArgs>(false, true, false, VirtualKey.P, (args) => { if (FileTypeUtility.IsPreviewSupported(FileType)) ShowHideContentPreview(); }),
                new KeyboardCommand<KeyRoutedEventArgs>(false, true, false, VirtualKey.D, (args) => ShowHideSideBySideDiffViewer()),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.F3, (args) =>
                    InitiateFindAndReplace(new FindAndReplaceEventArgs (_lastSearchContext, string.Empty, FindAndReplaceMode.FindOnly, SearchDirection.Next), out _)),
                new KeyboardCommand<KeyRoutedEventArgs>(false, false, true, VirtualKey.F3, (args) =>
                    InitiateFindAndReplace(new FindAndReplaceEventArgs (_lastSearchContext, string.Empty, FindAndReplaceMode.FindOnly, SearchDirection.Previous), out _)),
                new KeyboardCommand<KeyRoutedEventArgs>(VirtualKey.Escape, (args) => { OnEscapeKeyDown(); }, shouldHandle: false, shouldSwallow: true)
            });
        }

        public void Init(TextFile textFile, StorageFile file, bool resetLastSavedSnapshot = true, bool clearUndoQueue = true, bool isModified = false, bool resetText = true)
        {
            _loaded = false;
            EditingFile = file;
            RequestedEncoding = null;
            RequestedLineEnding = null;
            if (resetText)
            {
                if (!ReferenceEquals(textFile, LastSavedSnapshot))
                {
                    _nullCharacterSymbol = null;
                }

                TextEditorCore.SetText(NullCharacterUtility.Hide(textFile.Content, ref _nullCharacterSymbol));
            }
            if (resetLastSavedSnapshot)
            {
                textFile.Content = TextEditorCore.GetText();
                LastSavedSnapshot = textFile;
            }
            if (clearUndoQueue)
            {
                TextEditorCore.ClearUndoQueue();
            }
            IsModified = isModified;
            _loaded = true;
        }

        public async Task ReloadFromEditingFileAsync(Encoding encoding = null)
        {
            if (EditingFile != null)
            {
                var textFile = await FileSystemUtility.ReadFileAsync(EditingFile, encoding: encoding);
                Init(textFile, EditingFile, clearUndoQueue: false);
                LineEndingChanged?.Invoke(this, EventArgs.Empty);
                EncodingChanged?.Invoke(this, EventArgs.Empty);
                StartCheckingFileStatusPeriodically();
                CloseSideBySideDiffViewer();
                HideGoToControl();
                FileReloaded?.Invoke(this, EventArgs.Empty);
                AnalyticsService.TrackEvent(encoding == null ? "OnFileReloaded" : "OnFileReopenedWithEncoding");
            }
        }

        public void ResetEditorState(TextEditorStateMetaData metadata, string newText = null)
        {
            if (!string.IsNullOrEmpty(metadata.RequestedEncoding))
            {
                TryChangeEncoding(EncodingUtility.GetEncodingByName(metadata.RequestedEncoding));
            }

            if (!string.IsNullOrEmpty(metadata.RequestedLineEnding))
            {
                TryChangeLineEnding(LineEndingUtility.GetLineEndingByName(metadata.RequestedLineEnding));
            }

            if (newText != null)
            {
                TextEditorCore.SetText(NullCharacterUtility.Hide(newText, ref _nullCharacterSymbol));
            }

            TextEditorCore.TextWrapping = metadata.WrapWord ? TextWrapping.Wrap : TextWrapping.NoWrap;
            TextEditorCore.FontSize = metadata.FontZoomFactor * AppSettingsService.EditorFontSize;
            TextEditorCore.SetTextSelectionPosition(metadata.SelectionStartPosition, metadata.SelectionEndPosition);
            TextEditorCore.SetScrollViewerInitPosition(metadata.ScrollViewerHorizontalOffset, metadata.ScrollViewerVerticalOffset);
            TextEditorCore.ClearUndoQueue();
        }

        public void RevertAllChanges()
        {
            Init(LastSavedSnapshot, EditingFile, clearUndoQueue: false);
            ChangeReverted?.Invoke(this, EventArgs.Empty);
        }

        public bool TryChangeEncoding(Encoding encoding)
        {
            if (encoding == null) return false;

            if (!EncodingUtility.Equals(LastSavedSnapshot.Encoding, encoding))
            {
                RequestedEncoding = encoding;
                IsModified = true;
                EncodingChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }

            if (RequestedEncoding != null && EncodingUtility.Equals(LastSavedSnapshot.Encoding, encoding))
            {
                RequestedEncoding = null;
                IsModified = !NoChangesSinceLastSaved();
                EncodingChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            return false;
        }

        public bool TryChangeLineEnding(LineEnding lineEnding)
        {
            if (LastSavedSnapshot.LineEnding != lineEnding)
            {
                RequestedLineEnding = lineEnding;
                IsModified = true;
                LineEndingChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }

            if (RequestedLineEnding != null && LastSavedSnapshot.LineEnding == lineEnding)
            {
                RequestedLineEnding = null;
                IsModified = !NoChangesSinceLastSaved();
                LineEndingChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            return false;
        }

        public LineEnding GetLineEnding()
        {
            return RequestedLineEnding ?? LastSavedSnapshot.LineEnding;
        }

        public Encoding GetEncoding()
        {
            return RequestedEncoding ?? LastSavedSnapshot.Encoding;
        }

        private void OpenSplitView(IContentPreviewExtension extension)
        {
            HideFindAndReplaceControl();
            HideGoToControl();
            SplitPanel.Content = extension;
            SplitPanel.Visibility = Visibility.Visible;
            if (EditorPanel != null) EditorPanel.Visibility = Visibility.Collapsed;
            AnalyticsService.TrackEvent("MarkdownContentPreview_Opened");
            _isContentPreviewPanelOpened = true;
            ModeChanged?.Invoke(this, EventArgs.Empty);
            extension.Focus();
        }

        private void CloseSplitView()
        {
            HideFindAndReplaceControl();
            HideGoToControl();
            SplitPanel.Visibility = Visibility.Collapsed;
            if (EditorPanel != null) EditorPanel.Visibility = Visibility.Visible;
            _isContentPreviewPanelOpened = false;
            ModeChanged?.Invoke(this, EventArgs.Empty);
            TextEditorCore.ResetFocusAndScrollToPreviousPosition();
        }

        public void OpenContentPreview()
        {
            if (!FileTypeUtility.IsPreviewSupported(FileType) || _isContentPreviewPanelOpened) return;
            ShowHideContentPreview();
        }

        public void CloseContentPreview()
        {
            if (!_isContentPreviewPanelOpened) return;
            ShowHideContentPreview();
        }

        public void ShowHideContentPreview()
        {
            if (_contentPreviewExtension == null)
            {
                _contentPreviewExtension = ExtensionProvider?.GetContentPreviewExtension(FileType);
                if (_contentPreviewExtension == null) return;
                _contentPreviewExtension.Bind(TextEditorCore, () => EditingFilePath);
            }

            if (SplitPanel == null) LoadSplitView();

            if (!_isContentPreviewPanelOpened)
            {
                _contentPreviewExtension.IsExtensionEnabled = true;
                OpenSplitView(_contentPreviewExtension);
            }
            else
            {
                _contentPreviewExtension.IsExtensionEnabled = false;
                CloseSplitView();
            }
        }

        public void OpenSideBySideDiffViewer()
        {
            if (string.Equals(LastSavedSnapshot.Content, TextEditorCore.GetText())) return;
            if (Mode == TextEditorMode.DiffPreview && _fileComparison == null) return;
            _fileComparison = null;
            ShowSideBySideDiffViewer();
        }

        public void OpenSideBySideDiffViewer(FileComparison fileComparison)
        {
            _fileComparison = fileComparison;
            ShowSideBySideDiffViewer();
        }

        private void ShowSideBySideDiffViewer()
        {
            if (SideBySideDiffViewer == null) LoadSideBySideDiffViewer();
            Mode = TextEditorMode.DiffPreview;
            TextEditorCore.IsEnabled = false;
            EditorRowDefinition.Height = new GridLength(0);
            SideBySideDiffViewRowDefinition.Height = new GridLength(1, GridUnitType.Star);
            SideBySideDiffViewer.Visibility = Visibility.Visible;
            RenderSideBySideDiff(ThemeSettingsService.ThemeMode);
            SideBySideDiffViewer.Focus();
            AnalyticsService.TrackEvent("SideBySideDiffViewer_Opened");
        }

        private void RenderSideBySideDiff(ElementTheme theme)
        {
            SideBySideDiffViewer.SetTitles(_fileComparison?.First.Title, _fileComparison?.Second.Title);

            if (_fileComparison == null)
            {
                SideBySideDiffViewer.RenderDiff(LastSavedSnapshot.Content, TextEditorCore.GetText(), theme, canMergeIntoLeft: false);
            }
            else
            {
                SideBySideDiffViewer.RenderDiff(_fileComparison.First.GetText(), _fileComparison.Second.GetText(), theme, canMergeIntoLeft: true);
            }
        }

        private async void SideBySideDiffViewer_OnMergeRequested(object sender, TextMerge merge)
        {
            if (_fileComparison != null)
            {
                await _fileComparison.MergeAsync(merge);
            }
            else if (!merge.IsIntoLeft)
            {
                TryMerge(merge);
            }

            if (Mode == TextEditorMode.DiffPreview) RenderSideBySideDiff(ThemeSettingsService.ThemeMode);
        }

        public bool TryMerge(TextMerge merge)
        {
            if (!string.Equals(GetText(), merge.TargetText, StringComparison.Ordinal)) return false;
            TextEditorCore.ReplaceText(merge.Start, merge.Length, merge.NewText);
            return true;
        }

        public void CloseSideBySideDiffViewer()
        {
            if (Mode != TextEditorMode.DiffPreview) return;
            _fileComparison = null;
            Mode = TextEditorMode.Editing;
            TextEditorCore.IsEnabled = true;
            EditorRowDefinition.Height = new GridLength(1, GridUnitType.Star);
            SideBySideDiffViewRowDefinition.Height = new GridLength(0);
            SideBySideDiffViewer.Visibility = Visibility.Collapsed;
            SideBySideDiffViewer.StopRenderingAndClearCache();
            TextEditorCore.ResetFocusAndScrollToPreviousPosition();
        }

        private void ShowHideSideBySideDiffViewer()
        {
            if (Mode != TextEditorMode.DiffPreview)
            {
                OpenSideBySideDiffViewer();
            }
            else
            {
                CloseSideBySideDiffViewer();
            }
        }

        public void GetLineColumnSelection(
            out int startLine,
            out int endLine,
            out int startColumn,
            out int endColumn,
            out int selected,
            out int lineCount)
        {
            TextEditorCore.GetLineColumnSelection(
                out startLine,
                out endLine,
                out startColumn,
                out endColumn,
                out selected,
                out lineCount,
                GetLineEnding());
        }

        public double GetFontZoomFactor()
        {
            return TextEditorCore.GetFontZoomFactor();
        }

        public void SetFontZoomFactor(double fontZoomFactor)
        {
            TextEditorCore.SetFontZoomFactor(fontZoomFactor);
        }

        public bool IsEditorEnabled()
        {
            return TextEditorCore.IsEnabled;
        }

        public async Task SaveContentToFileAndUpdateEditorStateAsync(StorageFile file)
        {
            if (Mode == TextEditorMode.DiffPreview) CloseSideBySideDiffViewer();
            TextFile textFile = await SaveContentToFileAsync(file);
            FileModificationState = FileModificationState.Untouched;
            Init(textFile, file, clearUndoQueue: false, resetText: false);
            FileSaved?.Invoke(this, EventArgs.Empty);
            StartCheckingFileStatusPeriodically();
        }

        private async Task<TextFile> SaveContentToFileAsync(StorageFile file)
        {
            var text = TextEditorCore.GetText();
            var encoding = RequestedEncoding ?? LastSavedSnapshot.Encoding;
            var lineEnding = RequestedLineEnding ?? LastSavedSnapshot.LineEnding;
            await FileSystemUtility.WriteTextToFileAsync(file, LineEndingUtility.ApplyLineEnding(RestoreNullCharacters(text), lineEnding), encoding);
            var newFileModifiedTime = await FileSystemUtility.GetDateModifiedAsync(file);
            return new TextFile(text, encoding, lineEnding, newFileModifiedTime);
        }

        public string GetContentForSharing()
        {
            return TextEditorCore.Document.Selection.StartPosition == TextEditorCore.Document.Selection.EndPosition ?
                TextEditorCore.GetText() :
                TextEditorCore.Document.Selection.Text;
        }

        public void TypeText(string text)
        {
            if (TextEditorCore.IsEnabled)
            {
                TextEditorCore.Document.Selection.TypeText(text);
            }
        }

        public void Focus()
        {
            if (Mode == TextEditorMode.DiffPreview)
            {
                SideBySideDiffViewer.Focus();
            }
            else if (_isContentPreviewPanelOpened)
            {
                _contentPreviewExtension?.Focus();
            }
            else if (Mode == TextEditorMode.Editing)
            {
                TextEditorCore.ResetFocusAndScrollToPreviousPosition();
            }
        }

        public FlyoutBase GetContextFlyout()
        {
            return TextEditorCore.ContextFlyout;
        }

        public void CopyTextToWindowsClipboard(TextControlCopyingToClipboardEventArgs args)
        {
            if (args != null)
            {
                args.Handled = true;
            }

            if (AppSettingsService.IsSmartCopyEnabled)
            {
                TextEditorCore.SmartlyTrimTextSelection();
            }

            CopyTextToWindowsClipboardInternal(true);
        }

        public void CutSelectedTextToWindowsClipboard(TextControlCuttingToClipboardEventArgs args)
        {
            if (args != null)
            {
                args.Handled = true;
            }

            CopyTextToWindowsClipboardInternal(false);
            TextEditorCore.Document.Selection.SetText(TextSetOptions.None, string.Empty);
        }

        private void CopyTextToWindowsClipboardInternal(bool clearLineSelection)
        {
            try
            {
                DataPackage dataPackage = new DataPackage { RequestedOperation = DataPackageOperation.Copy };

                var isTextSelected = TextEditorCore.Document.Selection.Length != 0;
                var cursorPosition = TextEditorCore.Document.Selection.StartPosition;

                if (!isTextSelected)
                {
                    TextEditorCore.Document.Selection.Expand(TextRangeUnit.Paragraph);
                }

                var text = LineEndingUtility.ApplyLineEnding(TextEditorCore.Document.Selection.Text, GetLineEnding());
                dataPackage.SetText(text);

                if (clearLineSelection && !isTextSelected)
                {
                    TextEditorCore.Document.Selection.SetRange(cursorPosition, cursorPosition);
                }

                Clipboard.SetContentWithOptions(dataPackage, new ClipboardContentOptions() { IsAllowedInHistory = true, IsRoamable = true });
                Clipboard.Flush();
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(TextEditor)}] Failed to copy plain text to Windows clipboard: {ex.Message}");
            }
        }

        public bool NoChangesSinceLastSaved(bool compareTextOnly = false)
        {
            if (!_loaded) return true;

            if (!compareTextOnly)
            {
                if (RequestedLineEnding != null)
                {
                    return false;
                }

                if (RequestedEncoding != null)
                {
                    return false;
                }
            }

            return string.Equals(LastSavedSnapshot.Content, TextEditorCore.GetText());
        }

        private void OnEscapeKeyDown()
        {
            if (FindAndReplacePlaceholder != null && FindAndReplacePlaceholder.Visibility == Visibility.Visible)
            {
                HideFindAndReplaceControl();
                FocusActiveEditorOrPreview();
            }
            else if (GoToPlaceholder != null && GoToPlaceholder.Visibility == Visibility.Visible)
            {
                HideGoToControl();
                TextEditorCore.Focus(FocusState.Programmatic);
            }
            else if (_isContentPreviewPanelOpened)
            {
                _contentPreviewExtension.IsExtensionEnabled = false;
                CloseSplitView();
            }
        }

        private void FocusActiveEditorOrPreview()
        {
            if (_isContentPreviewPanelOpened)
            {
                _contentPreviewExtension?.Focus();
            }
            else
            {
                TextEditorCore.Focus(FocusState.Programmatic);
            }
        }

        private void LoadSplitView()
        {
            FindName("SplitPanel");
            SplitPanel.Visibility = Visibility.Collapsed;
            SplitPanel.KeyDown += SplitPanel_OnKeyDown;
        }

        private void LoadSideBySideDiffViewer()
        {
            FindName("SideBySideDiffViewer");
            SideBySideDiffViewer.Visibility = Visibility.Collapsed;
            SideBySideDiffViewer.OnCloseEvent += SideBySideDiffViewer_OnCloseEvent;
            SideBySideDiffViewer.MergeRequested += SideBySideDiffViewer_OnMergeRequested;
        }

        private void SideBySideDiffViewer_OnCloseEvent(object sender, EventArgs e)
        {
            CloseSideBySideDiffViewer();
        }

        private void SplitPanel_OnKeyDown(object sender, KeyRoutedEventArgs e)
        {
            var result = _keyboardCommandHandler.Handle(e);
            if (result.ShouldHandle)
            {
                e.Handled = true;
            }
        }

        private void TextEditorCore_OnSelectionChanged(object sender, RoutedEventArgs e)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private void TextEditorCore_OnFontZoomFactorChanged(object sender, double e)
        {
            FontZoomFactorChanged?.Invoke(this, EventArgs.Empty);
        }

        private void TextEditorCore_OnKeyDown(object sender, KeyRoutedEventArgs e)
        {
            var ctrl = Window.Current.CoreWindow.GetKeyState(VirtualKey.Control);
            var alt = Window.Current.CoreWindow.GetKeyState(VirtualKey.Menu);

            if (FindAndReplacePlaceholder?.Visibility == Visibility.Visible && !ctrl.HasFlag(CoreVirtualKeyStates.Down) && !alt.HasFlag(CoreVirtualKeyStates.Down))
            {
                if (e.Key == VirtualKey.F3)
                {
                    return;
                }
            }

            var result = _keyboardCommandHandler.Handle(e);
            if (result.ShouldHandle)
            {
                e.Handled = true;
            }
        }

        private void TextEditorCore_OnTextChanging(RichEditBox textEditor, RichEditBoxTextChangingEventArgs args)
        {
            if (!args.IsContentChanging || !_loaded) return;
            if (IsModified)
            {
                IsModified = !NoChangesSinceLastSaved();
            }
            else
            {
                IsModified = !NoChangesSinceLastSaved(compareTextOnly: true);
            }
            TextChanging?.Invoke(this, EventArgs.Empty);

            GoToPlaceholder?.Dismiss();
        }

        private void TextEditorCore_CopyTextToWindowsClipboardRequested(object sender, TextControlCopyingToClipboardEventArgs e)
        {
            CopyTextToWindowsClipboard(e);
        }

        private void TextEditorCore_CutSelectedTextToWindowsClipboardRequested(object sender, TextControlCuttingToClipboardEventArgs e)
        {
            CutSelectedTextToWindowsClipboard(e);
        }

        private void TextEditorCore_OnReloadFileRequested(object sender, EventArgs e)
        {
            ReloadFileRequested?.Invoke(this, EventArgs.Empty);
        }

        private void FindAndReplaceControl_OnToggleReplaceModeButtonClicked(object sender, bool showReplaceBar)
        {
            ShowFindAndReplaceControl(showReplaceBar);
        }

        public void ShowFindAndReplaceControl(bool showReplaceBar)
        {
            if (!TextEditorCore.IsEnabled || Mode != TextEditorMode.Editing)
            {
                return;
            }

            if (_isContentPreviewPanelOpened)
            {
                showReplaceBar = false;
            }

            GoToPlaceholder?.Dismiss();

            if (FindAndReplacePlaceholder == null)
            {
                FindName("FindAndReplacePlaceholder");
            }

            var findAndReplace = (FindAndReplaceControl)FindAndReplacePlaceholder.Content;

            if (findAndReplace == null) return;

            findAndReplace.SetReplaceAvailable(!_isContentPreviewPanelOpened);
            FindAndReplacePlaceholder.Height = findAndReplace.GetHeight(showReplaceBar);
            findAndReplace.ShowReplaceBar(showReplaceBar);

            if (FindAndReplacePlaceholder.Visibility == Visibility.Collapsed)
            {
                FindAndReplacePlaceholder.Show();
            }

            var searchString = _isContentPreviewPanelOpened
                ? _contentPreviewExtension?.GetSearchString()
                : TextEditorCore.GetSearchString();

            findAndReplace.Focus(searchString ?? string.Empty, FindAndReplaceMode.FindOnly);
        }

        public void HideFindAndReplaceControl()
        {
            FindAndReplacePlaceholder?.Dismiss();
        }

        private async void FindAndReplaceControl_OnFindAndReplaceButtonClicked(object sender, FindAndReplaceEventArgs e)
        {
            if (_isContentPreviewPanelOpened)
            {
                _contentPreviewExtension?.Focus();
            }
            else
            {
                TextEditorCore.Focus(FocusState.Programmatic);
            }

            InitiateFindAndReplace(e, out bool found);

            if (!(sender is Button))
            {
                if (found)
                {
                    await Task.Delay(10);
                }
                FindAndReplaceControl.Focus(string.Empty, _isContentPreviewPanelOpened ? FindAndReplaceMode.FindOnly : e.FindAndReplaceMode);
            }
        }

        private void InitiateFindAndReplace(FindAndReplaceEventArgs findAndReplaceEventArgs, out bool found)
        {
            found = false;

            if (string.IsNullOrEmpty(findAndReplaceEventArgs.SearchContext.SearchText)) return;

            bool regexError = false;

            if (FindAndReplacePlaceholder?.Visibility == Visibility.Visible)
                _lastSearchContext = findAndReplaceEventArgs.SearchContext;

            if (_isContentPreviewPanelOpened)
            {
                if (findAndReplaceEventArgs.FindAndReplaceMode != FindAndReplaceMode.FindOnly) return;

                found = _contentPreviewExtension != null && _contentPreviewExtension.TryFindAndSelect(
                    findAndReplaceEventArgs.SearchContext,
                    findAndReplaceEventArgs.SearchDirection,
                    out regexError);
            }
            else
            {
                switch (findAndReplaceEventArgs.FindAndReplaceMode)
                {
                    case FindAndReplaceMode.FindOnly:
                        found = findAndReplaceEventArgs.SearchDirection == SearchDirection.Next
                            ? TextEditorCore.TryFindNextAndSelect(
                                findAndReplaceEventArgs.SearchContext,
                                stopAtEof: false,
                                out regexError)
                            : TextEditorCore.TryFindPreviousAndSelect(
                                findAndReplaceEventArgs.SearchContext,
                                stopAtBof: false,
                                out regexError);
                        break;
                    case FindAndReplaceMode.Replace:
                        found = findAndReplaceEventArgs.SearchDirection == SearchDirection.Next
                            ? TextEditorCore.TryFindNextAndReplace(
                                findAndReplaceEventArgs.SearchContext,
                                findAndReplaceEventArgs.ReplaceText,
                                out regexError)
                            : TextEditorCore.TryFindPreviousAndReplace(
                                findAndReplaceEventArgs.SearchContext,
                                findAndReplaceEventArgs.ReplaceText,
                                out regexError);
                        break;
                    case FindAndReplaceMode.ReplaceAll:
                        found = TextEditorCore.TryFindAndReplaceAll(
                            findAndReplaceEventArgs.SearchContext,
                            findAndReplaceEventArgs.ReplaceText,
                            out regexError);
                        break;
                }
            }

            if (!found)
            {
                if (findAndReplaceEventArgs.SearchContext.UseRegex && regexError)
                {
                    NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("FindAndReplace_NotificationMsg_InvalidRegex"), 1500);
                }
                else
                {
                    NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("FindAndReplace_NotificationMsg_NotFound"), 1500);
                }
            }
        }

        private void FindAndReplacePlaceholder_Closed(object sender, InAppNotificationClosedEventArgs e)
        {
            FindAndReplacePlaceholder.Visibility = Visibility.Collapsed;
        }

        private void FindAndReplaceControl_OnDismissKeyDown(object sender, RoutedEventArgs e)
        {
            FindAndReplacePlaceholder?.Dismiss();
            FocusActiveEditorOrPreview();
        }

        public void ShowGoToControl()
        {
            if (!TextEditorCore.IsEnabled || Mode != TextEditorMode.Editing || _isContentPreviewPanelOpened) return;

            FindAndReplacePlaceholder?.Dismiss();

            if (GoToPlaceholder == null)
                FindName("GoToPlaceholder");

            var goToControl = (GoToControl)GoToPlaceholder.Content;

            if (goToControl == null) return;

            GoToPlaceholder.Height = goToControl.GetHeight();

            if (GoToPlaceholder.Visibility == Visibility.Collapsed)
                GoToPlaceholder.Show();

            GetLineColumnSelection(out var startLine, out _, out _, out _, out _, out var lineCount);
            goToControl.SetLineData(startLine, lineCount);
            goToControl.Focus();
        }

        public void HideGoToControl()
        {
            GoToPlaceholder?.Dismiss();
        }

        private void GoToControl_OnGoToButtonClicked(object sender, GoToEventArgs e)
        {
            var found = false;

            if (int.TryParse(e.SearchLine, out var line))
            {
                found = TextEditorCore.GoTo(line);
            }

            if (!found)
            {
                GoToControl.Focus();
                NotificationCenter.Instance.PostNotification(_resourceLoader.GetString("FindAndReplace_NotificationMsg_NotFound"), 1500);
            }
            else
            {
                HideGoToControl();
                TextEditorCore.Focus(FocusState.Programmatic);
            }
        }

        private void GoToPlaceholder_Closed(object sender, InAppNotificationClosedEventArgs e)
        {
            GoToPlaceholder.Visibility = Visibility.Collapsed;
        }

        private void GoToControl_OnDismissKeyDown(object sender, RoutedEventArgs e)
        {
            GoToPlaceholder.Dismiss();
            TextEditorCore.Focus(FocusState.Programmatic);
        }
    }
}
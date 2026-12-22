namespace Notepads.Core
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Windows.Storage;
    using Windows.Storage.AccessCache;
    using Notepads.Controls.TextEditor;
    using Notepads.Core.SessionDataModels;
    using Notepads.Models;
    using Notepads.Services;
    using Notepads.Utilities;
    using Windows.System;

    public sealed class SessionDataCorruptedException : Exception
    {
        public SessionDataCorruptedException(string message) : base(message)
        {
        }
    }

    internal sealed class SessionManager : ISessionManager, IDisposable
    {
        private static readonly TimeSpan SaveInterval = TimeSpan.FromSeconds(7);
        private readonly INotepadsCore _notepadsCore;
        private readonly SemaphoreSlim _semaphoreSlim;
        private readonly ConcurrentDictionary<Guid, TextEditorSessionDataV1> _sessionDataCache;
        private readonly ConcurrentDictionary<Guid, int> _changeCounts;
        private readonly Dictionary<Guid, TextEditorSessionDataV1> _lastSavedSessionData;
        private readonly List<TextEditorSessionDataV1> _unrecoveredSessionData;
        private string _lastSessionJsonStr;
        private bool _loaded;
        private Timer _timer;

        private readonly string _backupFolderName;
        private readonly string _sessionMetaDataFileName;

        public SessionManager(INotepadsCore notepadsCore, string backupFolderName, string sessionMetaDataFileName)
        {
            _notepadsCore = notepadsCore;
            _backupFolderName = backupFolderName;
            _sessionMetaDataFileName = sessionMetaDataFileName;
            _semaphoreSlim = new SemaphoreSlim(1, 1);
            _sessionDataCache = new ConcurrentDictionary<Guid, TextEditorSessionDataV1>();
            _changeCounts = new ConcurrentDictionary<Guid, int>();
            _lastSavedSessionData = new Dictionary<Guid, TextEditorSessionDataV1>();
            _unrecoveredSessionData = new List<TextEditorSessionDataV1>();
            _loaded = false;

            foreach (var editor in _notepadsCore.GetAllTextEditors())
            {
                BindEditorContentStateChangeEvent(this, editor);
            }

            _notepadsCore.TextEditorLoaded += BindEditorContentStateChangeEvent;
            _notepadsCore.TextEditorUnloaded += UnbindEditorContentStateChangeEvent;
        }

        public bool IsBackupEnabled { get; set; }

        public async Task<int> LoadLastSessionAsync()
        {
            if (_loaded)
            {
                return 0;
            }

            bool sessionDataFileExists = await SessionUtility.IsSessionMetaDataFileExists(_sessionMetaDataFileName);

            if (!sessionDataFileExists)
            {
                return 0;
            }

            NotepadsSessionDataV1 sessionData;

            try
            {
                string sessionDataContent = await SessionUtility.GetSerializedSessionMetaDataAsync(_sessionMetaDataFileName);
                var json = JsonDocument.Parse(sessionDataContent);
                var version = json.RootElement.GetProperty("Version").GetInt32();

                if (version == 1)
                {
                    sessionData = JsonSerializer.Deserialize<NotepadsSessionDataV1>(sessionDataContent);
                }
                else
                {
                    throw new Exception($"Invalid version found in session metadata: {version}");
                }
            }
            catch (Exception ex)
            {
                throw new SessionDataCorruptedException(ex.Message);
            }

            IList<ITextEditor> recoveredEditor = new List<ITextEditor>();

            foreach (var textEditorData in sessionData.TextEditors)
            {
                ITextEditor textEditor;

                try
                {
                    textEditor = await RecoverTextEditorAsync(textEditorData);
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"[{nameof(SessionManager)}] Failed to recover TextEditor: {ex.Message}");
                    AnalyticsService.TrackEvent("SessionManager_FailedToRecoverTextEditor", new Dictionary<string, string>() { { "Exception", ex.Message } });

                    if (await HasBackupFileAsync(textEditorData))
                    {
                        _unrecoveredSessionData.Add(textEditorData);
                    }

                    continue;
                }

                if (textEditor != null)
                {
                    recoveredEditor.Add(textEditor);
                    _sessionDataCache.TryAdd(textEditor.Id, textEditorData);
                    _lastSavedSessionData[textEditor.Id] = textEditorData;
                }
            }

            _notepadsCore.OpenTextEditors(recoveredEditor.ToArray(), sessionData.SelectedTextEditor);
            _notepadsCore.SetTabScrollViewerHorizontalOffset(sessionData.TabScrollViewerHorizontalOffset);

            _loaded = true;

            LoggingService.LogInfo($"[{nameof(SessionManager)}] {_sessionDataCache.Count} tab(s) restored from last session.");

            return _sessionDataCache.Count;
        }

        public async Task<int> RecoverBackupFilesAsync()
        {
            int numberOfRecoveredFiles = 0;

            foreach (StorageFile backupFile in await SessionUtility.GetAllFilesInBackupFolderAsync(_backupFolderName))
            {
                if (backupFile.Name.Contains(".")) continue;

                try
                {
                    await backupFile.RenameAsync(backupFile.Name + "-Corrupted.txt");
                    numberOfRecoveredFiles++;
                }
                catch (Exception)
                {
                }
            }

            return numberOfRecoveredFiles;
        }

        public async Task OpenSessionBackupFolderAsync()
        {
            await Launcher.LaunchFolderAsync(await SessionUtility.GetBackupFolderAsync(_backupFolderName));
        }

        public async Task SaveSessionAsync(Action actionAfterSaving = null)
        {
            if (!IsBackupEnabled)
            {
                LoggingService.LogInfo($"[{nameof(SessionManager)}] Session backup is disabled.");
                return;
            }

            await _semaphoreSlim.WaitAsync();

            try
            {
                if (IsBackupEnabled)
                {
                    await SaveSessionInternalAsync(actionAfterSaving);
                }
            }
            finally
            {
                _semaphoreSlim.Release();
            }
        }

        private async Task SaveSessionInternalAsync(Action actionAfterSaving)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            ITextEditor[] textEditors = _notepadsCore.GetAllTextEditors();

            if ((textEditors == null || textEditors.Length == 0) && _unrecoveredSessionData.Count == 0)
            {
                await ClearSessionDataAsync();
                actionAfterSaving?.Invoke();
                return;
            }

            ITextEditor selectedTextEditor = _notepadsCore.GetSelectedTextEditor();

            NotepadsSessionDataV1 sessionData = new NotepadsSessionDataV1();

            foreach (ITextEditor textEditor in textEditors ?? Array.Empty<ITextEditor>())
            {
                TextEditorSessionDataV1 textEditorSessionData = null;

                try
                {
                    textEditorSessionData = await GetTextEditorSessionDataAsync(textEditor);
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"[{nameof(SessionManager)}] Failed to build TextEditor session data: {ex}");
                    AnalyticsService.TrackEvent("SessionManager_FailedToBuildTextEditorSessionData", new Dictionary<string, string>() { { "Exception", ex.Message } });
                }

                if (textEditorSessionData == null && !_lastSavedSessionData.TryGetValue(textEditor.Id, out textEditorSessionData))
                {
                    continue;
                }

                sessionData.TextEditors.Add(textEditorSessionData);

                if (textEditor == selectedTextEditor)
                {
                    sessionData.SelectedTextEditor = textEditor.Id;
                }
            }

            sessionData.TextEditors.AddRange(_unrecoveredSessionData);

            sessionData.TabScrollViewerHorizontalOffset =
                _notepadsCore.GetTabScrollViewerHorizontalOffset();

            bool sessionDataSaved = false;

            try
            {
                string sessionJsonStr = JsonSerializer.Serialize(sessionData, new JsonSerializerOptions { WriteIndented = true });

                if (_lastSessionJsonStr == null || !string.Equals(_lastSessionJsonStr, sessionJsonStr, StringComparison.OrdinalIgnoreCase))
                {
                    await SessionUtility.SaveSerializedSessionMetaDataAsync(sessionJsonStr, _sessionMetaDataFileName);
                    _lastSessionJsonStr = sessionJsonStr;
                    sessionDataSaved = true;
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(SessionManager)}] Failed to save session metadata: {ex.Message}");
                AnalyticsService.TrackEvent("SessionManager_FailedToSaveSessionMetaData", new Dictionary<string, string>() { { "Exception", ex.Message } });
                actionAfterSaving?.Invoke();
                return;
            }

            if (sessionDataSaved)
            {
                _lastSavedSessionData.Clear();

                foreach (var textEditorSessionData in sessionData.TextEditors)
                {
                    _lastSavedSessionData[textEditorSessionData.Id] = textEditorSessionData;
                }

                try
                {
                    await DeleteOrphanedBackupFilesAsync(sessionData);
                }
                catch (Exception ex)
                {
                    AnalyticsService.TrackEvent("SessionManager_FailedToDeleteOrphanedBackupFiles",
                        new Dictionary<string, string>() { { "Exception", ex.Message } });
                }

                try
                {
                    DeleteOrphanedTokensInFutureAccessList(sessionData);
                }
                catch (Exception ex)
                {
                    AnalyticsService.TrackEvent("SessionManager_FailedToDeleteOrphanedTokensInFutureAccessList",
                        new Dictionary<string, string>() { { "Exception", ex.Message } });
                }
            }

            stopwatch.Stop();

            if (sessionDataSaved)
            {
                LoggingService.LogInfo($"[{nameof(SessionManager)}] Successfully saved the current session. Total time: {stopwatch.Elapsed.TotalMilliseconds} milliseconds.", consoleOnly: true);
            }

            actionAfterSaving?.Invoke();
        }

        private async Task<TextEditorSessionDataV1> GetTextEditorSessionDataAsync(ITextEditor textEditor)
        {
            if (_sessionDataCache.TryGetValue(textEditor.Id, out TextEditorSessionDataV1 textEditorSessionData))
            {
                textEditorSessionData.StateMetaData = textEditor.GetTextEditorStateMetaData();
            }
            else
            {
                _changeCounts.TryGetValue(textEditor.Id, out var changeCount);

                textEditorSessionData = await BuildTextEditorSessionDataAsync(textEditor);

                if (textEditorSessionData == null)
                {
                    return null;
                }

                _sessionDataCache.TryAdd(textEditor.Id, textEditorSessionData);

                if (_changeCounts.TryGetValue(textEditor.Id, out var latestChangeCount) && latestChangeCount != changeCount)
                {
                    _sessionDataCache.TryRemove(textEditor.Id, out _);
                }
            }

            return textEditorSessionData;
        }

        private async Task<TextEditorSessionDataV1> BuildTextEditorSessionDataAsync(ITextEditor textEditor)
        {
            TextEditorSessionDataV1 textEditorData = new TextEditorSessionDataV1
            {
                Id = textEditor.Id,
            };

            if (textEditor.EditingFile != null)
            {
                var futureAccessToken = ToToken(textEditor.Id);
                await FutureAccessListUtility.TryAddOrReplaceTokenInFutureAccessListAsync(futureAccessToken, textEditor.EditingFile);
                textEditorData.EditingFileFutureAccessToken = futureAccessToken;
                textEditorData.EditingFileName = textEditor.EditingFileName;
                textEditorData.EditingFilePath = textEditor.EditingFilePath;
            }

            if (textEditor.IsModified)
            {
                if (textEditor.EditingFile != null)
                {
                    var lastSavedBackupFile = await SessionUtility.CreateNewFileInBackupFolderAsync(
                        ToToken(textEditor.Id) + "-LastSaved",
                        CreationCollisionOption.GenerateUniqueName,
                        _backupFolderName);

                    if (!await BackupTextAsync(textEditor.RestoreNullCharacters(textEditor.LastSavedSnapshot.Content),
                        textEditor.LastSavedSnapshot.Encoding,
                        textEditor.LastSavedSnapshot.LineEnding,
                        lastSavedBackupFile))
                    {
                        return null;
                    }

                    textEditorData.LastSavedBackupFilePath = lastSavedBackupFile.Path;
                }

                if (textEditor.EditingFile == null ||
                    !string.Equals(textEditor.LastSavedSnapshot.Content, textEditor.GetText()))
                {
                    var pendingBackupFile = await SessionUtility.CreateNewFileInBackupFolderAsync(
                        ToToken(textEditor.Id) + "-Pending",
                        CreationCollisionOption.GenerateUniqueName,
                        _backupFolderName);

                    if (!await BackupTextAsync(textEditor.RestoreNullCharacters(textEditor.GetText()),
                        textEditor.LastSavedSnapshot.Encoding,
                        textEditor.LastSavedSnapshot.LineEnding,
                        pendingBackupFile))
                    {
                        return null;
                    }

                    textEditorData.PendingBackupFilePath = pendingBackupFile.Path;
                }
            }

            textEditorData.StateMetaData = textEditor.GetTextEditorStateMetaData();

            return textEditorData;
        }

        public void StartSessionBackup(bool startImmediately = false)
        {
            if (_timer == null)
            {
                LoggingService.LogInfo($"[{nameof(SessionManager)}] Session backup process started (StartImmediately = {startImmediately}).");

                Timer timer = new Timer(async (obj) => await SaveSessionAsync());

                if (Interlocked.CompareExchange(ref _timer, timer, null) == null)
                {
                    var delay = startImmediately ? TimeSpan.Zero : SaveInterval;
                    timer.Change(delay, SaveInterval);
                }
                else
                {
                    timer.Dispose();
                }
            }
        }

        public void StopSessionBackup()
        {
            Timer timer = _timer;

            try
            {
                timer?.Dispose();
            }
            catch
            {
            }
            finally
            {
                Interlocked.CompareExchange(ref _timer, null, timer);
            }
        }

        public async Task ClearSessionDataAsync()
        {
            _lastSessionJsonStr = null;
            try
            {
                await SessionUtility.DeleteSerializedSessionMetaDataAsync(_sessionMetaDataFileName);
                LoggingService.LogInfo($"[{nameof(SessionManager)}] Successfully deleted session meta data.");
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(SessionManager)}] Failed to delete session meta data: {ex.Message}");
                AnalyticsService.TrackEvent("SessionManager_FailedToDeleteSessionMetaData", new Dictionary<string, string>() { { "Exception", ex.Message } });
            }
        }

        private void BindEditorContentStateChangeEvent(object sender, ITextEditor textEditor)
        {
            textEditor.TextChanging += RemoveTextEditorSessionData;
            textEditor.ChangeReverted += RemoveTextEditorSessionData;
            textEditor.FileSaved += RemoveTextEditorSessionData;
            textEditor.FileReloaded += RemoveTextEditorSessionData;
        }

        private void UnbindEditorContentStateChangeEvent(object sender, ITextEditor textEditor)
        {
            textEditor.TextChanging -= RemoveTextEditorSessionData;
            textEditor.ChangeReverted -= RemoveTextEditorSessionData;
            textEditor.FileSaved -= RemoveTextEditorSessionData;
            textEditor.FileReloaded -= RemoveTextEditorSessionData;
        }

        private async Task<ITextEditor> RecoverTextEditorAsync(TextEditorSessionDataV1 editorSessionData)
        {
            StorageFile editingFile = null;

            if (editorSessionData.EditingFileFutureAccessToken != null)
            {
                editingFile = await FutureAccessListUtility.GetFileFromFutureAccessListAsync(editorSessionData.EditingFileFutureAccessToken);
            }

            string lastSavedFile = editorSessionData.LastSavedBackupFilePath;
            string pendingFile = editorSessionData.PendingBackupFilePath;

            ITextEditor textEditor;

            if (editingFile == null && lastSavedFile == null && pendingFile == null)
            {
                textEditor = null;
            }
            else if (editingFile != null && lastSavedFile == null && pendingFile == null)
            {
                var encoding = EncodingUtility.GetEncodingByName(editorSessionData.StateMetaData.LastSavedEncoding);
                textEditor = await _notepadsCore.CreateTextEditorAsync(editorSessionData.Id, editingFile, encoding: encoding);
                textEditor.ResetEditorState(editorSessionData.StateMetaData);
            }
            else
            {
                string lastSavedText = string.Empty;
                string pendingText = null;

                if (lastSavedFile != null)
                {
                    TextFile lastSavedTextFile = await FileSystemUtility.ReadFileAsync(lastSavedFile,
                        EncodingUtility.GetEncodingByName(editorSessionData.StateMetaData.LastSavedEncoding));
                    lastSavedText = lastSavedTextFile.Content;
                }

                var textFile = new TextFile(lastSavedText,
                    EncodingUtility.GetEncodingByName(editorSessionData.StateMetaData.LastSavedEncoding),
                    LineEndingUtility.GetLineEndingByName(editorSessionData.StateMetaData.LastSavedLineEnding),
                    editorSessionData.StateMetaData.DateModifiedFileTime);

                textEditor = _notepadsCore.CreateTextEditor(
                    editorSessionData.Id,
                    textFile,
                    editingFile,
                    editorSessionData.StateMetaData.FileNamePlaceholder,
                    editorSessionData.StateMetaData.IsModified);

                if (pendingFile != null)
                {
                    TextFile pendingTextFile = await FileSystemUtility.ReadFileAsync(pendingFile,
                        EncodingUtility.GetEncodingByName(editorSessionData.StateMetaData.LastSavedEncoding));
                    pendingText = pendingTextFile.Content;
                }

                textEditor.ResetEditorState(editorSessionData.StateMetaData, pendingText);
            }

            return textEditor;
        }

        private static async Task<bool> BackupTextAsync(string text, Encoding encoding, LineEnding lineEnding, StorageFile file)
        {
            try
            {
                if (!EncodingUtility.CanHoldText(encoding, text, out _))
                {
                    encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
                }

                await FileSystemUtility.WriteTextToFileAsync(file, LineEndingUtility.ApplyLineEnding(text, lineEnding), encoding);
                return true;
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(SessionManager)}] Failed to save backup file: {ex.Message}");
                AnalyticsService.TrackEvent("SessionManager_FailedToSaveBackupFile", new Dictionary<string, string>() { { "Exception", ex.Message } });
                return false;
            }
        }

        private async Task DeleteOrphanedBackupFilesAsync(NotepadsSessionDataV1 sessionData)
        {
            HashSet<string> backupPaths = sessionData.TextEditors
                .SelectMany(editor => new[] { editor.LastSavedBackupFilePath, editor.PendingBackupFilePath })
                .Where(path => path != null)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (StorageFile backupFile in await SessionUtility.GetAllFilesInBackupFolderAsync(_backupFolderName))
            {
                if (backupPaths.Contains(backupFile.Path)) continue;

                if (backupFile.Name.Contains(".")) continue;

                try
                {
                    await backupFile.DeleteAsync();
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"[{nameof(SessionManager)}] Failed to delete orphaned backup file: {ex.Message}");
                }
            }
        }

        private void DeleteOrphanedTokensInFutureAccessList(NotepadsSessionDataV1 sessionData)
        {
            HashSet<string> tokens = sessionData.TextEditors
                .SelectMany(editor => new[] { editor.EditingFileFutureAccessToken })
                .Where(token => token != null)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var tokensToBeDeleted = new List<string>();

            foreach (var entry in StorageApplicationPermissions.FutureAccessList.Entries)
            {
                if (!tokens.Contains(entry.Token) && !TextEditorTransferService.IsTransferToken(entry.Token))
                {
                    tokensToBeDeleted.Add(entry.Token);
                }
            }

            foreach (var tokenToBeDel in tokensToBeDeleted)
            {
                try
                {
                    StorageApplicationPermissions.FutureAccessList.Remove(tokenToBeDel);
                }
                catch (Exception ex)
                {
                    LoggingService.LogError($"[{nameof(SessionManager)}] Failed to delete orphaned token in FutureAccessList: {ex.Message}");
                    AnalyticsService.TrackEvent("SessionManager_FailedToDeleteOrphanedTokenInFutureAccessList", new Dictionary<string, string>() { { "Exception", ex.Message } });
                }
            }
        }

        private static async Task<bool> HasBackupFileAsync(TextEditorSessionDataV1 textEditorData)
        {
            foreach (var path in new[] { textEditorData.LastSavedBackupFilePath, textEditorData.PendingBackupFilePath })
            {
                if (path != null && await FileSystemUtility.GetFileAsync(path) != null) return true;
            }

            return false;
        }

        private static string ToToken(Guid textEditorId)
        {
            return textEditorId.ToString("N");
        }

        private void RemoveTextEditorSessionData(object sender, EventArgs e)
        {
            if (sender is ITextEditor textEditor)
            {
                _changeCounts.AddOrUpdate(textEditor.Id, 1, (id, count) => count + 1);
                _sessionDataCache.TryRemove(textEditor.Id, out _);
            }
        }

        public void Dispose()
        {
            if (_notepadsCore != null)
            {
                _notepadsCore.TextEditorLoaded -= BindEditorContentStateChangeEvent;
                _notepadsCore.TextEditorUnloaded -= UnbindEditorContentStateChangeEvent;
            }

            _semaphoreSlim?.Dispose();
            _timer?.Dispose();
        }
    }
}
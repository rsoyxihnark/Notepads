namespace Notepads.Core
{
    using System;
    using System.IO;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Notepads.Controls.TextEditor;
    using Notepads.Services;
    using Notepads.Utilities;
    using Windows.Storage;
    using Windows.Storage.AccessCache;

    internal static class TextEditorTransferService
    {
        private const string TransferFolderName = "TabTransfer";
        private const string TransferTokenPrefix = "TabTransfer-";
        private static readonly TimeSpan CompletionTimeout = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan CompletionPollingInterval = TimeSpan.FromMilliseconds(200);

        public static bool IsTransferToken(string token)
        {
            return token.StartsWith(TransferTokenPrefix, StringComparison.OrdinalIgnoreCase);
        }

        public static string GrantFileAccess(ITextEditor textEditor)
        {
            var token = TransferTokenPrefix + textEditor.Id.ToString("N");

            try
            {
                StorageApplicationPermissions.FutureAccessList.AddOrReplace(token, textEditor.EditingFile);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(TextEditorTransferService)}] Failed to grant file access: {ex.Message}");
            }

            return token;
        }

        public static void RevokeFileAccess(ITextEditor textEditor)
        {
            try
            {
                var token = TransferTokenPrefix + textEditor.Id.ToString("N");

                if (StorageApplicationPermissions.FutureAccessList.ContainsItem(token))
                {
                    StorageApplicationPermissions.FutureAccessList.Remove(token);
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(TextEditorTransferService)}] Failed to revoke file access: {ex.Message}");
            }
        }

        public static async Task<StorageFile> GetFileAsync(string token, string path)
        {
            StorageFile file = null;

            if (!string.IsNullOrEmpty(token))
            {
                file = await FutureAccessListUtility.GetFileFromFutureAccessListAsync(token);
            }

            return file ?? await FileSystemUtility.GetFileAsync(path);
        }

        public static async Task<string> CreateTransferAsync(TextEditorTransferData transferData)
        {
            var transferId = Guid.NewGuid().ToString("N");
            var folder = await GetTransferFolderAsync();
            var file = await folder.CreateFileAsync(transferId, CreationCollisionOption.FailIfExists);
            await FileIO.WriteTextAsync(file, JsonSerializer.Serialize(transferData));
            return transferId;
        }

        public static async Task<TextEditorTransferData> ReadTransferAsync(string transferId)
        {
            var file = await GetTransferFileAsync(transferId);
            if (file == null) return null;
            return JsonSerializer.Deserialize<TextEditorTransferData>(await FileIO.ReadTextAsync(file));
        }

        public static async Task<bool> TryEndTransferAsync(string transferId)
        {
            try
            {
                var file = await GetTransferFileAsync(transferId);
                if (file == null) return false;
                await file.DeleteAsync(StorageDeleteOption.PermanentDelete);
                return true;
            }
            catch (FileNotFoundException)
            {
                return false;
            }
        }

        public static async Task<bool> WaitUntilReceivedAsync(string transferId)
        {
            var deadline = DateTimeOffset.UtcNow + CompletionTimeout;

            while (DateTimeOffset.UtcNow < deadline)
            {
                if (await GetTransferFileAsync(transferId) == null) return true;
                await Task.Delay(CompletionPollingInterval);
            }

            return !await TryEndTransferAsync(transferId);
        }

        private static async Task<StorageFolder> GetTransferFolderAsync()
        {
            return await ApplicationData.Current.TemporaryFolder.CreateFolderAsync(TransferFolderName, CreationCollisionOption.OpenIfExists);
        }

        private static async Task<StorageFile> GetTransferFileAsync(string transferId)
        {
            if (!Guid.TryParseExact(transferId, "N", out _)) return null;
            var folder = await GetTransferFolderAsync();
            return await folder.TryGetItemAsync(transferId) as StorageFile;
        }
    }
}

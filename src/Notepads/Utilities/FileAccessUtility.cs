namespace Notepads.Utilities
{
    using System;
    using System.Threading.Tasks;
    using Notepads.Services;
    using Windows.Foundation.Metadata;
    using Windows.Security.Authorization.AppCapabilityAccess;
    using Windows.System;

    public static class FileAccessUtility
    {
        private const string FileSystemCapability = "broadFileSystemAccess";
        private static readonly Uri FileSystemSettingsUri = new Uri("ms-settings:privacy-broadfilesystemaccess");

        public static bool IsTurnedOff()
        {
            try
            {
                return ApiInformation.IsTypePresent("Windows.Security.Authorization.AppCapabilityAccess.AppCapability") &&
                       AppCapability.Create(FileSystemCapability).CheckAccess() != AppCapabilityAccessStatus.Allowed;
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(FileAccessUtility)}] Failed to check file system access: {ex.Message}");
                return false;
            }
        }

        public static async Task OpenSettingsAsync()
        {
            await Launcher.LaunchUriAsync(FileSystemSettingsUri);
        }
    }
}

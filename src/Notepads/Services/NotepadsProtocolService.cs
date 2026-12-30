namespace Notepads.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Windows.ApplicationModel;
    using Windows.System;

    public enum NotepadsOperationProtocol
    {
        Unrecognized,
        OpenNewInstance,
        OpenTabInNewInstance,
        OpenFile
    }

    public static class NotepadsProtocolService
    {
        private const string NewInstanceProtocolStr = "newinstance";
        private const string TabInNewInstanceProtocolPrefix = "newinstance/tab/";
        private const string OpenFileProtocolPrefix = "notepads://open/file/";

        public static NotepadsOperationProtocol GetOperationProtocol(Uri uri, out string context)
        {
            context = null;

            try
            {
                if (uri.OriginalString.StartsWith(OpenFileProtocolPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    context = uri.OriginalString.Substring(OpenFileProtocolPrefix.Length);
                    return NotepadsOperationProtocol.OpenFile;
                }

                var uriStr = uri.ToString().Trim();

                if (string.IsNullOrEmpty(uriStr) || !uriStr.StartsWith("notepads://", StringComparison.OrdinalIgnoreCase))
                {
                    return NotepadsOperationProtocol.Unrecognized;
                }

                var operation = uriStr.Substring("notepads://".Length);

                if (operation.EndsWith("/"))
                {
                    operation = operation.Remove(operation.Length - 1);
                }

                if (!string.IsNullOrEmpty(operation) && string.Equals(NewInstanceProtocolStr, operation, StringComparison.OrdinalIgnoreCase))
                {
                    return NotepadsOperationProtocol.OpenNewInstance;
                }

                if (operation.StartsWith(TabInNewInstanceProtocolPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    context = operation.Substring(TabInNewInstanceProtocolPrefix.Length);
                    return NotepadsOperationProtocol.OpenTabInNewInstance;
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(NotepadsProtocolService)}] Failed to parse protocol: {uri}, exception: {ex}");
                AnalyticsService.TrackEvent("NotepadsProtocolService_FailedToParseProtocol", new Dictionary<string, string>()
                {
                    { "Protocol", uri.ToString() },
                    { "Exception", ex.ToString() }
                });
            }

            return NotepadsOperationProtocol.Unrecognized;
        }

        public static async Task<bool> LaunchProtocolAsync(NotepadsOperationProtocol operation, string context = null)
        {
            try
            {
                if (operation == NotepadsOperationProtocol.Unrecognized)
                {
                    return false;
                }
                else if (operation == NotepadsOperationProtocol.OpenNewInstance || operation == NotepadsOperationProtocol.OpenTabInNewInstance)
                {
                    var uriToLaunch = operation == NotepadsOperationProtocol.OpenNewInstance
                        ? $"notepads://{NewInstanceProtocolStr}"
                        : $"notepads://{TabInNewInstanceProtocolPrefix}{context}";
                    var launchOptions = new LauncherOptions { TargetApplicationPackageFamilyName = Package.Current.Id.FamilyName };
                    return await Launcher.LaunchUriAsync(new Uri(uriToLaunch.ToLower()), launchOptions);
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(NotepadsProtocolService)}] Failed to execute protocol: {operation}, Exception: {ex}");
                AnalyticsService.TrackEvent("NotepadsProtocolService_FailedToExecuteProtocol", new Dictionary<string, string>()
                {
                    { "Protocol", operation.ToString() },
                    { "Exception", ex.Message }
                });
                return false;
            }
        }
    }
}
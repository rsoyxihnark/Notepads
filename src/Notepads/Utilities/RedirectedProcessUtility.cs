namespace Notepads.Utilities
{
    using System;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Threading.Tasks;
    using Notepads.Services;
    using Notepads.Settings;

    internal static class RedirectedProcessUtility
    {
        private const uint TerminateAccess = 0x0001;
        private const uint QueryLimitedInformationAccess = 0x1000;
        private const char EntrySeparator = ';';
        private const char TimeSeparator = ':';

        private static readonly TimeSpan HandoverTime = TimeSpan.FromSeconds(2);

        public static void RememberCurrentProcess()
        {
            try
            {
                if (!GetProcessTimes(GetCurrentProcess(), out var creationTime, out _, out _, out _)) return;

                var entry = $"{GetCurrentProcessId()}{TimeSeparator}{creationTime}";
                var entries = ApplicationSettingsStore.Read(SettingsKey.RedirectedProcessesStr) as string;
                ApplicationSettingsStore.Write(SettingsKey.RedirectedProcessesStr, string.IsNullOrEmpty(entries) ? entry : entries + EntrySeparator + entry);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(RedirectedProcessUtility)}] Failed to remember the redirected process: {ex.Message}");
            }
        }

        public static async Task EndRememberedProcessesAsync()
        {
            try
            {
                if (!(ApplicationSettingsStore.Read(SettingsKey.RedirectedProcessesStr) is string entries)) return;

                ApplicationSettingsStore.Remove(SettingsKey.RedirectedProcessesStr);
                await Task.Delay(HandoverTime);

                foreach (var entry in entries.Split(EntrySeparator).Select(entry => entry.Split(TimeSeparator)))
                {
                    if (entry.Length == 2 && uint.TryParse(entry[0], out var processId) && long.TryParse(entry[1], out var creationTime))
                    {
                        EndProcess(processId, creationTime);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(RedirectedProcessUtility)}] Failed to end redirected processes: {ex.Message}");
            }
        }

        private static void EndProcess(uint processId, long creationTime)
        {
            var process = OpenProcess(TerminateAccess | QueryLimitedInformationAccess, false, processId);

            if (process == IntPtr.Zero) return;

            try
            {
                if (GetProcessTimes(process, out var actualCreationTime, out _, out _, out _) && actualCreationTime == creationTime)
                {
                    TerminateProcess(process, 0);
                }
            }
            finally
            {
                CloseHandle(process);
            }
        }

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetProcessTimes(IntPtr process, out long creationTime, out long exitTime, out long kernelTime, out long userTime);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);
    }
}

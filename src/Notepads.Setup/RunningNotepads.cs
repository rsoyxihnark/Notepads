namespace Notepads.Setup
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Threading;

    internal static class RunningNotepads
    {
        private const string ProcessName = "Notepads";
        private const string CoreWindowClass = "Windows.UI.Core.CoreWindow";
        private const uint CloseMessage = 0x0010;
        private const ushort StringVariant = 31;

        private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(100);

        private delegate bool EnumWindowsCallback(IntPtr window, IntPtr parameter);

        public static void Close(string packageName)
        {
            var familyNamePrefix = packageName + "_";

            var windowlessProcessIds = GetProcessIds(familyNamePrefix);
            windowlessProcessIds.ExceptWith(GetCoreWindowProcessIds());
            EndProcesses(windowlessProcessIds);

            var windows = GetAppWindows(familyNamePrefix);

            if (windows.Count == 0)
            {
                EndProcesses(GetProcessIds(familyNamePrefix));
                return;
            }

            foreach (var window in windows)
            {
                PostMessage(window, CloseMessage, IntPtr.Zero, IntPtr.Zero);
            }

            WaitUntil(() => GetAppWindows(familyNamePrefix).Count == 0, CloseTimeout);

            if (GetAppWindows(familyNamePrefix).Count > 0) return;

            WaitUntil(() => GetProcessIds(familyNamePrefix).Count == 0, ExitTimeout);
            EndProcesses(GetProcessIds(familyNamePrefix));
        }

        private static void EndProcesses(IEnumerable<int> processIds)
        {
            foreach (var processId in processIds)
            {
                try
                {
                    using (var process = Process.GetProcessById(processId))
                    {
                        process.Kill();
                        process.WaitForExit((int)ExitTimeout.TotalMilliseconds);
                    }
                }
                catch (ArgumentException)
                {
                }
                catch (InvalidOperationException)
                {
                }
                catch (Win32Exception)
                {
                }
            }
        }

        private static void WaitUntil(Func<bool> isDone, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();

            while (!isDone() && stopwatch.Elapsed < timeout)
            {
                Thread.Sleep(PollingInterval);
            }
        }

        private static HashSet<int> GetProcessIds(string familyNamePrefix)
        {
            var processIds = new HashSet<int>();

            foreach (var process in Process.GetProcessesByName(ProcessName))
            {
                using (process)
                {
                    if (GetFamilyName(process).StartsWith(familyNamePrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        processIds.Add(process.Id);
                    }
                }
            }

            return processIds;
        }

        private static string GetFamilyName(Process process)
        {
            try
            {
                var length = 256u;
                var familyName = new StringBuilder((int)length);
                return GetPackageFamilyName(process.Handle, ref length, familyName) == 0 ? familyName.ToString() : string.Empty;
            }
            catch (InvalidOperationException)
            {
                return string.Empty;
            }
            catch (Win32Exception)
            {
                return string.Empty;
            }
        }

        private static HashSet<int> GetCoreWindowProcessIds()
        {
            var processIds = new HashSet<int>();

            bool AddProcessId(IntPtr window, IntPtr parameter)
            {
                var className = new StringBuilder(256);
                GetClassName(window, className, className.Capacity);

                if (className.ToString() == CoreWindowClass)
                {
                    GetWindowThreadProcessId(window, out var processId);
                    processIds.Add((int)processId);
                }

                return true;
            }

            foreach (var window in GetTopLevelWindows())
            {
                AddProcessId(window, IntPtr.Zero);
                EnumChildWindows(window, AddProcessId, IntPtr.Zero);
            }

            return processIds;
        }

        private static List<IntPtr> GetTopLevelWindows()
        {
            var windows = new List<IntPtr>();

            EnumWindows((window, parameter) =>
            {
                windows.Add(window);
                return true;
            }, IntPtr.Zero);

            return windows;
        }

        private static List<IntPtr> GetAppWindows(string familyNamePrefix)
        {
            return GetTopLevelWindows().Where(window => IsWindowVisible(window) && IsAppWindow(window, familyNamePrefix)).ToList();
        }

        private static bool IsAppWindow(IntPtr window, string familyNamePrefix)
        {
            var storeId = typeof(IPropertyStore).GUID;

            if (SHGetPropertyStoreForWindow(window, ref storeId, out var store) != 0 || store == null) return false;

            var key = new PropertyKey { FormatId = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), PropertyId = 5 };
            var value = new PropertyVariant();

            try
            {
                return store.GetValue(ref key, out value) == 0 &&
                       value.Type == StringVariant &&
                       Marshal.PtrToStringUni(value.Pointer)?.StartsWith(familyNamePrefix, StringComparison.OrdinalIgnoreCase) == true;
            }
            finally
            {
                PropVariantClear(ref value);
                Marshal.ReleaseComObject(store);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsCallback callback, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder className, int capacity);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wordParameter, IntPtr longParameter);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetPackageFamilyName(IntPtr process, ref uint length, StringBuilder familyName);

        [DllImport("shell32.dll")]
        private static extern int SHGetPropertyStoreForWindow(IntPtr window, ref Guid interfaceId, out IPropertyStore store);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PropertyVariant value);

        [ComImport]
        [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig]
            int GetCount(out uint count);

            [PreserveSig]
            int GetAt(uint index, out PropertyKey key);

            [PreserveSig]
            int GetValue(ref PropertyKey key, out PropertyVariant value);

            [PreserveSig]
            int SetValue(ref PropertyKey key, ref PropertyVariant value);

            [PreserveSig]
            int Commit();
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PropertyKey
        {
            public Guid FormatId;
            public uint PropertyId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PropertyVariant
        {
            public ushort Type;
            public ushort FirstReserved;
            public ushort SecondReserved;
            public ushort ThirdReserved;
            public IntPtr Pointer;
            public IntPtr SecondPointer;
        }
    }
}

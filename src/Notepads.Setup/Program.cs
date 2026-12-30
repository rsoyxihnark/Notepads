namespace Notepads.Setup
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Runtime.InteropServices;
    using System.Security.Cryptography.X509Certificates;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows.Forms;
    using Microsoft.Win32;
    using Windows.Management.Deployment;

    internal static class Program
    {
        private const string Title = "Notepads Setup";
        private const string PackageName = "rsoyxihnark.Notepads";
        private const string Publisher = "CN=rsoyxihnark";
        private const string CertificateName = "Notepads";
        private const string ConsentStoreKey = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\broadFileSystemAccess";
        private const string AliasMarker = @"\WindowsApps\Notepads.exe";
        private const string ClassesKey = @"Software\Classes";
        private const string PackageIdValue = "PackageId";
        private const string ContractIdValue = "ContractId";
        private const string FileContract = "Windows.File";

        private static readonly TimeSpan FileClassTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan FileClassPollingInterval = TimeSpan.FromMilliseconds(250);

        private static readonly string[] EditHandlerClasses = { "batfile", "cmdfile", "txtfile" };
        private static readonly string[] FileActivationValues = { "ActivatableClassId", PackageIdValue, ContractIdValue, "DesiredInitialViewState" };

        private static string _installedFamilyName;

        private static string Version => Application.ProductVersion;

        private static string AliasPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "Notepads.exe");

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var uninstall = args.Any(arg => string.Equals(arg.TrimStart('/', '-'), "uninstall", StringComparison.OrdinalIgnoreCase));

            if (uninstall)
            {
                var answer = MessageBox.Show(
                    "Remove Notepads, its right-click Edit for .txt, .bat and .cmd files, and its certificate?",
                    Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

                if (answer != DialogResult.OK) return 1;

                return Run("Removing Notepads...", UninstallAsync, "Notepads is removed.", null);
            }

            return Run(
                $"Installing Notepads {Version}...",
                InstallAsync,
                $"Notepads {Version} is installed. Right-click Edit on .txt, .bat and .cmd files now opens Notepads.",
                LaunchNotepads);
        }

        private static int Run(string message, Func<Task> work, string done, Action after)
        {
            using (var form = new ProgressForm(Title, message, work))
            {
                Application.Run(form);

                if (form.Error != null)
                {
                    MessageBox.Show(form.Error.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }

            MessageBox.Show(done, Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            after?.Invoke();
            return 0;
        }

        private static async Task InstallAsync()
        {
            var folder = Path.Combine(Path.GetTempPath(), "Notepads-Setup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);

            try
            {
                var bundle = ExtractResource("Notepads.msixbundle", Path.Combine(folder, "Notepads.msixbundle"));
                var dependencies = ExtractDependencies(folder);
                var certificate = new X509Certificate2(ReadResource("Notepads.cer"));

                AddCertificate(certificate);
                RunningNotepads.Close(PackageName);

                var manager = new PackageManager();

                await DeployAsync(manager.AddPackageAsync(
                    new System.Uri(bundle),
                    dependencies,
                    DeploymentOptions.ForceApplicationShutdown | DeploymentOptions.ForceUpdateFromAnyVersion));

                var package = manager.FindPackagesForUser(string.Empty, PackageName, Publisher).FirstOrDefault();

                if (package == null)
                {
                    throw new InvalidOperationException("Notepads was installed but Windows does not list it for this user.");
                }

                AllowFileAccess(package.Id.FamilyName);
                RegisterEditHandler(package.Id.FullName);
                RemoveCertificates(certificate.Thumbprint);

                _installedFamilyName = package.Id.FamilyName;
            }
            finally
            {
                try
                {
                    Directory.Delete(folder, true);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        private static async Task UninstallAsync()
        {
            var manager = new PackageManager();

            RunningNotepads.Close(PackageName);

            foreach (var package in manager.FindPackagesForUser(string.Empty, PackageName, Publisher).ToList())
            {
                var familyName = package.Id.FamilyName;
                await DeployAsync(manager.RemovePackageAsync(package.Id.FullName));
                Registry.CurrentUser.DeleteSubKeyTree(ConsentStoreKey + @"\" + familyName, false);
            }

            UnregisterEditHandler();
            RemoveCertificates(null);
        }

        private static Task DeployAsync(
            global::Windows.Foundation.IAsyncOperationWithProgress<DeploymentResult, DeploymentProgress> operation)
        {
            var source = new TaskCompletionSource<bool>();

            operation.Completed = (info, status) =>
            {
                if (status == global::Windows.Foundation.AsyncStatus.Completed)
                {
                    source.TrySetResult(true);
                    return;
                }

                string errorText = null;

                try
                {
                    errorText = info.GetResults()?.ErrorText;
                }
                catch (Exception)
                {
                }

                var message = !string.IsNullOrWhiteSpace(errorText)
                    ? errorText.Trim()
                    : info.ErrorCode?.Message ?? "Windows stopped the installation: " + status;

                source.TrySetException(new InvalidOperationException(message));
            };

            return source.Task;
        }

        private static List<System.Uri> ExtractDependencies(string folder)
        {
            var prefix = @"Dependencies\" + NativeArchitecture() + @"\";
            var uris = new List<System.Uri>();

            foreach (var name in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            {
                if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                var path = ExtractResource(name, Path.Combine(folder, Path.GetFileName(name)));
                uris.Add(new System.Uri(path));
            }

            return uris;
        }

        private static string ExtractResource(string name, string path)
        {
            using (var resource = OpenResource(name))
            using (var file = File.Create(path))
            {
                resource.CopyTo(file);
            }

            return path;
        }

        private static byte[] ReadResource(string name)
        {
            using (var resource = OpenResource(name))
            using (var memory = new MemoryStream())
            {
                resource.CopyTo(memory);
                return memory.ToArray();
            }
        }

        private static Stream OpenResource(string name)
        {
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);

            if (stream == null)
            {
                throw new InvalidOperationException("This Notepads Setup is incomplete: " + name + " is missing from it.");
            }

            return stream;
        }

        private static void AddCertificate(X509Certificate2 certificate)
        {
            using (var store = new X509Store(StoreName.TrustedPeople, StoreLocation.LocalMachine))
            {
                store.Open(OpenFlags.ReadWrite);
                certificate.FriendlyName = CertificateName;
                store.Add(certificate);
            }
        }

        private static void RemoveCertificates(string keepThumbprint)
        {
            using (var store = new X509Store(StoreName.TrustedPeople, StoreLocation.LocalMachine))
            {
                store.Open(OpenFlags.ReadWrite);

                var outdated = store.Certificates.Cast<X509Certificate2>()
                    .Where(certificate => certificate.Subject == Publisher)
                    .Where(certificate => !string.Equals(certificate.Thumbprint, keepThumbprint, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var certificate in outdated)
                {
                    store.Remove(certificate);
                }
            }
        }

        private static void AllowFileAccess(string familyName)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(ConsentStoreKey + @"\" + familyName))
            {
                key.SetValue("Value", "Allow", RegistryValueKind.String);
            }
        }

        private static void RegisterEditHandler(string packageFullName)
        {
            UnregisterEditHandler();

            using (var openKey = WaitForFileClass(packageFullName))
            using (var openCommandKey = openKey?.OpenSubKey("command"))
            {
                foreach (var fileClass in EditHandlerClasses)
                {
                    using (var editKey = Registry.CurrentUser.CreateSubKey($@"{ClassesKey}\{fileClass}\shell\edit"))
                    using (var commandKey = editKey.CreateSubKey("command"))
                    {
                        if (openCommandKey == null)
                        {
                            commandKey.SetValue(string.Empty, "\"" + AliasPath + "\" \"%1\"", RegistryValueKind.String);
                            continue;
                        }

                        CopyValues(openKey, editKey, FileActivationValues);
                        CopyValues(openCommandKey, commandKey, openCommandKey.GetValueNames());
                    }
                }
            }
        }

        private static RegistryKey WaitForFileClass(string packageFullName)
        {
            var stopwatch = Stopwatch.StartNew();

            while (true)
            {
                var openKey = FindFileClass(packageFullName);
                if (openKey != null || stopwatch.Elapsed > FileClassTimeout) return openKey;
                Thread.Sleep(FileClassPollingInterval);
            }
        }

        private static RegistryKey FindFileClass(string packageFullName)
        {
            using (var classes = Registry.CurrentUser.OpenSubKey(ClassesKey))
            {
                if (classes == null) return null;

                foreach (var name in classes.GetSubKeyNames().Where(name => name.StartsWith("AppX", StringComparison.OrdinalIgnoreCase)))
                {
                    var openKey = classes.OpenSubKey(name + @"\Shell\open");

                    if (string.Equals(openKey?.GetValue(PackageIdValue) as string, packageFullName, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(openKey.GetValue(ContractIdValue) as string, FileContract, StringComparison.OrdinalIgnoreCase))
                    {
                        return openKey;
                    }

                    openKey?.Dispose();
                }
            }

            return null;
        }

        private static void CopyValues(RegistryKey source, RegistryKey target, IEnumerable<string> names)
        {
            foreach (var name in names)
            {
                var value = source.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (value != null) target.SetValue(name, value, source.GetValueKind(name));
            }
        }

        private static void UnregisterEditHandler()
        {
            foreach (var fileClass in EditHandlerClasses)
            {
                var editKey = $@"{ClassesKey}\{fileClass}\shell\edit";

                using (var edit = Registry.CurrentUser.OpenSubKey(editKey, true))
                {
                    if (edit == null || !IsNotepadsEditKey(edit)) continue;

                    edit.DeleteSubKeyTree("command", false);

                    foreach (var name in FileActivationValues)
                    {
                        edit.DeleteValue(name, false);
                    }

                    if (edit.SubKeyCount > 0 || edit.ValueCount > 0) continue;
                }

                Registry.CurrentUser.DeleteSubKey(editKey, false);
            }
        }

        private static bool IsNotepadsEditKey(RegistryKey edit)
        {
            if (edit.GetValue(PackageIdValue) is string packageId &&
                packageId.StartsWith(PackageName + "_", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            using (var command = edit.OpenSubKey("command"))
            {
                return command?.GetValue(string.Empty) is string value &&
                       value.IndexOf(AliasMarker, StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        private static void LaunchNotepads()
        {
            if (string.IsNullOrEmpty(_installedFamilyName)) return;

            try
            {
                Process.Start("explorer.exe", @"shell:AppsFolder\" + _installedFamilyName + "!App");
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }

        private static string NativeArchitecture()
        {
            try
            {
                if (IsWow64Process2(Process.GetCurrentProcess().Handle, out _, out var nativeMachine))
                {
                    switch (nativeMachine)
                    {
                        case 0xAA64:
                            return "arm64";
                        case 0x8664:
                            return "x64";
                        case 0x014C:
                            return "x86";
                    }
                }
            }
            catch (EntryPointNotFoundException)
            {
            }

            return Environment.Is64BitOperatingSystem ? "x64" : "x86";
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool IsWow64Process2(IntPtr process, out ushort processMachine, out ushort nativeMachine);
    }
}

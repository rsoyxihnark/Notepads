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
        private const string OpenFileProtocol = "notepads://open/file/";

        private static readonly string[] EditHandlerClasses = { "batfile", "cmdfile", "txtfile" };

        private static string _installedFamilyName;

        private static string Version => Application.ProductVersion;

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
                RegisterEditHandler();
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

        private static void RegisterEditHandler()
        {
            var launcher = Path.Combine(Environment.SystemDirectory, "rundll32.exe");
            var command = "\"" + launcher + "\" shell32.dll,ShellExec_RunDLL \"" + OpenFileProtocol + "%1\"";

            foreach (var fileClass in EditHandlerClasses)
            {
                using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{fileClass}\shell\edit\command"))
                {
                    key.SetValue(string.Empty, command, RegistryValueKind.String);
                }
            }
        }

        private static void UnregisterEditHandler()
        {
            foreach (var fileClass in EditHandlerClasses)
            {
                var editKey = $@"Software\Classes\{fileClass}\shell\edit";

                using (var command = Registry.CurrentUser.OpenSubKey(editKey + @"\command"))
                {
                    var value = command?.GetValue(string.Empty) as string;
                    if (value == null || !IsNotepadsCommand(value)) continue;
                }

                Registry.CurrentUser.DeleteSubKeyTree(editKey + @"\command", false);

                using (var edit = Registry.CurrentUser.OpenSubKey(editKey))
                {
                    if (edit == null || edit.SubKeyCount > 0 || edit.ValueCount > 0) continue;
                }

                Registry.CurrentUser.DeleteSubKey(editKey, false);
            }
        }

        private static bool IsNotepadsCommand(string command)
        {
            return command.IndexOf(AliasMarker, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   command.IndexOf(OpenFileProtocol, StringComparison.OrdinalIgnoreCase) >= 0;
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

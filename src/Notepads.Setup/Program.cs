namespace Notepads.Setup
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Reflection;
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
        private static readonly string[] MarkdownExtensions = { ".md", ".markdown", ".mkd", ".mdwn", ".mdown", ".markdn", ".mdtxt", ".workbook" };
        private static readonly string[] FileActivationValues = { "ActivatableClassId", PackageIdValue, ContractIdValue, "DesiredInitialViewState" };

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

                return Run("Removing Notepads...", UninstallAsync, "Notepads is removed.");
            }

            return Run($"Installing Notepads {Version}...", InstallAsync, null);
        }

        private static int Run(string message, Func<Task> work, string done)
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

            if (done != null) MessageBox.Show(done, Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                RegisterMarkdownDefaultAssociation(package.Id.FullName);
                RemoveCertificates(certificate.Thumbprint);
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

            UnregisterEditHandler();
            UnregisterMarkdownDefaultAssociation();

            foreach (var package in manager.FindPackagesForUser(string.Empty, PackageName, Publisher).ToList())
            {
                var familyName = package.Id.FamilyName;
                await DeployAsync(manager.RemovePackageAsync(package.Id.FullName));
                Registry.CurrentUser.DeleteSubKeyTree(ConsentStoreKey + @"\" + familyName, false);
            }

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
            const string prefix = @"Dependencies\x64\";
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

            var markdownProgId = WaitForMarkdownProgId(packageFullName);

            using (var openKey = WaitForFileClass(packageFullName))
            {
                foreach (var fileClass in EditHandlerClasses)
                {
                    WriteEditHandler(fileClass, openKey);
                }

                if (markdownProgId != null)
                {
                    using (var markdownOpenKey = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{markdownProgId}\Shell\open"))
                    {
                        WriteEditHandler(markdownProgId, markdownOpenKey ?? openKey);
                    }
                }
            }
        }

        private static void WriteEditHandler(string fileClass, RegistryKey openKey)
        {
            using (var editKey = Registry.CurrentUser.CreateSubKey($@"{ClassesKey}\{fileClass}\shell\edit"))
            using (var commandKey = editKey.CreateSubKey("command"))
            {
                if (openKey == null)
                {
                    commandKey.SetValue(string.Empty, "\"" + AliasPath + "\" \"%1\"", RegistryValueKind.String);
                    return;
                }

                using (var openCommandKey = openKey.OpenSubKey("command"))
                {
                    CopyValues(openKey, editKey, FileActivationValues);

                    if (openCommandKey != null)
                    {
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

        private static string WaitForMarkdownProgId(string packageFullName)
        {
            var stopwatch = Stopwatch.StartNew();

            while (true)
            {
                var progId = FindMarkdownProgId(packageFullName);
                if (progId != null || stopwatch.Elapsed > FileClassTimeout) return progId;
                Thread.Sleep(FileClassPollingInterval);
            }
        }

        private static string FindMarkdownProgId(string packageFullName)
        {
            using (var classes = Registry.CurrentUser.OpenSubKey(ClassesKey))
            {
                if (classes == null) return null;

                using (var openWithProgids = classes.OpenSubKey(@".md\OpenWithProgids"))
                {
                    if (openWithProgids != null)
                    {
                        foreach (var name in openWithProgids.GetValueNames())
                        {
                            if (!name.StartsWith("AppX", StringComparison.OrdinalIgnoreCase)) continue;
                            if (IsFileClassOfPackage(classes, name, packageFullName, requireMarkdownIcon: false)) return name;
                        }
                    }
                }

                foreach (var name in classes.GetSubKeyNames().Where(name => name.StartsWith("AppX", StringComparison.OrdinalIgnoreCase)))
                {
                    if (IsFileClassOfPackage(classes, name, packageFullName, requireMarkdownIcon: true)) return name;
                }
            }

            return null;
        }

        private static bool IsFileClassOfPackage(RegistryKey classes, string name, string packageFullName, bool requireMarkdownIcon)
        {
            using (var openKey = classes.OpenSubKey(name + @"\Shell\open"))
            {
                if (!string.Equals(openKey?.GetValue(PackageIdValue) as string, packageFullName, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(openKey.GetValue(ContractIdValue) as string, FileContract, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            if (!requireMarkdownIcon) return true;

            using (var iconKey = classes.OpenSubKey(name + @"\DefaultIcon"))
            {
                if (!(iconKey?.GetValue(string.Empty) is string icon)) return false;

                return icon.IndexOf("FileIcons/md.png", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       icon.IndexOf("FileIcons\\md.png", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        private static void RegisterMarkdownDefaultAssociation(string packageFullName)
        {
            var progId = WaitForMarkdownProgId(packageFullName);
            if (progId == null) return;

            foreach (var extension in MarkdownExtensions)
            {
                using (var userChoice = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\{extension}\UserChoice"))
                {
                    if (!string.IsNullOrEmpty(userChoice?.GetValue("ProgId") as string)) continue;
                }

                using (var extensionKey = Registry.CurrentUser.CreateSubKey($@"{ClassesKey}\{extension}"))
                {
                    extensionKey?.SetValue(string.Empty, progId, RegistryValueKind.String);
                }
            }
        }

        private static void UnregisterMarkdownDefaultAssociation()
        {
            foreach (var extension in MarkdownExtensions)
            {
                using (var extensionKey = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{extension}", true))
                {
                    if (extensionKey == null) continue;

                    if (!(extensionKey.GetValue(string.Empty) is string progId) ||
                        !progId.StartsWith("AppX", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    using (var openKey = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{progId}\Shell\open"))
                    {
                        if (openKey?.GetValue(PackageIdValue) is string packageId &&
                            packageId.StartsWith(PackageName + "_", StringComparison.OrdinalIgnoreCase))
                        {
                            extensionKey.DeleteValue(string.Empty, false);
                        }
                    }
                }
            }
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
                RemoveEditHandler(fileClass);
            }

            using (var classes = Registry.CurrentUser.OpenSubKey(ClassesKey))
            {
                if (classes == null) return;

                foreach (var name in classes.GetSubKeyNames().Where(name => name.StartsWith("AppX", StringComparison.OrdinalIgnoreCase)))
                {
                    RemoveEditHandler(name);
                }
            }
        }

        private static void RemoveEditHandler(string fileClass)
        {
            var editKey = $@"{ClassesKey}\{fileClass}\shell\edit";

            using (var edit = Registry.CurrentUser.OpenSubKey(editKey, true))
            {
                if (edit == null || !IsNotepadsEditKey(edit)) return;

                edit.DeleteSubKeyTree("command", false);

                foreach (var name in FileActivationValues)
                {
                    edit.DeleteValue(name, false);
                }

                if (edit.SubKeyCount > 0 || edit.ValueCount > 0) return;
            }

            Registry.CurrentUser.DeleteSubKey(editKey, false);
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
    }
}

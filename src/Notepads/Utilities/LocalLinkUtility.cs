namespace Notepads.Utilities
{
    using System;
    using System.IO;

    public static class LocalLinkUtility
    {
        private const string NetworkPathPrefix = "\\\\";

        public static bool TryGetLocalPath(string link, string documentPath, out string path)
        {
            path = null;

            if (string.IsNullOrWhiteSpace(link)) return false;

            link = link.Trim();

            var titleStart = link.IndexOf(" \"", StringComparison.Ordinal);
            if (titleStart > 0)
            {
                link = link.Substring(0, titleStart);
            }

            link = link.Trim(' ', '<', '>');

            if (link.Length == 0 || link[0] == '#') return false;

            try
            {
                if (Uri.TryCreate(link, UriKind.Absolute, out var uri))
                {
                    if (!uri.IsFile) return false;
                    path = uri.LocalPath;
                    return true;
                }

                if (string.IsNullOrEmpty(documentPath)) return false;

                var suffixStart = link.IndexOfAny(new[] { '#', '?' });
                if (suffixStart >= 0)
                {
                    link = link.Substring(0, suffixStart);
                }

                link = Uri.UnescapeDataString(link).Replace('/', Path.DirectorySeparatorChar);
                path = FileSystemUtility.GetAbsolutePath(Path.GetDirectoryName(documentPath), link);
                return true;
            }
            catch (Exception)
            {
                path = null;
                return false;
            }
        }

        public static bool IsNetworkPath(string path)
        {
            return path.StartsWith(NetworkPathPrefix, StringComparison.Ordinal);
        }

        public static bool IsOnUnrelatedNetworkShare(string path, string documentPath)
        {
            return IsNetworkPath(path) &&
                   !string.Equals(Path.GetPathRoot(path), Path.GetPathRoot(documentPath ?? string.Empty), StringComparison.OrdinalIgnoreCase);
        }
    }
}

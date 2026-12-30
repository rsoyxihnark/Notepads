namespace Notepads.Utilities
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading.Tasks;
    using Windows.Storage;

    public static class HiddenFileUtility
    {
        private const uint HiddenAttribute = 0x2;
        private const uint SystemAttribute = 0x4;
        private const uint NormalAttribute = 0x80;

        public static async Task<StorageFile> GetFileFromPathAsync(string path)
        {
            try
            {
                return await StorageFile.GetFileFromPathAsync(path);
            }
            catch (UnauthorizedAccessException)
            {
                if (!TryGetFileData(path, out var fileData)) throw;

                var visibleAttributes = fileData.Attributes & ~(HiddenAttribute | SystemAttribute);

                if (visibleAttributes == fileData.Attributes) throw;
                if (!SetFileAttributesFromAppW(path, visibleAttributes == 0 ? NormalAttribute : visibleAttributes)) throw;

                try
                {
                    return await StorageFile.GetFileFromPathAsync(path);
                }
                finally
                {
                    SetFileAttributesFromAppW(path, fileData.Attributes);
                }
            }
        }

        public static bool FileExists(string path)
        {
            return TryGetFileData(path, out _);
        }

        public static bool TryGetDateModified(string path, out long fileTime)
        {
            var isFound = TryGetFileData(path, out var fileData);
            fileTime = fileData.LastWriteTime;
            return isFound;
        }

        private static bool TryGetFileData(string path, out FileData fileData)
        {
            return GetFileAttributesExFromAppW(path, 0, out fileData);
        }

        [DllImport("api-ms-win-core-file-fromapp-l1-1-0.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileAttributesExFromAppW(string path, int infoLevel, out FileData fileData);

        [DllImport("api-ms-win-core-file-fromapp-l1-1-0.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetFileAttributesFromAppW(string path, uint attributes);

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct FileData
        {
            public uint Attributes;
            public long CreationTime;
            public long LastAccessTime;
            public long LastWriteTime;
            public uint SizeHigh;
            public uint SizeLow;
        }
    }
}

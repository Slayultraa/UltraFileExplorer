using System;
using System.Collections.Generic;
using Windows.Storage;
using Windows.UI.Xaml.Media;

namespace CxFileExplorerUWP.Models
{
    public enum FileCategory
    {
        Image,
        Audio,
        Video,
        Document,
        Archive,
        Other
    }

    public enum BrowserTargetKind
    {
        MainStorage,
        RemovableStorage,
        Downloads,
        Images,
        Audio,
        Videos,
        Documents,
        NewFiles,
        RecycleBin,
        CustomFolder,
        NetworkLocation
    }

    public class BrowserNavigationArgs
    {
        public BrowserTargetKind Kind { get; set; }
        public string Title { get; set; }
        public StorageFolder Folder { get; set; }
        public string FutureAccessToken { get; set; }
        public string Subtitle { get; set; }
    }

    public class AnalyzerNavigationArgs
    {
        public int InitialTabIndex { get; set; }
        public bool IsRemovable { get; set; }
    }

    public class StorageSummary
    {
        public string Label { get; set; }
        public bool IsRemovable { get; set; }
        public ulong TotalBytes { get; set; }
        public ulong FreeBytes { get; set; }
        public ulong UsedBytes => TotalBytes >= FreeBytes ? TotalBytes - FreeBytes : 0;
        public int UsedPercentage => TotalBytes > 0 ? (int)Math.Round((double)UsedBytes / TotalBytes * 100.0) : 0;
        public string UsedAndTotalText { get; set; }
        public string FreeText { get; set; }

        public ulong ImagesBytes { get; set; }
        public ulong AudioBytes { get; set; }
        public ulong VideosBytes { get; set; }
        public ulong DocumentsBytes { get; set; }
        public ulong ArchivesBytes { get; set; }
        public ulong OthersBytes { get; set; }

        public string ImagesText { get; set; }
        public string AudioText { get; set; }
        public string VideosText { get; set; }
        public string DocumentsText { get; set; }
        public string ArchivesText { get; set; }
        public string OthersText { get; set; }

        public List<FileEntry> LargeFiles { get; set; } = new List<FileEntry>();
        public ulong LargeFilesTotalBytes { get; set; }
        public string LargeFilesTotalText { get; set; }

        public List<FileEntry> DuplicateDownloads { get; set; } = new List<FileEntry>();
        public ulong DuplicateDownloadsBytes { get; set; }
        public string DuplicateDownloadsText { get; set; }

        public List<FileEntry> DuplicateFiles { get; set; } = new List<FileEntry>();
        public ulong DuplicateFilesBytes { get; set; }
        public string DuplicateFilesText { get; set; }

        public ulong CacheBytes { get; set; }
        public string CacheText { get; set; }
    }

    public class FileEntry
    {
        public string Name { get; set; }
        public string DisplayPath { get; set; }
        public string FullPath { get; set; }
        public ulong SizeBytes { get; set; }
        public string SizeText { get; set; }
        public DateTimeOffset DateModified { get; set; }
        public string DateText { get; set; }
        public bool IsFolder { get; set; }
        public FileCategory Category { get; set; }
        public string Glyph { get; set; }
        public Brush IconBackground { get; set; }
        public IStorageItem StorageItem { get; set; }
        public string RecycleKey { get; set; }
    }

    public class NetworkLocation
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Protocol { get; set; }
        public string Host { get; set; }
        public string Port { get; set; }
        public string Username { get; set; }
        public string RemotePath { get; set; }
    }

    public class SavedFolderItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }
        public string Token { get; set; }
    }
}

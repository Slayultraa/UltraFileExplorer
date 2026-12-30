using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CxFileExplorerUWP.Models;
using Windows.Storage;
using Windows.Storage.AccessCache;
using Windows.Storage.FileProperties;
using Windows.UI;
using Windows.UI.Xaml.Media;

namespace CxFileExplorerUWP.Services
{
    public static class StorageService
    {
        private const string RecycleFolderName = "CxRecycleBin";
        private const string CacheFolderName = "CxTempCache";
        private const string MainStorageTokenKey = "MainStorageFolderToken";
        private const string DownloadsTokenKey = "DownloadsFolderToken";
        private const string AddedFoldersSettingsKey = "SavedAddedFolders";
        private const ulong LargeFileThresholdBytes = 10UL * 1024UL * 1024UL; // 10 MB

        public static string LastInternalSourceDebug { get; private set; } = "Not scanned yet";
        public static string LastSdSourceDebug { get; private set; } = "No SD card";

        public static void SetMainStorageFolderToken(string token)
        {
            ApplicationData.Current.LocalSettings.Values[MainStorageTokenKey] = token;
        }

        public static async Task<StorageFolder> GetSavedMainStorageFolderAsync()
        {
            try
            {
                var vals = ApplicationData.Current.LocalSettings.Values;
                if (vals.ContainsKey(MainStorageTokenKey) && vals[MainStorageTokenKey] is string token && !string.IsNullOrEmpty(token))
                {
                    return await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(token);
                }
            }
            catch { }
            return null;
        }

        public static void SetDownloadsFolderToken(string token)
        {
            ApplicationData.Current.LocalSettings.Values[DownloadsTokenKey] = token;
        }

        public static async Task<StorageFolder> GetSavedDownloadsFolderAsync()
        {
            try
            {
                var vals = ApplicationData.Current.LocalSettings.Values;
                if (vals.ContainsKey(DownloadsTokenKey) && vals[DownloadsTokenKey] is string token && !string.IsNullOrEmpty(token))
                {
                    return await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(token);
                }
            }
            catch { }
            return null;
        }

        public static List<SavedFolderItem> LoadAddedFolders()
        {
            var list = new List<SavedFolderItem>();
            try
            {
                var vals = ApplicationData.Current.LocalSettings.Values;
                if (vals.ContainsKey(AddedFoldersSettingsKey) && vals[AddedFoldersSettingsKey] is string raw && !string.IsNullOrWhiteSpace(raw))
                {
                    var lines = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        var parts = line.Split('\t');
                        if (parts.Length >= 4)
                        {
                            list.Add(new SavedFolderItem
                            {
                                Id = parts[0],
                                Name = parts[1],
                                Path = parts[2],
                                Token = parts[3]
                            });
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        public static SavedFolderItem AddSavedFolder(StorageFolder folder, string token)
        {
            var list = LoadAddedFolders();
            string path = folder.Path ?? "";
            var existing = list.FirstOrDefault(x =>
                (!string.IsNullOrEmpty(path) && string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase)) ||
                string.Equals(x.Token, token, StringComparison.Ordinal));

            if (existing != null)
            {
                existing.Name = folder.Name;
                existing.Token = token;
                PersistAddedFolders(list);
                return existing;
            }

            var item = new SavedFolderItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = folder.Name,
                Path = path,
                Token = token
            };
            list.Add(item);
            PersistAddedFolders(list);
            return item;
        }

        public static void RemoveSavedFolder(string id)
        {
            var list = LoadAddedFolders().Where(x => x.Id != id).ToList();
            PersistAddedFolders(list);
        }

        public static async Task<StorageFolder> GetFolderByTokenAsync(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            try
            {
                return await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(token);
            }
            catch
            {
                return null;
            }
        }

        private static void PersistAddedFolders(List<SavedFolderItem> list)
        {
            var lines = list.Select(f => string.Join("\t", new[]
            {
                SanitizeSettingValue(f.Id),
                SanitizeSettingValue(f.Name),
                SanitizeSettingValue(f.Path),
                SanitizeSettingValue(f.Token)
            }));
            ApplicationData.Current.LocalSettings.Values[AddedFoldersSettingsKey] = string.Join("\n", lines);
        }

        private static string SanitizeSettingValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Replace("\t", " ").Replace("\n", " ").Replace("\r", " ");
        }

        private static readonly HashSet<string> ImageExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".tiff", ".dng" };

        private static readonly HashSet<string> AudioExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".mp3", ".m4a", ".wav", ".flac", ".ogg", ".wma", ".aac", ".opus" };

        private static readonly HashSet<string> VideoExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".3gp", ".webm", ".m4v" };

        private static readonly HashSet<string> DocExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".md", ".csv", ".rtf", ".json", ".xml", ".log" };

        private static readonly HashSet<string> ArchiveExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".zip", ".rar", ".7z", ".tar", ".gz", ".cab", ".appx", ".appxbundle", ".xap" };

        public static FileEntry ClipboardItem { get; set; }
        public static bool ClipboardIsMove { get; set; }

        public static async Task<List<StorageFolder>> GetRemovableRootsAsync()
        {
            var result = new List<StorageFolder>();
            try
            {
                var removable = KnownFolders.RemovableDevices;
                if (removable != null)
                {
                    var folders = await removable.GetFoldersAsync();
                    result.AddRange(folders);
                }
            }
            catch
            {
                // Removable storage may be unavailable or denied
            }
            return result;
        }

        public static async Task<StorageFolder> GetRecycleBinFolderAsync()
        {
            return await ApplicationData.Current.LocalFolder.CreateFolderAsync(
                RecycleFolderName, CreationCollisionOption.OpenIfExists);
        }

        public static async Task<StorageFolder> GetCacheFolderAsync()
        {
            return await ApplicationData.Current.TemporaryFolder.CreateFolderAsync(
                CacheFolderName, CreationCollisionOption.OpenIfExists);
        }

        public static async Task<StorageSummary> BuildSummaryAsync(bool removable = false)
        {
            var summary = new StorageSummary
            {
                Label = removable ? "SD card" : "Main storage",
                IsRemovable = removable
            };

            StorageFolder rootForSpace = ApplicationData.Current.LocalFolder;
            if (removable)
            {
                var cards = await GetRemovableRootsAsync();
                if (cards.Count > 0)
                {
                    rootForSpace = cards[0];
                    summary.Label = string.IsNullOrWhiteSpace(cards[0].DisplayName) ? "SD card" : cards[0].DisplayName;
                    var sdSpace = await TryGetFolderSpaceAsync(rootForSpace);
                    summary.TotalBytes = sdSpace.Item1;
                    summary.FreeBytes = sdSpace.Item2;
                }
                else
                {
                    FillFormattedSummary(summary);
                    return summary;
                }
            }
            else
            {
                // On Windows 10 Mobile, if apps/libraries are set to save to SD card,
                // ApplicationData.Current.LocalFolder points to D:\ instead of internal C:\!
                var cards = await GetRemovableRootsAsync();
                ulong sdCap = 0;
                string sdRoot = "";
                if (cards.Count > 0)
                {
                    var sdSp = await TryGetFolderSpaceAsync(cards[0]);
                    sdCap = sdSp.Item1;
                    if (!string.IsNullOrEmpty(cards[0].Path) && cards[0].Path.Length >= 3)
                        sdRoot = cards[0].Path.Substring(0, 3);
                    LastSdSourceDebug = string.Format("{0} ({1})", string.IsNullOrEmpty(cards[0].Path) ? cards[0].DisplayName : cards[0].Path, FormatBytes(sdCap));
                }
                else
                {
                    LastSdSourceDebug = "None detected";
                }

                var internalSpace = await TryGetInternalStorageSpaceAsync(sdCap, sdRoot);
                summary.TotalBytes = internalSpace.Item1;
                summary.FreeBytes = internalSpace.Item2;
            }

            var allFiles = new List<FileEntry>();
            var downloadFiles = new List<FileEntry>();

            if (removable)
            {
                await ScanFolderShallowOrBoundedAsync(rootForSpace, allFiles, "/" + summary.Label, 0, 2, 120);
            }
            else
            {
                await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.PicturesLibrary), allFiles, "/Pictures", 120);
                await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.MusicLibrary), allFiles, "/Music", 120);
                await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.VideosLibrary), allFiles, "/Videos", 120);
                await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.DocumentsLibrary), allFiles, "/Documents", 120);

                // Scan any user-picked folders pinned in FutureAccessList
                foreach (var entry in StorageApplicationPermissions.FutureAccessList.Entries)
                {
                    try
                    {
                        var folder = await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(entry.Token);
                        if (folder != null)
                        {
                            var picked = new List<FileEntry>();
                            await ScanFolderShallowOrBoundedAsync(folder, picked, "/" + folder.Name, 0, 1, 60);
                            allFiles.AddRange(picked);
                            if (folder.Name.IndexOf("Download", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                downloadFiles.AddRange(picked);
                            }
                        }
                    }
                    catch
                    {
                        // Token may be invalid or removed
                    }
                }
            }

            // Categorize
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in allFiles)
            {
                string key = string.IsNullOrEmpty(f.FullPath) ? (f.DisplayPath + "/" + f.Name + ":" + f.SizeBytes) : f.FullPath;
                if (!seenPaths.Add(key))
                    continue;

                switch (f.Category)
                {
                    case FileCategory.Image: summary.ImagesBytes += f.SizeBytes; break;
                    case FileCategory.Audio: summary.AudioBytes += f.SizeBytes; break;
                    case FileCategory.Video: summary.VideosBytes += f.SizeBytes; break;
                    case FileCategory.Document: summary.DocumentsBytes += f.SizeBytes; break;
                    case FileCategory.Archive: summary.ArchivesBytes += f.SizeBytes; break;
                    default: summary.OthersBytes += f.SizeBytes; break;
                }

                if (f.SizeBytes >= LargeFileThresholdBytes)
                {
                    summary.LargeFiles.Add(f);
                    summary.LargeFilesTotalBytes += f.SizeBytes;
                }
            }

            summary.LargeFiles = summary.LargeFiles
                .OrderByDescending(f => f.SizeBytes)
                .Take(20)
                .ToList();

            // Duplicate detection (by size + normalized base name)
            var dupGroups = allFiles
                .Where(f => f.SizeBytes > 0)
                .GroupBy(f => f.SizeBytes + "|" + NormalizeNameForDuplicate(f.Name))
                .Where(g => g.Count() > 1);

            foreach (var grp in dupGroups)
            {
                foreach (var dup in grp.Skip(1))
                {
                    summary.DuplicateFiles.Add(dup);
                    summary.DuplicateFilesBytes += dup.SizeBytes;
                }
            }

            var dlDupGroups = downloadFiles
                .Where(f => f.SizeBytes > 0)
                .GroupBy(f => f.SizeBytes + "|" + NormalizeNameForDuplicate(f.Name))
                .Where(g => g.Count() > 1);

            foreach (var grp in dlDupGroups)
            {
                foreach (var dup in grp.Skip(1))
                {
                    summary.DuplicateDownloads.Add(dup);
                    summary.DuplicateDownloadsBytes += dup.SizeBytes;
                }
            }

            // Cache size
            try
            {
                var cacheFolder = await GetCacheFolderAsync();
                var cacheItems = new List<FileEntry>();
                await ScanFolderShallowOrBoundedAsync(cacheFolder, cacheItems, "/Cache", 0, 2, 100);
                summary.CacheBytes = cacheItems.Aggregate(0UL, (acc, x) => acc + x.SizeBytes);
            }
            catch
            {
                summary.CacheBytes = 0;
            }

            FillFormattedSummary(summary);
            return summary;
        }

        private static string NormalizeNameForDuplicate(string fileName)
        {
            string ext = Path.GetExtension(fileName);
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            // Strip common duplicate suffixes like " (1)", " (2)", " - Copy"
            int idx = baseName.LastIndexOf(" (", StringComparison.Ordinal);
            if (idx > 0 && baseName.EndsWith(")"))
                baseName = baseName.Substring(0, idx);
            if (baseName.EndsWith(" - Copy", StringComparison.OrdinalIgnoreCase))
                baseName = baseName.Substring(0, baseName.Length - 7);
            return (baseName.Trim() + ext).ToLowerInvariant();
        }

        private static void FillFormattedSummary(StorageSummary s)
        {
            s.UsedAndTotalText = s.TotalBytes > 0
                ? string.Format("{0} / {1}", FormatBytes(s.UsedBytes), FormatBytes(s.TotalBytes))
                : (s.IsRemovable ? "Tap to browse" : "Set in ... menu");
            s.FreeText = s.TotalBytes > 0
                ? string.Format("{0} free", FormatBytes(s.FreeBytes))
                : "Storage info unavailable";

            s.ImagesText = FormatBytes(s.ImagesBytes);
            s.AudioText = FormatBytes(s.AudioBytes);
            s.VideosText = FormatBytes(s.VideosBytes);
            s.DocumentsText = FormatBytes(s.DocumentsBytes);
            s.ArchivesText = FormatBytes(s.ArchivesBytes);
            s.OthersText = FormatBytes(s.OthersBytes);

            s.LargeFilesTotalText = FormatBytes(s.LargeFilesTotalBytes);
            s.DuplicateDownloadsText = FormatBytes(s.DuplicateDownloadsBytes);
            s.DuplicateFilesText = FormatBytes(s.DuplicateFilesBytes);
            s.CacheText = FormatBytes(s.CacheBytes);
        }

        [DllImport("api-ms-win-core-file-l1-2-0.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDiskFreeSpaceExW(
            string lpDirectoryName,
            out ulong lpFreeBytesAvailableToCaller,
            out ulong lpTotalNumberOfBytes,
            out ulong lpTotalNumberOfFreeBytes);

        [DllImport("kernel32.dll", EntryPoint = "GetDiskFreeSpaceExW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDiskFreeSpaceExWKernel(
            string lpDirectoryName,
            out ulong lpFreeBytesAvailableToCaller,
            out ulong lpTotalNumberOfBytes,
            out ulong lpTotalNumberOfFreeBytes);

        private static bool MatchesSdCard(ulong totalBytes, string path, ulong sdCap, string sdRoot)
        {
            if (!string.IsNullOrEmpty(sdRoot) && !string.IsNullOrEmpty(path) &&
                path.StartsWith(sdRoot, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (sdCap > 0 && totalBytes > 0)
            {
                ulong diff = totalBytes > sdCap ? totalBytes - sdCap : sdCap - totalBytes;
                if (diff < 64UL * 1024UL * 1024UL) // within 64 MB of SD card total
                    return true;
            }
            return false;
        }

        private static async Task<Tuple<ulong, ulong>> TryGetInternalStorageSpaceAsync(ulong sdCap, string sdRoot)
        {
            // 0. If the user explicitly selected their internal Main storage folder, trust it first!
            var savedMain = await GetSavedMainStorageFolderAsync();
            if (savedMain != null)
            {
                var sp = await TryGetFolderSpaceAsync(savedMain);
                if (sp.Item1 > 0)
                {
                    LastInternalSourceDebug = "User-picked: " + savedMain.Path + " (" + FormatBytes(sp.Item1) + ")";
                    return sp;
                }
            }

            // 1. Try Windows Phone internal storage paths directly via WinRT
            string[] internalCandidates = new[]
            {
                @"C:\Data\Users\Public",
                @"C:\Data\Users\DefApps",
                @"C:\Data\SharedData",
                @"C:\Data",
                @"C:\"
            };

            foreach (var path in internalCandidates)
            {
                try
                {
                    var folder = await StorageFolder.GetFolderFromPathAsync(path);
                    var sp = await TryGetFolderSpaceAsync(folder);
                    if (sp.Item1 > 0 && !MatchesSdCard(sp.Item1, folder.Path, sdCap, sdRoot))
                    {
                        LastInternalSourceDebug = "WinRT: " + path + " (" + FormatBytes(sp.Item1) + ")";
                        return sp;
                    }
                }
                catch { }
            }

            // 2. Try Win32 GetDiskFreeSpaceExW on C:\ paths (works even when app is installed on SD card D:\)
            foreach (var path in internalCandidates)
            {
                try
                {
                    if (GetDiskFreeSpaceExW(path, out ulong avail, out ulong total, out ulong free) &&
                        total > 0 && !MatchesSdCard(total, path, sdCap, sdRoot))
                    {
                        LastInternalSourceDebug = "API: " + path + " (" + FormatBytes(total) + ")";
                        return Tuple.Create(total, free);
                    }
                }
                catch { }

                try
                {
                    if (GetDiskFreeSpaceExWKernel(path, out ulong avail, out ulong total, out ulong free) &&
                        total > 0 && !MatchesSdCard(total, path, sdCap, sdRoot))
                    {
                        LastInternalSourceDebug = "Kernel32: " + path + " (" + FormatBytes(total) + ")";
                        return Tuple.Create(total, free);
                    }
                }
                catch { }
            }

            // 3. Probe AppData & KnownFolders — accept the first one that is NOT on the SD card!
            StorageFolder[] foldersToProbe = new[]
            {
                ApplicationData.Current.LocalFolder,
                ApplicationData.Current.LocalCacheFolder,
                ApplicationData.Current.TemporaryFolder,
                TryGetFolder(() => KnownFolders.DocumentsLibrary),
                TryGetFolder(() => KnownFolders.PicturesLibrary),
                TryGetFolder(() => KnownFolders.CameraRoll),
                TryGetFolder(() => KnownFolders.SavedPictures),
                TryGetFolder(() => KnownFolders.VideosLibrary),
                TryGetFolder(() => KnownFolders.MusicLibrary),
                TryGetFolder(() => KnownFolders.Playlists),
                TryGetFolder(() => KnownFolders.Objects3D)
            };

            foreach (var f in foldersToProbe)
            {
                if (f == null) continue;
                var sp = await TryGetFolderSpaceAsync(f);
                if (sp.Item1 > 0 && !MatchesSdCard(sp.Item1, f.Path, sdCap, sdRoot))
                {
                    LastInternalSourceDebug = "Folder: " + (string.IsNullOrEmpty(f.Path) ? f.DisplayName : f.Path) + " (" + FormatBytes(sp.Item1) + ")";
                    return sp;
                }
            }

            // 4. Do NOT silently show the SD card's 238 GB as "Main storage"!
            //    If we have an SD card and every sandbox-accessible folder resolved to the SD card,
            //    report 0 so the UI tells the user to tap & pick This Device (C:\) once.
            if (sdCap > 0)
            {
                LastInternalSourceDebug = "Blocked by sandbox (all folders resolved to SD card). Use 'Set Main storage folder...'";
                return Tuple.Create(0UL, 0UL);
            }

            var fallback = await TryGetFolderSpaceAsync(ApplicationData.Current.LocalFolder);
            LastInternalSourceDebug = "LocalFolder: " + ApplicationData.Current.LocalFolder.Path + " (" + FormatBytes(fallback.Item1) + ")";
            return fallback;
        }

        private static async Task<Tuple<ulong, ulong>> TryGetFolderSpaceAsync(StorageFolder folder)
        {
            if (folder == null) return Tuple.Create(0UL, 0UL);
            try
            {
                var props = await folder.Properties.RetrievePropertiesAsync(
                    new[] { "System.FreeSpace", "System.Capacity" });

                ulong cap = 0;
                ulong free = 0;
                if (props.ContainsKey("System.Capacity") && props["System.Capacity"] is ulong c)
                    cap = c;
                if (props.ContainsKey("System.FreeSpace") && props["System.FreeSpace"] is ulong f)
                    free = f;

                if (cap > 0)
                    return Tuple.Create(cap, free);
            }
            catch { }

            try
            {
                if (!string.IsNullOrEmpty(folder.Path) &&
                    GetDiskFreeSpaceExW(folder.Path, out ulong avail, out ulong total, out ulong free) && total > 0)
                {
                    return Tuple.Create(total, free);
                }
            }
            catch { }

            return Tuple.Create(0UL, 0UL);
        }

        private static StorageFolder TryGetFolder(Func<StorageFolder> getter)
        {
            try { return getter(); }
            catch { return null; }
        }

        private static async Task SafeScanLibraryAsync(StorageFolder folder, List<FileEntry> target, string label, int maxFiles)
        {
            if (folder == null) return;
            await ScanFolderShallowOrBoundedAsync(folder, target, label, 0, 2, maxFiles);
        }

        private static async Task ScanFolderShallowOrBoundedAsync(
            StorageFolder folder, List<FileEntry> output, string displayPath, int depth, int maxDepth, int maxFiles)
        {
            if (folder == null || output.Count >= maxFiles) return;
            try
            {
                var files = await folder.GetFilesAsync();
                foreach (var file in files)
                {
                    if (output.Count >= maxFiles) break;
                    BasicProperties props = null;
                    try { props = await file.GetBasicPropertiesAsync(); } catch { }
                    ulong size = props != null ? props.Size : 0UL;
                    var mod = props != null ? props.DateModified : file.DateCreated;
                    output.Add(CreateFileEntry(file, displayPath, size, mod));
                }

                if (depth < maxDepth && output.Count < maxFiles)
                {
                    var subFolders = await folder.GetFoldersAsync();
                    foreach (var sub in subFolders)
                    {
                        if (output.Count >= maxFiles) break;
                        await ScanFolderShallowOrBoundedAsync(sub, output, displayPath + "/" + sub.Name, depth + 1, maxDepth, maxFiles);
                    }
                }
            }
            catch
            {
                // Skip protected/inaccessible directories gracefully
            }
        }

        public static async Task<List<FileEntry>> ListFolderEntriesAsync(StorageFolder folder, string displayPath)
        {
            var items = new List<FileEntry>();
            if (folder == null) return items;

            try
            {
                var subFolders = await folder.GetFoldersAsync();
                foreach (var sub in subFolders.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
                {
                    items.Add(new FileEntry
                    {
                        Name = sub.Name,
                        DisplayPath = displayPath,
                        FullPath = sub.Path,
                        IsFolder = true,
                        SizeText = "Folder",
                        DateModified = sub.DateCreated,
                        DateText = sub.DateCreated.LocalDateTime.ToString("MMM d, yyyy"),
                        Glyph = "\uE8B7",
                        IconBackground = new SolidColorBrush(Color.FromArgb(255, 245, 137, 0)),
                        StorageItem = sub
                    });
                }

                var files = await folder.GetFilesAsync();
                foreach (var file in files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
                {
                    BasicProperties props = null;
                    try { props = await file.GetBasicPropertiesAsync(); } catch { }
                    ulong size = props != null ? props.Size : 0UL;
                    var mod = props != null ? props.DateModified : file.DateCreated;
                    items.Add(CreateFileEntry(file, displayPath, size, mod));
                }
            }
            catch
            {
                // Return what we could read
            }

            return items;
        }

        public static async Task<List<FileEntry>> ListNewFilesAsync(int maxCount = 60)
        {
            var all = new List<FileEntry>();
            await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.PicturesLibrary), all, "/Pictures", 40);
            await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.MusicLibrary), all, "/Music", 40);
            await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.VideosLibrary), all, "/Videos", 40);
            await SafeScanLibraryAsync(TryGetFolder(() => KnownFolders.DocumentsLibrary), all, "/Documents", 40);

            return all.OrderByDescending(f => f.DateModified).Take(maxCount).ToList();
        }

        public static async Task<ulong> ClearCacheAsync()
        {
            ulong freed = 0;
            try
            {
                var cache = await GetCacheFolderAsync();
                var items = await cache.GetItemsAsync();
                foreach (var item in items)
                {
                    if (item is StorageFile f)
                    {
                        try
                        {
                            var props = await f.GetBasicPropertiesAsync();
                            freed += props.Size;
                            await f.DeleteAsync(StorageDeleteOption.PermanentDelete);
                        }
                        catch { }
                    }
                    else if (item is StorageFolder sub)
                    {
                        try { await sub.DeleteAsync(StorageDeleteOption.PermanentDelete); } catch { }
                    }
                }
            }
            catch { }
            return freed;
        }

        public static async Task<bool> MoveToRecycleBinAsync(IStorageItem item)
        {
            if (item == null) return false;
            try
            {
                var bin = await GetRecycleBinFolderAsync();
                if (item is StorageFile file)
                {
                    await file.MoveAsync(bin, file.Name, NameCollisionOption.GenerateUniqueName);
                    return true;
                }
            }
            catch { }
            return false;
        }

        public static FileEntry CreateFileEntry(StorageFile file, string displayPath, ulong sizeBytes, DateTimeOffset modified)
        {
            var cat = Categorize(file.FileType);
            return new FileEntry
            {
                Name = file.Name,
                DisplayPath = displayPath,
                FullPath = file.Path,
                SizeBytes = sizeBytes,
                SizeText = FormatBytes(sizeBytes),
                DateModified = modified,
                DateText = modified.LocalDateTime.ToString("MMM d, yyyy"),
                IsFolder = false,
                Category = cat,
                Glyph = GetGlyphForCategory(cat),
                IconBackground = GetBrushForCategory(cat),
                StorageItem = file
            };
        }

        public static FileCategory Categorize(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return FileCategory.Other;
            if (ImageExts.Contains(extension)) return FileCategory.Image;
            if (AudioExts.Contains(extension)) return FileCategory.Audio;
            if (VideoExts.Contains(extension)) return FileCategory.Video;
            if (DocExts.Contains(extension)) return FileCategory.Document;
            if (ArchiveExts.Contains(extension)) return FileCategory.Archive;
            return FileCategory.Other;
        }

        public static string GetGlyphForCategory(FileCategory cat)
        {
            switch (cat)
            {
                case FileCategory.Image: return "\uEB9F";
                case FileCategory.Audio: return "\uE8D6";
                case FileCategory.Video: return "\uE714";
                case FileCategory.Document: return "\uE8A5";
                case FileCategory.Archive: return "\uF012";
                default: return "\uE7C3";
            }
        }

        public static SolidColorBrush GetBrushForCategory(FileCategory cat)
        {
            switch (cat)
            {
                case FileCategory.Image: return new SolidColorBrush(Color.FromArgb(255, 123, 31, 162));  // Purple
                case FileCategory.Audio: return new SolidColorBrush(Color.FromArgb(255, 0, 121, 107));   // Teal
                case FileCategory.Video: return new SolidColorBrush(Color.FromArgb(255, 198, 40, 40));   // Red
                case FileCategory.Document: return new SolidColorBrush(Color.FromArgb(255, 40, 81, 163));// Blue
                case FileCategory.Archive: return new SolidColorBrush(Color.FromArgb(255, 96, 113, 112));// Slate
                default: return new SolidColorBrush(Color.FromArgb(255, 96, 113, 112));
            }
        }

        public static string FormatBytes(ulong bytes)
        {
            if (bytes < 1024UL) return bytes + " B";
            double kb = bytes / 1024.0;
            if (kb < 1024.0) return kb.ToString(kb < 10 ? "0.0" : "0") + " KB";
            double mb = kb / 1024.0;
            if (mb < 1024.0) return mb.ToString(mb < 10 ? "0.0" : "0") + " MB";
            double gb = mb / 1024.0;
            if (gb < 1024.0) return gb.ToString(gb < 10 ? "0.00" : "0.0") + " GB";
            double tb = gb / 1024.0;
            return tb.ToString("0.00") + " TB";
        }
    }
}

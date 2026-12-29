using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CxFileExplorerUWP.Models;
using CxFileExplorerUWP.Services;
using Windows.Storage;
using Windows.Storage.AccessCache;
using Windows.Storage.Pickers;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace CxFileExplorerUWP.Views
{
    public sealed partial class FileBrowserPage : Page
    {
        private readonly Stack<StorageFolder> _folderStack = new Stack<StorageFolder>();
        private BrowserTargetKind _kind;
        private StorageFolder _currentFolder;
        private List<FileEntry> _allEntries = new List<FileEntry>();
        private string _sortMode = "name";

        public FileBrowserPage()
        {
            InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            AccentThemeService.Instance.ApplyDarkStatusBar();
            SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility = AppViewBackButtonVisibility.Visible;

            if (e.Parameter is BrowserNavigationArgs args)
            {
                _kind = args.Kind;
                TitleText.Text = string.IsNullOrEmpty(args.Title) ? "Files" : args.Title;
                _currentFolder = args.Folder;
            }

            UpdatePasteButtonVisibility();
            await LoadEntriesAsync();
        }

        private void UpdatePasteButtonVisibility()
        {
            PasteButton.Visibility = (StorageService.ClipboardItem != null && _currentFolder != null)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private async Task LoadEntriesAsync()
        {
            _allEntries = new List<FileEntry>();

            if (_currentFolder != null)
            {
                BreadcrumbText.Text = string.IsNullOrEmpty(_currentFolder.Path) ? _currentFolder.Name : _currentFolder.Path;
                _allEntries = await StorageService.ListFolderEntriesAsync(_currentFolder, "/" + _currentFolder.Name);
            }
            else
            {
                switch (_kind)
                {
                    case BrowserTargetKind.Images:
                        _currentFolder = TryGet(() => KnownFolders.PicturesLibrary);
                        break;
                    case BrowserTargetKind.Audio:
                        _currentFolder = TryGet(() => KnownFolders.MusicLibrary);
                        break;
                    case BrowserTargetKind.Videos:
                        _currentFolder = TryGet(() => KnownFolders.VideosLibrary);
                        break;
                    case BrowserTargetKind.Documents:
                        _currentFolder = TryGet(() => KnownFolders.DocumentsLibrary);
                        break;
                    case BrowserTargetKind.RecycleBin:
                        _currentFolder = await StorageService.GetRecycleBinFolderAsync();
                        break;
                    case BrowserTargetKind.RemovableStorage:
                        var cards = await StorageService.GetRemovableRootsAsync();
                        if (cards.Count > 0) _currentFolder = cards[0];
                        break;
                    case BrowserTargetKind.NewFiles:
                        BreadcrumbText.Text = "Recent across libraries";
                        _allEntries = await StorageService.ListNewFilesAsync(80);
                        ApplyFilterAndSort();
                        UpdatePasteButtonVisibility();
                        return;
                    case BrowserTargetKind.Downloads:
                        _currentFolder = await StorageService.GetSavedDownloadsFolderAsync();
                        if (_currentFolder == null)
                        {
                            // UWP restricts enumerating the global Downloads folder without user selection
                            BreadcrumbText.Text = "Tap Open Folder to pick Downloads";
                            _allEntries = new List<FileEntry>();
                            EmptyStateText.Text = "Windows 10 Mobile requires picking the Downloads folder once to grant read/write access.";
                            ApplyFilterAndSort();
                            UpdatePasteButtonVisibility();
                            return;
                        }
                        break;
                }

                if (_currentFolder != null)
                {
                    BreadcrumbText.Text = string.IsNullOrEmpty(_currentFolder.Path) ? _currentFolder.Name : _currentFolder.Path;
                    _allEntries = await StorageService.ListFolderEntriesAsync(_currentFolder, "/" + _currentFolder.Name);
                }
            }

            EmptyStateText.Text = "No files found here.";
            ApplyFilterAndSort();
            UpdatePasteButtonVisibility();
        }

        private StorageFolder TryGet(Func<StorageFolder> getter)
        {
            try { return getter(); }
            catch { return null; }
        }

        private void ApplyFilterAndSort()
        {
            IEnumerable<FileEntry> query = _allEntries;
            string filter = (SearchBox.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(filter))
            {
                query = query.Where(x => x.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            switch (_sortMode)
            {
                case "date":
                    query = query.OrderByDescending(x => x.IsFolder).ThenByDescending(x => x.DateModified);
                    break;
                case "size":
                    query = query.OrderByDescending(x => x.IsFolder).ThenByDescending(x => x.SizeBytes);
                    break;
                default:
                    query = query.OrderByDescending(x => x.IsFolder).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase);
                    break;
            }

            var list = query.ToList();
            EntriesListView.ItemsSource = list;
            EmptyStatePanel.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ItemCountText.Text = list.Count == 1 ? "1 item" : list.Count + " items";
        }

        private async void OnEntryClick(object sender, ItemClickEventArgs e)
        {
            var entry = e.ClickedItem as FileEntry;
            if (entry == null) return;

            if (entry.IsFolder && entry.StorageItem is StorageFolder sub)
            {
                if (_currentFolder != null)
                    _folderStack.Push(_currentFolder);
                _currentFolder = sub;
                TitleText.Text = sub.Name;
                await LoadEntriesAsync();
            }
            else if (entry.StorageItem is StorageFile file)
            {
                try
                {
                    await Launcher.LaunchFileAsync(file);
                }
                catch
                {
                    var dlg = new ContentDialog
                    {
                        Title = "Cannot open file",
                        Content = "No app on this device is registered to open " + file.FileType + " files.",
                        PrimaryButtonText = "OK"
                    };
                    await dlg.ShowAsync();
                }
            }
        }

        private void OnItemOptionsClick(object sender, RoutedEventArgs e)
        {
            var entry = (sender as FrameworkElement)?.Tag as FileEntry;
            if (entry == null) return;

            var flyout = new MenuFlyout();

            var copyItem = new MenuFlyoutItem { Text = "Copy" };
            copyItem.Click += (s, args) =>
            {
                StorageService.ClipboardItem = entry;
                StorageService.ClipboardIsMove = false;
                UpdatePasteButtonVisibility();
            };
            flyout.Items.Add(copyItem);

            var moveItem = new MenuFlyoutItem { Text = "Move" };
            moveItem.Click += (s, args) =>
            {
                StorageService.ClipboardItem = entry;
                StorageService.ClipboardIsMove = true;
                UpdatePasteButtonVisibility();
            };
            flyout.Items.Add(moveItem);

            var renameItem = new MenuFlyoutItem { Text = "Rename" };
            renameItem.Click += async (s, args) => await RenameEntryAsync(entry);
            flyout.Items.Add(renameItem);

            var deleteItem = new MenuFlyoutItem { Text = _kind == BrowserTargetKind.RecycleBin ? "Delete permanently" : "Move to Recycle Bin" };
            deleteItem.Click += async (s, args) => await DeleteEntryAsync(entry);
            flyout.Items.Add(deleteItem);

            flyout.Items.Add(new MenuFlyoutSeparator());

            var propsItem = new MenuFlyoutItem { Text = "Properties" };
            propsItem.Click += async (s, args) =>
            {
                var dlg = new ContentDialog
                {
                    Title = entry.Name,
                    Content = string.Format("Size: {0}\nModified: {1}\nPath: {2}", entry.SizeText, entry.DateText, entry.FullPath),
                    PrimaryButtonText = "OK"
                };
                await dlg.ShowAsync();
            };
            flyout.Items.Add(propsItem);

            flyout.ShowAt(sender as FrameworkElement);
        }

        private async Task RenameEntryAsync(FileEntry entry)
        {
            var input = new TextBox { Text = entry.Name };
            var dlg = new ContentDialog
            {
                Title = "Rename",
                Content = input,
                PrimaryButtonText = "Rename",
                SecondaryButtonText = "Cancel"
            };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
            {
                try
                {
                    await entry.StorageItem.RenameAsync(input.Text.Trim(), NameCollisionOption.GenerateUniqueName);
                    await LoadEntriesAsync();
                }
                catch { }
            }
        }

        private async Task DeleteEntryAsync(FileEntry entry)
        {
            if (_kind == BrowserTargetKind.RecycleBin)
            {
                try
                {
                    await entry.StorageItem.DeleteAsync(StorageDeleteOption.PermanentDelete);
                }
                catch { }
            }
            else
            {
                bool moved = await StorageService.MoveToRecycleBinAsync(entry.StorageItem);
                if (!moved)
                {
                    try { await entry.StorageItem.DeleteAsync(StorageDeleteOption.Default); } catch { }
                }
            }
            await LoadEntriesAsync();
        }

        private async void OnPasteClick(object sender, RoutedEventArgs e)
        {
            if (StorageService.ClipboardItem?.StorageItem is StorageFile file && _currentFolder != null)
            {
                try
                {
                    if (StorageService.ClipboardIsMove)
                    {
                        await file.MoveAsync(_currentFolder, file.Name, NameCollisionOption.GenerateUniqueName);
                        StorageService.ClipboardItem = null;
                    }
                    else
                    {
                        await file.CopyAsync(_currentFolder, file.Name, NameCollisionOption.GenerateUniqueName);
                    }
                    await LoadEntriesAsync();
                }
                catch { }
            }
        }

        private async void OnPinCurrentFolderClick(object sender, RoutedEventArgs e)
        {
            string tileId = LiveTileService.TileIdDownloads;
            string displayName = string.IsNullOrWhiteSpace(TitleText.Text) ? "Folder" : TitleText.Text;
            string navArg = "nav=downloads";

            switch (_kind)
            {
                case BrowserTargetKind.Downloads:
                    tileId = LiveTileService.TileIdDownloads;
                    navArg = "nav=downloads";
                    break;
                case BrowserTargetKind.Images:
                    tileId = LiveTileService.TileIdImages;
                    navArg = "nav=images";
                    break;
                case BrowserTargetKind.Audio:
                    tileId = LiveTileService.TileIdAudio;
                    navArg = "nav=audio";
                    break;
                case BrowserTargetKind.Videos:
                    tileId = LiveTileService.TileIdVideos;
                    navArg = "nav=videos";
                    break;
                case BrowserTargetKind.Documents:
                    tileId = LiveTileService.TileIdDocuments;
                    navArg = "nav=documents";
                    break;
                case BrowserTargetKind.RecycleBin:
                    tileId = LiveTileService.TileIdRecycleBin;
                    navArg = "nav=recyclebin";
                    break;
                case BrowserTargetKind.RemovableStorage:
                    tileId = LiveTileService.TileIdSdCard;
                    navArg = "nav=sdcard";
                    break;
                default:
                    if (_currentFolder != null)
                    {
                        string token = StorageApplicationPermissions.FutureAccessList.Add(_currentFolder);
                        tileId = "CxTile_" + Math.Abs(_currentFolder.Path.GetHashCode()).ToString();
                        navArg = "nav=folder|" + token;
                    }
                    break;
            }

            bool pinned = await LiveTileService.TogglePinSecondaryTileAsync(tileId, displayName, navArg);
            var dlg = new ContentDialog
            {
                Title = pinned ? "Pinned to Start" : "Removed from Start",
                Content = pinned
                    ? string.Format("{0} shortcut is now pinned to your Start menu.", displayName)
                    : string.Format("{0} tile was unpinned.", displayName),
                PrimaryButtonText = "OK"
            };
            await dlg.ShowAsync();
        }

        private async void OnNewFolderClick(object sender, RoutedEventArgs e)
        {
            if (_currentFolder == null) return;
            var input = new TextBox { PlaceholderText = "New folder" };
            var dlg = new ContentDialog
            {
                Title = "Create folder",
                Content = input,
                PrimaryButtonText = "Create",
                SecondaryButtonText = "Cancel"
            };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(input.Text))
            {
                try
                {
                    await _currentFolder.CreateFolderAsync(input.Text.Trim(), CreationCollisionOption.GenerateUniqueName);
                    await LoadEntriesAsync();
                }
                catch { }
            }
        }

        private async void OnOpenFolderPickerClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.Downloads };
                picker.FileTypeFilter.Add("*");
                StorageFolder picked = await picker.PickSingleFolderAsync();
                if (picked != null)
                {
                    string token = StorageApplicationPermissions.FutureAccessList.Add(picked);
                    if (_kind == BrowserTargetKind.Downloads)
                    {
                        StorageService.SetDownloadsFolderToken(token);
                    }
                    _currentFolder = picked;
                    TitleText.Text = picked.Name;
                    await LoadEntriesAsync();
                }
            }
            catch { }
        }

        private async void OnBackClick(object sender, RoutedEventArgs e)
        {
            if (_folderStack.Count > 0)
            {
                _currentFolder = _folderStack.Pop();
                TitleText.Text = _currentFolder.Name;
                await LoadEntriesAsync();
            }
            else if (Frame.CanGoBack)
            {
                Frame.GoBack();
            }
        }

        private async void OnRefreshClick(object sender, RoutedEventArgs e) => await LoadEntriesAsync();
        private void OnSearchTextChanged(object sender, TextChangedEventArgs e) => ApplyFilterAndSort();
        private void OnSortByNameClick(object sender, RoutedEventArgs e) { _sortMode = "name"; ApplyFilterAndSort(); }
        private void OnSortByDateClick(object sender, RoutedEventArgs e) { _sortMode = "date"; ApplyFilterAndSort(); }
        private void OnSortBySizeClick(object sender, RoutedEventArgs e) { _sortMode = "size"; ApplyFilterAndSort(); }
    }
}

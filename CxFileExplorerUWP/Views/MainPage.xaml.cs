using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CxFileExplorerUWP.Models;
using CxFileExplorerUWP.Services;
using Windows.Storage;
using Windows.Storage.AccessCache;
using Windows.Storage.Pickers;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Navigation;

namespace CxFileExplorerUWP.Views
{
    public sealed partial class MainPage : Page
    {
        private StorageSummary _mainSummary;
        private StorageSummary _sdSummary;
        private bool _showingSdHero;
        private bool _hasSdCard;
        private int _activeTabIndex;

        public MainPage()
        {
            InitializeComponent();
            AccentThemeService.Instance.ThemeChanged += OnSystemThemeChanged;
            MainTabBarGrid.SizeChanged += (s, e) => PositionIndicatorImmediate(_activeTabIndex);
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ApplyAccentTheme();
            AccentThemeService.Instance.ApplyMobileStatusBar();
            SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility = AppViewBackButtonVisibility.Collapsed;

            RefreshAddedFolders();
            RefreshSavedNetworkLocations();
            await LoadStorageSummariesAsync();
        }

        private async void OnSystemThemeChanged(object sender, EventArgs e)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                ApplyAccentTheme();
                AccentThemeService.Instance.ApplyMobileStatusBar();
            });
        }

        private void ApplyAccentTheme()
        {
            var theme = AccentThemeService.Instance;
            HeroHeaderGrid.Background = theme.AccentBrush;
            HeroWaveMerge.ApplyThemeColors();

            // Subtle high-contrast active indicator & tab label derived from accent color
            MainTabIndicator.Fill = theme.TabActiveBrush;

            UpdateTabVisuals(_activeTabIndex, animate: false);
            UpdateHeroDots();
        }

        private async Task LoadStorageSummariesAsync()
        {
            var removableRoots = await StorageService.GetRemovableRootsAsync();
            _hasSdCard = removableRoots.Count > 0;

            SdCardTileButton.Visibility = _hasSdCard ? Visibility.Visible : Visibility.Collapsed;
            Grid.SetColumn(AddFolderTileButton, _hasSdCard ? 2 : 1);

            _mainSummary = await StorageService.BuildSummaryAsync(false);
            if (_hasSdCard)
            {
                _sdSummary = await StorageService.BuildSummaryAsync(true);
            }
            else
            {
                _showingSdHero = false;
            }

            DisplayHeroSummary(_showingSdHero && _sdSummary != null ? _sdSummary : _mainSummary);
            UpdateHeroDots();

            // Update the Start Menu live tile (and any pinned Main storage / SD card secondary tiles)
            LiveTileService.UpdatePrimaryTile(_mainSummary, _sdSummary);
            if (_mainSummary != null && _mainSummary.TotalBytes > 0)
            {
                LiveTileService.UpdateSecondaryTileIfPinned(
                    LiveTileService.TileIdMainStorage,
                    "Main storage",
                    string.Format("{0}% used", _mainSummary.UsedPercentage),
                    _mainSummary.FreeText,
                    _mainSummary.UsedAndTotalText);
            }
            if (_sdSummary != null && _sdSummary.TotalBytes > 0)
            {
                LiveTileService.UpdateSecondaryTileIfPinned(
                    LiveTileService.TileIdSdCard,
                    "SD card",
                    string.Format("{0}% used", _sdSummary.UsedPercentage),
                    _sdSummary.FreeText,
                    _sdSummary.UsedAndTotalText);
            }
        }

        private void DisplayHeroSummary(StorageSummary summary)
        {
            if (summary == null) return;
            HeroRing.Percentage = summary.UsedPercentage;
            HeroRing.Title = summary.Label;
            HeroRing.Subtitle = summary.UsedAndTotalText;

            HeroImagesSize.Text = summary.ImagesText;
            HeroAudioSize.Text = summary.AudioText;
            HeroVideosSize.Text = summary.VideosText;
        }

        private void UpdateHeroDots()
        {
            var activeDotBrush = new SolidColorBrush(AccentThemeService.Blend(AccentThemeService.Instance.AccentColor, Color.FromArgb(255, 68, 98, 245), 0.55));
            var inactiveDotBrush = new SolidColorBrush(Color.FromArgb(128, 255, 255, 255));

            DotMain.Fill = !_showingSdHero ? activeDotBrush : inactiveDotBrush;
            DotSd.Fill = _showingSdHero ? activeDotBrush : inactiveDotBrush;
        }

        private void PositionIndicatorImmediate(int index)
        {
            double tabWidth = MainTabBarGrid.ActualWidth / 3.0;
            if (tabWidth > 0)
            {
                MainTabIndicatorTransform.X = index * tabWidth;
            }
        }

        private void UpdateTabVisuals(int index, bool animate = true)
        {
            int previousIndex = _activeTabIndex;
            _activeTabIndex = index;

            var activeText = AccentThemeService.Instance.TabActiveBrush;
            var inactiveText = new SolidColorBrush(AccentThemeService.TextSecondaryColor);

            TabLocalText.Foreground = index == 0 ? activeText : inactiveText;
            TabLibraryText.Foreground = index == 1 ? activeText : inactiveText;
            TabNetworkText.Foreground = index == 2 ? activeText : inactiveText;

            // Animate the bottom underline sliding smoothly across tabs
            double tabWidth = MainTabBarGrid.ActualWidth / 3.0;
            if (animate && tabWidth > 0 && previousIndex != index)
            {
                var sb = new Storyboard();
                var slideBar = new DoubleAnimation
                {
                    To = index * tabWidth,
                    Duration = TimeSpan.FromMilliseconds(220),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Storyboard.SetTarget(slideBar, MainTabIndicatorTransform);
                Storyboard.SetTargetProperty(slideBar, "X");
                sb.Children.Add(slideBar);
                sb.Begin();
            }
            else if (tabWidth > 0)
            {
                MainTabIndicatorTransform.X = index * tabWidth;
            }

            UIElement targetPanel = index == 0 ? (UIElement)LocalTabPanel : (index == 1 ? (UIElement)LibraryTabPanel : NetworkTabPanel);
            TranslateTransform targetTransform = index == 0 ? LocalTabTransform : (index == 1 ? LibraryTabTransform : NetworkTabTransform);

            LocalTabPanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            LibraryTabPanel.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            NetworkTabPanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

            if (animate && previousIndex != index)
            {
                double startX = index > previousIndex ? 72.0 : -72.0;
                targetTransform.X = startX;
                targetPanel.Opacity = 0.0;

                var contentSb = new Storyboard();
                var slidePanel = new DoubleAnimation
                {
                    From = startX,
                    To = 0.0,
                    Duration = TimeSpan.FromMilliseconds(240),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Storyboard.SetTarget(slidePanel, targetTransform);
                Storyboard.SetTargetProperty(slidePanel, "X");

                var fadePanel = new DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(200),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Storyboard.SetTarget(fadePanel, targetPanel);
                Storyboard.SetTargetProperty(fadePanel, "Opacity");

                contentSb.Children.Add(slidePanel);
                contentSb.Children.Add(fadePanel);
                contentSb.Begin();
            }
            else
            {
                targetTransform.X = 0.0;
                targetPanel.Opacity = 1.0;
            }
        }

        private void RefreshSavedNetworkLocations()
        {
            SavedLocationsPanel.Children.Clear();
            var locations = NetworkLocationService.LoadLocations();
            foreach (var loc in locations)
            {
                var card = new Border
                {
                    Background = new SolidColorBrush(AccentThemeService.SurfaceElevatedColor),
                    BorderBrush = new SolidColorBrush(AccentThemeService.SurfaceDividerColor),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(0),
                    Padding = new Thickness(12, 10, 8, 10),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var iconCircle = new Border
                {
                    Width = 38,
                    Height = 38,
                    CornerRadius = new CornerRadius(19),
                    Background = AccentThemeService.Instance.AccentBrush,
                    Margin = new Thickness(0, 0, 12, 0),
                    Child = new FontIcon
                    {
                        Glyph = "\uE753",
                        FontSize = 17,
                        Foreground = new SolidColorBrush(Colors.White)
                    }
                };
                Grid.SetColumn(iconCircle, 0);
                grid.Children.Add(iconCircle);

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(loc.Name) ? loc.Host : loc.Name,
                    FontSize = 14.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(AccentThemeService.TextPrimaryColor)
                });
                info.Children.Add(new TextBlock
                {
                    Text = string.Format("{0}://{1}{2}", loc.Protocol.ToLowerInvariant(), loc.Host, string.IsNullOrEmpty(loc.Port) ? "" : ":" + loc.Port),
                    FontSize = 12,
                    Foreground = new SolidColorBrush(AccentThemeService.TextSecondaryColor)
                });
                Grid.SetColumn(info, 1);
                grid.Children.Add(info);

                var deleteBtn = new Button
                {
                    Width = 36,
                    Height = 36,
                    Style = (Style)Application.Current.Resources["FlatButtonStyle"],
                    Content = new FontIcon { Glyph = "\uE74D", FontSize = 15, Foreground = new SolidColorBrush(AccentThemeService.TextSecondaryColor) },
                    Tag = loc.Id
                };
                deleteBtn.Click += (s, args) =>
                {
                    NetworkLocationService.RemoveLocation((string)((Button)s).Tag);
                    RefreshSavedNetworkLocations();
                };
                Grid.SetColumn(deleteBtn, 2);
                grid.Children.Add(deleteBtn);

                card.Child = grid;
                SavedLocationsPanel.Children.Add(card);
            }
        }

        // Hero interactions
        private void OnHeroRingClick(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(StorageAnalyzerPage), new AnalyzerNavigationArgs { InitialTabIndex = 0, IsRemovable = _showingSdHero && _hasSdCard });
        }

        private void OnHeroCleanClick(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(StorageAnalyzerPage), new AnalyzerNavigationArgs { InitialTabIndex = 1, IsRemovable = _showingSdHero && _hasSdCard });
        }

        private void OnHeroDotMainClick(object sender, RoutedEventArgs e)
        {
            _showingSdHero = false;
            DisplayHeroSummary(_mainSummary);
            UpdateHeroDots();
        }

        private async void OnHeroDotSdClick(object sender, RoutedEventArgs e)
        {
            if (!_hasSdCard)
            {
                var dlg = new ContentDialog
                {
                    Title = "No SD card detected",
                    Content = "Insert a removable SD card to view its storage ring here.",
                    PrimaryButtonText = "OK"
                };
                await dlg.ShowAsync();
                return;
            }
            _showingSdHero = true;
            DisplayHeroSummary(_sdSummary);
            UpdateHeroDots();
        }

        // Tabs
        private void OnTabLocalClick(object sender, RoutedEventArgs e) => UpdateTabVisuals(0);
        private void OnTabLibraryClick(object sender, RoutedEventArgs e) => UpdateTabVisuals(1);
        private void OnTabNetworkClick(object sender, RoutedEventArgs e) => UpdateTabVisuals(2);

        // Overflow menu
        private async void OnRefreshClick(object sender, RoutedEventArgs e) => await LoadStorageSummariesAsync();
        private void OnOpenAnalyzeClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(StorageAnalyzerPage), new AnalyzerNavigationArgs { InitialTabIndex = 0, IsRemovable = false });

        private async void OnAboutClick(object sender, RoutedEventArgs e)
        {
            var dlg = new ContentDialog
            {
                Title = "Ultra File Explorer",
                Content = string.Format(
                    "Dark-mode file explorer built for Windows 10 Mobile.\n\nMain storage source:\n{0}\n\nSD card source:\n{1}",
                    StorageService.LastInternalSourceDebug,
                    StorageService.LastSdSourceDebug),
                PrimaryButtonText = "Close"
            };
            await dlg.ShowAsync();
        }

        private async void OnSetMainStorageFolderClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var picker = new FolderPicker
                {
                    SuggestedStartLocation = PickerLocationId.ComputerFolder
                };
                picker.FileTypeFilter.Add("*");
                StorageFolder folder = await picker.PickSingleFolderAsync();
                if (folder != null)
                {
                    string token = StorageApplicationPermissions.FutureAccessList.Add(folder);
                    StorageService.SetMainStorageFolderToken(token);
                    await LoadStorageSummariesAsync();
                }
            }
            catch { }
        }

        private async void OnPinMainStorageClick(object sender, RoutedEventArgs e)
        {
            bool pinned = await LiveTileService.TogglePinSecondaryTileAsync(
                LiveTileService.TileIdMainStorage, "Main storage", "nav=mainstorage", _mainSummary);
            var dlg = new ContentDialog
            {
                Title = pinned ? "Pinned to Start" : "Removed from Start",
                Content = pinned
                    ? "Main storage shortcut with live storage stats is now pinned to your Start menu."
                    : "Main storage tile was unpinned.",
                PrimaryButtonText = "OK"
            };
            await dlg.ShowAsync();
        }

        private async void OnPinDownloadsClick(object sender, RoutedEventArgs e)
        {
            bool pinned = await LiveTileService.TogglePinSecondaryTileAsync(
                LiveTileService.TileIdDownloads, "Downloads", "nav=downloads");
            var dlg = new ContentDialog
            {
                Title = pinned ? "Pinned to Start" : "Removed from Start",
                Content = pinned
                    ? "Downloads shortcut is now pinned to your Start menu."
                    : "Downloads tile was unpinned.",
                PrimaryButtonText = "OK"
            };
            await dlg.ShowAsync();
        }

        private void OnMainStorageTileHold(object sender, RoutedEventArgs e)
        {
            var flyout = new MenuFlyout();
            var pinItem = new MenuFlyoutItem { Text = "Pin to Start" };
            pinItem.Click += OnPinMainStorageClick;
            var setItem = new MenuFlyoutItem { Text = "Set Main storage folder..." };
            setItem.Click += OnSetMainStorageFolderClick;
            flyout.Items.Add(pinItem);
            flyout.Items.Add(setItem);
            flyout.ShowAt(sender as FrameworkElement);
        }

        private void OnDownloadsTileHold(object sender, RoutedEventArgs e)
        {
            var flyout = new MenuFlyout();
            var pinItem = new MenuFlyoutItem { Text = "Pin to Start" };
            pinItem.Click += OnPinDownloadsClick;
            flyout.Items.Add(pinItem);
            flyout.ShowAt(sender as FrameworkElement);
        }

        // LOCAL tiles
        private void OnMainStorageTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(StorageAnalyzerPage), new AnalyzerNavigationArgs { InitialTabIndex = 0, IsRemovable = false });

        private void OnDownloadsTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Downloads, Title = "Downloads" });

        private async void OnAppsTileClick(object sender, RoutedEventArgs e)
        {
            try
            {
                await Launcher.LaunchUriAsync(new Uri("ms-settings:storagesense"));
            }
            catch
            {
                var dlg = new ContentDialog
                {
                    Title = "Apps & storage",
                    Content = "Open Settings > System > Storage on your Windows Phone to inspect or manage installed apps.",
                    PrimaryButtonText = "OK"
                };
                await dlg.ShowAsync();
            }
        }

        private void OnRecycleBinTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.RecycleBin, Title = "Recycle Bin" });

        private async void OnSdCardTileClick(object sender, RoutedEventArgs e)
        {
            var cards = await StorageService.GetRemovableRootsAsync();
            if (cards.Count > 0)
            {
                Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs
                {
                    Kind = BrowserTargetKind.RemovableStorage,
                    Title = string.IsNullOrWhiteSpace(cards[0].DisplayName) ? "SD card" : cards[0].DisplayName,
                    Folder = cards[0]
                });
            }
        }

        private void RefreshAddedFolders()
        {
            AddedFoldersGrid.Children.Clear();
            AddedFoldersGrid.RowDefinitions.Clear();

            var folders = StorageService.LoadAddedFolders();
            if (folders.Count == 0) return;

            int rowCount = (folders.Count + 2) / 3;
            for (int r = 0; r < rowCount; r++)
            {
                AddedFoldersGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            for (int i = 0; i < folders.Count; i++)
            {
                var item = folders[i];
                var btn = new Button
                {
                    Style = (Style)Application.Current.Resources["FlatButtonStyle"],
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 6, 0, 22),
                    Tag = item
                };

                var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                stack.Children.Add(new Border
                {
                    Width = 64,
                    Height = 64,
                    CornerRadius = new CornerRadius(32),
                    Background = AccentThemeService.Instance.AccentBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new FontIcon
                    {
                        Glyph = "\uE8B7",
                        FontSize = 27,
                        Foreground = new SolidColorBrush(Colors.White)
                    }
                });
                stack.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(item.Name) ? "Folder" : item.Name,
                    FontSize = 13.5,
                    Foreground = new SolidColorBrush(AccentThemeService.TextPrimaryColor),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(4, 9, 4, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                btn.Content = stack;
                btn.Click += OnSavedFolderTileClick;
                btn.RightTapped += OnSavedFolderTileHold;
                btn.Holding += OnSavedFolderTileHold;

                Grid.SetRow(btn, i / 3);
                Grid.SetColumn(btn, i % 3);
                AddedFoldersGrid.Children.Add(btn);
            }
        }

        private async void OnSavedFolderTileClick(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.Tag as SavedFolderItem;
            if (item == null) return;

            var folder = await StorageService.GetFolderByTokenAsync(item.Token);
            if (folder != null)
            {
                Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs
                {
                    Kind = BrowserTargetKind.CustomFolder,
                    Title = string.IsNullOrWhiteSpace(item.Name) ? folder.Name : item.Name,
                    Folder = folder,
                    FutureAccessToken = item.Token
                });
            }
            else
            {
                var dlg = new ContentDialog
                {
                    Title = "Folder unavailable",
                    Content = "This folder could not be accessed. You can remove it and add it again.",
                    PrimaryButtonText = "Remove",
                    SecondaryButtonText = "Close"
                };
                if (await dlg.ShowAsync() == ContentDialogResult.Primary)
                {
                    StorageService.RemoveSavedFolder(item.Id);
                    RefreshAddedFolders();
                }
            }
        }

        private void OnSavedFolderTileHold(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.Tag as SavedFolderItem;
            if (item == null) return;

            var flyout = new MenuFlyout();
            var pinItem = new MenuFlyoutItem { Text = "Pin / Unpin on Start" };
            pinItem.Click += async (s, args) =>
            {
                string tileId = "CxTile_" + item.Id;
                await LiveTileService.TogglePinSecondaryTileAsync(tileId, item.Name, "nav=folder|" + item.Token);
            };

            var removeItem = new MenuFlyoutItem { Text = "Remove from app" };
            removeItem.Click += (s, args) =>
            {
                StorageService.RemoveSavedFolder(item.Id);
                RefreshAddedFolders();
            };

            flyout.Items.Add(pinItem);
            flyout.Items.Add(removeItem);
            flyout.ShowAt(sender as FrameworkElement);
        }

        private async void OnPickFolderClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var picker = new FolderPicker
                {
                    SuggestedStartLocation = PickerLocationId.ComputerFolder
                };
                picker.FileTypeFilter.Add("*");
                StorageFolder folder = await picker.PickSingleFolderAsync();
                if (folder != null)
                {
                    string token = StorageApplicationPermissions.FutureAccessList.Add(folder);
                    SavedFolderItem saved = StorageService.AddSavedFolder(folder, token);
                    RefreshAddedFolders();

                    var dlg = new ContentDialog
                    {
                        Title = saved.Name,
                        Content = "Folder added to the LOCAL menu. Hold its tile anytime to pin or remove it.",
                        PrimaryButtonText = "Pin to Start",
                        SecondaryButtonText = "Open folder",
                        CloseButtonText = "Done"
                    };

                    var result = await dlg.ShowAsync();
                    if (result == ContentDialogResult.Primary)
                    {
                        string tileId = "CxTile_" + saved.Id;
                        await LiveTileService.TogglePinSecondaryTileAsync(tileId, saved.Name, "nav=folder|" + saved.Token);
                    }
                    else if (result == ContentDialogResult.Secondary)
                    {
                        Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs
                        {
                            Kind = BrowserTargetKind.CustomFolder,
                            Title = saved.Name,
                            Folder = folder,
                            FutureAccessToken = saved.Token
                        });
                    }
                }
            }
            catch
            {
                // Cancelled or unavailable
            }
        }

        // LIBRARY tiles
        private void OnImagesTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Images, Title = "Images" });

        private void OnAudioTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Audio, Title = "Audio" });

        private void OnVideosTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Videos, Title = "Videos" });

        private void OnDocumentsTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Documents, Title = "Documents" });

        private void OnNewFilesTileClick(object sender, RoutedEventArgs e) =>
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.NewFiles, Title = "New files" });

        // NETWORK tiles
        private async void OnAccessFromClick(object sender, RoutedEventArgs e)
        {
            string ip = NetworkLocationService.GetLocalIpAddress();
            var dlg = new ContentDialog
            {
                Title = "Access from PC",
                Content = string.Format("Device Wi-Fi IP:\n{0}\n\nKeep your phone and PC on the same Wi-Fi network to transfer files over FTP or Windows Device Portal.", ip),
                PrimaryButtonText = "OK"
            };
            await dlg.ShowAsync();
        }

        private async void OnNewLocationClick(object sender, RoutedEventArgs e)
        {
            var panel = new StackPanel { Width = 280 };
            var protocolBox = new ComboBox { Header = "Protocol", HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 8) };
            protocolBox.Items.Add("SMB");
            protocolBox.Items.Add("FTP");
            protocolBox.Items.Add("SFTP");
            protocolBox.Items.Add("WebDAV");
            protocolBox.SelectedIndex = 0;

            var nameBox = new TextBox { Header = "Display name", PlaceholderText = "Home NAS", Margin = new Thickness(0, 0, 0, 8) };
            var hostBox = new TextBox { Header = "Host / IP address", PlaceholderText = "192.168.1.10", Margin = new Thickness(0, 0, 0, 8) };
            var portBox = new TextBox { Header = "Port (optional)", PlaceholderText = "445 or 21", Margin = new Thickness(0, 0, 0, 8) };
            var userBox = new TextBox { Header = "Username (optional)", PlaceholderText = "Anonymous" };

            panel.Children.Add(protocolBox);
            panel.Children.Add(nameBox);
            panel.Children.Add(hostBox);
            panel.Children.Add(portBox);
            panel.Children.Add(userBox);

            var dlg = new ContentDialog
            {
                Title = "New network location",
                Content = panel,
                PrimaryButtonText = "Save",
                SecondaryButtonText = "Cancel"
            };

            var res = await dlg.ShowAsync();
            if (res == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(hostBox.Text))
            {
                NetworkLocationService.SaveLocation(new NetworkLocation
                {
                    Protocol = protocolBox.SelectedItem as string ?? "SMB",
                    Name = string.IsNullOrWhiteSpace(nameBox.Text) ? hostBox.Text.Trim() : nameBox.Text.Trim(),
                    Host = hostBox.Text.Trim(),
                    Port = portBox.Text.Trim(),
                    Username = userBox.Text.Trim(),
                    RemotePath = "/"
                });
                RefreshSavedNetworkLocations();
            }
        }
    }
}

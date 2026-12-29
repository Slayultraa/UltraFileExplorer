using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CxFileExplorerUWP.Models;
using CxFileExplorerUWP.Services;
using Windows.Storage;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Navigation;

namespace CxFileExplorerUWP.Views
{
    public sealed partial class StorageAnalyzerPage : Page
    {
        private StorageSummary _summary;
        private bool _isRemovable;
        private int _activeTab;

        public StorageAnalyzerPage()
        {
            InitializeComponent();
            SizeChanged += (s, e) => UpdateProgressBarWidth();
            AnalyzerTabBarGrid.SizeChanged += (s, e) => PositionIndicatorImmediate(_activeTab);
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            AccentThemeService.Instance.ApplyDarkStatusBar();
            SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility = AppViewBackButtonVisibility.Visible;

            if (e.Parameter is AnalyzerNavigationArgs args)
            {
                _isRemovable = args.IsRemovable;
                _activeTab = args.InitialTabIndex;
            }

            ApplyAccentTheme();
            UpdateTabVisuals(_activeTab, animate: false);
            await RefreshAsync();
        }

        private void ApplyAccentTheme()
        {
            var accentText = AccentThemeService.Instance.TabActiveBrush;
            var accentBar = AccentThemeService.Instance.AccentBrush;

            AnalyzerTabIndicator.Fill = accentBar;
            UsageProgressBarFill.Background = accentBar;

            CardFreeSpaceText.Foreground = accentText;
            LargeFilesTotalText.Foreground = accentText;
            CacheSizeText.Foreground = accentText;
            DupDownloadsSizeText.Foreground = accentText;
            DupFilesSizeText.Foreground = accentText;
            ClearCacheLabel.Foreground = accentText;
            ClearDupDlLabel.Foreground = accentText;
        }

        private void PositionIndicatorImmediate(int tab)
        {
            double tabWidth = AnalyzerTabBarGrid.ActualWidth / 2.0;
            if (tabWidth > 0)
            {
                AnalyzerTabIndicatorTransform.X = tab * tabWidth;
            }
        }

        private void UpdateTabVisuals(int tab, bool animate = true)
        {
            int prevTab = _activeTab;
            _activeTab = tab;
            var activeText = AccentThemeService.Instance.TabActiveBrush;
            var inactiveText = new SolidColorBrush(AccentThemeService.TextSecondaryColor);

            TabAnalyzeText.Foreground = tab == 0 ? activeText : inactiveText;
            TabCleanText.Foreground = tab == 1 ? activeText : inactiveText;

            double tabWidth = AnalyzerTabBarGrid.ActualWidth / 2.0;
            if (animate && tabWidth > 0 && prevTab != tab)
            {
                var sb = new Storyboard();
                var slideBar = new DoubleAnimation
                {
                    To = tab * tabWidth,
                    Duration = TimeSpan.FromMilliseconds(220),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Storyboard.SetTarget(slideBar, AnalyzerTabIndicatorTransform);
                Storyboard.SetTargetProperty(slideBar, "X");
                sb.Children.Add(slideBar);
                sb.Begin();
            }
            else if (tabWidth > 0)
            {
                AnalyzerTabIndicatorTransform.X = tab * tabWidth;
            }

            UIElement targetPanel = tab == 0 ? (UIElement)AnalyzePanel : CleanPanel;
            TranslateTransform targetTransform = tab == 0 ? AnalyzePanelTransform : CleanPanelTransform;

            AnalyzePanel.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
            CleanPanel.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;

            if (animate && prevTab != tab)
            {
                double startX = tab > prevTab ? 72.0 : -72.0;
                targetTransform.X = startX;
                targetPanel.Opacity = 0.0;

                var contentSb = new Storyboard();
                var slide = new DoubleAnimation
                {
                    From = startX,
                    To = 0.0,
                    Duration = TimeSpan.FromMilliseconds(240),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Storyboard.SetTarget(slide, targetTransform);
                Storyboard.SetTargetProperty(slide, "X");

                var fade = new DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(200),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                Storyboard.SetTarget(fade, targetPanel);
                Storyboard.SetTargetProperty(fade, "Opacity");

                contentSb.Children.Add(slide);
                contentSb.Children.Add(fade);
                contentSb.Begin();
            }
            else
            {
                targetTransform.X = 0.0;
                targetPanel.Opacity = 1.0;
            }
        }

        private async Task RefreshAsync()
        {
            _summary = await StorageService.BuildSummaryAsync(_isRemovable);

            PageTitleText.Text = _summary.Label;
            CardStorageLabel.Text = _summary.Label;
            CardFreeSpaceText.Text = _summary.FreeText;
            CardPercentText.Text = _summary.UsedPercentage + "%";

            CatImagesText.Text = _summary.ImagesText;
            CatAudioText.Text = _summary.AudioText;
            CatVideosText.Text = _summary.VideosText;
            CatDocumentsText.Text = _summary.DocumentsText;
            CatArchivesText.Text = _summary.ArchivesText;
            CatOthersText.Text = _summary.OthersText;

            LargeFilesTotalText.Text = _summary.LargeFilesTotalText;
            CacheSizeText.Text = _summary.CacheText;
            DupDownloadsSizeText.Text = _summary.DuplicateDownloadsText;
            DupFilesSizeText.Text = _summary.DuplicateFilesText;

            PopulateFileRows(LargeFilesListPanel, _summary.LargeFiles.Take(4).ToList(), "No files larger than 10 MB found.");
            PopulateFileRows(DupDownloadsListPanel, _summary.DuplicateDownloads.Take(4).ToList(), "No duplicate downloads detected.");
            PopulateFileRows(DupFilesListPanel, _summary.DuplicateFiles.Take(4).ToList(), "No duplicate files detected.");

            UpdateProgressBarWidth();
        }

        private void UpdateProgressBarWidth()
        {
            if (_summary == null) return;
            var parent = UsageProgressBarFill.Parent as FrameworkElement;
            if (parent == null || parent.ActualWidth <= 0) return;
            UsageProgressBarFill.Width = parent.ActualWidth * (_summary.UsedPercentage / 100.0);
        }

        private void PopulateFileRows(StackPanel panel, List<FileEntry> files, string emptyMessage)
        {
            panel.Children.Clear();
            if (files == null || files.Count == 0)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = emptyMessage,
                    FontSize = 13.5,
                    Foreground = new SolidColorBrush(AccentThemeService.TextSecondaryColor),
                    Margin = new Thickness(0, 2, 0, 6)
                });
                return;
            }

            var accentText = AccentThemeService.Instance.TabActiveBrush;
            foreach (var f in files)
            {
                var row = new Grid { Margin = new Thickness(0, 6, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var badge = new Border
                {
                    Width = 34,
                    Height = 34,
                    CornerRadius = new CornerRadius(0),
                    Background = f.IconBackground,
                    Margin = new Thickness(0, 0, 12, 0),
                    Child = new FontIcon
                    {
                        Glyph = f.Glyph,
                        FontSize = 16,
                        Foreground = new SolidColorBrush(Colors.White)
                    }
                };
                Grid.SetColumn(badge, 0);
                row.Children.Add(badge);

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock
                {
                    Text = f.Name,
                    FontSize = 14.5,
                    Foreground = new SolidColorBrush(AccentThemeService.TextPrimaryColor),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                info.Children.Add(new TextBlock
                {
                    Text = f.DisplayPath,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(AccentThemeService.TextSecondaryColor),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                Grid.SetColumn(info, 1);
                row.Children.Add(info);

                var sizeText = new TextBlock
                {
                    Text = f.SizeText,
                    FontSize = 13.5,
                    Foreground = accentText,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0)
                };
                Grid.SetColumn(sizeText, 2);
                row.Children.Add(sizeText);

                panel.Children.Add(row);
            }
        }

        private void OnBackClick(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private async void OnPinTileClick(object sender, RoutedEventArgs e)
        {
            string tileId = _isRemovable ? LiveTileService.TileIdSdCard : LiveTileService.TileIdMainStorage;
            string label = _summary != null ? _summary.Label : (_isRemovable ? "SD card" : "Main storage");
            string navArg = _isRemovable ? "nav=sdcard" : "nav=mainstorage";
            bool pinned = await LiveTileService.TogglePinSecondaryTileAsync(tileId, label, navArg, _summary);
            var dlg = new ContentDialog
            {
                Title = pinned ? "Pinned to Start" : "Removed from Start",
                Content = pinned
                    ? string.Format("{0} live tile is now pinned to your Start menu.", label)
                    : string.Format("{0} tile was unpinned.", label),
                PrimaryButtonText = "OK"
            };
            await dlg.ShowAsync();
        }

        private async void OnRefreshClick(object sender, RoutedEventArgs e) => await RefreshAsync();
        private void OnAnalyzeTabClick(object sender, RoutedEventArgs e) => UpdateTabVisuals(0);
        private void OnCleanTabClick(object sender, RoutedEventArgs e) => UpdateTabVisuals(1);

        private void OnBrowseRootClick(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs
            {
                Kind = _isRemovable ? BrowserTargetKind.RemovableStorage : BrowserTargetKind.NewFiles,
                Title = _isRemovable ? (_summary != null ? _summary.Label : "SD card") : "Files"
            });
        }

        private void OnOpenDownloadsClick(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs
            {
                Kind = BrowserTargetKind.Downloads,
                Title = "Downloads"
            });
        }

        private async void OnOpenStorageSettingsClick(object sender, RoutedEventArgs e)
        {
            try
            {
                await Launcher.LaunchUriAsync(new Uri("ms-settings:storagesense"));
            }
            catch { }
        }

        private async void OnClearCacheClick(object sender, RoutedEventArgs e)
        {
            ulong freed = await StorageService.ClearCacheAsync();
            await RefreshAsync();
            var dlg = new ContentDialog
            {
                Title = "Cache cleared",
                Content = string.Format("Freed {0} of temporary cache files.", StorageService.FormatBytes(freed)),
                PrimaryButtonText = "OK"
            };
            await dlg.ShowAsync();
        }

        private async void OnClearDupDownloadsClick(object sender, RoutedEventArgs e)
        {
            if (_summary == null || _summary.DuplicateDownloads.Count == 0)
            {
                var emptyDlg = new ContentDialog
                {
                    Title = "Duplicate downloads",
                    Content = "No duplicate downloads found to remove.",
                    PrimaryButtonText = "OK"
                };
                await emptyDlg.ShowAsync();
                return;
            }

            int removed = 0;
            foreach (var f in _summary.DuplicateDownloads)
            {
                if (await StorageService.MoveToRecycleBinAsync(f.StorageItem))
                    removed++;
            }
            await RefreshAsync();

            var dlg = new ContentDialog
            {
                Title = "Duplicate downloads moved",
                Content = string.Format("Moved {0} duplicate file(s) to the Recycle Bin.", removed),
                PrimaryButtonText = "OK"
            };
            await dlg.ShowAsync();
        }
    }
}

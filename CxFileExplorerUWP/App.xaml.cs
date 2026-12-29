using System;
using CxFileExplorerUWP.Models;
using CxFileExplorerUWP.Services;
using CxFileExplorerUWP.Views;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation.Metadata;
using Windows.Phone.UI.Input;
using Windows.Storage.AccessCache;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace CxFileExplorerUWP
{
    sealed partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            Suspending += OnSuspending;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            AccentThemeService.Instance.Refresh();
            AccentThemeService.Instance.ApplyMobileStatusBar();

            Frame rootFrame = Window.Current.Content as Frame;
            if (rootFrame == null)
            {
                rootFrame = new Frame();
                rootFrame.NavigationFailed += OnNavigationFailed;
                Window.Current.Content = rootFrame;

                // System / desktop back button
                SystemNavigationManager.GetForCurrentView().BackRequested += OnBackRequested;

                // Windows 10 Mobile hardware Back button
                if (ApiInformation.IsTypePresent("Windows.Phone.UI.Input.HardwareButtons"))
                {
                    HardwareButtons.BackPressed += OnHardwareBackPressed;
                }
            }

            if (e.PrelaunchActivated == false)
            {
                if (!string.IsNullOrEmpty(e.Arguments) && e.Arguments.StartsWith("nav="))
                {
                    NavigateFromTileArguments(rootFrame, e.Arguments);
                }
                else if (rootFrame.Content == null)
                {
                    rootFrame.Navigate(typeof(MainPage), e.Arguments);
                }
                Window.Current.Activate();
            }
        }

        private async void NavigateFromTileArguments(Frame rootFrame, string args)
        {
            if (rootFrame.Content == null)
            {
                rootFrame.Navigate(typeof(MainPage));
            }

            if (args == "nav=mainstorage")
            {
                rootFrame.Navigate(typeof(StorageAnalyzerPage), new AnalyzerNavigationArgs { InitialTabIndex = 0, IsRemovable = false });
            }
            else if (args == "nav=downloads")
            {
                rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Downloads, Title = "Downloads" });
            }
            else if (args == "nav=sdcard")
            {
                rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.RemovableStorage, Title = "SD card" });
            }
            else if (args == "nav=images")
            {
                rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Images, Title = "Images" });
            }
            else if (args == "nav=audio")
            {
                rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Audio, Title = "Audio" });
            }
            else if (args == "nav=videos")
            {
                rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Videos, Title = "Videos" });
            }
            else if (args == "nav=documents")
            {
                rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.Documents, Title = "Documents" });
            }
            else if (args == "nav=recyclebin")
            {
                rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs { Kind = BrowserTargetKind.RecycleBin, Title = "Recycle Bin" });
            }
            else if (args.StartsWith("nav=folder|"))
            {
                string token = args.Substring("nav=folder|".Length);
                try
                {
                    var folder = await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(token);
                    if (folder != null)
                    {
                        rootFrame.Navigate(typeof(FileBrowserPage), new BrowserNavigationArgs
                        {
                            Kind = BrowserTargetKind.CustomFolder,
                            Title = folder.Name,
                            Folder = folder,
                            FutureAccessToken = token
                        });
                    }
                }
                catch { }
            }
        }

        private void OnBackRequested(object sender, BackRequestedEventArgs e)
        {
            var rootFrame = Window.Current.Content as Frame;
            if (rootFrame != null && rootFrame.CanGoBack)
            {
                e.Handled = true;
                rootFrame.GoBack();
            }
        }

        private void OnHardwareBackPressed(object sender, BackPressedEventArgs e)
        {
            var rootFrame = Window.Current.Content as Frame;
            if (rootFrame != null && rootFrame.CanGoBack)
            {
                e.Handled = true;
                rootFrame.GoBack();
            }
        }

        private void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            throw new Exception("Failed to load Page " + e.SourcePageType.FullName);
        }

        private void OnSuspending(object sender, SuspendingEventArgs e)
        {
            var deferral = e.SuspendingOperation.GetDeferral();
            deferral.Complete();
        }
    }
}

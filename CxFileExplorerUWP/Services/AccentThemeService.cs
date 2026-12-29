using System;
using Windows.Foundation.Metadata;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml.Media;

namespace CxFileExplorerUWP.Services
{
    /// <summary>
    /// Computes cohesive dark-mode colors and wave-merge tints dynamically from the
    /// user's Windows 10 Mobile accent color (SystemAccentColor).
    /// </summary>
    public sealed class AccentThemeService
    {
        private static AccentThemeService _instance;
        public static AccentThemeService Instance => _instance ?? (_instance = new AccentThemeService());

        private readonly UISettings _uiSettings;

        public event EventHandler ThemeChanged;

        public Color AccentColor { get; private set; }
        public Color AccentLightColor { get; private set; }
        public Color AccentDarkColor { get; private set; }
        public Color AccentWhiteBlendSoft { get; private set; }
        public Color AccentWhiteBlendMid { get; private set; }
        public Color TabActiveColor { get; private set; }

        public SolidColorBrush AccentBrush { get; private set; }
        public SolidColorBrush AccentLightBrush { get; private set; }
        public SolidColorBrush AccentDarkBrush { get; private set; }
        public SolidColorBrush TabActiveBrush { get; private set; }

        // Deeper AMOLED blacks matching Windows Phone Metro dark aesthetic
        public static readonly Color SurfaceBackgroundColor = Color.FromArgb(255, 0, 0, 0);      // #000000
        public static readonly Color SurfaceElevatedColor = Color.FromArgb(255, 10, 10, 10);       // #0A0A0A
        public static readonly Color SurfaceDividerColor = Color.FromArgb(255, 31, 31, 31);        // #1F1F1F
        public static readonly Color TextPrimaryColor = Color.FromArgb(255, 244, 244, 244);
        public static readonly Color TextSecondaryColor = Color.FromArgb(255, 168, 168, 168);

        private AccentThemeService()
        {
            _uiSettings = new UISettings();
            _uiSettings.ColorValuesChanged += OnColorValuesChanged;
            Refresh();
        }

        private void OnColorValuesChanged(UISettings sender, object args)
        {
            Refresh();
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Refresh()
        {
            Color accent;
            try
            {
                accent = _uiSettings.GetColorValue(UIColorType.Accent);
            }
            catch
            {
                // Fallback cyan inspired by Cx File Explorer
                accent = Color.FromArgb(255, 38, 179, 217);
            }

            AccentColor = accent;
            AccentLightColor = Blend(accent, Colors.White, 0.25);
            AccentDarkColor = Blend(accent, Colors.Black, 0.20);

            // Recreates the signature cyan+white soft translucent wave merge
            AccentWhiteBlendSoft = Color.FromArgb(72, 255, 255, 255);
            Color midTint = Blend(accent, Colors.White, 0.72);
            AccentWhiteBlendMid = Color.FromArgb(128, midTint.R, midTint.G, midTint.B);

            // High-contrast readable accent for active tab text on dark background
            TabActiveColor = Blend(accent, Colors.White, 0.30);

            AccentBrush = new SolidColorBrush(AccentColor);
            AccentLightBrush = new SolidColorBrush(AccentLightColor);
            AccentDarkBrush = new SolidColorBrush(AccentDarkColor);
            TabActiveBrush = new SolidColorBrush(TabActiveColor);
        }

        public void ApplyMobileStatusBar()
        {
            try
            {
                if (ApiInformation.IsTypePresent("Windows.UI.ViewManagement.StatusBar"))
                {
                    var statusBar = StatusBar.GetForCurrentView();
                    statusBar.BackgroundOpacity = 1.0;
                    statusBar.BackgroundColor = AccentColor;
                    statusBar.ForegroundColor = Colors.White;
                }
            }
            catch
            {
                // Ignore if running on non-mobile SKU
            }
        }

        public void ApplyDarkStatusBar()
        {
            try
            {
                if (ApiInformation.IsTypePresent("Windows.UI.ViewManagement.StatusBar"))
                {
                    var statusBar = StatusBar.GetForCurrentView();
                    statusBar.BackgroundOpacity = 1.0;
                    statusBar.BackgroundColor = SurfaceElevatedColor;
                    statusBar.ForegroundColor = Colors.White;
                }
            }
            catch
            {
                // Ignore if running on non-mobile SKU
            }
        }

        public static Color Blend(Color a, Color b, double amountOfB)
        {
            double t = Math.Max(0.0, Math.Min(1.0, amountOfB));
            byte r = (byte)Math.Round(a.R + (b.R - a.R) * t);
            byte g = (byte)Math.Round(a.G + (b.G - a.G) * t);
            byte bl = (byte)Math.Round(a.B + (b.B - a.B) * t);
            return Color.FromArgb(255, r, g, bl);
        }
    }
}

using CxFileExplorerUWP.Services;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace CxFileExplorerUWP.Controls
{
    public sealed partial class WaveMergeControl : UserControl
    {
        public WaveMergeControl()
        {
            InitializeComponent();
            ApplyThemeColors();
            Loaded += (s, e) => ApplyThemeColors();
        }

        public void ApplyThemeColors()
        {
            var theme = AccentThemeService.Instance;
            Color accent = theme.AccentColor;

            // Back wave: cool bright white-to-accent mist
            Color backColor = AccentThemeService.Blend(accent, Colors.White, 0.78);
            WaveBackPath.Fill = new SolidColorBrush(Color.FromArgb(105, backColor.R, backColor.G, backColor.B));

            // Middle wave: stronger white-accent crossover merge
            Color midColor = AccentThemeService.Blend(accent, Colors.White, 0.56);
            WaveMidPath.Fill = new SolidColorBrush(Color.FromArgb(135, midColor.R, midColor.G, midColor.B));

            // Subtle white rim right along the upper edge of the dark swoop
            WaveShimmerPath.Fill = new SolidColorBrush(Color.FromArgb(85, 255, 255, 255));

            // Solid front wave matching the dark-mode surface underneath
            WaveFrontPath.Fill = new SolidColorBrush(AccentThemeService.SurfaceBackgroundColor);
        }
    }
}

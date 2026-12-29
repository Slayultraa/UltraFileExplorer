using System;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace CxFileExplorerUWP.Controls
{
    public sealed partial class StorageRingControl : UserControl
    {
        public static readonly DependencyProperty PercentageProperty =
            DependencyProperty.Register(nameof(Percentage), typeof(double), typeof(StorageRingControl),
                new PropertyMetadata(0.0, OnVisualChanged));

        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(StorageRingControl),
                new PropertyMetadata("Main storage", OnVisualChanged));

        public static readonly DependencyProperty SubtitleProperty =
            DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(StorageRingControl),
                new PropertyMetadata("—", OnVisualChanged));

        public double Percentage
        {
            get => (double)GetValue(PercentageProperty);
            set => SetValue(PercentageProperty, value);
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public string Subtitle
        {
            get => (string)GetValue(SubtitleProperty);
            set => SetValue(SubtitleProperty, value);
        }

        public StorageRingControl()
        {
            InitializeComponent();
            Loaded += (s, e) => UpdateVisuals();
        }

        private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((StorageRingControl)d).UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            double pct = Math.Max(0.0, Math.Min(100.0, Percentage));
            PercentNumberText.Text = Math.Round(pct).ToString("0");
            TitleText.Text = string.IsNullOrEmpty(Title) ? "Main storage" : Title;
            SubtitleText.Text = string.IsNullOrEmpty(Subtitle) ? "—" : Subtitle;

            const double radius = 75.0; // (156 - 6) / 2
            const double cx = 78.0;
            const double cy = 78.0;

            if (pct <= 0.1)
            {
                ProgressArcPath.Data = null;
                return;
            }

            if (pct >= 99.9)
            {
                pct = 99.9;
            }

            double angleRad = (pct / 100.0) * 2.0 * Math.PI - (Math.PI / 2.0);
            double startX = cx;
            double startY = cy - radius;
            double endX = cx + radius * Math.Cos(angleRad);
            double endY = cy + radius * Math.Sin(angleRad);

            bool isLargeArc = pct > 50.0;

            var figure = new PathFigure
            {
                StartPoint = new Point(startX, startY),
                IsClosed = false,
                IsFilled = false
            };

            figure.Segments.Add(new ArcSegment
            {
                Point = new Point(endX, endY),
                Size = new Size(radius, radius),
                SweepDirection = SweepDirection.Clockwise,
                IsLargeArc = isLargeArc
            });

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);
            ProgressArcPath.Data = geometry;
        }
    }
}

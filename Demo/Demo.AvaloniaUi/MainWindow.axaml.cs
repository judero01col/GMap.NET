using GMap.NET.Geometry;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GMap.NET;
using GMap.NET.Avalonia;
using GMap.NET.MapProviders;

namespace Demo.AvaloniaUi
{
    public partial class MainWindow : Window
    {
        public GMapControl MainMap { get; }

        public MainWindow()
        {
            InitializeComponent();
#if DEBUG
            this.AttachDevTools();
#endif

            DesktopSettings.ConfigureProviders();

            MainMap = this.Get<GMapControl>("GMap");
            MainMap.MapProvider = GMapProviders.GoogleMap;
            MainMap.Position = new PointLatLng(44.4268, 26.1025);
            MainMap.FillEmptyTiles = true;
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            this.Get<GMapControl>("GMap").Dispose();
        }
    }
}

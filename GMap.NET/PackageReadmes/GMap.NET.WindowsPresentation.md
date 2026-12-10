# GMap.NET.WinPresentation

GMap.NET.WinPresentation adds an interactive map control to WPF applications. It uses GMap.NET.Core providers and supports markers, routes, and polygons.

```sh
dotnet add package GMap.NET.WinPresentation
```

Add a `GMap.NET.WindowsPresentation.GMapControl` to your window. Configure the provider, position, and zoom from code after `InitializeComponent()`.

```csharp
map.MapProvider = GMap.NET.MapProviders.GMapProviders.OpenStreetMap;
map.Position = new GMap.NET.PointLatLng(10.99337, -74.79731);
map.Zoom = 14;
```

- [WPF demo](https://github.com/judero01col/GMap.NET/tree/master/Demo/Demo.WindowsPresentation)

- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)
- [Project release notes](https://github.com/judero01col/GMap.NET#release-notes)

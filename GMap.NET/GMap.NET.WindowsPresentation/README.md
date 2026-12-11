# GMap.NET - Maps For .Net

Open-source .NET mapping for Windows Forms, WPF, Avalonia, and Blazor (Web and MAUI Hybrid). Map tiles, caching, routing, directions, and geocoding. Providers include Google Maps, OpenStreetMap, Bing Maps, ArcGIS, Azure Maps, Mapbox, MapTiler, Stadia Maps, and TomTom.

# GMap.NET.WinPresentation

GMap.NET.WinPresentation adds an interactive map control to WPF applications. It uses GMap.NET.Core providers and supports markers, routes, and polygons.

```sh
dotnet add package GMap.NET.WinPresentation
```

Add a `GMap.NET.WindowsPresentation.GMapControl` to your window. Configure the provider, position, and zoom from code after `InitializeComponent()`.

```csharp
map.MapProvider = GMap.NET.MapProviders.GMapProviders.OpenStreetMap;
map.Position = new GMap.NET.Geometry.PointLatLng(10.99337, -74.79731);
map.Zoom = 14;
```

- [GMap.NET Github](https://github.com/judero01col/GMap.NET)
- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [GMap.NET.WinPresentation guide](https://github.com/judero01col/GMap.NET/wiki/WPF-Guide)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)


- [Windows WPF Demo](https://github.com/judero01col/GMap.NET/tree/master/Demo/Demo.WindowsPresentation)


- [Release notes](https://github.com/judero01col/GMap.NET#release-notes)

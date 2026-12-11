# GMap.NET - Maps For .Net

Open-source .NET mapping for Windows Forms, WPF, Avalonia, and Blazor (Web and MAUI Hybrid). Map tiles, caching, routing, directions, and geocoding. Providers include Google Maps, OpenStreetMap, Bing Maps, ArcGIS, Azure Maps, Mapbox, MapTiler, Stadia Maps, and TomTom.

# GMap.NET.Avalonia

GMap.NET.Avalonia provides an interactive map control for Avalonia applications using GMap.NET.Core providers. The package includes Windows targets for modern .NET.

```sh
dotnet add package GMap.NET.Avalonia
```

Add a `GMap.NET.Avalonia.GMapControl` to your view and configure its provider, position, and zoom.

```csharp
map.MapProvider = GMap.NET.MapProviders.GMapProviders.OpenStreetMap;
map.Position = new GMap.NET.Geometry.PointLatLng(10.99337, -74.79731);
map.Zoom = 14;
```

- [GMap.NET Github](https://github.com/judero01col/GMap.NET)
- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [GMap.NET.Avalonia guide](https://github.com/judero01col/GMap.NET/wiki/Avalonia-Guide)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)


- [Avalonia Demo](https://github.com/judero01col/GMap.NET/tree/master/Demo/Demo.AvaloniaUi)


- [Release notes](https://github.com/judero01col/GMap.NET#release-notes)

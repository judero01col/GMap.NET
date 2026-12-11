# GMap.NET - Maps For .Net

Open-source .NET mapping for Windows Forms, WPF, Avalonia, and Blazor (Web and MAUI Hybrid). Map tiles, caching, routing, directions, and geocoding. Providers include Google Maps, OpenStreetMap, Bing Maps, ArcGIS, Azure Maps, Mapbox, MapTiler, Stadia Maps, and TomTom.

# GMap.NET.WinForms

GMap.NET.WinForms adds an interactive map control to Windows Forms applications. It uses GMap.NET.Core providers and supports markers, routes, and polygons through map overlays.

```sh
dotnet add package GMap.NET.WinForms
```

Add a `GMap.NET.WindowsForms.GMapControl` to your form. Configure the provider, position, and zoom after initializing the form, then add a `GMapOverlay` to display your map data.

```csharp
map.MapProvider = GMap.NET.MapProviders.GMapProviders.OpenStreetMap;
map.Position = new GMap.NET.Geometry.PointLatLng(10.99337, -74.79731);
map.Zoom = 14;
```

- [GMap.NET Github](https://github.com/judero01col/GMap.NET)
- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [GMap.NET.WinForms guide](https://github.com/judero01col/GMap.NET/wiki/WinForms-Guide)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)


- [Windows Forms Demo](https://github.com/judero01col/GMap.NET/tree/master/Demo/Demo.WindowsForms)


- [Release notes](https://github.com/judero01col/GMap.NET#release-notes)

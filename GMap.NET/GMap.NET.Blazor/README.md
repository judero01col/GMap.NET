# GMap.NET - Maps For .Net

Open-source .NET mapping for Windows Forms, WPF, Avalonia, and Blazor (Web and MAUI Hybrid). Map tiles, caching, routing, directions, and geocoding. Providers include Google Maps, OpenStreetMap, Bing Maps, ArcGIS, Azure Maps, Mapbox, MapTiler, Stadia Maps, and TomTom.

# GMap.NET.Blazor

GMap.NET.Blazor provides interactive Leaflet maps for Blazor Server, Blazor Web Apps with Interactive Server, and .NET MAUI Blazor Hybrid on .NET 6 through .NET 10.

```sh
dotnet add package GMap.NET.Blazor
```

Load Leaflet CSS and JavaScript in the host, then render `GMapControl` in an interactive component. The default layer uses OpenStreetMap.

```razor
@using GMap.NET.Geometry
@using GMap.NET.Blazor

<GMapControl Position="@(new PointLatLng(10.99337, -74.79731))" Zoom="14" />
```

Use `GMapMarker`, `GMapRoute`, `GMapPolygon`, and `GMapImage` to add overlays. Set `MapProvider` on the host to load Web Mercator raster tiles through GMap.NET.Core.

- [GMap.NET Github](https://github.com/judero01col/GMap.NET)
- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)


- [Blazor Guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide)
- [Blazor Demos](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide#running-the-blazor-demos)


- [Release notes](https://github.com/judero01col/GMap.NET#release-notes)

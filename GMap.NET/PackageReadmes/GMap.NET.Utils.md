# GMap.NET - Maps For .Net

![GMap.Net](https://raw.githubusercontent.com/judero01col/GMap.NET/master/GMap.ico "this is the result")

Open-source .NET mapping for Windows Forms, WPF, Avalonia, and Blazor (Web and MAUI Hybrid). Map tiles, caching, routing, directions, and geocoding. Providers include Google Maps, OpenStreetMap, Bing Maps, ArcGIS, Azure Maps, Mapbox, MapTiler, Stadia Maps, and TomTom.

# GMap.NET.Utils

GMap.NET.Utils provides LINQPad extensions that draw markers and routes in Windows Forms map panels.

In LINQPad, add `GMap.NET.Utils` from the query's NuGet package manager and import `GMap.NET.WindowsForms.MapUtils`. Use `DumpMarkers` for points and the coordinate overload of `DumpRoute` for an ordered path. Pass the same panel name to draw both on one map.

```csharp
var stops = new[] { (10.99389, -74.80694), (10.99284, -74.78767) };
stops.DumpMarkers(stop => stop, panel: "Barranquilla");
stops.DumpRoute(stop => stop, panel: "Barranquilla");
```

- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)
- [Project release notes](https://github.com/judero01col/GMap.NET#release-notes)

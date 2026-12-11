# GMap.NET - Maps For .Net

Open-source .NET mapping for Windows Forms, WPF, Avalonia, and Blazor (Web and MAUI Hybrid). Map tiles, caching, routing, directions, and geocoding. Providers include Google Maps, OpenStreetMap, Bing Maps, ArcGIS, Azure Maps, Mapbox, MapTiler, Stadia Maps, and TomTom.

# GMap.NET.Core

GMap.NET.Core provides raster tile providers, geographic coordinates, map projections, tile caching, and provider-specific routing, directions, and geocoding.

```sh
dotnet add package GMap.NET.Core
```

Use `GMapProviders` to select a provider and `PointLatLng` for geographic coordinates. Provider capabilities and credentials vary by service. To display an interactive map, install the GMap.NET package for your UI framework.

## Project structure

- `Geometry` contains geographic coordinates and pixel geometry. `Projections` contains the projection contract and implementations.
- `Services` contains routing, directions, geocoding, road matching, places, and traffic contracts and result types. `MapProviders` contains the provider catalog and implementations.
- `Controls`, `Gps`, and `CacheProviders` contain the shared map control contracts, GPS and GPX models, and cache types.
- `Internals` groups tile handling, caching, networking, threading, and compression.

Applications upgrading from the previous release should import the namespaces that correspond to the types they use. For example, `PointLatLng` is in `GMap.NET.Geometry`, `MapRoute` is in `GMap.NET.Services`, and `AccessMode` is in `GMap.NET.CacheProviders`. Recompile consumers against the updated assemblies.

Check `GMapProvider.Capabilities` before offering an operation in your application. `TrafficTiles` indicates a map layer that displays traffic. A flag indicates that Core implements the operation. Credentials, coverage, and upstream availability still affect individual requests.

Google Maps and Azure Maps also expose text search for places through `PlacesProvider<IMapPlace>`. Configure the provider's credentials before calling `SearchPlaces`.

- [GMap.NET Github](https://github.com/judero01col/GMap.NET)
- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)


- [Release notes](https://github.com/judero01col/GMap.NET#release-notes)

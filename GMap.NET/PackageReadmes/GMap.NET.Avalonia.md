# GMap.NET.Avalonia

GMap.NET.Avalonia provides an interactive map control for Avalonia applications using GMap.NET.Core providers. The package includes Windows targets for modern .NET.

```sh
dotnet add package GMap.NET.Avalonia
```

Add a `GMap.NET.Avalonia.GMapControl` to your view and configure its provider, position, and zoom.

```csharp
map.MapProvider = GMap.NET.MapProviders.GMapProviders.OpenStreetMap;
map.Position = new GMap.NET.PointLatLng(10.99337, -74.79731);
map.Zoom = 14;
```

- [Avalonia demo](https://github.com/judero01col/GMap.NET/tree/master/Demo/Demo.AvaloniaUi)

- [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)
- [Project release notes](https://github.com/judero01col/GMap.NET#release-notes)

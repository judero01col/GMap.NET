# GMap.NET.WebBlazor

Render interactive Leaflet maps in a .NET 10 Blazor Web App. Add a raster tile layer, markers, routes, and polygons, and receive map-click and viewport events from your Razor components.

## Installation

```sh
dotnet add package GMap.NET.WebBlazor
```

Enable Interactive Server in your Blazor Web App and load Leaflet CSS and JavaScript in the host page. The package includes the JavaScript modules that connect the map to Blazor. See the [Blazor integration guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide).

```razor
@using GMap.NET.WebBlazor
@using static Microsoft.AspNetCore.Components.Web.RenderMode
@rendermode InteractiveServer

<GMapView Center="@center" Zoom="14" />

@code {
    private readonly MapPosition center = new(10.99337, -74.79731);
}
```

The default layer uses OpenStreetMap. Set `TileLayer` to use another browser-accessible raster source. To fetch tiles and use geographic services on the server, see the [demo with GMap.NET.Core providers](https://github.com/judero01col/GMap.NET/tree/master/Demo/Demo.WebBlazor).

# GMap.NET - Maps For Windows

![GMap.Net](https://raw.githubusercontent.com/judero01col/GMap.NET/master/GMap.ico "this is the result")

GMap.NET Windows Forms, Presentation & Avalonia is an excellent open source, powerful, free and cross-platform .NET control.
Allows the use of routing, geocoding, directions and maps from Google, Yahoo!, Bing, OpenStreetMap, ArcGIS, Pergo, SigPac, Yendux, Mapy.cz, Maps.lt, iKarte.lv, NearMap, HereMap, CloudMade, WikiMapia, MapQuest and many more.

# Installing
GMap.NET is available as a Nuget package from:

https://www.nuget.org/packages/GMap.NET.Core

https://www.nuget.org/packages/GMap.NET.WinForms

https://www.nuget.org/packages/GMap.NET.WinForms.Utils

https://www.nuget.org/packages/GMap.NET.WinPresentation 

https://www.nuget.org/packages/GMap.NET.WinAvalonia 

Are installable using the following command in the Package Manager Console:

```
PM> Install-Package GMap.NET.Core
```
```
PM> Install-Package GMap.NET.WinForms
```
```
PM> Install-Package GMap.NET.WinForms.Utils
```
```
PM> Install-Package GMap.NET.WinPresentation
```
```
PM> Install-Package GMap.NET.WinAvalonia
```

If you wish to use the cutting-edge version of gmaps-api-net, then you can clone the repository (or download the zip) and build the class library yourself. This should require minimal set-up, and also allows you to develop extra features for your own use (or to push upstream using a pull request for everyone else to use!).

# Documentation

See the [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki) for usage guides.

- [Getting Started](https://github.com/judero01col/GMap.NET/wiki/Getting-Started)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)

## Building and testing

Open `GMap.NET.sln` in Visual Studio on Windows to work on the libraries, demos, and Core tests. Use Visual Studio's MSBuild to build all declared targets, including .NET Framework.

`GMap.NET.Legacy.sln` also includes the historical samples in `Testing` and the tools in `Tools`. Some of these projects require older tooling, including the Silverlight build targets.

From Developer PowerShell for Visual Studio, build the maintained solution and run the same offline tests as CI.

```powershell
msbuild GMap.NET.sln -restore -p:Configuration=Release -m:1
dotnet test UnitTest/UnitTest.GMap.NET.Core/UnitTest.GMap.NET.Core.csproj -c Release -f net10.0 --filter 'TestCategory=Offline' -- RunConfiguration.TreatNoTestsAsError=true
```

Use `--filter 'TestCategory=Integration'` to run the live provider tests separately. Set `GMAP_TEST_GOOGLE_API_KEY` and `GMAP_TEST_GRAPHHOPPER_API_KEY` in your environment to include the tests for those providers.

## Google Places API (New)

Enable **Places API (New)** in your Google Cloud project and authorize it for your API key.
Set `GMapProviders.GoogleMap.ApiKey` from your application's secret configuration.

```csharp
var places = GMapProviders.GoogleMap.SearchPlaces("Museums in Barranquilla, Colombia");
```

`SearchPlaces` returns the first page of Text Search results with each place ID, display name, formatted address, and coordinates when available. Google bills Text Search according to the requested fields. Follow the [Google Places display and attribution policies](https://developers.google.com/maps/documentation/places/web-service/policies) when displaying the results. Use the existing geocoder for reverse geocoding.

## Google Routes API

Enable **Routes API** in Google Cloud and authorize it for the key configured in `GMapProviders.GoogleMap.ApiKey`. The existing `GetRoute` and `GetDirections` methods use [Compute Routes](https://developers.google.com/maps/documentation/routes/reference/rest/v2/TopLevel/computeRoutes) for driving and walking, including intermediate waypoints in `GetDirections`.

Routes API supplies endpoint coordinates. For address-based requests, `GDirections` preserves the supplied addresses. Use reverse geocoding when you need formatted addresses for coordinate-based requests. Display results according to the [Routes API attribution policies](https://developers.google.com/maps/documentation/routes/policies).

# Release Notes

## Unreleased

#### GMap.NET.Blazor

- Added a .NET 10 Razor class library with an interactive Leaflet map, configurable raster tiles, markers, route polylines, and map-click events.
- Added an Interactive Server demo that uses OpenStreetMap tiles and can draw a route calculated by GMap.NET.Core through OSRM. Run `dotnet run --project Demo/Demo.Blazor` and open `http://localhost:5184`. The demo loads Leaflet and map tiles over the network.
- To use `GMapView` in another interactive Blazor app, reference `GMap.NET.Blazor` and include Leaflet CSS and JavaScript as shown in the [demo host](Demo/Demo.Blazor/Components/App.razor).
- To draw the demo map with a Core provider, set `MapTiles__MbTilesPath` to a raster MBTiles file (PNG, JPEG, or WebP) before starting the demo. ASP.NET Core serves the tiles through `MBTilesMapProvider`, and Leaflet renders them with the tileset's zoom limits and attribution. Set `MapTiles__Attribution` and `MapTiles__AttributionUrl` if the source requires specific attribution text or a link.

  ```powershell
  $env:MapTiles__MbTilesPath = 'C:\maps\barranquilla.mbtiles'
  dotnet run --project Demo/Demo.Blazor
  ```

- The **Map provider** selector lists all 97 entries in the Core catalog. It offers 48 choices with the default demo configuration, including the empty layer, and explains why other entries are disabled. Switching providers preserves the markers and route. The demo uses Web Mercator and updates the visible attribution when the base map changes.
- Configure online providers on the demo server with `MapTiles__AzureSubscriptionKey`, `MapTiles__MapTilerApiKey`, `MapTiles__MapboxAccessToken`, `MapTiles__StadiaApiKey`, or `MapTiles__TomTomApiKey`. Keys stay on the server. For CustomMapProvider, set `MapTiles__CustomTileUrl` to an HTTPS XYZ template containing `{z}`, `{x}`, and `{y}`.
- The legacy HERE providers require `MapTiles__HereAppId` and `MapTiles__HereAppCode`. CloudMade requires `MapTiles__CloudMadeApiKey`. The demo keeps the legacy Yahoo providers disabled because Core uses embedded credentials for their tile requests.
- Verified tile downloads around Barranquilla without configuring API credentials for classic Google Maps (streets, terrain, satellite, and both hybrid layers), Bing Maps and Satellite, ArcGIS World Street and World Topo, OpenStreetMap, OpenStreetMap GraphHopper, OpenCycleMap, and WikiMapia. Some catalog entries use legacy tile services or cover only specific regions.
- To supply the required display credits for a source, set `MapTiles:Providers:<provider-guid>:Attribution` and `MapTiles:Providers:<provider-guid>:AttributionUrl` on the server.
- The demo includes coordinate navigation, place search and reverse geocoding, a draggable position pin, marker placement and editing, removal of individual overlays, routes with custom endpoints, tile reload and grid controls, and area selection. Routing and geocoding use the selected provider when it implements the corresponding service, with OpenStreetMap as the fallback for providers that do not implement it. The web map has a fixed north-up orientation.
- Export and import markers, routes, and polygons as JSON, or save the current view as SVG. The SVG includes visible raster tiles that the browser can read. The animation panel includes a marker stress test, simulated transport, and live [Vilnius vehicle positions](https://judumas.vycius.lt/duomenys/dinaminiai-duomenys).
- Local MBTiles layers support server-only, server-and-cache, and cache-only tile access. Select two corners to prefetch up to 64 tiles at the current zoom. The demo can clear, export, and import the browser tile cache. Cache-only tile access still uses a running Blazor server for the interactive controls.
- Verified in Edge that the demo can edit overlays, calculate routes, find places, export an SVG, reimport map data and cached MBTiles, and display live Vilnius vehicles.

#### GMap.NET.Core

- Added MapTiler Cloud Streets raster tiles with TileJSON configuration and attribution.
- Added Mapbox Streets and Satellite raster tiles, including TileJSON attribution for Satellite.
- Added Stadia Maps raster tiles for Stamen Toner, Terrain, and Watercolor with header-based API key authentication.
- Added TomTom Orbis Streets and Satellite raster tiles through Map Display API v2.
- Omitted URL query strings from tile diagnostics so API keys and access tokens are kept out of those messages.

#### GMap.NET.WinForms.Utils

- The encoded-polyline overload of `DumpRoute` uses the Core decoder. WinForms.Utils no longer requires the external `Polylines` package.

#### GMap.NET.Avalonia

- The library and demo share the Avalonia package version from `Directory.Build.props`.

#### Validation

- Verified requests and responses for MapTiler Cloud, Mapbox, Stadia Maps, and TomTom Orbis with offline tests on .NET 6 through .NET 10.
- Verified the TomTom Streets and Satellite providers with simulated responses for all eight .NET Framework targets, from 4.6 through 4.8.1, on the installed .NET Framework 4.8.1 runtime.

## Version 2.2.1

#### GMap.NET.Core

- Added `SearchPlaces` using Google Places API (New) Text Search. It returns place IDs, names, formatted addresses, and coordinates when available.
- Migrated `GetRoute` and `GetDirections` to Google Routes API. The existing methods support driving, walking, intermediate waypoints, and requests for alternative routes. Enable Routes API and authorize the key configured in `GMapProviders.GoogleMap.ApiKey`.
- Updated `Newtonsoft.Json` to 13.0.4 and `SourceGear.sqlite3` to 3.53.4.
- Updated `System.Data.SqlClient` to 4.9.1 for .NET 6 and later. .NET Core 3.x and .NET Standard 2.1 use 4.8.6 for runtime compatibility.

#### GMap.NET.WinForms

- Updated the Core dependency to 2.2.1, which provides the new Google Places and Routes integrations.

#### GMap.NET.WinForms.Utils

- Updated the Core and WinForms dependencies to 2.2.1.

#### GMap.NET.WinPresentation

- Updated the Core dependency to 2.2.1, which provides the new Google Places and Routes integrations.

#### GMap.NET.Avalonia

- Updated Avalonia to 0.10.22 in the library and demo, and updated `Tmds.DBus` to 0.95.2 in the library.
- Updated the Core dependency to 2.2.1, which provides the new Google Places and Routes integrations.

#### GMap.NET.Windows

- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.2.1.

#### Integration tests

- Added cases for Google Places text search, routing by address, driving with an intermediate waypoint, walking directions, and alternative route requests.
- Updated Microsoft.NET.Test.Sdk to 17.13.0, MSTest to 3.11.1, and Coverlet to 6.0.4.

## Version 2.2.0

#### GMap.NET.Core

- Added Azure Maps road, dark, satellite, hybrid, terrain, traffic, weather radar, and weather infrared providers, based on the RL-Manny fork.
- Added selective retries for transient tile failures and fallback imagery outside provider zoom ranges.
- Improved Google tile version discovery and switched OpenStreetMap to its canonical HTTPS tile endpoint.
- Bing requests that carry credentials now use HTTPS. The bundled Bing key fallback is disabled by default. Supply your own key, or set `TryGetDefaultKey` to opt in to the fallback.
- Replaced obsolete cryptographic provider constructors with `SHA1.Create()` and `TripleDES.Create()`, preserving provider IDs, cache hashes, and compatibility with existing encrypted data.

##### Azure Maps

Set `GMapProviders.AzureMap.SubscriptionKey` from your application's secret configuration, then select an Azure provider as the map control's `MapProvider`. Each Azure provider can override the shared key. For header-based authentication, leave the key empty and supply the headers through `GMapProvider.WebRequestFactory`.

Call `GetAttribution` with the visible bounds and zoom for each displayed Azure layer and display the returned text. For a hybrid map, include both Azure layers from `Overlays`. See [Azure Maps attribution guidance](https://learn.microsoft.com/en-us/azure/azure-maps/how-to-show-attribution).

#### GMap.NET.WinForms

- Added `OnEndDrag`, which fires once when an active map drag ends.
- Updated tile rendering to display fallback imagery outside provider zoom ranges.
- Declared the intentional hiding of `DefaultStroke` in `GMapBaloonToolTip` to resolve compiler warning `CS0108`.

#### GMap.NET.WinForms.Utils

- Updated the Core and WinForms dependencies to 2.2.0.

#### GMap.NET.WinPresentation

- Added `OnEndDrag`, which fires once when an active map drag ends.
- Updated tile rendering to display fallback imagery outside provider zoom ranges.
- Fixed long routes disappearing at high zoom by clipping route geometry to the visible area.

#### GMap.NET.Avalonia

- Added `OnEndDrag`, which fires once when an active map drag ends.
- Updated tile rendering to display fallback imagery outside provider zoom ranges.

#### GMap.NET.Windows

- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.2.0.

## Version 2.1.9

#### GMap.NET.Core

- Updated `System.Data.SqlClient` to 4.8.6 to address CVE-2024-0056.
- HTTPS requests through SOCKS use TLS and honor the destination port.
- HTTP requests use a stable GMap.NET `User-Agent` by default and preserve the value supplied by a custom request factory.
- OpenStreetMap and GraphHopper geocoding encode reserved characters in search terms. SQLite tile cache writes report failure when the cache is uninitialized.
- Google and GraphHopper integration tests read API keys from `GMAP_TEST_GOOGLE_API_KEY` and `GMAP_TEST_GRAPHHOPPER_API_KEY`, respectively.

#### GMap.NET.WinForms

- The Windows Forms demo now inherits the correct SQLite version for each target from GMap.NET.Core. It explicitly uses the Windows Forms `MethodInvoker` delegate and removes the startup diagnostics that cloned overlays with `BinaryFormatter`.

#### GMap.NET.WinForms.Utils

##### LINQPad 5 compatibility

- Verified that `DumpMarkers` and the coordinate overload of `DumpRoute` share a named map panel in LINQPad 5 with the .NET Framework 4.8 build. The test used the local tile cache.
- When referencing build DLLs directly, point SQLite's `PreLoadSQLite_BaseDirectory` setting to the directory containing the `x86` and `x64` folders with `SQLite.Interop.dll` before creating a map control.
- In 2.1.9, the encoded-polyline overload of `DumpRoute` throws `FileLoadException` (`0x80131044`) on .NET Framework because `Polylines.dll` lacks a strong name.

#### GMap.NET.Avalonia

- Updated `SkiaSharp` and its native assets to 2.88.9, `System.Drawing.Common` to 4.7.3, and `Tmds.DBus` to 0.92.0 to address known security advisories.

#### Build notes

On Windows, use Visual Studio's MSBuild to build all declared targets, including the legacy .NET Framework targets.

## Version 2.1.8

#### GMap.NET.Core

- Added targets for .NET 8, 9, and 10.
- Restored the .NET Core 3.1 target and added the `System.Security.Principal.Windows` reference needed by `WindowsIdentity` when selecting the default cache location.
- Updated to `System.Data.SQLite` 2.0.4 and `SourceGear.sqlite3` 3.53.3 for .NET Standard, .NET Core, and .NET 6–10. The .NET Framework targets use SQLite 1.0.117 to preserve Any CPU deployment.
- Verified tile cache writes and reads and MBTiles metadata and tile reads on Windows x64 with .NET Core 3.1 and .NET 10.

#### GMap.NET.WinForms

- Added Windows targets for .NET 8, 9, and 10.
- Declared designer serialization explicitly for the affected `GMapControl` properties, resolving `WFO1000` on .NET 9 and .NET 10 while preserving the existing designer behavior.

#### GMap.NET.WinForms.Utils

- Added Windows targets for .NET 8, 9, and 10.

#### GMap.NET.WinPresentation

- Added Windows targets for .NET 8, 9, and 10.

#### GMap.NET.Avalonia

- Added Windows targets for .NET 8, 9, and 10, including the previously missing .NET 8 and .NET 9 targets.

#### GMap.NET.Windows

- Added Windows targets for .NET 8, 9, and 10.
- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.1.8.

#### Build notes

- The projects now use the SDK's target framework symbols so that .NET Framework-specific code is compiled only for .NET Framework.

## Version 2.1.7

#### GMap.NET.Core

- Added support for .NET 5, 6, and 7.

#### GMap.NET.WinForms

- Added modern .NET support through .NET 7.

#### GMap.NET.WinForms.Utils

- Added modern .NET support through .NET 7.

#### GMap.NET.WinPresentation

- Added modern .NET support through .NET 7.

#### GMap.NET.Avalonia

- Added modern .NET support through .NET 7.

#### GMap.NET.Windows

- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.1.7.

## Version 2.1.6

#### GMap.NET.Core
- New Provider OpenStreetMapGraphHopper
- Fix OpenStreetMap GetRoute
- .Net Framework 4.6, 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added

#### GMap.NET.WinForms
- Insert and IndexOf are implemented in ObservableCollection
- .Net Framework 4.6, 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added

#### GMap.NET.Windows Forms Utils 
- ObjectExtensions LINQPad 
Use .DumpMarkers() or .DumpRoute() to add markers or route lines to a map in a new result pane

#### GMap.NET.WinPresentation
- .Net Framework 4.6, 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added

#### GMap.NET.Avalonia
- .Net Framework 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added
- New GMap.NET.WinAvalonia library

## Version 2.1.1

#### GMap.NET.Core
- .Net 6.0 support added

#### GMap.NET.WinForms
- .Net 6.0 support added

#### GMap.NET.WinPresentation
- .Net 6.0 support added

#### GMap.NET.Avalonia
- .Net 6.0 support added
- New GMap.NET.WinAvalonia library

## Version 2.0.3

#### GMap.NET.Core
- .Net 5.0 support added

#### GMap.NET.WinForms
- .Net 5.0 support added

#### GMap.NET.WinPresentation
- .Net 5.0 support added

## Version 2.0.2

#### GMap.NET.Core
- .Net Core 3.0 support added

#### GMap.NET.WinForms
- Fixes, improvements and optimization

#### GMap.NET.WinPresentation
- Fixes, improvements and optimization

## Version 2.0.2

#### GMap.NET.Core
- Fixes, improvements and optimization

#### GMap.NET.WinForms
- Fixes, improvements and optimization

#### GMap.NET.WinPresentation
- Fixes, improvements and optimization

## Version 2.0.1

#### GMap.NET.Core
- New Lantmateriet Map Provider (SwedenMapAlternative) : Pseudo Mercator (EPSG:3857) instead of SWEREF99 (EPSG:3006) (Contributed by @jokubokla)
- Support sending X-Yours-Client header via OSMProvider (Contributed by @shrayasr)

#### GMap.NET.WinForms
- None

#### GMap.NET.WinPresentation
- None

## Version 2.0.0

#### GMap.NET.Core
-  Pocket PC support removed (Contributed by @zgabi)

#### GMap.NET.WinForms
-  Pocket PC support removed (Contributed by @zgabi)

#### GMap.NET.WinPresentation
-  Pocket PC support removed (Contributed by @zgabi)

## Version 1.9.9.5

#### GMap.NET.Core
- None

#### GMap.NET.WinForms
- Add event OnMapClick
- Add event OnMapDoubleClick

#### GMap.NET.WinPresentation
- None

## Version 1.9.9

#### GMap.NET
Project converted to .NET Core 3.0 (Contributed by @zgabi)

#### GMap.NET.Core
- Add default image proxy class. (Contributed by @zgabi)
- Added decode and encode polyline methods in the PureProjection class
- Code organization

#### GMap.NET.WinForms
- Add event OnMapClick

#### GMap.NET.WinPresentation
- Adding an additional check if any Mouse button is being pressed on OnMouseMove event on GMapControl before calling BeginDrag
code formatting. (Contributed by @zgabi)

## Version 1.9.7.2

Library migrated to .Net Core and published new Nuget packages.
- GMap.NET.Core
- GMap.NET.WinForms
- GMap.NET.WinPresentation

## Version 1.9.7

#### GMap.NET.WindowsCore
- Correct spelling 'Sattelite' to 'Satellite' throughout. (Contributed by @zgabi)
- Updated Sweden Map Url. (Contributed by @zgabi)
- Google Maps: Change HTTP to HTTPS. (Contributed by @zgabi)
- Change Czech/CzechTuristMapProvider URL to a working one. (Contributed by @zgabi)

#### GMap.NET.WindowsForms

#### GMap.NET.WindowsPresentation
- Adding an additional check if any Mouse button is being pressed on OnMouseMove event on GMapControl before calling BeginDrag
code formatting. (Contributed by @zgabi)

#### GMap.NET.Demo
- Add googlemaps api key to WPF project, too replace the key to another from the Demos.Geocoding project, which currently works. (Contributed by @zgabi)
- Fic MapCruncher Resharper errors. (Contributed by @zgabi)
- MVC sample fix. (Contributed by @zgabi)
- Corrected map name to match provider in Testing/Demo.Docking. (Contributed by @zgabi)
- leafletjs fixed in WinForms demo. (Contributed by @zgabi)

## Version 1.9.5

#### GMap.NET
- Project converted to .NET Core 3.0 (Contributed by @zgabi)

## Version 1.9.4

#### GMap.NET.Windows Forms
- A bit nicer representationof the map scale info. (Contributed by @DrSeuthberg)

## Version 1.9.3

### GMap.NET.Windows Core
- Connection error correction with OpenStreetMap provider. (Contributed by @jbavay)
- Brings distance rounding in line with the Overpass Ways length OSM. (Contributed by @rododevr)
- Event was added for notification of exceptions and errors. (Contributed by @DrSeuthberg)
#### GMap.NET.Windows Forms
- GMapOverlay - ensure tooltip is on top of all objects of all overlays (Contributed by @DrSeuthberg)
#### GMap.NET.WindowsPresentation
- Added methods that allow for background rendering of WPF map controls. (Contributed by @chrisg32)

## Version 1.9.2
### GMap.NET.Windows Core
- Fix Minor

## Version 1.9.1
### GMap.NET.Windows Core
Custom MapProvider Add

## Version 1.9.0
### GMap.NET.Windows Core
- Compatibility with Framework 4.0
- New Constructor GMapRoute(MapRoute oRoute)
- New UMP-pcPL Map Provided Added (Contributed by lukaszkn)
- BingOSMapProvider Fix
- Routing instructions for OpenStreetMap
- Added TTL cache in GMapProvider, GeocodingProvider, RoutingProvider, DirectionsProvider, RoadsProvider
- Reimplement multi-touch method (Contributed by bymindzz)
### GMap.NET.Windows Forms
- Added IsZoomSignificant and IsHitTestVisible to overlay
### GMap.NET.WindowsPresentation
- Moved CreateRoutePath, CreatePolygonPath
- Regenerate Shape fix

## Version 1.8.8
### GMap.NET.Windows Core
- RoadsProvider Implementation
- Fixed GetDirections of DirectionsProvider
- Message return and error code of the GetRote method of DirectionsProvider
- Call Interface GeocodingProvider, DirectionsProvider, RoutingProvider from GMapControl
- Primary cache error correction of RoutingProvider, DirectionsProvider, GeocodingProvider
- Correction of duration field of the OpenStreetMap provider
### GMap.NET.Windows Forms
- Correction of error event double click  the GMapControl

## Version 1.8.7
### GMap.NET.Windows Core
- Call Interface GeocodingProvider, DirectionsProvider, RoutingProvider from GMapControl
- Primary cache error correction of RoutingProvider, DirectionsProvider, GeocodingProvider
- Correction of duration field of the OpenStreetMap provider
### GMap.NET.Windows Forms
- Correction of error event double click  the GMapControl

## Version 1.8.5
### GMap.NET.Windows Core
- Added time to live cache (BingMapProvider and GoogleMapProvider).
- Added Mouse double click event on Marker Polygon and Route
- Added Provider Bing Ordnance Survey (UK) 
- Added Methods to calculate distances from routes
- Set virtual keyword to RoutingProvider methods
- Check if a given point is within the given point based map boundary
### GMap.NET.Windows Presentation
- Wpf control for binding
- Adding CenterPosition Dependency Property which allows us to easily update map position based on position
- Adding an additional check if any Mouse button is being pressed on OnMouseMove event on GMapControl.cs before calling BeginDrag
- Added pinch and zoom gestures via manipulation events. 
- Deprecated TouchEnabled and made it a dependency property so you can turn it on and off. 
- TouchEnabled is now set to false by default instead of true. 
- Added multi touch code via manipulation events to handle any number of touch events. 
- Panning via single touch and pinch/zoom effect handled for greater than or equal to 2 points. 
- Created dependency propertiy for MultiTouchEnabled so it can be configured via xaml


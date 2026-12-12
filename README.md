# GMap.NET - Maps For .Net

![GMap.Net](https://raw.githubusercontent.com/judero01col/GMap.NET/master/GMap.ico "this is the result")

Open-source .NET mapping for Windows Forms, WPF, Avalonia, and Blazor (Web and MAUI Hybrid). Map tiles, caching, routing, directions, and geocoding. Providers include Google Maps, OpenStreetMap, Bing Maps, ArcGIS, Azure Maps, Mapbox, MapTiler, Stadia Maps, and TomTom.

# Installing

Install the NuGet package for your application from Visual Studio's Package Manager Console.

```powershell
Install-Package GMap.NET.Core
Install-Package GMap.NET.Avalonia
Install-Package GMap.NET.Blazor
Install-Package GMap.NET.WinForms
Install-Package GMap.NET.WinPresentation
Install-Package GMap.NET.Utils
```

`GMap.NET.Blazor` targets .NET 6 through .NET 10. Use a Blazor Server host on .NET 6 or 7. For the integration example on .NET 8 or later, see the [Blazor Guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide#install-from-nuget).

# Documentation

The [GMap.NET Wiki](https://github.com/judero01col/GMap.NET/wiki) contains the installation, usage, and integration guides.

- [Getting Started](https://github.com/judero01col/GMap.NET/wiki/Getting-Started)
- [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers)
- [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services)
- [Blazor Guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide)
- [Running the Blazor demos](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide#running-the-blazor-demos)
- [Building and Testing](https://github.com/judero01col/GMap.NET/wiki/Building-and-Testing)

# Release Notes

## Unreleased

#### GMap.NET.Core

- Public Core types now use the namespaces for their feature areas, including `GMap.NET.Geometry`, `GMap.NET.Services`, `GMap.NET.Controls`, and `GMap.NET.Gps`. Update imports and recompile consumers when upgrading.
- Added `GMapProvider.Capabilities` and `Supports` to discover which services a provider implements. Added shared contracts for place search, traffic incidents, and traffic flow. Traffic tile layers are advertised separately from traffic data services.
- **Azure Maps** added route calculation, turn-by-turn directions, forward and reverse geocoding, POI search, and traffic incidents. The existing raster and traffic tile layers remain available. These integrations use `AzureSubscriptionKey`. [Azure Maps REST API](https://learn.microsoft.com/en-us/azure/azure-maps/rest-api-azure-maps)
- **ArcGIS** added routing, directions, geocoding, road snapping, and place search to the World layers. Added `GMapProviders.ArcGIS_World_Imagery_Map` and removed five legacy layers: DarbAE, Imagery World 2D, Shaded Relief World 2D, StreetMap World 2D, and Topo US 2D.
- ArcGIS World layers request raster tiles from public endpoints. For location services, the demos read `MapTiles:ArcGISApiKey` from the shared settings or the local `appsettings.Development.json` in Debug builds.
- The public ArcGIS raster catalog includes NatGeo World Map, World Imagery, World Physical Map, World Shaded Relief, World Street Map, World Terrain Base, and World Topo Map.
- `GMapProviders.ArcGIS_NatGeo_World_Map` uses the public NatGeo service and supports zoom levels through 16. The concrete World Terrain Base type changed from `ArcGisMapProvider` to `ArcGisMapProviderServices`. The catalog entry remains `GMapProviders.ArcGIS_World_Terrain_Base_Map`.
- The ArcGIS World layers retain their `GMapProviders.ArcGIS_World_*` catalog entries. Their concrete provider types were renamed, so code that references those types directly must update the type names.
- Fixed the parsing of ArcGIS turn-by-turn directions and updated Snap to Roads to send form-encoded parameters and preserve the service error code. Live checks verified all six public tile layers, forward and reverse geocoding, place search, routing, and directions. Snap to Roads returned HTTP 403 with the local test key.
- **HERE and TomTom** added routing, directions, geocoding, road snapping, place search, traffic incidents, and traffic flow. HERE directions decode the Flexible Polyline format.
- **Mapbox** added routing, directions, geocoding, road snapping, and place search. **Bing Maps** extended its existing routing and geocoding with directions, road snapping, place search, and traffic incidents.
- **OpenStreetMap** added directions, road snapping, and place search. **Yandex** added routing, directions, geocoding, and place search. **Google Maps** exposes its existing place search through the shared interface.
- **MapTiler Streets** now uses its documented Search and geocoding API for forward/reverse geocoding and place search (including POIs). **Stadia Stamen** layers now use Stadia's own geocoding/search v2, Valhalla routing/directions, and map-matching APIs. Configure each layer with its own API key before requesting services. Stadia's traffic-influenced routing is not an incidents/flow data API and does not advertise `Traffic`.
- These capabilities are based on actual upstream endpoints, not a promise that every tile-only provider implements every service. Providers such as national raster/WMS layers and MBTiles remain tile-only unless their own documented service exists. Requests requiring credentials have not been verified live without provider keys.
- **GraphHopper** now uses its own `/geocode`, `/route` and GPX `/match` APIs for geocoding, place search, directions/routing and map matching. It no longer inherits the OSM/OSRM/Nominatim service implementations or advertises raster tiles; display its results over a separately selected map layer. Set `MapTiles:GraphHopperApiKey` in the demo's `appsettings.Development.json` (or in deployment configuration); the key is required for service calls. Matching requires a GraphHopper subscription that includes it. GraphHopper offers no incident/flow traffic API in these endpoints.
- Follow-up audit item: `OpenCycleMap*` and `OpenSeaMapHybrid` still inherit OSM service interfaces via `OpenStreetMapProviderBase`; their service flags may represent OSM/OSRM/Nominatim rather than their tile backend. No OSM fallback was added for MapTiler, Stadia or GraphHopper.
- Extended the offline suite with sample service responses and provider capability checks.

#### GMap.NET.Avalonia, GMap.NET.WinForms, and GMap.NET.WinPresentation

- The map controls now expose `Capabilities` and service interfaces for the selected provider. An unavailable interface returns `null`. Applications that need to use a different provider for an operation can select that provider explicitly.

#### GMap.NET.Blazor

- `GMapControl.Capabilities` exposes the capabilities of the selected provider.

#### GMap.NET.Utils

- Fixed NuGet warning `NU1701` on modern .NET by switching to the compile-time `LINQPad.Reference` package. Utils uses the panel API supplied by LINQPad at runtime.
- Verified that `DumpMarkers` and both `DumpRoute` overloads share a Windows Forms map panel in LINQPad 9 on .NET 10. To retrieve the panel's map control directly on modern .NET, call `ObjectExtensions.GetMapControl(panel)`.

## Version 2.2.7

#### GMap.NET.Core

- Removed CloudMade, the remaining Yahoo layers, Osmarender (Tiles@home), and both OpenMapSurfer layers. [Removal commit](https://github.com/judero01col/GMap.NET/commit/5a67bd2)
- `YandexMap` uses the authenticated Tiles API with Web Mercator. [Yandex Tiles API](https://yandex.com/maps-api/docs/tiles-api/index.html)
- Removed `YandexSatelliteMapProvider` and `YandexHybridMapProvider` and their entries from the provider catalog and demos.
- Migrated `SpainMapProvider` to the IGN raster TMS service over HTTPS. [IGN map services](https://www.ign.es/web/ign/portal/ide-area-nodo-ide-ign)
- Removed `SwedenMapProvider` and `SwedenMapProviderAlt` and their entries from the provider catalog.
- Removed `TurkeyMapProvider` and its entry from the provider catalog.

#### GMap.NET.Avalonia

- Added a XAML and C# guide covering markers, polygons and routes. [Avalonia guide](https://github.com/judero01col/GMap.NET/wiki/Avalonia-Guide)

#### GMap.NET.Blazor

- Unified provider credentials across the Web and Android demos through `ProviderCredentials`. The Android selector uses `GMapProviders` directly. [Blazor guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide)
- Added support for LKS94 and its relief grid so the Blazor demo can select Lithuania map and relief layers.
- Added Yandex streets and its linked attribution logo to the Web demo.

#### GMap.NET.WinForms

- Added a dedicated guide with an interactive map example covering markers, polygons and routes. [WinForms guide](https://github.com/judero01col/GMap.NET/wiki/WinForms-Guide)

#### GMap.NET.WinPresentation

- Added a dedicated WPF guide with XAML and examples for markers, polygons and routes. [WPF guide](https://github.com/judero01col/GMap.NET/wiki/WPF-Guide)

#### GMap.NET.Utils

- Added a LINQPad guide with `DumpMarkers` and `DumpRoute` examples that share a map panel. [Utils guide](https://github.com/judero01col/GMap.NET/wiki/Utils-Guide)

#### GMap.NET.Windows

- Removed the retired metapackage project from both solutions and kept its README as a migration guide to WinForms and WPF. [Project cleanup](https://github.com/judero01col/GMap.NET/commit/616b30e)

#### Docking demo

- Removed the legacy Yahoo Hybrid tab from the docking demo.

#### NuGet packages

- Moved the six package README files into their project folders. Reorganized the wiki navigation and linked the package folders and repository license. [Documentation index](https://github.com/judero01col/GMap.NET/wiki/Documentation)

#### Shared demo configuration

- Unified provider settings across the five demos and retired the desktop-only settings file.

## Version 2.2.6

#### GMap.NET.Core

- Added API key authentication for Stadia Stamen layers.
- Mapbox Streets and Satellite trim access tokens. Mapbox Satellite loads attribution and zoom limits from TileJSON.
- Migrated `NearMap` to Nearmap Tile API v3 for vertical aerial imagery. [Nearmap Tile API](https://developer.nearmap.com/reference/tiles)
- Removed the `OpenStreet4UMap` and `OpenStreetMapQuest` providers and their public Core types because their tile services were discontinued.
- Removed `OpenStreetMapQuestSatellite` and `OpenStreetMapQuestHybrid` after MapQuest discontinued direct tile access. Removed `YahooMap` and its docking demo tab because the provider's legacy HERE tile endpoint returns HTTP 410. The original global Yahoo! Maps site closed at the end of June 2015.
- Moved the Google China and Korea tile providers to `google.com` over HTTPS. China requests retain `gl=cn`, and Korea requests use `gl=kr` with the streets, satellite, and hybrid layers on `/maps/vt`.

#### Docking demo

- Removed the retired MapQuest tab from the docking demo.

#### NuGet packages

- Unified NuGet.org and GitHub Packages publishing in a single workflow that builds the packages once. Manual runs generate a package artifact.
- Added a dedicated README to each NuGet package with installation and usage instructions for that package.

## Version 2.2.5

#### GMap.NET.Core

- Checked tile retrieval across the 97 Core provider entries on .NET 10 with default settings. Twenty-six returned a raster image over the network, and MBTiles returned a raster image from a local test file. Forty-four returned an error or no image for the sampled coordinates. Twenty-six entries were ineligible for the network probe because they require configuration or have no raster layer.

#### GMap.NET.Blazor

- Added `GMapControl`, `GMapImage`, `GMapMarker`, `GMapPolygon`, and `GMapRoute` for Blazor. The control accepts Core coordinates and Web Mercator providers, and can display geographic image overlays, markers, polygons, and routes.
- Added a package dependency from `GMap.NET.Blazor` to `GMap.NET.Core`.
- Added .NET 6, 7, 8, and 9 targets alongside .NET 10.
- For a Blazor Web App, set the interactive render mode on the page that contains `GMapControl`. Resolve the Core provider within that page so its instance and credentials stay on the host.

#### Blazor demos

- Migrated both demos to `GMapControl` and added .NET 6, 7, 8, and 9 targets alongside .NET 10. The Android demo loads Core provider tiles through the control. The web demo uses Blazor Server and retains its offline cache and map data format.
- Split the web demo controls into panels on either side of the map on wide screens. On smaller screens, the controls appear below the map.
- Verified web startup and signed debug APK builds for .NET 6 through .NET 10. Tested the web controls and MBTiles cache in Edge on .NET 6.

#### NuGet packages

- Consolidated the repository documentation into the root README and verified that all six NuGet packages embed one copy of it.

## Version 2.2.4

#### GMap.NET.Avalonia

- Changed the NuGet package ID from `GMap.NET.WinAvalonia` to `GMap.NET.Avalonia`.

#### GMap.NET.Windows

- Retired the metapackage from the release workflow. Use `GMap.NET.WinForms` for Windows Forms or `GMap.NET.WinPresentation` for WPF.

#### GMap.NET.Utils

- Renamed the utilities project and NuGet package to `GMap.NET.Utils`. Update package references from `GMap.NET.WinForms.Utils`.

## Version 2.2.3

#### GMap.NET.Core

- Fixed Google Satellite tile downloads by moving the satellite layer from the legacy imagery endpoint to the raster tile endpoint.

#### GMap.NET.Blazor

- Renamed the library, namespace, and NuGet package from `GMap.NET.WebBlazor` to `GMap.NET.Blazor`. The static web asset path is now `_content/GMap.NET.Blazor/`.
- Added a .NET MAUI Blazor Hybrid demo for Android and enabled the shared Razor library to run in a native Blazor WebView. See the [Blazor Guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide).
- Added a provider selector to the Android demo. Google, Bing, and ArcGIS layers fetch raster tiles through GMap.NET.Core on the device.
- The Android demo switches back to OpenStreetMap and keeps overlays visible if the selected Core provider returns no usable tiles on the initial load.

#### NuGet packages

- Embedded the project license, a PNG icon, and a readme in each NuGet package. Added framework placeholders to the Windows metapackage to match its dependency groups.

#### Validation

- Built the web and Android demos with the renamed library. Verified the new static asset paths in the web app and APK, and checked the renamed NuGet package.
- Verified live Google Satellite tiles on Android 16 and added an offline regression test for the satellite tile URL.

## Version 2.2.2

#### GMap.NET.Core

- Added MapTiler Cloud Streets raster tiles with TileJSON configuration and attribution.
- Added Mapbox Streets and Satellite raster tiles, including TileJSON attribution for Satellite.
- Added Stadia Maps raster tiles for Stamen Toner, Terrain, and Watercolor with header-based API key authentication.
- Added TomTom Orbis Streets and Satellite raster tiles through Map Display API v2.
- Omitted URL query strings from tile diagnostics so API keys and access tokens are kept out of those messages.

#### GMap.NET.Avalonia

- The library and demo share the Avalonia package version from `Directory.Build.props`.

#### GMap.NET.Blazor

- Renamed the library, namespace, and NuGet package from `GMap.NET.Blazor` to `GMap.NET.WebBlazor`. Renamed the sample to `Demo.WebBlazor` and updated its static asset paths.
- Included `GMap.NET.WebBlazor` in the NuGet release workflow with package-specific metadata, an embedded license, and a NuGet readme.
- Added a .NET 10 Razor class library with an interactive Leaflet map, configurable raster tiles, markers, route polylines, and map-click events.
- Added an Interactive Server demo with the Core provider catalog, Web Mercator layer switching, attribution, and routing through Core.
- Added coordinate navigation, geocoding, editable overlays, routes with custom endpoints, tile grid and reload controls, area selection, JSON import and export, SVG export, and live Vilnius vehicles.
- Added browser caching, prefetch, import, and export for local raster MBTiles.
- Verified tile downloads around Barranquilla without configuring API credentials for classic Google Maps, Bing, ArcGIS World Street and World Topo, OpenStreetMap, OpenStreetMap GraphHopper, OpenCycleMap, and WikiMapia.
- Verified overlay editing, routing, geocoding, export and reimport, and live transport in Edge. See the [Blazor Guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide).

#### GMap.NET.Utils

- The encoded-polyline overload of `DumpRoute` uses the Core decoder. WinForms.Utils no longer requires the external `Polylines` package.

#### Demo configuration

- Added JSON settings for map providers in WebBlazor, WinForms, WPF, and Avalonia. Removed embedded sample credentials from the desktop demos and added Git-ignored local settings for credentials. See [Configuring Map Providers](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers).

#### Validation

- Verified requests and responses for MapTiler Cloud, Mapbox, Stadia Maps, and TomTom Orbis with offline tests on .NET 6 through .NET 10.
- Verified the TomTom Streets and Satellite providers with simulated responses for all eight .NET Framework targets, from 4.6 through 4.8.1, on the installed .NET Framework 4.8.1 runtime.

## Version 2.2.1

#### GMap.NET.Core

- Added `SearchPlaces` using Google Places API (New) Text Search. It returns place IDs, names, formatted addresses, and coordinates when available.
- Migrated `GetRoute` and `GetDirections` to Google Routes API. The existing methods support driving, walking, intermediate waypoints, and requests for alternative routes. See [Routing and Location Services](https://github.com/judero01col/GMap.NET/wiki/Routing-and-Location-Services).
- Updated `Newtonsoft.Json` to 13.0.4 and `SourceGear.sqlite3` to 3.53.4.
- Updated `System.Data.SqlClient` to 4.9.1 for .NET 6 and later. .NET Core 3.x and .NET Standard 2.1 use 4.8.6 for runtime compatibility.

#### GMap.NET.Avalonia

- Updated Avalonia to 0.10.22 in the library and demo, and updated `Tmds.DBus` to 0.95.2 in the library.
- Updated the Core dependency to 2.2.1, which provides the new Google Places and Routes integrations.

#### GMap.NET.WinForms

- Updated the Core dependency to 2.2.1, which provides the new Google Places and Routes integrations.

#### GMap.NET.WinPresentation

- Updated the Core dependency to 2.2.1, which provides the new Google Places and Routes integrations.

#### GMap.NET.Windows

- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.2.1.

#### GMap.NET.Utils

- Updated the Core and WinForms dependencies to 2.2.1.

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

#### GMap.NET.Avalonia

- Added `OnEndDrag`, which fires once when an active map drag ends.
- Updated tile rendering to display fallback imagery outside provider zoom ranges.

#### GMap.NET.WinForms

- Added `OnEndDrag`, which fires once when an active map drag ends.
- Updated tile rendering to display fallback imagery outside provider zoom ranges.
- Declared the intentional hiding of `DefaultStroke` in `GMapBaloonToolTip` to resolve compiler warning `CS0108`.

#### GMap.NET.WinPresentation

- Added `OnEndDrag`, which fires once when an active map drag ends.
- Updated tile rendering to display fallback imagery outside provider zoom ranges.
- Fixed long routes disappearing at high zoom by clipping route geometry to the visible area.

#### GMap.NET.Windows

- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.2.0.

#### GMap.NET.Utils

- Updated the Core and WinForms dependencies to 2.2.0.

## Version 2.1.9

#### GMap.NET.Core

- Updated `System.Data.SqlClient` to 4.8.6 to address CVE-2024-0056.
- HTTPS requests through SOCKS use TLS and honor the destination port.
- HTTP requests use a stable GMap.NET `User-Agent` by default and preserve the value supplied by a custom request factory.
- OpenStreetMap and GraphHopper geocoding encode reserved characters in search terms. SQLite tile cache writes report failure when the cache is uninitialized.
- Google and GraphHopper integration tests read API keys from `GMAP_TEST_GOOGLE_API_KEY` and `GMAP_TEST_GRAPHHOPPER_API_KEY`, respectively.

#### GMap.NET.Avalonia

- Updated `SkiaSharp` and its native assets to 2.88.9, `System.Drawing.Common` to 4.7.3, and `Tmds.DBus` to 0.92.0 to address known security advisories.

#### GMap.NET.WinForms

- The Windows Forms demo now inherits the correct SQLite version for each target from GMap.NET.Core. It explicitly uses the Windows Forms `MethodInvoker` delegate and removes the startup diagnostics that cloned overlays with `BinaryFormatter`.

#### GMap.NET.Utils

##### LINQPad 5 compatibility

- Verified that `DumpMarkers` and the coordinate overload of `DumpRoute` share a named map panel in LINQPad 5 with the .NET Framework 4.8 build. The test used the local tile cache.
- See [Getting Started](https://github.com/judero01col/GMap.NET/wiki/Getting-Started#use-the-map-in-linqpad-5) for direct DLL setup.
- In 2.1.9, the encoded-polyline overload of `DumpRoute` throws `FileLoadException` (`0x80131044`) on .NET Framework because `Polylines.dll` lacks a strong name.

#### Build notes

See [Building and Testing](https://github.com/judero01col/GMap.NET/wiki/Building-and-Testing) for legacy .NET Framework targets.

## Version 2.1.8

#### GMap.NET.Core

- Added targets for .NET 8, 9, and 10.
- Restored the .NET Core 3.1 target and added the `System.Security.Principal.Windows` reference needed by `WindowsIdentity` when selecting the default cache location.
- Updated to `System.Data.SQLite` 2.0.4 and `SourceGear.sqlite3` 3.53.3 for .NET Standard, .NET Core, and .NET 6–10. The .NET Framework targets use SQLite 1.0.117 to preserve Any CPU deployment.
- Verified tile cache writes and reads and MBTiles metadata and tile reads on Windows x64 with .NET Core 3.1 and .NET 10.

#### GMap.NET.Avalonia

- Added Windows targets for .NET 8, 9, and 10, including the previously missing .NET 8 and .NET 9 targets.

#### GMap.NET.WinForms

- Added Windows targets for .NET 8, 9, and 10.
- Declared designer serialization explicitly for the affected `GMapControl` properties, resolving `WFO1000` on .NET 9 and .NET 10 while preserving the existing designer behavior.

#### GMap.NET.WinPresentation

- Added Windows targets for .NET 8, 9, and 10.

#### GMap.NET.Windows

- Added Windows targets for .NET 8, 9, and 10.
- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.1.8.

#### GMap.NET.Utils

- Added Windows targets for .NET 8, 9, and 10.

#### Build notes

- The projects now use the SDK's target framework symbols so that .NET Framework-specific code is compiled only for .NET Framework.

## Version 2.1.7

#### GMap.NET.Core

- Added support for .NET 5, 6, and 7.

#### GMap.NET.Avalonia

- Added modern .NET support through .NET 7.

#### GMap.NET.WinForms

- Added modern .NET support through .NET 7.

#### GMap.NET.WinPresentation

- Added modern .NET support through .NET 7.

#### GMap.NET.Windows

- Updated the Windows metapackage to depend on WinForms and WinPresentation 2.1.7.

#### GMap.NET.Utils

- Added modern .NET support through .NET 7.

## Version 2.1.6

#### GMap.NET.Core

- New Provider GraphHopper
- Fix OpenStreetMap GetRoute
- .Net Framework 4.6, 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added

#### GMap.NET.Avalonia

- .Net Framework 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added
- New GMap.NET.WinAvalonia library

#### GMap.NET.WinForms

- Insert and IndexOf are implemented in ObservableCollection
- .Net Framework 4.6, 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added

#### GMap.NET.WinPresentation

- .Net Framework 4.6, 4.7, 4.8 support added
- .Net Core 3.1, 5.0, 6.0 support added

#### GMap.NET.Utils

- Added `DumpMarkers` and `DumpRoute` extensions for LINQPad result panes.

## Version 2.1.1

#### GMap.NET.Core

- .Net 6.0 support added

#### GMap.NET.Avalonia

- .Net 6.0 support added
- New GMap.NET.WinAvalonia library

#### GMap.NET.WinForms

- .Net 6.0 support added

#### GMap.NET.WinPresentation

- .Net 6.0 support added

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

#### GMap.NET.Core

- Add default image proxy class. (Contributed by @zgabi)
- Added decode and encode polyline methods in the PureProjection class
- Code organization

#### GMap.NET.WinForms

- Add event OnMapClick

#### GMap.NET.WinPresentation

- Adding an additional check if any Mouse button is being pressed on OnMouseMove event on GMapControl before calling BeginDrag
code formatting. (Contributed by @zgabi)

#### GMap.NET
Project converted to .NET Core 3.0 (Contributed by @zgabi)

## Version 1.9.7.2

Library migrated to .Net Core and published new Nuget packages.
- GMap.NET.Core
- GMap.NET.WinForms
- GMap.NET.WinPresentation

## Version 1.9.7

#### GMap.NET.Core

- Correct spelling 'Sattelite' to 'Satellite' throughout. (Contributed by @zgabi)
- Updated Sweden Map Url. (Contributed by @zgabi)
- Google Maps: Change HTTP to HTTPS. (Contributed by @zgabi)
- Change Czech/CzechTuristMapProvider URL to a working one. (Contributed by @zgabi)

#### GMap.NET.WinForms



#### GMap.NET.WinPresentation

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

#### GMap.NET.WinForms

- A bit nicer representationof the map scale info. (Contributed by @DrSeuthberg)

## Version 1.9.3

#### GMap.NET.Core

- Connection error correction with OpenStreetMap provider. (Contributed by @jbavay)
- Brings distance rounding in line with the Overpass Ways length OSM. (Contributed by @rododevr)
- Event was added for notification of exceptions and errors. (Contributed by @DrSeuthberg)

#### GMap.NET.WinForms

- GMapOverlay - ensure tooltip is on top of all objects of all overlays (Contributed by @DrSeuthberg)

#### GMap.NET.WinPresentation

- Added methods that allow for background rendering of WPF map controls. (Contributed by @chrisg32)

## Version 1.9.2

#### GMap.NET.Core

- Fix Minor

## Version 1.9.1

#### GMap.NET.Core

Custom MapProvider Add

## Version 1.9.0

#### GMap.NET.Core

- Compatibility with Framework 4.0
- New Constructor GMapRoute(MapRoute oRoute)
- New UMP-pcPL Map Provided Added (Contributed by lukaszkn)
- BingOSMapProvider Fix
- Routing instructions for OpenStreetMap
- Added TTL cache in GMapProvider, GeocodingProvider, RoutingProvider, DirectionsProvider, RoadsProvider
- Reimplement multi-touch method (Contributed by bymindzz)

#### GMap.NET.WinForms

- Added IsZoomSignificant and IsHitTestVisible to overlay

#### GMap.NET.WinPresentation

- Moved CreateRoutePath, CreatePolygonPath
- Regenerate Shape fix

## Version 1.8.8

#### GMap.NET.Core

- RoadsProvider Implementation
- Fixed GetDirections of DirectionsProvider
- Message return and error code of the GetRote method of DirectionsProvider
- Call Interface GeocodingProvider, DirectionsProvider, RoutingProvider from GMapControl
- Primary cache error correction of RoutingProvider, DirectionsProvider, GeocodingProvider
- Correction of duration field of the OpenStreetMap provider

#### GMap.NET.WinForms

- Correction of error event double click  the GMapControl

## Version 1.8.7

#### GMap.NET.Core

- Call Interface GeocodingProvider, DirectionsProvider, RoutingProvider from GMapControl
- Primary cache error correction of RoutingProvider, DirectionsProvider, GeocodingProvider
- Correction of duration field of the OpenStreetMap provider

#### GMap.NET.WinForms

- Correction of error event double click  the GMapControl

## Version 1.8.5

#### GMap.NET.Core

- Added time to live cache (BingMapProvider and GoogleMapProvider).
- Added Mouse double click event on Marker Polygon and Route
- Added Provider Bing Ordnance Survey (UK) 
- Added Methods to calculate distances from routes
- Set virtual keyword to RoutingProvider methods
- Check if a given point is within the given point based map boundary

#### GMap.NET.WinPresentation

- Wpf control for binding
- Adding CenterPosition Dependency Property which allows us to easily update map position based on position
- Adding an additional check if any Mouse button is being pressed on OnMouseMove event on GMapControl.cs before calling BeginDrag
- Added pinch and zoom gestures via manipulation events. 
- Deprecated TouchEnabled and made it a dependency property so you can turn it on and off. 
- TouchEnabled is now set to false by default instead of true. 
- Added multi touch code via manipulation events to handle any number of touch events. 
- Panning via single touch and pinch/zoom effect handled for greater than or equal to 2 points. 
- Created dependency propertiy for MultiTouchEnabled so it can be configured via xaml

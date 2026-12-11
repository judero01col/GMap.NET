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

## Version 2.2.7

#### GMap.NET.Core

- Removed CloudMade, the remaining Yahoo layers, Osmarender (Tiles@home), and both OpenMapSurfer layers. The cleanup passed 9 offline tests and 19 integration tests. All 11 sampled Paris tiles from OpenStreetMap, Google, MapTiler, Mapbox, Stadia and TomTom returned raster images. [Removal commit](https://github.com/judero01col/GMap.NET/commit/5a67bd2) · [Test results](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers#provider-test-results)
- `LithuaniaMap` returned PNGs for three Vilnius samples at zooms 6, 8 and 10. Of the 16 other providers checked for Blazor projection compatibility, SwissTopo returned a JPEG. The other samples had DNS failures, timeouts, HTTP errors or no image. A sample from the official SwissTopo Web Mercator endpoint also returned a JPEG. [SwissTopo XYZ documentation](https://docs.geo.admin.ch/visualize-data/xyz.html)
- `YandexMap` uses the authenticated Tiles API with Web Mercator. The direct sample returned HTTP 403 with the configured key. [Yandex Tiles API](https://yandex.com/maps-api/docs/tiles-api/index.html)

#### GMap.NET.Avalonia

- Added a XAML and C# guide covering markers, polygons and routes. The example compiled with the published package and reported one dependency warning about legacy Windows runtime identifiers. [Avalonia guide](https://github.com/judero01col/GMap.NET/wiki/Avalonia-Guide)

#### GMap.NET.Blazor

- The Web and Android demos use the shared settings and `ProviderCredentials`. The Android selector uses `GMapProviders` directly. MAUI loads the packaged JSON and configures the Google and Bing entries used by the demo. Startup was verified on a Pixel 7 API 36 emulator with software rendering, and the packaged base JSON matched the shared file. [Blazor guide](https://github.com/judero01col/GMap.NET/wiki/Blazor-Guide)
- Added support for LKS94 and its relief grid. Both Lithuania layers appeared in the selector. The demo served a valid Vilnius PNG, rejected an out-of-grid request, and produced tile indices matching Core. Visual verification and a live relief tile remain pending.
- The Web demo enables Yandex streets with `MapTiles:YandexApiKey` and displays the official linked logo. The satellite and hybrid choices are disabled. A successful authenticated tile remains pending.

#### GMap.NET.WinForms

- Added a dedicated guide with an interactive map example covering markers, polygons and routes. [WinForms guide](https://github.com/judero01col/GMap.NET/wiki/WinForms-Guide)

#### GMap.NET.WinPresentation

- Added a dedicated WPF guide with XAML and examples for markers, polygons and routes. [WPF guide](https://github.com/judero01col/GMap.NET/wiki/WPF-Guide)

#### GMap.NET.Utils

- Added a LINQPad guide with `DumpMarkers` and `DumpRoute` examples that share a map panel. The examples compiled for .NET Framework 4.8. Execution inside LINQPad remains unverified. [Utils guide](https://github.com/judero01col/GMap.NET/wiki/Utils-Guide)

#### GMap.NET.Windows

- Removed the retired metapackage project from both solutions and kept its README as a migration guide to WinForms and WPF. [Project cleanup](https://github.com/judero01col/GMap.NET/commit/616b30e)

#### Docking demo

- Removed the legacy Yahoo Hybrid tab from the docking demo.

#### NuGet packages

- The `v2.2.6` tag run completed publication to both registries. [GitHub Actions run](https://github.com/judero01col/GMap.NET/actions/runs/48561133707)
- Moved the six package README files into their project folders and verified their MSBuild packaging configuration. Reorganized the wiki navigation and linked the package folders and repository license. [Documentation index](https://github.com/judero01col/GMap.NET/wiki/Documentation)

#### Shared demo configuration

- WinForms, WPF, Avalonia, Blazor Web and Android share `appsettings.json`. `ProviderCredentials` applies the settings under `MapTiles`. [Shared configuration](https://github.com/judero01col/GMap.NET/commit/f4346dd)
- The optional `appsettings.Development.json` is ignored by Git and overrides the base file per key. Desktop and Android use it in Debug when available. Blazor Web uses it in the ASP.NET Core Development environment. Removed desktop support for `appsettings.Local.json`. [Development settings](https://github.com/judero01col/GMap.NET/wiki/Configuring-Map-Providers#development-settings-and-precedence)
- Runtime checks with test values verified the shared settings across all five demos. A separate check verified that the desktop loader applies Development overrides in Debug and uses the base settings in Release.

## Version 2.2.6

#### GMap.NET.Core

- Configure each Stadia Stamen provider with `Configure(apiKey)` before use, or set `MapTiles__StadiaApiKey` for the Blazor demo. The key is sent in the authorization header. Verified authenticated downloads for Paris tile `10/518/352` on .NET 10. Toner and Terrain returned PNG, and Watercolor returned JPEG. [Stadia Maps authentication](https://docs.stadiamaps.com/authentication/)
- Configure Mapbox Streets or Satellite with `GMapProviders.MapboxStreets.Configure(accessToken)` or `GMapProviders.MapboxSatellite.Configure(accessToken)` before selecting the provider. In the Blazor demo, set `MapTiles:MapboxAccessToken` (or the `MapTiles__MapboxAccessToken` environment variable). Both providers trim leading and trailing whitespace from the Mapbox token. Satellite also loads attribution and zoom limits from TileJSON.
- Verified authenticated downloads for Paris tile `10/518/352` on .NET 10. Mapbox Streets returned PNG, and Mapbox Satellite returned JPEG.
- Migrated `NearMap` to Nearmap Tile API v3 for vertical aerial imagery. Call `GMapProviders.NearMap.Configure(apiKey)` with a Nearmap account key before selecting the provider. [Nearmap Tile API](https://developer.nearmap.com/reference/tiles)
- Verified the Nearmap v3 request for Sydney tile `15/30147/19663` on .NET 10. The endpoint returned HTTP 401 with an invalid key. Image retrieval still needs verification with a valid Nearmap key.
- Verified that `MapTilerStreets` downloads a PNG for Paris tile `10/518/352` on .NET 10 with a MapTiler Cloud key.
- Removed the `OpenStreet4UMap` and `OpenStreetMapQuest` providers and their public Core types because their tile services were discontinued.
- Removed `OpenStreetMapQuestSatellite` and `OpenStreetMapQuestHybrid` after MapQuest discontinued direct tile access. Removed `YahooMap` and its docking demo tab because the provider's legacy HERE tile endpoint returns HTTP 410. The original global Yahoo! Maps site closed at the end of June 2015.
- Moved the Google China and Korea tile providers to `google.com` over HTTPS. China requests retain `gl=cn`, and Korea requests use `gl=kr` with the streets, satellite, and hybrid layers on `/maps/vt`.
- Verified tile downloads for all seven Google China and Korea providers on .NET 10 using Beijing and Seoul at zoom 12. In a separate comparison that varied only `gl`, the Seoul samples were byte-for-byte identical with `gl=kr`, `gl=cn`, or no `gl`. The Beijing satellite sample returned different bytes with `gl=cn`.

#### Docking demo

- Removed the retired MapQuest tab from the docking demo.

#### NuGet packages

- Pushing a tag such as `v2.2.6` runs the [publishing workflow](.github/workflows/publish-nuget.yml) once and publishes the same packages to NuGet.org and GitHub Packages. The tag must match `PackageVersion` in `Directory.Build.props` with a leading `v`. A manual run builds and uploads the packages as a workflow artifact. The GitHub Packages feed is `https://nuget.pkg.github.com/judero01col/index.json`. [GitHub Packages authentication](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry#authenticating-to-github-packages)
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

- New Provider OpenStreetMapGraphHopper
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

using GMap.NET.Geometry;
using GMap.NET.Services;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using GMap.NET;
using GMap.NET.Blazor;
using GMap.NET.MapProviders;

namespace Demo.WebBlazor.Components;

public partial class Home
{
    private const int OverlayLimit = 100;
    private const int PointLimit = 30_000;
    private static readonly MapPosition Origin = new(10.99389, -74.80694);
    private static readonly MapPosition Destination = new(10.99284, -74.78767);
    private static readonly MapPosition[] SamplePath =
    [
        Origin, new(10.9940, -74.8036), new(10.9963, -74.7998),
        new(10.9953, -74.7966), new(10.9975, -74.7931), Destination
    ];

    private List<MapMarker> _markers = [new(Origin, "Estadio Romelio Martínez"), new(Destination, "Museo del Carnaval")];
    private List<MapPath> _routes = [new("Sample route", SamplePath)];
    private List<MapPath> _polygons = [];
    private readonly Dictionary<(Guid Provider, string Query), MapPosition> _places = [];
    private readonly Dictionary<(Guid Provider, MapPosition Point), string> _addresses = [];
    private readonly Dictionary<(Guid Provider, MapPosition Start, MapPosition End, int Zoom), MapPath> _routeCache = [];

    private GMapControl? _map;
    private Guid _providerId;
    private DemoMapLayer SelectedLayer => Map.Layers.FirstOrDefault(layer => layer.Id == _providerId && layer.Tiles is not null)
        ?? Map.DefaultLayer;
    private GMapProvider Provider => GMapProviders.List.Single(provider => provider.Id == SelectedLayer.Id);
    private bool CanGeocode => Provider.Supports(MapProviderCapabilities.Geocoding);
    private bool CanRoute => Provider.Supports(MapProviderCapabilities.Routing);
    private bool OfflineAvailable => SelectedLayer.Tiles?.AllowOffline == true;
    private MapPosition _start = Origin;
    private MapPosition _end = Destination;
    private MapPosition _position;
    private MapViewport _viewport = new(Origin, 14);
    private MapPosition? _firstCorner;
    private MapArea? _area;
    private bool _selectingArea;
    private bool _showMarkers = true;
    private bool _showCurrent = true;
    private bool _showRoutes = true;
    private bool _showPolygons = true;
    private bool _canDrag = true;
    private bool _showGrid;
    private bool _placeInfo;
    private bool _cachePlaces = true;
    private bool _cacheRoutes = true;
    private bool _busy;
    private string _latitude = "";
    private string _longitude = "";
    private string _query = "";
    private string _status = "Click the map or drag the pin to select a position.";
    private string _cacheMode = "server";
    private string _animation = "";
    private string _overlay = "";
    private string _transportStatus = "";
    private PointLatLng MapCenter => _animation == "vilnius" ? new(54.6872, 25.2797) : ToCore(SelectedLayer.Center);
    private int MapZoom => _animation == "vilnius" ? 12 : SelectedLayer.Zoom;

    private IReadOnlyList<GMapMarker> VisibleMarkers => _showMarkers
        ? _markers.Select(marker => new GMapMarker(ToCore(marker.Position), marker.Label)).ToArray() : [];
    private IReadOnlyList<GMapRoute> VisibleRoutes => _showRoutes ? _routes.Select(ToRoute).ToArray() : [];
    private IReadOnlyList<GMapPolygon> VisiblePolygons => _showPolygons
        ? _polygons.Select(path => new GMapPolygon(path.Points.Select(ToCore).ToArray(), path.Label)).ToArray() : [];
    private MapInteraction Interaction => new()
    {
        CurrentMarker = _showCurrent ? _position : null,
        ShowGrid = _showGrid,
        SelectedArea = _area,
        CacheMode = _cacheMode,
        Animation = _animation,
        AnimationPath = _routes.LastOrDefault()?.Points ?? SamplePath,
        LiveVehiclesUrl = _animation == "vilnius" ? "demo/vilnius-vehicles" : null
    };

    protected override void OnInitialized()
    {
        _providerId = Map.DefaultLayer.Id;
        _viewport = new(Map.DefaultLayer.Center, Map.DefaultLayer.Zoom);
        UpdatePosition(Map.DefaultLayer.Center);
    }

    private void ChangeProvider(ChangeEventArgs args)
    {
        if (!Guid.TryParse(args.Value?.ToString(), out _providerId))
            _providerId = Map.DefaultLayer.Id;

        _status = "Selected " + SelectedLayer.Name + ".";
    }

    private void ChangeAnimation(ChangeEventArgs args)
    {
        _animation = args.Value?.ToString() ?? "";
        if (_animation != "vilnius") return;
        _providerId = GMapProviders.OpenStreetMap.Id;
        _transportStatus = "Loading live vehicle positions…";
    }

    private void UpdateVehicleCount(int count)
    {
        _transportStatus = count < 0 ? "The live transport feed is unavailable." :
            $"{count} vehicles reported in the latest update.";
    }

    private static string FormatPosition(MapPosition point) =>
        FormattableString.Invariant($"{point.Latitude:F5}, {point.Longitude:F5}");

    private static PointLatLng ToCore(MapPosition point) => new(point.Latitude, point.Longitude);

    private static bool ValidPosition(MapPosition point) =>
        double.IsFinite(point.Latitude) && double.IsFinite(point.Longitude)
        && point.Latitude is >= -85.05112878 and <= 85.05112878 && point.Longitude is >= -180 and <= 180;

    private void UpdatePosition(MapPosition point)
    {
        _position = new(Math.Clamp(point.Latitude, -85.05112878, 85.05112878), WrapLongitude(point.Longitude));
        _latitude = _position.Latitude.ToString("F6", CultureInfo.InvariantCulture);
        _longitude = _position.Longitude.ToString("F6", CultureInfo.InvariantCulture);
    }

    private static double WrapLongitude(double value) =>
        value is >= -180 and <= 180 ? value : ((value + 180) % 360 + 360) % 360 - 180;

    private static GMapRoute ToRoute(MapPath path) => new(path.Points.Select(ToCore).ToArray(), path.Label);

    private void MoveCurrentMarker(PointLatLng point) => UpdatePosition(new(point.Lat, point.Lng));

    private void SelectPosition(PointLatLng point)
    {
        MoveCurrentMarker(point);
        if (!_selectingArea) return;

        if (_firstCorner is null)
        {
            _firstCorner = _position;
            _status = "Click the opposite corner of the area.";
            return;
        }

        _area = new(_firstCorner.Value, _position);
        _selectingArea = false;
        _status = "Area selected.";
    }

    private void UpdateView(MapViewport viewport) => _viewport = viewport;

    private async Task GoToCoordinates()
    {
        if (!double.TryParse(_latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
            || !double.TryParse(_longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude)
            || !ValidPosition(new(latitude, longitude)))
        {
            _status = "Enter valid Web Mercator coordinates using a decimal point.";
            return;
        }

        UpdatePosition(new(latitude, longitude));
        await SetView(_position, _viewport.Zoom);
        _status = "Centered on " + FormatPosition(_position) + ".";
    }

    private Task ChangeZoom(int delta) => SetView(_viewport.Center, _viewport.Zoom + delta);

    private async Task SetView(MapPosition center, int zoom)
    {
        if (_map is not null) await _map.RunMapCommandAsync<bool>("setView", new MapViewport(center, zoom));
    }

    private async Task Search()
    {
        var query = _query.Trim();
        if (query.Length is < 1 or > 256 || _busy) return;
        var provider = Provider;
        if (provider is not GeocodingProvider geocoder)
        {
            _status = provider.Name + " does not support geocoding.";
            return;
        }

        var key = (provider.Id, query);
        await RunOperation("Looking up place…", async () =>
        {
            if (!_cachePlaces || !_places.TryGetValue(key, out var position))
            {
                var result = await Task.Run(() =>
                {
                    var point = geocoder.GetPoint(query, out var status);
                    return status == GeoCoderStatusCode.OK ? point : null;
                });
                if (result is null)
                {
                    _status = "The geocoding provider could not find that place.";
                    return;
                }

                position = new(result.Value.Lat, result.Value.Lng);
                if (_cachePlaces && _places.Count < OverlayLimit) _places[key] = position;
            }

            UpdatePosition(position);
            await SetView(_position, _viewport.Zoom);
            _status = "Found " + query + ".";
        });
    }

    private async Task AddMarker()
    {
        if (_markers.Count >= OverlayLimit)
        {
            _status = "The marker limit has been reached.";
            return;
        }

        var point = _position;
        var label = FormatPosition(point);
        if (!_placeInfo || !CanGeocode)
        {
            _markers.Add(new(point, label));
            _showMarkers = true;
            _status = _placeInfo && !CanGeocode
                ? "Marker added without an address; the selected provider does not support geocoding."
                : "Marker added.";
            return;
        }

        var provider = Provider;
        if (provider is not GeocodingProvider geocoder)
        {
            _status = provider.Name + " does not support reverse geocoding.";
            return;
        }

        var key = (provider.Id, point);
        await RunOperation("Looking up marker address…", async () =>
        {
            if (!_cachePlaces || !_addresses.TryGetValue(key, out label))
            {
                label = await Task.Run(() =>
                {
                    var result = geocoder.GetPlacemark(ToCore(point), out var status);
                    return status == GeoCoderStatusCode.OK ? result?.Address : null;
                }) ?? FormatPosition(point);
                if (_cachePlaces && _addresses.Count < OverlayLimit) _addresses[key] = label;
            }

            _markers.Add(new(point, label));
            _showMarkers = true;
            _status = "Marker added.";
        });
    }

    private void CreatePolygon()
    {
        if (_markers.Count < 3 || _polygons.Count >= OverlayLimit) return;
        _polygons.Add(new("Polygon " + (_polygons.Count + 1), _markers.Select(marker => marker.Position).ToArray()));
        _showPolygons = true;
        _status = "Polygon created from the marker order.";
    }

    private async Task AddRoute()
    {
        if (_start == _end || _routes.Count >= OverlayLimit || _busy)
        {
            _status = "Choose different start and end points and keep the route count below 100.";
            return;
        }

        var provider = Provider;
        if (provider is not RoutingProvider routing)
        {
            _status = provider.Name + " does not support routing.";
            return;
        }

        var key = (Provider: provider.Id, Start: _start, End: _end, _viewport.Zoom);
        await RunOperation("Calculating route…", async () =>
        {
            if (!_cacheRoutes || !_routeCache.TryGetValue(key, out var path))
            {
                var result = await Task.Run(() => routing.GetRoute(ToCore(key.Start), ToCore(key.End), false, false, key.Zoom));
                if (result?.Points is not { Count: > 1 and <= PointLimit })
                {
                    _status = "The routing provider could not calculate a route.";
                    return;
                }

                path = new(result.Name ?? "Route", result.Points.Select(point => new MapPosition(point.Lat, point.Lng)).ToArray());
                if (_cacheRoutes && _routeCache.Count < OverlayLimit) _routeCache[key] = path;
            }

            _routes.Add(path);
            if (_markers.Count <= OverlayLimit - 2)
            {
                _markers.Add(new(key.Start, "Route start"));
                _markers.Add(new(key.End, "Route end"));
            }

            _showRoutes = true;
            await FitLastRoute();
            _status = "Route added.";
        });
    }

    private async Task FitLastRoute()
    {
        if (_routes.LastOrDefault() is { } route && _map is not null)
            await _map.FitRouteAsync(ToRoute(route));
    }

    private void ClearOverlays()
    {
        _markers.Clear();
        _routes.Clear();
        _polygons.Clear();
        _overlay = "";
        _status = "Markers, routes, and polygons cleared.";
    }

    private void MoveMarker()
    {
        if (OverlayIndex("marker") is { } index && index < _markers.Count)
        {
            _markers[index] = _markers[index] with { Position = _position };
            _status = "Marker moved.";
        }
    }

    private void RemoveOverlay()
    {
        if (OverlayIndex("marker") is { } marker && marker < _markers.Count)
            _markers.RemoveAt(marker);
        else if (OverlayIndex("route") is { } route && route < _routes.Count)
            _routes.RemoveAt(route);
        else if (OverlayIndex("polygon") is { } polygon && polygon < _polygons.Count)
            _polygons.RemoveAt(polygon);
        else
            return;

        _overlay = "";
        _status = "Overlay removed.";
    }

    private int? OverlayIndex(string kind) =>
        _overlay.StartsWith(kind + ":", StringComparison.Ordinal)
        && int.TryParse(_overlay.AsSpan(kind.Length + 1), out var index) && index >= 0 ? index : null;

    private void BeginArea()
    {
        ClearArea();
        _selectingArea = true;
        _status = "Click the first corner of the area.";
    }

    private void ClearArea()
    {
        _area = null;
        _firstCorner = null;
        _selectingArea = false;
        _status = "Area selection cleared.";
    }

    private async Task Command(string name, object? argument = null)
    {
        if (_map is null) return;
        if (name is "fitMarkers" or "reload")
        {
            await _map.RunMapCommandAsync<bool>(name);
            return;
        }

        await RunOperation("Working…", async () =>
        {
            _status = await _map.RunMapCommandAsync<string>(name, argument) ?? "The map is not ready.";
        });
    }

    private async Task ExportOverlays()
    {
        if (_map is null) return;
        var json = JsonSerializer.Serialize(new MapData(_markers, _routes, _polygons));
        await _map.RunMapCommandAsync<bool>("downloadData", json);
        _status = "Exported markers, routes, and polygons.";
    }

    private async Task ImportOverlays(InputFileChangeEventArgs args)
    {
        await RunOperation("Opening map data…", async () =>
        {
            await using var stream = args.File.OpenReadStream(4 * 1024 * 1024);
            var data = await JsonSerializer.DeserializeAsync<MapData>(stream);
            if (data?.Markers is null || data.Routes is null || data.Polygons is null
                || data.Markers.Count > OverlayLimit || data.Markers.Any(marker => marker is null
                    || marker.Label is null || !ValidPosition(marker.Position))
                || !ValidPaths(data.Routes, 2) || !ValidPaths(data.Polygons, 3))
            {
                _status = "Invalid map data.";
                return;
            }

            _markers = data.Markers;
            _routes = data.Routes;
            _polygons = data.Polygons;
            _overlay = "";
            _showMarkers = _showRoutes = _showPolygons = true;
            _status = "Imported markers, routes, and polygons.";
        });
    }

    private static bool ValidPaths(List<MapPath> paths, int minimumPoints) =>
        paths.Count <= OverlayLimit && paths.All(path => path?.Label is not null
            && path.Points is { Count: <= PointLimit } && path.Points.Count >= minimumPoints
            && path.Points.All(ValidPosition));

    private async Task RunOperation(string message, Func<Task> operation)
    {
        if (_busy) return;
        _busy = true;
        _status = message;
        try
        {
            await operation();
        }
        catch (Exception exception) when (exception is System.Net.WebException or HttpRequestException
            or IOException or JsonException or Newtonsoft.Json.JsonException or JSException or InvalidOperationException)
        {
            _status = "The operation failed. Check the provider or input file and try again.";
        }
        finally
        {
            _busy = false;
        }
    }

    private sealed record MapData(List<MapMarker> Markers, List<MapPath> Routes, List<MapPath> Polygons);
}

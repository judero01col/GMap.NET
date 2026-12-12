using GMap.NET.Geometry;
using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GMap.NET;
using GMap.NET.Blazor;
using GMap.NET.MapProviders;

namespace Demo.WebBlazor;

public sealed class DemoMap
{
    private static readonly MapPosition Barranquilla = new(10.99337, -74.79731);
    private static ReadOnlySpan<byte> PngSignature => [137, 80, 78, 71, 13, 10, 26, 10];
    private readonly Dictionary<Guid, GMapProvider[]> _tileSources = [];
    private readonly ConcurrentDictionary<Guid, Lazy<bool>> _initializations = new();
    private readonly object _mbTilesLock = new();

    public DemoMap(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var settings = configuration.GetSection("MapTiles");
        var layers = GMapProviders.List.OrderBy(provider => provider.Name, StringComparer.OrdinalIgnoreCase)
            .Select(provider => CreateLayer(provider, settings, environment)).ToArray();
        Layers = layers;
        DefaultLayer = layers.FirstOrDefault(layer => layer.Id == GMapProviders.MBTilesMap.Id && layer.Tiles != null)
            ?? layers.Single(layer => layer.Id == GMapProviders.OpenStreetMap.Id);
    }

    public IReadOnlyList<DemoMapLayer> Layers { get; }
    public DemoMapLayer DefaultLayer { get; }

    private DemoMapLayer CreateLayer(GMapProvider provider, IConfiguration settings,
        IWebHostEnvironment environment)
    {
        DemoMapLayer Unavailable(string reason) => new(provider.Id, provider.Name, null, Barranquilla, 14, reason);

        if (provider == GMapProviders.OpenStreetMap)
        {
            return new(provider.Id, provider.Name, MapTileLayer.OpenStreetMap, Barranquilla, 14);
        }

        if (provider is EmptyProvider)
        {
            return new(provider.Id, provider.Name, new MapTileLayer("", ""), Barranquilla, 14);
        }

        if (provider is GraphHopperMapProvider)
        {
            ProviderCredentials.Configure(provider, name => settings[name] ?? "");
            return Unavailable("GraphHopper provides services, not raster tiles; select a separate map layer");
        }

        if (provider is MBTilesMapProvider local)
        {
            var path = settings["MbTilesPath"];
            if (string.IsNullOrWhiteSpace(path))
            {
                return Unavailable("Set MapTiles:MbTilesPath in appsettings.json");
            }

            var file = new FileInfo(Path.GetFullPath(path, environment.ContentRootPath));
            if (!local.Open(file.FullName)
                || local.Format.Trim().ToLowerInvariant() is not ("png" or "jpg" or "jpeg" or "webp")
                || local.MinZoom < 0 || local.MaxZoom < local.MinZoom || local.MaxZoom > 30)
            {
                return Unavailable("Requires readable PNG, JPEG, or WebP MBTiles with valid zoom levels");
            }

            _tileSources.Add(provider.Id, [local]);
            var center = local.CenterLocation.IsEmpty ? Barranquilla :
                new MapPosition(local.CenterLocation.Lat, local.CenterLocation.Lng);
            var attribution = settings["Attribution"] ?? PlainText(local.Attribution);
            var revision = Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes($"{file.FullName}|{file.Length}|{file.LastWriteTimeUtc.Ticks}")));
            var tiles = new MapTileLayer(TileUrl(provider.Id, 0) + "?revision=" + revision, attribution, local.MaxZoom,
                settings["AttributionUrl"]) { MinZoom = local.MinZoom, AllowOffline = true };
            return new(provider.Id, local.DataName + " (MBTiles)", tiles, center, local.CenterZoom);
        }

        var projection = RasterTileProjection.GetId(provider);
        if (projection is null)
        {
            return Unavailable("Requires a different map projection");
        }

        var credentialIssue = ProviderCredentials.Configure(provider, name => settings[name] ?? "");
        if (credentialIssue.Length != 0)
        {
            return Unavailable(credentialIssue);
        }

        if (provider is CustomMapProvider custom)
        {
            var url = settings["CustomTileUrl"];
            if (string.IsNullOrWhiteSpace(url)) return Unavailable("Set MapTiles:CustomTileUrl in appsettings.json");
            if (!IsTileTemplate(url)) return Unavailable("Requires an HTTPS XYZ tile template");
            custom.CustomServerUrl = url;
        }

        var overlays = provider.Overlays;
        if (overlays.Length == 0)
        {
            return Unavailable("No raster tile layers");
        }

        _tileSources.Add(provider.Id, overlays);
        var layerSettings = settings.GetSection("Providers").GetSection(provider.Id.ToString());
        var credits = overlays.Select(overlay => PlainText(overlay.Copyright)).Where(credit => credit.Length > 0).Distinct();
        var attributionText = layerSettings["Attribution"] ?? string.Join(" · ", credits);
        var attributionUrl = layerSettings["AttributionUrl"] ?? (provider is TomTomMapProvider
            ? "https://www.tomtom.com/legal/product-attributions/" : null);
        var layer = new MapTileLayer(TileUrl(provider.Id, 0), attributionText,
            provider.MaxZoom.GetValueOrDefault(19), attributionUrl)
        {
            MinZoom = provider.MinZoom,
            Projection = projection,
            OverlayUrlTemplates = overlays.Skip(1).Select((_, index) => TileUrl(provider.Id, index + 1)).ToArray()
        };
        return projection == "webMercator"
            ? new(provider.Id, provider.Name, layer, Barranquilla, 14)
            : new(provider.Id, provider.Name, layer, new MapPosition(54.6872, 25.2797), 6);
    }

    public void MapTiles(WebApplication app) =>
        app.MapGet("/map-tiles/{id:guid}/{layer:int}/{z:int}/{x:int}/{y:int}", GetTile);

    private IResult GetTile(Guid id, int layer, int z, int x, int y, HttpContext context)
    {
        if (!_tileSources.TryGetValue(id, out var sources) || layer < 0 || layer >= sources.Length)
        {
            return Results.NotFound();
        }

        var source = sources[layer];
        int minZoom = source is MBTilesMapProvider local ? local.MinZoom : source.MinZoom;
        int maxZoom = source is MBTilesMapProvider raster ? raster.MaxZoom : source.MaxZoom.GetValueOrDefault(30);
        if (z < minZoom || z > maxZoom || !RasterTileProjection.ContainsTile(source.Projection, z, x, y))
        {
            return Results.NotFound();
        }

        try
        {
            var position = new GPoint(x, source.InvertedAxisY ? (1L << z) - 1 - y : y);
            if (source is MBTilesMapProvider)
            {
                // Core MBTiles uses a single SQLite connection.
                lock (_mbTilesLock)
                {
                    return ReadTile(source, position, z);
                }
            }

            _ = _initializations.GetOrAdd(source.Id, _ => new Lazy<bool>(() =>
            {
                source.OnInitialized();
                return true;
            })).Value;
            context.Response.Headers.CacheControl = "no-store";
            return ReadTile(source, position, z);
        }
        catch (Exception exception) when (exception is WebException or HttpRequestException
            or InvalidOperationException or NotSupportedException or FormatException)
        {
            return Results.StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    private static IResult ReadTile(GMapProvider source, GPoint position, int zoom)
    {
        using var image = source.GetTileImage(position, zoom);
        if (image?.Data == null)
        {
            return Results.NotFound();
        }

        var bytes = image.Data.ToArray();
        ReadOnlySpan<byte> data = bytes;
        var type = data switch
        {
            _ when data.StartsWith(PngSignature) => "image/png",
            _ when data.Length >= 3 && data[0] == 0xff && data[1] == 0xd8 && data[2] == 0xff => "image/jpeg",
            _ when data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8) => "image/gif",
            _ when data.Length >= 12 && data.StartsWith("RIFF"u8) && data[8..].StartsWith("WEBP"u8) => "image/webp",
            _ => null
        };
        return type == null ? Results.StatusCode(StatusCodes.Status502BadGateway) : Results.File(bytes, type);
    }

    private static string TileUrl(Guid id, int layer) => $"map-tiles/{id}/{layer}/{{z}}/{{x}}/{{y}}";

    private static string PlainText(string? value) =>
        WebUtility.HtmlDecode(Regex.Replace(value ?? "", "<[^>]*>", "")).Trim();

    private static bool IsTileTemplate(string url) =>
        url.Contains("{x}") && url.Contains("{y}") && url.Contains("{z}")
        && Uri.TryCreate(url.Replace("{x}", "0").Replace("{y}", "0").Replace("{z}", "0"),
            UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0
        && !uri.OriginalString.Contains('{') && !uri.OriginalString.Contains('}');
}

public sealed record DemoMapLayer(Guid Id, string Name, MapTileLayer? Tiles, MapPosition Center, int Zoom,
    string? UnavailableReason = null);

using System.Collections.Concurrent;
using System.Net;
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.Blazor;

namespace Demo.AndroidBlazor;

internal static class AndroidTileProviders
{
    private static readonly SemaphoreSlim Requests = new(4);
    private static readonly ConcurrentDictionary<Guid, Lazy<bool>> Initialized = new();
    private static ReadOnlySpan<byte> PngSignature => [137, 80, 78, 71, 13, 10, 26, 10];

    public static IReadOnlyList<TileOption> Options { get; } =
    [
        new("OpenStreetMap", MapTileLayer.OpenStreetMap, null),
        FromCore("Google Maps", GMapProviders.GoogleMap),
        FromCore("Google Satellite", GMapProviders.GoogleSatelliteMap),
        FromCore("Bing Maps", GMapProviders.BingMap),
        FromCore("Bing Satellite", GMapProviders.BingSatelliteMap),
        FromCore("ArcGIS World Street", GMapProviders.ArcGIS_World_Street_Map),
        FromCore("ArcGIS World Topo", GMapProviders.ArcGIS_World_Topo_Map)
    ];

    public static async Task<string?> LoadAsync(TileOption selection, MapTileRequest request,
        CancellationToken cancellationToken)
    {
        var (sourceId, zoom, x, y) = request;
        if (selection.Provider is not { } provider || sourceId != selection.Layer.TileSourceId
            || zoom < selection.Layer.MinZoom || zoom > selection.Layer.MaxZoom || zoom is < 0 or > 30
            || x < 0 || y < 0 || x >= 1 << zoom || y >= 1 << zoom)
        {
            return null;
        }

        try
        {
            await Requests.WaitAsync(cancellationToken);
            try
            {
                return await Task.Run(() => Fetch(provider, x, y, zoom), cancellationToken);
            }
            finally
            {
                Requests.Release();
            }
        }
        catch (Exception error) when (error is OperationCanceledException or WebException or HttpRequestException
            or IOException or InvalidOperationException or NotSupportedException or FormatException)
        {
            return null;
        }
    }

    private static string? Fetch(GMapProvider provider, int x, int y, int zoom)
    {
        _ = Initialized.GetOrAdd(provider.Id, _ => new Lazy<bool>(() =>
        {
            provider.OnInitialized();
            return true;
        })).Value;

        using var tile = provider.GetTileImage(new GPoint(x, y), zoom);
        if (tile?.Data is not { Length: >= 8 and <= 1_048_576 } image)
        {
            return null;
        }

        var data = image.ToArray();
        var bytes = data.AsSpan();
        var mime = bytes switch
        {
            _ when bytes.StartsWith(PngSignature) => "image/png",
            _ when data[0] == 0xff && data[1] == 0xd8 && data[2] == 0xff => "image/jpeg",
            _ when bytes.Length >= 12 && bytes.StartsWith("RIFF"u8) && bytes[8..].StartsWith("WEBP"u8) => "image/webp",
            _ => null
        };
        return mime is null ? null : $"data:{mime};base64,{Convert.ToBase64String(data)}";
    }

    private static TileOption FromCore(string name, GMapProvider provider) => new(name,
        new MapTileLayer("", provider.Copyright, provider.MaxZoom ?? 19)
        {
            MinZoom = provider.MinZoom,
            TileSourceId = provider.Id.ToString()
        }, provider);

    internal sealed record TileOption(string Name, MapTileLayer Layer, GMapProvider? Provider);
}

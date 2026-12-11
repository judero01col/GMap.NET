using GMap.NET.Geometry;
using System.Collections.Concurrent;
using System.Text;
using GMap.NET.MapProviders;

namespace GMap.NET.Blazor;

internal static class CoreRasterTiles
{
    private static readonly ConcurrentDictionary<Guid, Lazy<bool>> Initialized = new();
    private static readonly object LocalTileLock = new();
    private static readonly byte[] PngSignature = { 137, 80, 78, 71, 13, 10, 26, 10 };
    private static readonly byte[] Gif87Signature = Encoding.ASCII.GetBytes("GIF87a");
    private static readonly byte[] Gif89Signature = Encoding.ASCII.GetBytes("GIF89a");
    private static readonly byte[] RiffSignature = Encoding.ASCII.GetBytes("RIFF");
    private static readonly byte[] WebpSignature = Encoding.ASCII.GetBytes("WEBP");

    internal static string? Read(GMapProvider provider, MapTileRequest request)
    {
        if (provider is MBTilesMapProvider)
        {
            lock (LocalTileLock)
            {
                return ReadImage(provider, request);
            }
        }

        var initialization = Initialized.GetOrAdd(provider.Id, _ => new Lazy<bool>(() =>
        {
            provider.OnInitialized();
            return true;
        }));
        try
        {
            _ = initialization.Value;
        }
        catch
        {
            Initialized.TryRemove(new KeyValuePair<Guid, Lazy<bool>>(provider.Id, initialization));
            throw;
        }

        return ReadImage(provider, request);
    }

    private static string? ReadImage(GMapProvider provider, MapTileRequest request)
    {
        var y = provider.InvertedAxisY ? (1L << request.Zoom) - 1 - request.Y : request.Y;
        using var image = provider.GetTileImage(new GPoint(request.X, y), request.Zoom);
        if (image?.Data is not { Length: >= 8 and <= 1_048_576 } data)
        {
            return null;
        }

        var bytes = data.ToArray();
        var content = bytes.AsSpan();
        var type = content switch
        {
            _ when content.StartsWith(PngSignature) => "image/png",
            _ when content[0] == 0xff && content[1] == 0xd8 && content[2] == 0xff => "image/jpeg",
            _ when content.StartsWith(Gif87Signature) || content.StartsWith(Gif89Signature) => "image/gif",
            _ when content.Length >= 12 && content.StartsWith(RiffSignature) && content.Slice(8, 4).SequenceEqual(WebpSignature)
                => "image/webp",
            _ => null
        };
        return type is null ? null : $"data:{type};base64,{Convert.ToBase64String(bytes)}";
    }
}

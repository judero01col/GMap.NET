using System.Globalization;
using GMap.NET.Blazor;

namespace Demo.WebBlazor;

internal sealed class VilniusTransport(HttpClient client)
{
    private const int VehicleLimit = 700;
    private readonly SemaphoreSlim _refresh = new(1);
    private IReadOnlyList<MapMarker> _snapshot = [];
    private DateTimeOffset _nextRefresh;

    public async Task<IReadOnlyList<MapMarker>> GetVehiclesAsync(CancellationToken cancellationToken)
    {
        await _refresh.WaitAsync(cancellationToken);
        try
        {
            if (DateTimeOffset.UtcNow < _nextRefresh) return _snapshot;
            _nextRefresh = DateTimeOffset.UtcNow.AddSeconds(15);
            using var response = await client.GetAsync("https://www.stops.lt/vilnius/gps_full.txt",
                HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);
            var vehicles = new List<MapMarker>();
            var header = await ReadLineAsync();
            if (header is null || !header.StartsWith("Transportas,Marsrutas,", StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected Vilnius transport feed format.");

            while (vehicles.Count < VehicleLimit && await ReadLineAsync() is { } row)
            {
                var fields = row.Split(',', 7);
                if (fields.Length < 7
                    || !int.TryParse(fields[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var longitude)
                    || !int.TryParse(fields[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var latitude)
                    || longitude is < 24_000_000 or > 27_000_000 || latitude is < 53_000_000 or > 56_000_000)
                    continue;

                vehicles.Add(new(new(latitude / 1_000_000d, longitude / 1_000_000d),
                    fields[0] + " " + fields[1]));
            }

            _snapshot = vehicles;
            return _snapshot;

            ValueTask<string?> ReadLineAsync()
            {
#if NET6_0
                return new(reader.ReadLineAsync().WaitAsync(cancellationToken));
#else
                return reader.ReadLineAsync(cancellationToken);
#endif
            }
        }
        catch
        {
            _snapshot = [];
            throw;
        }
        finally
        {
            _refresh.Release();
        }
    }
}

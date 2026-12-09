namespace GMap.NET.Blazor;

public readonly record struct MapPosition(double Latitude, double Longitude);

public sealed record MapMarker(MapPosition Position, string Label);

/// <summary>A browser-accessible raster tile source with plain-text attribution.</summary>
public sealed record MapTileLayer(string UrlTemplate, string Attribution, int MaxZoom = 19,
    string? AttributionUrl = null)
{
    public int MinZoom { get; init; }
    public IReadOnlyList<string> OverlayUrlTemplates { get; init; } = Array.Empty<string>();

    public static MapTileLayer OpenStreetMap { get; } = new(
        "https://tile.openstreetmap.org/{z}/{x}/{y}.png", "© OpenStreetMap contributors",
        AttributionUrl: "https://www.openstreetmap.org/copyright");
}

namespace GMap.NET.Blazor;

public readonly record struct MapPosition(double Latitude, double Longitude);

public sealed record MapMarker(MapPosition Position, string Label);

public sealed record MapPath(string Label, IReadOnlyList<MapPosition> Points);

internal sealed record MapImageOverlay(string Url, MapPosition SouthWest, MapPosition NorthEast, double Opacity, string Label);

public sealed record MapArea(MapPosition First, MapPosition Second);

public sealed record MapViewport(MapPosition Center, int Zoom);

public sealed record MapTileRequest(string SourceId, int Zoom, int X, int Y);

public sealed record MapInteraction
{
    public MapPosition? CurrentMarker { get; init; }
    public bool CanDrag { get; init; } = true;
    public bool ShowGrid { get; init; }
    public MapArea? SelectedArea { get; init; }
    public IReadOnlyList<MapPath> Routes { get; init; } = Array.Empty<MapPath>();
    public IReadOnlyList<MapPath> Polygons { get; init; } = Array.Empty<MapPath>();
    public string? Animation { get; init; }
    public IReadOnlyList<MapPosition> AnimationPath { get; init; } = Array.Empty<MapPosition>();
    public string? LiveVehiclesUrl { get; init; }
    public string? CacheMode { get; init; }
}

/// <summary>A browser-accessible raster tile source with plain-text attribution.</summary>
public sealed record MapTileLayer(string UrlTemplate, string Attribution, int MaxZoom = 19,
    string? AttributionUrl = null)
{
    public int MinZoom { get; init; }
    public string Projection { get; init; } = "webMercator";
    public IReadOnlyList<string> OverlayUrlTemplates { get; init; } = Array.Empty<string>();
    public bool AllowOffline { get; init; }
    public string? TileSourceId { get; init; }
    public IReadOnlyList<string> OverlayTileSourceIds { get; init; } = Array.Empty<string>();

    internal bool HasTileSource(string id) => id == TileSourceId || OverlayTileSourceIds.Contains(id);

    public static MapTileLayer OpenStreetMap { get; } = new(
        "https://tile.openstreetmap.org/{z}/{x}/{y}.png", "© OpenStreetMap contributors",
        AttributionUrl: "https://www.openstreetmap.org/copyright");
}

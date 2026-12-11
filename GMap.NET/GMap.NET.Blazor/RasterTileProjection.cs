using GMap.NET.Geometry;
using GMap.NET.MapProviders;
using GMap.NET.Projections;

namespace GMap.NET.Blazor;

public static class RasterTileProjection
{
    private static readonly (long MinX, long MinY, long MaxX, long MaxY)[] LithuaniaGrid =
        CreateGrid(LKS94Projection.Instance);
    private static readonly (long MinX, long MinY, long MaxX, long MaxY)[] LithuaniaReliefGrid =
        CreateGrid(LKS94rProjection.Instance);

    public static string? GetId(GMapProvider provider)
    {
        var projection = provider.Projection;
        var id = projection switch
        {
            MercatorProjection => "webMercator",
            LKS94Projection => "lks94",
            LKS94rProjection => "lks94Relief",
            _ => null
        };
        return id != null && provider.Overlays.All(layer => ReferenceEquals(layer.Projection, projection))
            ? id : null;
    }

    public static bool ContainsTile(PureProjection projection, int zoom, int x, int y)
    {
        if (zoom is < 0 or > 30 || x < 0 || y < 0)
            return false;

        if (projection is MercatorProjection)
            return x < (1L << zoom) && y < (1L << zoom);

        var grid = projection switch
        {
            LKS94Projection => LithuaniaGrid,
            LKS94rProjection => LithuaniaReliefGrid,
            _ => null
        };
        if (grid is null || zoom >= grid.Length)
            return false;

        // The national grid is offset far from (0, 0). Allow nearby tiles for the viewport edges.
        var bounds = grid[zoom];
        return x >= bounds.MinX - 2 && x <= bounds.MaxX + 2 && y >= bounds.MinY - 2 && y <= bounds.MaxY + 2;
    }

    private static (long, long, long, long)[] CreateGrid(PureProjection projection)
    {
        var bounds = projection.Bounds;
        var points = new[]
        {
            bounds.LocationTopLeft, bounds.LocationRightBottom,
            new PointLatLng(bounds.Top, bounds.Right), new PointLatLng(bounds.Bottom, bounds.Left),
            new PointLatLng(bounds.Bottom, 24)
        };
        return Enumerable.Range(0, 13).Select(zoom =>
        {
            var tiles = points.Select(point =>
                projection.FromPixelToTileXY(projection.FromLatLngToPixel(point, zoom))).ToArray();
            return (tiles.Min(tile => tile.X), tiles.Min(tile => tile.Y),
                tiles.Max(tile => tile.X), tiles.Max(tile => tile.Y));
        }).ToArray();
    }
}

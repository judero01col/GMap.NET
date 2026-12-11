using GMap.NET.Geometry;
using GMap.NET.Services;

namespace GMap.NET.Blazor;

/// <summary>A line drawn through geographic coordinates in order.</summary>
public sealed record GMapRoute(IReadOnlyList<PointLatLng> Points, string Name = "")
{
    public GMapRoute(MapRoute route) : this(route.Points, route.Name ?? "")
    {
    }
}

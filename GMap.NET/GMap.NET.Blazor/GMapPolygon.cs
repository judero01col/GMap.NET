using GMap.NET.Geometry;

namespace GMap.NET.Blazor;

/// <summary>A closed, filled shape defined by geographic coordinates.</summary>
public sealed record GMapPolygon(IReadOnlyList<PointLatLng> Points, string Name = "");

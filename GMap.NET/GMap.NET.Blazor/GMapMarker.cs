using GMap.NET.Geometry;

namespace GMap.NET.Blazor;

/// <summary>A labeled point on a Blazor map.</summary>
public sealed record GMapMarker(PointLatLng Position, string Label = "");

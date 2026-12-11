using GMap.NET.Geometry;

namespace GMap.NET.Blazor;

/// <summary>A raster image positioned over geographic bounds.</summary>
public sealed record GMapImage(string Url, RectLatLng Bounds, double Opacity = 1, string Label = "");

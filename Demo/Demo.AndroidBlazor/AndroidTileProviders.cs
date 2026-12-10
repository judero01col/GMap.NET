using GMap.NET.MapProviders;

namespace Demo.AndroidBlazor;

internal static class AndroidTileProviders
{
    public static IReadOnlyList<TileOption> Options { get; } =
    new TileOption[]
    {
        new("OpenStreetMap", null),
        new("Google Maps", GMapProviders.GoogleMap),
        new("Google Satellite", GMapProviders.GoogleSatelliteMap),
        new("Bing Maps", GMapProviders.BingMap),
        new("Bing Satellite", GMapProviders.BingSatelliteMap),
        new("ArcGIS World Street", GMapProviders.ArcGIS_World_Street_Map),
        new("ArcGIS World Topo", GMapProviders.ArcGIS_World_Topo_Map)
    };

    internal sealed record TileOption(string Name, GMapProvider? Provider);
}

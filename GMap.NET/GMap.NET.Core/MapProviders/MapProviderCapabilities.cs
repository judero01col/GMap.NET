using System;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     Operations implemented by a map provider. Availability can depend on credentials and the upstream service.
    /// </summary>
    [Flags]
    public enum MapProviderCapabilities
    {
        None = 0,
        Tiles = 1 << 0,
        Directions = 1 << 1,
        Geocoding = 1 << 2,
        Routing = 1 << 3,
        SnapToRoads = 1 << 4,
        TrafficTiles = 1 << 5,
        PlacesSearch = 1 << 6,
        TrafficIncidents = 1 << 7,
        TrafficFlow = 1 << 8,

        /// <summary>
        ///     Any traffic data or traffic tile layer.
        /// </summary>
        Traffic = TrafficTiles | TrafficIncidents | TrafficFlow,

        /// <summary>
        ///     Every operation known to the library.
        /// </summary>
        All = Tiles | Directions | Geocoding | Routing | SnapToRoads | PlacesSearch | Traffic
    }
}

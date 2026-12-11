using GMap.NET.Geometry;
using GMap.NET.Controls;

namespace GMap.NET.Services
{
    /// <summary>
    ///     routing interface
    /// </summary>
    public interface RoutingProvider
    {
        /// <summary>
        ///     get route between two points
        /// </summary>
        MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways, bool walkingMode, int zoom);

        /// <summary>
        ///     get route between two points
        /// </summary>
        MapRoute GetRoute(string start, string end, bool avoidHighways, bool walkingMode, int zoom);
    }
}

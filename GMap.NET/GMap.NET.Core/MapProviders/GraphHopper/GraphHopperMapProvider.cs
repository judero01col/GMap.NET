using GMap.NET.Geometry;
using GMap.NET.Services;
using GMap.NET.Projections;
using System;
using System.Collections.Generic;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     GraphHopper's routing, geocoding and map-matching services. GraphHopper does not provide
    ///     raster tiles; choose a separate map layer explicitly when displaying these results.
    /// </summary>
    public sealed partial class GraphHopperMapProvider : GMapProvider, RoutingProvider,
        DirectionsProvider, GeocodingProvider, RoadsProvider, PlacesProvider<GraphHopperPlace>
    {
        public static readonly GraphHopperMapProvider Instance = new GraphHopperMapProvider();
        private const string ApiBase = "https://graphhopper.com/api/1";

        private GraphHopperMapProvider()
        {
            Copyright = "© GraphHopper © OpenStreetMap contributors";
            MaxZoom = null;
        }

        public override Guid Id { get; } = new Guid("FAACDE73-4B90-5AE6-BB4A-ADE4F3545559");
        public override string Name => "GraphHopper";
        public override PureProjection Projection => MercatorProjection.Instance;
        public override GMapProvider[] Overlays { get; } = new GMapProvider[0];
        public override MapProviderCapabilities Capabilities => MapProviderCapabilities.Directions |
            MapProviderCapabilities.Routing | MapProviderCapabilities.Geocoding |
            MapProviderCapabilities.SnapToRoads | MapProviderCapabilities.PlacesSearch;

        /// <summary>GraphHopper does not offer a raster tile API.</summary>
        public override PureImage GetTileImage(GPoint pos, int zoom) => null;

        public string ApiKey { get; set; } = string.Empty;

        private string AuthUrl(string path) => ApiBase + path + (path.Contains("?") ? "&" : "?") +
            "key=" + Uri.EscapeDataString(ApiKey.Trim());

        private static GeoCoderStatusCode GeocodingStatus(int code)
        {
            switch (code)
            {
                case 400: return GeoCoderStatusCode.INVALID_REQUEST;
                case 401:
                case 403: return GeoCoderStatusCode.REQUEST_DENIED;
                case 429: return GeoCoderStatusCode.OVER_QUERY_LIMIT;
                default: return GeoCoderStatusCode.ERROR;
            }
        }

        private static RouteStatusCode RoutingStatus(int code)
        {
            switch (code)
            {
                case 400: return RouteStatusCode.INVALID_REQUEST;
                case 401:
                case 403: return RouteStatusCode.REQUEST_DENIED;
                case 429: return RouteStatusCode.OVER_QUERY_LIMIT;
                default: return RouteStatusCode.ERROR;
            }
        }
    }

    public sealed class GraphHopperPlace : IMapPlace
    {
        internal GraphHopperPlace(string id, string name, string address, PointLatLng? location)
        {
            Id = id;
            DisplayName = name;
            FormattedAddress = address;
            Location = location;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
    }
}

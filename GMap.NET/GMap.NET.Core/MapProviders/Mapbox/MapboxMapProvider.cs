using GMap.NET.Geometry;
using System;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using GMap.NET.Projections;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     Mapbox raster tiles for streets or satellite imagery.
    /// </summary>
    public abstract partial class MapboxMapProvider : GMapProvider
    {
        private const string ApiBase = "https://api.mapbox.com";
        private const string SatelliteTileset = "/v4/mapbox.satellite";

        public static readonly MapboxMapProvider Streets = new StreetsProvider();

        public static readonly MapboxMapProvider Satellite = new SatelliteProvider();

        private readonly string _tilePath;
        private readonly string _metadataPath;
        private volatile string _tokenQuery;
        private volatile string _accessToken;

        private MapboxMapProvider(string name, string tilePath, string attribution, string metadataPath = null)
        {
            Name = name;
            _tilePath = tilePath;
            _metadataPath = metadataPath;
            Copyright = attribution;
            MaxZoom = 22;
            BypassCache = true;
            Overlays = new GMapProvider[] { this };
        }

        public override string Name { get; }
        public override PureProjection Projection => MercatorProjection.Instance;
        public override GMapProvider[] Overlays { get; }

        /// <summary>
        ///     Sets the token and loads Satellite attribution when applicable. Call before selecting the map provider.
        /// </summary>
        public void Configure(string accessToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                throw new ArgumentException("A Mapbox access token is required.", nameof(accessToken));
            }

            var tokenQuery = "?access_token=" + Uri.EscapeDataString(accessToken.Trim());
            if (_metadataPath != null)
            {
                var metadata = JObject.Parse(GetContentUsingHttp(ApiBase + _metadataPath + tokenQuery));
                var attribution = WebUtility.HtmlDecode(
                    Regex.Replace((string)metadata["attribution"] ?? "", "<[^>]+>", "")).Trim();
                var minZoom = (int?)metadata["minzoom"] ?? 0;
                var maxZoom = (int?)metadata["maxzoom"] ?? 22;
                if (string.IsNullOrWhiteSpace(attribution) || minZoom < 0 || maxZoom < minZoom || maxZoom > 30)
                {
                    throw new InvalidOperationException("Invalid Mapbox Satellite tile metadata.");
                }

                Copyright = attribution;
                MinZoom = minZoom;
                MaxZoom = maxZoom;
            }

            _accessToken = accessToken.Trim();
            _tokenQuery = tokenQuery;
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            var tokenQuery = _tokenQuery;
            if (tokenQuery == null || zoom < MinZoom || zoom > MaxZoom)
            {
                return null;
            }

            var path = string.Format(CultureInfo.InvariantCulture, _tilePath, zoom, pos.X, pos.Y);
            return GetTileImageUsingHttp(ApiBase + path + tokenQuery);
        }

        protected override void InitializeWebRequest(WebRequest request)
        {
            if (request is HttpWebRequest http)
            {
                http.AllowAutoRedirect = false;
            }
        }

        private sealed class StreetsProvider : MapboxMapProvider
        {
            public StreetsProvider() : base("Mapbox Streets",
                "/styles/v1/mapbox/streets-v12/tiles/256/{0}/{1}/{2}.png", "© Mapbox © OpenStreetMap contributors")
            {
            }

            public override Guid Id { get; } = new Guid("b3cac2dd-ae29-4789-8431-88222789ac77");
        }

        private sealed class SatelliteProvider : MapboxMapProvider
        {
            public SatelliteProvider() : base("Mapbox Satellite",
                SatelliteTileset + "/{0}/{1}/{2}.jpg90", "© Mapbox", SatelliteTileset + ".json")
            {
            }

            public override Guid Id { get; } = new Guid("9e81d04f-e271-4dba-8327-e6bb95b8ec8c");
        }
    }
}

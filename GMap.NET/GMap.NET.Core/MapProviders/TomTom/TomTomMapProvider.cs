using GMap.NET.Geometry;
using System;
using System.Globalization;
using System.Net;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     TomTom Orbis Map Display API raster tiles.
    /// </summary>
    public abstract partial class TomTomMapProvider : GMapProvider
    {
        private const string TileBase = "https://api.tomtom.com/maps/orbis/display/";

        public static readonly TomTomMapProvider Streets = new StreetsProvider();
        public static readonly TomTomMapProvider Satellite = new SatelliteProvider();

        private readonly string _tilePath;
        private volatile string _apiKey;

        private TomTomMapProvider(string name, string tilePath, int maxZoom, string attribution)
        {
            Name = name;
            _tilePath = tilePath;
            MaxZoom = maxZoom;
            Copyright = attribution;
            BypassCache = true;
            Overlays = new GMapProvider[] { this };
        }

        public override string Name { get; }
        public override PureProjection Projection => MercatorProjection.Instance;
        public override GMapProvider[] Overlays { get; }

        /// <summary>
        ///     Sets the API key for this layer before the map requests tiles.
        /// </summary>
        public void Configure(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new ArgumentException("A TomTom API key is required.", nameof(apiKey));
            }

            _apiKey = apiKey.Trim();
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            if (_apiKey == null || zoom < MinZoom || zoom > MaxZoom)
            {
                return null;
            }

            return GetTileImageUsingHttp(TileBase + string.Format(CultureInfo.InvariantCulture, _tilePath,
                zoom, pos.X, pos.Y));
        }

        protected override void InitializeWebRequest(WebRequest request)
        {
            if (request is HttpWebRequest http)
            {
                http.AllowAutoRedirect = false;
            }

            request.Headers.Set("TomTom-Api-Key", _apiKey);
            request.Headers.Set("TomTom-Api-Version", "2");

            if (this == Streets)
            {
                var language = LanguageStr;
                switch (language)
                {
                    case "zh-CN":
                        language = "zh-Hans";
                        break;
                    case "zh-TW":
                        language = "zh-Hant";
                        break;
                    case "iw":
                        language = "he";
                        break;
                    case "en-AU":
                    case "en-GB":
                        language = "en";
                        break;
                    case "pt-BR":
                    case "pt-PT":
                        language = "pt";
                        break;
                }
                request.Headers.Set("Accept-Language", language);
            }
        }

        private sealed class StreetsProvider : TomTomMapProvider
        {
            public StreetsProvider() : base("TomTom Orbis Streets",
                "raster/tile/{0}/{1}/{2}?style=street-light&tileSize=256", 22, "© TomTom © OpenStreetMap")
            {
            }

            public override Guid Id { get; } = new Guid("52cb039d-d5db-4ac5-96e5-f69af38dbbea");
        }

        private sealed class SatelliteProvider : TomTomMapProvider
        {
            public SatelliteProvider() : base("TomTom Orbis Satellite",
                "satellite/tile/{0}/{1}/{2}", 19, "© TomTom © Vantor")
            {
            }

            public override Guid Id { get; } = new Guid("c745c76b-7aa3-48d7-b062-7ac4c4aed5d5");
        }
    }
}

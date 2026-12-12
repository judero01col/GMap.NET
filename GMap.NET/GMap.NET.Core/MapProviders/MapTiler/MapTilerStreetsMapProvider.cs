using GMap.NET.Geometry;
using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using GMap.NET.Projections;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     MapTiler Cloud Streets raster tiles.
    /// </summary>
    public sealed partial class MapTilerStreetsMapProvider : GMapProvider
    {
        private const string Host = "api.maptiler.com";
        private const string TileJsonUrl = "https://" + Host + "/maps/streets-v4/256/tiles.json";

        public static readonly MapTilerStreetsMapProvider Instance = new MapTilerStreetsMapProvider();

        private volatile string _tileTemplate;
        private volatile string _apiKey;

        private MapTilerStreetsMapProvider()
        {
            Overlays = new GMapProvider[] { this };
            BypassCache = true;
        }

        public override Guid Id { get; } = new Guid("6489c995-a030-462e-a055-9be7ef1da036");
        public override string Name => "MapTiler Streets";
        public override PureProjection Projection => MercatorProjection.Instance;
        public override GMapProvider[] Overlays { get; }

        /// <summary>
        ///     Loads the tile template, zoom levels, and attribution. Call before assigning this provider to a map.
        /// </summary>
        public void Configure(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new ArgumentException("A MapTiler Cloud API key is required.", nameof(apiKey));
            }

            var keyParameter = "key=" + Uri.EscapeDataString(apiKey);
            var metadata = JObject.Parse(GetContentUsingHttp(TileJsonUrl + "?" + keyParameter));
            var tiles = metadata["tiles"] as JArray;
            if (tiles == null || ((string)metadata["scheme"] ?? "xyz") != "xyz")
            {
                throw new InvalidOperationException("MapTiler did not return an XYZ tile template.");
            }

            var template = tiles.Values<string>().FirstOrDefault(IsSupportedTemplate);
            var attribution = WebUtility.HtmlDecode(Regex.Replace((string)metadata["attribution"] ?? "", "<[^>]+>", ""));
            var minZoom = (int?)metadata["minzoom"] ?? 0;
            var maxZoom = (int?)metadata["maxzoom"] ?? 22;
            if (template == null || string.IsNullOrWhiteSpace(attribution) ||
                minZoom < 0 || maxZoom < minZoom || maxZoom > 30)
            {
                throw new InvalidOperationException("Invalid MapTiler Streets tile metadata.");
            }

            if (!Regex.IsMatch(template, @"[?&]key="))
            {
                template += (template.Contains("?") ? "&" : "?") + keyParameter;
            }

            MinZoom = minZoom;
            MaxZoom = maxZoom;
            Copyright = attribution.Trim();
            _apiKey = apiKey.Trim();
            _tileTemplate = template;
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            var template = _tileTemplate;
            if (template == null || zoom < MinZoom || zoom > MaxZoom)
            {
                return null;
            }

            return GetTileImageUsingHttp(template.Replace("{z}", zoom.ToString(CultureInfo.InvariantCulture))
                .Replace("{x}", pos.X.ToString(CultureInfo.InvariantCulture))
                .Replace("{y}", pos.Y.ToString(CultureInfo.InvariantCulture)));
        }

        protected override void InitializeWebRequest(WebRequest request)
        {
            if (request is HttpWebRequest http)
            {
                http.AllowAutoRedirect = false;
            }
        }

        private static bool IsSupportedTemplate(string template)
        {
            return template != null && template.Contains("{z}") && template.Contains("{x}") && template.Contains("{y}") &&
                Uri.TryCreate(template, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
                uri.Host == Host && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
                (uri.AbsolutePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                 uri.AbsolutePath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase));
        }
    }
}

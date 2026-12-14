using GMap.NET.Geometry;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using GMap.NET.Projections;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    /// <summary>
    /// Base class for Azure Map providers
    /// </summary>
    public abstract partial class AzureMapProviderBase : GMapProvider
    {
        private static readonly Dictionary<string, string> TileLanguages =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["ar"] = "ar",
                ["bg"] = "bg-BG",
                ["cs"] = "cs-CZ",
                ["da"] = "da-DK",
                ["de"] = "de-DE",
                ["el"] = "el-GR",
                ["en-AU"] = "en-AU",
                ["en-GB"] = "en-GB",
                ["es"] = "es-ES",
                ["fi"] = "fi-FI",
                ["fr"] = "fr-FR",
                ["hu"] = "hu-HU",
                ["id"] = "id-ID",
                ["it"] = "it-IT",
                ["ko"] = "ko-KR",
                ["lt"] = "lt-LT",
                ["lv"] = "lv-LV",
                ["nl"] = "nl-NL",
                ["no"] = "nb-NO",
                ["pl"] = "pl-PL",
                ["pt-BR"] = "pt-BR",
                ["pt"] = "pt-PT",
                ["pt-PT"] = "pt-PT",
                ["ro"] = "ro-RO",
                ["ru"] = "ru-RU",
                ["sk"] = "sk-SK",
                ["sl"] = "sl-SI",
                ["sv"] = "sv-SE",
                ["th"] = "th-TH",
                ["tr"] = "tr-TR",
                ["zh-CN"] = "zh-Hans-CN",
                ["zh-TW"] = "zh-Hant-TW",
            };

        private string _subscriptionKey;
        private string _language;

        /// <summary>
        /// Azure Maps subscription key. When it is empty the key is left out of the tile Uri, so a request factory
        /// can supply it as a header instead.
        /// </summary>
        public string SubscriptionKey
        {
            get
            {
                if (!string.IsNullOrEmpty(_subscriptionKey))
                {
                    return _subscriptionKey;
                }

                // Resolve the shared key for every request so key rotation reaches all layers.
                return AzureMapProvider.Instance._subscriptionKey;
            }
            set { _subscriptionKey = value; }
        }

        /// <summary>
        /// Azure Maps API version
        /// </summary>
        public string ApiVersion { get; set; } = "2024-04-01";

        /// <summary>
        /// Azure Maps base URL
        /// </summary>
        protected const string BaseUrl = "https://atlas.microsoft.com";

        /// <summary>
        /// Explicit Azure Maps language (IETF language tag). When unset, labeled tiles
        /// use the global map language and Azure services keep their default language.
        /// </summary>
        public new string Language
        {
            get => _language ?? "en-US";
            set => _language = value;
        }

        /// <summary>
        /// View parameter for geopolitically disputed regions
        /// </summary>
        public string View { get; set; } = "Unified";

        /// <summary>
        /// Tile size (256 or 512 pixels)
        /// </summary>
        public int TileSize { get; set; } = 256;

        public AzureMapProviderBase()
        {
            MaxZoom = 22;
            RefererUrl = "https://atlas.microsoft.com/";
            Copyright = "© Microsoft Corporation";
        }

        public override Guid Id
        {
            get
            {
                throw new NotImplementedException("Must be implemented in derived class");
            }
        }

        public override string Name
        {
            get
            {
                throw new NotImplementedException("Must be implemented in derived class");
            }
        }

        public override PureProjection Projection
        {
            get { return MercatorProjection.Instance; }
        }

        GMapProvider[] _overlays;

        public override GMapProvider[] Overlays
        {
            get
            {
                if (_overlays == null)
                {
                    _overlays = new GMapProvider[] { this };
                }

                return _overlays;
            }
        }

        /// <summary>
        /// Gets the tileset ID for the specific provider
        /// </summary>
        protected abstract string TilesetId { get; }

        /// <summary>
        /// Builds the tile URL for Azure Maps
        /// </summary>
        /// <param name="pos">Tile position</param>
        /// <param name="zoom">Zoom level</param>
        /// <returns>Complete tile URL</returns>
        protected string BuildTileUrl(GPoint pos, int zoom)
        {
            var url = FormattableString.Invariant(
                $"{BuildRenderUrl("tile", zoom)}&x={pos.X}&y={pos.Y}&tileSize={TileSize}");

            var language = _language;
            if (language == null && (TilesetId == "microsoft.base.road" ||
                                     TilesetId == "microsoft.base.darkgrey" ||
                                     TilesetId == "microsoft.base.hybrid.road"))
            {
                TileLanguages.TryGetValue(LanguageStr, out language);
            }

            if (!string.IsNullOrEmpty(language) && language != "en-US")
            {
                url += "&language=" + Uri.EscapeDataString(language);
            }

            if (!string.IsNullOrEmpty(View) && View != "Unified")
            {
                url += "&view=" + Uri.EscapeDataString(View);
            }

            return AddSubscriptionKey(url);
        }

        /// <summary>
        /// Gets the plain-text map data attribution for this tileset in the given viewport.
        /// </summary>
        public string GetAttribution(RectLatLng bounds, int zoom)
        {
            var extent = string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}",
                bounds.Left, bounds.Bottom, bounds.Right, bounds.Top);
            var url = AddSubscriptionKey(BuildRenderUrl("attribution", zoom) + "&bounds=" + extent);
            var response = JObject.Parse(GetContentUsingHttp(url));
            var copyrights = response["copyrights"] as JArray;
            return copyrights == null ? string.Empty : string.Join(" | ",
                copyrights.Values<string>().Select(value => WebUtility.HtmlDecode(Regex.Replace(value, "<[^>]*>", ""))));
        }

        private string BuildRenderUrl(string operation, int zoom)
        {
            return FormattableString.Invariant(
                $"{BaseUrl}/map/{operation}?api-version={Uri.EscapeDataString(ApiVersion)}&tilesetId={Uri.EscapeDataString(TilesetId)}&zoom={zoom}");
        }

        private string AddSubscriptionKey(string url)
        {
            var key = SubscriptionKey;
            return string.IsNullOrEmpty(key) ? url : url + "&subscription-key=" + Uri.EscapeDataString(key);
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            if (zoom < MinZoom || zoom > MaxZoom)
            {
                return null;
            }

            string url = BuildTileUrl(pos, zoom);
            return GetTileImageUsingHttp(url);
        }
    }

    /// <summary>
    /// Azure Map Road provider
    /// </summary>
    public class AzureMapProvider : AzureMapProviderBase
    {
        public static readonly AzureMapProvider Instance;

        static AzureMapProvider()
        {
            Instance = new AzureMapProvider();
        }

        public override Guid Id
        {
            get { return new Guid("4A8B2F3E-8C7D-4E5F-9A1B-2C3D4E5F6A7B"); }
        }

        public override string Name
        {
            get { return "AzureMaps"; }
        }

        protected override string TilesetId
        {
            get { return "microsoft.base.road"; }
        }

        AzureMapProvider()
        {
        }
    }
}

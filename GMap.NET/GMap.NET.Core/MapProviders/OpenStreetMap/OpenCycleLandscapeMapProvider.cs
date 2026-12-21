using GMap.NET.Geometry;
using System;
using System.Globalization;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     Thunderforest Landscape raster tiles.
    /// </summary>
    public class OpenCycleLandscapeMapProvider : OpenStreetMapProviderBase
    {
        private const string HostedUrlFormat = "https://{0}.tile.hosted.thunderforest.com/landscape/{1}/{2}/{3}.png";
        private const string ApiUrlFormat = "https://api.thunderforest.com/landscape/{0}/{1}/{2}.png?apikey={3}";

        public static readonly OpenCycleLandscapeMapProvider Instance;

        OpenCycleLandscapeMapProvider()
        {
            Copyright = "Maps © Thunderforest, Data © OpenStreetMap contributors";
        }

        static OpenCycleLandscapeMapProvider()
        {
            Instance = new OpenCycleLandscapeMapProvider();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get;
        } = new Guid("BDBAA939-6597-4D87-8F4F-261C49E35F56");

        public override string Name
        {
            get;
        } = "OpenCycleLandscapeMap";

        /// <summary>
        ///     Optional Thunderforest API key. When omitted, tiles are loaded from the hosted endpoint.
        /// </summary>
        public string ApiKey { get; set; }

        GMapProvider[] _overlays;

        public override GMapProvider[] Overlays
        {
            get
            {
                if (_overlays == null)
                {
                    _overlays = new GMapProvider[] {this};
                }

                return _overlays;
            }
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            string apiKey = ApiKey;
            string url = string.IsNullOrWhiteSpace(apiKey)
                ? string.Format(CultureInfo.InvariantCulture, HostedUrlFormat,
                    ServerLetters[GetServerNum(pos, ServerLetters.Length)], zoom, pos.X, pos.Y)
                : string.Format(CultureInfo.InvariantCulture, ApiUrlFormat,
                    zoom, pos.X, pos.Y, Uri.EscapeDataString(apiKey.Trim()));

            return GetTileImageUsingHttp(url);
        }

        #endregion
    }
}

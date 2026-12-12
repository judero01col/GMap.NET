using GMap.NET.Geometry;
using System;
using System.Globalization;
using System.Net;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     Stadia Maps raster tiles for Stamen styles.
    /// </summary>
    public abstract partial class StadiaMapProvider : GMapProvider
    {
        private const string TileBase = "https://tiles.stadiamaps.com/tiles/";
        private const string StamenAttribution = "© Stadia Maps © Stamen Design © OpenStreetMap";

        public static readonly StadiaMapProvider StamenToner = new TonerProvider();
        public static readonly StadiaMapProvider StamenTerrain = new TerrainProvider();
        public static readonly StadiaMapProvider StamenWatercolor = new WatercolorProvider();

        private readonly string _style;
        private readonly string _format;
        private volatile string _authorization;

        private StadiaMapProvider(string name, string style, string format, int maxZoom, string attribution)
        {
            Name = name;
            _style = style;
            _format = format;
            MaxZoom = maxZoom;
            Copyright = attribution;
            BypassCache = true;
            Overlays = new GMapProvider[] { this };
        }

        public override string Name { get; }
        public override PureProjection Projection => MercatorProjection.Instance;
        public override GMapProvider[] Overlays { get; }

        /// <summary>
        ///     Sets the key used to request tiles for this style.
        /// </summary>
        public void Configure(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new ArgumentException("A Stadia Maps API key is required.", nameof(apiKey));
            }

            _authorization = "Stadia-Auth " + apiKey.Trim();
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            if (_authorization == null || zoom < MinZoom || zoom > MaxZoom)
            {
                return null;
            }

            var url = string.Format(CultureInfo.InvariantCulture, "{0}{1}/{2}/{3}/{4}.{5}",
                TileBase, _style, zoom, pos.X, pos.Y, _format);
            return GetTileImageUsingHttp(url);
        }

        protected override void InitializeWebRequest(WebRequest request)
        {
            if (request is HttpWebRequest http)
            {
                http.AllowAutoRedirect = false;
            }

            request.Headers.Set(HttpRequestHeader.Authorization, _authorization);
        }

        private sealed class TonerProvider : StadiaMapProvider
        {
            public TonerProvider() : base("Stadia Stamen Toner", "stamen_toner", "png", 20,
                StamenAttribution + " © OpenMapTiles")
            {
            }

            public override Guid Id { get; } = new Guid("f42f24ba-56c2-473c-9033-e67ed060c9da");
        }

        private sealed class TerrainProvider : StadiaMapProvider
        {
            public TerrainProvider() : base("Stadia Stamen Terrain", "stamen_terrain", "png", 20,
                StamenAttribution + " © OpenMapTiles")
            {
            }

            public override Guid Id { get; } = new Guid("4f879f83-f8d8-4f65-9565-c91099733652");
        }

        private sealed class WatercolorProvider : StadiaMapProvider
        {
            public WatercolorProvider() : base("Stadia Stamen Watercolor", "stamen_watercolor", "jpg", 16,
                StamenAttribution)
            {
            }

            public override Guid Id { get; } = new Guid("2569af40-0b03-4457-9e87-52c9d2bc7585");
        }
    }
}

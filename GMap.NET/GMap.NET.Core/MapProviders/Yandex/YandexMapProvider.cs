using GMap.NET.Geometry;
using System;
using System.Globalization;
using GMap.NET.Internals;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    public abstract class YandexMapProviderBase : GMapProvider
    {
        #region GMapProvider Members

        public override Guid Id
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        public override string Name
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        public override PureProjection Projection
        {
            get
            {
                return MercatorProjectionYandex.Instance;
            }
        }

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
            throw new NotImplementedException();
        }

        #endregion

        protected string Version = "4.6.9";

        public readonly string Server /*d{'_'}b*/ = /*{^_^}*/
            Stuff.GString /*{"_"}*/( /* ;}~ */"MECxW6okUK3Ir7a9ue/vIA==" /* ;}~ */);

        public readonly string ServerRu /*d{'_'}b*/ = /*{^_^}*/
            Stuff.GString /*{"_"}*/( /* ;}~ */"MECxW6okUK0FRlRPbF0BQg==" /* ;}~ */);

        public readonly string ServerCom /*d{'_'}b*/ = /*{^_^}*/
            Stuff.GString /*{"_"}*/( /* ;}~ */"MECxW6okUK2JNHOW5AuimA==" /* ;}~ */);
    }

    /// <summary>
    ///     YenduxMap provider
    /// </summary>
    public partial class YandexMapProvider : YandexMapProviderBase
    {
        public static readonly YandexMapProvider Instance;
        private string _apiKey = string.Empty;

        YandexMapProvider()
        {
            MaxZoom = 20;
            BypassCache = true;
            Copyright = "© Yandex";
        }

        static YandexMapProvider()
        {
            Instance = new YandexMapProvider();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get;
        } = new Guid("82DC969D-0491-40F3-8C21-4D90B67F47EB");

        public override string Name
        {
            get;
        } = "YandexMap";

        public override PureProjection Projection => MercatorProjection.Instance;

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            var key = _apiKey;
            if (key.Length == 0 || zoom < 0 || zoom > 20)
            {
                return null;
            }

            var language = LanguageStr?.Replace('-', '_');
            switch (language)
            {
                case "ru": language = "ru_RU"; break;
                case "uk": language = "uk_UA"; break;
                case "tr": language = "tr_TR"; break;
                case "ru_RU":
                case "en_RU":
                case "en_US":
                case "uk_UA":
                case "ru_UA":
                case "tr_TR":
                    break;
                default: language = "en_US"; break;
            }

            var url = string.Format(CultureInfo.InvariantCulture,
                "https://tiles.api-maps.yandex.ru/v1/tiles/?apikey={0}&lang={1}&x={2}&y={3}&z={4}&l=map&projection=web_mercator&maptype=map",
                Uri.EscapeDataString(key), language, pos.X, pos.Y, zoom);
            return GetTileImageUsingHttp(url);
        }

        #endregion

        /// <summary>
        ///     Sets the API key for this layer before the map requests tiles.
        /// </summary>
        public void Configure(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new ArgumentException("A Yandex API key is required.", nameof(apiKey));
            }

            _apiKey = apiKey.Trim();
        }
    }
}

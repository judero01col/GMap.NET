using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using GMap.NET.Internals;
using GMap.NET.Projections;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using GMap.NET.Internals.Caching;

namespace GMap.NET.MapProviders
{
    public abstract partial class GoogleMapProviderBase : GMapProvider, RoutingProvider, GeocodingProvider, DirectionsProvider,
        RoadsProvider
    {
        public GoogleMapProviderBase()
        {
            MaxZoom = null;
            RefererUrl = string.Format("https://maps.{0}/", Server);
            Copyright = string.Format("©{0} Google - Map data ©{0} Tele Atlas, Imagery ©{0} TerraMetrics",
                DateTime.Today.Year);
        }

        public readonly string ServerAPIs /* ;}~~ */ = Stuff.GString( /*{^_^}*/"9gERyvblybF8iMuCt/LD6w==" /*d{'_'}b*/);
        public readonly string Server /* ;}~~~~ */ = Stuff.GString( /*{^_^}*/"gosr2U13BoS+bXaIxt6XWg==" /*d{'_'}b*/);
        public readonly string ServerChina /* ;}~ */ = Stuff.GString( /*{^_^}*/"gosr2U13BoTEJoJJuO25gQ==" /*d{'_'}b*/);
        public readonly string ServerKorea /* ;}~~ */ = Stuff.GString( /*{^_^}*/"8ZVBOEsBinzi+zmP7y7pPA==" /*d{'_'}b*/);
        public readonly string ServerKoreaKr /* ;}~ */ = Stuff.GString( /*{^_^}*/"gosr2U13BoQyz1gkC4QLfg==" /*d{'_'}b*/);

        public string SecureWord = "Galileo";

        /// <summary>
        ///     Your application's API key, obtained from the Google Developers Console.
        ///     This key identifies your application for purposes of quota management.
        ///     Must provide either API key or Maps for Work credentials.
        /// </summary>
        public string ApiKey = string.Empty;

        private JObject PostGoogleMapsJson(string url, string apiKey, string fieldMask, JObject body)
        {
            var response = GetContentUsingHttp(url, body.ToString(Formatting.None), request =>
            {
                if (request is HttpWebRequest httpRequest)
                {
                    httpRequest.AllowAutoRedirect = false;
                }

                request.Headers.Set("X-Goog-Api-Key", apiKey);
                request.Headers.Set("X-Goog-FieldMask", fieldMask);
            });
            return JObject.Parse(response);
        }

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
                return MercatorProjection.Instance;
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

        public bool TryCorrectVersion = true;
        static bool _init;

        public override void OnInitialized()
        {
            if (!_init && TryCorrectVersion)
            {
                string url =
                    string.Format(
                        "https://maps.{0}/maps/api/js?client=google-maps-lite&libraries=search&language=en&region=",
                        ServerAPIs);
                try
                {
                    string html = GMaps.Instance.UseUrlCache
                        ? Cache.Instance.GetContent(url, CacheType.UrlCache, TimeSpan.FromHours(TTLCache))
                        : string.Empty;

                    bool fetched = string.IsNullOrEmpty(html);
                    if (fetched)
                    {
                        html = GetContentUsingHttp(url);
                    }

                    if (!string.IsNullOrEmpty(html))
                    {
                        #region -- match versions --

                        // did we find the versions we need? if not, retry later rather than use the stale defaults
                        // (a stale satellite version is what makes Hybrid blurry and Satellite error out)
                        bool mapMatched = false;
                        bool satelliteMatched = false;

                        var reg = new Regex(string.Format(@"https?://mts?\d\.{0}/maps/vt\?lyrs=m@(\d+)", Regex.Escape(Server)),
                            RegexOptions.IgnoreCase);
                        var mat = reg.Match(html);

                        if (mat.Success)
                        {
                            var gc = mat.Groups;
                            int count = gc.Count;

                            if (count > 0)
                            {
                                mapMatched = true;
                                string ver = string.Format("m@{0}", gc[1].Value);
                                string old = GMapProviders.GoogleMap.Version;

                                GMapProviders.GoogleMap.Version = ver;
                                GMapProviders.GoogleChinaMap.Version = ver;

                                string verh = string.Format("h@{0}", gc[1].Value);
                                string oldh = GMapProviders.GoogleHybridMap.Version;

                                GMapProviders.GoogleHybridMap.Version = verh;
                                GMapProviders.GoogleChinaHybridMap.Version = verh;
#if DEBUG
                                Debug.WriteLine("GMapProviders.GoogleMap.Version: " + ver + ", " +
                                                (ver == old ? "OK" : "old: " + old + ", consider updating source"));
                                Debug.WriteLine("GMapProviders.GoogleHybridMap.Version: " + verh + ", " +
                                                (verh == oldh ? "OK" : "old: " + oldh + ", consider updating source"));

                                if (Debugger.IsAttached && ver != old)
                                {
                                    Thread.Sleep(1111);
                                }
#endif
                            }
                        }

                        reg = new Regex(string.Format(@"https?://khms?\d\.{0}/kh\?v=(\d+)", Regex.Escape(Server)),
                            RegexOptions.IgnoreCase);
                        mat = reg.Match(html);

                        if (mat.Success)
                        {
                            var gc = mat.Groups;
                            int count = gc.Count;

                            if (count > 0)
                            {
                                satelliteMatched = true;
                                string ver = gc[1].Value;
                                string old = GMapProviders.GoogleSatelliteMap.Version;

                                GMapProviders.GoogleSatelliteMap.Version = ver;
                                GMapProviders.GoogleKoreaSatelliteMap.Version = ver;
                                GMapProviders.GoogleChinaSatelliteMap.Version = "s@" + ver;
#if DEBUG
                                Debug.WriteLine("GMapProviders.GoogleSatelliteMap.Version: " + ver + ", " +
                                                (ver == old ? "OK" : "old: " + old + ", consider updating source"));
                                if (Debugger.IsAttached && ver != old)
                                {
                                    Thread.Sleep(1111);
                                }
#endif
                            }
                        }

                        reg = new Regex(string.Format(@"https?://mts?\d\.{0}/maps/vt\?lyrs=t@(\d+),r@(\d+)", Regex.Escape(Server)),
                            RegexOptions.IgnoreCase);
                        mat = reg.Match(html);

                        if (mat.Success)
                        {
                            var gc = mat.Groups;
                            int count = gc.Count;

                            if (count > 1)
                            {
                                string ver = string.Format("t@{0},r@{1}", gc[1].Value, gc[2].Value);
                                string old = GMapProviders.GoogleTerrainMap.Version;

                                GMapProviders.GoogleTerrainMap.Version = ver;
                                GMapProviders.GoogleChinaTerrainMap.Version = ver;
#if DEBUG
                                Debug.WriteLine("GMapProviders.GoogleTerrainMap.Version: " + ver + ", " +
                                                (ver == old ? "OK" : "old: " + old + ", consider updating source"));

                                if (Debugger.IsAttached && ver != old)
                                {
                                    Thread.Sleep(1111);
                                }
#endif
                            }
                        }

                        #endregion

                        // only stop retrying once we've got the versions we need
                        if (mapMatched && satelliteMatched)
                        {
                            _init = true;
                            if (fetched && GMaps.Instance.UseUrlCache)
                            {
                                Cache.Instance.SaveContent(url, CacheType.UrlCache, html);
                            }
                        }
                        else
                        {
                            IsInitialized = false;
                        }
                    }
                    else
                    {
                        IsInitialized = false;
                    }
                }
                catch (Exception ex)
                {
                    IsInitialized = _init;
                    Debug.WriteLine("TryCorrectGoogleVersions failed: " + ex.ToString());
                }
            }
        }

        internal void GetSecureWords(GPoint pos, out string sec1, out string sec2)
        {
            sec1 = string.Empty; // after &x=...
            sec2 = string.Empty; // after &zoom=...
            int seclen = (int)(pos.X * 3 + pos.Y) % 8;
            sec2 = SecureWord.Substring(0, seclen);

            if (pos.Y >= 10000 && pos.Y < 100000)
            {
                sec1 = Sec1;
            }
        }

        static readonly string Sec1 = "&s=";

        #region GeocodingProvider Members

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            return GetLatLngFromGeocoderUrl(MakeGeocoderUrl(keywords, LanguageStr), out pointList);
        }

        public PointLatLng? GetPoint(string keywords, out GeoCoderStatusCode status)
        {
            List<PointLatLng> pointList;
            status = GetPoints(keywords, out pointList);
            return pointList != null && pointList.Count > 0 ? pointList[0] : (PointLatLng?)null;
        }

        /// <summary>
        ///     NotImplemented
        /// </summary>
        /// <param name="placemark"></param>
        /// <param name="pointList"></param>
        /// <returns></returns>
        public GeoCoderStatusCode GetPoints(Placemark placemark, out List<PointLatLng> pointList)
        {
            throw new NotImplementedException("use GetPoints(string keywords...");
        }

        /// <summary>
        ///     NotImplemented
        /// </summary>
        /// <param name="placemark"></param>
        /// <param name="status"></param>
        /// <returns></returns>
        public PointLatLng? GetPoint(Placemark placemark, out GeoCoderStatusCode status)
        {
            throw new NotImplementedException("use GetPoint(string keywords...");
        }

        public GeoCoderStatusCode GetPlacemarks(PointLatLng location, out List<Placemark> placemarkList)
        {
            return GetPlacemarkFromReverseGeocoderUrl(MakeReverseGeocoderUrl(location, LanguageStr), out placemarkList);
        }

        public Placemark? GetPlacemark(PointLatLng location, out GeoCoderStatusCode status)
        {
            List<Placemark> pointList;
            status = GetPlacemarks(location, out pointList);
            return pointList != null && pointList.Count > 0 ? pointList[0] : (Placemark?)null;
        }

        #region -- internals --

        // The Coogle Geocoding API: http://tinyurl.com/cdlj889

        string MakeGeocoderUrl(string keywords, string language)
        {
            return string.Format(CultureInfo.InvariantCulture,
                GeocoderUrlFormat,
                ServerAPIs,
                Uri.EscapeDataString(keywords).Replace(' ', '+'),
                language);
        }

        string MakeReverseGeocoderUrl(PointLatLng pt, string language)
        {
            return string.Format(CultureInfo.InvariantCulture,
                ReverseGeocoderUrlFormat,
                ServerAPIs,
                pt.Lat,
                pt.Lng,
                language);
        }

        GeoCoderStatusCode GetLatLngFromGeocoderUrl(string url, out List<PointLatLng> pointList)
        {
            var status = GeoCoderStatusCode.UNKNOWN_ERROR;

            pointList = null;

            try
            {
                string geo = GMaps.Instance.UseGeocoderCache
                    ? Cache.Instance.GetContent(url, CacheType.GeocoderCache, TimeSpan.FromHours(TTLCache))
                    : string.Empty;

                bool cache = false;

                if (string.IsNullOrEmpty(geo))
                {
                    string urls = url;

                    // Must provide either API key or Maps for Work credentials.
                    if (!string.IsNullOrEmpty(ClientId))
                    {
                        urls = GetSignedUri(url);
                    }
                    else if (!string.IsNullOrEmpty(ApiKey))
                    {
                        urls += "&key=" + ApiKey;
                    }

                    geo = GetContentUsingHttp(urls);

                    if (!string.IsNullOrEmpty(geo))
                    {
                        cache = true;
                    }
                }

                if (!string.IsNullOrEmpty(geo))
                {
                    var geoResult = JsonConvert.DeserializeObject<StrucGeocode>(geo);

                    if (geoResult != null)
                    {
                        status = geoResult.status;

                        if (geoResult.status == GeoCoderStatusCode.OK)
                        {
                            if (cache && GMaps.Instance.UseGeocoderCache)
                                Cache.Instance.SaveContent(url, CacheType.GeocoderCache, geo);

                            pointList = new List<PointLatLng>();

                            if (geoResult.results != null && geoResult.results.Count > 0)
                            {
                                for (int i = 0; i < geoResult.results.Count; i++)
                                    pointList.Add(new PointLatLng(geoResult.results[i].geometry.location.lat,
                                        geoResult.results[i].geometry.location.lng));
                            }
                        }
                        else
                        {
                            Debug.WriteLine("GetLatLngFromGeocoderUrl: " + geoResult.status);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                status = GeoCoderStatusCode.EXCEPTION_IN_CODE;
                Debug.WriteLine("GetLatLngFromGeocoderUrl: " + ex);
            }

            return status;
        }

        GeoCoderStatusCode GetPlacemarkFromReverseGeocoderUrl(string url, out List<Placemark> placemarkList)
        {
            var status = GeoCoderStatusCode.UNKNOWN_ERROR;
            placemarkList = null;

            try
            {
                string reverse = GMaps.Instance.UsePlacemarkCache
                    ? Cache.Instance.GetContent(url, CacheType.PlacemarkCache, TimeSpan.FromHours(TTLCache))
                    : string.Empty;

                bool cache = false;

                if (string.IsNullOrEmpty(reverse))
                {
                    string urls = url;

                    // Must provide either API key or Maps for Work credentials.
                    if (!string.IsNullOrEmpty(ClientId))
                    {
                        urls = GetSignedUri(url);
                    }
                    else if (!string.IsNullOrEmpty(ApiKey))
                    {
                        urls += "&key=" + ApiKey;
                    }

                    reverse = GetContentUsingHttp(urls);

                    if (!string.IsNullOrEmpty(reverse))
                    {
                        cache = true;
                    }
                }

                if (!string.IsNullOrEmpty(reverse))
                {
                    var geoResult = JsonConvert.DeserializeObject<StrucGeocode>(reverse);

                    if (geoResult != null)
                    {
                        status = geoResult.status;

                        if (geoResult.status == GeoCoderStatusCode.OK)
                        {
                            if (cache && GMaps.Instance.UseGeocoderCache)
                                Cache.Instance.SaveContent(url, CacheType.GeocoderCache, reverse);

                            placemarkList = new List<Placemark>();

                            if (geoResult.results != null && geoResult.results.Count > 0)
                            {
                                Debug.WriteLine("---------------------");

                                for (int i = 0; i < geoResult.results.Count; i++)
                                {
                                    var ret = new Placemark(geoResult.results[i].formatted_address);

                                    Debug.WriteLine("formatted_address: [" + geoResult.results[i].formatted_address +
                                                    "]");

                                    if (geoResult.results[i].types != null)
                                    {
                                        Debug.WriteLine("type: " + geoResult.results[i].types);
                                    }

                                    if (geoResult.results[i].address_components != null &&
                                        geoResult.results[i].address_components.Count > 0)
                                    {
                                        for (int j = 0; j < geoResult.results[i].address_components.Count; j++)
                                        {
                                            if (geoResult.results[i].address_components[j].types != null &&
                                                geoResult.results[i].address_components[j].types.Count > 0)
                                            {
                                                Debug.Write(
                                                    "Type: [" + geoResult.results[i].address_components[j].types[0] +
                                                    "], ");
                                                Debug.WriteLine(
                                                    "long_name: [" +
                                                    geoResult.results[i].address_components[j].long_name + "]");

                                                switch (geoResult.results[i].address_components[j].types[0])
                                                {
                                                    case "street_number":
                                                    {
                                                        ret.StreetNumber = geoResult.results[i].address_components[j]
                                                            .long_name;
                                                    }
                                                        break;

                                                    case "street_address":
                                                    {
                                                        ret.StreetAddress = geoResult.results[i].address_components[j]
                                                            .long_name;
                                                    }
                                                        break;

                                                    case "route":
                                                    {
                                                        ret.ThoroughfareName = geoResult.results[i]
                                                            .address_components[j].long_name;
                                                    }
                                                        break;

                                                    case "postal_code":
                                                    {
                                                        ret.PostalCodeNumber = geoResult.results[i]
                                                            .address_components[j].long_name;
                                                    }
                                                        break;

                                                    case "country":
                                                    {
                                                        ret.CountryName = geoResult.results[i].address_components[j]
                                                            .long_name;
                                                    }
                                                        break;

                                                    case "locality":
                                                    {
                                                        ret.LocalityName = geoResult.results[i].address_components[j]
                                                            .long_name;
                                                    }
                                                        break;

                                                    case "administrative_area_level_2":
                                                    {
                                                        ret.DistrictName = geoResult.results[i].address_components[j]
                                                            .long_name;
                                                    }
                                                        break;

                                                    case "administrative_area_level_1":
                                                    {
                                                        ret.AdministrativeAreaName = geoResult.results[i]
                                                            .address_components[j].long_name;
                                                    }
                                                        break;

                                                    case "administrative_area_level_3":
                                                    {
                                                        ret.SubAdministrativeAreaName = geoResult.results[i]
                                                            .address_components[j].long_name;
                                                    }
                                                        break;

                                                    case "neighborhood":
                                                    {
                                                        ret.Neighborhood = geoResult.results[i].address_components[j]
                                                            .long_name;
                                                    }
                                                        break;
                                                    default:
                                                        break;
                                                }
                                            }
                                        }

                                        placemarkList.Add(ret);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        Debug.WriteLine("GetPlacemarkFromReverseGeocoderUrl: " + geoResult.status);
                    }
                }
            }
            catch (Exception ex)
            {
                status = GeoCoderStatusCode.EXCEPTION_IN_CODE;
                placemarkList = null;
                Debug.WriteLine("GetPlacemarkReverseGeocoderUrl: " + ex.ToString());
            }

            return status;
        }

        static readonly string ReverseGeocoderUrlFormat =
            "https://maps.{0}/maps/api/geocode/json?latlng={1},{2}&language={3}&sensor=false";

        static readonly string GeocoderUrlFormat =
            "https://maps.{0}/maps/api/geocode/json?address={1}&language={2}&sensor=false";

        #endregion

        #endregion

        #region RoadsProvider Members

        public virtual MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            return GetRoadsRoute(MakeRoadsUrl(points, interpolate.ToString()));
        }

        public virtual MapRoute GetRoadsRoute(string points, bool interpolate)
        {
            return GetRoadsRoute(MakeRoadsUrl(points, interpolate.ToString()));
        }

        #region -- internals --

        string MakeRoadsUrl(List<PointLatLng> points, string interpolate)
        {
            string pointstr = "";

            foreach (var item in points)
            {
                pointstr += string.Format("{2}{0},{1}", item.Lat, item.Lng, pointstr == "" ? "" : "|");
            }

            return string.Format(RoadsUrlFormatStr, interpolate, pointstr, ServerAPIs);
        }

        string MakeRoadsUrl(string points, string interpolate)
        {
            return string.Format(RoadsUrlFormatStr, interpolate, points, Server);
        }

        MapRoute GetRoadsRoute(string url)
        {
            MapRoute ret = null;
            StrucRoads roadsResult = null;

            try
            {
                string route = GMaps.Instance.UseRouteCache
                    ? Cache.Instance.GetContent(url, CacheType.RouteCache, TimeSpan.FromHours(TTLCache))
                    : string.Empty;

                if (string.IsNullOrEmpty(route))
                {
                    route = GetContentUsingHttp(!string.IsNullOrEmpty(ClientId) ? GetSignedUri(url) :
                        !string.IsNullOrEmpty(ApiKey) ? url + "&key=" + ApiKey : url);

                    if (!string.IsNullOrEmpty(route))
                    {
                        roadsResult = JsonConvert.DeserializeObject<StrucRoads>(route);

                        if (GMaps.Instance.UseRouteCache && roadsResult != null && roadsResult.error == null &&
                            roadsResult.snappedPoints != null && roadsResult.snappedPoints.Count > 0)
                        {
                            Cache.Instance.SaveContent(url, CacheType.RouteCache, route);
                        }
                    }
                }
                else
                {
                    roadsResult = JsonConvert.DeserializeObject<StrucRoads>(route);
                }

                // parse values
                if (roadsResult != null)
                {
                    ret = new MapRoute("Route");

                    ret.WarningMessage = roadsResult.warningMessage;

                    if (roadsResult.error == null)
                    {
                        if (roadsResult.snappedPoints != null && roadsResult.snappedPoints.Count > 0)
                        {
                            ret.Points.Clear();

                            foreach (var item in roadsResult.snappedPoints)
                            {
                                ret.Points.Add(new PointLatLng(item.location.latitude, item.location.longitude));
                            }

                            ret.Status = RouteStatusCode.OK;
                        }
                    }
                    else
                    {
                        ret.ErrorCode = roadsResult.error.code;
                        ret.ErrorMessage = roadsResult.error.message;

                        RouteStatusCode code;

                        if (Enum.TryParse(roadsResult.error.status, false, out code))
                            ret.Status = code;
                    }
                }
            }
            catch (Exception ex)
            {
                ret = null;
                Debug.WriteLine("GetRoutePoints: " + ex);
            }

            return ret;
        }

        static readonly string RoadsUrlFormatStr = "https://roads.{2}/v1/snapToRoads?interpolate={0}&path={1}";

        #endregion

        #endregion

        #region -- Maps API for Work --

        /// <summary>
        ///     https://developers.google.com/maps/documentation/business/webservices/auth#how_do_i_get_my_signing_key
        ///     To access the special features of the Google Maps API for Work you must provide a client ID
        ///     when accessing any of the API libraries or services.
        ///     When registering for Google Google Maps API for Work you will receive this client ID from Enterprise Support.
        ///     All client IDs begin with a gme- prefix. Your client ID is passed as the value of the client parameter.
        ///     Generally, you should store your private key someplace safe and read them into your code
        /// </summary>
        /// <param name="clientId"></param>
        /// <param name="privateKey"></param>
        public void SetEnterpriseCredentials(string clientId, string privateKey)
        {
            privateKey = privateKey.Replace("-", "+").Replace("_", "/");
            _privateKeyBytes = Convert.FromBase64String(privateKey);
            ClientId = clientId;
        }

        private byte[] _privateKeyBytes;

        /// <summary>
        ///     Your client ID. To access the special features of the Google Maps API for Work
        ///     you must provide a client ID when accessing any of the API libraries or services.
        ///     When registering for Google Google Maps API for Work you will receive this client ID
        ///     from Enterprise Support. All client IDs begin with a gme- prefix.
        /// </summary>
        public string ClientId
        {
            get;
            private set;
        } = string.Empty;

        string GetSignedUri(Uri uri)
        {
            var builder = new UriBuilder(uri);
            builder.Query = builder.Query.Substring(1) + "&client=" + ClientId;
            uri = builder.Uri;
            string signature = GetSignature(uri);

            return uri.Scheme + "://" + uri.Host + uri.LocalPath + uri.Query + "&signature=" + signature;
        }

        string GetSignedUri(string url)
        {
            return GetSignedUri(new Uri(url));
        }

        string GetSignature(Uri uri)
        {
            var encodedPathQuery = Encoding.ASCII.GetBytes(uri.LocalPath + uri.Query);
            var hashAlgorithm = new HMACSHA1(_privateKeyBytes);
            var hashed = hashAlgorithm.ComputeHash(encodedPathQuery);
            return Convert.ToBase64String(hashed).Replace("+", "-").Replace("/", "_");
        }

        #endregion
    }

    /// <summary>
    ///     GoogleMap provider
    /// </summary>
    public class GoogleMapProvider : GoogleMapProviderBase
    {
        public static readonly GoogleMapProvider Instance;

        GoogleMapProvider()
        {
        }

        static GoogleMapProvider()
        {
            Instance = new GoogleMapProvider();
        }

        public string Version = "m@333000000";

        #region GMapProvider Members

        public override Guid Id
        {
            get;
        } = new Guid("D7287DA0-A7FF-405F-8166-B6BAF26D066C");

        public override string Name
        {
            get;
        } = "GoogleMap";

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            string url = MakeTileImageUrl(pos, zoom, LanguageStr);

            return GetTileImageUsingHttp(url);
        }

        #endregion

        string MakeTileImageUrl(GPoint pos, int zoom, string language)
        {
            // sec1: after &x=...
            // sec2: after &zoom=...
            GetSecureWords(pos, out string sec1, out string sec2);

            return string.Format(UrlFormat,
                UrlFormatServer,
                GetServerNum(pos, 4),
                UrlFormatRequest,
                Version,
                language,
                pos.X,
                sec1,
                pos.Y,
                zoom,
                sec2,
                Server);
        }

        static readonly string UrlFormatServer = "mt";
        static readonly string UrlFormatRequest = "vt";
        static readonly string UrlFormat = "https://{0}{1}.{10}/maps/{2}/lyrs={3}&hl={4}&x={5}{6}&y={7}&z={8}&s={9}";
    }
}

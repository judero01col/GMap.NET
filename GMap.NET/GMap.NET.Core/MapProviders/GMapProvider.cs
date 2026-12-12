using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using GMap.NET.Internals;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     providers that are already build in
    /// </summary>
    public class GMapProviders
    {
        static GMapProviders()
        {
            List = new List<GMapProvider>();

            var type = typeof(GMapProviders);

            foreach (var p in type.GetFields())
            {
                var v = p.GetValue(null) as GMapProvider; // static classes cannot be instanced, so use null...
                if (v != null)
                {
                    List.Add(v);
                }
            }

            Hash = new Dictionary<Guid, GMapProvider>();

            foreach (var p in List)
            {
                Hash.Add(p.Id, p);
            }

            DbHash = new Dictionary<int, GMapProvider>();

            foreach (var p in List)
            {
                DbHash.Add(p.DbId, p);
            }
        }

        GMapProviders()
        {
        }

        public static readonly EmptyProvider EmptyProvider = EmptyProvider.Instance;

        public static readonly OpenCycleMapProvider OpenCycleMap = OpenCycleMapProvider.Instance;
        public static readonly OpenCycleLandscapeMapProvider OpenCycleLandscapeMap = OpenCycleLandscapeMapProvider.Instance;
        public static readonly OpenCycleTransportMapProvider OpenCycleTransportMap = OpenCycleTransportMapProvider.Instance;

        public static readonly OpenStreetMapProvider OpenStreetMap = OpenStreetMapProvider.Instance;
        public static readonly GraphHopperMapProvider GraphHopper = GraphHopperMapProvider.Instance;
        public static readonly OpenSeaMapHybridProvider OpenSeaMapHybrid = OpenSeaMapHybridProvider.Instance;


        public static readonly WikiMapiaMapProvider WikiMapiaMap = WikiMapiaMapProvider.Instance;

        public static readonly BingMapProvider BingMap = BingMapProvider.Instance;
        public static readonly BingSatelliteMapProvider BingSatelliteMap = BingSatelliteMapProvider.Instance;
        public static readonly BingHybridMapProvider BingHybridMap = BingHybridMapProvider.Instance;
        public static readonly BingOSMapProvider BingOSMap = BingOSMapProvider.Instance;

        public static readonly GoogleMapProvider GoogleMap = GoogleMapProvider.Instance;
        public static readonly GoogleSatelliteMapProvider GoogleSatelliteMap = GoogleSatelliteMapProvider.Instance;
        public static readonly GoogleHybridMapProvider GoogleHybridMap = GoogleHybridMapProvider.Instance;
        public static readonly GoogleTerrainMapProvider GoogleTerrainMap = GoogleTerrainMapProvider.Instance;

        public static readonly GoogleChinaMapProvider GoogleChinaMap = GoogleChinaMapProvider.Instance;
        public static readonly GoogleChinaSatelliteMapProvider GoogleChinaSatelliteMap = GoogleChinaSatelliteMapProvider.Instance;
        public static readonly GoogleChinaHybridMapProvider GoogleChinaHybridMap = GoogleChinaHybridMapProvider.Instance;
        public static readonly GoogleChinaTerrainMapProvider GoogleChinaTerrainMap = GoogleChinaTerrainMapProvider.Instance;

        public static readonly GoogleKoreaMapProvider GoogleKoreaMap = GoogleKoreaMapProvider.Instance;
        public static readonly GoogleKoreaSatelliteMapProvider GoogleKoreaSatelliteMap = GoogleKoreaSatelliteMapProvider.Instance;
        public static readonly GoogleKoreaHybridMapProvider GoogleKoreaHybridMap = GoogleKoreaHybridMapProvider.Instance;

        public static readonly AzureMapProvider AzureMap = AzureMapProvider.Instance;
        public static readonly AzureSatelliteMapProvider AzureSatelliteMap = AzureSatelliteMapProvider.Instance;
        public static readonly AzureHybridMapProvider AzureHybridMap = AzureHybridMapProvider.Instance;
        public static readonly AzureDarkMapProvider AzureDarkMap = AzureDarkMapProvider.Instance;
        public static readonly AzureTerrainMapProvider AzureTerrainMap = AzureTerrainMapProvider.Instance;
        public static readonly AzureTrafficMapProvider AzureTrafficMap = AzureTrafficMapProvider.Instance;
        public static readonly AzureWeatherInfraredMapProvider AzureWeatherInfraredMap = AzureWeatherInfraredMapProvider.Instance;
        public static readonly AzureWeatherRadarMapProvider AzureWeatherRadarMap = AzureWeatherRadarMapProvider.Instance;

        public static readonly NearMapProvider NearMap = NearMapProvider.Instance;
        public static readonly MapTilerStreetsMapProvider MapTilerStreets = MapTilerStreetsMapProvider.Instance;

        public static readonly MapboxMapProvider MapboxStreets = MapboxMapProvider.Streets;
        public static readonly MapboxMapProvider MapboxSatellite = MapboxMapProvider.Satellite;

        public static readonly StadiaMapProvider StadiaStamenToner = StadiaMapProvider.StamenToner;
        public static readonly StadiaMapProvider StadiaStamenTerrain = StadiaMapProvider.StamenTerrain;
        public static readonly StadiaMapProvider StadiaStamenWatercolor = StadiaMapProvider.StamenWatercolor;

        public static readonly TomTomMapProvider TomTomStreets = TomTomMapProvider.Streets;
        public static readonly TomTomMapProvider TomTomSatellite = TomTomMapProvider.Satellite;

        public static readonly NearSatelliteMapProvider NearSatelliteMap = NearSatelliteMapProvider.Instance;
        public static readonly NearHybridMapProvider NearHybridMap = NearHybridMapProvider.Instance;

        public static readonly HereMapProvider HereMap = HereMapProvider.Instance;
        public static readonly HereSatelliteMapProvider HereSatelliteMap = HereSatelliteMapProvider.Instance;
        public static readonly HereHybridMapProvider HereHybridMap = HereHybridMapProvider.Instance;
        public static readonly HereTerrainMapProvider HereTerrainMap = HereTerrainMapProvider.Instance;

        public static readonly YandexMapProvider YandexMap = YandexMapProvider.Instance;

        public static readonly LithuaniaMapProvider LithuaniaMap = LithuaniaMapProvider.Instance;
        public static readonly LithuaniaReliefMapProvider LithuaniaReliefMap = LithuaniaReliefMapProvider.Instance;
        public static readonly Lithuania3dMapProvider Lithuania3dMap = Lithuania3dMapProvider.Instance;
        public static readonly LithuaniaOrtoFotoMapProvider LithuaniaOrtoFotoMap = LithuaniaOrtoFotoMapProvider.Instance;
        public static readonly LithuaniaOrtoFotoOldMapProvider LithuaniaOrtoFotoOldMap = LithuaniaOrtoFotoOldMapProvider.Instance;
        public static readonly LithuaniaHybridMapProvider LithuaniaHybridMap = LithuaniaHybridMapProvider.Instance;
        public static readonly LithuaniaHybridOldMapProvider LithuaniaHybridOldMap = LithuaniaHybridOldMapProvider.Instance;
        public static readonly LithuaniaTOP50 LithuaniaTOP50Map = LithuaniaTOP50.Instance;

        public static readonly LatviaMapProvider LatviaMap = LatviaMapProvider.Instance;

        public static readonly MapBenderWMSProvider MapBenderWMSdemoMap = MapBenderWMSProvider.Instance;

        public static readonly SpainMapProvider SpainMap = SpainMapProvider.Instance;

        public static readonly CzechMapProviderOld CzechOldMap = CzechMapProviderOld.Instance;
        public static readonly CzechSatelliteMapProviderOld CzechSatelliteOldMap = CzechSatelliteMapProviderOld.Instance;
        public static readonly CzechHybridMapProviderOld CzechHybridOldMap = CzechHybridMapProviderOld.Instance;
        public static readonly CzechTuristMapProviderOld CzechTuristOldMap = CzechTuristMapProviderOld.Instance;
        public static readonly CzechHistoryMapProviderOld CzechHistoryOldMap = CzechHistoryMapProviderOld.Instance;

        public static readonly CzechMapProvider CzechMap = CzechMapProvider.Instance;
        public static readonly CzechSatelliteMapProvider CzechSatelliteMap = CzechSatelliteMapProvider.Instance;
        public static readonly CzechHybridMapProvider CzechHybridMap = CzechHybridMapProvider.Instance;
        public static readonly CzechTuristMapProvider CzechTuristMap = CzechTuristMapProvider.Instance;

        public static readonly CzechTuristWinterMapProvider CzechTuristWinterMap = CzechTuristWinterMapProvider.Instance;
        public static readonly CzechHistoryMapProvider CzechHistoryMap = CzechHistoryMapProvider.Instance;
        public static readonly CzechGeographicMapProvider CzechGeographicMap = CzechGeographicMapProvider.Instance;

        public static readonly ArcGisNatGeoMapProvider ArcGIS_NatGeo_World_Map = ArcGisNatGeoMapProvider.Instance;
        public static readonly ArcGISImageryMapProvider ArcGIS_World_Imagery_Map = ArcGISImageryMapProvider.Instance;
        public static readonly ArcGisPhysicalMapProvider ArcGIS_World_Physical_Map = ArcGisPhysicalMapProvider.Instance;
        public static readonly ArcGisShadedReliefMapProvider ArcGIS_World_Shaded_Relief_Map = ArcGisShadedReliefMapProvider.Instance;
        public static readonly ArcGisStreetMapProvider ArcGIS_World_Street_Map = ArcGisStreetMapProvider.Instance;
        public static readonly ArcGisMapProviderServices ArcGIS_World_Terrain_Base_Map = ArcGisMapProviderServices.Instance;
        public static readonly ArcGisTopoMapProvider ArcGIS_World_Topo_Map = ArcGisTopoMapProvider.Instance;

        public static readonly SwissTopoProvider SwissMap = SwissTopoProvider.Instance;


        public static readonly UMPMapProvider UMPMap = UMPMapProvider.Instance;

        public static readonly CustomMapProvider CustomMap = CustomMapProvider.Instance;

#if SQLite && !MONO
        public static readonly MBTilesMapProvider MBTilesMap = MBTilesMapProvider.Instance;
#endif

        /// <summary>
        ///     get all instances of the supported providers
        /// </summary>
        public static List<GMapProvider> List
        {
            get;
        }

        static Dictionary<Guid, GMapProvider> Hash;

        public static GMapProvider TryGetProvider(Guid id)
        {
            GMapProvider ret;

            if (Hash.TryGetValue(id, out ret))
            {
                return ret;
            }

            return null;
        }

        static Dictionary<int, GMapProvider> DbHash;

        public static GMapProvider TryGetProvider(int dbId)
        {
            GMapProvider ret;

            if (DbHash.TryGetValue(dbId, out ret))
            {
                return ret;
            }

            return null;
        }

        public static GMapProvider TryGetProvider(string providerName)
        {
            if (List.Exists(x => x.Name == providerName))
            {
                return List.Find(x => x.Name == providerName);
            }
            else
            {
                return null;
            }
        }
    }

    /// <summary>
    ///     base class for each map provider
    /// </summary>
    public abstract class GMapProvider
    {
        /// <summary>
        ///     unique provider id
        /// </summary>
        public abstract Guid Id
        {
            get;
        }

        /// <summary>
        ///     provider name
        /// </summary>
        public abstract string Name
        {
            get;
        }

        /// <summary>
        ///     provider projection
        /// </summary>
        public abstract PureProjection Projection
        {
            get;
        }

        /// <summary>
        ///     provider overlays
        /// </summary>
        public abstract GMapProvider[] Overlays
        {
            get;
        }

        /// <summary>
        ///     gets tile image using implemented provider
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="zoom"></param>
        /// <returns></returns>
        public abstract PureImage GetTileImage(GPoint pos, int zoom);

        /// <summary>
        ///     Gets the operations implemented by this provider before checking credentials or service availability.
        /// </summary>
        public virtual MapProviderCapabilities Capabilities
        {
            get
            {
                var capabilities = MapProviderCapabilities.Tiles;
                if (this is DirectionsProvider) capabilities |= MapProviderCapabilities.Directions;
                if (this is GeocodingProvider) capabilities |= MapProviderCapabilities.Geocoding;
                if (this is RoutingProvider) capabilities |= MapProviderCapabilities.Routing;
                if (this is RoadsProvider) capabilities |= MapProviderCapabilities.SnapToRoads;
                if (this is PlacesProvider<IMapPlace>) capabilities |= MapProviderCapabilities.PlacesSearch;
                if (this is TrafficProvider) capabilities |= MapProviderCapabilities.TrafficIncidents;
                if (this is TrafficFlowProvider) capabilities |= MapProviderCapabilities.TrafficFlow;
                return capabilities;
            }
        }

        /// <summary>
        ///     Returns true when this provider advertises every requested capability. Capabilities describe the
        ///     operations implemented in Core; credentials, coverage, and upstream availability still apply per request.
        /// </summary>
        public bool Supports(MapProviderCapabilities capabilities)
        {
            return (Capabilities & capabilities) == capabilities;
        }

        static readonly List<GMapProvider> MapProviders = new List<GMapProvider>();

        protected GMapProvider()
        {
            using (var hashProvider = SHA1.Create())
            {
                DbId = Math.Abs(BitConverter.ToInt32(hashProvider.ComputeHash(Id.ToByteArray()), 0));
            }

            if (MapProviders.Exists(p => p.Id == Id || p.DbId == DbId))
            {
                throw new Exception("such provider id already exists, try regenerate your provider guid...");
            }

            MapProviders.Add(this);
        }

        static GMapProvider()
        {
            WebProxy = EmptyWebProxy.Instance;
        }

        /// <summary>
        ///     was provider initialized
        /// </summary>
        public bool IsInitialized
        {
            get;
            internal set;
        }

        /// <summary>
        ///     called before first use
        /// </summary>
        public virtual void OnInitialized()
        {
            // nice place to detect current provider version
        }

        /// <summary>
        ///     id for database, a hash of provider guid
        /// </summary>
        public readonly int DbId;

        /// <summary>
        ///     area of map
        /// </summary>
        public RectLatLng? Area;

        /// <summary>
        ///     minimum level of zoom
        /// </summary>
        public int MinZoom;

        /// <summary>
        ///     maximum level of zoom
        /// </summary>
        public int? MaxZoom = 17;

        /// <summary>
        ///     proxy for net access
        /// </summary>
        public static IWebProxy WebProxy;

        /// <summary>
        ///     Connect trough a SOCKS 4/5 proxy server
        /// </summary>
        public static bool IsSocksProxy = false;

        /// <summary>
        ///     The web request factory
        /// </summary>
        public static Func<GMapProvider, string, WebRequest> WebRequestFactory = null;

        /// <summary>
        ///     NetworkCredential for tile http access
        /// </summary>
        public static ICredentials Credential;

        /// <summary>
        ///     Gets or sets the value of the User-agent HTTP header.
        ///     Set this to a stable identifier for your application when the provider requires it.
        /// </summary>
        public static string UserAgent = "GMap.NET/" + typeof(GMapProvider).Assembly.GetName().Version.ToString(3) +
                                         " (+https://github.com/judero01col/GMap.NET)";

        /// <summary>
        ///     timeout for provider connections
        /// </summary>
        public static int TimeoutMs = 5 * 1000;

        /// <summary>
        ///     Time to live of cache, in hours. Default: 240 (10 days).
        /// </summary>
        public static int TTLCache = 240;

        /// <summary>
        ///     Gets or sets the value of the Referer HTTP header.
        /// </summary>
        public string RefererUrl = string.Empty;

        public string Copyright = string.Empty;

        /// <summary>
        ///     true if tile origin at BottomLeft, WMS-C
        /// </summary>
        public bool InvertedAxisY = false;

        public static string LanguageStr
        {
            get;
            private set;
        } = "en";

        static LanguageType _language = LanguageType.English;

        /// <summary>
        ///     map language
        /// </summary>
        public static LanguageType Language
        {
            get
            {
                return _language;
            }
            set
            {
                _language = value;
                LanguageStr = Stuff.EnumToString(Language);
            }
        }

        /// <summary>
        ///     to bypass the cache, set to true
        /// </summary>
        public bool BypassCache = false;

        /// <summary>
        ///     internal proxy for image management
        /// </summary>
        internal static PureImageProxy TileImageProxy = DefaultImageProxy.Instance;

        static readonly string requestAccept = "*/*";
        static readonly string responseContentType = "image";

        protected virtual bool CheckTileImageHttpResponse(WebResponse response)
        {
            //Debug.WriteLine(response.StatusCode + "/" + response.StatusDescription + "/" + response.ContentType + " -> " + response.ResponseUri);

            // some servers return an error tile as an image, so reject anything that isn't a success status
            if (response is HttpWebResponse http && (int)http.StatusCode / 100 != 2)
            {
                Debug.WriteLine("CheckTileImageHttpResponse[bad status " + (int)http.StatusCode + "]: " +
                                response.ResponseUri?.GetLeftPart(UriPartial.Path));
                return false;
            }

            return response.ContentType != null && response.ContentType.Contains(responseContentType);
        }

        string _authorization = string.Empty;

        /// <summary>
        ///     http://blog.kowalczyk.info/article/at3/Forcing-basic-http-authentication-for-HttpWebReq.html
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="userPassword"></param>
        public void ForceBasicHttpAuthentication(string userName, string userPassword)
        {
            _authorization = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(userName + ":" + userPassword));
        }

        protected virtual void InitializeWebRequest(WebRequest request) { }

        protected PureImage GetTileImageUsingHttp(string url)
        {
            PureImage ret = null;

            var request = IsSocksProxy ? SocksHttpWebRequest.Create(url) : 
                WebRequestFactory != null ? WebRequestFactory(this, url) : WebRequest.Create(url);

            if (WebProxy != null)
            {
                request.Proxy = WebProxy;
            }

            if (Credential != null)
            {
                request.PreAuthenticate = true;
                request.Credentials = Credential;
            }

            if (!string.IsNullOrEmpty(_authorization))
            {
                request.Headers.Set("Authorization", _authorization);
            }

            if (request is HttpWebRequest r)
            {
                if (string.IsNullOrEmpty(r.UserAgent))
                {
                    r.UserAgent = UserAgent;
                }
                r.ReadWriteTimeout = TimeoutMs * 6;
                r.Accept = requestAccept;
                if (!string.IsNullOrEmpty(RefererUrl))
                {
                    r.Referer = RefererUrl;
                }

                r.Timeout = TimeoutMs;
            }
            else
            {
                if (!string.IsNullOrEmpty(UserAgent) && string.IsNullOrEmpty(request.Headers["User-Agent"]))
                {
                    request.Headers.Set("User-Agent", UserAgent);
                }

                if (!string.IsNullOrEmpty(requestAccept))
                {
                    request.Headers.Add("Accept", requestAccept);
                }

                if (!string.IsNullOrEmpty(RefererUrl))
                {
                    request.Headers.Add("Referer", RefererUrl);
                }
            }

            InitializeWebRequest(request);

            using (var response = request.GetResponse())
            {
                if (CheckTileImageHttpResponse(response))
                {
                    using (var responseStream = response.GetResponseStream())
                    {
                        var data = Stuff.CopyStream(responseStream, false);

                        Debug.WriteLine("Response[" + data.Length + " bytes]: " + url.Split('?')[0]);

                        if (data.Length > 0)
                        {
                            ret = TileImageProxy.FromStream(data);

                            if (ret != null)
                            {
                                ret.Data = data;
                                ret.Data.Position = 0;
                            }
                            else
                            {
                                data.Dispose();
                            }
                        }
                    }
                }
                else
                {
                    Debug.WriteLine("CheckTileImageHttpResponse[false]: " + url.Split('?')[0]);
                }

                response.Close();
            }

            return ret;
        }

        protected string GetContentUsingHttp(string url)
        {
            return GetContentUsingHttp(url, null, null);
        }

        protected string GetContentUsingHttp(string url, string jsonBody, Action<WebRequest> configureRequest)
        {
            string ret = string.Empty;

            var request = IsSocksProxy ? SocksHttpWebRequest.Create(url) : 
                WebRequestFactory != null ? WebRequestFactory(this, url) : WebRequest.Create(url);

            if (WebProxy != null)
            {
                request.Proxy = WebProxy;
            }

            if (Credential != null)
            {
                request.PreAuthenticate = true;
                request.Credentials = Credential;
            }


            if (!string.IsNullOrEmpty(_authorization))
            {
                request.Headers.Set("Authorization", _authorization);
            }

            if (request is HttpWebRequest r)
            {
                if (string.IsNullOrEmpty(r.UserAgent))
                {
                    r.UserAgent = UserAgent;
                }
                r.ReadWriteTimeout = TimeoutMs * 6;
                r.Accept = requestAccept;
                r.Referer = RefererUrl;
                r.Timeout = TimeoutMs;
            }
            else
            {
                if (!string.IsNullOrEmpty(UserAgent) && string.IsNullOrEmpty(request.Headers["User-Agent"]))
                {
                    request.Headers.Set("User-Agent", UserAgent);
                }

                if (!string.IsNullOrEmpty(requestAccept))
                {
                    request.Headers.Add("Accept", requestAccept);
                }

                if (!string.IsNullOrEmpty(RefererUrl))
                {
                    request.Headers.Add("Referer", RefererUrl);
                }
            }

            InitializeWebRequest(request);

            if (jsonBody != null)
            {
                var body = Encoding.UTF8.GetBytes(jsonBody);
                request.Method = "POST";
                request.ContentType = "application/json; charset=utf-8";
                request.ContentLength = body.Length;
                configureRequest?.Invoke(request);
                using (var stream = request.GetRequestStream())
                {
                    stream.Write(body, 0, body.Length);
                }

                using (var postResponse = request.GetResponse())
                using (var stream = postResponse.GetResponseStream())
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }

            WebResponse response;

            try
            {
                response = request.GetResponse();
            }
            catch (WebException ex)
            {
                response = (HttpWebResponse)ex.Response;
            }
            catch (Exception)
            {
                response = null;
            }

            if (response != null)
            {
                using (var responseStream = response.GetResponseStream())
                {
                    using (var read = new StreamReader(responseStream, Encoding.UTF8))
                    {
                        ret = read.ReadToEnd();
                    }
                }

                response.Close();
            }

            return ret;
        }

        /// <summary>
        ///     Executes a provider request and returns the HTTP status code together with the response body.
        ///     Unlike <see cref="GetContentUsingHttp(string)" />, this method never throws for HTTP or transport errors
        ///     and lets service implementations map the upstream status to a library status code.
        /// </summary>
        protected ProviderHttpResponse GetProviderResponse(string url, string jsonBody = null,
            Action<WebRequest> configureRequest = null, string requestContentType = "application/json; charset=utf-8")
        {
            var result = new ProviderHttpResponse();

            var request = IsSocksProxy ? SocksHttpWebRequest.Create(url) :
                WebRequestFactory != null ? WebRequestFactory(this, url) : WebRequest.Create(url);

            if (WebProxy != null)
            {
                request.Proxy = WebProxy;
            }

            if (Credential != null)
            {
                request.PreAuthenticate = true;
                request.Credentials = Credential;
            }

            if (!string.IsNullOrEmpty(_authorization))
            {
                request.Headers.Set("Authorization", _authorization);
            }

            if (request is HttpWebRequest httpRequest)
            {
                if (string.IsNullOrEmpty(httpRequest.UserAgent))
                {
                    httpRequest.UserAgent = UserAgent;
                }

                httpRequest.ReadWriteTimeout = TimeoutMs * 6;
                httpRequest.Accept = requestAccept;
                if (!string.IsNullOrEmpty(RefererUrl))
                {
                    httpRequest.Referer = RefererUrl;
                }

                httpRequest.Timeout = TimeoutMs;
            }
            else
            {
                if (!string.IsNullOrEmpty(UserAgent) && string.IsNullOrEmpty(request.Headers["User-Agent"]))
                {
                    request.Headers.Set("User-Agent", UserAgent);
                }

                if (!string.IsNullOrEmpty(requestAccept))
                {
                    request.Headers.Add("Accept", requestAccept);
                }

                if (!string.IsNullOrEmpty(RefererUrl))
                {
                    request.Headers.Add("Referer", RefererUrl);
                }
            }

            InitializeWebRequest(request);
            configureRequest?.Invoke(request);

            WebResponse response = null;

            try
            {
                if (jsonBody != null)
                {
                    var body = Encoding.UTF8.GetBytes(jsonBody);
                    request.Method = "POST";
                    request.ContentType = requestContentType;
                    request.ContentLength = body.Length;
                    using (var stream = request.GetRequestStream())
                    {
                        stream.Write(body, 0, body.Length);
                    }
                }

                response = request.GetResponse();
            }
            catch (WebException exception)
            {
                response = exception.Response;
                result.Error = exception.Message;
            }
            catch (Exception exception)
            {
                result.Error = exception.Message;
                return result;
            }

            if (response != null)
            {
                try
                {
                    if (response is HttpWebResponse httpResponse)
                    {
                        result.StatusCode = (int)httpResponse.StatusCode;
                        result.ContentType = httpResponse.ContentType;
                    }
                    else if (string.IsNullOrEmpty(result.Error))
                    {
                        // Custom transports may not expose an HTTP status; a completed response is a success.
                        result.StatusCode = 200;
                    }

                    using (var responseStream = response.GetResponseStream())
                    {
                        if (responseStream != null)
                        {
                            using (var reader = new StreamReader(responseStream, Encoding.UTF8))
                            {
                                result.Content = reader.ReadToEnd();
                            }
                        }
                    }
                }
                catch (Exception exception)
                {
                    result.Error = exception.Message;
                }
                finally
                {
                    response.Close();
                }
            }

            return result;
        }

        protected sealed class ProviderHttpResponse
        {
            public int StatusCode { get; set; }
            public string Content { get; set; } = string.Empty;
            public string ContentType { get; set; }
            public string Error { get; set; }

            public bool IsSuccess
            {
                get
                {
                    return StatusCode >= 200 && StatusCode < 300;
                }
            }
        }

        /// <summary>
        ///     use at your own risk, storing tiles in files is slow and hard on the file system
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns></returns>
        protected virtual PureImage GetTileImageFromFile(string fileName)
        {
            return GetTileImageFromArray(File.ReadAllBytes(fileName));
        }

        protected virtual PureImage GetTileImageFromArray(byte[] data)
        {
            return TileImageProxy.FromArray(data);
        }

        protected static int GetServerNum(GPoint pos, int max)
        {
            return (int)(pos.X + 2 * pos.Y) % max;
        }

        public override int GetHashCode()
        {
            return DbId;
        }

        public override bool Equals(object obj)
        {
            if (obj is GMapProvider)
            {
                return Id.Equals((obj as GMapProvider).Id);
            }

            return false;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    ///     represents empty provider
    /// </summary>
    public class EmptyProvider : GMapProvider
    {
        public override MapProviderCapabilities Capabilities => MapProviderCapabilities.None;

        public static readonly EmptyProvider Instance;

        EmptyProvider()
        {
            MaxZoom = null;
        }

        static EmptyProvider()
        {
            Instance = new EmptyProvider();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get
            {
                return Guid.Empty;
            }
        }

        public override string Name
        {
            get;
        } = "None";

        readonly MercatorProjection _projection = MercatorProjection.Instance;

        public override PureProjection Projection
        {
            get
            {
                return _projection;
            }
        }

        public override GMapProvider[] Overlays
        {
            get
            {
                return null;
            }
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            return null;
        }

        #endregion
    }

    public sealed class EmptyWebProxy : IWebProxy
    {
        public static readonly EmptyWebProxy Instance = new EmptyWebProxy();

        public ICredentials Credentials
        {
            get;
            set;
        }

        public Uri GetProxy(Uri uri)
        {
            return uri;
        }

        public bool IsBypassed(Uri uri)
        {
            return true;
        }
    }
}

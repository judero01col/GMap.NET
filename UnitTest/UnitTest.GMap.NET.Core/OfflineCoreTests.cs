using System.Data.SQLite;
using System.Net;
using System.Text;
using GMap.NET;
using GMap.NET.CacheProviders;
using GMap.NET.MapProviders;
using Newtonsoft.Json.Linq;

namespace UnitTest.GMap.NET.Core;

[TestClass]
[TestCategory("Offline")]
[DoNotParallelize]
public class OfflineCoreTests
{
    private const string EncodedPolyline = "_p~iF~ps|U_ulLnnqC_mqNvxq`@";

    [TestMethod]
    public void DecodesGooglePolyline()
    {
        var expected = new[]
        {
            new PointLatLng(38.5, -120.2),
            new PointLatLng(40.7, -120.95),
            new PointLatLng(43.252, -126.453)
        };
        var points = PureProjection.PolylineDecode(EncodedPolyline);
        Assert.AreEqual(expected.Length, points.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i].Lat, points[i].Lat, 1e-9);
            Assert.AreEqual(expected[i].Lng, points[i].Lng, 1e-9);
        }
    }

    [TestMethod]
    public void RoundTripsTileThroughSQLiteCache()
    {
        var directory = Path.Combine(Path.GetTempPath(), "gmap-cache-test-" + Guid.NewGuid());
        try
        {
            PureImageCache cache = new SQLitePureImageCache { CacheLocation = directory };
            var tile = new byte[] { 0, 1, 2, 255 };
            var provider = GMapProviders.OpenStreetMap.DbId;
            var position = new GPoint(3, 4);

            Assert.IsTrue(cache.PutImageToCache(tile, provider, position, 5));
            using var image = cache.GetImageFromCache(provider, position, 5);
            Assert.IsNotNull(image);
            CollectionAssert.AreEqual(tile, image.Data.ToArray());
            Assert.IsNull(cache.GetImageFromCache(provider, position, 6));
        }
        finally
        {
            SQLiteConnection.ClearAllPools();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [TestMethod]
    public void SendsPlacesSearchAndReadsResults()
    {
        const string query = "Museos en Barranquilla";
        using var request = new FakeWebRequest(
            "{\"places\":[{\"id\":\"place-id\",\"displayName\":{\"text\":\"Museo\"},\"formattedAddress\":\"Barranquilla\"," +
            "\"location\":{\"latitude\":10.98,\"longitude\":-74.79}}]}");

        WithGoogleRequest("https://places.googleapis.com/v1/places:searchText", request, provider =>
        {
            var place = provider.SearchPlaces(query).Single();
            Assert.AreEqual(query, (string?)request.JsonBody["textQuery"]);
            StringAssert.Contains(request.Headers["X-Goog-FieldMask"], "places.location");
            Assert.AreEqual("place-id", place.Id);
            Assert.AreEqual("Museo", place.DisplayName);
            Assert.AreEqual("Barranquilla", place.FormattedAddress);
            Assert.AreEqual(new PointLatLng(10.98, -74.79), place.Location);
        });
    }

    [TestMethod]
    public void SendsRoutesRequestAndReadsGeometry()
    {
        using var request = new FakeWebRequest(new JObject
        {
            ["routes"] = new JArray(new JObject
            {
                ["description"] = "Example route",
                ["polyline"] = new JObject { ["encodedPolyline"] = EncodedPolyline },
                ["localizedValues"] = new JObject { ["duration"] = new JObject { ["text"] = "5 min" } }
            })
        }.ToString());

        WithGoogleRequest("https://routes.googleapis.com/directions/v2:computeRoutes", request, provider =>
        {
            var route = provider.GetRoute("Origin", "Destination", true, false, 15);
            var body = request.JsonBody;
            Assert.AreEqual("Origin", (string?)body["origin"]?["address"]);
            Assert.AreEqual("Destination", (string?)body["destination"]?["address"]);
            Assert.AreEqual("DRIVE", (string?)body["travelMode"]);
            Assert.AreEqual(true, (bool?)body["routeModifiers"]?["avoidHighways"]);
            StringAssert.Contains(request.Headers["X-Goog-FieldMask"], "routes.polyline.encodedPolyline");
            Assert.AreEqual(RouteStatusCode.OK, route.Status);
            Assert.AreEqual("5 min", route.Duration);
            Assert.AreEqual(3, route.Points.Count);
        });
    }

    private static void WithGoogleRequest(string endpoint, FakeWebRequest request, Action<GoogleMapProvider> action)
    {
        var provider = GMapProviders.GoogleMap;
        var previousKey = provider.ApiKey;
        var previousFactory = GMapProvider.WebRequestFactory;
        try
        {
            provider.ApiKey = "offline-test-key";
            var requestedUrl = string.Empty;
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                requestedUrl = url;
                return request;
            };

            action(provider);
            Assert.AreEqual(endpoint, requestedUrl);
            Assert.AreEqual("POST", request.Method);
            Assert.AreEqual("application/json; charset=utf-8", request.ContentType);
            Assert.AreEqual("offline-test-key", request.Headers["X-Goog-Api-Key"]);
        }
        finally
        {
            provider.ApiKey = previousKey;
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

    [TestMethod]
    public void RequestsGoogleSatelliteThroughTheRasterTileEndpoint()
    {
        var provider = GMapProviders.GoogleSatelliteMap;
        var previousFactory = GMapProvider.WebRequestFactory;
        var previousVersion = provider.Version;
        using var request = new FakeWebRequest("satellite tile", "image/jpeg");
        try
        {
            provider.Version = "192";
            Uri? tileUri = null;
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                tileUri = new Uri(url);
                return request;
            };

            using var image = provider.GetTileImage(new GPoint(4787, 7688), 14);
            Assert.IsNotNull(image);
            Assert.IsNotNull(tileUri);
            Assert.AreEqual("mt3." + provider.Server, tileUri.Host);
            StringAssert.StartsWith(tileUri.AbsolutePath, "/maps/vt/lyrs=s@192&");
            StringAssert.Contains(tileUri.AbsolutePath, "&x=4787");
            StringAssert.Contains(tileUri.AbsolutePath, "&y=7688&z=14&");
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("satellite tile"), image.Data.ToArray());
        }
        finally
        {
            provider.Version = previousVersion;
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

    [TestMethod]
    public void MapTilerStreetsUsesTileJsonForTilesAndAttribution()
    {
        var provider = GMapProviders.MapTilerStreets;
        var previousFactory = GMapProvider.WebRequestFactory;
        using var metadata = new FakeWebRequest(
            "{\"tiles\":[\"https://api.maptiler.com/maps/streets-v4/256/{z}/{x}/{y}.png\"]," +
            "\"minzoom\":2,\"maxzoom\":19,\"attribution\":\"<a>&copy; MapTiler</a> &amp; contributors\"}");
        using var tile = new FakeWebRequest("tile", "image/png");
        try
        {
            var urls = new List<string>();
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                urls.Add(url);
                return urls.Count == 1 ? metadata : tile;
            };

            provider.Configure("test&key");
            Assert.IsTrue(provider.BypassCache);
            Assert.AreEqual("© MapTiler & contributors", provider.Copyright);
            Assert.AreEqual(2, provider.MinZoom);
            Assert.AreEqual(19, provider.MaxZoom);
            Assert.IsNull(provider.GetTileImage(new GPoint(1, 2), 1));
            using var image = provider.GetTileImage(new GPoint(1, 2), 3);
            Assert.IsNotNull(image);
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("tile"), image.Data.ToArray());
            CollectionAssert.AreEqual(new[]
            {
                "https://api.maptiler.com/maps/streets-v4/256/tiles.json?key=test%26key",
                "https://api.maptiler.com/maps/streets-v4/256/3/1/2.png?key=test%26key"
            }, urls);
        }
        finally
        {
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

    [TestMethod]
    public void MapboxUsesStaticStreetsAndRasterSatelliteEndpoints()
    {
        var streets = GMapProviders.MapboxStreets;
        var satellite = GMapProviders.MapboxSatellite;
        var previousFactory = GMapProvider.WebRequestFactory;
        using var metadata = new FakeWebRequest(
            "{\"minzoom\":0,\"maxzoom\":21,\"attribution\":\"<a>&copy; Mapbox</a> &copy; Maxar\"}");
        using var png = new FakeWebRequest("street tile", "image/png");
        using var jpeg = new FakeWebRequest("satellite tile", "image/jpeg");
        try
        {
            var urls = new List<string>();
            GMapProvider.WebRequestFactory = (provider, url) =>
            {
                urls.Add(url);
                if (url.Contains(".json?"))
                {
                    return metadata;
                }

                return provider == streets ? png : jpeg;
            };

            streets.Configure("  test&token\r\n");
            satellite.Configure("  test&token\r\n");
            Assert.IsTrue(streets.BypassCache && satellite.BypassCache);
            Assert.AreNotEqual(streets.Id, satellite.Id);
            Assert.AreSame(streets, GMapProviders.TryGetProvider(streets.DbId));
            Assert.AreSame(satellite, GMapProviders.TryGetProvider(satellite.DbId));
            Assert.AreEqual("© Mapbox © Maxar", satellite.Copyright);
            Assert.AreEqual(21, satellite.MaxZoom);
            Assert.IsNull(satellite.GetTileImage(new GPoint(1, 2), 22));

            using var streetTile = streets.GetTileImage(new GPoint(1, 2), 3);
            using var satelliteTile = satellite.GetTileImage(new GPoint(1, 2), 3);
            Assert.IsNotNull(streetTile);
            Assert.IsNotNull(satelliteTile);
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("street tile"), streetTile.Data.ToArray());
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("satellite tile"), satelliteTile.Data.ToArray());
            CollectionAssert.AreEqual(new[]
            {
                "https://api.mapbox.com/v4/mapbox.satellite.json?access_token=test%26token",
                "https://api.mapbox.com/styles/v1/mapbox/streets-v12/tiles/256/3/1/2.png?access_token=test%26token",
                "https://api.mapbox.com/v4/mapbox.satellite/3/1/2.jpg90?access_token=test%26token"
            }, urls);
        }
        finally
        {
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

    [TestMethod]
    public void StadiaUsesStamenRasterFormatsAndHeaderAuthentication()
    {
        var styles = new[]
        {
            (Provider: GMapProviders.StadiaStamenToner, Path: "stamen_toner/3/1/2.png", Type: "image/png", MaxZoom: 20),
            (Provider: GMapProviders.StadiaStamenTerrain, Path: "stamen_terrain/3/1/2.png", Type: "image/png", MaxZoom: 20),
            (Provider: GMapProviders.StadiaStamenWatercolor, Path: "stamen_watercolor/3/1/2.jpg", Type: "image/jpeg", MaxZoom: 16)
        };
        var previousFactory = GMapProvider.WebRequestFactory;
        try
        {
            foreach (var style in styles)
            {
                using var request = new FakeWebRequest("tile", style.Type);
                var urls = new List<string>();
                GMapProvider.WebRequestFactory = (_, url) =>
                {
                    urls.Add(url);
                    return request;
                };

                var provider = style.Provider;
                provider.Configure("test-stadia-key");
                Assert.AreSame(provider, GMapProviders.TryGetProvider(provider.DbId));
                Assert.IsTrue(provider.BypassCache);
                Assert.AreEqual(style.MaxZoom, provider.MaxZoom);
                Assert.IsNull(provider.GetTileImage(new GPoint(1, 2), style.MaxZoom + 1));
                using var image = provider.GetTileImage(new GPoint(1, 2), 3);
                Assert.IsNotNull(image);
                CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("tile"), image.Data.ToArray());
                CollectionAssert.AreEqual(new[] { "https://tiles.stadiamaps.com/tiles/" + style.Path }, urls);
                Assert.AreEqual("Stadia-Auth test-stadia-key", request.Headers[HttpRequestHeader.Authorization]);
                Assert.AreEqual(style.MaxZoom == 20, provider.Copyright.Contains("OpenMapTiles"));
            }
        }
        finally
        {
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

    [TestMethod]
    public void TomTomOrbisUsesRasterEndpointsAndVersionedHeaders()
    {
        var layers = new[]
        {
            (Provider: GMapProviders.TomTomStreets, Path: "raster/tile/3/1/2?style=street-light&tileSize=256",
                Type: "image/png", MaxZoom: 22),
            (Provider: GMapProviders.TomTomSatellite, Path: "satellite/tile/3/1/2", Type: "image/jpeg", MaxZoom: 19)
        };
        var previousFactory = GMapProvider.WebRequestFactory;
        try
        {
            foreach (var layer in layers)
            {
                using var request = new FakeWebRequest("tile", layer.Type);
                var urls = new List<string>();
                GMapProvider.WebRequestFactory = (_, url) =>
                {
                    urls.Add(url);
                    return request;
                };

                var provider = layer.Provider;
                provider.Configure("test-tomtom-key");
                Assert.AreSame(provider, GMapProviders.TryGetProvider(provider.DbId));
                Assert.IsTrue(provider.BypassCache);
                Assert.AreEqual(layer.MaxZoom, provider.MaxZoom);
                Assert.IsNull(provider.GetTileImage(new GPoint(1, 2), layer.MaxZoom + 1));
                using var image = provider.GetTileImage(new GPoint(1, 2), 3);
                Assert.IsNotNull(image);
                CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("tile"), image.Data.ToArray());
                CollectionAssert.AreEqual(new[] { "https://api.tomtom.com/maps/orbis/display/" + layer.Path }, urls);
                Assert.AreEqual("test-tomtom-key", request.Headers["TomTom-Api-Key"]);
                Assert.AreEqual("2", request.Headers["TomTom-Api-Version"]);
            }
        }
        finally
        {
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

#pragma warning disable SYSLIB0014 // Fake the provider's WebRequest transport without network access.
    private sealed class FakeWebRequest : WebRequest, IDisposable
    {
        private readonly MemoryStream _body = new();
        private readonly string _jsonResponse;
        private readonly string _responseContentType;

        public FakeWebRequest(string jsonResponse, string responseContentType = "application/json")
        {
            _jsonResponse = jsonResponse;
            _responseContentType = responseContentType;
        }

        public override string Method { get; set; } = string.Empty;
        public override string? ContentType { get; set; }
        public override long ContentLength { get; set; }
        public override IWebProxy? Proxy { get; set; }
        public override WebHeaderCollection Headers { get; set; } = new();

        public JObject JsonBody => JObject.Parse(Encoding.UTF8.GetString(_body.ToArray()));

        public override Stream GetRequestStream() => _body;
        public override WebResponse GetResponse() => new FakeWebResponse(_jsonResponse, _responseContentType);
        public void Dispose() => _body.Dispose();
    }
#pragma warning restore SYSLIB0014

    private sealed class FakeWebResponse : WebResponse
    {
        private readonly byte[] _body;

        public FakeWebResponse(string json, string contentType)
        {
            _body = Encoding.UTF8.GetBytes(json);
            ContentType = contentType;
        }

        public override string ContentType { get; set; }
        public override Stream GetResponseStream() => new MemoryStream(_body);
        public override void Close() { }
    }
}

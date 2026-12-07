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

#pragma warning disable SYSLIB0014 // Fake the provider's WebRequest transport without contacting Google.
    private sealed class FakeWebRequest : WebRequest, IDisposable
    {
        private readonly MemoryStream _body = new();
        private readonly string _jsonResponse;

        public FakeWebRequest(string jsonResponse)
        {
            _jsonResponse = jsonResponse;
        }

        public override string Method { get; set; } = string.Empty;
        public override string? ContentType { get; set; }
        public override long ContentLength { get; set; }
        public override IWebProxy? Proxy { get; set; }
        public override WebHeaderCollection Headers { get; set; } = new();

        public JObject JsonBody => JObject.Parse(Encoding.UTF8.GetString(_body.ToArray()));

        public override Stream GetRequestStream() => _body;
        public override WebResponse GetResponse() => new FakeWebResponse(_jsonResponse);
        public void Dispose() => _body.Dispose();
    }
#pragma warning restore SYSLIB0014

    private sealed class FakeWebResponse : WebResponse
    {
        private readonly byte[] _body;

        public FakeWebResponse(string json)
        {
            _body = Encoding.UTF8.GetBytes(json);
        }

        public override Stream GetResponseStream() => new MemoryStream(_body);
        public override void Close() { }
    }
}

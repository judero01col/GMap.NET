using GMap.NET.Geometry;
using GMap.NET.Services;
using GMap.NET.Projections;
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
    public void OpenCycleLandscapeLoadsFromThunderforestWithoutCachedTiles()
    {
        var provider = GMapProviders.OpenCycleLandscapeMap;
        var maps = GMaps.Instance;
        var previousKey = provider.ApiKey;
        var previousFactory = GMapProvider.WebRequestFactory;
        var previousMode = maps.Mode;
        var previousUseMemoryCache = maps.UseMemoryCache;
        var position = new GPoint(512, 340);
        using var request = new FakeWebRequest("landscape tile", "image/png");

        try
        {
            maps.Mode = AccessMode.ServerOnly;
            maps.UseMemoryCache = false;
            var urls = new List<string>();
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                urls.Add(url);
                return request;
            };

            provider.ApiKey = " ";
            foreach (var x in new[] { 511, 512, 513 })
            {
                using var hostedTile = maps.GetImageFrom(provider, new GPoint(x, 340), 10, out var hostedError);
                Assert.IsNull(hostedError);
                Assert.IsNotNull(hostedTile);
                CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("landscape tile"), hostedTile.Data.ToArray());
            }

            provider.ApiKey = " test+key&value ";
            using var tile = maps.GetImageFrom(provider, position, 10, out var loadError);
            Assert.IsNull(loadError);
            Assert.IsNotNull(tile);
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("landscape tile"), tile.Data.ToArray());
            CollectionAssert.AreEqual(new[]
            {
                "https://a.tile.hosted.thunderforest.com/landscape/10/511/340.png",
                "https://b.tile.hosted.thunderforest.com/landscape/10/512/340.png",
                "https://c.tile.hosted.thunderforest.com/landscape/10/513/340.png",
                "https://api.thunderforest.com/landscape/10/512/340.png?apikey=test%2Bkey%26value"
            }, urls);
        }
        finally
        {
            provider.ApiKey = previousKey;
            GMapProvider.WebRequestFactory = previousFactory;
            maps.Mode = previousMode;
            maps.UseMemoryCache = previousUseMemoryCache;
        }
    }

    [TestMethod]
    public void OpenStreetMapReverseGeocodingReadsAddressParts()
    {
        const string displayName = "4618 Fox View Court, Florida Gardens, Palm Beach County, Florida 33467";
        using var request = new FakeWebRequest(new JObject
        {
            ["display_name"] = displayName,
            ["address"] = new JObject
            {
                ["house_number"] = "4618",
                ["road"] = "Fox View Court",
                ["residential"] = "Legend Lake Estates",
                ["hamlet"] = "Florida Gardens",
                ["county"] = "Palm Beach County",
                ["state"] = "Florida",
                ["postcode"] = "33467",
                ["country"] = "United States of America",
                ["country_code"] = "us"
            }
        }.ToString());

        var maps = GMaps.Instance;
        var previousCacheSetting = maps.UsePlacemarkCache;
        try
        {
            maps.UsePlacemarkCache = false;
            WithRequest("https://nominatim.openstreetmap.org/reverse?", request, () =>
            {
                var placemark = GMapProviders.OpenStreetMap.GetPlacemark(
                    new PointLatLng(26.611049, -80.1986642), out var status);

                Assert.AreEqual(GeoCoderStatusCode.OK, status);
                Assert.IsTrue(placemark.HasValue);
                Assert.AreEqual(displayName, placemark.Value.Address);
                Assert.AreEqual("4618", placemark.Value.StreetNumber);
                Assert.AreEqual("Florida Gardens", placemark.Value.LocalityName);
                Assert.AreEqual("Palm Beach County", placemark.Value.DistrictName);
                Assert.AreEqual("Legend Lake Estates", placemark.Value.Neighborhood);
            });
        }
        finally
        {
            maps.UsePlacemarkCache = previousCacheSetting;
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
    public void MapTilerGeocodingAndPlacesUseOfficialSearchApi()
    {
        var provider = GMapProviders.MapTilerStreets;
        var previousFactory = GMapProvider.WebRequestFactory;
        using var metadata = new FakeWebRequest(
            "{\"tiles\":[\"https://api.maptiler.com/maps/streets-v4/256/{z}/{x}/{y}.png\"]," +
            "\"attribution\":\"MapTiler\"}");
        using var results = new FakeWebRequest(
            "{\"type\":\"FeatureCollection\",\"features\":[{" +
            "\"id\":\"poi.123\",\"text\":\"Cafe Central\",\"place_name\":\"Cafe Central, Bogota\"," +
            "\"geometry\":{\"type\":\"Point\",\"coordinates\":[-74.07,4.71]}}]}");
        try
        {
            var urls = new List<string>();
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                urls.Add(url);
                return url.Contains("tiles.json") ? metadata : results;
            };
            provider.Configure("test&key");

            Assert.IsTrue(provider.Supports(MapProviderCapabilities.Tiles |
                MapProviderCapabilities.Geocoding | MapProviderCapabilities.PlacesSearch));
            Assert.IsFalse(provider.Supports(MapProviderCapabilities.Routing |
                MapProviderCapabilities.Traffic));

            var status = provider.GetPoints("Cafe Central", out var points);
            Assert.AreEqual(GeoCoderStatusCode.OK, status);
            Assert.AreEqual(new PointLatLng(4.71, -74.07), points.Single());

            status = provider.GetPlacemarks(new PointLatLng(4.71, -74.07), out var placemarks);
            Assert.AreEqual(GeoCoderStatusCode.OK, status);
            Assert.AreEqual("Cafe Central, Bogota", placemarks.Single().Address);

            var place = provider.SearchPlaces("cafe").Single();
            Assert.AreEqual("poi.123", place.Id);
            Assert.AreEqual("Cafe Central", place.DisplayName);
            Assert.AreEqual(new PointLatLng(4.71, -74.07), place.Location);
            CollectionAssert.AreEqual(new[]
            {
                "https://api.maptiler.com/maps/streets-v4/256/tiles.json?key=test%26key",
                "https://api.maptiler.com/geocoding/Cafe%20Central.json?key=test%26key",
                "https://api.maptiler.com/geocoding/-74.07,4.71.json?key=test%26key",
                "https://api.maptiler.com/geocoding/cafe.json?key=test%26key"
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
    public void StadiaGeocodingAndPlacesUseItsOwnV2Api()
    {
        var provider = GMapProviders.StadiaStamenToner;
        var previousFactory = GMapProvider.WebRequestFactory;
        using var request = new FakeWebRequest(
            "{\"features\":[{\"properties\":{\"gid\":\"poi:123\",\"name\":\"Cafe\"," +
            "\"formatted_address_line\":\"Cafe, Tallinn\"},\"geometry\":{\"type\":\"Point\"," +
            "\"coordinates\":[24.75,59.44]}}]}");
        try
        {
            var urls = new List<string>();
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                urls.Add(url);
                return request;
            };
            provider.Configure("stadia-key");

            Assert.IsTrue(provider.Supports(MapProviderCapabilities.Geocoding |
                MapProviderCapabilities.PlacesSearch));
            Assert.IsFalse(provider.Supports(MapProviderCapabilities.Traffic));

            var status = provider.GetPoints("Tallinn", out var points);
            Assert.AreEqual(GeoCoderStatusCode.OK, status);
            Assert.AreEqual(new PointLatLng(59.44, 24.75), points.Single());
            status = provider.GetPlacemarks(new PointLatLng(59.44, 24.75), out var placemarks);
            Assert.AreEqual(GeoCoderStatusCode.OK, status);
            Assert.AreEqual("Cafe, Tallinn", placemarks.Single().Address);
            var place = provider.SearchPlaces("cafe").Single();
            Assert.AreEqual("poi:123", place.Id);
            Assert.AreEqual(new PointLatLng(59.44, 24.75), place.Location);
            CollectionAssert.AreEqual(new[]
            {
                "https://api.stadiamaps.com/geocoding/v2/search?text=Tallinn",
                "https://api.stadiamaps.com/geocoding/v2/reverse?point.lat=59.44&point.lon=24.75",
                "https://api.stadiamaps.com/geocoding/v2/search?text=cafe"
            }, urls);
            Assert.AreEqual("Stadia-Auth stadia-key", request.Headers[HttpRequestHeader.Authorization]);
        }
        finally
        {
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

    [TestMethod]
    public void StadiaRoutingPostsValhallaRequestAndDecodesShape()
    {
        var provider = GMapProviders.StadiaStamenToner;
        provider.Configure("stadia-key");
        using var request = new FakeWebRequest(
            "{\"trip\":{\"summary\":{\"length\":2.5,\"time\":150}," +
            "\"legs\":[{\"shape\":\"??_c`|@_c`|@\",\"maneuvers\":[" +
            "{\"instruction\":\"Head north\",\"length\":2.5,\"time\":150}]}]}}");
        Assert.IsTrue(provider.Supports(MapProviderCapabilities.Directions | MapProviderCapabilities.Routing));
        WithRequest("https://api.stadiamaps.com/route/v1", request, () =>
        {
            var status = provider.GetDirections(out GDirections direction, new PointLatLng(0, 0),
                new PointLatLng(1, 1), true, true, false, false, true);
            Assert.AreEqual(DirectionsStatusCode.OK, status);
            CollectionAssert.AreEqual(new[] { new PointLatLng(0, 0), new PointLatLng(1, 1) },
                direction.Route);
            Assert.AreEqual("Head north", direction.Steps.Single().HtmlInstructions);
            Assert.AreEqual("POST", request.Method);
            Assert.AreEqual("auto", (string?)request.JsonBody["costing"]);
            Assert.AreEqual(0, (int?)request.JsonBody["costing_options"]?["auto"]?["use_highways"]);
            Assert.AreEqual(0, (int?)request.JsonBody["costing_options"]?["auto"]?["use_tolls"]);
            Assert.AreEqual("Stadia-Auth stadia-key", request.Headers[HttpRequestHeader.Authorization]);
        });
    }

    [TestMethod]
    public void StadiaMapMatchingPostsCoordinatesAndReturnsSnappedRoute()
    {
        var provider = GMapProviders.StadiaStamenToner;
        provider.Configure("stadia-key");
        using var request = new FakeWebRequest(
            "{\"trip\":{\"summary\":{\"time\":150},\"legs\":[{\"shape\":\"??_c`|@_c`|@\"}]}}");
        Assert.IsTrue(provider.Supports(MapProviderCapabilities.SnapToRoads));
        WithRequest("https://api.stadiamaps.com/map_match/v1", request, () =>
        {
            var route = provider.GetRoadsRoute(
                new List<PointLatLng> { new(0, 0), new(1, 1) }, true);
            Assert.AreEqual(RouteStatusCode.OK, route.Status);
            CollectionAssert.AreEqual(new[] { new PointLatLng(0, 0), new PointLatLng(1, 1) },
                route.Points);
            Assert.AreEqual("POST", request.Method);
            Assert.AreEqual(2, ((JArray)request.JsonBody["shape"]!).Count);
            Assert.AreEqual("auto", (string?)request.JsonBody["costing"]);
        });
    }

    [TestMethod]
    public void GraphHopperGeocodesAndSearchesUsingItsOwnEndpoint()
    {
        var provider = GMapProviders.GraphHopper;
        var oldKey = provider.ApiKey;
        try
        {
            provider.ApiKey = "offline-key";
            using var geocode = new FakeWebRequest(
                "{\"hits\":[{\"name\":\"Museum\",\"osm_type\":\"N\",\"osm_id\":12," +
                "\"point\":{\"lat\":10.98,\"lng\":-74.79},\"city\":\"Barranquilla\",\"country\":\"Colombia\"}]}");
            WithRequest("https://graphhopper.com/api/1/geocode?q=Museum&key=offline-key", geocode, () =>
            {
                Assert.AreEqual(GeoCoderStatusCode.OK, provider.GetPoints("Museum", out var points));
                Assert.AreEqual(new PointLatLng(10.98, -74.79), points.Single());
            });
            using var places = new FakeWebRequest(
                "{\"hits\":[{\"name\":\"Museum\",\"osm_type\":\"N\",\"osm_id\":12," +
                "\"point\":{\"lat\":10.98,\"lng\":-74.79},\"city\":\"Barranquilla\"}]}");
            WithRequest("https://graphhopper.com/api/1/geocode?q=Museum&limit=10&key=offline-key",
                places, () => Assert.AreEqual("N:12", provider.SearchPlaces("Museum").Single().Id));
            using var reverse = new FakeWebRequest(
                "{\"hits\":[{\"name\":\"Museum\",\"point\":{\"lat\":10.98,\"lng\":-74.79}," +
                "\"street\":\"Calle 1\",\"housenumber\":\"2\",\"city\":\"Barranquilla\"}]}");
            WithRequest("https://graphhopper.com/api/1/geocode?reverse=true&point=10.98,-74.79&key=offline-key",
                reverse, () =>
                {
                    Assert.AreEqual(GeoCoderStatusCode.OK,
                        provider.GetPlacemarks(new PointLatLng(10.98, -74.79), out var found));
                    Assert.AreEqual("Calle 1", found.Single().ThoroughfareName);
                });
            Assert.IsTrue(provider.Supports(MapProviderCapabilities.Geocoding |
                MapProviderCapabilities.PlacesSearch));
            Assert.IsFalse(provider.Supports(MapProviderCapabilities.Tiles |
                MapProviderCapabilities.Traffic));
            Assert.IsNull(provider.GetTileImage(new GPoint(0, 0), 0));
        }
        finally
        {
            provider.ApiKey = oldKey;
        }
    }

    [TestMethod]
    public void GraphHopperRoutesWithViaPointsAndCustomModel()
    {
        var provider = GMapProviders.GraphHopper;
        var oldKey = provider.ApiKey;
        try
        {
            provider.ApiKey = "offline-key";
            using var response = new FakeWebRequest(
                "{\"paths\":[{\"distance\":1500,\"time\":120000,\"points\":{\"type\":\"LineString\"," +
                "\"coordinates\":[[20,10],[20.5,10.5],[21,11]]}," +
                "\"instructions\":[{\"text\":\"Continue\",\"distance\":1500,\"time\":120000," +
                "\"interval\":[0,2]}]}]}");
            WithRequest("https://graphhopper.com/api/1/route?key=offline-key", response, () =>
            {
                var status = provider.GetDirections(out GDirections directions,
                    new PointLatLng(10, 20), new[] { new PointLatLng(10.5, 20.5) },
                    new PointLatLng(11, 21), true, true, false, false, true);
                Assert.AreEqual(DirectionsStatusCode.OK, status);
                Assert.AreEqual(3, directions.Route.Count);
                Assert.AreEqual("Continue", directions.Steps.Single().HtmlInstructions);
                Assert.AreEqual("120 s", directions.Duration);
                Assert.AreEqual("POST", response.Method);
                Assert.AreEqual(3, ((JArray)response.JsonBody["points"]!).Count);
                Assert.AreEqual(20, (double)response.JsonBody["points"]![0]![0]!);
                Assert.AreEqual(true, (bool)response.JsonBody["ch.disable"]!);
                Assert.AreEqual(2, ((JArray)response.JsonBody["custom_model"]!["priority"]!).Count);
            });
            Assert.IsTrue(provider.Supports(MapProviderCapabilities.Routing |
                MapProviderCapabilities.Directions));
        }
        finally
        {
            provider.ApiKey = oldKey;
        }
    }

    [TestMethod]
    public void GraphHopperMatchesGpxWithoutOsmFallback()
    {
        var provider = GMapProviders.GraphHopper;
        var oldKey = provider.ApiKey;
        try
        {
            provider.ApiKey = "offline-key";
            using var response = new FakeWebRequest(
                "{\"paths\":[{\"time\":3000,\"points\":{\"coordinates\":[[20,10],[21,11]]}," +
                "\"snapped_waypoints\":{\"coordinates\":[[20,10],[21,11]]}}]}");
            WithRequest("https://graphhopper.com/api/1/match?profile=car&points_encoded=false&key=offline-key",
                response, () =>
                {
                    var route = provider.GetRoadsRoute(
                        new List<PointLatLng> { new(10, 20), new(11, 21) }, true);
                    Assert.AreEqual(RouteStatusCode.OK, route.Status);
                    Assert.AreEqual(new PointLatLng(11, 21), route.Points.Last());
                    Assert.AreEqual("POST", response.Method);
                    Assert.AreEqual("application/gpx+xml; charset=utf-8", response.ContentType);
                    StringAssert.Contains(response.BodyText, "<trkpt lat=\"10\" lon=\"20\"");
                });
            Assert.IsTrue(provider.Supports(MapProviderCapabilities.SnapToRoads));
        }
        finally
        {
            provider.ApiKey = oldKey;
        }
    }

    [TestMethod]
    public void GraphHopperEmptyResultsAndMissingCredentials()
    {
        var provider = GMapProviders.GraphHopper;
        var oldKey = provider.ApiKey;
        try
        {
            provider.ApiKey = "";
            Assert.AreEqual(GeoCoderStatusCode.REQUEST_DENIED,
                provider.GetPoints("Museum", out _));
            Assert.AreEqual(RouteStatusCode.REQUEST_DENIED,
                provider.GetRoute(new PointLatLng(10, 20), new PointLatLng(11, 21), false, false, 12).Status);
            Assert.AreEqual(RouteStatusCode.INVALID_REQUEST,
                provider.GetRoadsRoute("not,coordinates", true).Status);
            provider.ApiKey = "offline-key";
            using var empty = new FakeWebRequest("{\"hits\":[]}");
            WithRequest("https://graphhopper.com/api/1/geocode?", empty, () =>
            {
                Assert.AreEqual(GeoCoderStatusCode.ZERO_RESULTS,
                    provider.GetPoints("nowhere", out var points));
                Assert.AreEqual(0, points.Count);
            });
            using var emptyPlaces = new FakeWebRequest("{\"hits\":[]}");
            WithRequest("https://graphhopper.com/api/1/geocode?", emptyPlaces, () =>
                Assert.AreEqual(0, provider.SearchPlaces("nowhere").Count));
        }
        finally
        {
            provider.ApiKey = oldKey;
        }
    }

    [TestMethod]
    public void NewProvidersReportEmptyResultsWithoutInventingServices()
    {
        var previousFactory = GMapProvider.WebRequestFactory;
        using var empty = new FakeWebRequest("{\"features\":[]}");
        using var metadata = new FakeWebRequest(
            "{\"tiles\":[\"https://api.maptiler.com/maps/streets-v4/256/{z}/{x}/{y}.png\"]," +
            "\"attribution\":\"MapTiler\"}");
        try
        {
            GMapProvider.WebRequestFactory = (_, url) =>
                url.Contains("tiles.json") ? metadata : empty;
            var mapTiler = GMapProviders.MapTilerStreets;
            var stadia = GMapProviders.StadiaStamenToner;
            mapTiler.Configure("test-key");
            stadia.Configure("test-key");
            Assert.AreEqual(GeoCoderStatusCode.ZERO_RESULTS,
                mapTiler.GetPoints("nonexistent", out var points));
            Assert.AreEqual(0, points.Count);
            Assert.AreEqual(0, mapTiler.SearchPlaces("nonexistent").Count);
            Assert.AreEqual(GeoCoderStatusCode.ZERO_RESULTS,
                stadia.GetPlacemarks(new PointLatLng(0, 0), out var places));
            Assert.AreEqual(0, places.Count);
            Assert.IsFalse(mapTiler.Supports(MapProviderCapabilities.Directions |
                MapProviderCapabilities.SnapToRoads | MapProviderCapabilities.Traffic));
            Assert.IsFalse(stadia.Supports(MapProviderCapabilities.Traffic));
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
        var previousLanguage = GMapProvider.Language;
        try
        {
            GMapProvider.Language = LanguageType.Spanish;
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
                Assert.AreEqual(layer.Provider == GMapProviders.TomTomStreets ? "es" : null,
                    request.Headers["Accept-Language"]);
            }
        }
        finally
        {
            GMapProvider.WebRequestFactory = previousFactory;
            GMapProvider.Language = previousLanguage;
        }
    }

    [TestMethod]
    public void AzureLabeledTilesUseGlobalLanguageUnlessOverridden()
    {
        var provider = GMapProviders.AzureMap;
        var previousLanguage = GMapProvider.Language;
        var previousAzureLanguage = provider.Language;
        try
        {
            GMapProvider.Language = LanguageType.Spanish;
            provider.Language = null!;
            using var global = new FakeWebRequest("tile", "image/png");
            WithRequest("https://atlas.microsoft.com/map/tile?api-version=2024-04-01&tilesetId=microsoft.base.road&zoom=3&x=1&y=2&tileSize=256&language=es-ES",
                global, () => provider.GetTileImage(new GPoint(1, 2), 3)?.Dispose());

            provider.Language = "fr-FR";
            using var overridden = new FakeWebRequest("tile", "image/png");
            WithRequest("https://atlas.microsoft.com/map/tile?api-version=2024-04-01&tilesetId=microsoft.base.road&zoom=3&x=1&y=2&tileSize=256&language=fr-FR",
                overridden, () => provider.GetTileImage(new GPoint(1, 2), 3)?.Dispose());
        }
        finally
        {
            provider.Language = previousAzureLanguage == "en-US" ? null! : previousAzureLanguage;
            GMapProvider.Language = previousLanguage;
        }
    }

    [TestMethod]
    public void ProvidersAdvertiseImplementedCapabilities()
    {
        Assert.IsTrue(GMapProviders.HereMap.Supports(MapProviderCapabilities.Directions |
            MapProviderCapabilities.Geocoding | MapProviderCapabilities.Routing |
            MapProviderCapabilities.SnapToRoads | MapProviderCapabilities.PlacesSearch |
            MapProviderCapabilities.TrafficIncidents | MapProviderCapabilities.TrafficFlow));
        Assert.IsTrue(GMapProviders.TomTomStreets.Supports(MapProviderCapabilities.Routing));
        Assert.IsTrue(GMapProviders.MapboxStreets.Supports(MapProviderCapabilities.SnapToRoads));
        Assert.IsTrue(GMapProviders.BingMap.Supports(MapProviderCapabilities.TrafficIncidents));
        Assert.IsTrue(GMapProviders.AzureMap.Supports(MapProviderCapabilities.Directions));
        Assert.IsTrue(GMapProviders.AzureMap.Supports(MapProviderCapabilities.TrafficIncidents));
        Assert.IsTrue(GMapProviders.ArcGIS_World_Street_Map.Supports(MapProviderCapabilities.SnapToRoads));
        Assert.IsFalse(GMapProviders.MapboxStreets.Supports(MapProviderCapabilities.Traffic));
        Assert.IsFalse(GMapProviders.GoogleMap.Supports(MapProviderCapabilities.Traffic));
    }

    [TestMethod]
    public void HereDirectionsDecodeFlexiblePolyline()
    {
        using var request = new FakeWebRequest(
            "{\"routes\":[{\"sections\":[{\"polyline\":\"BFoz5xJ67i1B1B7PzIhaxL7Y\"," +
            "\"summary\":{\"length\":1234,\"duration\":321},\"transport\":{\"mode\":\"car\"}," +
            "\"actions\":[{\"instruction\":\"Turn left\",\"duration\":100,\"length\":500}]}]}]}");
        var provider = GMapProviders.HereMap;
        var previousKey = provider.ApiKey;
        try
        {
            provider.ApiKey = "here-key";
            WithRequest("https://router.hereapi.com/v8/routes?", request, () =>
            {
                var status = provider.GetDirections(out GDirections direction, new PointLatLng(50.1, 8.69),
                    new PointLatLng(50.09, 8.68), false, false, false, false, true);
                Assert.AreEqual(DirectionsStatusCode.OK, status);
                Assert.IsNotNull(direction);
                Assert.AreEqual(4, direction.Route.Count);
                Assert.AreEqual(50.10228, direction.Route[0].Lat, 1e-5);
                Assert.AreEqual(8.69821, direction.Route[0].Lng, 1e-5);
                Assert.AreEqual("Turn left", direction.Steps.Single().HtmlInstructions);
            });
        }
        finally
        {
            provider.ApiKey = previousKey;
            GMapProvider.WebRequestFactory = null;
        }
    }

    [TestMethod]
    public void HereTrafficReadsIncidentsAndFlow()
    {
        var provider = GMapProviders.HereMap;
        var previousKey = provider.ApiKey;
        try
        {
            provider.ApiKey = "here-key";
            using var incidentRequest = new FakeWebRequest(
                "{\"results\":[{\"incidentDetails\":{\"id\":\"inc1\",\"type\":\"accident\"," +
                "\"severity\":\"major\",\"description\":{\"value\":\"Crash\"}," +
                "\"startTime\":\"2026-01-01T00:00:00Z\",\"roadClosed\":true}," +
                "\"location\":{\"description\":\"A1\",\"shape\":{\"links\":[{\"points\":[" +
                "{\"lat\":4.7,\"lng\":-74.0},{\"lat\":4.71,\"lng\":-74.01}]}]}}}]}");
            WithRequest("https://data.traffic.hereapi.com/v7/incidents?", incidentRequest, () =>
            {
                var bounds = new RectLatLng(4.6, -74.2, 0.3, 0.3);
                var incidents = provider.GetTrafficIncidents(bounds, out TrafficStatusCode status);
                Assert.AreEqual(TrafficStatusCode.OK, status);
                var incident = incidents.Single();
                Assert.AreEqual("inc1", incident.Id);
                Assert.AreEqual("accident", incident.Type);
                Assert.AreEqual("Crash", incident.Description);
                Assert.AreEqual(new PointLatLng(4.7, -74.0), incident.Location);
                Assert.IsTrue(incident.IsRoadClosed);
            });

            using var flowRequest = new FakeWebRequest(
                "{\"results\":[{\"currentFlow\":{\"speed\":42,\"freeFlow\":60,\"confidence\":0.8}," +
                "\"location\":{\"description\":\"A1\",\"shape\":{\"links\":[{\"points\":[" +
                "{\"lat\":4.7,\"lng\":-74.0}]}]}}}]}");
            WithRequest("https://data.traffic.hereapi.com/v7/flow?", flowRequest, () =>
            {
                var bounds = new RectLatLng(4.6, -74.2, 0.3, 0.3);
                var segments = provider.GetTrafficFlow(bounds, out TrafficStatusCode status);
                Assert.AreEqual(TrafficStatusCode.OK, status);
                var segment = segments.Single();
                Assert.AreEqual(42, segment.SpeedKph);
                Assert.AreEqual(60, segment.FreeFlowSpeedKph);
            });
        }
        finally
        {
            provider.ApiKey = previousKey;
            GMapProvider.WebRequestFactory = null;
        }
    }

    [TestMethod]
    public void TomTomDirectionsReadsRoutePoints()
    {
        using var request = new FakeWebRequest(
            "{\"routes\":[{\"summary\":{\"lengthInMeters\":1500,\"travelTimeInSeconds\":120}," +
            "\"legs\":[{\"points\":[{\"latitude\":10,\"longitude\":20},{\"latitude\":11,\"longitude\":21}]}]," +
            "\"guidance\":{\"instructions\":[{\"message\":\"Head north\",\"travelTimeInSeconds\":120," +
            "\"routeOffsetInMeters\":1500,\"point\":{\"latitude\":10,\"longitude\":20}}]}}]}");
        var provider = GMapProviders.TomTomStreets;
        provider.Configure("tomtom-key");
        WithRequest("https://api.tomtom.com/routing/1/calculateRoute/10,20:11,21/json", request, () =>
        {
            var status = provider.GetDirections(out GDirections direction, new PointLatLng(10, 20),
                new PointLatLng(11, 21), false, false, false, false, true);
            Assert.AreEqual(DirectionsStatusCode.OK, status);
            Assert.AreEqual(2, direction.Route.Count);
            Assert.AreEqual("Head north", direction.Steps.Single().HtmlInstructions);
        });
    }

    [TestMethod]
    public void MapboxGeocodingReadsCoordinates()
    {
        using var request = new FakeWebRequest(
            "{\"features\":[{\"geometry\":{\"coordinates\":[-74.0721,4.711]}," +
            "\"properties\":{\"full_address\":\"Bogota\"}}]}");
        var provider = GMapProviders.MapboxStreets;
        provider.Configure("mapbox-token");
        WithRequest("https://api.mapbox.com/search/geocode/v6/forward?", request, () =>
        {
            var status = provider.GetPoints("Bogota", out var points);
            Assert.AreEqual(GeoCoderStatusCode.OK, status);
            Assert.AreEqual(new PointLatLng(4.711, -74.0721), points.Single());
        });
    }

    [TestMethod]
    public void YandexGeocoderReadsLongitudeLatitudePairs()
    {
        using var request = new FakeWebRequest(
            "{\"response\":{\"GeoObjectCollection\":{\"featureMember\":[{\"GeoObject\":" +
            "{\"Point\":{\"pos\":\"-74.0721 4.711\"}}}]}}}");
        var provider = GMapProviders.YandexMap;
        provider.Configure("yandex-key");
        WithRequest("https://geocode-maps.yandex.ru/v1?", request, () =>
        {
            var status = provider.GetPoints("Bogota", out var points);
            Assert.AreEqual(GeoCoderStatusCode.OK, status);
            Assert.AreEqual(new PointLatLng(4.711, -74.0721), points.Single());
        });
    }

    [TestMethod]
    public void BingLocalSearchReadsPlaces()
    {
        using var request = new FakeWebRequest(
            "{\"resourceSets\":[{\"resources\":[{\"name\":\"Cafe\",\"entityType\":\"Business\"," +
            "\"Address\":{\"formattedAddress\":\"Calle 1\"},\"point\":{\"coordinates\":[4.71,-74.07]}," +
            "\"PhoneNumber\":\"123\",\"Website\":\"https://example.test\"}]}]}");
        var provider = GMapProviders.BingMap;
        var previousKey = provider.ClientKey;
        try
        {
            provider.ClientKey = "bing-key";
            WithRequest("https://dev.virtualearth.net/REST/v1/LocalSearch/?query=", request, () =>
            {
                var place = provider.SearchPlaces("cafe").Single();
                Assert.AreEqual("Cafe", place.DisplayName);
                Assert.AreEqual("Calle 1", place.FormattedAddress);
                Assert.AreEqual(new PointLatLng(4.71, -74.07), place.Location);
            });
        }
        finally
        {
            provider.ClientKey = previousKey;
            GMapProvider.WebRequestFactory = null;
        }
    }

    [TestMethod]
    public void ArcGISTilesUsePublicEndpointsEvenWithAnApiKey()
    {
        var provider = GMapProviders.ArcGIS_World_Imagery_Map;
        var previousKey = provider.ApiKey;
        var previousFactory = GMapProvider.WebRequestFactory;
        using var request = new FakeWebRequest("tile", "image/jpeg");
        try
        {
            Uri? uri = null;
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                uri = new Uri(url);
                return request;
            };

            provider.ApiKey = " test+key ";
            using var image = provider.GetTileImage(new GPoint(1, 2), 3);
            Assert.AreEqual(string.Empty, uri?.Query);

            provider.ApiKey = " ";
            using var anonymousImage = provider.GetTileImage(new GPoint(1, 2), 3);
            Assert.AreEqual(string.Empty, uri?.Query);
        }
        finally
        {
            provider.ApiKey = previousKey;
            GMapProvider.WebRequestFactory = previousFactory;
        }
    }

    [TestMethod]
    public void ArcGISGeocodingReadsCandidates()
    {
        using var request = new FakeWebRequest(
            "{\"candidates\":[{\"address\":\"Bogota\",\"location\":{\"x\":-74.0721,\"y\":4.711}," +
            "\"attributes\":{\"ResultID\":\"1\",\"PlaceName\":\"Bogota\",\"Addr_type\":\"Locality\"}}]}");
        var provider = GMapProviders.ArcGIS_World_Street_Map;
        var previousKey = provider.ApiKey;
        try
        {
            provider.ApiKey = "arcgis-key";
            WithRequest("https://geocode-api.arcgis.com/arcgis/rest/services/World/GeocodeServer/findAddressCandidates?",
                request, () =>
                {
                    var status = provider.GetPoints("Bogota", out var points);
                    Assert.AreEqual(GeoCoderStatusCode.OK, status);
                    Assert.AreEqual(new PointLatLng(4.711, -74.0721), points.Single());
                });
        }
        finally
        {
            provider.ApiKey = previousKey;
            GMapProvider.WebRequestFactory = null;
        }
    }

    [TestMethod]
    public void AzureDirectionsAndTrafficReadResponses()
    {
        var provider = GMapProviders.AzureMap;
        var previousKey = provider.SubscriptionKey;
        try
        {
            provider.SubscriptionKey = "azure-key";
            using var directionsRequest = new FakeWebRequest(
                "{\"routes\":[{\"summary\":{\"lengthInMeters\":1500,\"travelTimeInSeconds\":120}," +
                "\"legs\":[{\"points\":[{\"latitude\":10,\"longitude\":20},{\"latitude\":11,\"longitude\":21}]}]," +
                "\"guidance\":{\"instructions\":[{\"message\":\"Head north\",\"routeOffsetInMeters\":1500," +
                "\"travelTimeInSeconds\":120,\"point\":{\"latitude\":10,\"longitude\":20}}]}}]}");
            WithRequest("https://atlas.microsoft.com/route/directions/json?", directionsRequest, () =>
            {
                var status = provider.GetDirections(out GDirections direction, new PointLatLng(10, 20),
                    new PointLatLng(11, 21), false, false, false, false, true);
                Assert.AreEqual(DirectionsStatusCode.OK, status);
                Assert.AreEqual(2, direction.Route.Count);
                Assert.AreEqual("Head north", direction.Steps.Single().HtmlInstructions);
            });

            using var trafficRequest = new FakeWebRequest(
                "{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"id\":123," +
                "\"geometry\":{\"type\":\"Point\",\"coordinates\":[-74.07,4.71]},\"properties\":{" +
                "\"incidentType\":\"Accident\",\"severity\":4,\"description\":\"Crash\",\"title\":\"A1\"," +
                "\"startTime\":\"2026-01-01T00:00:00Z\",\"isRoadClosed\":true," +
                "\"endPoint\":{\"type\":\"Point\",\"coordinates\":[-74.06,4.72]}}}]}");
            WithRequest("https://atlas.microsoft.com/traffic/incident?", trafficRequest, () =>
            {
                var bounds = new RectLatLng(4.6, -74.2, 0.3, 0.3);
                var incidents = provider.GetTrafficIncidents(bounds, out TrafficStatusCode status);
                Assert.AreEqual(TrafficStatusCode.OK, status);
                var incident = incidents.Single();
                Assert.AreEqual("Accident", incident.Type);
                Assert.AreEqual("Crash", incident.Description);
                Assert.AreEqual(new PointLatLng(4.71, -74.07), incident.Location);
                Assert.IsTrue(incident.IsRoadClosed);
            });
        }
        finally
        {
            provider.SubscriptionKey = previousKey;
            GMapProvider.WebRequestFactory = null;
        }
    }

    private static void WithRequest(string expectedUrlPrefix, FakeWebRequest request, Action action)
    {
        var previousFactory = GMapProvider.WebRequestFactory;
        try
        {
            string? requestedUrl = null;
            GMapProvider.WebRequestFactory = (_, url) =>
            {
                requestedUrl = url;
                return request;
            };

            action();
            Assert.IsNotNull(requestedUrl);
            StringAssert.StartsWith(requestedUrl, expectedUrlPrefix);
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
        public string BodyText => Encoding.UTF8.GetString(_body.ToArray());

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

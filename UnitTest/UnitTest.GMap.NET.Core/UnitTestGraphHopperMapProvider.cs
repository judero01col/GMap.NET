using GMap.NET.Geometry;
using GMap.NET.Services;
using GMap.NET;
using GMap.NET.MapProviders;

namespace UnitTest.GMap.NET.Core
{
    [TestClass]
    [TestCategory("Integration")]
    public class UnitTestGraphHopperMapProvider
    {
        private string ApiKey = null!;

        [TestInitialize]
        public void LoadApiKey()
        {
            const string variable = "GMAP_TEST_GRAPHHOPPER_API_KEY";
            var key = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(key))
            {
                Assert.Inconclusive($"Set {variable} to run this integration test.");
            }

            ApiKey = key!;
        }

        [TestMethod]
        public void TestGetPoint()
        {
            var mapProvider = GMapProviders.GraphHopper;
            mapProvider.ApiKey = ApiKey;

            GeoCoderStatusCode status;

            var point = mapProvider.GetPoint("Barranquilla", out status);
                        
            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(point, null);
        }
        
        [TestMethod]
        public void TestGetPoints()
        {
            var mapProvider = GMapProviders.GraphHopper;
            mapProvider.ApiKey = ApiKey;

            GeoCoderStatusCode status;
            List<PointLatLng> pointList;

            status = mapProvider.GetPoints("Barranquilla", out pointList);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(pointList, null);
        }

        [TestMethod]
        public void TestGetPlacemark()
        {
            var mapProvider = GMapProviders.GraphHopper;
            mapProvider.ApiKey = ApiKey;

            GeoCoderStatusCode status;

            var location = new PointLatLng { Lat = 10.98335, Lng = -74.802319 };

            var point = mapProvider.GetPlacemark(location, out status);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(point, null);
        }

        [TestMethod]
        public void TestGetPlacemarks()
        {
            var mapProvider = GMapProviders.GraphHopper;
            mapProvider.ApiKey = ApiKey;

            List<Placemark> placemarkList;

            var location = new PointLatLng { Lat = 10.98335, Lng = -74.802319 };

            var status = mapProvider.GetPlacemarks(location, out placemarkList);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(placemarkList, null);
        }

        [TestMethod]
        public void TestGetRoute()
        {
            var mapProvider = GMapProviders.GraphHopper;
            mapProvider.ApiKey = ApiKey;

            var point1 = new PointLatLng(8.681495, 49.41461);
            var point2 = new PointLatLng(8.687872, 49.420318);

            var mapRoute = mapProvider.GetRoute(point1, point2, false, false, 15);

            Assert.AreEqual(mapRoute?.Status, RouteStatusCode.OK);
            Assert.AreNotEqual(mapRoute, null);            
        }

        [TestMethod]
        public void TestDirections()
        {
            var provider = GMapProviders.GraphHopper;
            provider.ApiKey = ApiKey;
            var start = new PointLatLng(49.41461, 8.681495);
            var end = new PointLatLng(49.420318, 8.687872);

            var status = provider.GetDirections(out GDirections directions, start, end,
                false, false, false, false, true);
            Assert.AreEqual(DirectionsStatusCode.OK, status);
            Assert.IsTrue(directions.Route.Count > 1);
        }

        [TestMethod]
        public void TestMapMatching()
        {
            // Matching is not included in every GraphHopper subscription.
            if (Environment.GetEnvironmentVariable("GMAP_TEST_GRAPHHOPPER_MATCHING_ENABLED") != "1")
                Assert.Inconclusive("Enable a GraphHopper plan with Map Matching and set " +
                    "GMAP_TEST_GRAPHHOPPER_MATCHING_ENABLED=1.");
            var provider = GMapProviders.GraphHopper;
            provider.ApiKey = ApiKey;
            var start = new PointLatLng(49.41461, 8.681495);
            var end = new PointLatLng(49.420318, 8.687872);
            var matched = provider.GetRoadsRoute(new List<PointLatLng>
                { start, new PointLatLng(49.417, 8.685), end }, true);
            Assert.AreEqual(RouteStatusCode.OK, matched.Status);
            Assert.IsTrue(matched.Points.Count > 1);
        }

        [TestMethod]
        public void TestPlacesSearch()
        {
            var provider = GMapProviders.GraphHopper;
            provider.ApiKey = ApiKey;
            var places = provider.SearchPlaces("Barranquilla");
            Assert.IsTrue(places.Count > 0);
            Assert.IsNotNull(places[0].Location);
        }
    }
}

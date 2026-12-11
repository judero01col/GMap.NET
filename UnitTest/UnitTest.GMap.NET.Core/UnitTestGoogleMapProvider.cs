using GMap.NET.Geometry;
using GMap.NET.Services;
using GMap.NET;
using GMap.NET.MapProviders;

namespace UnitTest.GMap.NET.Core
{
    [TestClass]
    [TestCategory("Integration")]
    public class UnitTestGoogleMapProvider
    {
        private string ApiKey = null!;

        [TestInitialize]
        public void LoadApiKey()
        {
            const string variable = "GMAP_TEST_GOOGLE_API_KEY";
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
            var mapProvider = GMapProviders.GoogleMap;
            mapProvider.ApiKey = ApiKey;

            GeoCoderStatusCode status;

            var Point = mapProvider.GetPoint("Barranquilla", out status);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(Point, null);            
        }

        [TestMethod]
        public void TestGetPoints()
        {
            var mapProvider = GMapProviders.GoogleMap;
            mapProvider.ApiKey = ApiKey;
            
            List<PointLatLng> pointList;
            var status = mapProvider.GetPoints("Barranquilla", out pointList);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(pointList, null);
        }

        [TestMethod]
        public void TestGetRoute()
        {
            var mapProvider = GMapProviders.GoogleMap;
            mapProvider.ApiKey = ApiKey;

            var point1 = new PointLatLng(10.981233, -74.798384);
            var point2 = new PointLatLng(10.981897, -74.792719);

            var mapRoute = mapProvider.GetRoute(point1, point2, false, false, 15);

            Assert.AreEqual(mapRoute?.Status, RouteStatusCode.OK);
            Assert.AreNotEqual(mapRoute, null);            
            Assert.IsTrue(mapRoute!.Points.Count > 1);
            Assert.IsFalse(string.IsNullOrWhiteSpace(mapRoute.Duration));
        }

        [TestMethod]
        public void TestSearchPlaces()
        {
            var provider = GMapProviders.GoogleMap;
            provider.ApiKey = ApiKey;

            var places = provider.SearchPlaces("Museums in Barranquilla, Colombia");

            Assert.IsTrue(places.Any(place => !string.IsNullOrWhiteSpace(place.Id) &&
                !string.IsNullOrWhiteSpace(place.DisplayName) &&
                !string.IsNullOrWhiteSpace(place.FormattedAddress) &&
                place.Location.HasValue));
        }

        [TestMethod]
        public void TestGetRouteByAddress()
        {
            var provider = GMapProviders.GoogleMap;
            provider.ApiKey = ApiKey;

            var route = provider.GetRoute("Estadio Romelio Martínez, Barranquilla, Colombia",
                "Museo del Carnaval, Barranquilla, Colombia", false, false, 15);

            Assert.AreEqual(RouteStatusCode.OK, route.Status);
            Assert.IsTrue(route.Points.Count > 1);
        }

        [TestMethod]
        public void TestGetDrivingDirectionsWithWaypoint()
        {
            var provider = GMapProviders.GoogleMap;
            provider.ApiKey = ApiKey;

            var status = provider.GetDirections(out GDirections directions,
                new PointLatLng(10.981233, -74.798384), new[] { new PointLatLng(10.981086, -74.798009) },
                new PointLatLng(10.981897, -74.792719), true, true, false, false, true);

            Assert.AreEqual(DirectionsStatusCode.OK, status);
            AssertDirections(directions, "DRIVING");
        }

        [TestMethod]
        public void TestGetWalkingDirectionsByAddress()
        {
            var provider = GMapProviders.GoogleMap;
            provider.ApiKey = ApiKey;
            const string origin = "Estadio Romelio Martínez, Barranquilla, Colombia";
            const string destination = "Museo del Carnaval, Barranquilla, Colombia";

            var status = provider.GetDirections(out GDirections directions, origin, destination,
                false, false, true, false, false);

            Assert.AreEqual(DirectionsStatusCode.OK, status);
            AssertDirections(directions, "WALKING");
            Assert.AreEqual(origin, directions.StartAddress);
            Assert.AreEqual(destination, directions.EndAddress);
        }

        [TestMethod]
        public void TestGetAlternativeDirections()
        {
            var provider = GMapProviders.GoogleMap;
            provider.ApiKey = ApiKey;

            var routes = provider.GetDirections(out DirectionsStatusCode status, new PointLatLng(10.981233, -74.798384),
                new PointLatLng(10.981897, -74.792719), false, false, false, false, true).ToList();

            Assert.AreEqual(DirectionsStatusCode.OK, status);
            Assert.IsTrue(routes.Count > 0);
            foreach (var route in routes)
            {
                AssertDirections(route, "DRIVING");
            }
        }

        private static void AssertDirections(GDirections directions, string travelMode)
        {
            Assert.IsNotNull(directions);
            Assert.IsTrue(directions.Route.Count > 1);
            Assert.IsTrue(directions.DistanceValue > 0);
            Assert.IsTrue(directions.DurationValue > 0);
            Assert.IsFalse(directions.StartLocation.IsEmpty);
            Assert.IsFalse(directions.EndLocation.IsEmpty);
            Assert.IsTrue(directions.Steps.Any(step => step.TravelMode == travelMode &&
                !string.IsNullOrWhiteSpace(step.HtmlInstructions) && step.Points.Count > 1));
        }
    }
}

using GMap.NET.Geometry;
using GMap.NET.Services;
using GMap.NET;
using GMap.NET.MapProviders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UnitTest.GMap.NET.Core
{
    [TestClass]
    [TestCategory("Integration")]
    public class UnitTestOpenStreetMapProvider
    {
        [TestMethod]
        public void TestGetPoint()
        {
            var mapProvider = GMapProviders.OpenStreetMap;

            GeoCoderStatusCode status;

            var point = mapProvider.GetPoint("Barranquilla", out status);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(point, null);
        }

        [TestMethod]
        public void TestGetPoints()
        {
            var mapProvider = GMapProviders.OpenStreetMap;

            GeoCoderStatusCode status;
            List<PointLatLng> pointList;

            status = mapProvider.GetPoints("Barranquilla", out pointList);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(pointList, null);
        }

        [TestMethod]
        public void TestGetPoints2()
        {
            var mapProvider = GMapProviders.OpenStreetMap;

            GeoCoderStatusCode status;
            List<PointLatLng> pointList;

            var location = new PointLatLng { Lat = 10.98335, Lng = -74.802319 };
            var point = mapProvider.GetPlacemark(location, out status);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(point, null);            

            status = mapProvider.GetPoints(point.Value, out pointList);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(pointList, null);
        }

        [TestMethod]
        public void TestGetPlacemark()
        {
            var mapProvider = GMapProviders.OpenStreetMap;

            GeoCoderStatusCode status;

            var location = new PointLatLng { Lat = 10.98335, Lng = -74.802319 };

            var point = mapProvider.GetPlacemark(location, out status);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(point, null);
        }

        [TestMethod]
        public void TestGetPlacemarks()
        {
            var mapProvider = GMapProviders.OpenStreetMap;

            List<Placemark> placemarkList;

            var location = new PointLatLng { Lat = 10.98335, Lng = -74.802319 };

            var status = mapProvider.GetPlacemarks(location, out placemarkList);

            Assert.AreEqual(status, GeoCoderStatusCode.OK);
            Assert.AreNotEqual(placemarkList, null);
        }

        [TestMethod]
        public void TestGetRoute()
        {
            var mapProvider = GMapProviders.OpenStreetMap;

            var point1 = new PointLatLng(8.681495, 49.41461);
            var point2 = new PointLatLng(8.687872, 49.420318);

            var mapRoute = mapProvider.GetRoute(point1, point2, false, false, 15);

            Assert.AreEqual(mapRoute?.Status, RouteStatusCode.OK);
            Assert.AreNotEqual(mapRoute, null);
        }
    }
}

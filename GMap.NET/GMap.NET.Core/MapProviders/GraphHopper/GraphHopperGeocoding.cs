using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public sealed partial class GraphHopperMapProvider
    {
        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords)) return GeoCoderStatusCode.INVALID_REQUEST;
            var status = ReadHits("/geocode?q=" + Uri.EscapeDataString(keywords.Trim()), out var hits);
            if (status != GeoCoderStatusCode.OK) return status;
            pointList = hits.Select(ReadHitPoint).Where(point => point.HasValue)
                .Select(point => point.Value).ToList();
            return pointList.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        public PointLatLng? GetPoint(string keywords, out GeoCoderStatusCode status)
        {
            status = GetPoints(keywords, out var points);
            return points.Count == 0 ? (PointLatLng?)null : points[0];
        }

        public GeoCoderStatusCode GetPoints(Placemark placemark, out List<PointLatLng> pointList) =>
            GetPoints(FormatAddress(placemark), out pointList);

        public PointLatLng? GetPoint(Placemark placemark, out GeoCoderStatusCode status) =>
            GetPoint(FormatAddress(placemark), out status);

        public GeoCoderStatusCode GetPlacemarks(PointLatLng location, out List<Placemark> placemarkList)
        {
            placemarkList = new List<Placemark>();
            if (!ValidPoint(location)) return GeoCoderStatusCode.INVALID_REQUEST;
            var coordinates = location.Lat.ToString(CultureInfo.InvariantCulture) + "," +
                location.Lng.ToString(CultureInfo.InvariantCulture);
            var status = ReadHits("/geocode?reverse=true&point=" + coordinates, out var hits);
            if (status != GeoCoderStatusCode.OK) return status;
            foreach (var hit in hits)
            {
                var address = FormatHitAddress(hit);
                if (string.IsNullOrWhiteSpace(address)) continue;
                placemarkList.Add(new Placemark(address)
                {
                    PlacemarkId = (long?)hit["osm_id"] ?? 0,
                    CountryName = (string)hit["country"],
                    CountryNameCode = (string)hit["countrycode"],
                    PostalCodeNumber = (string)hit["postcode"],
                    AdministrativeAreaName = (string)hit["state"],
                    LocalityName = (string)hit["city"],
                    ThoroughfareName = (string)hit["street"],
                    StreetNumber = (string)hit["housenumber"] ?? (string)hit["house_number"]
                });
            }
            return placemarkList.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        public Placemark? GetPlacemark(PointLatLng location, out GeoCoderStatusCode status)
        {
            status = GetPlacemarks(location, out var places);
            return places.Count == 0 ? (Placemark?)null : places[0];
        }

        public IReadOnlyList<GraphHopperPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            var status = ReadHits("/geocode?q=" + Uri.EscapeDataString(textQuery.Trim()) + "&limit=10",
                out var hits);
            if (status == GeoCoderStatusCode.ZERO_RESULTS) return new List<GraphHopperPlace>();
            if (status != GeoCoderStatusCode.OK)
                throw new InvalidOperationException("GraphHopper search failed: " + status);
            return hits.Select(hit => new GraphHopperPlace(
                (string)hit["osm_type"] + ":" + (string)hit["osm_id"],
                (string)hit["name"], FormatHitAddress(hit), ReadHitPoint(hit))).ToList();
        }

        private GeoCoderStatusCode ReadHits(string path, out JArray hits)
        {
            hits = new JArray();
            if (string.IsNullOrWhiteSpace(ApiKey)) return GeoCoderStatusCode.REQUEST_DENIED;
            var response = GetProviderResponse(AuthUrl(path));
            if (!response.IsSuccess) return GeocodingStatus(response.StatusCode);
            try
            {
                hits = JObject.Parse(response.Content)["hits"] as JArray;
                return hits == null ? GeoCoderStatusCode.ERROR :
                    hits.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
            }
            catch (JsonException)
            {
                return GeoCoderStatusCode.ERROR;
            }
        }

        private static string FormatAddress(Placemark place) =>
            !string.IsNullOrWhiteSpace(place.Address) ? place.Address :
            string.Join(", ", new[] { place.StreetAddress, place.LocalityName,
                place.AdministrativeAreaName, place.PostalCodeNumber, place.CountryName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));

        private static string FormatHitAddress(JToken hit)
        {
            var street = string.Join(" ", new[] { (string)hit["street"],
                (string)hit["housenumber"] ?? (string)hit["house_number"] }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
            var address = string.Join(", ", new[] { street, (string)hit["city"], (string)hit["state"],
                (string)hit["country"] }.Where(part => !string.IsNullOrWhiteSpace(part)));
            return address.Length > 0 ? address : (string)hit["name"];
        }

        private static PointLatLng? ReadHitPoint(JToken hit)
        {
            var latitude = (double?)hit["point"]?["lat"];
            var longitude = (double?)hit["point"]?["lng"];
            return latitude.HasValue && longitude.HasValue
                ? new PointLatLng(latitude.Value, longitude.Value) : (PointLatLng?)null;
        }

        private static bool ValidPoint(PointLatLng point) => point.Lat >= -90 && point.Lat <= 90 &&
            point.Lng >= -180 && point.Lng <= 180;
    }
}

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
    /// <summary>
    ///     Stadia Maps Geocoding and Search v2.
    /// </summary>
    public abstract partial class StadiaMapProvider : GeocodingProvider, PlacesProvider<StadiaPlace>
    {
        private const string GeocodingBase = "https://api.stadiamaps.com/geocoding/v2/";

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords))
                return GeoCoderStatusCode.INVALID_REQUEST;

            var status = ReadFeatures("search?text=" + Uri.EscapeDataString(keywords.Trim()), out var features);
            if (status != GeoCoderStatusCode.OK)
                return status;

            pointList = features.Select(ReadLocation).Where(point => point.HasValue)
                .Select(point => point.Value).ToList();
            return pointList.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        public PointLatLng? GetPoint(string keywords, out GeoCoderStatusCode status)
        {
            status = GetPoints(keywords, out var points);
            return points.Count == 0 ? (PointLatLng?)null : points[0];
        }

        public GeoCoderStatusCode GetPoints(Placemark placemark, out List<PointLatLng> pointList) =>
            GetPoints(placemark.Address, out pointList);

        public PointLatLng? GetPoint(Placemark placemark, out GeoCoderStatusCode status) =>
            GetPoint(placemark.Address, out status);

        public GeoCoderStatusCode GetPlacemarks(PointLatLng location, out List<Placemark> placemarkList)
        {
            placemarkList = new List<Placemark>();
            if (location.Lat < -90 || location.Lat > 90 || location.Lng < -180 || location.Lng > 180)
                return GeoCoderStatusCode.INVALID_REQUEST;

            var query = "reverse?point.lat=" + location.Lat.ToString(CultureInfo.InvariantCulture) +
                "&point.lon=" + location.Lng.ToString(CultureInfo.InvariantCulture);
            var status = ReadFeatures(query, out var features);
            if (status != GeoCoderStatusCode.OK)
                return status;

            foreach (var feature in features)
            {
                var properties = feature["properties"];
                var address = (string)properties?["formatted_address_line"] ??
                    (string)properties?["name"];
                if (!string.IsNullOrWhiteSpace(address))
                    placemarkList.Add(new Placemark(address));
            }

            return placemarkList.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        public Placemark? GetPlacemark(PointLatLng location, out GeoCoderStatusCode status)
        {
            status = GetPlacemarks(location, out var places);
            return places.Count == 0 ? (Placemark?)null : places[0];
        }

        public IReadOnlyList<StadiaPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
                throw new ArgumentException("A place search query is required.", nameof(textQuery));

            var status = ReadFeatures("search?text=" + Uri.EscapeDataString(textQuery.Trim()),
                out var features);
            if (status != GeoCoderStatusCode.OK)
                throw new InvalidOperationException("Stadia place search failed: " + status);

            return features.Select(feature =>
            {
                var properties = feature["properties"];
                return new StadiaPlace((string)properties?["gid"], (string)properties?["name"],
                    (string)properties?["formatted_address_line"], ReadLocation(feature));
            }).ToList();
        }

        private GeoCoderStatusCode ReadFeatures(string path, out JArray features)
        {
            features = new JArray();
            if (string.IsNullOrEmpty(_authorization))
                return GeoCoderStatusCode.REQUEST_DENIED;

            var response = GetProviderResponse(GeocodingBase + path);
            if (!response.IsSuccess)
            {
                switch (response.StatusCode)
                {
                    case 400: return GeoCoderStatusCode.INVALID_REQUEST;
                    case 401:
                    case 403: return GeoCoderStatusCode.REQUEST_DENIED;
                    case 429: return GeoCoderStatusCode.OVER_QUERY_LIMIT;
                    default: return GeoCoderStatusCode.ERROR;
                }
            }

            try
            {
                var result = JObject.Parse(response.Content);
                if (result["geocoding"]?["error"] != null)
                    return GeoCoderStatusCode.ERROR;
                features = result["features"] as JArray;
                return features == null ? GeoCoderStatusCode.ERROR : GeoCoderStatusCode.OK;
            }
            catch (JsonException)
            {
                return GeoCoderStatusCode.ERROR;
            }
        }

        private static PointLatLng? ReadLocation(JToken feature)
        {
            var coordinates = feature["geometry"]?["coordinates"] as JArray;
            if (coordinates == null || coordinates.Count < 2)
                return null;

            var longitude = (double?)coordinates[0];
            var latitude = (double?)coordinates[1];
            return longitude.HasValue && latitude.HasValue
                ? new PointLatLng(latitude.Value, longitude.Value)
                : (PointLatLng?)null;
        }
    }

    public sealed class StadiaPlace : IMapPlace
    {
        internal StadiaPlace(string id, string displayName, string formattedAddress, PointLatLng? location)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
    }
}

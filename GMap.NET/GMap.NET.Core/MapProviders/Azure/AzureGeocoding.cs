using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class AzureMapProviderBase : GeocodingProvider
    {
        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords)) return GeoCoderStatusCode.INVALID_REQUEST;

            var status = ReadGeocodingFeatures("geocode", "query=" + Uri.EscapeDataString(keywords), out var features);
            if (status != GeoCoderStatusCode.OK) return status;

            pointList = features.Select(feature => ReadPoint(feature["geometry"]?["coordinates"]))
                .Where(point => point.HasValue).Select(point => point.Value).ToList();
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
            var coordinates = FormattableString.Invariant($"{location.Lng},{location.Lat}");
            var status = ReadGeocodingFeatures("reverseGeocode", "coordinates=" + coordinates, out var features);
            if (status != GeoCoderStatusCode.OK) return status;

            foreach (var feature in features)
            {
                var address = feature["properties"]?["address"];
                var formatted = (string)address?["formattedAddress"];
                if (string.IsNullOrWhiteSpace(formatted)) continue;

                placemarkList.Add(new Placemark(formatted)
                {
                    StreetAddress = (string)address["addressLine"],
                    StreetNumber = (string)address["streetNumber"],
                    ThoroughfareName = (string)address["streetName"],
                    LocalityName = (string)address["locality"],
                    PostalCodeNumber = (string)address["postalCode"],
                    CountryName = (string)address["countryRegion"]?["name"],
                    CountryNameCode = (string)address["countryRegion"]?["ISO"],
                    AdministrativeAreaName = (string)(address["adminDistricts"] as JArray)?.First?["name"]
                });
            }

            return placemarkList.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        public Placemark? GetPlacemark(PointLatLng location, out GeoCoderStatusCode status)
        {
            status = GetPlacemarks(location, out var places);
            return places.Count == 0 ? (Placemark?)null : places[0];
        }

        private GeoCoderStatusCode ReadGeocodingFeatures(string endpoint, string query, out JArray features)
        {
            features = null;
            try
            {
                features = ReadAzureJson($"{endpoint}?api-version=2026-01-01&{query}")["features"] as JArray;
                return features == null ? GeoCoderStatusCode.ERROR : GeoCoderStatusCode.OK;
            }
            catch (WebException exception)
            {
                switch (GetHttpStatus(exception))
                {
                    case 400: return GeoCoderStatusCode.INVALID_REQUEST;
                    case 401:
                    case 403: return GeoCoderStatusCode.REQUEST_DENIED;
                    case 429: return GeoCoderStatusCode.OVER_QUERY_LIMIT;
                    default: return GeoCoderStatusCode.ERROR;
                }
            }
            catch (JsonException)
            {
                return GeoCoderStatusCode.ERROR;
            }
        }

        private static string FormatAddress(Placemark place) => !string.IsNullOrWhiteSpace(place.Address)
            ? place.Address
            : string.Join(", ", new[] { place.StreetAddress, place.LocalityName, place.AdministrativeAreaName,
                place.PostalCodeNumber, place.CountryName }.Where(value => !string.IsNullOrWhiteSpace(value)));
    }
}

using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class AzureMapProviderBase : TrafficProvider
    {
        /// <summary>
        ///     Gets the traffic incidents reported by Azure Maps inside the bounds.
        /// </summary>
        public IReadOnlyList<TrafficIncident> GetTrafficIncidents(RectLatLng bounds, out TrafficStatusCode status)
        {
            var incidents = new List<TrafficIncident>();
            if (bounds.WidthLng <= 0 || bounds.HeightLat <= 0)
            {
                status = TrafficStatusCode.INVALID_REQUEST;
                return incidents;
            }

            var bbox = FormattableString.Invariant($"{bounds.Left},{bounds.Bottom},{bounds.Right},{bounds.Top}");
            var url = BaseUrl + "/traffic/incident?api-version=2025-01-01&bbox=" + Uri.EscapeDataString(bbox);
            var response = GetProviderResponse(url, null, request =>
            {
                var key = SubscriptionKey;
                if (!string.IsNullOrWhiteSpace(key)) request.Headers["subscription-key"] = key;
                if (!string.IsNullOrWhiteSpace(Language)) request.Headers["Accept-Language"] = Language;
            });

            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapAzureTrafficStatus(response.StatusCode);
                return incidents;
            }

            JObject result;
            try
            {
                result = JObject.Parse(response.Content);
            }
            catch (Exception)
            {
                status = TrafficStatusCode.EXCEPTION_IN_CODE;
                return incidents;
            }

            foreach (var feature in (result["features"] as JArray) ?? new JArray())
            {
                var properties = feature["properties"];
                incidents.Add(new TrafficIncident
                {
                    Id = (string)feature["id"] ?? (string)properties?["id"],
                    Type = (string)properties?["incidentType"],
                    Severity = ((int?)properties?["severity"])?.ToString(CultureInfo.InvariantCulture),
                    Description = (string)properties?["description"] ?? (string)properties?["title"],
                    RoadName = (string)properties?["title"],
                    Location = ReadAzureTrafficPoint(feature["geometry"]?["coordinates"]),
                    EndLocation = ReadAzureTrafficPoint(properties?["endPoint"]?["coordinates"]),
                    DelaySeconds = (double?)properties?["delay"],
                    StartTime = ReadAzureTrafficDate((string)properties?["startTime"]),
                    EndTime = ReadAzureTrafficDate((string)properties?["endTime"]),
                    IsRoadClosed = (bool?)properties?["isRoadClosed"],
                    Provider = Name
                });
            }

            status = incidents.Count == 0 ? TrafficStatusCode.ZERO_RESULTS : TrafficStatusCode.OK;
            return incidents;
        }

        private static PointLatLng? ReadAzureTrafficPoint(JToken coordinates)
        {
            if (!(coordinates is JArray pair) || pair.Count < 2) return null;
            var lng = (double?)pair[0];
            var lat = (double?)pair[1];
            return lat.HasValue && lng.HasValue ? new PointLatLng(lat.Value, lng.Value) : (PointLatLng?)null;
        }

        private static DateTime? ReadAzureTrafficDate(string value)
        {
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
                out var parsed) ? parsed : (DateTime?)null;
        }

        private static TrafficStatusCode MapAzureTrafficStatus(int httpStatus)
        {
            switch (httpStatus)
            {
                case 200: return TrafficStatusCode.OK;
                case 400: return TrafficStatusCode.INVALID_REQUEST;
                case 401:
                case 403: return TrafficStatusCode.REQUEST_DENIED;
                case 429: return TrafficStatusCode.OVER_QUERY_LIMIT;
                case 0:
                case 500:
                case 502:
                case 503:
                case 504: return TrafficStatusCode.EXCEPTION_IN_CODE;
                default: return TrafficStatusCode.ERROR;
            }
        }
    }
}

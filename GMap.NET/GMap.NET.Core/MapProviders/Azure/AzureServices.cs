using GMap.NET.Geometry;
using System;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class AzureMapProviderBase
    {
        public override MapProviderCapabilities Capabilities => base.Capabilities | MapProviderCapabilities.TrafficIncidents;

        /// <summary>
        ///     Gets the GeoJSON feature collection of traffic incidents within the requested map bounds.
        /// </summary>
        public JObject GetTrafficIncidents(RectLatLng bounds)
        {
            if (bounds.WidthLng <= 0 || bounds.HeightLat <= 0)
                throw new ArgumentException("Traffic incident bounds must have positive width and height.", nameof(bounds));

            var bbox = FormattableString.Invariant($"{bounds.Left},{bounds.Bottom},{bounds.Right},{bounds.Top}");
            return ReadAzureJson("traffic/incident?api-version=2025-01-01&bbox=" + bbox);
        }

        private JObject ReadAzureJson(string path, JObject payload = null)
        {
            var url = BaseUrl + "/" + path;
            var body = payload?.ToString(Formatting.None);
            var response = GetContentUsingHttp(url, body, request =>
            {
                var key = SubscriptionKey;
                if (!string.IsNullOrWhiteSpace(key)) request.Headers["subscription-key"] = key;
                if (!string.IsNullOrWhiteSpace(Language)) request.Headers["Accept-Language"] = Language;
                if (body != null) request.ContentType = "application/geo+json";
            });
            return JObject.Parse(response);
        }

        private static int GetHttpStatus(WebException exception)
        {
            using (var response = exception.Response as HttpWebResponse)
                return response == null ? 0 : (int)response.StatusCode;
        }

        private static PointLatLng? ReadPoint(JToken coordinates)
        {
            if (!(coordinates is JArray pair) || pair.Count < 2) return null;
            var lat = (double?)pair[1];
            var lng = (double?)pair[0];
            return lat.HasValue && lng.HasValue ? new PointLatLng(lat.Value, lng.Value) : (PointLatLng?)null;
        }

        private static JObject PointFeature(PointLatLng point, JObject properties) => new JObject
        {
            ["type"] = "Feature",
            ["geometry"] = new JObject { ["type"] = "Point", ["coordinates"] = new JArray(point.Lng, point.Lat) },
            ["properties"] = properties
        };
    }
}

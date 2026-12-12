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
    ///     Stadia Maps route map matching for GPS traces.
    /// </summary>
    public abstract partial class StadiaMapProvider : RoadsProvider
    {
        public MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            // Map matching always returns the complete road geometry; Stadia has no interpolate toggle.
            var route = new MapRoute("Matched route");
            if (points == null || points.Count < 2 || points.Any(point =>
                point.Lat < -90 || point.Lat > 90 || point.Lng < -180 || point.Lng > 180))
            {
                route.Status = RouteStatusCode.INVALID_REQUEST;
                return route;
            }
            if (string.IsNullOrEmpty(_authorization))
            {
                route.Status = RouteStatusCode.REQUEST_DENIED;
                return route;
            }

            // Stadia accepts an array of coordinate objects as an alternative to a precision-6 polyline.
            var request = new JObject
            {
                ["shape"] = new JArray(points.Select(point => new JObject
                {
                    ["lat"] = point.Lat,
                    ["lon"] = point.Lng
                })),
                ["costing"] = "auto",
                ["units"] = "kilometers"
            };
            var response = GetProviderResponse("https://api.stadiamaps.com/map_match/v1",
                request.ToString(Formatting.None));
            if (!response.IsSuccess)
            {
                route.Status = response.StatusCode == 400 ? RouteStatusCode.INVALID_REQUEST :
                    response.StatusCode == 401 || response.StatusCode == 403 ? RouteStatusCode.REQUEST_DENIED :
                    response.StatusCode == 429 ? RouteStatusCode.OVER_QUERY_LIMIT : RouteStatusCode.ERROR;
                return route;
            }

            try
            {
                var result = JObject.Parse(response.Content);
                if (result["trip"]?["legs"] is JArray legs)
                {
                    foreach (var leg in legs)
                    {
                        var matched = DecodeValhallaShape((string)leg["shape"]);
                        if (route.Points.Count > 0 && matched.Count > 0 &&
                            route.Points[route.Points.Count - 1] == matched[0])
                            matched.RemoveAt(0);
                        route.Points.AddRange(matched);
                    }
                    route.Duration = ((double?)result["trip"]?["summary"]?["time"] ?? 0)
                        .ToString(CultureInfo.InvariantCulture) + " s";
                }
                route.Status = route.Points.Count == 0 ? RouteStatusCode.ZERO_RESULTS : RouteStatusCode.OK;
            }
            catch (Exception exception) when (exception is JsonException || exception is FormatException)
            {
                route.Status = RouteStatusCode.ERROR;
            }
            return route;
        }

        public MapRoute GetRoadsRoute(string points, bool interpolate)
        {
            var parsed = new List<PointLatLng>();
            if (!string.IsNullOrWhiteSpace(points))
            {
                foreach (var pair in points.Split(';'))
                {
                    var values = pair.Split(',');
                    if (values.Length != 2 ||
                        !double.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                        !double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
                        return new MapRoute("Matched route") { Status = RouteStatusCode.INVALID_REQUEST };
                    parsed.Add(new PointLatLng(lat, lng));
                }
            }
            return GetRoadsRoute(parsed, interpolate);
        }
    }
}

using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public sealed partial class GraphHopperMapProvider
    {
        public MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            var route = new MapRoute("Matched route");
            if (points == null || points.Count < 2 || points.Any(point => !ValidPoint(point)))
            {
                route.Status = RouteStatusCode.INVALID_REQUEST;
                return route;
            }
            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                route.Status = RouteStatusCode.REQUEST_DENIED;
                return route;
            }

            XNamespace ns = "http://www.topografix.com/GPX/1/1";
            var gpx = new XDocument(
                new XElement(ns + "gpx",
                    new XAttribute("version", "1.1"), new XAttribute("creator", "GMap.NET"),
                    new XElement(ns + "trk", new XElement(ns + "trkseg",
                        points.Select(point => new XElement(ns + "trkpt",
                            new XAttribute("lat", point.Lat.ToString(CultureInfo.InvariantCulture)),
                            new XAttribute("lon", point.Lng.ToString(CultureInfo.InvariantCulture))))))));
            var response = GetProviderResponse(AuthUrl("/match?profile=car&points_encoded=false"),
                gpx.ToString(SaveOptions.DisableFormatting), null, "application/gpx+xml; charset=utf-8");
            if (!response.IsSuccess)
            {
                route.Status = RoutingStatus(response.StatusCode);
                return route;
            }

            try
            {
                var path = JObject.Parse(response.Content)["paths"]?.First;
                if (path == null)
                {
                    route.Status = RouteStatusCode.ZERO_RESULTS;
                    return route;
                }
                var geometry = interpolate ? path["points"] : path["snapped_waypoints"];
                route.Points.AddRange(ReadCoordinates(geometry?["coordinates"]));
                route.Duration = ((double?)path["time"] / 1000d ?? 0)
                    .ToString(CultureInfo.InvariantCulture) + " s";
                foreach (var instruction in (path["instructions"] as JArray) ?? new JArray())
                {
                    var text = (string)instruction["text"];
                    if (!string.IsNullOrWhiteSpace(text)) route.Instructions.Add(text);
                }
                route.Status = route.Points.Count == 0 ? RouteStatusCode.ZERO_RESULTS : RouteStatusCode.OK;
            }
            catch (Exception error) when (error is JsonException || error is FormatException ||
                                          error is OverflowException)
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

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
        public MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways,
            bool walkingMode, int zoom)
        {
            var status = GetDirections(out GDirections direction, start, end, avoidHighways, false,
                walkingMode, false, true);
            return AsRoute(direction, status);
        }

        public MapRoute GetRoute(string start, string end, bool avoidHighways, bool walkingMode, int zoom)
        {
            var status = GetDirections(out GDirections direction, start, end, avoidHighways, false,
                walkingMode, false, true);
            return AsRoute(direction, status);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric) =>
            GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor, metric);

        public DirectionsStatusCode GetDirections(out GDirections direction, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric) =>
            GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor, metric);

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start,
            IEnumerable<PointLatLng> wayPoints, PointLatLng end, bool avoidHighways, bool avoidTolls,
            bool walkingMode, bool sensor, bool metric)
        {
            var points = new List<PointLatLng> { start };
            if (wayPoints != null) points.AddRange(wayPoints);
            points.Add(end);
            var routes = RequestRoutes(points, avoidHighways, avoidTolls, walkingMode, out var status);
            direction = routes.FirstOrDefault();
            return status;
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start,
            IEnumerable<string> wayPoints, string end, bool avoidHighways, bool avoidTolls,
            bool walkingMode, bool sensor, bool metric)
        {
            direction = null;
            var names = new List<string> { start };
            if (wayPoints != null) names.AddRange(wayPoints);
            names.Add(end);
            if (names.Any(string.IsNullOrWhiteSpace)) return DirectionsStatusCode.INVALID_REQUEST;
            if (string.IsNullOrWhiteSpace(ApiKey)) return DirectionsStatusCode.REQUEST_DENIED;
            var points = new List<PointLatLng>();
            foreach (var name in names)
            {
                var point = GetPoint(name, out var geocodeStatus);
                if (!point.HasValue) return DirectionStatus(geocodeStatus);
                points.Add(point.Value);
            }

            var routes = RequestRoutes(points, avoidHighways, avoidTolls, walkingMode, out var status);
            direction = routes.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric) =>
            RequestRoutes(new[] { start, end }, avoidHighways, avoidTolls, walkingMode, out status);

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, string start,
            string end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            if (string.IsNullOrWhiteSpace(start) || string.IsNullOrWhiteSpace(end))
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return new List<GDirections>();
            }
            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                status = DirectionsStatusCode.REQUEST_DENIED;
                return new List<GDirections>();
            }
            var origin = GetPoint(start, out var geocodeStatus);
            if (!origin.HasValue)
            {
                status = DirectionStatus(geocodeStatus);
                return new List<GDirections>();
            }

            var destination = GetPoint(end, out geocodeStatus);
            if (!destination.HasValue)
            {
                status = DirectionStatus(geocodeStatus);
                return new List<GDirections>();
            }
            return RequestRoutes(new[] { origin.Value, destination.Value }, avoidHighways, avoidTolls,
                walkingMode, out status);
        }

        private List<GDirections> RequestRoutes(IEnumerable<PointLatLng> stops, bool avoidHighways,
            bool avoidTolls, bool walkingMode, out DirectionsStatusCode status)
        {
            var directions = new List<GDirections>();
            var points = stops.ToList();
            if (points.Count < 2 || points.Any(point => !ValidPoint(point)))
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return directions;
            }
            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                status = DirectionsStatusCode.REQUEST_DENIED;
                return directions;
            }

            // POST /route expects [longitude, latitude]; points_encoded=false avoids ambiguous
            // two- vs three-dimensional polyline decoding.
            var payload = new JObject
            {
                ["profile"] = walkingMode ? "foot" : "car",
                ["points_encoded"] = false,
                ["instructions"] = true,
                ["points"] = new JArray(points.Select(point => new JArray(point.Lng, point.Lat)))
            };
            if (!walkingMode && (avoidHighways || avoidTolls))
            {
                var priority = new JArray();
                if (avoidHighways)
                    priority.Add(new JObject { ["if"] = "road_class == MOTORWAY", ["multiply_by"] = 0 });
                if (avoidTolls)
                    priority.Add(new JObject { ["if"] = "toll == ALL || toll == HGV",
                        ["multiply_by"] = 0 });
                payload["ch.disable"] = true;
                payload["custom_model"] = new JObject { ["priority"] = priority };
            }

            var response = GetProviderResponse(AuthUrl("/route"), payload.ToString(Formatting.None));
            if (!response.IsSuccess)
            {
                status = DirectionStatus(RoutingStatus(response.StatusCode));
                return directions;
            }

            try
            {
                var result = JObject.Parse(response.Content);
                if (!(result["paths"] is JArray paths))
                {
                    status = DirectionsStatusCode.UNKNOWN_ERROR;
                    return directions;
                }
                foreach (var path in paths)
                {
                    var route = ReadPath(path, points[0], points[points.Count - 1],
                        walkingMode ? "walking" : "driving");
                    if (route.Route.Count > 0) directions.Add(route);
                }
                status = directions.Count == 0 ? DirectionsStatusCode.ZERO_RESULTS : DirectionsStatusCode.OK;
            }
            catch (Exception error) when (error is JsonException || error is FormatException ||
                                          error is OverflowException)
            {
                status = DirectionsStatusCode.UNKNOWN_ERROR;
            }
            return directions;
        }

        private static GDirections ReadPath(JToken path, PointLatLng start, PointLatLng end, string mode)
        {
            var geometry = ReadCoordinates(path["points"]?["coordinates"]);
            var distance = (double?)path["distance"] ?? 0;
            var time = (double?)path["time"] ?? 0; // milliseconds
            var steps = new List<GDirectionStep>();
            foreach (var instruction in (path["instructions"] as JArray) ?? new JArray())
            {
                var interval = instruction["interval"] as JArray;
                var first = Math.Min(Math.Max((int?)interval?[0] ?? 0, 0), Math.Max(geometry.Count - 1, 0));
                var last = Math.Min(Math.Max((int?)interval?[1] ?? first, 0), Math.Max(geometry.Count - 1, 0));
                steps.Add(new GDirectionStep
                {
                    TravelMode = mode,
                    HtmlInstructions = (string)instruction["text"],
                    StartLocation = geometry.Count > 0 ? geometry[first] : start,
                    EndLocation = geometry.Count > 0 ? geometry[last] : end,
                    Distance = ((double?)instruction["distance"] ?? 0)
                        .ToString(CultureInfo.InvariantCulture) + " m",
                    Duration = ((double?)instruction["time"] ?? 0) / 1000d +
                        " s"
                });
            }
            return new GDirections
            {
                Summary = "Route",
                StartLocation = geometry.Count > 0 ? geometry[0] : start,
                EndLocation = geometry.Count > 0 ? geometry[geometry.Count - 1] : end,
                Route = geometry,
                Steps = steps,
                Distance = distance.ToString(CultureInfo.InvariantCulture) + " m",
                DistanceValue = (uint)Math.Min(Math.Max(distance, 0), uint.MaxValue),
                Duration = (time / 1000d).ToString(CultureInfo.InvariantCulture) + " s",
                DurationValue = (uint)Math.Min(Math.Max(time / 1000d, 0), uint.MaxValue)
            };
        }

        private static List<PointLatLng> ReadCoordinates(JToken coordinates)
        {
            var result = new List<PointLatLng>();
            if (!(coordinates is JArray pairs)) return result;
            foreach (var pair in pairs)
            {
                if (!(pair is JArray values) || values.Count < 2) continue;
                var longitude = (double?)values[0];
                var latitude = (double?)values[1];
                if (longitude.HasValue && latitude.HasValue)
                    result.Add(new PointLatLng(latitude.Value, longitude.Value));
            }
            return result;
        }

        private static DirectionsStatusCode DirectionStatus(RouteStatusCode status)
        {
            switch (status)
            {
                case RouteStatusCode.INVALID_REQUEST: return DirectionsStatusCode.INVALID_REQUEST;
                case RouteStatusCode.REQUEST_DENIED: return DirectionsStatusCode.REQUEST_DENIED;
                case RouteStatusCode.OVER_QUERY_LIMIT: return DirectionsStatusCode.OVER_QUERY_LIMIT;
                case RouteStatusCode.ZERO_RESULTS: return DirectionsStatusCode.ZERO_RESULTS;
                default: return DirectionsStatusCode.UNKNOWN_ERROR;
            }
        }

        private static DirectionsStatusCode DirectionStatus(GeoCoderStatusCode status)
        {
            switch (status)
            {
                case GeoCoderStatusCode.INVALID_REQUEST: return DirectionsStatusCode.INVALID_REQUEST;
                case GeoCoderStatusCode.REQUEST_DENIED: return DirectionsStatusCode.REQUEST_DENIED;
                case GeoCoderStatusCode.OVER_QUERY_LIMIT: return DirectionsStatusCode.OVER_QUERY_LIMIT;
                case GeoCoderStatusCode.ZERO_RESULTS: return DirectionsStatusCode.ZERO_RESULTS;
                default: return DirectionsStatusCode.UNKNOWN_ERROR;
            }
        }

        private static MapRoute AsRoute(GDirections direction, DirectionsStatusCode status)
        {
            var route = direction == null ? new MapRoute("Route") :
                new MapRoute(direction.Route, direction.Summary);
            route.Status = status == DirectionsStatusCode.OK ? RouteStatusCode.OK :
                status == DirectionsStatusCode.ZERO_RESULTS ? RouteStatusCode.ZERO_RESULTS :
                status == DirectionsStatusCode.REQUEST_DENIED ? RouteStatusCode.REQUEST_DENIED :
                status == DirectionsStatusCode.INVALID_REQUEST ? RouteStatusCode.INVALID_REQUEST :
                status == DirectionsStatusCode.OVER_QUERY_LIMIT ? RouteStatusCode.OVER_QUERY_LIMIT :
                RouteStatusCode.ERROR;
            if (direction != null)
            {
                route.Duration = direction.Duration;
                route.Instructions = direction.Steps.Select(step => step.HtmlInstructions)
                    .Where(text => !string.IsNullOrWhiteSpace(text)).ToList();
            }
            return route;
        }
    }
}

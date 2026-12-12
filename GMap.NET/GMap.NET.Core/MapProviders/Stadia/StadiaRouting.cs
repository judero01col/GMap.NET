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
    ///     Stadia Maps Valhalla turn-by-turn routing.
    /// </summary>
    public abstract partial class StadiaMapProvider : DirectionsProvider, RoutingProvider
    {
        private const string RouteUrl = "https://api.stadiamaps.com/route/v1";

        public MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways,
            bool walkingMode, int zoom)
        {
            var status = GetDirections(out GDirections direction, start, end, avoidHighways, false,
                walkingMode, false, true);
            return ToRoute(status, direction);
        }

        public MapRoute GetRoute(string start, string end, bool avoidHighways, bool walkingMode, int zoom)
        {
            var status = GetDirections(out GDirections direction, start, end, avoidHighways, false,
                walkingMode, false, true);
            return ToRoute(status, direction);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric) =>
            GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor, metric);

        public DirectionsStatusCode GetDirections(out GDirections direction, string start,
            string end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric) =>
            GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor, metric);

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start,
            IEnumerable<PointLatLng> wayPoints, PointLatLng end, bool avoidHighways, bool avoidTolls,
            bool walkingMode, bool sensor, bool metric)
        {
            var points = new List<PointLatLng> { start };
            if (wayPoints != null) points.AddRange(wayPoints);
            points.Add(end);
            var directions = RequestRoutes(points, avoidHighways, avoidTolls, walkingMode, out var status);
            direction = directions.FirstOrDefault();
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
            var points = new List<PointLatLng>();
            foreach (var name in names)
            {
                var point = GetPoint(name, out var status);
                if (!point.HasValue) return ToDirectionStatus(status);
                points.Add(point.Value);
            }

            var directions = RequestRoutes(points, avoidHighways, avoidTolls, walkingMode, out var routeStatus);
            direction = directions.FirstOrDefault();
            return routeStatus;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric) =>
            RequestRoutes(new[] { start, end }, avoidHighways, avoidTolls, walkingMode, out status);

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, string start,
            string end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            var first = GetPoint(start, out var geoStatus);
            if (!first.HasValue)
            {
                status = ToDirectionStatus(geoStatus);
                return new List<GDirections>();
            }
            var last = GetPoint(end, out geoStatus);
            if (!last.HasValue)
            {
                status = ToDirectionStatus(geoStatus);
                return new List<GDirections>();
            }
            return RequestRoutes(new[] { first.Value, last.Value }, avoidHighways, avoidTolls,
                walkingMode, out status);
        }

        private List<GDirections> RequestRoutes(IEnumerable<PointLatLng> stops, bool avoidHighways,
            bool avoidTolls, bool walkingMode, out DirectionsStatusCode status)
        {
            var directions = new List<GDirections>();
            if (string.IsNullOrEmpty(_authorization))
            {
                status = DirectionsStatusCode.REQUEST_DENIED;
                return directions;
            }

            var points = stops.ToList();
            if (points.Count < 2 || points.Count > 50 || points.Any(point =>
                point.Lat < -90 || point.Lat > 90 || point.Lng < -180 || point.Lng > 180))
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return directions;
            }

            var costing = walkingMode ? "pedestrian" : "auto";
            var request = new JObject
            {
                ["locations"] = new JArray(points.Select(point => new JObject
                {
                    ["lat"] = point.Lat,
                    ["lon"] = point.Lng,
                    ["type"] = "break"
                })),
                ["costing"] = costing,
                ["units"] = "kilometers"
            };
            if (!walkingMode && (avoidHighways || avoidTolls))
            {
                request["costing_options"] = new JObject
                {
                    ["auto"] = new JObject
                    {
                        ["use_highways"] = avoidHighways ? 0 : 1,
                        ["use_tolls"] = avoidTolls ? 0 : 1
                    }
                };
            }

            var response = GetProviderResponse(RouteUrl, request.ToString(Formatting.None));
            if (!response.IsSuccess)
            {
                switch (response.StatusCode)
                {
                    case 400: status = DirectionsStatusCode.INVALID_REQUEST; break;
                    case 401:
                    case 403: status = DirectionsStatusCode.REQUEST_DENIED; break;
                    case 429: status = DirectionsStatusCode.OVER_QUERY_LIMIT; break;
                    default: status = DirectionsStatusCode.UNKNOWN_ERROR; break;
                }
                return directions;
            }

            try
            {
                var result = JObject.Parse(response.Content);
                if (result["trip"]?["legs"] is JArray legs && legs.Count > 0)
                {
                    var route = ReadRoute(result["trip"], points[0], points[points.Count - 1], costing);
                    if (route.Route.Count > 0) directions.Add(route);
                }
                status = directions.Count == 0 ? DirectionsStatusCode.ZERO_RESULTS : DirectionsStatusCode.OK;
            }
            catch (Exception exception) when (exception is JsonException || exception is FormatException ||
                                              exception is OverflowException)
            {
                status = DirectionsStatusCode.UNKNOWN_ERROR;
            }
            return directions;
        }

        private static GDirections ReadRoute(JToken trip, PointLatLng start, PointLatLng end,
            string costing)
        {
            var route = new List<PointLatLng>();
            var steps = new List<GDirectionStep>();
            foreach (var leg in trip["legs"])
            {
                var points = DecodeValhallaShape((string)leg["shape"]);
                if (route.Count > 0 && points.Count > 0 && route[route.Count - 1] == points[0])
                    points.RemoveAt(0);
                route.AddRange(points);
                foreach (var maneuver in (leg["maneuvers"] as JArray) ?? new JArray())
                {
                    steps.Add(new GDirectionStep
                    {
                        TravelMode = costing,
                        HtmlInstructions = (string)maneuver["instruction"],
                        Distance = ((double?)maneuver["length"] ?? 0).ToString(CultureInfo.InvariantCulture) + " km",
                        Duration = ((double?)maneuver["time"] ?? 0).ToString(CultureInfo.InvariantCulture) + " s"
                    });
                }
            }

            var length = (double?)trip["summary"]?["length"] ?? 0;
            var seconds = (double?)trip["summary"]?["time"] ?? 0;
            return new GDirections
            {
                Summary = "Route",
                StartLocation = route.Count > 0 ? route[0] : start,
                EndLocation = route.Count > 0 ? route[route.Count - 1] : end,
                Route = route,
                Steps = steps,
                Distance = length.ToString(CultureInfo.InvariantCulture) + " km",
                DistanceValue = (uint)(length * 1000),
                Duration = seconds.ToString(CultureInfo.InvariantCulture) + " s",
                DurationValue = (uint)seconds
            };
        }

        private static List<PointLatLng> DecodeValhallaShape(string encoded)
        {
            var points = new List<PointLatLng>();
            if (string.IsNullOrEmpty(encoded)) return points;
            var latitude = 0L;
            var longitude = 0L;
            var index = 0;
            while (index < encoded.Length)
            {
                latitude += ReadDelta(encoded, ref index);
                longitude += ReadDelta(encoded, ref index);
                points.Add(new PointLatLng(latitude / 1e6, longitude / 1e6));
            }
            return points;
        }

        private static long ReadDelta(string shape, ref int index)
        {
            var value = 0L;
            var shift = 0;
            int digit;
            do
            {
                if (index >= shape.Length || shift > 60)
                    throw new FormatException("Invalid Valhalla route shape.");
                digit = shape[index++] - 63;
                if (digit < 0 || digit > 63)
                    throw new FormatException("Invalid Valhalla route shape.");
                value |= (long)(digit & 31) << shift;
                shift += 5;
            } while (digit >= 32);
            return (value & 1) != 0 ? ~(value >> 1) : value >> 1;
        }

        private static DirectionsStatusCode ToDirectionStatus(GeoCoderStatusCode status)
        {
            switch (status)
            {
                case GeoCoderStatusCode.ZERO_RESULTS: return DirectionsStatusCode.ZERO_RESULTS;
                case GeoCoderStatusCode.INVALID_REQUEST: return DirectionsStatusCode.INVALID_REQUEST;
                case GeoCoderStatusCode.REQUEST_DENIED: return DirectionsStatusCode.REQUEST_DENIED;
                case GeoCoderStatusCode.OVER_QUERY_LIMIT: return DirectionsStatusCode.OVER_QUERY_LIMIT;
                default: return DirectionsStatusCode.UNKNOWN_ERROR;
            }
        }

        private static MapRoute ToRoute(DirectionsStatusCode status, GDirections direction)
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
                    .Where(value => !string.IsNullOrWhiteSpace(value)).ToList();
            }
            return route;
        }
    }
}

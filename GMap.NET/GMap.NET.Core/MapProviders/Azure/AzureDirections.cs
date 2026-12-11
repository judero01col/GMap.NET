using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class AzureMapProviderBase : DirectionsProvider, RoutingProvider
    {
        private const string RouteDirectionsEndpoint = "/route/directions/json";

        public MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways, bool walkingMode, int zoom)
        {
            var directions = GetAzureDirections(new[] { start, end }, avoidHighways, walkingMode, false, out var status);
            return ToMapRoute(status, directions.FirstOrDefault());
        }

        public MapRoute GetRoute(string start, string end, bool avoidHighways, bool walkingMode, int zoom)
        {
            var origin = GetPoint(start, out var geocoderStatus);
            var destination = GetPoint(end, out geocoderStatus);
            if (!origin.HasValue || !destination.HasValue)
            {
                return new MapRoute("Route")
                {
                    Status = geocoderStatus == GeoCoderStatusCode.ZERO_RESULTS
                        ? RouteStatusCode.ZERO_RESULTS
                        : RouteStatusCode.INVALID_REQUEST
                };
            }

            return GetRoute(origin.Value, destination.Value, avoidHighways, walkingMode, zoom);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start, PointLatLng end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor,
                metric);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor,
                metric);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start,
            IEnumerable<PointLatLng> wayPoints, PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode,
            bool sensor, bool metric)
        {
            var points = new List<PointLatLng> { start };
            if (wayPoints != null)
            {
                points.AddRange(wayPoints);
            }

            points.Add(end);

            var directions = GetAzureDirections(points, avoidHighways, walkingMode, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start,
            IEnumerable<string> wayPoints, string end, bool avoidHighways, bool avoidTolls, bool walkingMode,
            bool sensor, bool metric)
        {
            var points = new List<PointLatLng>();
            var origin = GetPoint(start, out var geocoderStatus);
            if (!origin.HasValue)
            {
                direction = null;
                return MapAzureDirectionsStatus(geocoderStatus);
            }

            points.Add(origin.Value);

            if (wayPoints != null)
            {
                foreach (var wayPoint in wayPoints)
                {
                    var point = GetPoint(wayPoint, out geocoderStatus);
                    if (!point.HasValue)
                    {
                        direction = null;
                        return MapAzureDirectionsStatus(geocoderStatus);
                    }

                    points.Add(point.Value);
                }
            }

            var destination = GetPoint(end, out geocoderStatus);
            if (!destination.HasValue)
            {
                direction = null;
                return MapAzureDirectionsStatus(geocoderStatus);
            }

            points.Add(destination.Value);

            var directions = GetAzureDirections(points, avoidHighways, walkingMode, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetAzureDirections(new[] { start, end }, avoidHighways, walkingMode, true, out status);
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            var origin = GetPoint(start, out var geocoderStatus);
            var destination = GetPoint(end, out geocoderStatus);
            if (!origin.HasValue || !destination.HasValue)
            {
                status = MapAzureDirectionsStatus(geocoderStatus);
                return Array.Empty<GDirections>();
            }

            return GetAzureDirections(new[] { origin.Value, destination.Value }, avoidHighways, walkingMode, true,
                out status);
        }

        private IReadOnlyList<GDirections> GetAzureDirections(IReadOnlyList<PointLatLng> points, bool avoidHighways,
            bool walkingMode, bool alternatives, out DirectionsStatusCode status)
        {
            if (points == null || points.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var query = string.Join(":", points.Select(point =>
                FormattableString.Invariant($"{point.Lat},{point.Lng}")));
            var url = AddSubscriptionKey(BaseUrl + RouteDirectionsEndpoint +
                "?api-version=2025-01-01&instructionsType=text&computeTravelTimeFor=all" +
                "&routeRepresentation=polyline&travelMode=" + (walkingMode ? "pedestrian" : "car") +
                "&query=" + Uri.EscapeDataString(query));

            var avoid = new List<string>();
            if (avoidHighways) avoid.Add("highways");
            if (avoid.Count > 0) url += "&avoid=" + string.Join(",", avoid);

            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapAzureDirectionsHttpStatus(response.StatusCode);
                return Array.Empty<GDirections>();
            }

            JObject result;
            try
            {
                result = JObject.Parse(response.Content);
            }
            catch (Exception)
            {
                status = DirectionsStatusCode.EXCEPTION_IN_CODE;
                return Array.Empty<GDirections>();
            }

            var routes = result["routes"] as JArray;
            if (routes == null || routes.Count == 0)
            {
                status = DirectionsStatusCode.ZERO_RESULTS;
                return Array.Empty<GDirections>();
            }

            status = DirectionsStatusCode.OK;
            return routes.Select(route => ReadAzureDirections(route, points)).ToList();
        }

        private static GDirections ReadAzureDirections(JToken route, IReadOnlyList<PointLatLng> stops)
        {
            var points = new List<PointLatLng>();
            foreach (var leg in (route["legs"] as JArray) ?? new JArray())
            {
                foreach (var point in (leg["points"] as JArray) ?? new JArray())
                {
                    var location = ReadAzureRoutePoint(point);
                    if (location.HasValue) points.Add(location.Value);
                }
            }

            var steps = new List<GDirectionStep>();
            foreach (var instruction in (route["guidance"]?["instructions"] as JArray) ?? new JArray())
            {
                var location = ReadAzureRoutePoint(instruction["point"]) ?? PointLatLng.Empty;
                steps.Add(new GDirectionStep
                {
                    TravelMode = "DRIVING",
                    StartLocation = location,
                    EndLocation = location,
                    Distance = FormatAzureDistance((double?)instruction["routeOffsetInMeters"] ?? 0),
                    Duration = FormatAzureDuration((double?)instruction["travelTimeInSeconds"] ?? 0),
                    HtmlInstructions = (string)instruction["message"],
                    Points = new List<PointLatLng> { location }
                });
            }

            var summary = route["summary"];
            var distance = (double?)summary?["lengthInMeters"] ?? 0;
            var duration = (double?)summary?["travelTimeInSeconds"] ?? 0;
            return new GDirections
            {
                Summary = "Route",
                Copyrights = "© Microsoft Corporation",
                StartAddress = stops[0].ToString(),
                EndAddress = stops[stops.Count - 1].ToString(),
                StartLocation = points.FirstOrDefault(),
                EndLocation = points.LastOrDefault(),
                Distance = FormatAzureDistance(distance),
                DistanceValue = (uint)Math.Round(distance),
                Duration = FormatAzureDuration(duration),
                DurationValue = (uint)Math.Round(duration),
                Route = points,
                Steps = steps
            };
        }

        private static MapRoute ToMapRoute(DirectionsStatusCode status, GDirections direction)
        {
            if (direction == null)
            {
                return new MapRoute("Route") { Status = MapRouteStatus(status) };
            }

            return new MapRoute(direction.Route, direction.Summary ?? "Route")
            {
                Status = RouteStatusCode.OK,
                Duration = direction.Duration,
                Instructions = direction.Steps.Select(step => step.HtmlInstructions)
                    .Where(value => !string.IsNullOrWhiteSpace(value)).ToList()
            };
        }

        private static PointLatLng? ReadAzureRoutePoint(JToken point)
        {
            var latitude = (double?)point?["latitude"] ?? (double?)point?["lat"];
            var longitude = (double?)point?["longitude"] ?? (double?)point?["lon"];
            return latitude.HasValue && longitude.HasValue
                ? new PointLatLng(latitude.Value, longitude.Value)
                : (PointLatLng?)null;
        }

        private static string FormatAzureDistance(double meters)
        {
            return meters >= 1000
                ? (meters / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " km"
                : Math.Round(meters).ToString(CultureInfo.InvariantCulture) + " m";
        }

        private static string FormatAzureDuration(double seconds)
        {
            return TimeSpan.FromSeconds(seconds).ToString("hh\\:mm\\:ss", CultureInfo.InvariantCulture);
        }

        private static DirectionsStatusCode MapAzureDirectionsStatus(GeoCoderStatusCode status)
        {
            switch (status)
            {
                case GeoCoderStatusCode.OK: return DirectionsStatusCode.OK;
                case GeoCoderStatusCode.ZERO_RESULTS: return DirectionsStatusCode.ZERO_RESULTS;
                case GeoCoderStatusCode.INVALID_REQUEST: return DirectionsStatusCode.INVALID_REQUEST;
                case GeoCoderStatusCode.OVER_QUERY_LIMIT: return DirectionsStatusCode.OVER_QUERY_LIMIT;
                case GeoCoderStatusCode.REQUEST_DENIED: return DirectionsStatusCode.REQUEST_DENIED;
                case GeoCoderStatusCode.NOT_SUPPORTED: return DirectionsStatusCode.NOT_SUPPORTED;
                default: return DirectionsStatusCode.EXCEPTION_IN_CODE;
            }
        }

        private static DirectionsStatusCode MapAzureDirectionsHttpStatus(int httpStatus)
        {
            switch (httpStatus)
            {
                case 200: return DirectionsStatusCode.OK;
                case 400: return DirectionsStatusCode.INVALID_REQUEST;
                case 401:
                case 403: return DirectionsStatusCode.REQUEST_DENIED;
                case 404: return DirectionsStatusCode.NOT_FOUND;
                case 429: return DirectionsStatusCode.OVER_QUERY_LIMIT;
                case 0:
                case 500:
                case 502:
                case 503:
                case 504: return DirectionsStatusCode.EXCEPTION_IN_CODE;
                default: return DirectionsStatusCode.UNKNOWN_ERROR;
            }
        }

        private static RouteStatusCode MapRouteStatus(DirectionsStatusCode status)
        {
            switch (status)
            {
                case DirectionsStatusCode.OK: return RouteStatusCode.OK;
                case DirectionsStatusCode.ZERO_RESULTS:
                case DirectionsStatusCode.NOT_FOUND: return RouteStatusCode.ZERO_RESULTS;
                case DirectionsStatusCode.INVALID_REQUEST: return RouteStatusCode.INVALID_REQUEST;
                case DirectionsStatusCode.OVER_QUERY_LIMIT: return RouteStatusCode.OVER_QUERY_LIMIT;
                case DirectionsStatusCode.REQUEST_DENIED: return RouteStatusCode.REQUEST_DENIED;
                case DirectionsStatusCode.NOT_SUPPORTED: return RouteStatusCode.NOT_SUPPORTED;
                default: return RouteStatusCode.EXCEPTION_IN_CODE;
            }
        }
    }
}

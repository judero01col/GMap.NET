using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using GMap.NET.Projections;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class GoogleMapProviderBase
    {
        private const string RoutesEndpoint = "https://routes.googleapis.com/directions/v2:computeRoutes";
        private const string RouteFields = "routes.description,routes.polyline.encodedPolyline,routes.warnings," +
            "routes.localizedValues.duration.text,routes.legs.steps.navigationInstruction.instructions";
        private const string DirectionsFields = RouteFields + ",routes.distanceMeters,routes.duration," +
            "routes.localizedValues.distance.text,routes.legs.startLocation.latLng,routes.legs.endLocation.latLng," +
            "routes.legs.steps.startLocation.latLng,routes.legs.steps.endLocation.latLng," +
            "routes.legs.steps.travelMode,routes.legs.steps.polyline.encodedPolyline," +
            "routes.legs.steps.localizedValues.distance.text,routes.legs.steps.localizedValues.staticDuration.text";

        public virtual MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways, bool walkingMode,
            int zoom)
        {
            return GetComputedRoute(RouteWaypoint(start), RouteWaypoint(end), avoidHighways, walkingMode);
        }

        public virtual MapRoute GetRoute(string start, string end, bool avoidHighways, bool walkingMode, int zoom)
        {
            return GetComputedRoute(RouteWaypoint(start), RouteWaypoint(end), avoidHighways, walkingMode);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start, PointLatLng end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor, metric);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetDirections(out direction, start, null, end, avoidHighways, avoidTolls, walkingMode, sensor, metric);
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, PointLatLng start,
            IEnumerable<PointLatLng> wayPoints, PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode,
            bool sensor, bool metric)
        {
            var routes = GetComputedDirections(RouteWaypoint(start), RouteWaypoint(end), wayPoints?.Select(RouteWaypoint),
                avoidHighways, avoidTolls, walkingMode, metric, false, out var status);
            direction = routes.FirstOrDefault();
            return status;
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start,
            IEnumerable<string> wayPoints, string end, bool avoidHighways, bool avoidTolls, bool walkingMode,
            bool sensor, bool metric)
        {
            var routes = GetComputedDirections(RouteWaypoint(start), RouteWaypoint(end), wayPoints?.Select(RouteWaypoint),
                avoidHighways, avoidTolls, walkingMode, metric, false, out var status);
            direction = routes.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetComputedDirections(RouteWaypoint(start), RouteWaypoint(end), null, avoidHighways, avoidTolls,
                walkingMode, metric, true, out status);
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetComputedDirections(RouteWaypoint(start), RouteWaypoint(end), null, avoidHighways, avoidTolls,
                walkingMode, metric, true, out status);
        }

        private MapRoute GetComputedRoute(JObject origin, JObject destination, bool avoidHighways, bool walkingMode)
        {
            try
            {
                var routes = ComputeRoutes(origin, destination, null, avoidHighways, false, walkingMode, true, false,
                    RouteFields, out var status, out var errorCode);
                if (status != DirectionsStatusCode.OK)
                {
                    return new MapRoute("Route")
                    {
                        Status = MapRouteStatus(status),
                        ErrorCode = errorCode,
                        ErrorMessage = errorCode == 0 ? null : "Google Routes API returned HTTP " + errorCode
                    };
                }

                var route = routes[0];
                return new MapRoute(DecodeRoutePolyline(route), (string)route["description"] ?? "Route")
                {
                    Status = RouteStatusCode.OK,
                    Duration = (string)route["localizedValues"]?["duration"]?["text"],
                    WarningMessage = route["warnings"] == null ? null : string.Join(Environment.NewLine, route["warnings"].Values<string>()),
                    Instructions = RouteSteps(route).Select(step => (string)step["navigationInstruction"]?["instructions"])
                        .Where(instruction => !string.IsNullOrEmpty(instruction)).ToList()
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Compute Routes: " + ex.GetType().Name);
                return new MapRoute("Route") { Status = RouteStatusCode.EXCEPTION_IN_CODE };
            }
        }

        private IReadOnlyList<GDirections> GetComputedDirections(JObject origin, JObject destination,
            IEnumerable<JObject> waypoints, bool avoidHighways, bool avoidTolls, bool walkingMode, bool metric,
            bool alternatives, out DirectionsStatusCode status)
        {
            try
            {
                var routes = ComputeRoutes(origin, destination, waypoints, avoidHighways, avoidTolls, walkingMode,
                    metric, alternatives, DirectionsFields, out status, out _);
                return routes.Select(route => ReadDirections(route, (string)origin["address"],
                    (string)destination["address"])).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Compute Routes directions: " + ex.GetType().Name);
                status = DirectionsStatusCode.EXCEPTION_IN_CODE;
                return Array.Empty<GDirections>();
            }
        }

        private JArray ComputeRoutes(JObject origin, JObject destination, IEnumerable<JObject> waypoints,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool metric, bool alternatives,
            string fields, out DirectionsStatusCode status, out int errorCode)
        {
            errorCode = 0;

            if (origin == null || destination == null)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return new JArray();
            }

            var apiKey = ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                status = DirectionsStatusCode.REQUEST_DENIED;
                return new JArray();
            }

            var stops = waypoints?.ToList();
            if (stops?.Contains(null) == true || stops?.Count > 25)
            {
                status = stops.Count > 25 ? DirectionsStatusCode.MAX_WAYPOINTS_EXCEEDED : DirectionsStatusCode.INVALID_REQUEST;
                return new JArray();
            }

            var body = new JObject
            {
                ["origin"] = origin,
                ["destination"] = destination,
                ["travelMode"] = walkingMode ? "WALK" : "DRIVE",
                ["languageCode"] = LanguageStr,
                ["units"] = metric ? "METRIC" : "IMPERIAL",
                ["computeAlternativeRoutes"] = alternatives
            };
            if (stops?.Count > 0)
            {
                body["intermediates"] = new JArray(stops);
            }

            if (!walkingMode && (avoidHighways || avoidTolls))
            {
                body["routeModifiers"] = new JObject { ["avoidHighways"] = avoidHighways, ["avoidTolls"] = avoidTolls };
            }

            try
            {
                var response = PostGoogleMapsJson(RoutesEndpoint, apiKey, fields, body);
                if (response["error"] is JObject error)
                {
                    errorCode = (int?)error["code"] ?? 0;
                    status = RouteHttpStatus(errorCode);
                    return new JArray();
                }

                var routes = response["routes"] as JArray ?? new JArray();
                status = routes.Count == 0 ? DirectionsStatusCode.ZERO_RESULTS : DirectionsStatusCode.OK;
                return routes;
            }
            catch (WebException ex)
            {
                using (var response = ex.Response as HttpWebResponse)
                {
                    errorCode = (int?)response?.StatusCode ?? 0;
                    status = RouteHttpStatus(errorCode);
                    return new JArray();
                }
            }
        }

        private static JObject RouteWaypoint(string address)
        {
            return string.IsNullOrWhiteSpace(address) ? null : new JObject { ["address"] = address };
        }

        private static JObject RouteWaypoint(PointLatLng point)
        {
            return new JObject
            {
                ["location"] = new JObject
                {
                    ["latLng"] = new JObject { ["latitude"] = point.Lat, ["longitude"] = point.Lng }
                }
            };
        }

        private static List<PointLatLng> DecodeRoutePolyline(JToken route)
        {
            var points = new List<PointLatLng>();
            var polyline = (string)route["polyline"]?["encodedPolyline"];
            if (!string.IsNullOrEmpty(polyline))
            {
                PureProjection.PolylineDecode(points, polyline);
            }

            return points;
        }

        private static IEnumerable<JToken> RouteSteps(JToken route)
        {
            return (route["legs"] ?? new JArray()).SelectMany(leg => leg["steps"] ?? new JArray());
        }

        private static PointLatLng ReadRouteLocation(JToken location)
        {
            // Google's JSON can omit zero-valued latitude or longitude.
            var coordinates = location?["latLng"];
            return coordinates == null ? PointLatLng.Empty :
                new PointLatLng((double?)coordinates["latitude"] ?? 0, (double?)coordinates["longitude"] ?? 0);
        }

        private static GDirections ReadDirections(JToken route, string origin, string destination)
        {
            var duration = ((string)route["duration"])?.TrimEnd('s');
            decimal.TryParse(duration, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds);
            var legs = route["legs"] as JArray;
            return new GDirections
            {
                Summary = (string)route["description"] ?? "Route",
                Copyrights = "Google Maps",
                StartAddress = origin,
                EndAddress = destination,
                StartLocation = ReadRouteLocation(legs?.First?["startLocation"]),
                EndLocation = ReadRouteLocation(legs?.Last?["endLocation"]),
                Duration = (string)route["localizedValues"]?["duration"]?["text"],
                DurationValue = (uint)seconds,
                Distance = (string)route["localizedValues"]?["distance"]?["text"],
                DistanceValue = (uint?)route["distanceMeters"] ?? 0,
                Route = DecodeRoutePolyline(route),
                Steps = RouteSteps(route).Select(step => new GDirectionStep
                {
                    StartLocation = ReadRouteLocation(step["startLocation"]),
                    EndLocation = ReadRouteLocation(step["endLocation"]),
                    Duration = (string)step["localizedValues"]?["staticDuration"]?["text"],
                    Distance = (string)step["localizedValues"]?["distance"]?["text"],
                    TravelMode = (string)step["travelMode"] == "WALK" ? "WALKING" : "DRIVING",
                    HtmlInstructions = WebUtility.HtmlEncode((string)step["navigationInstruction"]?["instructions"]),
                    Points = DecodeRoutePolyline(step)
                }).ToList()
            };
        }

        private static DirectionsStatusCode RouteHttpStatus(int code)
        {
            switch (code)
            {
                case 400: return DirectionsStatusCode.INVALID_REQUEST;
                case 401:
                case 403: return DirectionsStatusCode.REQUEST_DENIED;
                case 404: return DirectionsStatusCode.NOT_FOUND;
                case 429: return DirectionsStatusCode.OVER_QUERY_LIMIT;
                default: return DirectionsStatusCode.EXCEPTION_IN_CODE;
            }
        }

        private static RouteStatusCode MapRouteStatus(DirectionsStatusCode status)
        {
            switch (status)
            {
                case DirectionsStatusCode.INVALID_REQUEST: return RouteStatusCode.INVALID_REQUEST;
                case DirectionsStatusCode.REQUEST_DENIED: return RouteStatusCode.REQUEST_DENIED;
                case DirectionsStatusCode.OVER_QUERY_LIMIT: return RouteStatusCode.OVER_QUERY_LIMIT;
                case DirectionsStatusCode.EXCEPTION_IN_CODE: return RouteStatusCode.EXCEPTION_IN_CODE;
                case DirectionsStatusCode.NOT_FOUND:
                case DirectionsStatusCode.ZERO_RESULTS: return RouteStatusCode.ZERO_RESULTS;
                default: return RouteStatusCode.UNKNOWN_ERROR;
            }
        }
    }
}

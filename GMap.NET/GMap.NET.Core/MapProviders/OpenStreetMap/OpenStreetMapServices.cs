using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using GMap.NET.Projections;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class OpenStreetMapProviderBase : RoadsProvider
    {
        /// <summary>
        ///     OSRM hosted by FOSSGIS, which publishes the standard driving, bike and foot profiles.
        ///     https://routing.openstreetmap.de/
        /// </summary>
        private const string OsrmDirectionsBase = "https://routing.openstreetmap.de";

        /// <summary>
        ///     The OSRM demo server exposes the map matching service used for snap-to-roads.
        /// </summary>
        private const string OsrmMatchBase = "https://router.project-osrm.org";

        private const string NominatimBase = "https://nominatim.openstreetmap.org";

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

            var routes = GetOsrmDirections(points, walkingMode, false, out var status);
            direction = routes.FirstOrDefault();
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
                return MapDirectionsStatus(geocoderStatus);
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
                        return MapDirectionsStatus(geocoderStatus);
                    }

                    points.Add(point.Value);
                }
            }

            var destination = GetPoint(end, out geocoderStatus);
            if (!destination.HasValue)
            {
                direction = null;
                return MapDirectionsStatus(geocoderStatus);
            }

            points.Add(destination.Value);

            var routes = GetOsrmDirections(points, walkingMode, false, out var status);
            direction = routes.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetOsrmDirections(new[] { start, end }, walkingMode, true, out status);
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            var origin = GetPoint(start, out var geocoderStatus);
            var destination = GetPoint(end, out geocoderStatus);
            if (!origin.HasValue || !destination.HasValue)
            {
                status = MapDirectionsStatus(geocoderStatus);
                return Array.Empty<GDirections>();
            }

            return GetOsrmDirections(new[] { origin.Value, destination.Value }, walkingMode, true, out status);
        }

        /// <summary>
        ///     Snaps a recorded trace to the OpenStreetMap road network using the OSRM map matching service.
        /// </summary>
        public MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            if (points == null || points.Count < 2)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            if (points.Count > 100)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            var coordinates = string.Join(";", points.Select(OsrmCoordinate));
            var url = OsrmMatchBase + "/match/v1/driving/" + coordinates +
                "?overview=full&geometries=polyline&tidy=" + (interpolate ? "true" : "false");

            var response = GetProviderResponse(url);
            if (!response.IsSuccess)
            {
                return new MapRoute("Route") { Status = MapOsrmRouteHttpStatus(response.StatusCode) };
            }

            return ReadOsrmMatch(response.Content);
        }

        public MapRoute GetRoadsRoute(string points, bool interpolate)
        {
            if (string.IsNullOrWhiteSpace(points))
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            var url = OsrmMatchBase + "/match/v1/driving/" + points +
                "?overview=full&geometries=polyline&tidy=" + (interpolate ? "true" : "false");

            var response = GetProviderResponse(url);
            if (!response.IsSuccess)
            {
                return new MapRoute("Route") { Status = MapOsrmRouteHttpStatus(response.StatusCode) };
            }

            return ReadOsrmMatch(response.Content);
        }

        /// <summary>
        ///     Searches OpenStreetMap through Nominatim. The public Nominatim service requires a stable
        ///     User-Agent and a low request rate; set <see cref="GMapProvider.UserAgent" /> for your application.
        /// </summary>
        public IReadOnlyList<OsmPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var url = NominatimBase + "/search?q=" + Uri.EscapeDataString(textQuery) +
                "&format=json&addressdetails=1&limit=10";
            if (!string.IsNullOrEmpty(LanguageStr))
            {
                url += "&accept-language=" + Uri.EscapeDataString(LanguageStr);
            }

            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return Array.Empty<OsmPlace>();
            }

            var places = new List<OsmPlace>();
            if (JArray.Parse(response.Content) is JArray matches)
            {
                foreach (var match in matches)
                {
                    var latitude = (double?)match["lat"];
                    var longitude = (double?)match["lon"];
                    PointLatLng? location = latitude.HasValue && longitude.HasValue
                        ? new PointLatLng(latitude.Value, longitude.Value)
                        : (PointLatLng?)null;
                    var displayName = (string)match["display_name"];
                    places.Add(new OsmPlace((string)match["place_id"], displayName, displayName, location,
                        (string)match["type"]));
                }
            }

            return places;
        }

        private IReadOnlyList<GDirections> GetOsrmDirections(IReadOnlyList<PointLatLng> points, bool walkingMode,
            bool alternatives, out DirectionsStatusCode status)
        {
            if (points == null || points.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var profile = walkingMode ? "routed-foot" : "routed-car";
            var coordinates = string.Join(";", points.Select(OsrmCoordinate));
            var url = OsrmDirectionsBase + "/" + profile + "/route/v1/driving/" + coordinates +
                "?overview=full&geometries=polyline&steps=true&alternatives=" + (alternatives ? "true" : "false");

            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapOsrmStatus(response.StatusCode, null);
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

            status = MapOsrmStatus(response.StatusCode, (string)result["code"]);
            if (status != DirectionsStatusCode.OK)
            {
                return Array.Empty<GDirections>();
            }

            var routes = result["routes"] as JArray;
            if (routes == null || routes.Count == 0)
            {
                status = DirectionsStatusCode.ZERO_RESULTS;
                return Array.Empty<GDirections>();
            }

            return routes.Select(route => ReadOsrmDirections(route, points[0], points[points.Count - 1])).ToList();
        }

        private static GDirections ReadOsrmDirections(JToken route, PointLatLng start, PointLatLng end)
        {
            var points = new List<PointLatLng>();
            var geometry = (string)route["geometry"];
            if (!string.IsNullOrEmpty(geometry))
            {
                PureProjection.PolylineDecode(points, geometry);
            }

            var steps = new List<GDirectionStep>();
            foreach (var leg in (route["legs"] as JArray) ?? new JArray())
            {
                foreach (var step in (leg["steps"] as JArray) ?? new JArray())
                {
                    var stepPoints = new List<PointLatLng>();
                    var stepGeometry = (string)step["geometry"];
                    if (!string.IsNullOrEmpty(stepGeometry))
                    {
                        PureProjection.PolylineDecode(stepPoints, stepGeometry);
                    }

                    steps.Add(new GDirectionStep
                    {
                        TravelMode = (string)step["mode"] ?? "DRIVING",
                        StartLocation = stepPoints.Count > 0 ? stepPoints[0] : PointLatLng.Empty,
                        EndLocation = stepPoints.Count > 0 ? stepPoints[stepPoints.Count - 1] : PointLatLng.Empty,
                        Duration = FormatSeconds((double?)step["duration"]),
                        Distance = FormatMeters((double?)step["distance"]),
                        HtmlInstructions = (string)step["maneuver"]?["instruction"],
                        Points = stepPoints
                    });
                }
            }

            return new GDirections
            {
                Summary = (string)route["legs"]?[0]?["summary"] ?? "Route",
                Copyrights = "© OpenStreetMap contributors",
                StartAddress = start.ToString(),
                EndAddress = end.ToString(),
                StartLocation = start,
                EndLocation = end,
                Duration = FormatSeconds((double?)route["duration"]),
                DurationValue = (uint)Math.Round((double?)route["duration"] ?? 0),
                Distance = FormatMeters((double?)route["distance"]),
                DistanceValue = (uint)Math.Round((double?)route["distance"] ?? 0),
                Route = points,
                Steps = steps
            };
        }

        private static MapRoute ReadOsrmMatch(string content)
        {
            JObject result;
            try
            {
                result = JObject.Parse(content);
            }
            catch (Exception)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.EXCEPTION_IN_CODE };
            }

            if ((string)result["code"] != "Ok")
            {
                return new MapRoute("Route") { Status = MapOsrmMatchStatus((string)result["code"]) };
            }

            var match = result["matchings"]?.First;
            if (match == null)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.ZERO_RESULTS };
            }

            var points = new List<PointLatLng>();
            var geometry = (string)match["geometry"];
            if (!string.IsNullOrEmpty(geometry))
            {
                PureProjection.PolylineDecode(points, geometry);
            }

            return new MapRoute(points, "Route")
            {
                Status = RouteStatusCode.OK,
                Duration = FormatSeconds((double?)match["duration"])
            };
        }

        private static string OsrmCoordinate(PointLatLng point)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0},{1}", point.Lng, point.Lat);
        }

        private static string FormatSeconds(double? seconds)
        {
            return seconds.HasValue
                ? TimeSpan.FromSeconds(seconds.Value).ToString("hh\\:mm\\:ss", CultureInfo.InvariantCulture)
                : null;
        }

        private static string FormatMeters(double? meters)
        {
            if (!meters.HasValue)
            {
                return null;
            }

            return meters.Value >= 1000
                ? (meters.Value / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " km"
                : Math.Round(meters.Value).ToString(CultureInfo.InvariantCulture) + " m";
        }

        private static DirectionsStatusCode MapDirectionsStatus(GeoCoderStatusCode status)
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

        private static DirectionsStatusCode MapOsrmStatus(int httpStatus, string code)
        {
            switch (code)
            {
                case "Ok": return DirectionsStatusCode.OK;
                case "NoRoute":
                case "NoSegment": return DirectionsStatusCode.ZERO_RESULTS;
                case "InvalidQuery":
                case "InvalidValue": return DirectionsStatusCode.INVALID_REQUEST;
            }

            switch (httpStatus)
            {
                case 400: return DirectionsStatusCode.INVALID_REQUEST;
                case 404: return DirectionsStatusCode.NOT_FOUND;
                case 429: return DirectionsStatusCode.OVER_QUERY_LIMIT;
                default:
                    return httpStatus >= 500 || httpStatus == 0
                        ? DirectionsStatusCode.EXCEPTION_IN_CODE
                        : DirectionsStatusCode.REQUEST_DENIED;
            }
        }

        private static RouteStatusCode MapOsrmMatchStatus(string code)
        {
            switch (code)
            {
                case "Ok": return RouteStatusCode.OK;
                case "NoMatch":
                case "NoSegment": return RouteStatusCode.ZERO_RESULTS;
                case "InvalidQuery":
                case "InvalidValue": return RouteStatusCode.INVALID_REQUEST;
                case "TooBig": return RouteStatusCode.INVALID_REQUEST;
                default: return RouteStatusCode.EXCEPTION_IN_CODE;
            }
        }

        private static RouteStatusCode MapOsrmRouteHttpStatus(int httpStatus)
        {
            switch (httpStatus)
            {
                case 200: return RouteStatusCode.OK;
                case 400: return RouteStatusCode.INVALID_REQUEST;
                case 404: return RouteStatusCode.ZERO_RESULTS;
                case 429: return RouteStatusCode.OVER_QUERY_LIMIT;
                case 0:
                case 500:
                case 502:
                case 503:
                case 504: return RouteStatusCode.EXCEPTION_IN_CODE;
                default: return RouteStatusCode.REQUEST_DENIED;
            }
        }
    }

    /// <summary>
    ///     A place returned by the OpenStreetMap Nominatim search service.
    /// </summary>
    public sealed class OsmPlace : IMapPlace
    {
        internal OsmPlace(string id, string displayName, string formattedAddress, PointLatLng? location, string type)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
            Type = type;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
        public string Type { get; }
    }
}

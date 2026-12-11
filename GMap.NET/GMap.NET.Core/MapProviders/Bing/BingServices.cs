using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GMap.NET.Projections;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class BingMapProviderBase : DirectionsProvider, RoadsProvider, PlacesProvider<BingPlace>,
        TrafficProvider
    {
        private const string BingRestBase = "https://dev.virtualearth.net/REST/v1";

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
            var stops = new List<string> { FormatPoint(start) };
            if (wayPoints != null)
            {
                stops.AddRange(wayPoints.Select(FormatPoint));
            }

            stops.Add(FormatPoint(end));

            var directions = GetBingDirections(stops, start.ToString(), end.ToString(), avoidHighways, avoidTolls,
                walkingMode, metric, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start,
            IEnumerable<string> wayPoints, string end, bool avoidHighways, bool avoidTolls, bool walkingMode,
            bool sensor, bool metric)
        {
            var stops = new List<string> { start };
            if (wayPoints != null)
            {
                stops.AddRange(wayPoints);
            }

            stops.Add(end);

            var directions = GetBingDirections(stops, start, end, avoidHighways, avoidTolls, walkingMode, metric,
                false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetBingDirections(new[] { FormatPoint(start), FormatPoint(end) }, start.ToString(), end.ToString(),
                avoidHighways, avoidTolls, walkingMode, metric, true, out status);
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetBingDirections(new[] { start, end }, start, end, avoidHighways, avoidTolls, walkingMode, metric,
                true, out status);
        }

        /// <summary>
        ///     Snaps a recorded trace to the Bing road network.
        /// </summary>
        public MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            if (points == null || points.Count < 2)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            return SnapToRoad(string.Join(";", points.Select(FormatPoint)), interpolate);
        }

        public MapRoute GetRoadsRoute(string points, bool interpolate)
        {
            if (string.IsNullOrWhiteSpace(points))
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            return SnapToRoad(points, interpolate);
        }

        /// <summary>
        ///     Searches Bing Local Search. The service currently returns business entities in the United States.
        /// </summary>
        public IReadOnlyList<BingPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var url = BingRestBase + "/LocalSearch/?query=" + Uri.EscapeDataString(textQuery) +
                "&maxResults=10&o=json&key=" + Uri.EscapeDataString(ClientKey);
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return Array.Empty<BingPlace>();
            }

            var places = new List<BingPlace>();
            foreach (var resource in ReadResources(response.Content))
            {
                var coordinates = resource["point"]?["coordinates"] as JArray;
                places.Add(new BingPlace((string)resource["entityType"] ?? (string)resource["name"],
                    (string)resource["name"], (string)resource["Address"]?["formattedAddress"],
                    ReadCoordinate(coordinates), (string)resource["PhoneNumber"], (string)resource["Website"]));
            }

            return places;
        }

        /// <summary>
        ///     Gets Bing traffic incidents inside the bounds. The Bing service limits the area to 10,000 km².
        /// </summary>
        public IReadOnlyList<TrafficIncident> GetTrafficIncidents(RectLatLng bounds, out TrafficStatusCode status)
        {
            if (bounds.WidthLng <= 0 || bounds.HeightLat <= 0)
            {
                status = TrafficStatusCode.INVALID_REQUEST;
                return Array.Empty<TrafficIncident>();
            }

            var area = FormattableString.Invariant(
                $"{bounds.Bottom},{bounds.Left},{bounds.Top},{bounds.Right}");
            var url = BingRestBase + "/Traffic/Incidents/" + area + "?o=json&key=" +
                Uri.EscapeDataString(ClientKey);

            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapTrafficStatus(response.StatusCode);
                return Array.Empty<TrafficIncident>();
            }

            var incidents = new List<TrafficIncident>();
            foreach (var resource in ReadResources(response.Content))
            {
                incidents.Add(new TrafficIncident
                {
                    Id = (string)resource["incidentId"],
                    Type = BingIncidentType((int?)resource["type"]),
                    Severity = BingSeverity((int?)resource["severity"]),
                    Description = (string)resource["description"] ?? (string)resource["title"],
                    Location = ReadCoordinate(resource["point"]?["coordinates"] as JArray),
                    EndLocation = ReadCoordinate(resource["toPoint"]?["coordinates"] as JArray),
                    DelaySeconds = (double?)resource["delay"],
                    StartTime = ReadBingDate((string)resource["start"]),
                    EndTime = ReadBingDate((string)resource["end"]),
                    IsRoadClosed = (bool?)resource["roadClosed"],
                    Provider = Name
                });
            }

            status = incidents.Count == 0 ? TrafficStatusCode.ZERO_RESULTS : TrafficStatusCode.OK;
            return incidents;
        }

        private IReadOnlyList<GDirections> GetBingDirections(IReadOnlyList<string> stops, string startLabel,
            string endLabel, bool avoidHighways, bool avoidTolls, bool walkingMode, bool metric, bool alternatives,
            out DirectionsStatusCode status)
        {
            if (stops == null || stops.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var mode = walkingMode ? "Walking" : "Driving";
            var query = string.Concat(stops.Select((stop, index) => "&wp." + index + "=" + Uri.EscapeDataString(stop)));
            var avoid = new List<string>();
            if (avoidHighways) avoid.Add("highways");
            if (avoidTolls) avoid.Add("tolls");

            var url = BingRestBase + "/Routes/" + mode + "?o=json&routePathOutput=Points&routeAttributes=routePath" +
                query + (avoid.Count > 0 ? "&avoid=" + string.Join(",", avoid) : string.Empty) +
                (metric ? "&distanceUnit=km" : "&distanceUnit=mi") +
                "&maxSolutions=" + (alternatives ? "2" : "1") +
                "&key=" + Uri.EscapeDataString(ClientKey);

            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapDirectionsStatus(response.StatusCode);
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

            var resources = ReadResources(result);
            if (resources.Count == 0)
            {
                status = DirectionsStatusCode.ZERO_RESULTS;
                return Array.Empty<GDirections>();
            }

            status = DirectionsStatusCode.OK;
            return resources.Select(resource => ReadBingDirections(resource, startLabel, endLabel, metric)).ToList();
        }

        private static GDirections ReadBingDirections(JToken route, string startLabel, string endLabel, bool metric)
        {
            var points = ReadBingLine(route);
            var steps = new List<GDirectionStep>();
            foreach (var leg in (route["routeLegs"] as JArray) ?? new JArray())
            {
                foreach (var item in (leg["itineraryItems"] as JArray) ?? new JArray())
                {
                    var maneuver = item["maneuverPoint"]?["coordinates"] as JArray;
                    var location = ReadCoordinate(maneuver) ?? PointLatLng.Empty;
                    steps.Add(new GDirectionStep
                    {
                        TravelMode = "DRIVING",
                        StartLocation = location,
                        EndLocation = location,
                        Duration = FormatDuration((double?)item["travelDuration"] ?? 0),
                        Distance = FormatDistance((double?)item["travelDistance"] ?? 0, metric),
                        HtmlInstructions = (string)item["instruction"]?["text"] ??
                            (string)item["instruction"]?["formattedText"],
                        Points = new List<PointLatLng> { location }
                    });
                }
            }

            var distance = (double?)route["travelDistance"] ?? 0;
            var duration = (double?)route["travelDuration"] ?? 0;
            return new GDirections
            {
                Summary = (string)route["routeLegs"]?[0]?["summary"]?.ToString() ?? "Route",
                Copyrights = "© Microsoft, © HERE",
                StartAddress = startLabel,
                EndAddress = endLabel,
                StartLocation = points.FirstOrDefault(),
                EndLocation = points.LastOrDefault(),
                Distance = FormatDistance(distance, metric),
                DistanceValue = (uint)Math.Round(metric ? distance * 1000 : distance * 1609.344),
                Duration = FormatDuration(duration),
                DurationValue = (uint)Math.Round(duration),
                Route = points,
                Steps = steps
            };
        }

        private MapRoute SnapToRoad(string points, bool interpolate)
        {
            var url = BingRestBase + "/Routes/SnapToRoad?points=" + Uri.EscapeDataString(points) +
                "&interpolate=" + (interpolate ? "true" : "false") + "&o=json&key=" +
                Uri.EscapeDataString(ClientKey);
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return new MapRoute("Route") { Status = MapRouteStatus(MapDirectionsStatus(response.StatusCode)) };
            }

            JObject result;
            try
            {
                result = JObject.Parse(response.Content);
            }
            catch (Exception)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.EXCEPTION_IN_CODE };
            }

            var snapped = new List<PointLatLng>();
            foreach (var resource in ReadResources(result))
            {
                foreach (var point in (resource["snappedPoints"] as JArray) ?? new JArray())
                {
                    var location = ReadCoordinate(point["coordinates"] as JArray);
                    if (location.HasValue) snapped.Add(location.Value);
                }

                if (snapped.Count == 0)
                {
                    snapped.AddRange(ReadBingLine(resource));
                }
            }

            return new MapRoute(snapped, "Route")
            {
                Status = snapped.Count == 0 ? RouteStatusCode.ZERO_RESULTS : RouteStatusCode.OK
            };
        }

        private static List<JToken> ReadResources(string content)
        {
            try
            {
                return ReadResources(JObject.Parse(content));
            }
            catch (Exception)
            {
                return new List<JToken>();
            }
        }

        private static List<JToken> ReadResources(JToken result)
        {
            var resources = new List<JToken>();
            foreach (var set in (result["resourceSets"] as JArray) ?? new JArray())
            {
                foreach (var resource in (set["resources"] as JArray) ?? new JArray())
                {
                    resources.Add(resource);
                }
            }

            return resources;
        }

        private static List<PointLatLng> ReadBingLine(JToken resource)
        {
            var points = new List<PointLatLng>();
            var line = resource?["routePath"]?["line"]?["coordinates"] as JArray;
            if (line != null)
            {
                foreach (var coordinate in line)
                {
                    var point = ReadCoordinate(coordinate as JArray);
                    if (point.HasValue) points.Add(point.Value);
                }
            }

            return points;
        }

        private static PointLatLng? ReadCoordinate(JArray coordinates)
        {
            if (coordinates == null || coordinates.Count < 2) return null;
            var lat = (double?)coordinates[0];
            var lng = (double?)coordinates[1];
            return lat.HasValue && lng.HasValue ? new PointLatLng(lat.Value, lng.Value) : (PointLatLng?)null;
        }

        private static string FormatPoint(PointLatLng point)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0},{1}", point.Lat, point.Lng);
        }

        private static DateTime? ReadBingDate(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            var start = value.IndexOf('(');
            var end = value.IndexOf(')');
            if (start >= 0 && end > start &&
                long.TryParse(value.Substring(start + 1, end - start - 1), out var milliseconds))
            {
                return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;
            }

            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
                out var parsed) ? parsed : (DateTime?)null;
        }

        private static string FormatDistance(double value, bool metric)
        {
            return metric
                ? value.ToString("0.0", CultureInfo.InvariantCulture) + " km"
                : value.ToString("0.0", CultureInfo.InvariantCulture) + " mi";
        }

        private static string FormatDuration(double seconds)
        {
            return TimeSpan.FromSeconds(seconds).ToString("hh\\:mm\\:ss", CultureInfo.InvariantCulture);
        }

        private static string BingIncidentType(int? type)
        {
            switch (type)
            {
                case 1: return "Accident";
                case 2: return "Congestion";
                case 3: return "DisabledVehicle";
                case 4: return "MassTransit";
                case 5: return "Miscellaneous";
                case 6: return "OtherNews";
                case 7: return "PlannedEvent";
                case 8: return "RoadHazard";
                case 9: return "Construction";
                case 10: return "Alert";
                case 11: return "Weather";
                default: return null;
            }
        }

        private static string BingSeverity(int? severity)
        {
            switch (severity)
            {
                case 1: return "LowImpact";
                case 2: return "Minor";
                case 3: return "Moderate";
                case 4: return "Serious";
                default: return null;
            }
        }

        private static DirectionsStatusCode MapDirectionsStatus(int httpStatus)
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

        private static TrafficStatusCode MapTrafficStatus(int httpStatus)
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

    /// <summary>
    ///     A business returned by Bing Local Search.
    /// </summary>
    public sealed class BingPlace : IMapPlace
    {
        internal BingPlace(string id, string displayName, string formattedAddress, PointLatLng? location,
            string phoneNumber, string website)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
            PhoneNumber = phoneNumber;
            Website = website;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
        public string PhoneNumber { get; }
        public string Website { get; }
    }
}

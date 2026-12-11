using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class HereMapProviderBase : DirectionsProvider, RoadsProvider, GeocodingProvider,
        RoutingProvider, PlacesProvider<HerePlace>, TrafficProvider, TrafficFlowProvider
    {
        public MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways, bool walkingMode, int zoom)
        {
            GDirections direction;
            var status = GetDirections(out direction, start, end, avoidHighways, false, walkingMode, false, true);
            return ToMapRoute(status, direction);
        }

        public MapRoute GetRoute(string start, string end, bool avoidHighways, bool walkingMode, int zoom)
        {
            GDirections direction;
            var status = GetDirections(out direction, start, end, avoidHighways, false, walkingMode, false, true);
            return ToMapRoute(status, direction);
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

        private const string RoutingBase = "https://router.hereapi.com/v8/routes";
        private const string GeocodeBase = "https://geocode.search.hereapi.com/v1/geocode";
        private const string ReverseGeocodeBase = "https://revgeocode.search.hereapi.com/v1/revgeocode";
        private const string TrafficBase = "https://data.traffic.hereapi.com/v7";
        private const string RouteMatchingBase = "https://routematching.hereapi.com/v8/match/routelinks";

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

            var directions = GetHereDirections(stops, start.ToString(), end.ToString(), avoidHighways, avoidTolls,
                walkingMode, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start,
            IEnumerable<string> wayPoints, string end, bool avoidHighways, bool avoidTolls, bool walkingMode,
            bool sensor, bool metric)
        {
            var startPoint = GetPoint(start, out var geocoderStatus);
            var endPoint = GetPoint(end, out geocoderStatus);
            if (!startPoint.HasValue || !endPoint.HasValue)
            {
                direction = null;
                return MapDirectionsStatus(geocoderStatus);
            }

            var points = new List<PointLatLng> { startPoint.Value };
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

            points.Add(endPoint.Value);

            var directions = GetHereDirections(points.Select(FormatPoint).ToList(), start, end, avoidHighways,
                avoidTolls, walkingMode, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetHereDirections(new[] { FormatPoint(start), FormatPoint(end) }, start.ToString(), end.ToString(),
                avoidHighways, avoidTolls, walkingMode, true, out status);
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

            return GetHereDirections(new[] { FormatPoint(origin.Value), FormatPoint(destination.Value) }, start, end,
                avoidHighways, avoidTolls, walkingMode, true, out status);
        }

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords)) return GeoCoderStatusCode.INVALID_REQUEST;

            var status = ReadHereItems(GeocodeBase + "?q=" + Uri.EscapeDataString(keywords), out var items);
            if (status != GeoCoderStatusCode.OK) return status;

            pointList = items.Select(item => ReadPoint(item["position"]))
                .Where(point => point.HasValue).Select(point => point.Value).ToList();
            return pointList.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        public PointLatLng? GetPoint(string keywords, out GeoCoderStatusCode status)
        {
            status = GetPoints(keywords, out var points);
            return points.Count == 0 ? (PointLatLng?)null : points[0];
        }

        public GeoCoderStatusCode GetPoints(Placemark placemark, out List<PointLatLng> pointList) =>
            GetPoints(FormatPlacemark(placemark), out pointList);

        public PointLatLng? GetPoint(Placemark placemark, out GeoCoderStatusCode status) =>
            GetPoint(FormatPlacemark(placemark), out status);

        public GeoCoderStatusCode GetPlacemarks(PointLatLng location, out List<Placemark> placemarkList)
        {
            placemarkList = new List<Placemark>();
            var url = ReverseGeocodeBase + "?at=" + FormatPoint(location);
            var status = ReadHereItems(url, out var items);
            if (status != GeoCoderStatusCode.OK) return status;

            foreach (var item in items)
            {
                var address = item["address"];
                placemarkList.Add(new Placemark((string)address?["label"] ?? (string)item["title"])
                {
                    HouseNo = (string)address?["houseNumber"],
                    ThoroughfareName = (string)address?["street"],
                    LocalityName = (string)address?["city"],
                    PostalCodeNumber = (string)address?["postalCode"],
                    AdministrativeAreaName = (string)address?["state"],
                    CountryName = (string)address?["countryName"],
                    CountryNameCode = (string)address?["countryCode"]
                });
            }

            return placemarkList.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        public Placemark? GetPlacemark(PointLatLng location, out GeoCoderStatusCode status)
        {
            status = GetPlacemarks(location, out var placemarks);
            return placemarks.Count == 0 ? (Placemark?)null : placemarks[0];
        }

        /// <summary>
        ///     Searches HERE and returns address and point-of-interest matches.
        /// </summary>
        public IReadOnlyList<HerePlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var places = new List<HerePlace>();
            if (ReadHereItems(GeocodeBase + "?q=" + Uri.EscapeDataString(textQuery), out var items) !=
                GeoCoderStatusCode.OK)
            {
                return places;
            }

            foreach (var item in items)
            {
                places.Add(new HerePlace((string)item["id"], (string)item["title"],
                    (string)item["address"]?["label"], ReadPoint(item["position"]),
                    (string)item["resultType"]));
            }

            return places;
        }

        /// <summary>
        ///     Matches a recorded trace to the HERE road network.
        /// </summary>
        public MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            if (points == null || points.Count < 2)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            var coordinates = new JArray(points.Select(point => new JArray(point.Lng, point.Lat)));
            var body = new JObject
            {
                ["route"] = new JObject
                {
                    ["type"] = "FeatureCollection",
                    ["features"] = new JArray(new JObject
                    {
                        ["type"] = "Feature",
                        ["geometry"] = new JObject { ["type"] = "LineString", ["coordinates"] = coordinates },
                        ["properties"] = new JObject()
                    })
                }
            };

            var url = AddHereAuth(RouteMatchingBase + "?mode=car&routeMatch=1");
            var response = GetProviderResponse(url, body.ToString(Newtonsoft.Json.Formatting.None), request =>
            {
                request.ContentType = "application/geo+json";
            });
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return new MapRoute("Route") { Status = MapRouteStatus(MapDirectionsStatus(response.StatusCode)) };
            }

            var result = JObject.Parse(response.Content);
            var route = new List<PointLatLng>();
            var matchedRoutes = result["response"]?["route"] as JArray ?? result["routes"] as JArray;
            foreach (var matched in matchedRoutes ?? new JArray())
            {
                AddHereShape(route, matched["shape"]);
                foreach (var leg in (matched["leg"] as JArray) ?? new JArray())
                {
                    foreach (var link in (leg["link"] as JArray) ?? new JArray())
                    {
                        AddHereShape(route, link["shape"]);
                    }
                }
            }

            return new MapRoute(route, "Route")
            {
                Status = route.Count == 0 ? RouteStatusCode.ZERO_RESULTS : RouteStatusCode.OK
            };
        }

        public MapRoute GetRoadsRoute(string points, bool interpolate)
        {
            if (string.IsNullOrWhiteSpace(points))
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            var parsed = new List<PointLatLng>();
            foreach (var pair in points.Split(';'))
            {
                var values = pair.Split(',');
                if (values.Length >= 2 &&
                    double.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
                    double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
                {
                    parsed.Add(new PointLatLng(lat, lng));
                }
            }

            return GetRoadsRoute(parsed, interpolate);
        }

        public IReadOnlyList<TrafficIncident> GetTrafficIncidents(RectLatLng bounds, out TrafficStatusCode status)
        {
            var incidents = new List<TrafficIncident>();
            if (bounds.WidthLng <= 0 || bounds.HeightLat <= 0)
            {
                status = TrafficStatusCode.INVALID_REQUEST;
                return incidents;
            }

            var url = TrafficBase + "/incidents?in=" + Uri.EscapeDataString(BoundingBox(bounds)) +
                "&locationReferencing=shape";
            var response = GetProviderResponse(AddHereAuth(url));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapTrafficStatus(response.StatusCode);
                return incidents;
            }

            var result = JObject.Parse(response.Content);
            foreach (var item in (result["results"] as JArray) ?? new JArray())
            {
                var details = item["incidentDetails"];
                var shape = ReadHereShape(item["location"]);
                incidents.Add(new TrafficIncident
                {
                    Id = (string)details?["id"],
                    Type = (string)details?["type"],
                    Severity = (string)details?["severity"],
                    Description = (string)details?["description"]?["value"],
                    RoadName = (string)item["location"]?["description"],
                    Location = shape.FirstOrDefault(),
                    StartLocation = shape.FirstOrDefault(),
                    EndLocation = shape.LastOrDefault(),
                    StartTime = ReadHereDate((string)details?["startTime"]),
                    EndTime = ReadHereDate((string)details?["endTime"]),
                    IsRoadClosed = (bool?)details?["roadClosed"],
                    Provider = Name
                });
            }

            status = incidents.Count == 0 ? TrafficStatusCode.ZERO_RESULTS : TrafficStatusCode.OK;
            return incidents;
        }

        public IReadOnlyList<TrafficFlowSegment> GetTrafficFlow(RectLatLng bounds, out TrafficStatusCode status)
        {
            var segments = new List<TrafficFlowSegment>();
            if (bounds.WidthLng <= 0 || bounds.HeightLat <= 0)
            {
                status = TrafficStatusCode.INVALID_REQUEST;
                return segments;
            }

            var url = TrafficBase + "/flow?in=" + Uri.EscapeDataString(BoundingBox(bounds)) +
                "&locationReferencing=shape";
            var response = GetProviderResponse(AddHereAuth(url));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapTrafficStatus(response.StatusCode);
                return segments;
            }

            var result = JObject.Parse(response.Content);
            foreach (var item in (result["results"] as JArray) ?? new JArray())
            {
                var flow = item["currentFlow"];
                var shape = ReadHereShape(item["location"]);
                segments.Add(new TrafficFlowSegment
                {
                    RoadName = (string)item["location"]?["description"],
                    Location = shape.FirstOrDefault(),
                    Points = shape,
                    SpeedKph = (double?)flow?["speed"],
                    FreeFlowSpeedKph = (double?)flow?["freeFlow"],
                    Confidence = (double?)flow?["confidence"],
                    Provider = Name
                });
            }

            status = segments.Count == 0 ? TrafficStatusCode.ZERO_RESULTS : TrafficStatusCode.OK;
            return segments;
        }

        private IReadOnlyList<GDirections> GetHereDirections(IReadOnlyList<string> stops, string startLabel,
            string endLabel, bool avoidHighways, bool avoidTolls, bool walkingMode, bool alternatives,
            out DirectionsStatusCode status)
        {
            if (stops == null || stops.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var query = "?transportMode=" + (walkingMode ? "pedestrian" : "car") +
                "&origin=" + Uri.EscapeDataString(stops[0]) +
                "&destination=" + Uri.EscapeDataString(stops[stops.Count - 1]) +
                "&return=polyline,summary,actions,instructions" +
                "&routingMode=" + (alternatives ? "fast" : "fast");

            if (stops.Count > 2)
            {
                query += string.Concat(stops.Skip(1).Take(stops.Count - 2)
                    .Select(stop => "&via=" + Uri.EscapeDataString(stop)));
            }

            if (avoidHighways) query += "&avoid[features]=highway";
            if (avoidTolls) query += "&avoid[features]=tollRoad";

            var response = GetProviderResponse(AddHereAuth(RoutingBase + query));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapDirectionsStatus(response.StatusCode);
                return Array.Empty<GDirections>();
            }

            var result = JObject.Parse(response.Content);
            var routes = result["routes"] as JArray;
            if (routes == null || routes.Count == 0)
            {
                status = DirectionsStatusCode.ZERO_RESULTS;
                return Array.Empty<GDirections>();
            }

            status = DirectionsStatusCode.OK;
            return routes.Select(route => ReadHereDirections(route, startLabel, endLabel)).ToList();
        }

        private static GDirections ReadHereDirections(JToken route, string startLabel, string endLabel)
        {
            var points = new List<PointLatLng>();
            var steps = new List<GDirectionStep>();
            double distance = 0;
            double duration = 0;

            foreach (var section in (route["sections"] as JArray) ?? new JArray())
            {
                var sectionPoints = FlexiblePolyline.Decode((string)section["polyline"]);
                points.AddRange(sectionPoints);
                distance += (double?)section["summary"]?["length"] ?? 0;
                duration += (double?)section["summary"]?["duration"] ?? 0;

                foreach (var action in (section["actions"] as JArray) ?? new JArray())
                {
                    steps.Add(new GDirectionStep
                    {
                        TravelMode = (string)section["transport"]?["mode"] ?? "car",
                        StartLocation = sectionPoints.FirstOrDefault(),
                        EndLocation = sectionPoints.LastOrDefault(),
                        Duration = FormatDuration((double?)action["duration"] ?? 0),
                        Distance = FormatDistance((double?)action["length"] ?? 0),
                        HtmlInstructions = (string)action["instruction"],
                        Points = sectionPoints
                    });
                }
            }

            return new GDirections
            {
                Summary = "Route",
                Copyrights = "© HERE",
                StartAddress = startLabel,
                EndAddress = endLabel,
                StartLocation = points.FirstOrDefault(),
                EndLocation = points.LastOrDefault(),
                Distance = FormatDistance(distance),
                DistanceValue = (uint)Math.Round(distance),
                Duration = FormatDuration(duration),
                DurationValue = (uint)Math.Round(duration),
                Route = points,
                Steps = steps
            };
        }

        private GeoCoderStatusCode ReadHereItems(string url, out JArray items)
        {
            items = null;
            var response = GetProviderResponse(AddHereAuth(url));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return MapGeocoderStatus(response.StatusCode);
            }

            try
            {
                items = JObject.Parse(response.Content)["items"] as JArray;
            }
            catch (Exception)
            {
                return GeoCoderStatusCode.EXCEPTION_IN_CODE;
            }

            return items == null || items.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        private static string BoundingBox(RectLatLng bounds)
        {
            return FormattableString.Invariant(
                $"bbox:{bounds.Left},{bounds.Bottom},{bounds.Right},{bounds.Top}");
        }

        private static void AddHereShape(List<PointLatLng> target, JToken shape)
        {
            if (shape is JArray points)
            {
                foreach (var pair in points)
                {
                    if (!(pair is JArray coordinate) || coordinate.Count < 2)
                    {
                        continue;
                    }

                    var first = (double?)coordinate[0];
                    var second = (double?)coordinate[1];
                    if (!first.HasValue || !second.HasValue)
                    {
                        continue;
                    }

                    // HERE GeoJSON shapes use [lng, lat]; several API shapes use [lat, lng].
                    var isGeoJson = Math.Abs(first.Value) > 90;
                    target.Add(isGeoJson
                        ? new PointLatLng(second.Value, first.Value)
                        : new PointLatLng(first.Value, second.Value));
                }
            }
            else if (shape?.Type == JTokenType.String)
            {
                target.AddRange(FlexiblePolyline.Decode((string)shape));
            }
        }

        private static List<PointLatLng> ReadHereShape(JToken location)
        {
            var points = new List<PointLatLng>();
            foreach (var link in (location?["shape"]?["links"] as JArray) ?? new JArray())
            {
                foreach (var point in (link["points"] as JArray) ?? new JArray())
                {
                    var locationPoint = ReadPoint(point);
                    if (locationPoint.HasValue) points.Add(locationPoint.Value);
                }
            }

            return points;
        }

        private static PointLatLng? ReadPoint(JToken point)
        {
            var lat = (double?)point?["lat"];
            var lng = (double?)point?["lng"];
            return lat.HasValue && lng.HasValue ? new PointLatLng(lat.Value, lng.Value) : (PointLatLng?)null;
        }

        private static string FormatPoint(PointLatLng point)
        {
            return FormattableString.Invariant($"{point.Lat},{point.Lng}");
        }

        private static string FormatPlacemark(Placemark placemark)
        {
            return !string.IsNullOrWhiteSpace(placemark.Address)
                ? placemark.Address
                : string.Join(", ", new[]
                {
                    placemark.StreetAddress, placemark.LocalityName, placemark.AdministrativeAreaName,
                    placemark.PostalCodeNumber, placemark.CountryName
                }.Where(value => !string.IsNullOrWhiteSpace(value)));
        }

        private string AddHereAuth(string url)
        {
            var separator = url.Contains("?") ? "&" : "?";
            if (!string.IsNullOrWhiteSpace(ApiKey))
            {
                return url + separator + "apiKey=" + Uri.EscapeDataString(ApiKey);
            }

            return url + separator + "app_id=" + Uri.EscapeDataString(AppId) +
                "&app_code=" + Uri.EscapeDataString(AppCode);
        }

        private static DateTime? ReadHereDate(string value)
        {
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
                out var parsed) ? parsed : (DateTime?)null;
        }

        private static string FormatDistance(double meters)
        {
            return meters >= 1000
                ? (meters / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " km"
                : Math.Round(meters).ToString(CultureInfo.InvariantCulture) + " m";
        }

        private static string FormatDuration(double seconds)
        {
            return TimeSpan.FromSeconds(seconds).ToString("hh\\:mm\\:ss", CultureInfo.InvariantCulture);
        }

        private static GeoCoderStatusCode MapGeocoderStatus(int httpStatus)
        {
            switch (httpStatus)
            {
                case 200: return GeoCoderStatusCode.OK;
                case 400: return GeoCoderStatusCode.INVALID_REQUEST;
                case 401:
                case 403: return GeoCoderStatusCode.REQUEST_DENIED;
                case 429: return GeoCoderStatusCode.OVER_QUERY_LIMIT;
                case 0:
                case 500:
                case 502:
                case 503:
                case 504: return GeoCoderStatusCode.EXCEPTION_IN_CODE;
                default: return GeoCoderStatusCode.ERROR;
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
    ///     An address or point-of-interest returned by HERE Search.
    /// </summary>
    public sealed class HerePlace : IMapPlace
    {
        internal HerePlace(string id, string displayName, string formattedAddress, PointLatLng? location,
            string resultType)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
            ResultType = resultType;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
        public string ResultType { get; }
    }
}

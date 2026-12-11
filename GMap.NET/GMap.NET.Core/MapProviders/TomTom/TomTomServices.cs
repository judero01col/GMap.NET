using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class TomTomMapProvider : DirectionsProvider, GeocodingProvider, RoadsProvider,
        RoutingProvider, PlacesProvider<TomTomPlace>, TrafficProvider, TrafficFlowProvider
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

        private const string RoutingBase = "https://api.tomtom.com/routing/1/calculateRoute";
        private const string SearchBase = "https://api.tomtom.com/search/2";
        private const string TrafficBase = "https://api.tomtom.com/traffic/services";
        private const string SnapBase = "https://api.tomtom.com/snap-to-roads/1/snap-to-roads";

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

            var directions = GetTomTomDirections(stops, start.ToString(), end.ToString(), avoidHighways, avoidTolls,
                walkingMode, false, out var status);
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

            var directions = GetTomTomDirections(stops, start, end, avoidHighways, avoidTolls, walkingMode, false,
                out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetTomTomDirections(new[] { FormatPoint(start), FormatPoint(end) }, start.ToString(),
                end.ToString(), avoidHighways, avoidTolls, walkingMode, true, out status);
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, string start, string end,
            bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetTomTomDirections(new[] { start, end }, start, end, avoidHighways, avoidTolls, walkingMode, true,
                out status);
        }

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords)) return GeoCoderStatusCode.INVALID_REQUEST;

            var status = ReadSearchResults(SearchBase + "/geocode/" + Uri.EscapeDataString(keywords) + ".json",
                out var results);
            if (status != GeoCoderStatusCode.OK) return status;

            pointList = results.Select(result => ReadPoint(result["position"]))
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
            var url = SearchBase + "/reverseGeocode/" + FormatPoint(location) + ".json";
            var status = ReadSearchResults(url, out var results);
            if (status != GeoCoderStatusCode.OK) return status;

            foreach (var result in results)
            {
                var address = result["address"];
                placemarkList.Add(new Placemark((string)address?["freeformAddress"])
                {
                    HouseNo = (string)address?["streetNumber"],
                    ThoroughfareName = (string)address?["street"],
                    LocalityName = (string)address?["municipality"] ?? (string)address?["localName"],
                    PostalCodeNumber = (string)address?["postalCode"],
                    AdministrativeAreaName = (string)address?["countrySubdivision"],
                    CountryName = (string)address?["country"],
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
        ///     Searches TomTom for addresses and points of interest.
        /// </summary>
        public IReadOnlyList<TomTomPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var places = new List<TomTomPlace>();
            if (ReadSearchResults(SearchBase + "/search/" + Uri.EscapeDataString(textQuery) + ".json", out var results) !=
                GeoCoderStatusCode.OK)
            {
                return places;
            }

            foreach (var result in results)
            {
                places.Add(new TomTomPlace((string)result["id"], (string)result["poi"]?["name"] ??
                        (string)result["address"]?["freeformAddress"],
                    (string)result["address"]?["freeformAddress"], ReadPoint(result["position"]),
                    (string)result["type"], (string)result["poi"]?["phone"]));
            }

            return places;
        }

        /// <summary>
        ///     Snaps a recorded trace to the TomTom road network.
        /// </summary>
        public MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            if (points == null || points.Count < 2)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            var payload = new JObject
            {
                ["points"] = new JArray(points.Select(point => new JObject
                {
                    ["latitude"] = point.Lat,
                    ["longitude"] = point.Lng
                }))
            };

            var fields = "{route{type,geometry},points{point,routeOffsetInMeters}}";
            var url = AddKey(SnapBase) + "&fields=" + Uri.EscapeDataString(fields);
            var response = GetProviderResponse(url, payload.ToString(Newtonsoft.Json.Formatting.None));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return new MapRoute("Route") { Status = MapRouteStatus(MapDirectionsStatus(response.StatusCode)) };
            }

            var result = JObject.Parse(response.Content);
            var route = ReadGeoJsonLine(result["route"]?["geometry"]) ??
                        ReadGeoJsonLine(result["geometry"]) ??
                        ReadTomTomRoutePoints(result["points"], true);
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

            var bbox = FormattableString.Invariant(
                $"{bounds.Left},{bounds.Bottom},{bounds.Right},{bounds.Top}");
            var fields = "{incidents{type,geometry{type,coordinates},properties{id,iconCategory,magnitudeOfDelay," +
                "events{description,code},startTime,endTime,from,to,length,delay,roadNumbers}}}";
            var url = AddKey(TrafficBase + "/5/incidentDetails?bbox=" + Uri.EscapeDataString(bbox) +
                "&language=" + Uri.EscapeDataString(LanguageStr ?? "en-GB") +
                "&fields=" + Uri.EscapeDataString(fields));

            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapTrafficStatus(response.StatusCode);
                return incidents;
            }

            var result = JObject.Parse(response.Content);
            foreach (var item in (result["incidents"] as JArray) ?? new JArray())
            {
                var properties = item["properties"];
                var description = string.Join(" | ", ((properties?["events"] as JArray) ?? new JArray())
                    .Select(evt => (string)evt["description"]).Where(value => !string.IsNullOrWhiteSpace(value)));
                var line = ReadGeoJsonLine(item["geometry"]);

                incidents.Add(new TrafficIncident
                {
                    Id = (string)properties?["id"],
                    Type = TomTomIncidentType((int?)item["type"] ?? (int?)properties?["iconCategory"]),
                    Severity = TomTomDelay((int?)properties?["magnitudeOfDelay"]),
                    Description = string.IsNullOrWhiteSpace(description) ? (string)properties?["from"] : description,
                    RoadName = (string)properties?["from"],
                    Location = line.FirstOrDefault(),
                    StartLocation = line.FirstOrDefault(),
                    EndLocation = line.LastOrDefault(),
                    DelaySeconds = (double?)properties?["delay"],
                    StartTime = ReadTomTomDate((string)properties?["startTime"]),
                    EndTime = ReadTomTomDate((string)properties?["endTime"]),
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

            var center = new PointLatLng((bounds.Top + bounds.Bottom) / 2, (bounds.Left + bounds.Right) / 2);
            var url = AddKey(TrafficBase + "/4/flowSegmentData/absolute/10/json?point=" + FormatPoint(center) +
                "&unit=KMPH");
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapTrafficStatus(response.StatusCode);
                return segments;
            }

            var flow = JObject.Parse(response.Content)["flowSegmentData"];
            if (flow == null)
            {
                status = TrafficStatusCode.ZERO_RESULTS;
                return segments;
            }

            var points = new List<PointLatLng>();
            foreach (var coordinate in (flow["coordinates"]?["coordinate"] as JArray) ?? new JArray())
            {
                var point = ReadPoint(coordinate);
                if (point.HasValue) points.Add(point.Value);
            }

            segments.Add(new TrafficFlowSegment
            {
                Location = points.FirstOrDefault(),
                Points = points,
                SpeedKph = (double?)flow["currentSpeed"],
                FreeFlowSpeedKph = (double?)flow["freeFlowSpeed"],
                Confidence = (double?)flow["confidence"],
                Provider = Name
            });

            status = TrafficStatusCode.OK;
            return segments;
        }

        private IReadOnlyList<GDirections> GetTomTomDirections(IReadOnlyList<string> stops, string startLabel,
            string endLabel, bool avoidHighways, bool avoidTolls, bool walkingMode, bool alternatives,
            out DirectionsStatusCode status)
        {
            if (stops == null || stops.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var route = string.Join(":", stops);
            var query = "?travelMode=" + (walkingMode ? "pedestrian" : "car") +
                "&routeType=fastest&traffic=true&instructionsType=text&routeRepresentation=polyline" +
                "&computeTravelTimeFor=all&maxAlternatives=" + (alternatives ? "2" : "0");

            var avoid = new List<string>();
            if (avoidHighways) avoid.Add("motorways");
            if (avoidTolls) avoid.Add("tollRoads");
            if (avoid.Count > 0) query += "&avoid=" + string.Join(",", avoid);

            var url = AddKey(RoutingBase + "/" + route + "/json" + query);
            var response = GetProviderResponse(url);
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
            return routes.Select(item => ReadTomTomDirections(item, startLabel, endLabel)).ToList();
        }

        private static GDirections ReadTomTomDirections(JToken route, string startLabel, string endLabel)
        {
            var points = ReadTomTomRoutePoints(route);
            var steps = new List<GDirectionStep>();
            foreach (var instruction in (route["guidance"]?["instructions"] as JArray) ?? new JArray())
            {
                var location = ReadPoint(instruction["point"]) ?? PointLatLng.Empty;
                steps.Add(new GDirectionStep
                {
                    TravelMode = "DRIVING",
                    StartLocation = location,
                    EndLocation = location,
                    Duration = FormatDuration((double?)instruction["travelTimeInSeconds"] ?? 0),
                    Distance = FormatDistance((double?)instruction["routeOffsetInMeters"] ?? 0),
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
                Copyrights = "© TomTom",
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

        private static List<PointLatLng> ReadTomTomRoutePoints(JToken route)
        {
            var points = new List<PointLatLng>();
            foreach (var leg in (route?["legs"] as JArray) ?? new JArray())
            {
                foreach (var point in (leg["points"] as JArray) ?? new JArray())
                {
                    var location = ReadPoint(point);
                    if (location.HasValue) points.Add(location.Value);
                }
            }

            return points;
        }

        private static List<PointLatLng> ReadTomTomRoutePoints(JToken points, bool singlePoint)
        {
            var result = new List<PointLatLng>();
            foreach (var point in (points as JArray) ?? new JArray())
            {
                var location = ReadPoint(point) ?? ReadPoint(point["point"]);
                if (location.HasValue) result.Add(location.Value);
            }

            return result;
        }

        private static List<PointLatLng> ReadGeoJsonLine(JToken geometry)
        {
            var points = new List<PointLatLng>();
            if (geometry != null && (string)geometry["type"] == "LineString")
            {
                foreach (var coordinate in (geometry["coordinates"] as JArray) ?? new JArray())
                {
                    if (coordinate is JArray pair && pair.Count >= 2)
                    {
                        var lng = (double?)pair[0];
                        var lat = (double?)pair[1];
                        if (lat.HasValue && lng.HasValue) points.Add(new PointLatLng(lat.Value, lng.Value));
                    }
                }
            }

            return points;
        }

        private GeoCoderStatusCode ReadSearchResults(string url, out JArray results)
        {
            results = null;
            var response = GetProviderResponse(AddKey(url));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return MapGeocoderStatus(response.StatusCode);
            }

            try
            {
                results = JObject.Parse(response.Content)["results"] as JArray;
            }
            catch (Exception)
            {
                return GeoCoderStatusCode.EXCEPTION_IN_CODE;
            }

            return results == null || results.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        private string AddKey(string url)
        {
            return url + (url.Contains("?") ? "&" : "?") + "key=" + Uri.EscapeDataString(_apiKey ?? string.Empty);
        }

        private static PointLatLng? ReadPoint(JToken point)
        {
            var lat = (double?)point?["latitude"] ?? (double?)point?["lat"];
            var lng = (double?)point?["longitude"] ?? (double?)point?["lon"];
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

        private static string TomTomIncidentType(int? type)
        {
            switch (type)
            {
                case 0: return "Unknown";
                case 1: return "Accident";
                case 2: return "Fog";
                case 3: return "DangerousConditions";
                case 4: return "Rain";
                case 5: return "Ice";
                case 6: return "Jam";
                case 7: return "LaneClosed";
                case 8: return "RoadClosed";
                case 9: return "RoadWorks";
                case 10: return "Wind";
                case 11: return "Flooding";
                case 14: return "BrokenDownVehicle";
                default: return null;
            }
        }

        private static string TomTomDelay(int? magnitude)
        {
            switch (magnitude)
            {
                case 0: return "Unknown";
                case 1: return "Minor";
                case 2: return "Moderate";
                case 3: return "Major";
                case 4: return "Undefined";
                default: return null;
            }
        }

        private static DateTime? ReadTomTomDate(string value)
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
    ///     An address or point-of-interest returned by TomTom Search.
    /// </summary>
    public sealed class TomTomPlace : IMapPlace
    {
        internal TomTomPlace(string id, string displayName, string formattedAddress, PointLatLng? location,
            string type, string phoneNumber)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
            Type = type;
            PhoneNumber = phoneNumber;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
        public string Type { get; }
        public string PhoneNumber { get; }
    }
}

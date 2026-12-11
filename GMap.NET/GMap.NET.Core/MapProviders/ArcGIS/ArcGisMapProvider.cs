using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     Shared ArcGIS Location Platform services (geocoding, routing, places and snap-to-roads).
    /// </summary>
    public abstract class ArcGisProviderBase : GMapProvider, DirectionsProvider, GeocodingProvider, RoutingProvider,
        RoadsProvider, PlacesProvider<ArcGISPlace>
    {
        private const string GeocodeBase =
            "https://geocode-api.arcgis.com/arcgis/rest/services/World/GeocodeServer";
        private const string RouteBase =
            "https://route-api.arcgis.com/arcgis/rest/services/World/Route/NAServer/Route_World";
        private const string SnapBase =
            "https://route-api.arcgis.com/arcgis/rest/services/World/SnapToRoadsSync/GPServer/SnapToRoads/execute";

        /// <summary>
        ///     ArcGIS API key or OAuth access token used as the <c>token</c> parameter.
        /// </summary>
        public string ApiKey = string.Empty;

        public MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways, bool walkingMode, int zoom)
        {
            return GetRoute(new[] { start, end }, walkingMode, avoidHighways);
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

            return GetRoute(new[] { origin.Value, destination.Value }, walkingMode, avoidHighways);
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

            var directions = GetArcGISDirections(points, walkingMode, false, out var status);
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

            var directions = GetArcGISDirections(points, walkingMode, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetArcGISDirections(new[] { start, end }, walkingMode, true, out status);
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

            return GetArcGISDirections(new[] { origin.Value, destination.Value }, walkingMode, true, out status);
        }

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords)) return GeoCoderStatusCode.INVALID_REQUEST;

            var url = AddToken(GeocodeBase + "/findAddressCandidates?SingleLine=" +
                Uri.EscapeDataString(keywords) + "&maxLocations=10&outFields=*&f=json");
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return MapGeocoderStatus(response.StatusCode);
            }

            var candidates = JObject.Parse(response.Content)["candidates"] as JArray;
            foreach (var candidate in candidates ?? new JArray())
            {
                var location = ReadLocation(candidate["location"]);
                if (location.HasValue) pointList.Add(location.Value);
            }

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
            var coordinates = FormattableString.Invariant($"{location.Lng},{location.Lat}");
            var url = AddToken(GeocodeBase + "/reverseGeocode?location=" +
                Uri.EscapeDataString(coordinates) + "&f=json");
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return MapGeocoderStatus(response.StatusCode);
            }

            var address = JObject.Parse(response.Content)["address"];
            var formatted = (string)address?["LongLabel"] ?? (string)address?["Match_addr"];
            if (!string.IsNullOrWhiteSpace(formatted))
            {
                placemarkList.Add(new Placemark(formatted)
                {
                    StreetAddress = (string)address?["Address"],
                    HouseNo = (string)address?["AddNum"],
                    ThoroughfareName = (string)address?["Street"],
                    LocalityName = (string)address?["City"],
                    PostalCodeNumber = (string)address?["Postal"],
                    AdministrativeAreaName = (string)address?["Region"],
                    CountryName = (string)address?["CountryCode"],
                    CountryNameCode = (string)address?["CountryCode"]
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
        ///     Searches ArcGIS. The Places service requires a reference location, so text search uses the
        ///     World Geocoding Service and returns address and point-of-interest candidates.
        /// </summary>
        public IReadOnlyList<ArcGISPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var places = new List<ArcGISPlace>();
            var url = AddToken(GeocodeBase + "/findAddressCandidates?SingleLine=" +
                Uri.EscapeDataString(textQuery) + "&maxLocations=10&outFields=*&f=json");
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return places;
            }

            var candidates = JObject.Parse(response.Content)["candidates"] as JArray;
            foreach (var candidate in candidates ?? new JArray())
            {
                var attributes = candidate["attributes"];
                places.Add(new ArcGISPlace((string)attributes?["ResultID"] ?? (string)attributes?["Match_addr"],
                    (string)attributes?["PlaceName"] ?? (string)attributes?["Match_addr"],
                    (string)candidate["address"], ReadLocation(candidate["location"]),
                    (string)attributes?["Addr_type"]));
            }

            return places;
        }

        public MapRoute GetRoadsRoute(List<PointLatLng> points, bool interpolate)
        {
            if (points == null || points.Count < 2)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.INVALID_REQUEST };
            }

            var features = new JArray(points.Select(point => new JObject
            {
                ["geometry"] = new JObject { ["x"] = point.Lng, ["y"] = point.Lat }
            }));

            var pointsPayload = new JObject
            {
                ["geometryType"] = "esriGeometryPoint",
                ["spatialReference"] = new JObject { ["wkid"] = 4326 },
                ["features"] = features
            };
            var payload = "f=json&return_lines=" + (interpolate ? "true" : "false") +
                "&points=" + Uri.EscapeDataString(pointsPayload.ToString(Newtonsoft.Json.Formatting.None));
            var key = ApiKey?.Trim();
            if (!string.IsNullOrEmpty(key)) payload += "&token=" + Uri.EscapeDataString(key);

            var response = GetProviderResponse(SnapBase, payload,
                request => request.ContentType = "application/x-www-form-urlencoded");
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return new MapRoute("Route")
                {
                    Status = MapRouteStatus(MapDirectionsStatus(response.StatusCode)),
                    ErrorCode = response.StatusCode
                };
            }

            var result = JObject.Parse(response.Content);
            if (result["error"] is JObject error)
            {
                var code = (int?)error["code"] ?? 0;
                return new MapRoute("Route") { Status = MapRouteStatus(MapDirectionsStatus(code)), ErrorCode = code };
            }

            var route = ReadArcGISResultGeometry(result, interpolate);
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

        private MapRoute GetRoute(IReadOnlyList<PointLatLng> points, bool walkingMode, bool avoidHighways)
        {
            var directions = GetArcGISDirections(points, walkingMode, false, out var status);
            var direction = directions.FirstOrDefault();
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

        private IReadOnlyList<GDirections> GetArcGISDirections(IReadOnlyList<PointLatLng> points, bool walkingMode,
            bool alternatives, out DirectionsStatusCode status)
        {
            if (points == null || points.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var stops = string.Join(";", points.Select(point =>
                FormattableString.Invariant($"{point.Lng},{point.Lat}")));
            var url = AddToken(RouteBase + "/solve?f=json&returnDirections=true&returnRoutes=true" +
                "&directionsOutputType=standard&directionsLengthUnits=esriNAUMeters" +
                "&findBestSequence=" + (alternatives ? "true" : "false") +
                "&stops=" + Uri.EscapeDataString(stops));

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

            if (result["error"] != null)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var routeFeatures = result["routes"]?["features"] as JArray;
            if (routeFeatures == null || routeFeatures.Count == 0)
            {
                status = DirectionsStatusCode.ZERO_RESULTS;
                return Array.Empty<GDirections>();
            }

            status = DirectionsStatusCode.OK;
            var directions = result["directions"] as JArray;
            return routeFeatures.Select((route, index) => ReadArcGISDirections(route,
                    directions != null && index < directions.Count ? directions[index] : null, points))
                .ToList();
        }

        private static GDirections ReadArcGISDirections(JToken route, JToken directions, IReadOnlyList<PointLatLng> stops)
        {
            var points = ReadPaths(route["geometry"]?["paths"]);
            if (points.Count == 0)
            {
                points = ReadGeoJsonLine(route["geometry"]);
            }

            var steps = new List<GDirectionStep>();
            double totalLength = 0;
            double totalMinutes = 0;
            foreach (var feature in (directions?["features"] as JArray) ?? new JArray())
            {
                var attributes = feature["attributes"];
                var length = (double?)attributes?["length"] ?? 0;
                var minutes = (double?)attributes?["time"] ?? 0;
                totalLength += length;
                totalMinutes += minutes;
                steps.Add(new GDirectionStep
                {
                    TravelMode = "DRIVING",
                    Duration = FormatDuration(minutes * 60),
                    Distance = FormatDistance(length),
                    HtmlInstructions = (string)attributes?["text"]
                });
            }

            if (totalLength == 0)
            {
                totalLength = (double?)route["attributes"]?["Total_Length"] ?? 0;
            }

            if (totalMinutes == 0)
            {
                totalMinutes = (double?)route["attributes"]?["Total_TravelTime"] ?? 0;
            }

            return new GDirections
            {
                Summary = "Route",
                Copyrights = "© Esri",
                StartAddress = stops[0].ToString(),
                EndAddress = stops[stops.Count - 1].ToString(),
                StartLocation = points.FirstOrDefault(),
                EndLocation = points.LastOrDefault(),
                Distance = FormatDistance(totalLength),
                DistanceValue = (uint)Math.Round(totalLength),
                Duration = FormatDuration(totalMinutes * 60),
                DurationValue = (uint)Math.Round(totalMinutes * 60),
                Route = points,
                Steps = steps
            };
        }

        private static List<PointLatLng> ReadArcGISResultGeometry(JObject result, bool interpolate)
        {
            var points = new List<PointLatLng>();
            var results = (result["results"] as JArray) ?? new JArray();
            var outputName = interpolate ? "output_lines" : "output_snapped_points";
            var value = results.FirstOrDefault(item => (string)item["paramName"] == outputName)?["value"];
            foreach (var feature in (value?["features"] as JArray) ?? new JArray())
            {
                var geometry = feature["geometry"];
                var x = (double?)geometry?["x"];
                var y = (double?)geometry?["y"];
                if (x.HasValue && y.HasValue) points.Add(new PointLatLng(y.Value, x.Value));
                else points.AddRange(ReadPaths(geometry?["paths"]));
            }

            return points;
        }

        private static List<PointLatLng> ReadPaths(JToken paths)
        {
            var points = new List<PointLatLng>();
            foreach (var path in (paths as JArray) ?? new JArray())
            {
                foreach (var coordinate in (path as JArray) ?? new JArray())
                {
                    if (coordinate is JArray pair && pair.Count >= 2)
                    {
                        var x = (double?)pair[0];
                        var y = (double?)pair[1];
                        if (x.HasValue && y.HasValue) points.Add(new PointLatLng(y.Value, x.Value));
                    }
                }
            }

            return points;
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

        private static PointLatLng? ReadLocation(JToken location)
        {
            var x = (double?)location?["x"];
            var y = (double?)location?["y"];
            return x.HasValue && y.HasValue ? new PointLatLng(y.Value, x.Value) : (PointLatLng?)null;
        }

        private string AddToken(string url)
        {
            var key = ApiKey?.Trim();
            return string.IsNullOrEmpty(key)
                ? url
                : url + (url.Contains("?") ? "&" : "?") + "token=" + Uri.EscapeDataString(key);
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
    }

    /// <summary>
    ///     An address or point-of-interest candidate returned by ArcGIS.
    /// </summary>
    public sealed class ArcGISPlace : IMapPlace
    {
        internal ArcGISPlace(string id, string displayName, string formattedAddress, PointLatLng? location,
            string addressType)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
            AddressType = addressType;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
        public string AddressType { get; }
    }
}

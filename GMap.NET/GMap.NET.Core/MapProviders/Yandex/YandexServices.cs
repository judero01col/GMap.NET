using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public partial class YandexMapProvider : DirectionsProvider, GeocodingProvider, RoutingProvider,
        PlacesProvider<YandexPlace>
    {
        private const string GeocoderBase = "https://geocode-maps.yandex.ru/v1";
        private const string RoutingBase = "https://api.routing.yandex.net/v2/route";
        private const string SearchBase = "https://search-maps.yandex.ru/v1/";

        public MapRoute GetRoute(PointLatLng start, PointLatLng end, bool avoidHighways, bool walkingMode, int zoom)
        {
            return GetYandexRoute(new[] { start, end }, walkingMode, false, out _);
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

            var routes = GetYandexDirections(points, walkingMode, false, out var status);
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

            var routes = GetYandexDirections(points, walkingMode, false, out var status);
            direction = routes.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetYandexDirections(new[] { start, end }, walkingMode, true, out status);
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

            return GetYandexDirections(new[] { origin.Value, destination.Value }, walkingMode, true, out status);
        }

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords)) return GeoCoderStatusCode.INVALID_REQUEST;

            var status = ReadYandexGeocoder(GeocoderBase + "?geocode=" + Uri.EscapeDataString(keywords) +
                "&results=10&format=json", out var objects);
            if (status != GeoCoderStatusCode.OK) return status;

            pointList = objects.Select(ReadYandexPoint).Where(point => point.HasValue)
                .Select(point => point.Value).ToList();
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
            var geocode = location.Lng.ToString(CultureInfo.InvariantCulture) + "," +
                location.Lat.ToString(CultureInfo.InvariantCulture);
            var status = ReadYandexGeocoder(GeocoderBase + "?geocode=" + Uri.EscapeDataString(geocode) +
                "&results=1&format=json&sco=longlat", out var objects);
            if (status != GeoCoderStatusCode.OK) return status;

            foreach (var geoObject in objects)
            {
                var metadata = geoObject["metaDataProperty"]?["GeocoderMetaData"];
                var address = metadata?["Address"];
                var formatted = (string)address?["formatted"] ?? (string)metadata?["text"];
                if (string.IsNullOrWhiteSpace(formatted)) continue;

                placemarkList.Add(new Placemark(formatted)
                {
                    Address = (string)metadata?["text"],
                    CountryName = (string)address?["country_code"],
                    CountryNameCode = (string)address?["country_code"],
                    PostalCodeNumber = ReadYandexComponent(address, "postal_code"),
                    LocalityName = ReadYandexComponent(address, "locality"),
                    ThoroughfareName = ReadYandexComponent(address, "street"),
                    AdministrativeAreaName = ReadYandexComponent(address, "province")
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
        ///     Searches Yandex Maps organizations and geographic objects.
        /// </summary>
        public IReadOnlyList<YandexPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var places = new List<YandexPlace>();
            var url = AddKey(SearchBase + "?text=" + Uri.EscapeDataString(textQuery) + "&results=10");
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return places;
            }

            var features = JObject.Parse(response.Content)["features"] as JArray;
            foreach (var feature in features ?? new JArray())
            {
                var properties = feature["properties"];
                var company = properties?["CompanyMetaData"];
                var coordinates = feature["geometry"]?["coordinates"] as JArray;
                PointLatLng? location = null;
                if (coordinates != null && coordinates.Count >= 2)
                {
                    var lng = (double?)coordinates[0];
                    var lat = (double?)coordinates[1];
                    if (lat.HasValue && lng.HasValue) location = new PointLatLng(lat.Value, lng.Value);
                }

                places.Add(new YandexPlace((string)company?["id"] ?? (string)properties?["uri"],
                    (string)properties?["name"] ?? (string)company?["name"],
                    (string)company?["address"] ?? (string)properties?["description"], location,
                    (string)company?["Categories"]?[0]?["name"], (string)company?["Phones"]?[0]?["formatted"]));
            }

            return places;
        }

        private MapRoute GetYandexRoute(IReadOnlyList<PointLatLng> points, bool walkingMode, bool alternatives,
            out DirectionsStatusCode status)
        {
            var directions = GetYandexDirections(points, walkingMode, alternatives, out status);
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

        private IReadOnlyList<GDirections> GetYandexDirections(IReadOnlyList<PointLatLng> points, bool walkingMode,
            bool alternatives, out DirectionsStatusCode status)
        {
            if (points == null || points.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var waypoints = string.Join("|", points.Select(FormatPoint));
            var url = AddKey(RoutingBase + "?waypoints=" + Uri.EscapeDataString(waypoints) +
                "&mode=" + (walkingMode ? "walking" : "driving") +
                "&results=" + (alternatives ? "2" : "1"));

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

            var routes = result["routes"] as JArray;
            if (routes == null)
            {
                var single = result["route"] as JObject;
                routes = single == null ? new JArray() : new JArray(single);
            }

            if (routes.Count == 0)
            {
                status = DirectionsStatusCode.ZERO_RESULTS;
                return Array.Empty<GDirections>();
            }

            status = DirectionsStatusCode.OK;
            return routes.Select(route => ReadYandexDirections(route, points[0], points[points.Count - 1])).ToList();
        }

        private static GDirections ReadYandexDirections(JToken route, PointLatLng start, PointLatLng end)
        {
            var points = new List<PointLatLng>();
            var steps = new List<GDirectionStep>();
            double distance = 0;
            double duration = 0;

            foreach (var leg in (route["legs"] as JArray) ?? new JArray())
            {
                foreach (var step in (leg["steps"] as JArray) ?? new JArray())
                {
                    var stepPoints = new List<PointLatLng>();
                    foreach (var pair in (step["polyline"]?["points"] as JArray) ?? new JArray())
                    {
                        if (pair is JArray coordinate && coordinate.Count >= 2)
                        {
                            var lat = (double?)coordinate[0];
                            var lng = (double?)coordinate[1];
                            if (lat.HasValue && lng.HasValue)
                                stepPoints.Add(new PointLatLng(lat.Value, lng.Value));
                        }
                    }

                    points.AddRange(stepPoints);
                    var stepDistance = (double?)step["length"] ?? 0;
                    var stepDuration = (double?)step["duration"] ?? 0;
                    distance += stepDistance;
                    duration += stepDuration;

                    steps.Add(new GDirectionStep
                    {
                        TravelMode = (string)step["mode"] ?? "driving",
                        StartLocation = stepPoints.FirstOrDefault(),
                        EndLocation = stepPoints.LastOrDefault(),
                        Duration = FormatDuration(stepDuration),
                        Distance = FormatDistance(stepDistance),
                        Points = stepPoints
                    });
                }
            }

            return new GDirections
            {
                Summary = "Route",
                Copyrights = "© Yandex",
                StartAddress = start.ToString(),
                EndAddress = end.ToString(),
                StartLocation = start,
                EndLocation = end,
                Distance = FormatDistance(distance),
                DistanceValue = (uint)Math.Round(distance),
                Duration = FormatDuration(duration),
                DurationValue = (uint)Math.Round(duration),
                Route = points,
                Steps = steps
            };
        }

        private GeoCoderStatusCode ReadYandexGeocoder(string url, out JArray objects)
        {
            objects = null;
            var response = GetProviderResponse(AddKey(url));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return MapGeocoderStatus(response.StatusCode);
            }

            try
            {
                var members = JObject.Parse(response.Content)["response"]?["GeoObjectCollection"]?["featureMember"]
                    as JArray;
                objects = new JArray();
                foreach (var member in members ?? new JArray())
                {
                    var geoObject = member["GeoObject"];
                    if (geoObject != null) objects.Add(geoObject);
                }
            }
            catch (Exception)
            {
                return GeoCoderStatusCode.EXCEPTION_IN_CODE;
            }

            return objects.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        private static PointLatLng? ReadYandexPoint(JToken geoObject)
        {
            var position = (string)geoObject["Point"]?["pos"];
            if (string.IsNullOrWhiteSpace(position)) return null;

            var values = position.Split(' ');
            if (values.Length < 2) return null;

            return double.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lng) &&
                   double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                ? new PointLatLng(lat, lng)
                : (PointLatLng?)null;
        }

        private static string ReadYandexComponent(JToken address, string kind)
        {
            foreach (var component in (address?["Components"] as JArray) ?? new JArray())
            {
                if ((string)component["kind"] == kind) return (string)component["name"];
            }

            return null;
        }

        private string AddKey(string url)
        {
            return url + (url.Contains("?") ? "&" : "?") + "apikey=" + Uri.EscapeDataString(_apiKey) +
                "&lang=" + Uri.EscapeDataString(YandexLanguage());
        }

        private string YandexLanguage()
        {
            var language = LanguageStr?.Replace('-', '_');
            switch (language)
            {
                case "ru":
                case "ru_RU":
                    return "ru_RU";
                case "uk":
                case "uk_UA":
                    return "uk_UA";
                case "tr":
                case "tr_TR":
                    return "tr_TR";
                default:
                    return "en_US";
            }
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
    ///     An organization or geographic object returned by Yandex Search.
    /// </summary>
    public sealed class YandexPlace : IMapPlace
    {
        internal YandexPlace(string id, string displayName, string formattedAddress, PointLatLng? location,
            string category, string phoneNumber)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
            Category = category;
            PhoneNumber = phoneNumber;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
        public string Category { get; }
        public string PhoneNumber { get; }
    }
}

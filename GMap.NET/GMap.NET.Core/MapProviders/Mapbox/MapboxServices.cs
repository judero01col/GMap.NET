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
    public abstract partial class MapboxMapProvider : DirectionsProvider, GeocodingProvider, RoadsProvider,
        RoutingProvider, PlacesProvider<MapboxPlace>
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

        private const string ServiceBase = "https://api.mapbox.com";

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

            var directions = GetMapboxDirections(stops, start.ToString(), end.ToString(), avoidHighways, avoidTolls,
                walkingMode, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public DirectionsStatusCode GetDirections(out GDirections direction, string start,
            IEnumerable<string> wayPoints, string end, bool avoidHighways, bool avoidTolls, bool walkingMode,
            bool sensor, bool metric)
        {
            var origin = GetPoint(start, out var geocoderStatus);
            var destination = GetPoint(end, out geocoderStatus);
            if (!origin.HasValue || !destination.HasValue)
            {
                direction = null;
                return MapDirectionsStatus(geocoderStatus);
            }

            var points = new List<PointLatLng> { origin.Value };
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

            points.Add(destination.Value);

            var directions = GetMapboxDirections(points.Select(FormatPoint).ToList(), start, end, avoidHighways,
                avoidTolls, walkingMode, false, out var status);
            direction = directions.FirstOrDefault();
            return status;
        }

        public IEnumerable<GDirections> GetDirections(out DirectionsStatusCode status, PointLatLng start,
            PointLatLng end, bool avoidHighways, bool avoidTolls, bool walkingMode, bool sensor, bool metric)
        {
            return GetMapboxDirections(new[] { FormatPoint(start), FormatPoint(end) }, start.ToString(),
                end.ToString(), avoidHighways, avoidTolls, walkingMode, true, out status);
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

            return GetMapboxDirections(new[] { FormatPoint(origin.Value), FormatPoint(destination.Value) }, start,
                end, avoidHighways, avoidTolls, walkingMode, true, out status);
        }

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            pointList = new List<PointLatLng>();
            if (string.IsNullOrWhiteSpace(keywords)) return GeoCoderStatusCode.INVALID_REQUEST;

            var status = ReadMapboxFeatures(ServiceBase + "/search/geocode/v6/forward?q=" +
                Uri.EscapeDataString(keywords) + "&limit=10", out var features);
            if (status != GeoCoderStatusCode.OK) return status;

            pointList = features.Select(feature => ReadCoordinate(feature["geometry"]?["coordinates"]))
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
            var url = ServiceBase + "/search/geocode/v6/reverse?longitude=" +
                location.Lng.ToString(CultureInfo.InvariantCulture) + "&latitude=" +
                location.Lat.ToString(CultureInfo.InvariantCulture);
            var status = ReadMapboxFeatures(url, out var features);
            if (status != GeoCoderStatusCode.OK) return status;

            foreach (var feature in features)
            {
                var properties = feature["properties"];
                var formatted = (string)properties?["full_address"] ?? (string)properties?["name"];
                if (string.IsNullOrWhiteSpace(formatted)) continue;

                placemarkList.Add(new Placemark(formatted)
                {
                    ThoroughfareName = (string)properties?["context"]?["street"]?["name"],
                    LocalityName = (string)properties?["context"]?["place"]?["name"],
                    PostalCodeNumber = (string)properties?["context"]?["postcode"]?["name"],
                    AdministrativeAreaName = (string)properties?["context"]?["region"]?["name"],
                    CountryName = (string)properties?["context"]?["country"]?["name"],
                    CountryNameCode = (string)properties?["context"]?["country"]?["country_code"]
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
        ///     Searches Mapbox Search Box for points of interest and addresses.
        /// </summary>
        public IReadOnlyList<MapboxPlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var places = new List<MapboxPlace>();
            if (ReadMapboxFeatures(ServiceBase + "/search/searchbox/v1/forward?q=" +
                    Uri.EscapeDataString(textQuery) + "&limit=10", out var features) != GeoCoderStatusCode.OK)
            {
                return places;
            }

            foreach (var feature in features)
            {
                var properties = feature["properties"];
                places.Add(new MapboxPlace((string)properties?["mapbox_id"],
                    (string)properties?["name"] ?? (string)properties?["name_preferred"],
                    (string)properties?["full_address"] ?? (string)properties?["place_formatted"],
                    ReadCoordinate(feature["geometry"]?["coordinates"]),
                    (string)properties?["feature_type"],
                    (string)properties?["poi_category"]?[0]));
            }

            return places;
        }

        /// <summary>
        ///     Matches a recorded trace to the Mapbox road network.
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

            var coordinates = string.Join(";", points.Select(FormatPoint));
            var url = AddToken(ServiceBase + "/matching/v5/mapbox/driving/" + coordinates +
                ".json?geometries=polyline&overview=full&tidy=" + (interpolate ? "true" : "false"));

            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return new MapRoute("Route") { Status = MapRouteStatus(MapDirectionsStatus(response.StatusCode)) };
            }

            var result = JObject.Parse(response.Content);
            if ((string)result["code"] != "Ok")
            {
                return new MapRoute("Route") { Status = MapboxCode((string)result["code"]) };
            }

            var match = result["matchings"]?.First;
            if (match == null)
            {
                return new MapRoute("Route") { Status = RouteStatusCode.ZERO_RESULTS };
            }

            var route = new List<PointLatLng>();
            var geometry = (string)match["geometry"];
            if (!string.IsNullOrEmpty(geometry))
            {
                PureProjection.PolylineDecode(route, geometry);
            }

            return new MapRoute(route, "Route")
            {
                Status = RouteStatusCode.OK,
                Duration = FormatDuration((double?)match["duration"] ?? 0)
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

        private IReadOnlyList<GDirections> GetMapboxDirections(IReadOnlyList<string> stops, string startLabel,
            string endLabel, bool avoidHighways, bool avoidTolls, bool walkingMode, bool alternatives,
            out DirectionsStatusCode status)
        {
            if (stops == null || stops.Count < 2)
            {
                status = DirectionsStatusCode.INVALID_REQUEST;
                return Array.Empty<GDirections>();
            }

            var profile = walkingMode ? "mapbox/walking" : "mapbox/driving";
            var query = "?geometries=polyline&overview=full&steps=true&alternatives=" +
                (alternatives ? "true" : "false") + "&language=" + Uri.EscapeDataString(LanguageStr ?? "en");

            var exclude = new List<string>();
            if (!walkingMode && avoidHighways) exclude.Add("motorway");
            if (!walkingMode && avoidTolls) exclude.Add("toll");
            if (exclude.Count > 0) query += "&exclude=" + string.Join(",", exclude);

            var url = AddToken(ServiceBase + "/directions/v5/" + profile + "/" + string.Join(";", stops) + query);
            var response = GetProviderResponse(url);
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                status = MapDirectionsStatus(response.StatusCode);
                return Array.Empty<GDirections>();
            }

            var result = JObject.Parse(response.Content);
            if ((string)result["code"] != "Ok")
            {
                status = MapDirectionsStatus((string)result["code"]);
                return Array.Empty<GDirections>();
            }

            var routes = result["routes"] as JArray;
            if (routes == null || routes.Count == 0)
            {
                status = DirectionsStatusCode.ZERO_RESULTS;
                return Array.Empty<GDirections>();
            }

            status = DirectionsStatusCode.OK;
            return routes.Select(route => ReadMapboxDirections(route, startLabel, endLabel)).ToList();
        }

        private static GDirections ReadMapboxDirections(JToken route, string startLabel, string endLabel)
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
                        TravelMode = (string)step["mode"] ?? "driving",
                        StartLocation = stepPoints.FirstOrDefault(),
                        EndLocation = stepPoints.LastOrDefault(),
                        Duration = FormatDuration((double?)step["duration"] ?? 0),
                        Distance = FormatDistance((double?)step["distance"] ?? 0),
                        HtmlInstructions = (string)step["maneuver"]?["instruction"],
                        Points = stepPoints
                    });
                }
            }

            var distance = (double?)route["distance"] ?? 0;
            var duration = (double?)route["duration"] ?? 0;
            return new GDirections
            {
                Summary = (string)route["legs"]?[0]?["summary"] ?? "Route",
                Copyrights = "© Mapbox © OpenStreetMap contributors",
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

        private GeoCoderStatusCode ReadMapboxFeatures(string url, out JArray features)
        {
            features = null;
            var response = GetProviderResponse(AddToken(url));
            if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
            {
                return MapGeocoderStatus(response.StatusCode);
            }

            try
            {
                features = JObject.Parse(response.Content)["features"] as JArray;
            }
            catch (Exception)
            {
                return GeoCoderStatusCode.EXCEPTION_IN_CODE;
            }

            return features == null || features.Count == 0 ? GeoCoderStatusCode.ZERO_RESULTS : GeoCoderStatusCode.OK;
        }

        private string AddToken(string url)
        {
            return url + (url.Contains("?") ? "&" : "?") + "access_token=" +
                Uri.EscapeDataString(_accessToken ?? string.Empty);
        }

        private static PointLatLng? ReadCoordinate(JToken coordinates)
        {
            if (!(coordinates is JArray pair) || pair.Count < 2) return null;
            var lng = (double?)pair[0];
            var lat = (double?)pair[1];
            return lat.HasValue && lng.HasValue ? new PointLatLng(lat.Value, lng.Value) : (PointLatLng?)null;
        }

        private static string FormatPoint(PointLatLng point)
        {
            return FormattableString.Invariant($"{point.Lng},{point.Lat}");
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

        private static DirectionsStatusCode MapDirectionsStatus(string code)
        {
            switch (code)
            {
                case null:
                case "Ok": return DirectionsStatusCode.OK;
                case "NoRoute":
                case "NoSegment": return DirectionsStatusCode.ZERO_RESULTS;
                case "InvalidInput":
                case "ProfileNotFound": return DirectionsStatusCode.INVALID_REQUEST;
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

        private static RouteStatusCode MapboxCode(string code)
        {
            switch (code)
            {
                case "Ok": return RouteStatusCode.OK;
                case "NoMatch":
                case "NoSegment": return RouteStatusCode.ZERO_RESULTS;
                case "InvalidInput":
                case "TooManyCoordinates":
                case "ProfileNotFound": return RouteStatusCode.INVALID_REQUEST;
                default: return RouteStatusCode.EXCEPTION_IN_CODE;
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
    ///     A place returned by Mapbox Search Box.
    /// </summary>
    public sealed class MapboxPlace : IMapPlace
    {
        internal MapboxPlace(string id, string displayName, string formattedAddress, PointLatLng? location,
            string featureType, string category)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
            FeatureType = featureType;
            Category = category;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
        public string FeatureType { get; }
        public string Category { get; }
    }
}

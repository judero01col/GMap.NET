using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class AzureMapProviderBase : PlacesProvider<AzurePlace>
    {
        /// <summary>
        ///     Searches Azure Maps for points of interest and returns the first page of matches.
        /// </summary>
        public IReadOnlyList<AzurePlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var url = $"{BaseUrl}/search/poi/json?api-version=1.0&query={Uri.EscapeDataString(textQuery)}";
            if (!string.IsNullOrWhiteSpace(Language))
            {
                url += "&language=" + Uri.EscapeDataString(Language);
            }

            var response = JObject.Parse(GetContentUsingHttp(AddSubscriptionKey(url)));
            var places = new List<AzurePlace>();
            if (!(response["results"] is JArray matches))
            {
                throw new InvalidOperationException("Azure Maps returned an invalid place search response.");
            }

            foreach (var match in matches)
            {
                var latitude = (double?)match["position"]?["lat"];
                var longitude = (double?)match["position"]?["lon"];
                PointLatLng? location = latitude.HasValue && longitude.HasValue
                    ? new PointLatLng(latitude.Value, longitude.Value)
                    : (PointLatLng?)null;
                places.Add(new AzurePlace((string)match["id"], (string)match["poi"]?["name"],
                    (string)match["address"]?["freeformAddress"], location));
            }

            return places;
        }
    }

    public sealed class AzurePlace : IMapPlace
    {
        internal AzurePlace(string id, string displayName, string formattedAddress, PointLatLng? location)
        {
            Id = id;
            DisplayName = displayName;
            FormattedAddress = formattedAddress;
            Location = location;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string FormattedAddress { get; }
        public PointLatLng? Location { get; }
    }
}

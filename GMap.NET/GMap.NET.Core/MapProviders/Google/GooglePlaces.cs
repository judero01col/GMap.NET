using GMap.NET.Geometry;
using GMap.NET.Services;
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace GMap.NET.MapProviders
{
    public abstract partial class GoogleMapProviderBase : PlacesProvider<GooglePlace>
    {
        /// <summary>
        ///     Searches Google Places API (New) and returns the first page of matching places.
        /// </summary>
        public IReadOnlyList<GooglePlace> SearchPlaces(string textQuery)
        {
            if (string.IsNullOrWhiteSpace(textQuery))
            {
                throw new ArgumentException("A place search query is required.", nameof(textQuery));
            }

            var apiKey = ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("Set ApiKey to a key authorized for Places API (New).");
            }

            var body = new JObject { ["textQuery"] = textQuery, ["languageCode"] = LanguageStr };
            var result = PostGoogleMapsJson("https://places.googleapis.com/v1/places:searchText", apiKey,
                "places.id,places.displayName,places.formattedAddress,places.location", body);
            if (result["error"] is JObject)
            {
                throw new InvalidOperationException("Google Places API rejected the search request.");
            }

            var places = new List<GooglePlace>();
            if (result["places"] is JArray matches)
            {
                foreach (var match in matches)
                {
                    var latitude = (double?)match["location"]?["latitude"];
                    var longitude = (double?)match["location"]?["longitude"];
                    PointLatLng? location = latitude.HasValue && longitude.HasValue
                        ? new PointLatLng(latitude.Value, longitude.Value)
                        : (PointLatLng?)null;
                    places.Add(new GooglePlace((string)match["id"], (string)match["displayName"]?["text"],
                        (string)match["formattedAddress"], location));
                }
            }

            return places;
        }
    }

    /// <summary>
    ///     A place returned by Google Places Text Search.
    /// </summary>
    public sealed class GooglePlace : IMapPlace
    {
        internal GooglePlace(string id, string displayName, string formattedAddress, PointLatLng? location)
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

using System.Collections.Generic;

namespace GMap.NET
{
    public interface PlacesProvider<out TPlace> where TPlace : IMapPlace
    {
        IReadOnlyList<TPlace> SearchPlaces(string textQuery);
    }

    public interface IMapPlace
    {
        string Id { get; }
        string DisplayName { get; }
        string FormattedAddress { get; }
        PointLatLng? Location { get; }
    }
}

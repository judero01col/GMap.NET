using GMap.NET.Geometry;
using System;

namespace GMap.NET.MapProviders
{
    public sealed class ArcGisNatGeoMapProvider : ArcGisMercatorProviderBase
    {
        public static readonly ArcGisNatGeoMapProvider Instance = new ArcGisNatGeoMapProvider();

        private ArcGisNatGeoMapProvider()
        {
            MaxZoom = 16;
            Copyright = "National Geographic, Esri, Garmin, HERE, UNEP-WCMC, USGS, NASA, ESA, METI, NRCAN, GEBCO, NOAA, increment P Corp.";
        }

        public override Guid Id => new Guid("D5889D2F-DA6B-46E2-83E5-B5B72355EE8D");
        public override string Name => "ArcGIS_NatGeo_World_Map";

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            if (zoom < MinZoom || zoom > MaxZoom) return null;

            var url = FormattableString.Invariant(
                $"https://services.arcgisonline.com/ArcGIS/rest/services/NatGeo_World_Map/MapServer/tile/{zoom}/{pos.Y}/{pos.X}");
            return GetTileImageUsingHttp(url);
        }
    }
}

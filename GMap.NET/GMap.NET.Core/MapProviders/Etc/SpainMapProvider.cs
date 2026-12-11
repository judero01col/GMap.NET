using GMap.NET.Geometry;
using System;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     Raster cartography from the Spanish National Geographic Institute.
    /// </summary>
    public class SpainMapProvider : GMapProvider
    {
        public static readonly SpainMapProvider Instance;

        SpainMapProvider()
        {
            Copyright = "© Instituto Geográfico Nacional de España";
            MaxZoom = 17;
            Area = new RectLatLng(43.8741381814747, -9.700927734375, 14.34814453125, 7.8605775962932);
        }

        static SpainMapProvider()
        {
            Instance = new SpainMapProvider();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get;
        } = new Guid("7B70ABB0-1265-4D34-9442-F0788F4F689F");

        public override string Name
        {
            get;
        } = "SpainMap";

        GMapProvider[] _overlays;

        public override GMapProvider[] Overlays
        {
            get
            {
                if (_overlays == null)
                {
                    _overlays = new GMapProvider[] {this};
                }

                return _overlays;
            }
        }

        public override PureProjection Projection
        {
            get
            {
                return MercatorProjection.Instance;
            }
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            if (zoom < MinZoom || zoom > 17)
            {
                return null;
            }

            // The IGN TMS grid counts rows from the south.
            long tmsY = (1L << zoom) - 1 - pos.Y;
            string url = FormattableString.Invariant($"https://tms-mapa-raster.ign.es/1.0.0/mapa-raster/{zoom}/{pos.X}/{tmsY}.jpeg");
            return GetTileImageUsingHttp(url);
        }

        #endregion

    }
}

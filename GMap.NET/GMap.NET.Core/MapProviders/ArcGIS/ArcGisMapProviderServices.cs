using GMap.NET.Geometry;
using System;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     ArcGIS_World_Terrain_Base_Map provider, http://server.arcgisonline.com
    /// </summary>
    public class ArcGisMapProviderServices : ArcGisMercatorProviderBase
    {
        public static readonly ArcGisMapProviderServices Instance;

        ArcGisMapProviderServices()
        {
        }

        static ArcGisMapProviderServices()
        {
            Instance = new ArcGisMapProviderServices();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get;
        } = new Guid("927F175B-5200-4D95-A99B-1C87C93099DA");

        public override string Name
        {
            get;
        } = "ArcGIS_World_Terrain_Base_Map";

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            string url = MakeTileImageUrl(pos, zoom, LanguageStr);

            return GetTileImageUsingHttp(url);
        }

        #endregion

        string MakeTileImageUrl(GPoint pos, int zoom, string language)
        {
            // https://services.arcgisonline.com/ArcGIS/rest/services/World_Terrain_Base/MapServer/tile/0/0/0jpg

            return string.Format(UrlFormat, zoom, pos.Y, pos.X);
        }

        static readonly string UrlFormat =
            "https://services.arcgisonline.com/ArcGIS/rest/services/World_Terrain_Base/MapServer/tile/{0}/{1}/{2}";
    }
}

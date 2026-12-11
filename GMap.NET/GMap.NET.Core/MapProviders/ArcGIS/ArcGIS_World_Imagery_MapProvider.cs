using System;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     ArcGIS_World_Imagery_Map provider, http://server.arcgisonline.com
    /// </summary>
    public class ArcGIS_World_Imagery_MapProvider : ArcGISMapMercatorProviderBase
    {
        public static readonly ArcGIS_World_Imagery_MapProvider Instance;

        ArcGIS_World_Imagery_MapProvider()
        {
        }

        static ArcGIS_World_Imagery_MapProvider()
        {
            Instance = new ArcGIS_World_Imagery_MapProvider();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get;
        } = new Guid("FF7ADDAD-F155-41DB-BC42-CC6FD97C8B9D");

        public override string Name
        {
            get;
        } = "ArcGIS_World_Imagery_Map";

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            string url = MakeTileImageUrl(pos, zoom, LanguageStr);

            return GetTileImageUsingHttp(url);
        }

        #endregion

        string MakeTileImageUrl(GPoint pos, int zoom, string language)
        {
            // https://services.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/1/0/1.jpg

            return string.Format(UrlFormat, zoom, pos.Y, pos.X);
        }

        static readonly string UrlFormat =
            "https://services.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{0}/{1}/{2}";
    }
}

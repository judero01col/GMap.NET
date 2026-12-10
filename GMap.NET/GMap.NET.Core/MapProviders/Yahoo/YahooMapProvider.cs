using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Xml;
using GMap.NET.Internals;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    public abstract class YahooMapProviderBase : GMapProvider, GeocodingProvider
    {
        public YahooMapProviderBase()
        {
            RefererUrl = "http://maps.yahoo.com/";
            Copyright = string.Format("© Yahoo! Inc. - Map data & Imagery ©{0} NAVTEQ", DateTime.Today.Year);
        }

        public string AppId = string.Empty;
        public int MinExpectedQuality = 39;

        #region GMapProvider Members

        public override Guid Id
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        public override string Name
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        public override PureProjection Projection
        {
            get
            {
                return MercatorProjection.Instance;
            }
        }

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

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            throw new NotImplementedException();
        }

        #endregion

        #region GeocodingProvider Members

        public GeoCoderStatusCode GetPoints(string keywords, out List<PointLatLng> pointList)
        {
            // http://where.yahooapis.com/geocode?q=lithuania,vilnius&appid=1234&flags=CG&gflags=QL&locale=LT-lt

            #region -- response --

            //<ResultSet version="1.0"><Error>0</Error><ErrorMessage>No error</ErrorMessage><Locale>LT-lt</Locale><Quality>40</Quality><Found>1</Found><Result><quality>40</quality><latitude>54.689850</latitude><longitude>25.269260</longitude><offsetlat>54.689850</offsetlat><offsetlon>25.269260</offsetlon><radius>46100</radius></Result></ResultSet>

            #endregion

            return GetLatLngFromGeocoderUrl(MakeGeocoderUrl(keywords), out pointList);
        }

        public PointLatLng? GetPoint(string keywords, out GeoCoderStatusCode status)
        {
            List<PointLatLng> pointList;
            status = GetPoints(keywords, out pointList);
            return pointList != null && pointList.Count > 0 ? pointList[0] : (PointLatLng?)null;
        }

        public GeoCoderStatusCode GetPoints(Placemark placemark, out List<PointLatLng> pointList)
        {
            // http://where.yahooapis.com/geocode?country=LT&state=Vilniaus+Apskritis&county=Vilniaus+Miesto+Savivaldybe&city=Vilnius&neighborhood=Naujamiestis&postal=01108&street=J.+Tumo-Vaizganto+Gatve&house=2&appid=1234&flags=CG&gflags=QL&locale=LT-lt

            #region -- response --

            //<ResultSet version="1.0"><Error>0</Error><ErrorMessage>No error</ErrorMessage><Locale>LT-lt</Locale><Quality>19</Quality><Found>1</Found><Result><quality>87</quality><latitude>54.690181</latitude><longitude>25.269483</longitude><offsetlat>54.690227</offsetlat><offsetlon>25.269278</offsetlon><radius>500</radius></Result></ResultSet>

            #endregion

            return GetLatLngFromGeocoderUrl(MakeGeocoderDetailedUrl(placemark), out pointList);
        }

        public PointLatLng? GetPoint(Placemark placemark, out GeoCoderStatusCode status)
        {
            List<PointLatLng> pointList;
            status = GetPoints(placemark, out pointList);
            return pointList != null && pointList.Count > 0 ? pointList[0] : (PointLatLng?)null;
        }

        public GeoCoderStatusCode GetPlacemarks(PointLatLng location, out List<Placemark> placemarkList)
        {
            // http://where.yahooapis.com/geocode?q=54.689850,25.269260&appid=1234&flags=G&gflags=QRL&locale=LT-lt

            #region -- response --

            //<ResultSet version="1.0"><Error>0</Error><ErrorMessage>No error</ErrorMessage><Locale>LT-lt</Locale><Quality>99</Quality><Found>1</Found><Result><quality>99</quality><latitude>54.689850</latitude><longitude>25.269260</longitude><offsetlat>54.689850</offsetlat><offsetlon>25.269260</offsetlon><radius>500</radius><name>54.689850,25.269260</name><line1>2 J. Tumo-Vaizganto Gatve</line1><line2>01108 Naujamiestis</line2><line3/><line4>Lietuvos Respublika</line4><house>2</house><street>J. Tumo-Vaizganto Gatve</street><xstreet/><unittype/><unit/><postal>01108</postal><level4>Naujamiestis</level4><level3>Vilnius</level3><level2>Vilniaus Miesto Savivaldybe</level2><level1>Vilniaus Apskritis</level1><level0>Lietuvos Respublika</level0><level0code>LT</level0code><level1code/><level2code/><hash/><woeid>12758362</woeid><woetype>11</woetype><uzip>01108</uzip></Result></ResultSet>

            #endregion

            return GetPlacemarksFromReverseGeocoderUrl(MakeReverseGeocoderUrl(location), out placemarkList);
        }

        public Placemark? GetPlacemark(PointLatLng location, out GeoCoderStatusCode status)
        {
            List<Placemark> placemarkList;
            status = GetPlacemarks(location, out placemarkList);
            return placemarkList != null && placemarkList.Count > 0 ? placemarkList[0] : (Placemark?)null;
        }

        #region -- internals --

        string MakeGeocoderUrl(string keywords)
        {
            return string.Format(CultureInfo.InvariantCulture,
                GeocoderUrlFormat,
                keywords.Replace(' ', '+'),
                AppId,
                !string.IsNullOrEmpty(LanguageStr) ? "&locale=" + LanguageStr : "");
        }

        string MakeGeocoderDetailedUrl(Placemark placemark)
        {
            return string.Format(GeocoderDetailedUrlFormat,
                PrepareUrlString(placemark.CountryName),
                PrepareUrlString(placemark.AdministrativeAreaName),
                PrepareUrlString(placemark.SubAdministrativeAreaName),
                PrepareUrlString(placemark.LocalityName),
                PrepareUrlString(placemark.DistrictName),
                PrepareUrlString(placemark.PostalCodeNumber),
                PrepareUrlString(placemark.ThoroughfareName),
                PrepareUrlString(placemark.HouseNo),
                AppId,
                !string.IsNullOrEmpty(LanguageStr) ? "&locale=" + LanguageStr : string.Empty);
        }

        string MakeReverseGeocoderUrl(PointLatLng pt)
        {
            return string.Format(CultureInfo.InvariantCulture,
                ReverseGeocoderUrlFormat,
                pt.Lat,
                pt.Lng,
                AppId,
                !string.IsNullOrEmpty(LanguageStr) ? "&locale=" + LanguageStr : "");
        }

        string PrepareUrlString(string str)
        {
            if (str == null) return string.Empty;
            return str.Replace(' ', '+');
        }

        GeoCoderStatusCode GetLatLngFromGeocoderUrl(string url, out List<PointLatLng> pointList)
        {
            var status = GeoCoderStatusCode.UNKNOWN_ERROR;
            pointList = null;

            try
            {
                string geo = GMaps.Instance.UseGeocoderCache
                    ? Cache.Instance.GetContent(url, CacheType.GeocoderCache, TimeSpan.FromHours(TTLCache))
                    : string.Empty;

                bool cache = false;

                if (string.IsNullOrEmpty(geo))
                {
                    geo = GetContentUsingHttp(url);

                    if (!string.IsNullOrEmpty(geo))
                    {
                        cache = true;
                    }
                }

                if (!string.IsNullOrEmpty(geo))
                {
                    if (geo.StartsWith("<?xml") && geo.Contains("<Result"))
                    {
                        if (cache && GMaps.Instance.UseGeocoderCache)
                        {
                            Cache.Instance.SaveContent(url, CacheType.GeocoderCache, geo);
                        }

                        var doc = new XmlDocument();
                        doc.LoadXml(geo);
                        {
                            var l = doc.SelectNodes("/ResultSet/Result");
                            if (l != null)
                            {
                                pointList = new List<PointLatLng>();

                                foreach (XmlNode n in l)
                                {
                                    var nn = n.SelectSingleNode("quality");
                                    if (nn != null)
                                    {
                                        int quality = int.Parse(nn.InnerText);
                                        if (quality < MinExpectedQuality) continue;

                                        nn = n.SelectSingleNode("latitude");
                                        if (nn != null)
                                        {
                                            double lat = double.Parse(nn.InnerText, CultureInfo.InvariantCulture);

                                            nn = n.SelectSingleNode("longitude");
                                            if (nn != null)
                                            {
                                                double lng = double.Parse(nn.InnerText, CultureInfo.InvariantCulture);
                                                pointList.Add(new PointLatLng(lat, lng));
                                            }
                                        }
                                    }
                                }

                                status = GeoCoderStatusCode.OK;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                status = GeoCoderStatusCode.EXCEPTION_IN_CODE;
                Debug.WriteLine("GetLatLngFromGeocoderUrl: " + ex);
            }

            return status;
        }

        GeoCoderStatusCode GetPlacemarksFromReverseGeocoderUrl(string url, out List<Placemark> placemarkList)
        {
            var status = GeoCoderStatusCode.UNKNOWN_ERROR;
            placemarkList = null;

            try
            {
                string geo = GMaps.Instance.UsePlacemarkCache
                    ? Cache.Instance.GetContent(url, CacheType.PlacemarkCache, TimeSpan.FromHours(TTLCache))
                    : string.Empty;

                bool cache = false;

                if (string.IsNullOrEmpty(geo))
                {
                    geo = GetContentUsingHttp(url);

                    if (!string.IsNullOrEmpty(geo))
                    {
                        cache = true;
                    }
                }

                if (!string.IsNullOrEmpty(geo))
                {
                    if (geo.StartsWith("<?xml") && geo.Contains("<ResultSet"))
                    {
                        if (cache && GMaps.Instance.UsePlacemarkCache)
                        {
                            Cache.Instance.SaveContent(url, CacheType.PlacemarkCache, geo);
                        }

                        var doc = new XmlDocument();
                        doc.LoadXml(geo);
                        {
                            var l = doc.SelectNodes("/ResultSet/Result");
                            if (l != null)
                            {
                                placemarkList = new List<Placemark>();

                                foreach (XmlNode n in l)
                                {
                                    var vl = n.SelectSingleNode("name");
                                    if (vl == null) continue;

                                    var placemark = new Placemark(vl.InnerText);

                                    vl = n.SelectSingleNode("level0");
                                    if (vl != null)
                                    {
                                        placemark.CountryName = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("level0code");
                                    if (vl != null)
                                    {
                                        placemark.CountryNameCode = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("postal");
                                    if (vl != null)
                                    {
                                        placemark.PostalCodeNumber = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("level1");
                                    if (vl != null)
                                    {
                                        placemark.AdministrativeAreaName = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("level2");
                                    if (vl != null)
                                    {
                                        placemark.SubAdministrativeAreaName = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("level3");
                                    if (vl != null)
                                    {
                                        placemark.LocalityName = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("level4");
                                    if (vl != null)
                                    {
                                        placemark.DistrictName = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("street");
                                    if (vl != null)
                                    {
                                        placemark.ThoroughfareName = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("house");
                                    if (vl != null)
                                    {
                                        placemark.HouseNo = vl.InnerText;
                                    }

                                    vl = n.SelectSingleNode("radius");
                                    if (vl != null)
                                    {
                                        placemark.Accuracy = int.Parse(vl.InnerText);
                                    }

                                    placemarkList.Add(placemark);
                                }

                                status = GeoCoderStatusCode.OK;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                status = GeoCoderStatusCode.EXCEPTION_IN_CODE;
                Debug.WriteLine("GetPlacemarkFromReverseGeocoderUrl: " + ex);
            }

            return status;
        }

        static readonly string ReverseGeocoderUrlFormat =
            "http://where.yahooapis.com/geocode?q={0},{1}&appid={2}&flags=G&gflags=QRL{3}";

        static readonly string GeocoderUrlFormat =
            "http://where.yahooapis.com/geocode?q={0}&appid={1}&flags=CG&gflags=QL{2}";

        static readonly string GeocoderDetailedUrlFormat =
            "http://where.yahooapis.com/geocode?country={0}&state={1}&county={2}&city={3}&neighborhood={4}&postal={5}&street={6}&house={7}&appid={8}&flags=CG&gflags=QL{9}";

        #endregion

        #endregion
    }
}

using GMap.NET.Geometry;
using System;
using System.Globalization;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     http://en.wikipedia.org/wiki/NearMap
    ///     nearmap originally allowed personal use of images for free for non-enterprise users.
    ///     However this free access ended in December 2012, when the company modified its business model to user-pay
    /// </summary>
    public abstract class NearMapProviderBase : GMapProvider
    {
        public NearMapProviderBase()
        {
            // credentials doesn't work ;/
            //Credential = new NetworkCredential("greatmaps", "greatmaps");

            //try ForceBasicHttpAuthentication(...);
        }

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

        public static new int GetServerNum(GPoint pos, int max)
        {
            // var hostNum=((opts.nodes!==0)?((tileCoords.x&2)%opts.nodes):0)+opts.nodeStart;
            return (int)(pos.X & 2) % max;
        }

        static readonly string SecureStr = "Vk52edzNRYKbGjF8Ur0WhmQlZs4wgipDETyL1oOMXIAvqtxJBuf7H36acCnS9P";

        public string GetSafeString(GPoint pos)
        {
            #region -- source --

            /*
            TileLayer.prototype.differenceEngine=function(s,a)
            {
                var offset=0,result="",alen=a.length,v,p;
                for(var i=0; i<alen; i++)
                {
                    v=parseInt(a.charAt(i),10);
                    if(!isNaN(v))
                    {
                        offset+=v;
                        p=s.charAt(offset%s.length);
                        result+=p
                    }             
                }
                return result
            };    
          
            TileLayer.prototype.getSafeString=function(x,y,nmd)
            {
                 var arg=x.toString()+y.toString()+((3*x)+y).toString();
                 if(nmd)
                 {
                    arg+=nmd
                 }
                 return this.differenceEngine(TileLayer._substring,arg)
            };  
           */

            #endregion

            string arg = pos.X.ToString() + pos.Y.ToString() + (3 * pos.X + pos.Y).ToString();

            string ret = "&s=";
            int offset = 0;
            for (int i = 0; i < arg.Length; i++)
            {
                offset += int.Parse(arg[i].ToString());
                ret += SecureStr[offset % SecureStr.Length];
            }

            return ret;
        }
    }

    /// <summary>
    ///     Nearmap vertical aerial imagery via Tile API v3.
    /// </summary>
    public class NearMapProvider : NearMapProviderBase
    {
        public static readonly NearMapProvider Instance;

        NearMapProvider()
        {
            Copyright = "© Nearmap";
        }

        static NearMapProvider()
        {
            Instance = new NearMapProvider();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get;
        } = new Guid("E33803DF-22CB-4FFA-B8E3-15383ED9969D");

        public override string Name
        {
            get;
        } = "NearMap";

        /// <summary>
        ///     Configures the API key for Nearmap Tile API v3.
        /// </summary>
        public void Configure(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new ArgumentException("A Nearmap API key is required.", nameof(apiKey));
            }

            _escapedApiKey = Uri.EscapeDataString(apiKey.Trim());
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            var key = _escapedApiKey;
            if (key == null)
            {
                return null;
            }

            var url = string.Format(CultureInfo.InvariantCulture, TileUrlFormat, zoom, pos.X, pos.Y, key);
            return GetTileImageUsingHttp(url);
        }

        #endregion

        private const string TileUrlFormat = "https://api.nearmap.com/tiles/v3/Vert/{0}/{1}/{2}.jpg?apikey={3}";
        private volatile string _escapedApiKey;
    }
}

using System;
using System.Diagnostics;
using System.Net;
using GMap.NET.MapProviders;
using Newtonsoft.Json;

namespace Demo
{
    internal static class ProviderCredentials
    {
        // An empty result means the provider can be used without further credential configuration.
        public static string Configure(GMapProvider provider, Func<string, string> readSetting)
        {
            try
            {
                switch (provider)
                {
                    case GoogleMapProviderBase google:
                        google.ApiKey = Read("GoogleApiKey");
                        break;
                    case OpenStreetMapGraphHopperProvider graphHopper:
                        graphHopper.ApiKey = Read("GraphHopperApiKey");
                        break;
                    case BingMapProviderBase bing:
                        var bingKey = Read("BingClientKey");
                        if (bingKey.Length != 0)
                        {
                            bing.ClientKey = bingKey;
                        }
                        break;
                    case AzureMapProviderBase azure:
                        return Required("AzureSubscriptionKey", key => azure.SubscriptionKey = key);
                    case ArcGisProviderBase arcgis:
                        arcgis.ApiKey = Read("ArcGISApiKey");
                        break;
                    case MapboxMapProvider mapbox:
                        return Required("MapboxAccessToken", mapbox.Configure);
                    case MapTilerStreetsMapProvider mapTiler:
                        return Required("MapTilerApiKey", mapTiler.Configure);
                    case NearMapProvider nearMap:
                        return Required("NearMapApiKey", nearMap.Configure);
                    case StadiaMapProvider stadia:
                        return Required("StadiaApiKey", stadia.Configure);
                    case TomTomMapProvider tomTom:
                        return Required("TomTomApiKey", tomTom.Configure);
                    case HereMapProviderBase here:
                        var appId = Read("HereAppId");
                        var appCode = Read("HereAppCode");
                        if (appId.Length == 0 || appCode.Length == 0)
                        {
                            return "Set MapTiles:HereAppId and MapTiles:HereAppCode in appsettings.json";
                        }

                        here.AppId = appId;
                        here.AppCode = appCode;
                        break;
                    case YandexMapProvider yandex:
                        return Required("YandexApiKey", yandex.Configure);
                }
            }
            catch (Exception exception) when (exception is WebException || exception is FormatException
                || exception is InvalidOperationException || exception is JsonException)
            {
                Trace.TraceWarning("Configuration failed for map provider {0}", provider.Name);
                return "Provider configuration could not be loaded";
            }

            return "";

            string Read(string name) => readSetting(name)?.Trim() ?? "";

            string Required(string name, Action<string> configure)
            {
                var value = Read(name);
                if (value.Length == 0)
                {
                    return $"Set MapTiles:{name} in appsettings.json";
                }

                configure(value);
                return "";
            }
        }
    }
}

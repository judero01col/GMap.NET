using System;
using System.IO;
using GMap.NET.MapProviders;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Demo
{
    internal static class DesktopSettings
    {
        public static void ConfigureProviders()
        {
            var defaults = ReadMapTiles("appsettings.json");
            var local = ReadMapTiles("appsettings.Local.json");
            GMapProviders.GoogleMap.ApiKey = ReadKey("GoogleApiKey");
            GMapProviders.OpenStreetMapGraphHopper.ApiKey = ReadKey("GraphHopperApiKey");

            string ReadKey(string name) => ((string)(local[name] ?? defaults[name]) ?? "").Trim();
        }

        private static JObject ReadMapTiles(string fileName)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
            if (!File.Exists(path))
            {
                return new JObject();
            }

            try
            {
                return JObject.Parse(File.ReadAllText(path))["MapTiles"] as JObject ?? new JObject();
            }
            catch (JsonException)
            {
                throw new InvalidDataException("Invalid JSON in " + fileName + ".");
            }
        }
    }
}

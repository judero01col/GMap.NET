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
#if DEBUG
            var development = ReadMapTiles("appsettings.Development.json");
#else
            var development = new JObject();
#endif
            var local = ReadMapTiles("appsettings.Local.json");
            foreach (var provider in GMapProviders.List)
            {
                ProviderCredentials.Configure(provider, ReadSetting);
            }

            string ReadSetting(string name) => (string)(local[name] ?? development[name] ?? defaults[name]) ?? "";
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

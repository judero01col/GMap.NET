using GMap.NET;
using GMap.NET.CacheProviders;
using GMap.NET.Geometry;
using GMap.NET.MapProviders;

namespace UnitTest.GMap.NET.Core;

[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public class OpenCycleLandscapeIntegrationTests
{
    [TestMethod]
    [DataRow(511)]
    [DataRow(512)]
    [DataRow(513)]
    public void DownloadsHostedLandscapePngWithoutCachedTiles(int x)
    {
        AssertLandscapeDownload(string.Empty, new GPoint(x, 340));
    }

    [TestMethod]
    public void DownloadsAuthenticatedLandscapePngWithoutCachedTiles()
    {
        const string keyVariable = "GMAP_TEST_THUNDERFOREST_API_KEY";
        var key = Environment.GetEnvironmentVariable(keyVariable);
        if (string.IsNullOrWhiteSpace(key))
        {
            Assert.Inconclusive($"Set {keyVariable} to run this integration test.");
        }

        AssertLandscapeDownload(key, new GPoint(512, 340));
    }

    private static void AssertLandscapeDownload(string apiKey, GPoint position)
    {
        var provider = GMapProviders.OpenCycleLandscapeMap;
        var maps = GMaps.Instance;
        var previousKey = provider.ApiKey;
        var previousMode = maps.Mode;
        var previousUseMemoryCache = maps.UseMemoryCache;

        try
        {
            provider.ApiKey = apiKey;
            maps.Mode = AccessMode.ServerOnly;
            maps.UseMemoryCache = false;

            using var tile = maps.GetImageFrom(provider, position, 10, out var error);
            Assert.IsTrue(error == null, $"Thunderforest tile request failed ({error?.GetType().Name}).");
            Assert.IsNotNull(tile);
            var pngSignature = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
            CollectionAssert.AreEqual(pngSignature, tile.Data.ToArray().Take(pngSignature.Length).ToArray());
        }
        finally
        {
            provider.ApiKey = previousKey;
            maps.Mode = previousMode;
            maps.UseMemoryCache = previousUseMemoryCache;
        }
    }
}

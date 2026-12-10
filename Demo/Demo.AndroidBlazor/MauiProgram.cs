using GMap.NET.MapProviders;
using Microsoft.AspNetCore.Components.WebView.Maui;
using Microsoft.Extensions.Configuration;
using Microsoft.Maui.Storage;

namespace Demo.AndroidBlazor;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        using var settings = FileSystem.OpenAppPackageFileAsync("appsettings.json").GetAwaiter().GetResult();
        builder.Configuration.AddJsonStream(settings);
        var bingClientKey = builder.Configuration["MapTiles:BingClientKey"]?.Trim();
        if (!string.IsNullOrEmpty(bingClientKey))
        {
            GMapProviders.BingMap.ClientKey = bingClientKey;
            GMapProviders.BingSatelliteMap.ClientKey = bingClientKey;
        }

        builder.UseMauiApp<MapApplication>();
        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        return builder.Build();
    }
}

public sealed class MapApplication : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var webView = new BlazorWebView { HostPage = "wwwroot/index.html" };
        webView.RootComponents.Add(new RootComponent
        {
            Selector = "#app",
            ComponentType = typeof(Components.MapDemo)
        });
        return new Window(new ContentPage { Content = webView });
    }
}

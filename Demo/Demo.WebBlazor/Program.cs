using Demo.WebBlazor;
using Demo.WebBlazor.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<DemoMap>();
builder.Services.AddHttpClient("VilniusTransport");
builder.Services.AddSingleton(services => new VilniusTransport(
    services.GetRequiredService<IHttpClientFactory>().CreateClient("VilniusTransport")));

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.Services.GetRequiredService<DemoMap>().MapTiles(app);
app.MapGet("/demo/vilnius-vehicles", async (VilniusTransport transport, CancellationToken cancellationToken) =>
{
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeout.CancelAfter(TimeSpan.FromSeconds(8));
    try
    {
        return Results.Ok(await transport.GetVehiclesAsync(timeout.Token));
    }
    catch (Exception exception) when (exception is HttpRequestException or IOException or InvalidDataException or OperationCanceledException)
    {
        return Results.StatusCode(StatusCodes.Status502BadGateway);
    }
});
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

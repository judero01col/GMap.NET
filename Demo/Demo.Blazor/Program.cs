using Demo.Blazor;
using Demo.Blazor.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<DemoMap>();

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.Services.GetRequiredService<DemoMap>().MapTiles(app);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

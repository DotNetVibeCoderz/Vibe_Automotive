using Automotive.Net.Gallery;
using Automotive.Net.Gallery.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton(services =>
{
    var log = services.GetRequiredService<ILogger<GalleryCatalog>>();
    return new GalleryCatalog(GalleryCatalog.LoadPlugins(Path.Combine(AppContext.BaseDirectory, "plugins"), (file, reason) => log.LogWarning("Plugin {File} was skipped: {Reason}", file, reason)));
});

var app = builder.Build();
app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    headers.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; script-src 'self' 'wasm-unsafe-eval' 'unsafe-inline'; frame-ancestors 'self'; base-uri 'self'";
    return next();
});
app.UseStatusCodePagesWithReExecute("/not-found");
app.UseAntiforgery();
app.MapStaticAssets();

// Language is a cookie so that pages arrive in the right language on the first request.
app.MapGet("/language/{code}", (string code, string? back, HttpContext context) =>
{
    context.Response.Cookies.Append("lang", code == "id" ? "id" : "en", new() { MaxAge = TimeSpan.FromDays(365), SameSite = SameSiteMode.Lax, IsEssential = true });
    return Results.LocalRedirect(back is ['/', not ('/' or '\\'), ..] ? back : "/");
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

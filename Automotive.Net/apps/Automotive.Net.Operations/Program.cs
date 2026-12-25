using Automotive.Net.Operations;
using Automotive.Net.Operations.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var settings = builder.Configuration.GetSection("Operations");
string database = settings["Database"] is { Length: > 0 } path ? path
    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "Automotive.Net", "operations.db");
if (database != ":memory:") Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(database))!);
var desk = await OperationsDesk.OpenAsync(database, settings.GetValue("SampleData", true));
builder.Services.AddSingleton(_ => desk);
builder.Services.AddSingleton(new Areas(settings["Areas"]));
builder.Services.AddScoped<Person>();

var app = builder.Build();
app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    headers.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'self'";
    return next();
});
app.UseAntiforgery();
app.MapStaticAssets();
app.MapGet("/", (Areas areas) => Results.Redirect("/" + areas.Enabled[0]));
app.MapGet("/language/{code}", (string code, string? back, HttpContext context) =>
{
    context.Response.Cookies.Append("lang", code == "id" ? "id" : "en", new() { MaxAge = TimeSpan.FromDays(365), SameSite = SameSiteMode.Lax, IsEssential = true });
    return Results.LocalRedirect(back is ['/', not ('/' or '\\'), ..] ? back : "/");
});
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

namespace Automotive.Net.Operations
{
    /// <summary>The applications this host serves. One host can serve one of them, for example only the factory.</summary>
    public sealed class Areas
    {
        private static readonly string[] Known = ["workshop", "factory", "fleet"];

        public Areas(string? names)
        {
            string[] wanted = string.IsNullOrWhiteSpace(names) ? Known : names.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (wanted.FirstOrDefault(w => !Known.Contains(w)) is { } unknown) throw new InvalidOperationException($"Unknown area '{unknown}' in Operations:Areas. Use workshop, factory or fleet.");
            Enabled = [.. Known.Where(wanted.Contains)];
        }

        public IReadOnlyList<string> Enabled { get; }
    }

    /// <summary>Who is working on this page. The name goes into the history of orders and units.</summary>
    public sealed class Person { public string Name { get; set; } = ""; }

    public sealed record Words(string Language)
    {
        public string T(string en, string id) => Language == "id" ? id : en;
    }
}

using System.Security.Cryptography;
using Automotive.Net.Operations;
using Automotive.Net.Operations.Components;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var settings = builder.Configuration.GetSection("Operations");
string database = settings["Database"] is { Length: > 0 } path ? path
    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "Automotive.Net", "operations.db");
if (database != ":memory:") Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(database))!);
var desk = await OperationsDesk.OpenAsync(database, settings.GetValue("SampleData", true));
builder.Services.AddSingleton(_ => desk);
builder.Services.AddSingleton(new Areas(settings["Areas"]));
builder.Services.AddSingleton(desk.People);
builder.Services.AddScoped<Person>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "operations"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Lax;
    o.LoginPath = "/sign-in"; o.ReturnUrlParameter = "back";
    o.ExpireTimeSpan = TimeSpan.FromHours(12);
    o.Events.OnValidatePrincipal = async c =>
    {
        if (c.Principal is not null && desk.People.Find(c.Principal) is not null) return;
        c.RejectPrincipal();
        await c.HttpContext.SignOutAsync();
    };
});
// Everything needs a sign-in unless it says otherwise.
builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Only somebody who can read the log or the settings of this host can create the first account.
string setupCode = settings["SetupCode"] is { Length: > 0 } fixedCode ? fixedCode : Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

var app = builder.Build();
app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    headers.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'; frame-ancestors 'none'; form-action 'self'; base-uri 'self'";
    return next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets().AllowAnonymous();
app.MapGet("/", (Areas areas, People people, HttpContext context) => Results.Redirect("/" + (areas.Enabled.FirstOrDefault(a => people.Find(context.User)?.Can(a) == true) ?? "account")));
app.MapPost("/account/sign-in", async ([FromForm] string? user, [FromForm] string? password, [FromForm] string? back, People people, HttpContext context) =>
{
    if (people.Check(user, password) is not { } account) return Results.LocalRedirect("/sign-in?failed=1&back=" + Uri.EscapeDataString(Local(back)));
    await context.SignInAsync(People.Principal(account));
    return Results.LocalRedirect(Local(back));
}).AllowAnonymous();
app.MapPost("/account/setup", async ([FromForm] string? code, [FromForm] string? user, [FromForm] string? name, [FromForm] string? password, People people, HttpContext context) =>
{
    if (!CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes((code ?? "").Trim()), System.Text.Encoding.UTF8.GetBytes(setupCode))) return Results.LocalRedirect("/setup?problem=code");
    try { await context.SignInAsync(People.Principal(await people.CreateFirstAsync(user ?? "", name ?? "", password ?? ""))); }
    catch (ArgumentException) { return Results.LocalRedirect("/setup?problem=input"); }
    catch (InvalidOperationException) { return Results.LocalRedirect("/sign-in"); }
    return Results.LocalRedirect("/");
}).AllowAnonymous();
// The form field makes the framework check the antiforgery token.
app.MapPost("/account/sign-out", async ([FromForm] string? back, HttpContext context) =>
{
    await context.SignOutAsync();
    return Results.LocalRedirect("/sign-in");
}).AllowAnonymous();
app.MapGet("/language/{code}", (string code, string? back, HttpContext context) =>
{
    context.Response.Cookies.Append("lang", code == "id" ? "id" : "en", new() { MaxAge = TimeSpan.FromDays(365), SameSite = SameSiteMode.Lax, IsEssential = true });
    return Results.LocalRedirect(Local(back));
}).AllowAnonymous();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
if (!desk.People.Any) app.Lifetime.ApplicationStarted.Register(() => app.Logger.LogWarning("No accounts yet. Open {Address}/setup and enter this setup code: {Code}", app.Urls.FirstOrDefault(), setupCode));
app.Run();

static string Local(string? back) => back is ['/', not ('/' or '\\'), ..] ? back : "/";

namespace Automotive.Net.Operations
{
    /// <summary>The applications this host serves. One host can serve one of them, for example only the factory.</summary>
    public sealed class Areas
    {
        public static IReadOnlyList<string> Known { get; } = ["workshop", "factory", "fleet"];

        public Areas(string? names)
        {
            IReadOnlyList<string> wanted = string.IsNullOrWhiteSpace(names) ? Known : names.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (wanted.FirstOrDefault(w => !Known.Contains(w)) is { } unknown) throw new InvalidOperationException($"Unknown area '{unknown}' in Operations:Areas. Use workshop, factory or fleet.");
            Enabled = [.. Known.Where(wanted.Contains)];
        }

        public IReadOnlyList<string> Enabled { get; }
    }

    public sealed record Words(string Language)
    {
        public string T(string en, string id) => Language == "id" ? id : en;
    }
}

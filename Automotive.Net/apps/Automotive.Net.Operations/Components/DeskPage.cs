using System.Globalization;
using Automotive.Net.Core;
using Microsoft.AspNetCore.Components;

namespace Automotive.Net.Operations.Components;

/// <summary>Reloads when anybody changes data and shows rule violations as messages.</summary>
public abstract class DeskPage : ComponentBase, IDisposable
{
    [Inject] protected OperationsDesk Desk { get; set; } = default!;
    [Inject] protected Person Person { get; set; } = default!;
    [Inject] protected Areas Areas { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ILoggerFactory Loggers { get; set; } = default!;
    [CascadingParameter] protected Words W { get; set; } = default!;

    protected abstract string Area { get; }
    protected Account? Account { get; private set; }
    protected virtual bool Exists => Areas.Enabled.Contains(Area);
    /// <summary>Whether this person may see and use the page.</summary>
    protected bool Available => Exists && Account?.Can(Area) == true;
    protected string? Problem { get; private set; }
    protected string? Done { get; private set; }
    protected bool Busy { get; private set; }
    protected string By => Account?.Name ?? "";

    protected abstract Task LoadAsync();

    protected override async Task OnInitializedAsync()
    {
        Desk.People.Changed += Refresh;
        Desk.Changed += Refresh;
        if (await AllowedAsync()) await LoadAsync();
    }

    /// <summary>Asks again for every change, because access can end while a page is open.</summary>
    private async Task<bool> AllowedAsync()
    {
        Account = await Person.CurrentAsync();
        if (Account is null) Navigation.NavigateTo("/sign-in", forceLoad: true);
        return Available;
    }

    private void Refresh() => _ = InvokeAsync(async () => { if (await AllowedAsync()) await LoadAsync(); StateHasChanged(); });

    protected async Task Try(Func<Task> action, string? done = null)
    {
        if (Busy) return;
        (Busy, Problem, Done) = (true, null, null);
        try { if (!await AllowedAsync()) return; await action(); Done = done; }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            Problem = e is ArgumentException a && a.ParamName is not null ? e.Message.Split(" (Parameter")[0] : e.Message;
            if (Available) await LoadAsync();
        }
        catch (Exception e)
        {
            Loggers.CreateLogger(GetType()).LogError(e, "The change failed.");
            Problem = W.T("The change was not saved. Try again.", "Perubahan tidak tersimpan. Coba lagi.");
        }
        finally { Busy = false; }
    }

    protected static string Rp(Money m) => m.Currency == "IDR" ? "Rp " + m.Amount.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.') : m.ToString();
    protected string N(double v) => v.ToString("#,0", CultureInfo.GetCultureInfo(W.Language == "id" ? "id-ID" : "en-GB"));
    protected string D(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.GetCultureInfo(W.Language == "id" ? "id-ID" : "en-GB"));

    protected string AreaName(string area) => area switch { "workshop" => W.T("Workshop", "Bengkel"), "factory" => W.T("Factory", "Pabrik"), "fleet" => W.T("Fleet", "Armada"), _ => W.T("Manager", "Manajer") };

    protected string Component(string id) => id switch
    {
        "ignition" => W.T("Ignition", "Pengapian"), "cooling" => W.T("Cooling", "Pendinginan"), "charging" => W.T("Charging system", "Sistem pengisian"), "intake" => W.T("Air intake", "Saluran masuk"),
        "catalyst" => W.T("Catalytic converter", "Katalis"), "wheel-speed-sensor" => W.T("Wheel speed sensor", "Sensor kecepatan roda"), "oil-filter" => W.T("Oil and filter", "Oli dan filter"),
        "brake-pads" => W.T("Brake pads", "Kampas rem"), _ => id,
    };

    protected string Service(string name) => name switch
    {
        "Engine oil and filter" => W.T(name, "Oli mesin dan filter"), "Brake inspection" => W.T(name, "Pemeriksaan rem"), "Tyre rotation" => W.T(name, "Rotasi ban"), "Coolant change" => W.T(name, "Ganti cairan pendingin"), _ => name,
    };

    public void Dispose() { Desk.Changed -= Refresh; Desk.People.Changed -= Refresh; GC.SuppressFinalize(this); }
}

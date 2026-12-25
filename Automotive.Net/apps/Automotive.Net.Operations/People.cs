using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using Automotive.Net.Core;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;

namespace Automotive.Net.Operations;

/// <summary>Somebody who may sign in.</summary>
/// <param name="Id">User name in lower case.</param>
/// <param name="Roles"><see cref="Manager"/>, or the areas this person may use.</param>
/// <param name="Stamp">Changes with the password; sessions with an older stamp end.</param>
public sealed record Account(string Id, string Name, string PasswordHash, IReadOnlyList<string> Roles, string Stamp) : IEntity
{
    public const string Manager = "manager";
    public bool IsManager => Roles.Contains(Manager);
    public bool Can(string area) => IsManager || Roles.Contains(area);
}

/// <summary>The accounts of this installation, kept in the operations database.</summary>
public sealed class People
{
    public const int MinPassword = 10;
    private const int MaxFailures = 5;
    private const string StampClaim = "stamp";
    private static readonly TimeSpan Pause = TimeSpan.FromMinutes(5);

    private readonly PasswordHasher<string> _hasher = new();
    private readonly IRepository<Account> _store;
    private readonly TimeProvider _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ConcurrentDictionary<string, Account> _accounts;
    private readonly ConcurrentDictionary<string, (int Failures, DateTimeOffset Until)> _failures = new();
    private readonly string _nobody;

    internal People(IRepository<Account> store, IEnumerable<Account> accounts, TimeProvider clock)
    {
        (_store, _clock) = (store, clock);
        _accounts = new(accounts.Select(a => KeyValuePair.Create(a.Id, a)));
        _nobody = _hasher.HashPassword("", Guid.NewGuid().ToString());
    }

    /// <summary>Raised when access of anybody changes, so that open pages can check again.</summary>
    public event Action? Changed;

    public bool Any => !_accounts.IsEmpty;
    public IReadOnlyList<Account> All => [.. _accounts.Values.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>The account behind a session, or null when the account was removed or its password changed.</summary>
    public Account? Find(ClaimsPrincipal user) =>
        user.Identity is { IsAuthenticated: true, Name: { } id } && _accounts.TryGetValue(id, out var a) && a.Stamp == user.FindFirstValue(StampClaim) ? a : null;

    public static ClaimsPrincipal Principal(Account account) =>
        new(new ClaimsIdentity([new(ClaimTypes.Name, account.Id), new(StampClaim, account.Stamp)], CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>Checks a password. After five wrong ones the account pauses for five minutes.</summary>
    public Account? Check(string? user, string? password)
    {
        string id = Key(user), given = password ?? "";
        // An unknown name takes as long as a wrong password, so the answer does not reveal which names exist.
        if (!_accounts.TryGetValue(id, out var account)) { _hasher.VerifyHashedPassword("", _nobody, given); return null; }
        var now = _clock.GetUtcNow();
        bool good = _hasher.VerifyHashedPassword(id, account.PasswordHash, given) != PasswordVerificationResult.Failed;
        bool paused = false;
        _failures.AddOrUpdate(id, _ => good ? default : (1, default), (_, f) =>
        {
            paused = f.Until > now;
            if (paused) return f;
            if (good) return default;
            return f.Failures + 1 >= MaxFailures ? (0, now + Pause) : (f.Failures + 1, default);
        });
        return good && !paused ? account : null;
    }

    public Task<Account> CreateFirstAsync(string user, string name, string password) => Change(() =>
        Any ? throw new InvalidOperationException("The first account already exists.") : Add(user, name, password, [Account.Manager]));

    public Task<Account> CreateAsync(string user, string name, string password, IReadOnlyList<string> roles) => Change(() => Add(user, name, password, roles));

    public Task<Account> SetPasswordAsync(string id, string password) => Change(() =>
    {
        CheckPassword(password);
        return Get(id) with { PasswordHash = _hasher.HashPassword(id, password), Stamp = NewStamp() };
    }, () => _failures.TryRemove(id, out _));

    public Task<Account> SetRolesAsync(string id, IReadOnlyList<string> roles) => Change(() =>
    {
        var account = Get(id);
        if (account.IsManager && !roles.Contains(Account.Manager)) KeepOneManager(id);
        return account with { Roles = CheckRoles(roles) };
    });

    public async Task RemoveAsync(string id)
    {
        await _gate.WaitAsync();
        try
        {
            if (Get(id).IsManager) KeepOneManager(id);
            await _store.DeleteAsync(id);
            _accounts.TryRemove(id, out _); _failures.TryRemove(id, out _);
        }
        finally { _gate.Release(); }
        Changed?.Invoke();
    }

    private Account Add(string user, string name, string password, IReadOnlyList<string> roles)
    {
        string id = Key(user);
        if (id.Length is < 2 or > 40 || id.Any(c => !char.IsLetterOrDigit(c) && c is not ('.' or '-' or '_' or '@'))) throw new ArgumentException("Use 2 to 40 letters, digits, dots or dashes for the user name.");
        if (_accounts.ContainsKey(id)) throw new InvalidOperationException("This user name is taken.");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Enter the name of the person.");
        CheckPassword(password);
        return new(id, name.Trim(), _hasher.HashPassword(id, password), CheckRoles(roles), NewStamp());
    }

    private static string Key(string? user) => (user ?? "").Trim().ToLowerInvariant();
    private static string NewStamp() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    private Account Get(string id) => _accounts.TryGetValue(id, out var a) ? a : throw new KeyNotFoundException("This account no longer exists.");

    private void KeepOneManager(string id)
    {
        if (!_accounts.Values.Any(a => a.IsManager && a.Id != id)) throw new InvalidOperationException("At least one manager must remain.");
    }

    private static void CheckPassword(string password)
    {
        if (password is not { Length: >= MinPassword and <= 200 }) throw new ArgumentException($"Use a password with at least {MinPassword} characters.");
    }

    private static IReadOnlyList<string> CheckRoles(IReadOnlyList<string> roles) =>
        roles.Count == 0 || roles.Any(r => r != Account.Manager && !Areas.Known.Contains(r)) ? throw new ArgumentException("Choose at least one area.") : [.. roles.Distinct()];

    private async Task<Account> Change(Func<Account> change, Action? then = null)
    {
        Account account;
        await _gate.WaitAsync();
        try
        {
            account = change();
            await _store.SaveAsync(account);
            _accounts[account.Id] = account;
        }
        finally { _gate.Release(); }
        then?.Invoke();
        Changed?.Invoke();
        return account;
    }
}

/// <summary>Who is working on this page. The name goes into the history of orders and units.</summary>
public sealed class Person(AuthenticationStateProvider session, People people)
{
    /// <summary>Null when nobody is signed in or access has ended since the page was opened.</summary>
    public async Task<Account?> CurrentAsync() => people.Find((await session.GetAuthenticationStateAsync()).User);
}

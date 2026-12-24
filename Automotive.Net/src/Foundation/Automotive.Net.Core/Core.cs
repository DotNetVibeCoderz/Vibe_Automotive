using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Automotive.Net.Core;

/// <summary>Product credits shown in applications and documentation.</summary>
public static class AutomotiveNet
{
    public const string Credits = "Created by Gravicode Studios, led by Kang Fadhil";
    public const string CreditsId = "Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil";
}

/// <summary>Text in the two documentation languages.</summary>
public readonly record struct LocalizedText(string En, string Id)
{
    public string Get(string language) => language == "id" ? Id : En;
    public override string ToString() => En;
}

/// <summary>An amount of money. Amounts in different currencies cannot be mixed.</summary>
public readonly record struct Money(decimal Amount, string Currency) : IComparable<Money>
{
    public static Money Idr(decimal amount) => new(amount, "IDR");
    public static Money Zero(string currency) => new(0, currency);
    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount, Same(a, b));
    public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount, Same(a, b));
    public static Money operator *(Money a, decimal k) => new(a.Amount * k, a.Currency);
    /// <summary>Rounds to the currency's usual precision (whole rupiah and yen, otherwise two decimals).</summary>
    public Money Rounded() => new(Math.Round(Amount, Currency is "IDR" or "JPY" ? 0 : 2, MidpointRounding.AwayFromZero), Currency);
    public int CompareTo(Money other) { Same(this, other); return Amount.CompareTo(other.Amount); }
    public override string ToString() => $"{Currency} {Amount.ToString(Currency is "IDR" or "JPY" ? "N0" : "N2", CultureInfo.InvariantCulture)}";
    private static string Same(Money a, Money b) => a.Currency == b.Currency ? a.Currency
        : throw new InvalidOperationException($"Cannot combine {a.Currency} with {b.Currency}.");
}

/// <summary>A validated 17-character vehicle identification number (ISO 3779).</summary>
[JsonConverter(typeof(VinJsonConverter))]
public readonly record struct Vin
{
    private const string YearCodes = "ABCDEFGHJKLMNPRSTVWXY123456789";
    private static ReadOnlySpan<int> Weights => [8, 7, 6, 5, 4, 3, 2, 10, 0, 9, 8, 7, 6, 5, 4, 3, 2];
    private readonly string? _value;

    private Vin(string value) => _value = value;

    public string Value => _value ?? "";

    /// <summary>World manufacturer identifier.</summary>
    public string Wmi => Value[..3];

    /// <summary>Whether position 9 matches the check digit. Mandatory in North America, often unused elsewhere.</summary>
    public bool HasValidCheckDigit => CheckDigit(Value) == Value[8];

    public string Region => Value[0] switch
    {
        >= 'A' and <= 'H' => "Africa",
        >= 'J' and <= 'R' => "Asia",
        >= 'S' and <= 'Z' => "Europe",
        >= '1' and <= '5' => "North America",
        '6' or '7' => "Oceania",
        _ => "South America",
    };

    /// <summary>Latest model year not after <paramref name="latest"/> that matches position 10 (the code repeats every 30 years).</summary>
    public int? ModelYear(int latest)
    {
        int index = YearCodes.IndexOf(Value[9]);
        if (index < 0) return null;
        int year = 1980 + index;
        while (year + 30 <= latest) year += 30;
        return year;
    }

    public static Vin Parse(string text) => TryParse(text, out var vin) ? vin : throw new FormatException($"'{text}' is not a valid VIN.");

    public static bool TryParse(string? text, out Vin vin)
    {
        vin = default;
        var t = text?.Trim().ToUpperInvariant();
        if (t is not { Length: 17 }) return false;
        foreach (var c in t)
            if (!char.IsAsciiLetterOrDigit(c) || c is 'I' or 'O' or 'Q') return false;
        vin = new Vin(t);
        return true;
    }

    /// <summary>Builds a VIN with a correct check digit from its three sections.</summary>
    /// <param name="descriptor">Positions 4–8 (5 characters).</param>
    /// <param name="serial">Positions 11–17 (plant and serial, 7 characters).</param>
    public static Vin Create(string wmi, string descriptor, int modelYear, string serial)
    {
        if (modelYear < 1980) throw new ArgumentOutOfRangeException(nameof(modelYear));
        var raw = $"{wmi}{descriptor}0{YearCodes[(modelYear - 1980) % 30]}{serial}".ToUpperInvariant();
        _ = Parse(raw);
        return new Vin(string.Concat(raw.AsSpan(0, 8), [CheckDigit(raw)], raw.AsSpan(9)));
    }

    private static char CheckDigit(string vin)
    {
        int sum = 0;
        for (int i = 0; i < 17; i++) sum += Transliterate(vin[i]) * Weights[i];
        int r = sum % 11;
        return r == 10 ? 'X' : (char)('0' + r);
    }

    private static int Transliterate(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'A' and <= 'H' => c - 'A' + 1,
        >= 'J' and <= 'N' => c - 'J' + 1,
        'P' => 7,
        'R' => 9,
        _ => c - 'S' + 2,
    };

    public override string ToString() => Value;
}

internal sealed class VinJsonConverter : JsonConverter<Vin>
{
    public override Vin Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetString() is { Length: > 0 } s ? Vin.Parse(s) : default;
    public override void Write(Utf8JsonWriter writer, Vin value, JsonSerializerOptions options) => writer.WriteStringValue(value.Value);
}

/// <summary>JSON settings shared by files, reports and persistence.</summary>
public static class AutomotiveJson
{
    public static JsonSerializerOptions Options { get; } = Create(indented: true);
    public static JsonSerializerOptions Compact { get; } = Create(indented: false);

    private static JsonSerializerOptions Create(bool indented) => new(JsonSerializerDefaults.Web)
    {
        WriteIndented = indented,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static T Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options)
        ?? throw new JsonException($"The document does not contain a {typeof(T).Name}.");
}

/// <summary>One broken rule.</summary>
public sealed record ValidationIssue(string Property, string Message, bool IsError = true);

/// <summary>Outcome of validating an object.</summary>
public sealed record ValidationResult(IReadOnlyList<ValidationIssue> Issues)
{
    public bool IsValid => !Issues.Any(i => i.IsError);
    public void ThrowIfInvalid()
    {
        if (!IsValid) throw new ArgumentException(string.Join(" ", Issues.Where(i => i.IsError).Select(i => $"{i.Property}: {i.Message}")));
    }
}

/// <summary>A small rule set for engineering and business validation.</summary>
public class Validator<T>
{
    private readonly List<Func<T, ValidationIssue?>> _rules = [];

    public Validator<T> Require(string property, Func<T, bool> isValid, string message)
    {
        _rules.Add(x => isValid(x) ? null : new(property, message));
        return this;
    }

    public Validator<T> Warn(string property, Func<T, bool> isExpected, string message)
    {
        _rules.Add(x => isExpected(x) ? null : new(property, message, IsError: false));
        return this;
    }

    public ValidationResult Validate(T value) => new(_rules.Select(r => r(value)).OfType<ValidationIssue>().ToArray());
}

/// <summary>Default rules for the four operation modes.</summary>
public sealed class DefaultSafetyPolicy : ISafetyPolicy
{
    public static DefaultSafetyPolicy Instance { get; } = new();

    public bool IsAllowed(OperationContext context, VehicleAction action, out string reason)
    {
        reason = "";
        if (action == VehicleAction.Read || context.Mode == OperationMode.Simulation) return true;
        if (context.Mode == OperationMode.ReadOnlyDiagnostics)
        {
            reason = "the session is read-only.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(context.AuthorizationId))
        {
            reason = "an authorization reference is required.";
            return false;
        }
        if (context.Mode == OperationMode.Production && action != VehicleAction.ClearCodes)
        {
            reason = "parameter writes and actuation need authorized engineering mode.";
            return false;
        }
        return true;
    }
}

/// <summary>Checks the policy and records the decision, whether it was allowed or not.</summary>
public static class SafetyPolicyExtensions
{
    public static void Demand(this ISafetyPolicy policy, OperationContext context, VehicleAction action, string subject, IAuditTrail? audit = null)
    {
        bool allowed = policy.IsAllowed(context, action, out var reason);
        audit?.Append(context, action.ToString(), subject, allowed);
        if (!allowed) throw new OperationNotPermittedException(action, context.Mode, reason);
    }
}

/// <summary>Thread-safe audit trail with a SHA-256 hash chain.</summary>
public sealed class AuditTrail : IAuditTrail
{
    private readonly Lock _gate = new();
    private readonly List<AuditEntry> _entries = [];

    public AuditTrail() { }

    /// <summary>Continues a stored trail. Call <see cref="Verify"/> to check it.</summary>
    public AuditTrail(IEnumerable<AuditEntry> entries) => _entries.AddRange(entries);

    public IReadOnlyList<AuditEntry> Entries { get { lock (_gate) return [.. _entries]; } }

    public AuditEntry Append(OperationContext context, string action, string subject, bool allowed)
    {
        lock (_gate)
        {
            var entry = new AuditEntry(_entries.Count + 1, DateTimeOffset.UtcNow, context.Actor, context.Mode, action, subject, allowed, "");
            entry = entry with { Hash = Hash(entry, _entries.Count == 0 ? "" : _entries[^1].Hash) };
            _entries.Add(entry);
            return entry;
        }
    }

    public bool Verify()
    {
        lock (_gate)
        {
            string previous = "";
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Sequence != i + 1 || Hash(_entries[i], previous) != _entries[i].Hash) return false;
                previous = _entries[i].Hash;
            }
            return true;
        }
    }

    private static string Hash(AuditEntry e, string previous) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        JsonSerializer.Serialize(new object[] { previous, e.Sequence, e.At.UtcTicks, e.Actor, (int)e.Mode, e.Action, e.Subject, e.Allowed }))));
}

/// <summary>Delivers events to subscribers in subscription order.</summary>
public sealed class InMemoryEventBus : IEventBus
{
    private readonly Lock _gate = new();
    private Subscription[] _subscriptions = [];

    public async ValueTask PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        foreach (var s in Volatile.Read(ref _subscriptions))
            await s.Handler(domainEvent, cancellationToken).ConfigureAwait(false);
    }

    public IDisposable Subscribe<T>(Func<T, CancellationToken, ValueTask> handler) where T : IDomainEvent
    {
        var subscription = new Subscription(this, (e, ct) => e is T typed ? handler(typed, ct) : default);
        lock (_gate) _subscriptions = [.. _subscriptions, subscription];
        return subscription;
    }

    private sealed class Subscription(InMemoryEventBus owner, Func<IDomainEvent, CancellationToken, ValueTask> handler) : IDisposable
    {
        public Func<IDomainEvent, CancellationToken, ValueTask> Handler { get; } = handler;
        public void Dispose()
        {
            lock (owner._gate) owner._subscriptions = [.. owner._subscriptions.Where(s => s != this)];
        }
    }
}

/// <summary>Repository for tests, demos and small tools.</summary>
public sealed class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly ConcurrentDictionary<string, T> _items = new();

    public ValueTask<T?> FindAsync(string id, CancellationToken cancellationToken = default) => new(_items.GetValueOrDefault(id));
    public ValueTask SaveAsync(T entity, CancellationToken cancellationToken = default) { _items[entity.Id] = entity; return default; }
    public ValueTask<bool> DeleteAsync(string id, CancellationToken cancellationToken = default) => new(_items.TryRemove(id, out _));

    public async IAsyncEnumerable<T> ListAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var item in _items.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return item.Value;
        }
        await Task.CompletedTask;
    }
}

/// <summary>A message waiting to leave an offline site.</summary>
public sealed record OutboxMessage(Guid Id, string Type, string Payload, DateTimeOffset CreatedAt, int Attempts = 0, DateTimeOffset? SentAt = null);

/// <summary>Stores outgoing messages and remembers processed incoming ones.</summary>
public interface IOutboxStore
{
    ValueTask AddAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    ValueTask<IReadOnlyList<OutboxMessage>> PendingAsync(int max, CancellationToken cancellationToken = default);
    ValueTask UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default);

    /// <summary>Registers an incoming message. Returns false when it was processed before.</summary>
    ValueTask<bool> TryAcceptAsync(Guid messageId, CancellationToken cancellationToken = default);
}

/// <summary>Volatile outbox for tests and demos.</summary>
public sealed class InMemoryOutboxStore : IOutboxStore
{
    private readonly ConcurrentDictionary<Guid, OutboxMessage> _messages = new();
    private readonly ConcurrentDictionary<Guid, byte> _accepted = new();

    public ValueTask AddAsync(OutboxMessage message, CancellationToken cancellationToken = default) { _messages.TryAdd(message.Id, message); return default; }
    public ValueTask UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default) { _messages[message.Id] = message; return default; }
    public ValueTask<bool> TryAcceptAsync(Guid messageId, CancellationToken cancellationToken = default) => new(_accepted.TryAdd(messageId, 0));
    public ValueTask<IReadOnlyList<OutboxMessage>> PendingAsync(int max, CancellationToken cancellationToken = default) =>
        new(_messages.Values.Where(m => m.SentAt is null).OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).Take(max).ToArray());
}

/// <summary>Queues domain events while offline and sends them, in order, when a connection is available.</summary>
public sealed class Outbox(IOutboxStore store)
{
    public ValueTask EnqueueAsync(IDomainEvent e, CancellationToken cancellationToken = default) =>
        store.AddAsync(new(e.EventId, e.GetType().Name, JsonSerializer.Serialize(e, e.GetType(), AutomotiveJson.Compact), e.OccurredAt), cancellationToken);

    /// <summary>Sends pending messages until one fails, so that order is preserved. Returns the number sent.</summary>
    /// <param name="send">Returns false (or throws <see cref="HttpRequestException"/>) when the receiver is unreachable.</param>
    public async Task<int> DispatchAsync(Func<OutboxMessage, CancellationToken, ValueTask<bool>> send, int batch = 100, CancellationToken cancellationToken = default)
    {
        int sent = 0;
        foreach (var message in await store.PendingAsync(batch, cancellationToken).ConfigureAwait(false))
        {
            bool ok;
            try { ok = await send(message, cancellationToken).ConfigureAwait(false); }
            catch (HttpRequestException) { ok = false; }
            await store.UpdateAsync(message with { Attempts = message.Attempts + 1, SentAt = ok ? DateTimeOffset.UtcNow : null }, cancellationToken).ConfigureAwait(false);
            if (!ok) break;
            sent++;
        }
        return sent;
    }
}

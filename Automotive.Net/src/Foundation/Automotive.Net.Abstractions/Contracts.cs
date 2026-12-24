namespace Automotive.Net;

/// <summary>Anything with a stable identifier that modules can refer to without referencing each other.</summary>
public interface IEntity
{
    string Id { get; }
}

/// <summary>A fact that happened in one domain and may interest another.</summary>
public interface IDomainEvent
{
    /// <summary>Unique per occurrence; consumers use it as an idempotency key.</summary>
    Guid EventId { get; }
    DateTimeOffset OccurredAt { get; }
}

/// <summary>Base record that fills in the event identity.</summary>
public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>In-process publish/subscribe between domain modules.</summary>
public interface IEventBus
{
    ValueTask PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);

    /// <summary>Subscribes to <typeparamref name="T"/> and every type derived from it. Dispose to unsubscribe.</summary>
    IDisposable Subscribe<T>(Func<T, CancellationToken, ValueTask> handler) where T : IDomainEvent;
}

/// <summary>Persistence contract used by application services.</summary>
public interface IRepository<T> where T : class, IEntity
{
    ValueTask<T?> FindAsync(string id, CancellationToken cancellationToken = default);
    ValueTask SaveAsync(T entity, CancellationToken cancellationToken = default);
    ValueTask<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
    IAsyncEnumerable<T> ListAsync(CancellationToken cancellationToken = default);
}

/// <summary>How the software is allowed to interact with a vehicle or machine.</summary>
public enum OperationMode
{
    /// <summary>No physical hardware is involved. Everything is allowed.</summary>
    Simulation,
    /// <summary>Real vehicle, reads only.</summary>
    ReadOnlyDiagnostics,
    /// <summary>Real vehicle or test bench with a named engineer and an authorization reference.</summary>
    AuthorizedEngineering,
    /// <summary>Customer vehicles and running production. No parameter writes and no actuation.</summary>
    Production,
}

/// <summary>What a caller wants to do to a vehicle.</summary>
public enum VehicleAction { Read, ClearCodes, WriteParameter, Actuate }

/// <summary>Who is acting, in which mode, and under which authorization.</summary>
/// <param name="AuthorizationId">Work order, test permit or similar reference. Required for any change to a real vehicle.</param>
public sealed record OperationContext(OperationMode Mode, string Actor, string? AuthorizationId = null)
{
    public static OperationContext Simulated(string actor = "simulator") => new(OperationMode.Simulation, actor);
}

/// <summary>Decides whether an action is allowed. Every code path that changes a vehicle must call it.</summary>
public interface ISafetyPolicy
{
    bool IsAllowed(OperationContext context, VehicleAction action, out string reason);
}

/// <summary>Raised when the safety policy denies an action.</summary>
public sealed class OperationNotPermittedException(VehicleAction action, OperationMode mode, string reason)
    : InvalidOperationException($"{action} is not permitted in {mode} mode: {reason}")
{
    public VehicleAction Action { get; } = action;
    public OperationMode Mode { get; } = mode;
}

/// <summary>One line of the audit trail. <see cref="Hash"/> covers the entry and its predecessor.</summary>
public sealed record AuditEntry(long Sequence, DateTimeOffset At, string Actor, OperationMode Mode, string Action, string Subject, bool Allowed, string Hash);

/// <summary>Append-only record of vehicle operations.</summary>
public interface IAuditTrail
{
    AuditEntry Append(OperationContext context, string action, string subject, bool allowed);
    IReadOnlyList<AuditEntry> Entries { get; }

    /// <summary>Recomputes the hash chain. False means an entry was altered or removed.</summary>
    bool Verify();
}

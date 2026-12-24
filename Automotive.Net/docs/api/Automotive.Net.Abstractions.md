# Automotive.Net.Abstractions

[All packages](README.md)

## AuditEntry

`record` in `Automotive.Net`

One line of the audit trail. `Hash` covers the entry and its predecessor.

| Member | Description |
|---|---|
| `new AuditEntry(long Sequence, DateTimeOffset At, string Actor, OperationMode Mode, string Action, string Subject, bool Allowed, string Hash)` | One line of the audit trail. `Hash` covers the entry and its predecessor. |
| `long Sequence` |  |
| `DateTimeOffset At` |  |
| `string Actor` |  |
| `OperationMode Mode` |  |
| `string Action` |  |
| `string Subject` |  |
| `bool Allowed` |  |
| `string Hash` |  |

## DomainEvent

`record` in `Automotive.Net`

Base record that fills in the event identity.

| Member | Description |
|---|---|
| `Guid EventId` |  |
| `DateTimeOffset OccurredAt` |  |

## IAuditTrail

`interface` in `Automotive.Net`

Append-only record of vehicle operations.

| Member | Description |
|---|---|
| `IReadOnlyList<AuditEntry> Entries` |  |
| `AuditEntry Append(OperationContext context, string action, string subject, bool allowed)` |  |
| `bool Verify()` | Recomputes the hash chain. False means an entry was altered or removed. |

## IDomainEvent

`interface` in `Automotive.Net`

A fact that happened in one domain and may interest another.

| Member | Description |
|---|---|
| `Guid EventId` | Unique per occurrence; consumers use it as an idempotency key. |
| `DateTimeOffset OccurredAt` |  |

## IEntity

`interface` in `Automotive.Net`

Anything with a stable identifier that modules can refer to without referencing each other.

| Member | Description |
|---|---|
| `string Id` |  |

## IEventBus

`interface` in `Automotive.Net`

In-process publish/subscribe between domain modules.

| Member | Description |
|---|---|
| `ValueTask PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)` |  |
| `IDisposable Subscribe<T>(Func<T, CancellationToken, ValueTask> handler)` | Subscribes to `T` and every type derived from it. Dispose to unsubscribe. |

## IRepository\<T>

`interface` in `Automotive.Net`

Persistence contract used by application services.

| Member | Description |
|---|---|
| `ValueTask<T> FindAsync(string id, CancellationToken cancellationToken = default)` |  |
| `ValueTask SaveAsync(T entity, CancellationToken cancellationToken = default)` |  |
| `ValueTask<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)` |  |
| `IAsyncEnumerable<T> ListAsync(CancellationToken cancellationToken = default)` |  |

## ISafetyPolicy

`interface` in `Automotive.Net`

Decides whether an action is allowed. Every code path that changes a vehicle must call it.

| Member | Description |
|---|---|
| `bool IsAllowed(OperationContext context, VehicleAction action, ref string reason)` |  |

## OperationContext

`record` in `Automotive.Net`

Who is acting, in which mode, and under which authorization.

| Member | Description |
|---|---|
| `new OperationContext(OperationMode Mode, string Actor, string AuthorizationId = default)` | Who is acting, in which mode, and under which authorization. |
| `OperationMode Mode` |  |
| `string Actor` |  |
| `string AuthorizationId` | Work order, test permit or similar reference. Required for any change to a real vehicle. |
| `OperationContext Simulated(string actor = "simulator")` |  |

## OperationMode

`enum` in `Automotive.Net`

How the software is allowed to interact with a vehicle or machine.

Values: `Simulation`, `ReadOnlyDiagnostics`, `AuthorizedEngineering`, `Production`

## OperationNotPermittedException

`class` in `Automotive.Net`

Raised when the safety policy denies an action.

| Member | Description |
|---|---|
| `new OperationNotPermittedException(VehicleAction action, OperationMode mode, string reason)` | Raised when the safety policy denies an action. |
| `VehicleAction Action` |  |
| `OperationMode Mode` |  |

## VehicleAction

`enum` in `Automotive.Net`

What a caller wants to do to a vehicle.

Values: `Read`, `ClearCodes`, `WriteParameter`, `Actuate`

# Automotive.Net.Core

[All packages](README.md)

## AuditTrail

`class` in `Automotive.Net.Core`

Thread-safe audit trail with a SHA-256 hash chain.

| Member | Description |
|---|---|
| `new AuditTrail(IEnumerable<AuditEntry> entries)` | Continues a stored trail. Call `Verify` to check it. |
| `IReadOnlyList<AuditEntry> Entries` |  |
| `AuditEntry Append(OperationContext context, string action, string subject, bool allowed)` |  |
| `bool Verify()` |  |

## AutomotiveJson

`static class` in `Automotive.Net.Core`

JSON settings shared by files, reports and persistence.

| Member | Description |
|---|---|
| `JsonSerializerOptions Options` |  |
| `JsonSerializerOptions Compact` |  |
| `string Serialize<T>(T value)` |  |
| `T Deserialize<T>(string json)` |  |

## AutomotiveNet

`static class` in `Automotive.Net.Core`

Product credits shown in applications and documentation.

| Member | Description |
|---|---|
| `string Credits` |  |
| `string CreditsId` |  |

## DefaultSafetyPolicy

`class` in `Automotive.Net.Core`

Default rules for the four operation modes.

| Member | Description |
|---|---|
| `DefaultSafetyPolicy Instance` |  |
| `bool IsAllowed(OperationContext context, VehicleAction action, ref string reason)` |  |

## DiagnosticSessionCompleted

`record` in `Automotive.Net.Core.Events`

| Member | Description |
|---|---|
| `new DiagnosticSessionCompleted(string SessionId, string VehicleId, double HealthScore, IReadOnlyList<string> TroubleCodes)` |  |
| `string SessionId` |  |
| `string VehicleId` |  |
| `double HealthScore` |  |
| `IReadOnlyList<string> TroubleCodes` |  |

## MaintenanceDue

`record` in `Automotive.Net.Core.Events`

| Member | Description |
|---|---|
| `new MaintenanceDue(string VehicleId, string Task, double DueAtKm, DateOnly? DueOn)` |  |
| `string VehicleId` |  |
| `string Task` |  |
| `double DueAtKm` |  |
| `DateOnly? DueOn` |  |

## PartConsumed

`record` in `Automotive.Net.Core.Events`

| Member | Description |
|---|---|
| `new PartConsumed(string PartNumber, int Quantity, string Reference)` |  |
| `string PartNumber` |  |
| `int Quantity` |  |
| `string Reference` |  |

## ProductionOrderCompleted

`record` in `Automotive.Net.Core.Events`

| Member | Description |
|---|---|
| `new ProductionOrderCompleted(string OrderId, string ProductId, int GoodQuantity, int ScrapQuantity)` |  |
| `string OrderId` |  |
| `string ProductId` |  |
| `int GoodQuantity` |  |
| `int ScrapQuantity` |  |

## SimulationCompleted

`record` in `Automotive.Net.Core.Events`

| Member | Description |
|---|---|
| `new SimulationCompleted(string RunId, string VehicleId, string Engine, bool Succeeded)` |  |
| `string RunId` |  |
| `string VehicleId` |  |
| `string Engine` |  |
| `bool Succeeded` |  |

## VehicleRegistered

`record` in `Automotive.Net.Core.Events`

| Member | Description |
|---|---|
| `new VehicleRegistered(string VehicleId, string Vin)` |  |
| `string VehicleId` |  |
| `string Vin` |  |

## WorkOrderCompleted

`record` in `Automotive.Net.Core.Events`

| Member | Description |
|---|---|
| `new WorkOrderCompleted(string WorkOrderId, string VehicleId, Money Total)` |  |
| `string WorkOrderId` |  |
| `string VehicleId` |  |
| `Money Total` |  |

## IOutboxStore

`interface` in `Automotive.Net.Core`

Stores outgoing messages and remembers processed incoming ones.

| Member | Description |
|---|---|
| `ValueTask AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<OutboxMessage>> PendingAsync(int max, CancellationToken cancellationToken = default)` |  |
| `ValueTask UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default)` |  |
| `ValueTask<bool> TryAcceptAsync(Guid messageId, CancellationToken cancellationToken = default)` | Registers an incoming message. Returns false when it was processed before. |

## InMemoryEventBus

`class` in `Automotive.Net.Core`

Delivers events to subscribers in subscription order.

| Member | Description |
|---|---|
| `ValueTask PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)` |  |
| `IDisposable Subscribe<T>(Func<T, CancellationToken, ValueTask> handler)` |  |

## InMemoryOutboxStore

`class` in `Automotive.Net.Core`

Volatile outbox for tests and demos.

| Member | Description |
|---|---|
| `ValueTask AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)` |  |
| `ValueTask UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default)` |  |
| `ValueTask<bool> TryAcceptAsync(Guid messageId, CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<OutboxMessage>> PendingAsync(int max, CancellationToken cancellationToken = default)` |  |

## InMemoryRepository\<T>

`class` in `Automotive.Net.Core`

Repository for tests, demos and small tools.

| Member | Description |
|---|---|
| `ValueTask<T> FindAsync(string id, CancellationToken cancellationToken = default)` |  |
| `ValueTask SaveAsync(T entity, CancellationToken cancellationToken = default)` |  |
| `ValueTask<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)` |  |
| `IAsyncEnumerable<T> ListAsync(CancellationToken cancellationToken = default)` |  |

## LocalizedText

`struct` in `Automotive.Net.Core`

Text in the two documentation languages.

| Member | Description |
|---|---|
| `new LocalizedText(string En, string Id)` | Text in the two documentation languages. |
| `string En` |  |
| `string Id` |  |
| `string Get(string language)` |  |

## Money

`struct` in `Automotive.Net.Core`

An amount of money. Amounts in different currencies cannot be mixed.

| Member | Description |
|---|---|
| `new Money(decimal Amount, string Currency)` | An amount of money. Amounts in different currencies cannot be mixed. |
| `decimal Amount` |  |
| `string Currency` |  |
| `Money Idr(decimal amount)` |  |
| `Money Zero(string currency)` |  |
| `Money Rounded()` | Rounds to the currency's usual precision (whole rupiah and yen, otherwise two decimals). |
| `int CompareTo(Money other)` |  |

## Outbox

`class` in `Automotive.Net.Core`

Queues domain events while offline and sends them, in order, when a connection is available.

| Member | Description |
|---|---|
| `new Outbox(IOutboxStore store)` | Queues domain events while offline and sends them, in order, when a connection is available. |
| `ValueTask EnqueueAsync(IDomainEvent e, CancellationToken cancellationToken = default)` |  |
| `Task<int> DispatchAsync(Func<OutboxMessage, CancellationToken, ValueTask<bool>> send, int batch = 100, CancellationToken cancellationToken = default)` | Sends pending messages until one fails, so that order is preserved. Returns the number sent. |

## OutboxMessage

`record` in `Automotive.Net.Core`

A message waiting to leave an offline site.

| Member | Description |
|---|---|
| `new OutboxMessage(Guid Id, string Type, string Payload, DateTimeOffset CreatedAt, int Attempts = 0, DateTimeOffset? SentAt = default)` | A message waiting to leave an offline site. |
| `Guid Id` |  |
| `string Type` |  |
| `string Payload` |  |
| `DateTimeOffset CreatedAt` |  |
| `int Attempts` |  |
| `DateTimeOffset? SentAt` |  |

## SafetyPolicyExtensions

`static class` in `Automotive.Net.Core`

Checks the policy and records the decision, whether it was allowed or not.

| Member | Description |
|---|---|
| `void Demand(ISafetyPolicy policy, OperationContext context, VehicleAction action, string subject, IAuditTrail audit = default)` |  |

## ValidationIssue

`record` in `Automotive.Net.Core`

One broken rule.

| Member | Description |
|---|---|
| `new ValidationIssue(string Property, string Message, bool IsError = true)` | One broken rule. |
| `string Property` |  |
| `string Message` |  |
| `bool IsError` |  |

## ValidationResult

`record` in `Automotive.Net.Core`

Outcome of validating an object.

| Member | Description |
|---|---|
| `new ValidationResult(IReadOnlyList<ValidationIssue> Issues)` | Outcome of validating an object. |
| `IReadOnlyList<ValidationIssue> Issues` |  |
| `bool IsValid` |  |
| `void ThrowIfInvalid()` |  |

## Validator\<T>

`class` in `Automotive.Net.Core`

A small rule set for engineering and business validation.

| Member | Description |
|---|---|
| `Validator<T> Require(string property, Func<T, bool> isValid, string message)` |  |
| `Validator<T> Warn(string property, Func<T, bool> isExpected, string message)` |  |
| `ValidationResult Validate(T value)` |  |

## Vin

`struct` in `Automotive.Net.Core`

A validated 17-character vehicle identification number (ISO 3779).

| Member | Description |
|---|---|
| `string Value` |  |
| `string Wmi` | World manufacturer identifier. |
| `bool HasValidCheckDigit` | Whether position 9 matches the check digit. Mandatory in North America, often unused elsewhere. |
| `string Region` |  |
| `int? ModelYear(int latest)` | Latest model year not after `latest` that matches position 10 (the code repeats every 30 years). |
| `Vin Parse(string text)` |  |
| `bool TryParse(string text, ref Vin vin)` |  |
| `Vin Create(string wmi, string descriptor, int modelYear, string serial)` | Builds a VIN with a correct check digit from its three sections. |

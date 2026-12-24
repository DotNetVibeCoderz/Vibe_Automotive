namespace Automotive.Net.Core.Events;

// Integration events carry identifiers and plain values only, so any module can consume them without
// referencing the module that raised them.

public sealed record VehicleRegistered(string VehicleId, string Vin) : DomainEvent;

public sealed record SimulationCompleted(string RunId, string VehicleId, string Engine, bool Succeeded) : DomainEvent;

public sealed record DiagnosticSessionCompleted(string SessionId, string VehicleId, double HealthScore, IReadOnlyList<string> TroubleCodes) : DomainEvent;

public sealed record PartConsumed(string PartNumber, int Quantity, string Reference) : DomainEvent;

public sealed record WorkOrderCompleted(string WorkOrderId, string VehicleId, Money Total) : DomainEvent;

public sealed record ProductionOrderCompleted(string OrderId, string ProductId, int GoodQuantity, int ScrapQuantity) : DomainEvent;

public sealed record MaintenanceDue(string VehicleId, string Task, double DueAtKm, DateOnly? DueOn) : DomainEvent;

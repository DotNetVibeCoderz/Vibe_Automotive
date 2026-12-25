using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Diagnostics;
using Automotive.Net.Ecu;
using Automotive.Net.Parts;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;
using Automotive.Net.Workshop;

namespace Automotive.Net.Tests;

public class EndToEndTests
{
    /// <summary>The vertical slice of the design: definition, simulation, virtual ECU, diagnostics, work order and service report.</summary>
    [Fact]
    public async Task From_vehicle_definition_to_service_report()
    {
        var events = new InMemoryEventBus(); var seen = new List<string>();
        events.Subscribe<SimulationCompleted>((_, _) => { seen.Add("simulated"); return ValueTask.CompletedTask; });
        events.Subscribe<DiagnosticSessionCompleted>((_, _) => { seen.Add("scanned"); return ValueTask.CompletedTask; });
        events.Subscribe<PartConsumed>((_, _) => { seen.Add("part"); return ValueTask.CompletedTask; });
        events.Subscribe<WorkOrderCompleted>((_, _) => { seen.Add("completed"); return ValueTask.CompletedTask; });

        var definition = VehicleCatalog.Sedan;
        var run = await new SimulationRunner(events: events).RunAsync(VehicleScenario.FollowCycle(definition, DriveCycles.Urban));
        var vehicle = new VehicleInstance { Id = "V-1", DefinitionId = definition.Id, Vin = Vin.Create("MHK", "GR15S", 2026, "J000123"), BuiltOn = new(2026, 1, 1) }
            .WithOdometer(24_000 + run[SimulationAnalyzer.DistanceKm]!.Value);

        var ecu = new VirtualVehicle(vehicle.Vin).Inject(VirtualFault.CylinderOneMisfire);
        await using var link = new SimulatedDiagnosticLink(ecu);
        var diagnostics = new DiagnosticService(events: events);
        var before = await diagnostics.ScanAsync(link, OperationContext.Simulated("tech"), vehicle.Id, vehicle.OdometerKm);
        Assert.Equal(vehicle.Vin.Value, before.Vin);

        var stock = new PartsInventory(events);
        stock.Receive("GRV-IGN-1510", "A1", 1);
        var workshop = new WorkshopService(SamplePartsCatalog.Create(), stock, new InMemoryRepository<WorkOrder>(), new InMemoryRepository<ServiceRecord>(), events: events);
        var order = await workshop.OpenAsync(vehicle, definition, "C-1", before.Recommendations.Select(r => new WorkRequest(r.ComponentId, r.Action.En, r.Codes)), before.Id);
        Assert.Contains(order.Parts, p => p.PartNumber == "GRV-IGN-1510" && p.Reserved);
        await Assert.ThrowsAsync<InvalidOperationException>(() => workshop.MoveAsync(order.Id, WorkOrderStatus.Completed, "tech"));
        foreach (var s in new[] { WorkOrderStatus.AwaitingApproval, WorkOrderStatus.Approved, WorkOrderStatus.InProgress, WorkOrderStatus.QualityCheck, WorkOrderStatus.Completed })
            order = await workshop.MoveAsync(order.Id, s, "tech");
        await diagnostics.ClearCodesAsync(link, OperationContext.Simulated("tech"), vehicle.Id);
        var after = await diagnostics.ScanAsync(link, OperationContext.Simulated("tech"), vehicle.Id, vehicle.OdometerKm);

        Assert.True(SessionComparison.Compare(before, after).HealthChange > 0);
        Assert.Equal(0, stock.OnHand("GRV-IGN-1510"));
        Assert.Equal(order.Subtotal + order.Tax, order.Total);
        Assert.Single(await workshop.HistoryAsync(vehicle.Id));
        string report = ServiceReport.ToMarkdown(order, vehicle, definition, "id");
        Assert.Contains(vehicle.Vin.Value, report); Assert.DoesNotContain(order.Status.ToString(), report);
        Assert.Equal(["simulated", "scanned", "part", "completed", "scanned"], seen);
    }
}

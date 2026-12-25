using Automotive.Net.Operations;
using Automotive.Net.Workshop;

namespace Automotive.Net.Adapters.Tests;

public class OperationsTests
{
    private static string Database() => Path.Combine(Directory.CreateTempSubdirectory("automotive").FullName, "operations.db");

    private static async Task<WorkOrder> MoveAsync(OperationsDesk desk, WorkOrder order, params WorkOrderStatus[] path)
    {
        foreach (var s in path) order = await desk.MoveOrderAsync(order.Id, s, "Sari");
        return order;
    }

    [Fact]
    public async Task Fleet_service_goes_through_the_workshop_and_restarts_its_interval()
    {
        using var desk = await OperationsDesk.OpenAsync(Database(), sampleData: true);
        var before = (await desk.FleetAsync()).First(r => r.Vehicle.Id == "V-1").Plan.First(f => f.Task == "Engine oil and filter");
        await desk.UpdateOdometerAsync("V-1", 45_000);
        var order = await desk.BookServiceAsync("V-1", "Engine oil and filter");
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.BookServiceAsync("V-1", "Engine oil and filter"));
        await MoveAsync(desk, order, WorkOrderStatus.AwaitingApproval, WorkOrderStatus.Approved, WorkOrderStatus.InProgress, WorkOrderStatus.QualityCheck, WorkOrderStatus.Completed);
        var row = (await desk.FleetAsync()).First(r => r.Vehicle.Id == "V-1");
        Assert.Equal(55_000, row.Plan.First(f => f.Task == "Engine oil and filter").DueAtKm);
        Assert.NotEqual(55_000, before.DueAtKm);
        Assert.Single(row.History);
        Assert.False(await desk.IsBookedAsync("V-1", "Engine oil and filter"));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => desk.UpdateOdometerAsync("V-1", 10));
    }

    [Fact]
    public async Task Stock_reservations_and_factory_state_survive_a_restart()
    {
        string file = Database(); const string coil = "GRV-IGN-1510";
        using (var desk = await OperationsDesk.OpenAsync(file, sampleData: true))
        {
            var used = await desk.OpenOrderAsync("V-1", "ignition", "Shakes");
            await MoveAsync(desk, used, WorkOrderStatus.AwaitingApproval, WorkOrderStatus.Approved, WorkOrderStatus.InProgress);
            await desk.OpenOrderAsync("V-2", "ignition", "Shakes");
            Assert.Equal(1, desk.Available(coil));

            await desk.ReleaseProductionAsync(2);
            string a = await desk.StartUnitAsync("PO-0001", "LOT-A"), b = await desk.StartUnitAsync("PO-0001", "LOT-B");
            foreach (int step in new[] { 10, 20, 30, 40 }) await desk.CompleteStepAsync(a, step, true, false, "Budi");
            await desk.CompleteStepAsync(b, 10, false, false, "Budi");
            // A refused change must not enter the log, or the next start would fail.
            await Assert.ThrowsAsync<InvalidOperationException>(() => desk.CompleteStepAsync(b, 30, true, false, "Budi"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => desk.StartUnitAsync("PO-0001", "LOT-C"));
        }
        using (var desk = await OperationsDesk.OpenAsync(file, sampleData: true))
        {
            Assert.Equal(1, desk.Available(coil));
            Assert.Equal(4, (await desk.VehiclesAsync()).Count);
            Assert.Equal(1, Assert.Single(desk.ProductionOrders).Good);
            var waiting = Assert.Single(desk.UnitsAt(10));
            Assert.Equal("Budi", Assert.Single(waiting.Steps).Operator);
            Assert.Equal(waiting.Serial, Assert.Single(desk.WhereUsed("LOT-B")).Serial);
            foreach (int step in new[] { 10, 20, 30, 40 }) await desk.CompleteStepAsync(waiting.Serial, step, true, false, "Budi");
            Assert.Equal(0.5, desk.FirstPassYield);
        }
    }

    [Fact]
    public async Task Work_waits_for_a_missing_part()
    {
        using var desk = await OperationsDesk.OpenAsync(Database(), sampleData: true);
        var order = await MoveAsync(desk, await desk.OpenOrderAsync("V-1", "catalyst", "Rattle"), WorkOrderStatus.AwaitingApproval, WorkOrderStatus.Approved);
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.MoveOrderAsync(order.Id, WorkOrderStatus.InProgress, "Sari"));
        await desk.ReceivePartAsync("GRV-CAT-1500", 1);
        Assert.Equal(WorkOrderStatus.InProgress, (await desk.MoveOrderAsync(order.Id, WorkOrderStatus.InProgress, "Sari")).Status);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task Accounts_survive_a_restart_and_end_old_sessions()
    {
        string file = Database(); const string first = "correct horse", second = "battery staple";
        System.Security.Claims.ClaimsPrincipal session;
        using (var desk = await OperationsDesk.OpenAsync(file, sampleData: false))
        {
            Assert.False(desk.People.Any);
            var boss = await desk.People.CreateFirstAsync("Sari", "Sari Dewi", first);
            await Assert.ThrowsAsync<InvalidOperationException>(() => desk.People.CreateFirstAsync("eve", "Eve", first));
            Assert.True(boss.Can("factory")); Assert.DoesNotContain(first, boss.PasswordHash);
            await desk.People.CreateAsync("budi", "Budi", first, ["factory"]);
            session = People.Principal(boss);
        }
        using (var desk = await OperationsDesk.OpenAsync(file, sampleData: false))
        {
            var people = desk.People;
            Assert.Equal("Sari Dewi", people.Check(" SARI ", first)?.Name);
            Assert.Null(people.Check("sari", second)); Assert.Null(people.Check("nobody", first)); Assert.Null(people.Check(null, null));
            var budi = people.Check("budi", first)!;
            Assert.True(budi.Can("factory")); Assert.False(budi.Can("workshop")); Assert.False(budi.Can(Account.Manager));
            Assert.NotNull(people.Find(session));
            await people.SetPasswordAsync("sari", second);
            Assert.Null(people.Find(session)); Assert.NotNull(people.Check("sari", second));
            Assert.Null(people.Find(new(new System.Security.Claims.ClaimsIdentity())));

            await Assert.ThrowsAsync<InvalidOperationException>(() => people.RemoveAsync("sari"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => people.SetRolesAsync("sari", ["fleet"]));
            await Assert.ThrowsAsync<ArgumentException>(() => people.SetRolesAsync("budi", ["admin"]));
            await Assert.ThrowsAsync<ArgumentException>(() => people.CreateAsync("tono", "Tono", "short", ["fleet"]));
            await Assert.ThrowsAsync<InvalidOperationException>(() => people.CreateAsync("BUDI", "Other", first, ["fleet"]));
            await people.RemoveAsync("budi");
            Assert.Null(people.Find(People.Principal(budi)));
        }
    }

    [Fact]
    public async Task Wrong_passwords_pause_the_account()
    {
        var clock = new Clock();
        using var desk = await OperationsDesk.OpenAsync(Database(), sampleData: false, clock);
        await desk.People.CreateFirstAsync("sari", "Sari", "correct horse");
        for (int i = 0; i < 4; i++) Assert.Null(desk.People.Check("sari", "wrong"));
        Assert.NotNull(desk.People.Check("sari", "correct horse")); // a good password starts the count again
        for (int i = 0; i < 5; i++) Assert.Null(desk.People.Check("sari", "wrong"));
        Assert.Null(desk.People.Check("sari", "correct horse"));
        clock.Now += TimeSpan.FromMinutes(6);
        Assert.NotNull(desk.People.Check("sari", "correct horse"));
    }

    [Fact]
    public void Areas_select_the_applications()
    {
        Assert.Equal(["factory"], new Areas("factory").Enabled);
        Assert.Equal(3, new Areas("").Enabled.Count);
        Assert.Throws<InvalidOperationException>(() => new Areas("factroy"));
    }
}

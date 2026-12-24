using Automotive.Net.Components;
using Automotive.Net.Core;
using Automotive.Net.Core.Events;
using Automotive.Net.Native;
using Automotive.Net.Signals;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Tests;

public class FoundationTests
{
    [Fact]
    public void Units_convert_and_round_trip_as_text()
    {
        Assert.Equal(27.7778, Speed.FromKilometersPerHour(100).MetersPerSecond, 3);
        Assert.Equal(62.137, Speed.FromKilometersPerHour(100).MilesPerHour, 2);
        Assert.Equal(300, Temperature.FromCelsius(26.85).Kelvins, 6);
        Assert.Equal(Speed.Parse("100 km/h"), Speed.FromKilometersPerHour(100));
        Assert.Equal(Speed.FromKilometersPerHour(88), AutomotiveJson.Deserialize<Speed>(AutomotiveJson.Serialize(Speed.FromKilometersPerHour(88))));
        Assert.False(Speed.TryParse("100 kg", out _));
    }

    [Fact]
    public void Vin_check_digit_matches_published_example()
    {
        Assert.True(Vin.Parse("1M8GDM9AXKP042788").HasValidCheckDigit);
        Assert.False(Vin.Parse("1M8GDM9A1KP042788").HasValidCheckDigit);
        Assert.False(Vin.TryParse("1M8GDM9AXKP04278O", out _)); // letter O is not allowed
        var created = Vin.Create("MHK", "GR15S", 2026, "J000123");
        Assert.True(created.HasValidCheckDigit);
        Assert.Equal(2026, created.ModelYear(2027));
    }

    [Theory]
    [InlineData(OperationMode.Simulation, null, VehicleAction.Actuate, true)]
    [InlineData(OperationMode.ReadOnlyDiagnostics, "WO-1", VehicleAction.Read, true)]
    [InlineData(OperationMode.ReadOnlyDiagnostics, "WO-1", VehicleAction.ClearCodes, false)]
    [InlineData(OperationMode.AuthorizedEngineering, null, VehicleAction.WriteParameter, false)]
    [InlineData(OperationMode.AuthorizedEngineering, "T-7", VehicleAction.WriteParameter, true)]
    [InlineData(OperationMode.Production, "WO-1", VehicleAction.WriteParameter, false)]
    [InlineData(OperationMode.Production, "WO-1", VehicleAction.Actuate, false)]
    public void Safety_policy_separates_the_modes(OperationMode mode, string? authorization, VehicleAction action, bool allowed) =>
        Assert.Equal(allowed, DefaultSafetyPolicy.Instance.IsAllowed(new(mode, "tester", authorization), action, out _));

    [Fact]
    public void Audit_trail_detects_tampering()
    {
        var trail = new AuditTrail();
        for (int i = 0; i < 3; i++) trail.Append(OperationContext.Simulated(), "read", $"v{i}", true);
        Assert.True(new AuditTrail(trail.Entries).Verify());
        var changed = trail.Entries.Select(e => e.Sequence == trail.Entries[1].Sequence ? e with { Allowed = false } : e);
        bool valid; try { valid = new AuditTrail(changed).Verify(); } catch (Exception) { valid = false; }
        Assert.False(valid);
    }

    [Fact]
    public async Task Outbox_retries_until_the_receiver_accepts()
    {
        var outbox = new Outbox(new InMemoryOutboxStore());
        await outbox.EnqueueAsync(new VehicleRegistered("v1", "VIN"));
        Assert.Equal(0, await outbox.DispatchAsync((_, _) => ValueTask.FromResult(false)));
        Assert.Equal(1, await outbox.DispatchAsync((_, _) => ValueTask.FromResult(true)));
        Assert.Equal(0, await outbox.DispatchAsync((_, _) => ValueTask.FromResult(true)));
    }

    [Fact]
    public void Time_series_interpolates_integrates_and_round_trips_csv()
    {
        var set = new MeasurementSet();
        var s = set.Add(new SignalDefinition("v", "m/s"));
        for (int i = 0; i <= 100; i++) s.Append(i * 0.1, i * 0.1 * 2);
        Assert.Equal(5, s.At(2.5), 9);
        Assert.Equal(100, s.Integrate(), 6);
        Assert.Equal(2, s.Derivative("a", "m/s2").At(5), 6);
        Assert.Throws<ArgumentException>(() => s.Append(1, 1));
        var text = new StringWriter(); set.WriteCsv(text);
        Assert.Equal(5, MeasurementSet.ReadCsv(new StringReader(text.ToString()))["v"].At(2.5), 6);
    }

    [Fact]
    public void Catalog_vehicles_are_valid_and_survive_json()
    {
        foreach (var v in VehicleCatalog.All)
        {
            Assert.True(VehicleDefinitionValidator.Instance.Validate(v).IsValid, v.Id);
            string json = AutomotiveJson.Serialize(v);
            Assert.Equal(json, AutomotiveJson.Serialize(AutomotiveJson.Deserialize<VehicleDefinition>(json)));
        }
        Assert.False(VehicleDefinitionValidator.Instance.Validate(VehicleCatalog.Sedan with { Engine = null }).IsValid);
    }

    [Fact]
    public void Bom_explodes_quantities_and_rejects_cycles()
    {
        AutomotiveComponent c(string id, double kg) => new() { Id = id, Name = id, Kind = ComponentKind.Other, Mass = Mass.FromKilograms(kg), UnitCost = Money.Idr(1000) };
        var bom = new BillOfMaterials().Add(c("car", 0)).Add(c("axle", 0)).Add(c("wheel", 9)).Add(c("bolt", 0.1));
        bom.Link("car", "axle", 2).Link("axle", "wheel", 2).Link("axle", "bolt", 10);
        Assert.Equal(20, bom.Explode("car").Single(r => r.Component.Id == "bolt").Quantity);
        Assert.Equal(38, bom.MassOf("car").Kilograms, 6);
        Assert.Throws<InvalidOperationException>(() => bom.Link("bolt", "car"));
    }

    [Fact]
    public void Native_and_managed_kernels_agree()
    {
        if (Environment.GetEnvironmentVariable("AUTOMOTIVE_NATIVE") == "required") Assert.True(NativeKernels.IsNativeAvailable, "The Rust library should load.");
        var random = new Random(3);
        var x = Enumerable.Range(0, 5000).Select(i => (double)i).ToArray();
        var y = x.Select(i => Math.Sin(i / 40) * 50 + random.NextDouble() * 20).ToArray();
        Assert.Equal(NativeKernels.RainflowManaged(y), NativeKernels.Rainflow(y));
        var managed = new int[200]; NativeKernels.DownsampleManaged(x, y, managed);
        Assert.Equal(managed, NativeKernels.Downsample(x, y, 200));

        var bytes = new byte[8 * 256]; random.NextBytes(bytes);
        foreach (var (start, length, big, signed) in new[] { (0, 16, false, false), (28, 12, false, true), (7, 16, true, false), (23, 16, true, true), (0, 64, false, false) })
        {
            var a = new double[256]; var b = new double[256];
            NativeKernels.DecodeCan(bytes, a, start, length, big, signed, 0.5, -3);
            NativeKernels.DecodeCanManaged(bytes, b, start, length, big, signed, 0.5, -3);
            Assert.Equal(b, a);
        }
    }
}

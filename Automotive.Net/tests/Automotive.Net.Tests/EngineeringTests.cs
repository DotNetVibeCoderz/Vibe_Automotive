using System.Numerics;
using Automotive.Net.Components;
using Automotive.Net.Design;
using Automotive.Net.EV;
using Automotive.Net.Engine;
using Automotive.Net.Mechanics;
using Automotive.Net.Powertrain;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Tests;

public class EngineeringTests
{
    [Fact]
    public void Von_mises_and_principal_stresses_match_hand_calculation()
    {
        Assert.Equal(100, new StressState(100, 0, 0, 0, 0, 0).VonMises, 9);
        Assert.Equal(Math.Sqrt(3) * 50, new StressState(0, 0, 0, 50, 0, 0).VonMises, 9);
        var (s1, s2, s3) = new StressState(80, 20, 0, 40, 0, 0).Principal();
        Assert.Equal(100, s1, 6); Assert.Equal(0, s2, 6); Assert.Equal(0, s3, 6);
    }

    [Fact]
    public void Cantilever_deflection_is_PL3_over_3EI()
    {
        var section = BeamSection.Rectangle(0.05, 0.1);
        var r = BeamCalculator.PointLoad(BeamSupport.Cantilever, section, MaterialCatalog.MildSteel, Length.FromMeters(2), Force.FromNewtons(1000));
        double i = 0.05 * 0.001 / 12, e = MaterialCatalog.MildSteel.YoungModulus.Pascals;
        Assert.Equal(1000 * 8 / (3 * e * i) * 1000, r.DeflectionMm, 6);
        Assert.Equal(2000 * 0.05 / i / 1e6, r.StressMpa, 6);
    }

    [Fact]
    public void Fatigue_damage_grows_with_stress_amplitude()
    {
        double[] wave(double a) => [.. Enumerable.Range(0, 200).Select(i => a * (i % 2 == 0 ? 1 : -1))];
        var low = FatigueAnalysis.StressLife(wave(220), MaterialCatalog.HighStrengthSteel); var high = FatigueAnalysis.StressLife(wave(320), MaterialCatalog.HighStrengthSteel);
        Assert.InRange(low.CycleCount, 95, 105);
        Assert.True(high.Damage > low.Damage * 3);
    }

    [Fact]
    public void Quarter_car_has_typical_frequencies_and_rides_worse_on_bad_roads()
    {
        var (body, hop) = QuarterCar.Passenger.NaturalFrequencies();
        Assert.InRange(body, 0.9, 1.7); Assert.InRange(hop, 9, 14);
        Assert.Equal(1, QuarterCar.Passenger.Transmissibility(0.01), 2);
        var good = RideSimulator.Run(QuarterCar.Passenger, RoadClass.A, Speed.FromKilometersPerHour(80));
        var bad = RideSimulator.Run(QuarterCar.Passenger, RoadClass.D, Speed.FromKilometersPerHour(80));
        Assert.InRange(good.ComfortRms, 0.1, 0.8);
        Assert.InRange(bad.ComfortRms / good.ComfortRms, 6, 10); // three classes, each doubles the amplitude
    }

    [Fact]
    public void Engine_map_is_plausible()
    {
        var engine = new EnginePerformance(VehicleCatalog.Sedan.Engine!);
        Assert.InRange(engine.Spec.Displacement().Liters, 1.45, 1.55);
        var (rpm, torque) = engine.BestOperatingPoint(25_000);
        Assert.InRange(engine.BrakeEfficiency(rpm, torque), 0.30, 0.42);
        Assert.InRange(engine.Bsfc(rpm, torque), 200, 290);
        Assert.True(engine.Bsfc(2500, 15) > engine.Bsfc(2500, 100));
        Assert.Equal(25_000, rpm * Math.PI / 30 * torque, 0);
    }

    [Fact]
    public void Otto_efficiency_matches_the_closed_form_and_real_cycle_is_lower()
    {
        var spec = VehicleCatalog.Sedan.Engine!;
        var otto = IdealCycles.Otto(spec);
        Assert.Equal(1 - Math.Pow(spec.CompressionRatio, -0.4), otto.Efficiency, 2);
        var real = CombustionSimulator.Run(spec, new CombustionSettings());
        Assert.InRange(real.PeakPressureBar, 30, 110);
        Assert.InRange(real.PeakPressureAngle, 5, 30);
        Assert.InRange(real.IndicatedEfficiency, 0.28, otto.Efficiency);
    }

    [Fact]
    public void Sedan_top_speed_and_gearing_are_plausible()
    {
        var g = new GearingAnalysis(VehicleCatalog.Sedan);
        Assert.InRange(g.TopSpeed().Speed.KilometersPerHour, 165, 210);
        var gears = g.Gears();
        Assert.True(gears.Zip(gears.Skip(1)).All(p => p.First.SpeedAtRedlineKph < p.Second.SpeedAtRedlineKph));
    }

    [Fact]
    public void Battery_conserves_charge_and_heats_up()
    {
        var spec = VehicleCatalog.ElectricHatch.Battery!;
        var pack = new BatteryPack(spec, 0.8);
        double current = spec.CapacityAh(); // 1C
        for (int i = 0; i < 1800; i++) pack.StepCurrent(current, 1);
        Assert.Equal(0.3, pack.State.Soc, 2);
        Assert.InRange(pack.State.TemperatureC, 25.5, 45);
        Assert.True(pack.State.Voltage < spec.OpenCircuitVoltageAt(pack.State.Soc));
    }

    [Fact]
    public void Soc_estimator_recovers_from_a_wrong_start()
    {
        var spec = VehicleCatalog.ElectricHatch.Battery!;
        var pack = new BatteryPack(spec, 0.75); var filter = new SocEstimator(spec, 0.45); var random = new Random(1);
        for (int i = 0; i < 3000; i++)
        {
            double current = 60 + 50 * Math.Sin(i / 30.0);
            pack.StepCurrent(current, 1);
            filter.Update(current + random.NextDouble() - 0.5, pack.State.Voltage + (random.NextDouble() - 0.5) * 2, 1);
        }
        Assert.Equal(pack.State.Soc, filter.Soc, 0.03);
        Assert.InRange(filter.StandardDeviation, 1e-6, 0.05);
    }

    [Fact]
    public void Fast_charge_tapers_and_grid_energy_exceeds_battery_energy()
    {
        var spec = VehicleCatalog.ElectricHatch.Battery!;
        var fast = ChargingSimulator.Run(spec, Power.FromKilowatts(100), 0.1, 0.8);
        Assert.InRange(fast.Minutes, 18, 60);
        Assert.True(fast.EnergyFromGridKwh > fast.EnergyToBatteryKwh);
        Assert.True(fast.Points[^1].PowerKw < fast.Points.Max(p => p.PowerKw));
        Assert.True(ChargingSimulator.Run(spec, Power.FromKilowatts(7), 0.1, 0.8).Minutes > 4 * fast.Minutes);
    }

    [Fact]
    public void Degradation_is_faster_when_hot_and_better_for_LFP()
    {
        var nmc = DegradationModel.For("NMC"); var lfp = DegradationModel.For("LFP");
        double now = nmc.StateOfHealth(8, 800, 25);
        Assert.InRange(now, 0.75, 0.95);
        Assert.True(nmc.StateOfHealth(8, 800, 40) < now);
        Assert.True(lfp.StateOfHealth(8, 800, 25) > now);
    }

    [Fact]
    public void Body_meshes_are_closed_and_face_outward()
    {
        foreach (var v in VehicleCatalog.All)
        {
            var g = VehicleGeometryBuilder.Build(v);
            Assert.True(g.Body.Volume() > 0, v.Id);
            var edges = new Dictionary<(int, int), int>();
            for (int i = 0; i < g.Body.Indices.Length; i += 3)
                for (int k = 0; k < 3; k++) { var e = (g.Body.Indices[i + k], g.Body.Indices[i + (k + 1) % 3]); edges[e] = edges.GetValueOrDefault(e) + 1; }
            Assert.All(edges, e => Assert.Equal(1, edges.GetValueOrDefault((e.Key.Item2, e.Key.Item1))));
            var (min, max) = g.Body.Bounds;
            Assert.InRange(max.X - min.X, v.Dimensions.OverallLength.Meters * 0.75, v.Dimensions.OverallLength.Meters * 1.01);
        }
    }

    [Fact]
    public void Suspension_is_neutral_at_rest_and_gains_negative_camber_in_bump()
    {
        var sweep = SuspensionKinematics.Sweep(DoubleWishboneGeometry.Default);
        Assert.Equal(0, SuspensionKinematics.Solve(DoubleWishboneGeometry.Default, 0).TrackChangeMm, 6);
        Assert.True(sweep[^1].CamberDeg < sweep[sweep.Count / 2].CamberDeg);
    }

    [Fact]
    public void Vehicle_bom_adds_up_to_curb_mass()
    {
        foreach (var v in VehicleCatalog.All)
            Assert.Equal(v.Mass.Curb.Kilograms, VehicleBom.Create(v).MassOf(VehicleBom.RootId).Kilograms, v.Mass.Curb.Kilograms * 0.02);
    }
}

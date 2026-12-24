using Automotive.Net.Signals;
using Automotive.Net.Simulation;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;
using Chrono.Net;
using Chrono.Net.Vehicles;

namespace Automotive.Net.Adapters.Chrono;

/// <summary>
/// Multibody vehicle dynamics with Project Chrono. The scenario supplies driver, road grip and duration; the chassis is
/// the closest Chrono template vehicle, not a model built from the <see cref="VehicleDefinition"/>.
/// </summary>
public sealed class ChronoVehicleEngine : IVehicleDynamicsEngine
{
    private const double Step = 2e-3;

    public string Name => "Chrono";
    public bool IsAvailable { get; } = Probe();

    private static bool Probe()
    {
        try { return ChronoEngine.IsAvailable && ChronoEngine.VehicleSupported; }
        catch (Exception e) when (e is DllNotFoundException or TypeInitializationException or BadImageFormatException or EntryPointNotFoundException) { return false; }
    }

    /// <summary>Chrono template used for a vehicle category.</summary>
    public static VehicleModel TemplateFor(VehicleDefinition vehicle) => vehicle.Category switch
    {
        VehicleCategory.Bus or VehicleCategory.Truck => VehicleModel.CityBus,
        VehicleCategory.Suv or VehicleCategory.OffRoad => VehicleModel.Hmmwv,
        VehicleCategory.Motorcycle or VehicleCategory.Scooter => throw new NotSupportedException("Chrono has no two-wheeler template."),
        _ => VehicleModel.Sedan,
    };

    public SimulationResult Run(VehicleScenario scenario, CancellationToken cancellationToken = default)
    {
        if (!IsAvailable) throw new PlatformNotSupportedException("The Chrono native library is not available on this machine.");
        using var car = Vehicle.Create(TemplateFor(scenario.Vehicle), new Vec3(0, 0, 0.6), 0, TireModel.TMeasy, ContactMethod.Nsc, Step);
        using var terrain = RigidTerrain.Flat(car.System, 3000, 200, (float)scenario.Road.FrictionAt(0));
        var set = new MeasurementSet();
        TimeSeries S(string name, string unit) => set.Add(new SignalDefinition(name, unit));
        var speed = S(SimulationSignals.Speed, "km/h"); var ax = S(SimulationSignals.Acceleration, "m/s2"); var ay = S(SimulationSignals.LateralAcceleration, "m/s2"); var yawRate = S(SimulationSignals.YawRate, "rad/s");
        var x = S(SimulationSignals.X, "m"); var y = S(SimulationSignals.Y, "m"); var headingSignal = S(SimulationSignals.Heading, "rad"); var distanceSignal = S(SimulationSignals.Distance, "m");
        var steering = S(SimulationSignals.Steering, "rad"); var throttle = S(SimulationSignals.Throttle, "-"); var brake = S(SimulationSignals.Brake, "-");
        var rpm = S(SimulationSignals.EngineRpm, "rpm"); var torque = S(SimulationSignals.EngineTorque, "Nm"); var gear = S(SimulationSignals.Gear, "-");

        var idle = new global::Chrono.Net.Vehicles.DriverInputs(0, 0, 0);
        for (double t = 0; t < 1.5; t += Step) car.Step(terrain, idle, Step); // drop onto the suspension
        double target = scenario.InitialSpeedKph / 3.6;
        // Run up in a straight line, then hold the speed until squat and yaw have died out. The test starts from a calm car.
        double settled = 0;
        for (double t = 0; target > 0 && t < 90 && settled < 3; t += Step)
        {
            var now = car.Telemetry;
            if (now.Speed >= target) settled = Math.Max(settled, Step);
            if (settled > 0) settled += Step;
            double keepStraight = -(0.04 * now.ChassisPosition.Y + 0.8 * now.ChassisRotation.ToEuler().Z);
            car.Step(terrain, new(Math.Clamp(keepStraight, -0.3, 0.3), settled > 0 ? Math.Clamp(0.1 + 0.4 * (target - now.Speed), 0, 1) : 1, 0), Step);
        }
        var start = car.Telemetry;
        double x0 = start.ChassisPosition.X, y0 = start.ChassisPosition.Y, heading = start.ChassisRotation.ToEuler().Z, lastHeading = heading, lastX = x0, lastY = y0, distance = 0, next = 0, lastSpeed = start.Speed;
        const double maxSteer = 0.6; // rad at full lock, typical for the templates
        var driver = scenario.Driver();
        var status = SimulationStatus.Completed;
        int steps = (int)(scenario.Duration.TotalSeconds / Step);
        double filteredAx = 0, filteredYaw = 0;
        for (int i = 0; i <= steps; i++)
        {
            if (i % 200 == 0) cancellationToken.ThrowIfCancellationRequested();
            var state = car.Telemetry;
            double time = i * Step, px = state.ChassisPosition.X, py = state.ChassisPosition.Y;
            distance += Math.Sqrt((px - lastX) * (px - lastX) + (py - lastY) * (py - lastY)); (lastX, lastY) = (px, py);
            double yaw = state.ChassisRotation.ToEuler().Z, turn = Math.IEEERemainder(yaw - lastHeading, 2 * Math.PI);
            heading += turn; lastHeading = yaw;
            filteredYaw += (turn / Step - filteredYaw) * 0.05; filteredAx += ((state.Speed - lastSpeed) / Step - filteredAx) * 0.05; lastSpeed = state.Speed;
            var motion = new VehicleMotion(time, px - x0, py - y0, heading, state.Speed, distance);
            var input = driver.Drive(motion, Step);
            bool stop = scenario.StopWhen?.Invoke(motion) == true;
            if (stop || time + 1e-9 >= next)
            {
                speed.Append(time, state.Speed * 3.6); ax.Append(time, filteredAx); ay.Append(time, filteredYaw * state.Speed); yawRate.Append(time, filteredYaw);
                x.Append(time, motion.X); y.Append(time, motion.Y); headingSignal.Append(time, heading); distanceSignal.Append(time, distance);
                steering.Append(time, input.Steering); throttle.Append(time, input.Throttle); brake.Append(time, input.Brake);
                rpm.Append(time, state.EngineRpm); torque.Append(time, state.EngineTorque); gear.Append(time, state.Gear);
                next += scenario.RecordSeconds;
            }
            if (stop) { status = SimulationStatus.StoppedByCondition; break; }
            car.Step(terrain, new(Math.Clamp(input.Steering / maxSteer, -1, 1), input.Throttle, input.Brake), Step);
        }
        return new() { RunId = Guid.CreateVersion7().ToString("N"), ScenarioName = scenario.Name, VehicleId = scenario.Vehicle.Id, Engine = Name, Status = status, Signals = set };
    }
}

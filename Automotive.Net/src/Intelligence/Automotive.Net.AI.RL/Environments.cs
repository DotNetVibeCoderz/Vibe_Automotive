using Automotive.Net.EV;
using Automotive.Net.Powertrain;
using Automotive.Net.Vehicles;

namespace Automotive.Net.AI.RL;

/// <summary>A decision problem with discrete actions. Adapters expose it to learning libraries such as RLNet.</summary>
public interface IControlEnvironment
{
    string Name { get; }

    /// <summary>Observation names. Values are scaled to roughly -1..1.</summary>
    IReadOnlyList<string> Observations { get; }
    IReadOnlyList<string> Actions { get; }
    int MaxSteps { get; }
    void Reset(int seed);
    void Observe(Span<float> destination);

    /// <summary>Applies an action. <c>Done</c> means the task ended before <see cref="MaxSteps"/>.</summary>
    (double Reward, bool Done) Step(int action);

    /// <summary>Results in engineering units for the current episode.</summary>
    IReadOnlyDictionary<string, double> Results { get; }
}

/// <summary>Chooses an action from an observation: a learned agent, a rule or an operator.</summary>
public interface IPolicy
{
    int Decide(ReadOnlySpan<float> observation);
}

public delegate int PolicyFunction(ReadOnlySpan<float> observation);

public sealed class RulePolicy(PolicyFunction rule) : IPolicy
{
    public int Decide(ReadOnlySpan<float> observation) => rule(observation);
}

/// <summary>Approach to a series of traffic lights: arrive on time with little energy and never run a red light.</summary>
public sealed class EcoDrivingEnvironment : IControlEnvironment
{
    private const double Dt = 1, Spacing = 350, Limit = 60 / 3.6;
    private const int Lights = 5;
    private static readonly double[] Acceleration = [-2.5, -1.0, 0, 0.6, 1.4];
    private readonly VehicleDefinition _vehicle;
    private readonly double[] _offset = new double[Lights], _green = new double[Lights];
    private double _x, _speed, _time, _energy;
    private int _violations;

    public EcoDrivingEnvironment(VehicleDefinition? vehicle = null) { _vehicle = vehicle ?? VehicleCatalog.ElectricHatch; Reset(1); }

    public string Name => "Eco driving";
    public IReadOnlyList<string> Observations { get; } = ["speed", "distance to light", "light is green", "time to change", "distance left"];
    public IReadOnlyList<string> Actions { get; } = ["brake", "brake gently", "hold speed", "accelerate gently", "accelerate"];
    public int MaxSteps => 300;
    public double SpeedMs => _speed;
    public double Position => _x;
    public double TimeSeconds => _time;
    public IReadOnlyDictionary<string, double> Results => new Dictionary<string, double>
    {
        ["Energy (kWh/100 km)"] = _x > 1 ? _energy / 3.6e6 / (_x / 100_000) : 0, ["Time (s)"] = _time, ["Red lights run"] = _violations,
    };

    public void Reset(int seed)
    {
        var random = new Random(seed);
        for (int i = 0; i < Lights; i++) { _offset[i] = random.NextDouble() * 60; _green[i] = 25 + random.NextDouble() * 10; }
        (_x, _speed, _time, _energy, _violations) = (0, 0, 0, 0, 0);
    }

    /// <summary>State of a light. Each cycle lasts 60 s and starts green.</summary>
    public (bool Green, double SecondsToChange) Light(int index, double time)
    {
        double phase = (time + _offset[index]) % 60;
        return phase < _green[index] ? (true, _green[index] - phase) : (false, 60 - phase);
    }

    public void Observe(Span<float> o)
    {
        int next = Math.Min(Lights - 1, (int)(_x / Spacing));
        var (green, change) = Light(next, _time);
        o[0] = (float)(_speed / Limit); o[1] = (float)(((next + 1) * Spacing - _x) / Spacing); o[2] = green ? 1 : 0;
        o[3] = (float)(change / 60); o[4] = (float)(1 - _x / (Lights * Spacing));
    }

    public (double Reward, bool Done) Step(int action)
    {
        double before = _speed, after = Math.Clamp(before + Acceleration[action] * Dt, 0, Limit), mean = (before + after) / 2, mass = _vehicle.Mass.Curb.Kilograms + 75;
        double force = (after - before) / Dt * mass + (mean > 0 ? RoadLoad.Total(_vehicle, mass, mean) : 0), power = force * mean;
        // 88% efficient drive, 60% of braking power recovered.
        double joules = ((power > 0 ? power / 0.88 : power * 0.6) + _vehicle.AccessoryLoadWatts) * Dt;
        int light = (int)(_x / Spacing);
        double x = _x + mean * Dt, reward = -joules / 40_000 - 0.12;
        if (light < Lights && x >= (light + 1) * Spacing)
        {
            if (Light(light, _time + Dt).Green) reward += 3;
            else { reward -= 25; _violations++; }
        }
        (_x, _speed, _time, _energy) = (x, after, _time + Dt, _energy + joules);
        bool done = _x >= Lights * Spacing;
        return (reward + mean * Dt / 100 + (done ? 10 : 0), done);
    }

    /// <summary>Distance covered in <paramref name="seconds"/> when an action is kept up to the speed limit.</summary>
    private static double Reach(double speed, double seconds, int action)
    {
        double a = Math.Max(0, Acceleration[action]), ramp = a > 0 ? Math.Min(seconds, (Limit - speed) / a) : seconds;
        return speed * ramp + a * ramp * ramp / 2 + (seconds - ramp) * Limit;
    }

    /// <summary>True when keeping the action would run the red light and the car can no longer wait to brake.</summary>
    internal static bool MustBrake(ReadOnlySpan<float> o, int action)
    {
        double v = o[0] * Limit, distance = o[1] * Spacing, reach = Reach(v, o[3] * 60, action);
        bool passes = o[2] > 0 ? distance < reach * 0.95 : distance > reach + 5;
        return !passes && distance <= v * v / 4 + v + 8;
    }

    /// <summary>Drives at the limit, brakes when the light ahead will be red on arrival, and moves off on green.</summary>
    public static IPolicy Baseline { get; } = new RulePolicy(o =>
    {
        int go = o[0] * Limit < Limit - 0.7 ? 4 : 2;
        return MustBrake(o, go) ? 0 : go;
    });
}

/// <summary>Cooling control during a DC fast charge: charge quickly, keep the cells below 50 °C, spend little pump and fan energy.</summary>
public sealed class ChargeCoolingEnvironment : IControlEnvironment
{
    private static readonly double[] CoolingWattsPerKelvin = [15, 120, 300, 600], CoolingPower = [0, 250, 900, 2600];
    private readonly BatterySpec _battery;
    private double _soc, _temperature, _ambient, _coolingJoules, _seconds, _peak;

    public ChargeCoolingEnvironment(VehicleDefinition? vehicle = null)
    {
        _battery = (vehicle ?? VehicleCatalog.ElectricHatch).Battery ?? throw new ArgumentException("The vehicle has no traction battery.", nameof(vehicle));
        Reset(1);
    }

    public string Name => "Charge cooling";
    public IReadOnlyList<string> Observations { get; } = ["state of charge", "cell temperature", "ambient temperature", "charge power"];
    public IReadOnlyList<string> Actions { get; } = ["off", "low", "medium", "high"];
    public int MaxSteps => 240;
    public double Soc => _soc;
    public double TemperatureC => _temperature;
    public IReadOnlyDictionary<string, double> Results => new Dictionary<string, double>
    {
        ["Charge time (min)"] = _seconds / 60, ["Peak temperature (°C)"] = _peak, ["Cooling energy (kWh)"] = _coolingJoules / 3.6e6,
    };

    public void Reset(int seed)
    {
        var random = new Random(seed);
        _ambient = 22 + random.NextDouble() * 14;
        (_soc, _temperature, _coolingJoules, _seconds) = (0.1 + random.NextDouble() * 0.1, _ambient + 4, 0, 0);
        _peak = _temperature;
    }

    public void Observe(Span<float> o)
    {
        o[0] = (float)_soc; o[1] = (float)((_temperature - 35) / 20); o[2] = (float)((_ambient - 25) / 20);
        o[3] = (float)(ChargingSimulator.AcceptedPower(_battery, _soc, _temperature) / 150_000);
    }

    public (double Reward, bool Done) Step(int action)
    {
        const double dt = 20;
        double power = ChargingSimulator.AcceptedPower(_battery, _soc, _temperature), current = power / _battery.OpenCircuitVoltageAt(_soc);
        double heat = current * current * _battery.ResistanceOhm(), before = _soc;
        _soc = Math.Min(1, _soc + current * dt / 3600 / _battery.CapacityAh());
        _temperature += (heat - CoolingWattsPerKelvin[action] * (_temperature - _ambient)) * dt / (_battery.PackMass.Kilograms * 900);
        _peak = Math.Max(_peak, _temperature);
        _coolingJoules += CoolingPower[action] * dt;
        _seconds += dt;
        double overheating = Math.Max(0, _temperature - 45);
        bool done = _soc >= 0.8;
        return (40 * (_soc - before) - 0.1 - CoolingPower[action] / 12_000 - 0.05 * overheating * overheating + (done ? 5 : 0), done);
    }

    /// <summary>Thermostat with fixed temperature steps.</summary>
    public static IPolicy Baseline { get; } = new RulePolicy(o => (o[1] * 20 + 35) switch { < 30 => 0, < 36 => 1, < 42 => 2, _ => 3 });
}

/// <summary>Daily ordering of one spare part with a three-day supplier lead time and random demand.</summary>
public sealed class PartsOrderingEnvironment : IControlEnvironment
{
    private const int LeadTime = 3;
    private static readonly int[] Quantity = [0, 10, 25, 50];
    private readonly Queue<int> _pipeline = new();
    private Random _random = new(1);
    private int _stock, _day, _lost, _sold, _orders;
    private double _holding;

    public PartsOrderingEnvironment() => Reset(1);

    public string Name => "Parts ordering";
    public IReadOnlyList<string> Observations { get; } = ["stock", "on order", "weekday"];
    public IReadOnlyList<string> Actions { get; } = ["no order", "order 10", "order 25", "order 50"];
    public int MaxSteps => 120;
    public IReadOnlyDictionary<string, double> Results => new Dictionary<string, double>
    {
        ["Fill rate (%)"] = _sold + _lost == 0 ? 100 : 100.0 * _sold / (_sold + _lost), ["Average stock"] = _day == 0 ? _stock : _holding / _day, ["Orders placed"] = _orders,
    };

    public void Reset(int seed)
    {
        _random = new(seed);
        (_stock, _day, _lost, _sold, _orders, _holding) = (30, 0, 0, 0, 0, 0);
        _pipeline.Clear();
        for (int i = 0; i < LeadTime; i++) _pipeline.Enqueue(0);
    }

    public void Observe(Span<float> o) { o[0] = _stock / 60f; o[1] = _pipeline.Sum() / 60f; o[2] = _day % 7 / 6f; }

    public (double Reward, bool Done) Step(int action)
    {
        _pipeline.Enqueue(Quantity[action]);
        _stock += _pipeline.Dequeue();
        // Poisson demand with a weekend peak, when most customers visit.
        double limit = Math.Exp(-(_day % 7 >= 5 ? 13 : 7)), p = _random.NextDouble();
        int demand = 0;
        while (p > limit) { p *= _random.NextDouble(); demand++; }
        int sold = Math.Min(_stock, demand), lost = demand - sold;
        _stock -= sold; _sold += sold; _lost += lost; _day++;
        _holding += _stock;
        if (action > 0) _orders++;
        return (0.2 * sold - 0.5 * lost - 0.02 * _stock - (action > 0 ? 0.8 : 0), false);
    }

    /// <summary>Orders 25 whenever stock plus open orders falls below the reorder point.</summary>
    public static IPolicy Baseline { get; } = new RulePolicy(o => (o[0] + o[1]) * 60 < 42 ? 2 : 0);
}

public sealed record PolicyReport(double MeanReturn, IReadOnlyDictionary<string, double> MeanResults);

public static class PolicyEvaluation
{
    /// <summary>Average return and engineering results over episodes with fixed seeds, so policies compare on the same cases.</summary>
    public static PolicyReport Run(IControlEnvironment environment, IPolicy policy, int episodes = 20, int firstSeed = 1000)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(episodes, 1);
        var totals = new Dictionary<string, double>();
        Span<float> o = stackalloc float[environment.Observations.Count];
        double sum = 0;
        for (int e = 0; e < episodes; e++)
        {
            environment.Reset(firstSeed + e);
            for (int s = 0; s < environment.MaxSteps; s++)
            {
                environment.Observe(o);
                var (reward, done) = environment.Step(policy.Decide(o));
                sum += reward;
                if (done) break;
            }
            foreach (var (k, v) in environment.Results) totals[k] = totals.GetValueOrDefault(k) + v / episodes;
        }
        return new(sum / episodes, totals);
    }
}

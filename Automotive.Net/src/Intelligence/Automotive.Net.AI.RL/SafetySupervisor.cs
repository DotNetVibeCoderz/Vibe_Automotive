using Automotive.Net.Core;

namespace Automotive.Net.AI.RL;

public delegate bool ViolationCheck(ReadOnlySpan<float> observation, int action);

/// <summary>A limit that a proposed action must not break.</summary>
public sealed record SafetyRule(string Name, ViolationCheck Violates);

/// <summary>A learned action that was replaced.</summary>
public sealed record Intervention(long Decision, string Rule, int Proposed, int Applied);

/// <summary>
/// Stands between a learned policy and anything physical. Every proposal is checked against explicit rules; when one is
/// broken, when the input is not a number, or when the policy fails, a simple verified fallback decides instead.
/// </summary>
/// <param name="fallback">A rule-based policy that engineers have reviewed.</param>
/// <param name="maxConsecutive">After this many interventions in a row the fallback keeps control until <see cref="Rearm"/>.</param>
public sealed class SafetySupervisor(IPolicy policy, IPolicy fallback, int actionCount, IReadOnlyList<SafetyRule> rules, int maxConsecutive = 10) : IPolicy
{
    private const int HistoryLimit = 1000;
    private readonly Queue<Intervention> _history = new();
    private int _consecutive;

    public long Decisions { get; private set; }
    public long InterventionCount { get; private set; }

    /// <summary>True when the learned policy lost control because it kept breaking rules.</summary>
    public bool IsLatched { get; private set; }

    /// <summary>The most recent interventions.</summary>
    public IReadOnlyCollection<Intervention> Interventions => _history;

    public int Decide(ReadOnlySpan<float> observation)
    {
        Decisions++;
        if (IsLatched) return fallback.Decide(observation);
        int proposed = -1;
        string? broken = null;
        foreach (float x in observation) if (!float.IsFinite(x)) broken = "Invalid observation";
        if (broken is null)
        {
            try { proposed = policy.Decide(observation); }
            catch (Exception e) when (e is not OutOfMemoryException) { broken = $"Policy failed: {e.GetType().Name}"; }
        }
        if (broken is null && (uint)proposed >= (uint)actionCount) broken = "Unknown action";
        if (broken is null)
            foreach (var rule in rules)
                if (rule.Violates(observation, proposed)) { broken = rule.Name; break; }
        if (broken is null) { _consecutive = 0; return proposed; }

        int applied = fallback.Decide(observation);
        InterventionCount++;
        if (_history.Count == HistoryLimit) _history.Dequeue();
        _history.Enqueue(new(Decisions, broken, proposed, applied));
        if (++_consecutive >= maxConsecutive) IsLatched = true;
        return applied;
    }

    /// <summary>Decision for a real actuator. The safety policy must allow actuation in this context, and the call is audited.</summary>
    /// <exception cref="OperationNotPermittedException">Actuation is not allowed in this mode.</exception>
    public int DecideForVehicle(OperationContext context, ReadOnlySpan<float> observation, string subject, ISafetyPolicy? safety = null, IAuditTrail? audit = null)
    {
        (safety ?? DefaultSafetyPolicy.Instance).Demand(context, VehicleAction.Actuate, subject, audit);
        return Decide(observation);
    }

    public void Rearm() { IsLatched = false; _consecutive = 0; }

    /// <summary>Rules for <see cref="EcoDrivingEnvironment"/>: brake in time for a light that will be red on arrival.</summary>
    public static IReadOnlyList<SafetyRule> EcoDrivingRules { get; } =
    [
        new("Must brake for the red light", (o, action) => action > 0 && EcoDrivingEnvironment.MustBrake(o, action)),
    ];
}

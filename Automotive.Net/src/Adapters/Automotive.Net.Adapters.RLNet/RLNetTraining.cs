using Automotive.Net.AI.RL;
using RLNet;
using RLNet.Agents;
using RLNet.Environments;
using RLNet.Spaces;
using RLNet.Training;

namespace Automotive.Net.Adapters.RLNet;

/// <summary>Exposes an Automotive.Net environment to RLNet. Each episode uses a new seed.</summary>
public sealed class RLNetEnvironment(IControlEnvironment inner, int firstSeed = 1) : DiscreteEnvironmentBase(
    new BoxSpace([.. Enumerable.Repeat(-5f, inner.Observations.Count)], [.. Enumerable.Repeat(5f, inner.Observations.Count)], inner.Observations),
    new DiscreteSpace(inner.Actions.Count, inner.Actions), inner.MaxSteps)
{
    private int _seed = firstSeed;

    public override string Name => inner.Name;
    protected override void OnReset() => inner.Reset(_seed++);
    protected override void WriteObservation(Span<float> destination) => inner.Observe(destination);

    protected override StepResult OnStep(int action)
    {
        var (reward, done) = inner.Step(action);
        return Advance((float)reward, done);
    }
}

/// <summary>A trained agent as a policy. Wrap it in a <see cref="SafetySupervisor"/> before it controls anything.</summary>
public sealed class AgentPolicy(IDiscreteAgent agent) : IPolicy
{
    public int Decide(ReadOnlySpan<float> observation) => agent.SelectAction(observation, deterministic: true);
}

/// <param name="Returns">Return of every training episode.</param>
public sealed record TrainingRun(IPolicy Policy, IReadOnlyList<float> Returns, long Steps, TimeSpan Duration);

public static class RLNetTraining
{
    public static TrainingRun Train(Func<IControlEnvironment> environment, long steps, Algorithm algorithm = Algorithm.Ppo, int seed = 1, Action<int, float>? onEpisode = null, CancellationToken cancellationToken = default)
    {
        var env = new RLNetEnvironment(environment(), seed);
        var agent = Catalog.CreateAgent(algorithm, env.ObservationSpace, env.ActionSpace, seed: seed);
        int episode = 0;
        var report = Trainer.Train(env, agent, new TrainingOptions
        {
            MaxSteps = steps, MaxEpisodes = int.MaxValue, Seed = seed, ShouldStop = () => cancellationToken.IsCancellationRequested,
            OnEpisode = r => onEpisode?.Invoke(++episode, r.Return),
        });
        cancellationToken.ThrowIfCancellationRequested();
        return new(new AgentPolicy(agent), report.Returns, report.TotalSteps, report.Duration);
    }
}

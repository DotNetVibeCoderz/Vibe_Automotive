# Automotive.Net.Adapters.RLNet

[All packages](README.md)

## AgentPolicy

`class` in `Automotive.Net.Adapters.RLNet`

A trained agent as a policy. Wrap it in a `SafetySupervisor` before it controls anything.

| Member | Description |
|---|---|
| `new AgentPolicy(IDiscreteAgent agent)` | A trained agent as a policy. Wrap it in a `SafetySupervisor` before it controls anything. |
| `int Decide(ReadOnlySpan<float> observation)` |  |

## RLNetEnvironment

`class` in `Automotive.Net.Adapters.RLNet`

Exposes an Automotive.Net environment to RLNet. Each episode uses a new seed.

| Member | Description |
|---|---|
| `new RLNetEnvironment(IControlEnvironment inner, int firstSeed = 1)` | Exposes an Automotive.Net environment to RLNet. Each episode uses a new seed. |
| `string Name` |  |

## RLNetTraining

`static class` in `Automotive.Net.Adapters.RLNet`

| Member | Description |
|---|---|
| `TrainingRun Train(Func<IControlEnvironment> environment, long steps, Algorithm algorithm = Ppo, int seed = 1, Action<int, float> onEpisode = default, CancellationToken cancellationToken = default)` |  |

## TrainingRun

`record` in `Automotive.Net.Adapters.RLNet`

| Member | Description |
|---|---|
| `new TrainingRun(IPolicy Policy, IReadOnlyList<float> Returns, long Steps, TimeSpan Duration)` |  |
| `IPolicy Policy` |  |
| `IReadOnlyList<float> Returns` | Return of every training episode. |
| `long Steps` |  |
| `TimeSpan Duration` |  |

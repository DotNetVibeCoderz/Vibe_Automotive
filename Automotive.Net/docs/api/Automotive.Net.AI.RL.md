# Automotive.Net.AI.RL

[All packages](README.md)

## ChargeCoolingEnvironment

`class` in `Automotive.Net.AI.RL`

Cooling control during a DC fast charge: charge quickly, keep the cells below 50 °C, spend little pump and fan energy.

| Member | Description |
|---|---|
| `new ChargeCoolingEnvironment(VehicleDefinition vehicle = default)` |  |
| `string Name` |  |
| `IReadOnlyList<string> Observations` |  |
| `IReadOnlyList<string> Actions` |  |
| `int MaxSteps` |  |
| `double Soc` |  |
| `double TemperatureC` |  |
| `IReadOnlyDictionary<string, double> Results` |  |
| `IPolicy Baseline` | Thermostat with fixed temperature steps. |
| `void Reset(int seed)` |  |
| `void Observe(Span<float> o)` |  |
| `ValueTuple<double, bool> Step(int action)` |  |

## EcoDrivingEnvironment

`class` in `Automotive.Net.AI.RL`

Approach to a series of traffic lights: arrive on time with little energy and never run a red light.

| Member | Description |
|---|---|
| `new EcoDrivingEnvironment(VehicleDefinition vehicle = default)` |  |
| `string Name` |  |
| `IReadOnlyList<string> Observations` |  |
| `IReadOnlyList<string> Actions` |  |
| `int MaxSteps` |  |
| `double SpeedMs` |  |
| `double Position` |  |
| `double TimeSeconds` |  |
| `IReadOnlyDictionary<string, double> Results` |  |
| `IPolicy Baseline` | Drives at the limit, brakes when the light ahead will be red on arrival, and moves off on green. |
| `void Reset(int seed)` |  |
| `ValueTuple<bool, double> Light(int index, double time)` | State of a light. Each cycle lasts 60 s and starts green. |
| `void Observe(Span<float> o)` |  |
| `ValueTuple<double, bool> Step(int action)` |  |

## IControlEnvironment

`interface` in `Automotive.Net.AI.RL`

A decision problem with discrete actions. Adapters expose it to learning libraries such as RLNet.

| Member | Description |
|---|---|
| `string Name` |  |
| `IReadOnlyList<string> Observations` | Observation names. Values are scaled to roughly -1..1. |
| `IReadOnlyList<string> Actions` |  |
| `int MaxSteps` |  |
| `IReadOnlyDictionary<string, double> Results` | Results in engineering units for the current episode. |
| `void Reset(int seed)` |  |
| `void Observe(Span<float> destination)` |  |
| `ValueTuple<double, bool> Step(int action)` | Applies an action. `Done` means the task ended before `MaxSteps`. |

## IPolicy

`interface` in `Automotive.Net.AI.RL`

Chooses an action from an observation: a learned agent, a rule or an operator.

| Member | Description |
|---|---|
| `int Decide(ReadOnlySpan<float> observation)` |  |

## Intervention

`record` in `Automotive.Net.AI.RL`

A learned action that was replaced.

| Member | Description |
|---|---|
| `new Intervention(long Decision, string Rule, int Proposed, int Applied)` | A learned action that was replaced. |
| `long Decision` |  |
| `string Rule` |  |
| `int Proposed` |  |
| `int Applied` |  |

## PartsOrderingEnvironment

`class` in `Automotive.Net.AI.RL`

Daily ordering of one spare part with a three-day supplier lead time and random demand.

| Member | Description |
|---|---|
| `string Name` |  |
| `IReadOnlyList<string> Observations` |  |
| `IReadOnlyList<string> Actions` |  |
| `int MaxSteps` |  |
| `IReadOnlyDictionary<string, double> Results` |  |
| `IPolicy Baseline` | Orders 25 whenever stock plus open orders falls below the reorder point. |
| `void Reset(int seed)` |  |
| `void Observe(Span<float> o)` |  |
| `ValueTuple<double, bool> Step(int action)` |  |

## PolicyEvaluation

`static class` in `Automotive.Net.AI.RL`

| Member | Description |
|---|---|
| `PolicyReport Run(IControlEnvironment environment, IPolicy policy, int episodes = 20, int firstSeed = 1000)` | Average return and engineering results over episodes with fixed seeds, so policies compare on the same cases. |

## PolicyFunction

`class` in `Automotive.Net.AI.RL`

| Member | Description |
|---|---|
| `new PolicyFunction(object object, IntPtr method)` |  |
| `int Invoke(ReadOnlySpan<float> observation)` |  |
| `IAsyncResult BeginInvoke(ReadOnlySpan<float> observation, AsyncCallback callback, object object)` |  |
| `int EndInvoke(IAsyncResult result)` |  |

## PolicyReport

`record` in `Automotive.Net.AI.RL`

| Member | Description |
|---|---|
| `new PolicyReport(double MeanReturn, IReadOnlyDictionary<string, double> MeanResults)` |  |
| `double MeanReturn` |  |
| `IReadOnlyDictionary<string, double> MeanResults` |  |

## RulePolicy

`class` in `Automotive.Net.AI.RL`

| Member | Description |
|---|---|
| `new RulePolicy(PolicyFunction rule)` |  |
| `int Decide(ReadOnlySpan<float> observation)` |  |

## SafetyRule

`record` in `Automotive.Net.AI.RL`

A limit that a proposed action must not break.

| Member | Description |
|---|---|
| `new SafetyRule(string Name, ViolationCheck Violates)` | A limit that a proposed action must not break. |
| `string Name` |  |
| `ViolationCheck Violates` |  |

## SafetySupervisor

`class` in `Automotive.Net.AI.RL`

Stands between a learned policy and anything physical. Every proposal is checked against explicit rules; when one is broken, when the input is not a number, or when the policy fails, a simple verified fallback decides instead.

| Member | Description |
|---|---|
| `new SafetySupervisor(IPolicy policy, IPolicy fallback, int actionCount, IReadOnlyList<SafetyRule> rules, int maxConsecutive = 10)` | Stands between a learned policy and anything physical. Every proposal is checked against explicit rules; when one is broken, when the input is not a number, or when the policy fails, a simple verified fallback decides instead. |
| `long Decisions` |  |
| `long InterventionCount` |  |
| `bool IsLatched` | True when the learned policy lost control because it kept breaking rules. |
| `IReadOnlyCollection<Intervention> Interventions` | The most recent interventions. |
| `IReadOnlyList<SafetyRule> EcoDrivingRules` | Rules for `EcoDrivingEnvironment`: brake in time for a light that will be red on arrival. |
| `int Decide(ReadOnlySpan<float> observation)` |  |
| `int DecideForVehicle(OperationContext context, ReadOnlySpan<float> observation, string subject, ISafetyPolicy safety = default, IAuditTrail audit = default)` | Decision for a real actuator. The safety policy must allow actuation in this context, and the call is audited. |
| `void Rearm()` |  |

## ViolationCheck

`class` in `Automotive.Net.AI.RL`

| Member | Description |
|---|---|
| `new ViolationCheck(object object, IntPtr method)` |  |
| `bool Invoke(ReadOnlySpan<float> observation, int action)` |  |
| `IAsyncResult BeginInvoke(ReadOnlySpan<float> observation, int action, AsyncCallback callback, object object)` |  |
| `bool EndInvoke(IAsyncResult result)` |  |

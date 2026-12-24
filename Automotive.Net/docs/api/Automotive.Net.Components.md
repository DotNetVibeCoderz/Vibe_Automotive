# Automotive.Net.Components

[All packages](README.md)

## AutomotiveComponent

`record` in `Automotive.Net.Components`

A designed part or sub-assembly.

| Member | Description |
|---|---|
| `string Id` |  |
| `string Name` |  |
| `ComponentKind Kind` |  |
| `Mass Mass` |  |
| `string MaterialId` |  |
| `Money UnitCost` |  |
| `IReadOnlyList<ComponentRevision> Revisions` |  |
| `ComponentRevision Current` |  |
| `AutomotiveComponent Release(string revision)` | Releases a draft or reviewed revision and marks the previous release obsolete. |

## BillOfMaterials

`class` in `Automotive.Net.Components`

Multi-level bill of materials.

| Member | Description |
|---|---|
| `IReadOnlyCollection<AutomotiveComponent> Components` |  |
| `BillOfMaterials Add(AutomotiveComponent component)` |  |
| `BillOfMaterials Link(string parentId, string childId, double quantity = 1)` |  |
| `AutomotiveComponent Component(string id)` |  |
| `IReadOnlyList<BomLine> ChildrenOf(string id)` |  |
| `IReadOnlyList<BomRequirement> Explode(string rootId, double quantity = 1)` | Total quantity of every leaf component needed to build `rootId`. |
| `Mass MassOf(string rootId)` |  |
| `Money CostOf(string rootId)` |  |

## BomLine

`record` in `Automotive.Net.Components`

A line of a bill of materials.

| Member | Description |
|---|---|
| `new BomLine(string ComponentId, double Quantity)` | A line of a bill of materials. |
| `string ComponentId` |  |
| `double Quantity` |  |

## BomRequirement

`record` in `Automotive.Net.Components`

Flattened requirement for one component.

| Member | Description |
|---|---|
| `new BomRequirement(AutomotiveComponent Component, double Quantity)` | Flattened requirement for one component. |
| `AutomotiveComponent Component` |  |
| `double Quantity` |  |
| `Mass TotalMass` |  |
| `Money TotalCost` |  |

## ComponentKind

`enum` in `Automotive.Net.Components`

Values: `Body`, `Chassis`, `Suspension`, `Brake`, `Steering`, `Engine`, `Transmission`, `Electrical`, `Battery`, `Motor`, `Interior`, `Wheel`, `Fastener`, `Other`

## ComponentRevision

`record` in `Automotive.Net.Components`

A released or in-progress version of a component design.

| Member | Description |
|---|---|
| `new ComponentRevision(string Revision, RevisionState State, DateOnly Date, string Author, string Change)` | A released or in-progress version of a component design. |
| `string Revision` |  |
| `RevisionState State` |  |
| `DateOnly Date` |  |
| `string Author` |  |
| `string Change` |  |

## DesignGoal

`enum` in `Automotive.Net.Components`

What the part must do; selects the Ashby performance index.

Values: `StiffTie`, `StrongTie`, `StiffBeam`, `StrongBeam`, `StiffPanel`

## EngineeringMaterial

`record` in `Automotive.Net.Components`

Room-temperature engineering properties. Use certified data for release decisions.

| Member | Description |
|---|---|
| `new EngineeringMaterial(string Id, string Name, Density Density, Pressure YoungModulus, double PoissonRatio, Pressure YieldStrength, Pressure UltimateStrength, Pressure FatigueStrength, double FatigueCycles, double BasquinExponent, double ThermalConductivity, double SpecificHeat, double ExpansionPerKelvin, double RelativeCostPerKg)` | Room-temperature engineering properties. Use certified data for release decisions. |
| `string Id` |  |
| `string Name` |  |
| `Density Density` |  |
| `Pressure YoungModulus` |  |
| `double PoissonRatio` |  |
| `Pressure YieldStrength` |  |
| `Pressure UltimateStrength` |  |
| `Pressure FatigueStrength` | Fatigue strength at `FatigueCycles` cycles, fully reversed. |
| `double FatigueCycles` |  |
| `double BasquinExponent` | Slope b of the S–N curve (negative). |
| `double ThermalConductivity` |  |
| `double SpecificHeat` |  |
| `double ExpansionPerKelvin` |  |
| `double RelativeCostPerKg` |  |
| `Pressure ShearModulus` |  |

## MaterialCatalog

`static class` in `Automotive.Net.Components`

Typical values for common automotive materials.

| Member | Description |
|---|---|
| `EngineeringMaterial MildSteel` |  |
| `EngineeringMaterial HighStrengthSteel` |  |
| `EngineeringMaterial PressHardenedSteel` |  |
| `EngineeringMaterial SpringSteel` |  |
| `EngineeringMaterial CastIron` |  |
| `EngineeringMaterial Aluminium6061` |  |
| `EngineeringMaterial AluminiumCast` |  |
| `EngineeringMaterial Magnesium` |  |
| `EngineeringMaterial Titanium` |  |
| `EngineeringMaterial CarbonFibre` |  |
| `IReadOnlyList<EngineeringMaterial> All` |  |
| `EngineeringMaterial Get(string id)` |  |

## MaterialSelector

`static class` in `Automotive.Net.Components`

Ranks materials for minimum mass at equal function.

| Member | Description |
|---|---|
| `double PerformanceIndex(EngineeringMaterial m, DesignGoal goal)` |  |
| `IReadOnlyList<ValueTuple<EngineeringMaterial, double, double>> Rank(DesignGoal goal, IEnumerable<EngineeringMaterial> candidates = default)` | Best first. The score is mass saving relative to mild steel (1 = same mass, 0.5 = half). |

## RevisionState

`enum` in `Automotive.Net.Components`

Values: `Draft`, `InReview`, `Released`, `Obsolete`

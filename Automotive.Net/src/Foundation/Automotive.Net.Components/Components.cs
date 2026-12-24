using Automotive.Net.Core;
using Automotive.Net.Units;

namespace Automotive.Net.Components;

public enum ComponentKind { Body, Chassis, Suspension, Brake, Steering, Engine, Transmission, Electrical, Battery, Motor, Interior, Wheel, Fastener, Other }

public enum RevisionState { Draft, InReview, Released, Obsolete }

/// <summary>A released or in-progress version of a component design.</summary>
public sealed record ComponentRevision(string Revision, RevisionState State, DateOnly Date, string Author, string Change);

/// <summary>A designed part or sub-assembly.</summary>
public sealed record AutomotiveComponent : IEntity
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required ComponentKind Kind { get; init; }
    public Mass Mass { get; init; }
    public string? MaterialId { get; init; }
    public Money UnitCost { get; init; } = Money.Zero("IDR");
    public IReadOnlyList<ComponentRevision> Revisions { get; init; } = [];

    public ComponentRevision? Current => Revisions.LastOrDefault(r => r.State == RevisionState.Released);

    /// <summary>Releases a draft or reviewed revision and marks the previous release obsolete.</summary>
    public AutomotiveComponent Release(string revision)
    {
        var target = Revisions.FirstOrDefault(r => r.Revision == revision) ?? throw new KeyNotFoundException($"{Id} has no revision '{revision}'.");
        if (target.State is RevisionState.Released or RevisionState.Obsolete) throw new InvalidOperationException($"Revision {revision} is already {target.State}.");
        return this with
        {
            Revisions = [.. Revisions.Select(r => r == target ? r with { State = RevisionState.Released }
                : r.State == RevisionState.Released ? r with { State = RevisionState.Obsolete } : r)],
        };
    }
}

/// <summary>A line of a bill of materials.</summary>
public sealed record BomLine(string ComponentId, double Quantity);

/// <summary>Flattened requirement for one component.</summary>
public sealed record BomRequirement(AutomotiveComponent Component, double Quantity)
{
    public Mass TotalMass => Component.Mass * Quantity;
    public Money TotalCost => Component.UnitCost * (decimal)Quantity;
}

/// <summary>Multi-level bill of materials.</summary>
public sealed class BillOfMaterials
{
    private readonly Dictionary<string, AutomotiveComponent> _components = [];
    private readonly Dictionary<string, List<BomLine>> _children = [];

    public IReadOnlyCollection<AutomotiveComponent> Components => _components.Values;

    public BillOfMaterials Add(AutomotiveComponent component)
    {
        _components.Add(component.Id, component);
        return this;
    }

    public BillOfMaterials Link(string parentId, string childId, double quantity = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        _ = Component(parentId);
        _ = Component(childId);
        if (parentId == childId || Reaches(childId, parentId)) throw new InvalidOperationException($"{childId} already contains {parentId}; the BOM would be circular.");
        if (!_children.TryGetValue(parentId, out var lines)) _children[parentId] = lines = [];
        lines.Add(new(childId, quantity));
        return this;
    }

    public AutomotiveComponent Component(string id) => _components.TryGetValue(id, out var c) ? c : throw new KeyNotFoundException($"Component '{id}' is not in the BOM.");
    public IReadOnlyList<BomLine> ChildrenOf(string id) => _children.TryGetValue(id, out var lines) ? lines : [];

    /// <summary>Total quantity of every leaf component needed to build <paramref name="rootId"/>.</summary>
    public IReadOnlyList<BomRequirement> Explode(string rootId, double quantity = 1)
    {
        var totals = new Dictionary<string, double>();
        Visit(rootId, quantity);
        return [.. totals.Select(p => new BomRequirement(Component(p.Key), p.Value)).OrderByDescending(r => r.TotalMass.Kilograms)];

        void Visit(string id, double q)
        {
            var lines = ChildrenOf(id);
            if (lines.Count == 0) totals[id] = totals.GetValueOrDefault(id) + q;
            foreach (var line in lines) Visit(line.ComponentId, q * line.Quantity);
        }
    }

    public Mass MassOf(string rootId) => Mass.FromKilograms(Explode(rootId).Sum(r => r.TotalMass.Kilograms));
    public Money CostOf(string rootId) => Explode(rootId).Select(r => r.TotalCost).Aggregate((a, b) => a + b);

    private bool Reaches(string from, string to) => ChildrenOf(from).Any(l => l.ComponentId == to || Reaches(l.ComponentId, to));
}

/// <summary>Room-temperature engineering properties. Use certified data for release decisions.</summary>
/// <param name="FatigueStrength">Fatigue strength at <paramref name="FatigueCycles"/> cycles, fully reversed.</param>
/// <param name="BasquinExponent">Slope b of the S–N curve (negative).</param>
public sealed record EngineeringMaterial(string Id, string Name, Density Density, Pressure YoungModulus, double PoissonRatio,
    Pressure YieldStrength, Pressure UltimateStrength, Pressure FatigueStrength, double FatigueCycles, double BasquinExponent,
    double ThermalConductivity, double SpecificHeat, double ExpansionPerKelvin, double RelativeCostPerKg) : IEntity
{
    public Pressure ShearModulus => YoungModulus / (2 * (1 + PoissonRatio));
}

/// <summary>Typical values for common automotive materials.</summary>
public static class MaterialCatalog
{
    public static EngineeringMaterial MildSteel { get; } = M("steel-dc04", "Mild steel DC04", 7850, 210, 0.30, 180, 310, 140, -0.085, 52, 470, 12e-6, 1.0);
    public static EngineeringMaterial HighStrengthSteel { get; } = M("steel-dp780", "Dual-phase steel DP780", 7850, 207, 0.30, 480, 790, 330, -0.080, 45, 470, 12e-6, 1.4);
    public static EngineeringMaterial PressHardenedSteel { get; } = M("steel-22mnb5", "Press-hardened steel 22MnB5", 7850, 207, 0.30, 1000, 1500, 480, -0.080, 40, 470, 12e-6, 2.0);
    public static EngineeringMaterial SpringSteel { get; } = M("steel-51crv4", "Spring steel 51CrV4", 7850, 206, 0.29, 1200, 1400, 560, -0.075, 45, 465, 12e-6, 2.2);
    public static EngineeringMaterial CastIron { get; } = M("iron-gjl250", "Grey cast iron GJL-250", 7200, 110, 0.26, 165, 250, 90, -0.09, 50, 500, 11e-6, 0.8);
    public static EngineeringMaterial Aluminium6061 { get; } = M("al-6061-t6", "Aluminium 6061-T6", 2700, 69, 0.33, 276, 310, 97, -0.10, 167, 896, 23.6e-6, 3.2);
    public static EngineeringMaterial AluminiumCast { get; } = M("al-a356-t6", "Cast aluminium A356-T6", 2680, 72, 0.33, 205, 280, 80, -0.11, 150, 960, 21.5e-6, 3.0);
    public static EngineeringMaterial Magnesium { get; } = M("mg-az91d", "Magnesium AZ91D", 1810, 45, 0.35, 150, 230, 70, -0.12, 72, 1050, 26e-6, 4.5);
    public static EngineeringMaterial Titanium { get; } = M("ti-6al4v", "Titanium Ti-6Al-4V", 4430, 114, 0.34, 880, 950, 510, -0.07, 6.7, 526, 8.6e-6, 28);
    public static EngineeringMaterial CarbonFibre { get; } = M("cfrp-qi", "CFRP quasi-isotropic", 1580, 55, 0.31, 520, 560, 260, -0.06, 5, 900, 2.5e-6, 24);

    public static IReadOnlyList<EngineeringMaterial> All { get; } =
        [MildSteel, HighStrengthSteel, PressHardenedSteel, SpringSteel, CastIron, Aluminium6061, AluminiumCast, Magnesium, Titanium, CarbonFibre];

    public static EngineeringMaterial Get(string id) => All.FirstOrDefault(m => m.Id == id) ?? throw new KeyNotFoundException($"Unknown material '{id}'.");

    private static EngineeringMaterial M(string id, string name, double rho, double eGpa, double nu, double yieldMpa, double utsMpa, double fatigueMpa, double b, double k, double cp, double alpha, double cost) =>
        new(id, name, Density.FromKilogramsPerCubicMeter(rho), Pressure.FromMegapascals(eGpa * 1000), nu, Pressure.FromMegapascals(yieldMpa),
            Pressure.FromMegapascals(utsMpa), Pressure.FromMegapascals(fatigueMpa), 1e7, b, k, cp, alpha, cost);
}

/// <summary>What the part must do; selects the Ashby performance index.</summary>
public enum DesignGoal { StiffTie, StrongTie, StiffBeam, StrongBeam, StiffPanel }

/// <summary>Ranks materials for minimum mass at equal function.</summary>
public static class MaterialSelector
{
    public static double PerformanceIndex(EngineeringMaterial m, DesignGoal goal)
    {
        double e = m.YoungModulus.Pascals, s = m.YieldStrength.Pascals, rho = m.Density.KilogramsPerCubicMeter;
        return goal switch
        {
            DesignGoal.StiffTie => e / rho,
            DesignGoal.StrongTie => s / rho,
            DesignGoal.StiffBeam => Math.Sqrt(e) / rho,
            DesignGoal.StrongBeam => Math.Pow(s, 2.0 / 3) / rho,
            _ => Math.Cbrt(e) / rho,
        };
    }

    /// <summary>Best first. The score is mass saving relative to mild steel (1 = same mass, 0.5 = half).</summary>
    public static IReadOnlyList<(EngineeringMaterial Material, double RelativeMass, double RelativeCost)> Rank(DesignGoal goal, IEnumerable<EngineeringMaterial>? candidates = null)
    {
        double reference = PerformanceIndex(MaterialCatalog.MildSteel, goal);
        return [.. (candidates ?? MaterialCatalog.All)
            .Select(m => (m, mass: reference / PerformanceIndex(m, goal)))
            .Select(x => (x.m, x.mass, x.mass * x.m.RelativeCostPerKg))
            .OrderBy(x => x.mass)];
    }
}

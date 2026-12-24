using System.Numerics;
using Automotive.Net.Components;
using Automotive.Net.Core;
using Automotive.Net.Units;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Design;

/// <summary>An indexed triangle mesh in metres. Y is up, +X points forward and +Z to the right.</summary>
public sealed record MeshData(Vector3[] Positions, int[] Indices)
{
    public (Vector3 Min, Vector3 Max) Bounds => Positions.Length == 0 ? default
        : (Positions.Aggregate(Vector3.Min), Positions.Aggregate(Vector3.Max));

    /// <summary>Signed volume; positive when a closed mesh is wound outward.</summary>
    public double Volume()
    {
        double v = 0;
        for (int i = 0; i < Indices.Length; i += 3)
            v += Vector3.Dot(Positions[Indices[i]], Vector3.Cross(Positions[Indices[i + 1]], Positions[Indices[i + 2]]));
        return v / 6;
    }
}

/// <summary>A cross-section of the body at one longitudinal station.</summary>
/// <param name="X">Station, metres forward of the vehicle centre.</param>
/// <param name="Round">Corner roundness: 2 is an ellipse, larger values approach a rectangle.</param>
public readonly record struct BodySection(double X, double Bottom, double Top, double HalfWidth, double Round);

/// <summary>Where a wheel sits and how large it is.</summary>
public sealed record WheelPlacement(Vector3 Center, double Radius, double Width, bool Steered);

/// <summary>Exterior geometry derived from a <see cref="VehicleDefinition"/>.</summary>
public sealed record VehicleGeometry(MeshData Body, MeshData Greenhouse, IReadOnlyList<WheelPlacement> Wheels);

/// <summary>
/// Builds simplified exterior surfaces from the vehicle dimensions. The shapes suit packaging studies,
/// visualisation and collision proxies; they are not class-A surfaces.
/// </summary>
public static class VehicleGeometryBuilder
{
    private const int RingPoints = 36;

    public static VehicleGeometry Build(VehicleDefinition vehicle)
    {
        var d = vehicle.Dimensions;
        double l = d.OverallLength.Meters, w = d.Width.Meters / 2, h = d.Height.Meters, g = d.GroundClearance.Meters;
        double r = vehicle.Tires.RollingRadius.Meters;
        double front = d.Wheelbase.Meters / 2 + (l - d.Wheelbase.Meters) * (vehicle.Category is VehicleCategory.Bus ? -0.02 : 0.03), rear = front - d.Wheelbase.Meters;
        double tireWidth = vehicle.IsTwoWheeler ? 0.12 : Math.Clamp(w * 0.24, 0.17, 0.30);

        WheelPlacement[] wheels = vehicle.IsTwoWheeler
            ? [Wheel(front, 0, true), Wheel(rear, 0, false)]
            : [Wheel(front, -1, true), Wheel(front, 1, true), Wheel(rear, -1, false), Wheel(rear, 1, false)];

        BodySection S(double x, double bottom, double top, double width, double round) => new(x * l, bottom, top, width * w, round);
        var (body, cabin) = vehicle.Category switch
        {
            VehicleCategory.Bus => (
                new[] { S(-.5, g + .15, h * .93, .93, 6), S(-.49, g + .02, h * .97, .99, 8), S(-.2, g, h, 1, 9), S(.3, g, h, 1, 9), S(.485, g + .02, h * .98, .99, 8), S(.5, g + .1, h * .92, .94, 6) },
                new[] { S(-.44, h * .42, h * .86, 1.006, 14), S(0, h * .42, h * .86, 1.006, 14), S(.47, h * .36, h * .88, 1.006, 14), S(.504, h * .36, h * .88, .95, 9) }),
            VehicleCategory.Truck => (
                new[] { S(-.5, r * 1.9, h, 1, 14), S(-.49, r * 1.9, h, 1, 14), S(.20, r * 1.9, h, 1, 14), S(.21, r * 1.9, h, 1, 14), S(.215, r * 1.2, h * .5, .45, 6), S(.245, r * 1.2, h * .5, .45, 6), S(.25, g, h * .84, .97, 8), S(.40, g, h * .86, .98, 8), S(.475, g, h * .60, .97, 7), S(.5, g + .08, h * .42, .93, 6) },
                new[] { S(.29, h * .53, h * .79, .99, 10), S(.41, h * .53, h * .79, .99, 10), S(.468, h * .53, h * .62, .93, 8) }),
            VehicleCategory.Motorcycle or VehicleCategory.Scooter => (
                new[] { S(-.44, h * .66, h * .72, .16, 3), S(-.28, h * .52, h * .73, .30, 3), S(-.08, g + .06, h * .70, .38, 3), S(.10, g + .04, h * .82, .44, 3), S(.24, h * .42, h * .92, .40, 3), S(.33, h * .60, h * .90, .22, 3) },
                new[] { S(.18, h * .88, h * .93, .28, 3), S(.25, h * .88, h, .26, 3), S(.30, h * .88, h * .92, .16, 3) }),
            VehicleCategory.Hatchback => (
                new[] { S(-.5, g + .22, h * .60, .80, 4), S(-.47, g + .05, h * .67, .94, 5), S(-.30, g, h * .68, 1, 5), S(.10, g, h * .66, 1, 5), S(.28, g, h * .62, .98, 5), S(.44, g + .02, h * .52, .90, 4), S(.5, g + .12, h * .42, .72, 4) },
                new[] { S(-.475, h * .62, h * .70, .80, 4), S(-.40, h * .60, h * .95, .76, 4), S(-.15, h * .60, h, .78, 4), S(.08, h * .60, h * .97, .77, 4), S(.30, h * .58, h * .64, .80, 4) }),
            VehicleCategory.Suv or VehicleCategory.OffRoad => (
                new[] { S(-.5, g + .22, h * .60, .84, 5), S(-.48, g + .05, h * .66, .96, 6), S(-.30, g, h * .67, 1, 6), S(.10, g, h * .66, 1, 6), S(.28, g, h * .64, .99, 6), S(.45, g + .03, h * .57, .94, 5), S(.5, g + .14, h * .47, .80, 4) },
                new[] { S(-.48, h * .62, h * .74, .82, 5), S(-.43, h * .60, h * .95, .80, 5), S(-.15, h * .60, h, .82, 5), S(.06, h * .60, h * .97, .81, 5), S(.23, h * .60, h * .66, .84, 5) }),
            _ => (
                new[] { S(-.5, g + .20, h * .55, .78, 4), S(-.47, g + .05, h * .65, .92, 5), S(-.30, g, h * .67, .99, 5), S(.08, g, h * .64, 1, 5), S(.26, g, h * .59, .98, 5), S(.44, g + .02, h * .48, .89, 4), S(.5, g + .12, h * .38, .70, 4) },
                new[] { S(-.36, h * .60, h * .67, .78, 4), S(-.22, h * .60, h * .95, .74, 4), S(-.06, h * .60, h, .76, 4), S(.06, h * .60, h * .96, .75, 4), S(.22, h * .57, h * .62, .80, 4) }),
        };
        return new(Loft(body), Loft(cabin), wheels);

        WheelPlacement Wheel(double x, int side, bool steered) =>
            new(new Vector3((float)x, (float)r, (float)(side * (w - tireWidth / 2))), r, tireWidth, steered);
    }

    /// <summary>Closed loft through superellipse sections, refined with Catmull-Rom interpolation between them.</summary>
    public static MeshData Loft(IReadOnlyList<BodySection> sections, int subdivisions = 6)
    {
        if (sections.Count < 2) throw new ArgumentException("A loft needs at least two sections.", nameof(sections));
        var fine = new List<BodySection>();
        for (int i = 0; i < sections.Count - 1; i++)
            for (int k = 0; k < subdivisions; k++) fine.Add(Interpolate(i, (double)k / subdivisions));
        fine.Add(sections[^1]);

        var positions = new Vector3[fine.Count * RingPoints + 2];
        for (int i = 0; i < fine.Count; i++)
        {
            var s = fine[i];
            double cy = (s.Bottom + s.Top) / 2, hy = (s.Top - s.Bottom) / 2;
            for (int j = 0; j < RingPoints; j++)
            {
                double a = 2 * Math.PI * j / RingPoints, c = Math.Cos(a), n = Math.Sin(a);
                positions[i * RingPoints + j] = new(
                    (float)s.X,
                    (float)(cy + hy * Math.Sign(c) * Math.Pow(Math.Abs(c), 2 / s.Round)),
                    (float)(s.HalfWidth * Math.Sign(n) * Math.Pow(Math.Abs(n), 2 / s.Round)));
            }
        }
        int tail = positions.Length - 2, nose = positions.Length - 1;
        positions[tail] = Center(fine[0]);
        positions[nose] = Center(fine[^1]);

        var indices = new List<int>((fine.Count - 1) * RingPoints * 6 + RingPoints * 6);
        for (int j = 0; j < RingPoints; j++)
        {
            int k = (j + 1) % RingPoints;
            for (int i = 0; i < fine.Count - 1; i++)
            {
                int a = i * RingPoints + j, b = i * RingPoints + k, c = a + RingPoints, e = b + RingPoints;
                indices.AddRange([a, b, c, b, e, c]);
            }
            int last = (fine.Count - 1) * RingPoints;
            indices.AddRange([tail, k, j, nose, last + j, last + k]);
        }
        return new(positions, [.. indices]);

        static Vector3 Center(BodySection s) => new((float)s.X, (float)((s.Bottom + s.Top) / 2), 0);

        BodySection Interpolate(int i, double t)
        {
            var p0 = sections[Math.Max(0, i - 1)]; var p1 = sections[i]; var p2 = sections[i + 1]; var p3 = sections[Math.Min(sections.Count - 1, i + 2)];
            // Monotone limiting keeps box-shaped bodies flat instead of letting the spline overshoot.
            double F(Func<BodySection, double> f)
            {
                double a = f(p1), b = f(p2);
                double v = 0.5 * (2 * a + (b - f(p0)) * t + (2 * f(p0) - 5 * a + 4 * b - f(p3)) * t * t + (3 * a - f(p0) - 3 * b + f(p3)) * t * t * t);
                return Math.Clamp(v, Math.Min(a, b), Math.Max(a, b));
            }
            return new(p1.X + (p2.X - p1.X) * t, F(s => s.Bottom), F(s => s.Top), F(s => s.HalfWidth), F(s => s.Round));
        }
    }
}

/// <summary>Front-view hardpoints of a double wishbone suspension, metres. Y is lateral (outboard positive), Z is up.</summary>
public sealed record DoubleWishboneGeometry(Vector2 UpperInner, Vector2 UpperOuter, Vector2 LowerInner, Vector2 LowerOuter, Vector2 ContactPatch)
{
    /// <summary>A typical passenger-car corner.</summary>
    public static DoubleWishboneGeometry Default { get; } = new(new(0.42f, 0.52f), new(0.68f, 0.56f), new(0.34f, 0.20f), new(0.73f, 0.18f), new(0.76f, 0f));
}

/// <summary>Suspension state at one wheel travel position.</summary>
/// <param name="TravelMm">Wheel travel; bump is positive.</param>
/// <param name="CamberDeg">Camber change from the design position; negative leans the wheel top inboard.</param>
/// <param name="RollCenterHeightMm">Height of the front-view roll centre above ground.</param>
/// <param name="TrackChangeMm">Lateral movement of the contact patch.</param>
public readonly record struct SuspensionState(double TravelMm, double CamberDeg, double RollCenterHeightMm, double TrackChangeMm);

/// <summary>Planar (front-view) kinematics of a double wishbone suspension.</summary>
public static class SuspensionKinematics
{
    public static IReadOnlyList<SuspensionState> Sweep(DoubleWishboneGeometry g, double minTravelMm = -80, double maxTravelMm = 80, int steps = 33)
    {
        var result = new SuspensionState[steps];
        for (int i = 0; i < steps; i++) result[i] = Solve(g, minTravelMm + (maxTravelMm - minTravelMm) * i / (steps - 1));
        return result;
    }

    /// <summary>Finds the lower-arm angle that gives the requested contact-patch height, then evaluates the linkage.</summary>
    public static SuspensionState Solve(DoubleWishboneGeometry g, double travelMm)
    {
        double lo = -1.0, hi = 1.0, target = g.ContactPatch.Y + travelMm / 1000;
        if (Height(lo) > target || Height(hi) < target) throw new ArgumentOutOfRangeException(nameof(travelMm), "The linkage cannot reach this travel.");
        for (int i = 0; i < 60; i++)
        {
            double mid = (lo + hi) / 2;
            if (Height(mid) < target) lo = mid; else hi = mid;
        }
        var (upper, lower, patch) = Pose(g, (lo + hi) / 2)!.Value;
        double design = Math.Atan2(g.UpperOuter.X - g.LowerOuter.X, g.UpperOuter.Y - g.LowerOuter.Y);
        double camber = Math.Atan2(upper.X - lower.X, upper.Y - lower.Y) - design;

        // The instant centre is where the arm lines cross; the roll centre is where the line from the contact
        // patch to the instant centre meets the vehicle centreline.
        double rollCenter = 0;
        Vector2 du = upper - g.UpperInner, dl = lower - g.LowerInner;
        double cross = (double)du.X * dl.Y - (double)du.Y * dl.X;
        if (Math.Abs(cross) > 1e-9)
        {
            var delta = g.LowerInner - g.UpperInner;
            double s = ((double)delta.X * dl.Y - (double)delta.Y * dl.X) / cross;
            double ix = g.UpperInner.X + s * du.X, iy = g.UpperInner.Y + s * du.Y;
            if (Math.Abs(ix - patch.X) > 1e-9) rollCenter = patch.Y + (iy - patch.Y) * (0 - patch.X) / (ix - patch.X);
        }
        // Heights are relative to the ground, which moves with the contact patch.
        return new(travelMm, camber * 180 / Math.PI, (rollCenter - patch.Y) * 1000, (patch.X - g.ContactPatch.X) * 1000);

        double Height(double angle) => Pose(g, angle)?.Patch.Y ?? (angle < 0 ? double.NegativeInfinity : double.PositiveInfinity);
    }

    private static (Vector2 Upper, Vector2 Lower, Vector2 Patch)? Pose(DoubleWishboneGeometry g, double rotation)
    {
        var lower = g.LowerInner + Rotate(g.LowerOuter - g.LowerInner, rotation);
        double r1 = Vector2.Distance(g.UpperInner, g.UpperOuter), r2 = Vector2.Distance(g.LowerOuter, g.UpperOuter);
        var d = lower - g.UpperInner;
        double dist = d.Length();
        if (dist > r1 + r2 || dist < Math.Abs(r1 - r2)) return null;
        double a = (r1 * r1 - r2 * r2 + dist * dist) / (2 * dist), h = Math.Sqrt(Math.Max(0, r1 * r1 - a * a));
        var mid = g.UpperInner + d * (float)(a / dist);
        var offset = new Vector2(-d.Y, d.X) * (float)(h / dist);
        var upper = (mid + offset).Y > (mid - offset).Y ? mid + offset : mid - offset;

        var k0 = g.UpperOuter - g.LowerOuter;
        var k1 = upper - lower;
        double turn = Math.Atan2(k1.Y, k1.X) - Math.Atan2(k0.Y, k0.X);
        return (upper, lower, lower + Rotate(g.ContactPatch - g.LowerOuter, turn));
    }

    private static Vector2 Rotate(Vector2 v, double a)
    {
        var (s, c) = Math.SinCos(a);
        return new((float)(v.X * c - v.Y * s), (float)(v.X * s + v.Y * c));
    }
}

/// <summary>Creates a first-estimate engineering BOM from a vehicle definition.</summary>
public static class VehicleBom
{
    // Mass share, material and cost per kilogram for the main systems of a unibody passenger vehicle.
    private static readonly (string Id, string Name, ComponentKind Kind, double Share, string? Material, decimal CostPerKg)[] Systems =
    [
        ("body", "Body in white", ComponentKind.Body, 0.27, "steel-dp780", 32_000),
        ("closures", "Doors and closures", ComponentKind.Body, 0.09, "steel-dc04", 38_000),
        ("suspension", "Suspension and subframes", ComponentKind.Suspension, 0.10, "steel-dp780", 45_000),
        ("brakes", "Brake system", ComponentKind.Brake, 0.05, "iron-gjl250", 60_000),
        ("steering", "Steering system", ComponentKind.Steering, 0.025, null, 95_000),
        ("interior", "Interior and seats", ComponentKind.Interior, 0.15, null, 85_000),
        ("electrical", "Wiring and electronics", ComponentKind.Electrical, 0.05, null, 210_000),
        ("wheels", "Wheels and tyres", ComponentKind.Wheel, 0.065, "al-a356-t6", 55_000),
    ];

    public const string RootId = "vehicle";

    public static BillOfMaterials Create(VehicleDefinition v)
    {
        var bom = new BillOfMaterials().Add(new() { Id = RootId, Name = v.DisplayName, Kind = ComponentKind.Other });
        double curb = v.Mass.Curb.Kilograms, used = 0;
        void Add(string id, string name, ComponentKind kind, double kg, string? material, decimal costPerKg)
        {
            used += kg;
            bom.Add(new() { Id = id, Name = name, Kind = kind, Mass = Mass.FromKilograms(kg), MaterialId = material, UnitCost = Money.Idr((decimal)kg * costPerKg).Rounded() });
            bom.Link(RootId, id);
        }
        if (v.Engine is { } e)
        {
            // Engine mass correlates well with displacement; about 80 kg per litre plus a fixed part.
            double litres = e.Cylinders * Math.PI / 4 * Math.Pow(e.Bore.Meters, 2) * e.Stroke.Meters * 1000;
            Add("engine", $"Engine {e.Code}", ComponentKind.Engine, Math.Min(35 + 55 * litres, curb * 0.15), "al-a356-t6", 110_000);
            Add("gearbox", "Transmission", ComponentKind.Transmission, curb * 0.045, "al-a356-t6", 120_000);
        }
        if (v.Battery is { } b) Add("battery", $"{b.Chemistry} battery pack", ComponentKind.Battery, b.PackMass.Kilograms, null, 260_000);
        if (v.Motor is { } m) Add("motor", $"{m.Type} drive unit", ComponentKind.Motor, m.PeakPower.Kilowatts * 0.55, null, 180_000);
        // The shares describe a combustion car. A heavy battery leaves less for the rest, so they shrink to fit.
        double scale = Math.Min(1, (curb - used) * 0.95 / (curb * Systems.Sum(s => s.Share)));
        foreach (var s in Systems) Add(s.Id, s.Name, s.Kind, s.Share * curb * scale, s.Material, s.CostPerKg);
        if (curb - used > 0) Add("other", "Fluids, glazing and trim", ComponentKind.Other, curb - used, null, 40_000);
        return bom;
    }
}

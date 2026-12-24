using System.Numerics;
using Automotive.Net.Design;
using Automotive.Net.Manufacturing.Robotics;
using Automotive.Net.Signals;
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

namespace Automotive.Net.Visualization;

/// <summary>Materials shared by the built-in scenes.</summary>
public static class ScenePalette
{
    public const uint Teal = 0x0E7C86, Marker = 0xF2B705, Ink = 0x14211F;
    public static SceneMaterial Paint(uint color) => new(color, 0.35f, 0.32f);
    public static SceneMaterial Glass { get; } = new(0x1B2A30, 0.1f, 0.12f);
    public static SceneMaterial Rubber { get; } = new(0x202423, 0, 0.92f);
    public static SceneMaterial Alloy { get; } = new(0xB9C2C2, 0.8f, 0.35f);
    public static SceneMaterial Asphalt { get; } = new(0x59625F, 0, 0.95f);
    public static SceneMaterial Floor { get; } = new(0xC9D2CF, 0, 0.9f);
    public static SceneMaterial LaneMark { get; } = new(0xF4F6F3, 0, 0.8f);
    public static SceneMaterial Cone { get; } = new(0xE8590C, 0, 0.6f);
    public static SceneMaterial MarkerYellow { get; } = new(Marker, 0, 0.45f);
    public static SceneMaterial MarkerBlack { get; } = new(Ink, 0, 0.45f);
}

/// <summary>Scenes built from domain objects.</summary>
public static class SceneBuilder
{
    /// <summary>The vehicle on a floor, with its centre of gravity marked.</summary>
    public static SceneModel Vehicle(VehicleDefinition vehicle, uint paint = ScenePalette.Teal, bool showCenterOfGravity = true)
    {
        float length = (float)vehicle.Dimensions.OverallLength.Meters, height = (float)vehicle.Dimensions.Height.Meters;
        return new([Floor(length * 1.5f), VehicleNode(vehicle, paint, showCenterOfGravity)], new(new(0, height * 0.42f, 0), length * 1.55f, 38, 14));
    }

    /// <summary>Vehicle node with body, glass and wheels. Origin: ground level at the middle of the vehicle.</summary>
    public static SceneNode VehicleNode(VehicleDefinition vehicle, uint paint, bool showCenterOfGravity = false, NodeTrack? track = null, NodeTrack? spin = null, NodeTrack? steer = null, string name = "vehicle")
    {
        var g = VehicleGeometryBuilder.Build(vehicle);
        var bodyMaterial = ScenePalette.Paint(paint);
        var node = new SceneNode(name)
        {
            Track = track,
            Children =
            {
                new("body") { Shape = MeshShape.From(g.Body), Material = bodyMaterial },
                new("glass") { Shape = MeshShape.From(g.Greenhouse), Material = ScenePalette.Glass },
            },
        };
        for (int i = 0; i < g.Wheels.Count; i++)
        {
            var w = g.Wheels[i];
            if (!vehicle.IsTwoWheeler) // dark wheel arch around the tyre, flush with the flank
                node.Children.Add(new("arch") { Shape = new CylinderShape((float)w.Radius * 1.16f, (float)w.Radius * 1.16f, (float)w.Width * 1.02f), Material = ScenePalette.Rubber, Position = w.Center with { Y = w.Center.Y * 1.03f, Z = w.Center.Z * 0.975f }, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2) });
            node.Children.Add(new($"wheel{i}") { Position = w.Center, Track = w.Steered ? steer : null, Children = { Wheel(w, spin) } });
        }
        if (showCenterOfGravity)
        {
            float height = (float)vehicle.Dimensions.Height.Meters, half = (float)vehicle.Dimensions.Width.Meters / 2;
            double front = g.Wheels[0].Center.X, rear = front - vehicle.Dimensions.Wheelbase.Meters;
            float x = (float)(rear + vehicle.Mass.FrontWeightFraction * (front - rear)), y = (float)vehicle.Mass.CenterOfGravityHeight.Meters;
            float r = Math.Clamp(height * 0.075f, 0.07f, 0.16f);
            // The mark sits on both flanks at the height and station of the centre of gravity, as on a crash-test car.
            float z = vehicle.IsTwoWheeler ? half * 0.5f : half * 1.01f;
            node.Children.Add(CenterOfGravityDisc("cg right", new(x, y, z), r, 1));
            node.Children.Add(CenterOfGravityDisc("cg left", new(x, y, -z), r, -1));
        }
        return node;
    }

    private static SceneNode Wheel(WheelPlacement w, NodeTrack? spin)
    {
        float r = (float)w.Radius, width = (float)w.Width;
        var axis = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);
        var wheel = new SceneNode("spin")
        {
            Track = spin,
            Children =
            {
                new("tire") { Shape = new CylinderShape(r, r, width), Material = ScenePalette.Rubber, Rotation = axis },
                new("rim") { Shape = new CylinderShape(r * 0.66f, r * 0.66f, width * 1.03f), Material = ScenePalette.Alloy, Rotation = axis },
                new("hub") { Shape = new CylinderShape(r * 0.16f, r * 0.16f, width * 1.12f), Material = ScenePalette.MarkerBlack, Rotation = axis },
            },
        };
        for (int i = 0; i < 5; i++) // gaps between the spokes
        {
            float a = i * MathF.Tau / 5;
            wheel.Children.Add(new("gap")
            {
                Shape = new CylinderShape(r * 0.13f, r * 0.13f, width * 1.05f), Material = ScenePalette.MarkerBlack, Rotation = axis,
                Position = new(MathF.Cos(a) * r * 0.42f, MathF.Sin(a) * r * 0.42f, 0),
            });
        }
        return wheel;
    }

    /// <summary>The quartered disc that drawings and crash tests use for the centre of gravity.</summary>
    public static SceneNode CenterOfGravityDisc(string name, Vector3 center, float radius, int side)
    {
        var node = new SceneNode(name) { Position = center };
        for (int q = 0; q < 4; q++)
        {
            const int steps = 10;
            var p = new List<float> { 0, 0, 0 };
            for (int i = 0; i <= steps; i++) { float a = (q + (float)i / steps) * MathF.PI / 2; p.AddRange([MathF.Cos(a) * radius, MathF.Sin(a) * radius, 0]); }
            var index = new List<int>();
            for (int i = 1; i <= steps; i++) index.AddRange(side > 0 ? [0, i, i + 1] : [0, i + 1, i]);
            node.Children.Add(new("quarter") { Shape = new MeshShape([.. p], [.. index]), Material = q % 2 == 0 ? ScenePalette.MarkerYellow : ScenePalette.MarkerBlack });
        }
        return node;
    }

    public static SceneNode Floor(float radius) => new("floor") { Shape = new CylinderShape(radius, radius, 0.04f), Material = ScenePalette.Floor, Position = new(0, -0.02f, 0) };

    /// <summary>Plays back a simulation: road, driven path and the moving vehicle.</summary>
    /// <param name="cones">Mark the ISO 3888 double lane change course.</param>
    public static SceneModel Replay(VehicleDefinition vehicle, SimulationResult result, uint paint = ScenePalette.Teal, bool cones = false, double frameSeconds = 0.05)
    {
        TimeSeries S(string name) => result.Signals[name].Resample(frameSeconds);
        var x = S(SimulationSignals.X); var y = S(SimulationSignals.Y); var heading = S(SimulationSignals.Heading); var steering = S(SimulationSignals.Steering); var distance = S(SimulationSignals.Distance);
        int n = x.Count;
        var times = new float[n]; var position = new Vector3[n]; var rotation = new Quaternion[n]; var steer = new Quaternion[n]; var spin = new Quaternion[n];
        double start = n > 0 ? x.Times[0] : 0, radius = vehicle.Tires.RollingRadius.Meters;
        for (int i = 0; i < n; i++)
        {
            times[i] = (float)(x.Times[i] - start);
            position[i] = new((float)x.Values[i], 0, (float)-y.Values[i]);
            rotation[i] = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)heading.Values[i]);
            steer[i] = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)steering.Values[i]);
            // Reduced modulo one turn first: a float loses angle precision after a few kilometres.
            spin[i] = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)-Math.IEEERemainder(distance.Values[i] / radius, 2 * Math.PI));
        }
        float x0 = position.Length == 0 ? 0 : position.Min(p => p.X) - 25, x1 = position.Length == 0 ? 50 : position.Max(p => p.X) + 40, length = x1 - x0, middle = (x0 + x1) / 2;
        var nodes = new List<SceneNode>
        {
            new("ground") { Shape = new BoxShape(length + 60, 0.02f, 90), Material = ScenePalette.Floor, Position = new(middle, -0.04f, 0) },
            new("road") { Shape = new BoxShape(length, 0.02f, 11), Material = ScenePalette.Asphalt, Position = new(middle, -0.02f, -1.75f) },
            VehicleNode(vehicle, paint, false, new(times, position, rotation), new(times, [], spin), new(times, [], steer)),
        };
        if (cones)
            foreach (var (from, to, center, width) in new[] { (0f, 12f, 0f, 1.1f), (25.5f, 36.5f, 3.5f, 1.2f), (49f, 61f, 0f, 1.3f) })
                for (int i = 0; i < 5; i++)
                    foreach (int side in new[] { -1, 1 })
                        nodes.Add(new("cone")
                        {
                            Shape = new CylinderShape(0.03f, 0.17f, 0.7f), Material = ScenePalette.Cone,
                            Position = new(from + (to - from) * i / 4, 0.35f, -(center + side * ((float)vehicle.Dimensions.Width.Meters * width / 2 + 0.3f))),
                        });
        else
            for (float m = x0 + 4; m < Math.Min(x1, x0 + 1200); m += 9) // enough marks for a sense of speed, few enough to draw quickly
                nodes.Add(new("mark") { Shape = new BoxShape(3, 0.012f, 0.14f), Material = ScenePalette.LaneMark, Position = new(m, -0.004f, -1.75f) });
        if (n > 1) nodes.Add(new("path") { Shape = Ribbon(position, 0.09f), Material = new(ScenePalette.Marker, 0, 0.6f) });
        float size = (float)vehicle.Dimensions.OverallLength.Meters;
        return new(nodes, new(new(0, 0.7f, 0), size * 2.4f, 52, 17) { Follow = "vehicle" }, n > 0 ? times[^1] : 0);
    }

    private static MeshShape Ribbon(Vector3[] path, float half)
    {
        var points = new List<Vector3> { path[0] };
        foreach (var q in path) if (Vector3.DistanceSquared(points[^1], q) > 0.25f) points.Add(q);
        var p = new List<float>(); var index = new List<int>();
        for (int i = 0; i < points.Count; i++)
        {
            var forward = points[Math.Min(i + 1, points.Count - 1)] - points[Math.Max(i - 1, 0)];
            if (forward.LengthSquared() < 1e-9f) forward = Vector3.UnitX;
            var side = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY)) * half;
            foreach (var v in new[] { points[i] - side, points[i] + side }) p.AddRange([v.X, 0.004f, v.Z]);
            if (i > 0) { int k = i * 2; index.AddRange([k - 2, k - 1, k, k - 1, k + 1, k]); }
        }
        return new([.. p], [.. index]);
    }

    /// <summary>Robot cell with the arm moving along a trajectory. Robot coordinates (Z up) are converted to scene coordinates.</summary>
    public static SceneModel RobotCell(RobotArm arm, WeldCycle cycle, IReadOnlyList<SpotWeld> welds, double frameSeconds = 0.05)
    {
        static Vector3 Up(Vector3 v) => new(v.X, v.Z, -v.Y);
        int frames = Math.Max(2, (int)(cycle.Trajectory.Duration / frameSeconds) + 1);
        var times = new float[frames]; var joints = new Vector3[frames][];
        for (int i = 0; i < frames; i++)
        {
            double t = Math.Min(i * frameSeconds, cycle.Trajectory.Duration);
            times[i] = (float)t;
            joints[i] = [.. arm.LinkPositions(cycle.Trajectory.At(t)).Select(Up)];
        }
        var nodes = new List<SceneNode>
        {
            Floor(4.2f),
            new("pedestal") { Shape = new CylinderShape(0.26f, 0.38f, 0.45f), Material = ScenePalette.MarkerBlack, Position = new(0, 0.225f, 0) },
        };
        float[] radius = [0.17f, 0.12f, 0.12f, 0.09f, 0.08f, 0.05f];
        for (int k = 0; k < joints[0].Length - 1; k++)
        {
            float length = Vector3.Distance(joints[0][k], joints[0][k + 1]), r = radius[Math.Min(k, radius.Length - 1)];
            if (length > 0.01f)
                nodes.Add(new($"link{k}")
                {
                    Shape = new CylinderShape(r * 0.85f, r, length), Material = k == joints[0].Length - 2 ? ScenePalette.Alloy : ScenePalette.MarkerYellow,
                    Track = new(times, [.. joints.Select(j => (j[k] + j[k + 1]) / 2)], [.. joints.Select(j => FromUp(Vector3.Normalize(j[k + 1] - j[k])))]),
                });
            nodes.Add(new($"joint{k + 1}") { Shape = new SphereShape(r * 1.15f), Material = ScenePalette.MarkerBlack, Track = new(times, [.. joints.Select(j => j[k + 1])], []) });
        }
        // Clamped workpiece under the weld points.
        if (welds.Count > 0)
        {
            var points = welds.Select(w => Up(w.Pose.Position)).ToList();
            var min = points.Aggregate(Vector3.Min); var max = points.Aggregate(Vector3.Max);
            float top = min.Y - 0.012f;
            nodes.Add(new("panel") { Shape = new BoxShape(max.X - min.X + 0.4f, 0.03f, max.Z - min.Z + 0.4f), Material = ScenePalette.Alloy, Position = new((min.X + max.X) / 2, top - 0.015f, (min.Z + max.Z) / 2) });
            nodes.Add(new("fixture") { Shape = new BoxShape((max.X - min.X) * 0.6f + 0.2f, Math.Max(0.05f, top - 0.03f), (max.Z - min.Z) * 0.6f + 0.2f), Material = ScenePalette.Paint(ScenePalette.Teal), Position = new((min.X + max.X) / 2, (top - 0.03f) / 2, (min.Z + max.Z) / 2) });
            foreach (var (w, p) in welds.Zip(points))
                nodes.Add(new($"weld {w.Id}") { Shape = new CylinderShape(0.022f, 0.022f, 0.012f), Material = cycle.Unreachable.Contains(w.Id) ? ScenePalette.MarkerBlack : ScenePalette.Cone, Position = p });
        }
        return new(nodes, new(new(0.7f, 0.9f, 0), 5.2f, 40, 20), cycle.Trajectory.Duration);
    }

    /// <summary>Rotation that turns +Y onto a direction.</summary>
    private static Quaternion FromUp(Vector3 d)
    {
        float dot = Vector3.Dot(Vector3.UnitY, d);
        if (dot < -0.9999f) return Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI);
        return Quaternion.Normalize(new(Vector3.Cross(Vector3.UnitY, d), 1 + dot));
    }

    /// <summary>Assembly line: one bay per station, with a load column as tall as the station's share of the takt time.</summary>
    /// <param name="stations">Seconds of work per station.</param>
    public static SceneModel AssemblyLine(VehicleDefinition vehicle, IReadOnlyList<double> stations, double taktSeconds, double playbackSecondsPerTakt = 3)
    {
        float pitch = (float)vehicle.Dimensions.OverallLength.Meters + 1.6f, width = (float)vehicle.Dimensions.Width.Meters, total = pitch * stations.Count;
        float at(int i) => (i - (stations.Count - 1) / 2f) * pitch;
        var nodes = new List<SceneNode>
        {
            new("floor") { Shape = new BoxShape(total + 6, 0.04f, 9), Material = ScenePalette.Floor, Position = new(0, -0.14f, 0) },
            new("conveyor") { Shape = new BoxShape(total + 3, 0.12f, width + 0.5f), Material = ScenePalette.Asphalt, Position = new(0, -0.06f, 0) },
        };
        for (int i = 0; i < stations.Count; i++)
        {
            float share = (float)Math.Clamp(stations[i] / taktSeconds, 0.02, 1.3), z = width / 2 + 1.1f;
            nodes.Add(new($"station {i + 1}") { Shape = new BoxShape(0.4f, 2.2f, 0.4f), Material = new(0xFFFFFF, 0, 0.4f, 0.25f), Position = new(at(i), 1.0f, -z) });
            nodes.Add(new($"load {i + 1}") { Shape = new BoxShape(0.3f, 2.2f * share, 0.3f), Material = share > 1 ? ScenePalette.Cone : ScenePalette.Paint(ScenePalette.Teal), Position = new(at(i), -0.1f + 1.1f * share, -z) });
        }
        // Cars move one bay per takt; the first quarter of each takt is transfer.
        double duration = playbackSecondsPerTakt;
        for (int i = 0; i < stations.Count; i++)
        {
            float from = at(i) - pitch, to = at(i);
            var track = new NodeTrack([0, (float)(duration * 0.25), (float)duration], [new(from, 0, 0), new(to, 0, 0), new(to, 0, 0)], []);
            nodes.Add(VehicleNode(vehicle, i % 3 == 1 ? 0xD9DEDC : i % 3 == 2 ? 0xF2B705u : ScenePalette.Teal, false, track, name: $"car {i + 1}"));
        }
        return new(nodes, new(new(0, 0.6f, 0), Math.Max(12, total * 0.8f), 30, 24), duration);
    }
}

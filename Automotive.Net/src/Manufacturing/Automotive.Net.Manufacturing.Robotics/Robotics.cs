using System.Numerics;

namespace Automotive.Net.Manufacturing.Robotics;

/// <summary>A revolute joint in standard Denavit–Hartenberg form. Lengths in metres, angles in radians.</summary>
public sealed record DhJoint(double A, double Alpha, double D, double ThetaOffset, double Min, double Max, double MaxSpeed, double MaxAcceleration);

/// <summary>Tool pose. The rotation maps tool axes to the robot base (Z up).</summary>
public readonly record struct Pose(Vector3 Position, Quaternion Rotation)
{
    /// <summary>Tool pointing straight down, as used for spot welding on a horizontal surface.</summary>
    public static Pose Down(double x, double y, double z) => new(new((float)x, (float)y, (float)z), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI));
}

/// <summary>Serial robot arm with forward and numerical inverse kinematics.</summary>
public sealed class RobotArm(string name, IReadOnlyList<DhJoint> joints)
{
    public string Name { get; } = name;
    public IReadOnlyList<DhJoint> Joints { get; } = joints;

    /// <summary>Generic six-axis industrial robot, 2.7 m reach class, for body-shop work.</summary>
    public static RobotArm Industrial { get; } = new("GR-210",
    [
        J(0.35, -90, 0.75, 0, 185, 120), J(1.15, 0, 0, -90, 80, 115), J(0.05, -90, 0, 0, 155, 112),
        J(0, 90, 1.20, 0, 350, 179), J(0, -90, 0, 0, 122, 172), J(0, 0, 0.215, 0, 350, 219),
    ]);

    private static DhJoint J(double a, double alpha, double d, double theta, double limit, double speed)
    {
        const double r = Math.PI / 180;
        return new(a, alpha * r, d, theta * r, -limit * r, limit * r, speed * r, speed * r * 2.5);
    }

    /// <summary>Origin of every link frame, starting with the base and ending with the tool flange.</summary>
    public Vector3[] LinkPositions(ReadOnlySpan<double> q)
    {
        var result = new Vector3[Joints.Count + 1];
        var frames = Frames(q);
        for (int i = 0; i < frames.Length; i++) result[i] = new((float)frames[i][3], (float)frames[i][7], (float)frames[i][11]);
        return result;
    }

    public Pose Forward(ReadOnlySpan<double> q)
    {
        var t = Frames(q)[^1];
        // System.Numerics matrices use row vectors, so the rotation is transposed here.
        var m = new Matrix4x4((float)t[0], (float)t[4], (float)t[8], 0, (float)t[1], (float)t[5], (float)t[9], 0, (float)t[2], (float)t[6], (float)t[10], 0, 0, 0, 0, 1);
        return new(new((float)t[3], (float)t[7], (float)t[11]), Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m)));
    }

    /// <summary>Damped least-squares inverse kinematics with restarts. Returns null when the pose is out of reach.</summary>
    /// <param name="seed">Start configuration; use the previous solution for smooth paths.</param>
    public double[]? Inverse(Pose target, ReadOnlySpan<double> seed, double tolerance = 1e-4)
    {
        var random = new Random(12345);
        int n = Joints.Count;
        var q = seed.ToArray();
        Span<double> e = stackalloc double[6];
        for (int attempt = 0; attempt < 12; attempt++)
        {
            if (attempt > 0)
                for (int i = 0; i < n; i++) q[i] = Joints[i].Min + random.NextDouble() * (Joints[i].Max - Joints[i].Min);
            for (int iteration = 0; iteration < 150; iteration++)
            {
                var frames = Frames(q);
                double error = Error(frames[^1], target, e);
                if (error < tolerance) return q;
                var jacobian = Jacobian(frames);
                double lambda = Math.Min(0.05, error * 0.05) + 1e-5;
                var dq = SolveDamped(jacobian, e, n, lambda);
                double largest = dq.Max(Math.Abs), scale = largest > 0.4 ? 0.4 / largest : 1;
                for (int i = 0; i < n; i++) q[i] = Math.Clamp(q[i] + dq[i] * scale, Joints[i].Min, Joints[i].Max);
            }
        }
        return null;
    }

    private double[][] Frames(ReadOnlySpan<double> q)
    {
        if (q.Length != Joints.Count) throw new ArgumentException($"{Name} has {Joints.Count} joints, got {q.Length} values.");
        var frames = new double[Joints.Count + 1][];
        frames[0] = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0];
        for (int i = 0; i < Joints.Count; i++)
        {
            var j = Joints[i];
            var (st, ct) = Math.SinCos(q[i] + j.ThetaOffset);
            var (sa, ca) = Math.SinCos(j.Alpha);
            double[] l = [ct, -st * ca, st * sa, j.A * ct, st, ct * ca, -ct * sa, j.A * st, 0, sa, ca, j.D], p = frames[i], r = new double[12];
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 4; col++)
                    r[row * 4 + col] = p[row * 4] * l[col] + p[row * 4 + 1] * l[4 + col] + p[row * 4 + 2] * l[8 + col] + (col == 3 ? p[row * 4 + 3] : 0);
            frames[i + 1] = r;
        }
        return frames;
    }

    private static double Error(double[] t, Pose target, Span<double> e)
    {
        e[0] = target.Position.X - t[3]; e[1] = target.Position.Y - t[7]; e[2] = target.Position.Z - t[11];
        // Orientation error is half the sum of cross products between current and target axes, extended for angles near 180°.
        Span<double> cross = stackalloc double[3];
        double trace = 0;
        for (int c = 0; c < 3; c++)
        {
            var axis = Vector3.Transform(c == 0 ? Vector3.UnitX : c == 1 ? Vector3.UnitY : Vector3.UnitZ, target.Rotation);
            double x = t[c], y = t[4 + c], z = t[8 + c];
            cross[0] += y * axis.Z - z * axis.Y; cross[1] += z * axis.X - x * axis.Z; cross[2] += x * axis.Y - y * axis.X;
            trace += x * axis.X + y * axis.Y + z * axis.Z;
        }
        double norm = Math.Sqrt(cross[0] * cross[0] + cross[1] * cross[1] + cross[2] * cross[2]);
        double angle = Math.Atan2(norm, trace - 1);
        double k = norm > 1e-9 ? angle / norm : 0.5;
        for (int i = 0; i < 3; i++) e[3 + i] = cross[i] * k;
        if (norm <= 1e-9 && trace < 0) e[3] = Math.PI; // exactly opposite: rotate about any axis to leave the singularity
        double sum = 0;
        foreach (var v in e) sum += v * v;
        return Math.Sqrt(sum);
    }

    private double[,] Jacobian(double[][] f)
    {
        int n = Joints.Count;
        var j = new double[6, n];
        var end = f[n];
        for (int i = 0; i < n; i++)
        {
            double zx = f[i][2], zy = f[i][6], zz = f[i][10], px = end[3] - f[i][3], py = end[7] - f[i][7], pz = end[11] - f[i][11];
            j[0, i] = zy * pz - zz * py; j[1, i] = zz * px - zx * pz; j[2, i] = zx * py - zy * px;
            j[3, i] = zx; j[4, i] = zy; j[5, i] = zz;
        }
        return j;
    }

    // dq = Jᵀ (J Jᵀ + λ² I)⁻¹ e
    private static double[] SolveDamped(double[,] j, ReadOnlySpan<double> e, int n, double lambda)
    {
        var a = new double[6, 7];
        for (int r = 0; r < 6; r++)
        {
            for (int c = 0; c < 6; c++)
                for (int k = 0; k < n; k++) a[r, c] += j[r, k] * j[c, k];
            a[r, r] += lambda * lambda;
            a[r, 6] = e[r];
        }
        for (int p = 0; p < 6; p++)
        {
            int best = p;
            for (int r = p + 1; r < 6; r++) if (Math.Abs(a[r, p]) > Math.Abs(a[best, p])) best = r;
            if (best != p) for (int c = 0; c < 7; c++) (a[p, c], a[best, c]) = (a[best, c], a[p, c]);
            for (int r = 0; r < 6; r++)
            {
                if (r == p) continue;
                double factor = a[r, p] / a[p, p];
                for (int c = p; c < 7; c++) a[r, c] -= factor * a[p, c];
            }
        }
        var dq = new double[n];
        for (int k = 0; k < n; k++)
            for (int r = 0; r < 6; r++) dq[k] += j[r, k] * a[r, 6] / a[r, r];
        return dq;
    }
}

/// <summary>Joint positions sampled over time.</summary>
public sealed record JointTrajectory(double[] Time, double[][] Positions)
{
    public double Duration => Time[^1];

    public double[] At(double t)
    {
        int i = Array.BinarySearch(Time, t);
        if (i >= 0) return Positions[i];
        i = ~i;
        if (i == 0) return Positions[0];
        if (i == Time.Length) return Positions[^1];
        double f = (t - Time[i - 1]) / (Time[i] - Time[i - 1]);
        return [.. Positions[i - 1].Zip(Positions[i], (a, b) => a + (b - a) * f)];
    }
}

/// <summary>Synchronised trapezoidal joint motions.</summary>
public static class TrajectoryPlanner
{
    /// <summary>Moves through waypoints, stopping at each and staying there for <paramref name="dwellSeconds"/>.</summary>
    public static JointTrajectory Plan(RobotArm arm, IReadOnlyList<double[]> waypoints, double dwellSeconds = 0, double sampleSeconds = 0.02, double speedScale = 1)
    {
        if (waypoints.Count == 0) throw new ArgumentException("At least one waypoint is required.", nameof(waypoints));
        var time = new List<double> { 0 };
        var positions = new List<double[]> { waypoints[0] };
        double now = 0;
        for (int s = 1; s < waypoints.Count; s++)
        {
            var (from, to) = (waypoints[s - 1], waypoints[s]);
            double duration = 0;
            for (int j = 0; j < from.Length; j++)
                duration = Math.Max(duration, MinimumTime(Math.Abs(to[j] - from[j]), arm.Joints[j].MaxSpeed * speedScale, arm.Joints[j].MaxAcceleration * speedScale * speedScale));
            if (duration > 0)
            {
                int n = Math.Max(2, (int)Math.Ceiling(duration / sampleSeconds));
                for (int k = 1; k <= n; k++)
                {
                    double f = Blend((double)k / n);
                    time.Add(now + duration * k / n);
                    positions.Add([.. from.Zip(to, (a, b) => a + (b - a) * f)]);
                }
                now += duration;
            }
            if (dwellSeconds > 0)
            {
                now += dwellSeconds;
                time.Add(now);
                positions.Add(to);
            }
        }
        return new([.. time], [.. positions]);
    }

    // One-third trapezoid: accelerate, cruise and brake for a third of the time each. Peak speed is 1.5 and
    // peak acceleration 4.5 times the average, which fixes the shortest admissible duration below.
    private static double Blend(double u) => u < 1.0 / 3 ? 2.25 * u * u : u > 2.0 / 3 ? 1 - 2.25 * (1 - u) * (1 - u) : 1.5 * u - 0.25;

    private static double MinimumTime(double distance, double speed, double acceleration) => Math.Max(1.5 * distance / speed, Math.Sqrt(4.5 * distance / acceleration));
}

/// <summary>A spot weld with its process parameters.</summary>
public sealed record SpotWeld(string Id, Pose Pose, double CurrentKa = 9.5, double ForceKn = 2.8, double WeldMs = 280);

public sealed record WeldCycle(JointTrajectory Trajectory, IReadOnlyList<string> Sequence, IReadOnlyList<string> Unreachable, double CycleSeconds, double WeldEnergyKj);

/// <summary>Plans the order and motion for a set of spot welds.</summary>
public static class WeldPlanner
{
    public static readonly double[] Home = [0, -0.35, 0.35, 0, 1.2, 0];

    public static WeldCycle Plan(RobotArm arm, IReadOnlyList<SpotWeld> welds, double approachMeters = 0.12)
    {
        var solutions = new List<(SpotWeld Weld, double[] Approach, double[] Contact)>();
        var unreachable = new List<string>();
        var seed = Home;
        foreach (var w in welds)
        {
            // The tool Z axis points at the sheet, so the approach point is behind it.
            var back = Vector3.Transform(-Vector3.UnitZ, w.Pose.Rotation) * (float)approachMeters;
            if (arm.Inverse(w.Pose with { Position = w.Pose.Position + back }, seed) is { } approach && arm.Inverse(w.Pose, approach) is { } contact)
            {
                solutions.Add((w, approach, contact));
                seed = approach;
            }
            else unreachable.Add(w.Id);
        }
        // Nearest neighbour by joint travel time.
        var path = new List<double[]> { Home };
        var sequence = new List<string>();
        var current = Home;
        while (solutions.Count > 0)
        {
            var next = solutions.MinBy(s => Travel(arm, current, s.Approach));
            solutions.Remove(next);
            path.AddRange([next.Approach, next.Contact, next.Approach]);
            sequence.Add(next.Weld.Id);
            current = next.Approach;
        }
        path.Add(Home);
        var trajectory = TrajectoryPlanner.Plan(arm, path);
        double weldSeconds = welds.Where(w => sequence.Contains(w.Id)).Sum(w => w.WeldMs / 1000 + 0.35); // squeeze and hold time
        double energy = welds.Where(w => sequence.Contains(w.Id)).Sum(w => w.CurrentKa * w.CurrentKa * 1e6 * 110e-6 * w.WeldMs / 1000) / 1000;
        return new(trajectory, sequence, unreachable, trajectory.Duration + weldSeconds, energy);
    }

    private static double Travel(RobotArm arm, double[] a, double[] b) => a.Select((x, i) => Math.Abs(x - b[i]) / arm.Joints[i].MaxSpeed).Max();
}

/// <summary>Publishes robot motion to a controller or simulator.</summary>
public interface IRobotLink : IAsyncDisposable
{
    bool IsSimulated { get; }
    ValueTask ExecuteAsync(OperationContext context, RobotArm arm, JointTrajectory trajectory, CancellationToken cancellationToken = default);
}

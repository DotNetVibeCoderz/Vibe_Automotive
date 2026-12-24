using Automotive.Net.Core;
using Automotive.Net.Manufacturing.Robotics;
using JointTrajectory = ROS2.Net.Msgs.TrajectoryMsgs.JointTrajectory;
using ROS2.Net;
using ROS2.Net.Msgs.BuiltinInterfaces;
using ROS2.Net.Msgs.TrajectoryMsgs;

namespace Automotive.Net.Adapters.ROS2;

/// <summary>Publishes robot trajectories as <c>trajectory_msgs/JointTrajectory</c>, the input of ros2_control controllers.</summary>
public sealed class Ros2RobotLink : IRobotLink
{
    private readonly Ros2Context _context;
    private readonly Publisher<JointTrajectory> _publisher;
    private readonly ISafetyPolicy _safety;
    private readonly IAuditTrail? _audit;

    private Ros2RobotLink(Ros2Context context, Publisher<JointTrajectory> publisher, bool simulated, ISafetyPolicy? safety, IAuditTrail? audit) =>
        (_context, _publisher, IsSimulated, _safety, _audit) = (context, publisher, simulated, safety ?? DefaultSafetyPolicy.Instance, audit);

    public bool IsSimulated { get; }

    /// <param name="context">Default: an in-process context that reaches no network and no robot.</param>
    /// <param name="simulated">Set to false when a real controller listens to the topic.</param>
    public static async Task<Ros2RobotLink> CreateAsync(string topic = "joint_trajectory_controller/joint_trajectory", Ros2Context? context = null, bool simulated = true, ISafetyPolicy? safety = null, IAuditTrail? audit = null, CancellationToken cancellationToken = default)
    {
        if (context is null && !simulated) throw new ArgumentException("A real robot needs an explicit ROS 2 context.", nameof(context));
        var c = context ?? await Ros2Context.CreateAsync(new Ros2ContextOptions(), cancellationToken).ConfigureAwait(false);
        return new(c, c.CreateNode("automotive_net_robot").CreatePublisher<JointTrajectory>(topic), simulated, safety, audit);
    }

    public Ros2Context Context => _context;

    /// <exception cref="OperationNotPermittedException">A real robot needs an authorised engineering context.</exception>
    public ValueTask ExecuteAsync(OperationContext context, RobotArm arm, Manufacturing.Robotics.JointTrajectory trajectory, CancellationToken cancellationToken = default)
    {
        if (!IsSimulated && context.Mode == OperationMode.Simulation) throw new OperationNotPermittedException(VehicleAction.Actuate, context.Mode, "A simulation context cannot move a real robot.");
        _safety.Demand(context, VehicleAction.Actuate, arm.Name, _audit);
        cancellationToken.ThrowIfCancellationRequested();
        _publisher.Publish(ToMessage(arm, trajectory));
        return ValueTask.CompletedTask;
    }

    public static JointTrajectory ToMessage(RobotArm arm, Manufacturing.Robotics.JointTrajectory trajectory) => new()
    {
        JointNames = [.. Enumerable.Range(1, arm.Joints.Count).Select(i => $"joint_{i}")],
        Points = [.. trajectory.Time.Select((t, i) => new JointTrajectoryPoint
        {
            Positions = trajectory.Positions[i],
            TimeFromStart = new Duration { Sec = (int)t, Nanosec = (uint)Math.Round((t - Math.Floor(t)) * 1e9) },
        })],
    };

    public ValueTask DisposeAsync() => _context.DisposeAsync();
}

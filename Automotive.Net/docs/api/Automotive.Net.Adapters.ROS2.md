# Automotive.Net.Adapters.ROS2

[All packages](README.md)

## Ros2RobotLink

`class` in `Automotive.Net.Adapters.ROS2`

Publishes robot trajectories as `trajectory_msgs/JointTrajectory`, the input of ros2_control controllers.

| Member | Description |
|---|---|
| `bool IsSimulated` |  |
| `Ros2Context Context` |  |
| `Task<Ros2RobotLink> CreateAsync(string topic = "joint_trajectory_controller/joint_trajectory", Ros2Context context = default, bool simulated = true, ISafetyPolicy safety = default, IAuditTrail audit = default, CancellationToken cancellationToken = default)` |  |
| `ValueTask ExecuteAsync(OperationContext context, RobotArm arm, JointTrajectory trajectory, CancellationToken cancellationToken = default)` |  |
| `JointTrajectory ToMessage(RobotArm arm, JointTrajectory trajectory)` |  |
| `ValueTask DisposeAsync()` |  |

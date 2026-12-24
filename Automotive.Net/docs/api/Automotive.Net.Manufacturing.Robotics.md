# Automotive.Net.Manufacturing.Robotics

[All packages](README.md)

## DhJoint

`record` in `Automotive.Net.Manufacturing.Robotics`

A revolute joint in standard Denavit–Hartenberg form. Lengths in metres, angles in radians.

| Member | Description |
|---|---|
| `new DhJoint(double A, double Alpha, double D, double ThetaOffset, double Min, double Max, double MaxSpeed, double MaxAcceleration)` | A revolute joint in standard Denavit–Hartenberg form. Lengths in metres, angles in radians. |
| `double A` |  |
| `double Alpha` |  |
| `double D` |  |
| `double ThetaOffset` |  |
| `double Min` |  |
| `double Max` |  |
| `double MaxSpeed` |  |
| `double MaxAcceleration` |  |

## IRobotLink

`interface` in `Automotive.Net.Manufacturing.Robotics`

Publishes robot motion to a controller or simulator.

| Member | Description |
|---|---|
| `bool IsSimulated` |  |
| `ValueTask ExecuteAsync(OperationContext context, RobotArm arm, JointTrajectory trajectory, CancellationToken cancellationToken = default)` |  |

## JointTrajectory

`record` in `Automotive.Net.Manufacturing.Robotics`

Joint positions sampled over time.

| Member | Description |
|---|---|
| `new JointTrajectory(double[] Time, double[][] Positions)` | Joint positions sampled over time. |
| `double[] Time` |  |
| `double[][] Positions` |  |
| `double Duration` |  |
| `double[] At(double t)` |  |

## Pose

`struct` in `Automotive.Net.Manufacturing.Robotics`

Tool pose. The rotation maps tool axes to the robot base (Z up).

| Member | Description |
|---|---|
| `new Pose(Vector3 Position, Quaternion Rotation)` | Tool pose. The rotation maps tool axes to the robot base (Z up). |
| `Vector3 Position` |  |
| `Quaternion Rotation` |  |
| `Pose Down(double x, double y, double z)` | Tool pointing straight down, as used for spot welding on a horizontal surface. |

## RobotArm

`class` in `Automotive.Net.Manufacturing.Robotics`

Serial robot arm with forward and numerical inverse kinematics.

| Member | Description |
|---|---|
| `new RobotArm(string name, IReadOnlyList<DhJoint> joints)` | Serial robot arm with forward and numerical inverse kinematics. |
| `string Name` |  |
| `IReadOnlyList<DhJoint> Joints` |  |
| `RobotArm Industrial` | Generic six-axis industrial robot, 2.7 m reach class, for body-shop work. |
| `Vector3[] LinkPositions(ReadOnlySpan<double> q)` | Origin of every link frame, starting with the base and ending with the tool flange. |
| `Pose Forward(ReadOnlySpan<double> q)` |  |
| `double[] Inverse(Pose target, ReadOnlySpan<double> seed, double tolerance = 0.0001)` | Damped least-squares inverse kinematics with restarts. Returns null when the pose is out of reach. |

## SpotWeld

`record` in `Automotive.Net.Manufacturing.Robotics`

A spot weld with its process parameters.

| Member | Description |
|---|---|
| `new SpotWeld(string Id, Pose Pose, double CurrentKa = 9.5, double ForceKn = 2.8, double WeldMs = 280)` | A spot weld with its process parameters. |
| `string Id` |  |
| `Pose Pose` |  |
| `double CurrentKa` |  |
| `double ForceKn` |  |
| `double WeldMs` |  |

## TrajectoryPlanner

`static class` in `Automotive.Net.Manufacturing.Robotics`

Synchronised trapezoidal joint motions.

| Member | Description |
|---|---|
| `JointTrajectory Plan(RobotArm arm, IReadOnlyList<double[]> waypoints, double dwellSeconds = 0, double sampleSeconds = 0.02, double speedScale = 1)` | Moves through waypoints, stopping at each and staying there for `dwellSeconds`. |

## WeldCycle

`record` in `Automotive.Net.Manufacturing.Robotics`

| Member | Description |
|---|---|
| `new WeldCycle(JointTrajectory Trajectory, IReadOnlyList<string> Sequence, IReadOnlyList<string> Unreachable, double CycleSeconds, double WeldEnergyKj)` |  |
| `JointTrajectory Trajectory` |  |
| `IReadOnlyList<string> Sequence` |  |
| `IReadOnlyList<string> Unreachable` |  |
| `double CycleSeconds` |  |
| `double WeldEnergyKj` |  |

## WeldPlanner

`static class` in `Automotive.Net.Manufacturing.Robotics`

Plans the order and motion for a set of spot welds.

| Member | Description |
|---|---|
| `double[] Home` |  |
| `WeldCycle Plan(RobotArm arm, IReadOnlyList<SpotWeld> welds, double approachMeters = 0.12)` |  |

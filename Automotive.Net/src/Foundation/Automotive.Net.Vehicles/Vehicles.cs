using Automotive.Net.Core;
using Automotive.Net.Units;

namespace Automotive.Net.Vehicles;

public enum VehicleCategory { Hatchback, Sedan, Suv, Truck, Bus, Motorcycle, Scooter, OffRoad }

public enum PowertrainKind { Combustion, Hybrid, BatteryElectric }

public enum DrivenAxle { Front, Rear, All }

public enum FuelKind { Gasoline, Diesel }

public sealed record VehicleDimensions(Length OverallLength, Length Width, Length Height, Length Wheelbase, Length Track, Length GroundClearance);

/// <param name="FrontWeightFraction">Share of the curb weight on the front axle, 0–1.</param>
public sealed record MassProperties(Mass Curb, Mass MaxGross, Length CenterOfGravityHeight, double FrontWeightFraction);

public sealed record AeroProperties(double DragCoefficient, Area FrontalArea, double LiftCoefficient = 0);

/// <param name="RollingRadius">Loaded radius used for speed and force conversion.</param>
/// <param name="CorneringStiffness">Axle cornering stiffness in N/rad per newton of vertical load.</param>
public sealed record TireSpec(string Size, Length RollingRadius, double RollingResistance, double PeakFriction, double CorneringStiffness = 14);

/// <summary>A point of a full-load torque curve.</summary>
public readonly record struct TorquePoint(double Rpm, double TorqueNm);

public sealed record EngineSpec(string Code, FuelKind Fuel, int Cylinders, Length Bore, Length Stroke, double CompressionRatio,
    IReadOnlyList<TorquePoint> FullLoadTorque, double IdleRpm, double MaxRpm);

public sealed record TransmissionSpec(IReadOnlyList<double> GearRatios, double FinalDrive, double Efficiency, DrivenAxle Driven);

/// <param name="OpenCircuitVoltage">Cell OCV at evenly spaced states of charge from 0 to 1.</param>
public sealed record BatterySpec(string Chemistry, int SeriesCells, int ParallelCells, ElectricCharge CellCapacity,
    IReadOnlyList<double> OpenCircuitVoltage, double CellResistanceOhm, Power MaxCharge, Power MaxDischarge, Mass PackMass);

public sealed record MotorSpec(string Type, Torque PeakTorque, Power PeakPower, AngularSpeed MaxSpeed, double PeakEfficiency);

/// <summary>
/// The design of a vehicle. One definition can be built thousands of times; each built vehicle is a
/// <see cref="VehicleInstance"/>.
/// </summary>
public sealed record VehicleDefinition : IEntity
{
    public required string Id { get; init; }
    public required string Make { get; init; }
    public required string Model { get; init; }
    public required int ModelYear { get; init; }
    public required VehicleCategory Category { get; init; }
    public required PowertrainKind Powertrain { get; init; }
    public required VehicleDimensions Dimensions { get; init; }
    public required MassProperties Mass { get; init; }
    public required AeroProperties Aero { get; init; }
    public required TireSpec Tires { get; init; }
    public required TransmissionSpec Transmission { get; init; }
    public EngineSpec? Engine { get; init; }
    public MotorSpec? Motor { get; init; }
    public BatterySpec? Battery { get; init; }
    public Volume FuelTank { get; init; }
    public double AccessoryLoadWatts { get; init; } = 350;

    public bool IsTwoWheeler => Category is VehicleCategory.Motorcycle or VehicleCategory.Scooter;
    public string DisplayName => $"{Make} {Model} ({ModelYear})";
}

/// <summary>A trim level or market version derived from a definition.</summary>
public sealed record VehicleVariant(string Id, string DefinitionId, string Name, IReadOnlyDictionary<string, string> Options) : IEntity;

/// <summary>A group of definitions that share architecture and components.</summary>
public sealed record VehiclePlatform(string Id, string Name, IReadOnlyList<string> DefinitionIds) : IEntity;

/// <summary>One physical vehicle with its own identity, configuration and condition.</summary>
public sealed record VehicleInstance : IEntity
{
    public required string Id { get; init; }
    public required string DefinitionId { get; init; }
    public required Vin Vin { get; init; }
    public string? VariantId { get; init; }
    public string? PlateNumber { get; init; }
    public string? OwnerId { get; init; }
    public DateOnly BuiltOn { get; init; }
    public double OdometerKm { get; init; }

    /// <summary>Returns the vehicle with a later odometer reading. Rollbacks are rejected.</summary>
    public VehicleInstance WithOdometer(double km) => km >= OdometerKm ? this with { OdometerKm = km }
        : throw new ArgumentOutOfRangeException(nameof(km), $"Odometer cannot go back from {OdometerKm} to {km} km.");
}

/// <summary>Engineering plausibility checks for a definition.</summary>
public sealed class VehicleDefinitionValidator : Validator<VehicleDefinition>
{
    public static VehicleDefinitionValidator Instance { get; } = new();

    public VehicleDefinitionValidator()
    {
        Require("Mass.Curb", v => v.Mass.Curb.Kilograms > 0, "must be positive.");
        Require("Mass.MaxGross", v => v.Mass.MaxGross >= v.Mass.Curb, "must not be below the curb mass.");
        Require("Mass.FrontWeightFraction", v => v.Mass.FrontWeightFraction is > 0 and < 1, "must be between 0 and 1.");
        Require("Dimensions.Wheelbase", v => v.Dimensions.Wheelbase.Meters > 0 && v.Dimensions.Wheelbase < v.Dimensions.OverallLength, "must be positive and shorter than the vehicle.");
        Require("Tires.RollingRadius", v => v.Tires.RollingRadius.Meters > 0, "must be positive.");
        Require("Transmission.GearRatios", v => v.Transmission.GearRatios.Count > 0 && v.Transmission.GearRatios.All(g => g > 0), "needs at least one positive ratio.");
        Require("Transmission.Efficiency", v => v.Transmission.Efficiency is > 0 and <= 1, "must be in (0, 1].");
        Require("Engine", v => v.Powertrain == PowertrainKind.BatteryElectric || v.Engine is { FullLoadTorque.Count: >= 2 }, "is required with at least two torque points.");
        Require("Motor", v => v.Powertrain == PowertrainKind.Combustion || v.Motor is not null, "is required for electrified vehicles.");
        Require("Battery", v => v.Powertrain == PowertrainKind.Combustion || v.Battery is { OpenCircuitVoltage.Count: >= 2 }, "is required for electrified vehicles.");
        Warn("Aero.DragCoefficient", v => v.Aero.DragCoefficient is > 0.15 and < 1.2, "is outside the usual 0.15–1.2 range.");
    }
}

using Automotive.Net.Units;

namespace Automotive.Net.Vehicles;

/// <summary>
/// Generic reference vehicles for samples, tests and teaching. The numbers are typical for each class;
/// they do not describe any real product.
/// </summary>
public static class VehicleCatalog
{
    // Typical open-circuit voltages at 0, 10, ... 100 % state of charge.
    private static readonly double[] NmcOcv = [3.00, 3.45, 3.55, 3.60, 3.64, 3.69, 3.77, 3.86, 3.95, 4.06, 4.18];
    private static readonly double[] LfpOcv = [2.80, 3.18, 3.23, 3.26, 3.28, 3.29, 3.30, 3.32, 3.33, 3.34, 3.45];

    public static VehicleDefinition Sedan { get; } = new()
    {
        Id = "gravi-sedan-15", Make = "Gravi", Model = "Sedan 1.5", ModelYear = 2026,
        Category = VehicleCategory.Sedan, Powertrain = PowertrainKind.Combustion,
        Dimensions = Dim(4.44, 1.74, 1.47, 2.60, 1.50, 0.145),
        Mass = new(Mass.FromKilograms(1130), Mass.FromKilograms(1580), Length.FromMeters(0.53), 0.60),
        Aero = new(0.29, Area.FromSquareMeters(2.15)),
        Tires = new("185/55 R16", Length.FromMeters(0.298), 0.0095, 0.95),
        Transmission = new([3.54, 1.91, 1.31, 0.97, 0.78, 0.65], 4.10, 0.93, DrivenAxle.Front),
        Engine = Gasoline15, FuelTank = Volume.FromLiters(42),
    };

    public static VehicleDefinition HybridSuv { get; } = new()
    {
        Id = "gravi-suv-hybrid", Make = "Gravi", Model = "SUV Hybrid", ModelYear = 2026,
        Category = VehicleCategory.Suv, Powertrain = PowertrainKind.Hybrid,
        Dimensions = Dim(4.60, 1.85, 1.68, 2.69, 1.60, 0.19),
        Mass = new(Mass.FromKilograms(1620), Mass.FromKilograms(2160), Length.FromMeters(0.63), 0.57),
        Aero = new(0.33, Area.FromSquareMeters(2.55)),
        Tires = new("225/60 R18", Length.FromMeters(0.352), 0.0098, 0.92),
        Transmission = new([3.54, 1.91, 1.31, 0.97, 0.78, 0.65], 4.40, 0.93, DrivenAxle.Front),
        Engine = Gasoline15,
        Motor = new("PMSM", Torque.FromNewtonMeters(200), Power.FromKilowatts(88), AngularSpeed.FromRevolutionsPerMinute(13500), 0.95),
        Battery = new("NMC", 60, 1, ElectricCharge.FromAmpereHours(6.5), NmcOcv, 0.0016, Power.FromKilowatts(40), Power.FromKilowatts(45), Mass.FromKilograms(41)),
        FuelTank = Volume.FromLiters(55),
    };

    public static VehicleDefinition ElectricHatch { get; } = new()
    {
        Id = "gravi-ev-hatch", Make = "Gravi", Model = "e-Hatch 50", ModelYear = 2026,
        Category = VehicleCategory.Hatchback, Powertrain = PowertrainKind.BatteryElectric,
        Dimensions = Dim(4.08, 1.77, 1.57, 2.60, 1.53, 0.15),
        Mass = new(Mass.FromKilograms(1510), Mass.FromKilograms(1920), Length.FromMeters(0.50), 0.55),
        Aero = new(0.28, Area.FromSquareMeters(2.25)),
        Tires = new("205/55 R17", Length.FromMeters(0.316), 0.0085, 0.95),
        Transmission = new([1.0], 9.8, 0.97, DrivenAxle.Front),
        Motor = new("PMSM", Torque.FromNewtonMeters(260), Power.FromKilowatts(110), AngularSpeed.FromRevolutionsPerMinute(14000), 0.96),
        Battery = new("LFP", 104, 1, ElectricCharge.FromAmpereHours(150), LfpOcv, 0.0009, Power.FromKilowatts(85), Power.FromKilowatts(130), Mass.FromKilograms(345)),
    };

    public static VehicleDefinition Truck { get; } = new()
    {
        Id = "gravi-truck-8t", Make = "Gravi", Model = "Cargo 8T", ModelYear = 2026,
        Category = VehicleCategory.Truck, Powertrain = PowertrainKind.Combustion,
        Dimensions = Dim(7.40, 2.20, 2.75, 4.20, 1.70, 0.22),
        Mass = new(Mass.FromKilograms(3400), Mass.FromKilograms(8250), Length.FromMeters(1.05), 0.52),
        Aero = new(0.62, Area.FromSquareMeters(5.3)),
        Tires = new("7.50 R16", Length.FromMeters(0.385), 0.0085, 0.80, 9),
        Transmission = new([5.98, 3.44, 2.04, 1.31, 1.00, 0.76], 4.88, 0.90, DrivenAxle.Rear),
        Engine = new("GD40", FuelKind.Diesel, 4, Length.FromMillimeters(104), Length.FromMillimeters(118), 17.5,
            [new(600, 260), new(1000, 370), new(1400, 420), new(2200, 420), new(2600, 390), new(3000, 320)], 650, 3000),
        FuelTank = Volume.FromLiters(100), AccessoryLoadWatts = 900,
    };

    public static VehicleDefinition ElectricBus { get; } = new()
    {
        Id = "gravi-ebus-12m", Make = "Gravi", Model = "e-Bus 12", ModelYear = 2026,
        Category = VehicleCategory.Bus, Powertrain = PowertrainKind.BatteryElectric,
        Dimensions = Dim(12.0, 2.55, 3.20, 6.10, 2.10, 0.16),
        Mass = new(Mass.FromKilograms(12800), Mass.FromKilograms(18000), Length.FromMeters(1.20), 0.38),
        Aero = new(0.60, Area.FromSquareMeters(7.6)),
        Tires = new("275/70 R22.5", Length.FromMeters(0.470), 0.0070, 0.80, 8),
        Transmission = new([1.0], 21.0, 0.95, DrivenAxle.Rear),
        Motor = new("PMSM", Torque.FromNewtonMeters(1350), Power.FromKilowatts(250), AngularSpeed.FromRevolutionsPerMinute(9000), 0.95),
        Battery = new("LFP", 192, 2, ElectricCharge.FromAmpereHours(280), LfpOcv, 0.0005, Power.FromKilowatts(150), Power.FromKilowatts(300), Mass.FromKilograms(2350)),
        AccessoryLoadWatts = 9000,
    };

    public static VehicleDefinition Motorcycle { get; } = new()
    {
        Id = "gravi-mc-250", Make = "Gravi", Model = "Moto 250", ModelYear = 2026,
        Category = VehicleCategory.Motorcycle, Powertrain = PowertrainKind.Combustion,
        Dimensions = Dim(2.06, 0.75, 1.10, 1.37, 0.12, 0.165),
        Mass = new(Mass.FromKilograms(235), Mass.FromKilograms(340), Length.FromMeters(0.62), 0.48),
        Aero = new(0.60, Area.FromSquareMeters(0.62)),
        Tires = new("140/70 R17", Length.FromMeters(0.305), 0.013, 1.0),
        Transmission = new([2.67, 1.88, 1.40, 1.15, 0.97, 0.85], 7.2, 0.94, DrivenAxle.Rear),
        Engine = new("GM25", FuelKind.Gasoline, 2, Length.FromMillimeters(62), Length.FromMillimeters(41.3), 11.6,
            [new(2000, 14), new(5000, 19), new(8000, 22), new(10000, 23.5), new(12500, 21), new(13500, 17)], 1300, 13500),
        FuelTank = Volume.FromLiters(14), AccessoryLoadWatts = 90,
    };

    public static VehicleDefinition ElectricScooter { get; } = new()
    {
        Id = "gravi-scooter-ev", Make = "Gravi", Model = "e-Scoot 3", ModelYear = 2026,
        Category = VehicleCategory.Scooter, Powertrain = PowertrainKind.BatteryElectric,
        Dimensions = Dim(1.88, 0.70, 1.12, 1.31, 0.10, 0.14),
        Mass = new(Mass.FromKilograms(178), Mass.FromKilograms(260), Length.FromMeters(0.58), 0.42),
        Aero = new(0.70, Area.FromSquareMeters(0.60)),
        Tires = new("110/70-12", Length.FromMeters(0.230), 0.014, 0.9),
        Transmission = new([1.0], 7.0, 0.95, DrivenAxle.Rear),
        Motor = new("PMSM", Torque.FromNewtonMeters(22), Power.FromKilowatts(6), AngularSpeed.FromRevolutionsPerMinute(7500), 0.92),
        Battery = new("NMC", 20, 1, ElectricCharge.FromAmpereHours(45), NmcOcv, 0.0022, Power.FromKilowatts(1.8), Power.FromKilowatts(7), Mass.FromKilograms(19)),
        AccessoryLoadWatts = 60,
    };

    public static IReadOnlyList<VehicleDefinition> All { get; } = [Sedan, HybridSuv, ElectricHatch, Truck, ElectricBus, Motorcycle, ElectricScooter];

    public static VehicleDefinition Get(string id) => All.FirstOrDefault(v => v.Id == id)
        ?? throw new KeyNotFoundException($"Unknown vehicle '{id}'. Available: {string.Join(", ", All.Select(v => v.Id))}.");

    private static EngineSpec Gasoline15 => new("GG15", FuelKind.Gasoline, 4, Length.FromMillimeters(73), Length.FromMillimeters(89.5), 10.6,
        [new(800, 95), new(1500, 122), new(2500, 137), new(3500, 143), new(4600, 145), new(5500, 139), new(6200, 128), new(6600, 112)], 750, 6600);

    private static VehicleDimensions Dim(double length, double width, double height, double wheelbase, double track, double clearance) =>
        new(Length.FromMeters(length), Length.FromMeters(width), Length.FromMeters(height), Length.FromMeters(wheelbase), Length.FromMeters(track), Length.FromMeters(clearance));
}

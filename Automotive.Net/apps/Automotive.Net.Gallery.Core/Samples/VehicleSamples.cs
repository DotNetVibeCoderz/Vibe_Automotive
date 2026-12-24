using Automotive.Net.Components;
using Automotive.Net.Core;
using Automotive.Net.Design;
using Automotive.Net.Powertrain;
using Automotive.Net.Vehicles;
using Automotive.Net.Visualization;
using static Automotive.Net.Gallery.Samples.Shared;

namespace Automotive.Net.Gallery.Samples;

internal static class VehicleSamples
{
    public static IEnumerable<GallerySample> All =>
    [
        new("vehicle-model", Workspace.Vehicle, L("Vehicle model in 3D", "Model kendaraan dalam 3D"),
            L("Builds body, wheels and centre of gravity from the vehicle definition, together with its bill of materials.", "Membangun bodi, roda, dan titik berat dari definisi kendaraan, lengkap dengan daftar komponennya."),
            [ChoiceParameter.Vehicle()], Sync(Model)),
        new("vehicle-compare", Workspace.Vehicle, L("Compare the catalogue", "Bandingkan katalog"),
            L("Resistance force against speed for two vehicles, split by where the energy goes.", "Gaya hambat terhadap kecepatan untuk dua kendaraan, dirinci menurut penyebabnya."),
            [ChoiceParameter.Vehicle(), new ChoiceParameter("other", L("Compare with", "Bandingkan dengan"), [.. VehicleCatalog.All.Select(v => (v.Id, L(v.Model, v.Model)))], VehicleCatalog.HybridSuv.Id, v => $"VehicleCatalog.Get(\"{v}\")"),
             new NumberParameter("speed", L("Speed", "Kecepatan"), 20, 160, 5, 90, "km/h")], Sync(Compare)),
        new("vin", Workspace.Vehicle, L("Read and create a VIN", "Baca dan buat VIN"),
            L("Creates a vehicle identification number with its check digit and shows what each part means.", "Membuat nomor identifikasi kendaraan beserta digit pemeriksanya dan menjelaskan arti tiap bagian."),
            [new NumberParameter("year", L("Model year", "Tahun model"), 2010, 2030, 1, 2026), new NumberParameter("serial", L("Serial number", "Nomor seri"), 1, 9999, 1, 123)], Sync(ReadVin)),
    ];

    private static SampleOutput Model(SampleInput input)
    {
        var vehicle = input.Vehicle;
        // <code vehicle-model>
        SceneModel scene = SceneBuilder.Vehicle(vehicle);
        BillOfMaterials bom = VehicleBom.Create(vehicle);

        var parts = bom.Explode(VehicleBom.RootId).OrderByDescending(p => p.TotalMass.Kilograms).ToList();
        Money cost = bom.CostOf(VehicleBom.RootId);
        ValidationResult check = VehicleDefinitionValidator.Instance.Validate(vehicle);
        // </code>
        var d = vehicle.Dimensions;
        return new()
        {
            Scene = scene,
            Metrics =
            [
                new(input.T("Length", "Panjang"), d.OverallLength.Millimeters.F("0"), "mm"), new(input.T("Wheelbase", "Jarak sumbu roda"), d.Wheelbase.Millimeters.F("0"), "mm"),
                new(input.T("Curb mass", "Massa kosong"), vehicle.Mass.Curb.Kilograms.F("0"), "kg"), new(input.T("Drag area", "Luas hambat udara"), (vehicle.Aero.DragCoefficient * vehicle.Aero.FrontalArea.SquareMeters).F("0.000"), "m²"),
                new(input.T("Material cost", "Biaya material"), cost.Rp()), new(input.T("Definition", "Definisi"), check.IsValid ? input.T("Valid", "Valid") : input.T("Has errors", "Ada kesalahan")),
            ],
            Tables = [new(input.T("Heaviest parts", "Komponen terberat"), [input.T("Part", "Komponen"), input.T("Quantity", "Jumlah"), input.T("Mass (kg)", "Massa (kg)"), input.T("Cost", "Biaya")],
                [.. parts.Take(12).Select(p => (IReadOnlyList<string>)[p.Component.Name, p.Quantity.F(), p.TotalMass.Kilograms.F("0.0"), p.TotalCost.Rp()])])],
            Note = input.T("The yellow and black disc marks the centre of gravity. The body is a parametric shape derived from the dimensions, not a scan of a real car.", "Cakram kuning-hitam menandai titik berat. Bodi adalah bentuk parametrik dari dimensi kendaraan, bukan hasil pindai mobil asli."),
        };
    }

    private static SampleOutput Compare(SampleInput input)
    {
        var vehicle = input.Vehicle; var other = VehicleCatalog.Get(input["other"]); double speed = input.Number("speed");
        // <code vehicle-compare>
        double[] speeds = [.. Enumerable.Range(0, 81).Select(i => i * 2.0)];
        double[] Resistance(VehicleDefinition v) =>
            [.. speeds.Select(kph => RoadLoad.Total(v, v.Mass.Curb.Kilograms + 75, kph / 3.6))];

        double[] first = Resistance(vehicle), second = Resistance(other);
        double air = RoadLoad.Aerodynamic(vehicle, speed / 3.6);
        double rolling = RoadLoad.Rolling(vehicle, vehicle.Mass.Curb.Kilograms + 75, speed / 3.6);
        double kilowatts = (air + rolling) * speed / 3.6 / 1000;
        // </code>
        double otherKw = RoadLoad.Total(other, other.Mass.Curb.Kilograms + 75, speed / 3.6) * speed / 3600;
        return new()
        {
            Metrics =
            [
                new(input.T("Air resistance", "Hambatan udara"), air.F("0"), "N"), new(input.T("Rolling resistance", "Hambatan gelinding"), rolling.F("0"), "N"),
                new(input.T($"Power needed, {vehicle.Model}", $"Daya yang diperlukan, {vehicle.Model}"), kilowatts.F("0.0"), "kW"), new(input.T($"Power needed, {other.Model}", $"Daya yang diperlukan, {other.Model}"), otherKw.F("0.0"), "kW"),
            ],
            Charts = [new(input.T("Resistance on a level road", "Hambatan di jalan datar"), input.T("Speed (km/h)", "Kecepatan (km/jam)"), input.T("Force (N)", "Gaya (N)"),
                vehicle == other ? [new(vehicle.Model, speeds, first)] : [new(vehicle.Model, speeds, first), new(other.Model, speeds, second, Slot: 1)]) { References = [new($"{speed.F("0")} km/h", speed, true)] }],
        };
    }

    private static SampleOutput ReadVin(SampleInput input)
    {
        int year = input.Integer("year"), serial = input.Integer("serial");
        // <code vin>
        Vin vin = Vin.Create("MHK", "GR15S", year, $"J{serial:000000}");

        string typo = vin.Value[..^1] + (vin.Value[^1] == '9' ? '8' : '9');
        bool typoDetected = !Vin.TryParse(typo, out Vin wrong) || !wrong.HasValidCheckDigit;
        // </code>
        return new()
        {
            Metrics = [new("VIN", vin.Value), new(input.T("Check digit", "Digit pemeriksa"), vin.HasValidCheckDigit ? input.T("Correct", "Benar") : input.T("Wrong", "Salah")), new(input.T("Model year", "Tahun model"), $"{vin.ModelYear(2035)}"), new(input.T("Single wrong character", "Satu karakter salah"), typoDetected ? input.T("Detected", "Terdeteksi") : input.T("Missed", "Terlewat"))],
            Tables = [new(input.T("Structure", "Struktur"), [input.T("Position", "Posisi"), input.T("Characters", "Karakter"), input.T("Meaning", "Arti")],
            [
                ["1-3", vin.Value[..3], input.T($"Manufacturer, region {vin.Region}", $"Pabrikan, wilayah {vin.Region}")], ["4-8", vin.Value[3..8], input.T("Vehicle description", "Deskripsi kendaraan")],
                ["9", vin.Value[8..9], input.T("Check digit", "Digit pemeriksa")], ["10", vin.Value[9..10], input.T("Model year", "Tahun model")],
                ["11", vin.Value[10..11], input.T("Plant", "Pabrik")], ["12-17", vin.Value[11..], input.T("Serial number", "Nomor seri")],
            ])],
        };
    }
}

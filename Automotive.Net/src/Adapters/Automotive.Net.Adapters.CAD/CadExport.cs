using Automotive.Net.Design;
using Automotive.Net.Vehicles;
using Gravicode.CAD;

namespace Automotive.Net.Adapters.CAD;

/// <summary>Exports vehicle geometry to CAD formats. Automotive.Net is Y-up in metres; CAD files are Z-up in millimetres.</summary>
public static class CadExport
{
    // Gravicode.CAD registers its formats on first use, and a second thread can look before that is finished.
    // A static constructor makes every caller wait.
    static CadExport() => Gravicode.CAD.IO.CadIO.RegisterAll();

    public static CadModel ToCad(VehicleDefinition vehicle)
    {
        var g = VehicleGeometryBuilder.Build(vehicle);
        var model = new CadModel(vehicle.DisplayName);
        model.AddBody("Body", ToMesh(g.Body));
        model.AddBody("Greenhouse", ToMesh(g.Greenhouse));
        for (int i = 0; i < g.Wheels.Count; i++) model.AddBody($"Wheel {i + 1}", ToMesh(Cylinder(g.Wheels[i])));
        return model;
    }

    public static Mesh ToMesh(MeshData mesh) =>
        new(mesh.Positions.Select(p => new Vec3(p.X * 1000.0, -p.Z * 1000.0, p.Y * 1000.0)), mesh.Indices);

    /// <summary>Reads any format Gravicode.CAD supports back into scene coordinates.</summary>
    public static MeshData Import(string path)
    {
        var model = CadModel.Load(path).ConvertUnits(LengthUnit.Millimeter);
        var mesh = model.ToMesh();
        return new([.. mesh.Positions.Select(p => new System.Numerics.Vector3((float)(p.X / 1000), (float)(p.Z / 1000), (float)(-p.Y / 1000)))], [.. mesh.Indices]);
    }

    private static MeshData Cylinder(WheelPlacement w)
    {
        const int n = 48;
        var positions = new System.Numerics.Vector3[2 * n + 2]; var index = new List<int>();
        for (int side = 0; side < 2; side++)
        {
            float z = (float)(w.Center.Z + (side - 0.5) * w.Width);
            for (int i = 0; i < n; i++)
                positions[side * n + i] = new((float)(w.Center.X + w.Radius * Math.Cos(2 * Math.PI * i / n)), (float)(w.Center.Y + w.Radius * Math.Sin(2 * Math.PI * i / n)), z);
            positions[2 * n + side] = new(w.Center.X, w.Center.Y, z);
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            index.AddRange([i, j, n + i, j, n + j, n + i, 2 * n, j, i, 2 * n + 1, n + i, n + j]);
        }
        return new(positions, [.. index]);
    }
}

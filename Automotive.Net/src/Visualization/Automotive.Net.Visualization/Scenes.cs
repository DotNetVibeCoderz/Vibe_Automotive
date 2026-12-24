using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Automotive.Net.Design;

namespace Automotive.Net.Visualization;

/// <summary>Physically based surface.</summary>
/// <param name="Color">0xRRGGBB, sRGB.</param>
public sealed record SceneMaterial(uint Color, float Metallic = 0, float Roughness = 0.7f, float Opacity = 1);

/// <summary>Geometry of a node, in metres.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(BoxShape), "box")]
[JsonDerivedType(typeof(CylinderShape), "cylinder")]
[JsonDerivedType(typeof(SphereShape), "sphere")]
[JsonDerivedType(typeof(MeshShape), "mesh")]
public abstract record SceneShape;

public sealed record BoxShape(float X, float Y, float Z) : SceneShape;

/// <summary>Cylinder along the local Y axis.</summary>
public sealed record CylinderShape(float RadiusTop, float RadiusBottom, float Height) : SceneShape;
public sealed record SphereShape(float Radius) : SceneShape;
public sealed record MeshShape(float[] Positions, int[] Indices) : SceneShape
{
    public static MeshShape From(MeshData mesh) => new([.. mesh.Positions.SelectMany(p => new[] { p.X, p.Y, p.Z })], mesh.Indices);
}

/// <summary>Keyframes for a node. Position and rotation arrays are either empty or as long as <see cref="Times"/>.</summary>
public sealed class NodeTrack(float[] times, Vector3[] positions, Quaternion[] rotations)
{
    public float[] Times { get; } = times;
    public Vector3[] Positions { get; } = positions;
    public Quaternion[] Rotations { get; } = rotations;

    public (Vector3? Position, Quaternion? Rotation) At(float t)
    {
        if (Times.Length == 0) return (null, null);
        int i = Array.BinarySearch(Times, t);
        if (i < 0) i = ~i - 1;
        int a = Math.Clamp(i, 0, Times.Length - 1), b = Math.Min(a + 1, Times.Length - 1);
        float k = b == a ? 0 : Math.Clamp((t - Times[a]) / (Times[b] - Times[a]), 0, 1);
        return (Positions.Length == 0 ? null : Vector3.Lerp(Positions[a], Positions[b], k), Rotations.Length == 0 ? null : Quaternion.Slerp(Rotations[a], Rotations[b], k));
    }
}

/// <summary>An object in a scene. Children move with their parent.</summary>
public sealed class SceneNode(string name)
{
    public string Name { get; } = name;
    public SceneShape? Shape { get; init; }
    public SceneMaterial? Material { get; init; }
    public Vector3 Position { get; init; }
    public Quaternion Rotation { get; init; } = Quaternion.Identity;
    public NodeTrack? Track { get; init; }
    public List<SceneNode> Children { get; init; } = [];

    public IEnumerable<SceneNode> DescendantsAndSelf() => Children.SelectMany(c => c.DescendantsAndSelf()).Prepend(this);
}

/// <summary>Where the viewer starts. Angles in degrees; yaw 0 looks along -Z.</summary>
public sealed record SceneCamera(Vector3 Target, float Distance, float YawDegrees = 35, float PitchDegrees = 18)
{
    /// <summary>Name of the node the camera follows.</summary>
    public string? Follow { get; init; }
}

/// <summary>A 3D scene without a renderer: Y up, metres. Drawn by Three.js on the web and by ThreeNet on the desktop.</summary>
public sealed record SceneModel(IReadOnlyList<SceneNode> Nodes, SceneCamera Camera, double Duration = 0)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new Float3(), new Float4(), new Compact() },
    };

    [JsonIgnore]
    public IEnumerable<SceneNode> AllNodes => Nodes.SelectMany(n => n.DescendantsAndSelf());

    /// <summary>JSON for browser viewers: vectors as arrays, colours as numbers, coordinates rounded to 0.1 mm.</summary>
    public string ToJson() => JsonSerializer.Serialize(this with { }, Options);

    private sealed class Float3 : JsonConverter<Vector3>
    {
        public override Vector3 Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter w, Vector3 v, JsonSerializerOptions o) { w.WriteStartArray(); Number(w, v.X); Number(w, v.Y); Number(w, v.Z); w.WriteEndArray(); }
    }

    private sealed class Float4 : JsonConverter<Quaternion>
    {
        public override Quaternion Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter w, Quaternion q, JsonSerializerOptions o) { w.WriteStartArray(); Number(w, q.X); Number(w, q.Y); Number(w, q.Z); Number(w, q.W); w.WriteEndArray(); }
    }

    private sealed class Compact : JsonConverter<float[]>
    {
        public override float[] Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter w, float[] v, JsonSerializerOptions o) { w.WriteStartArray(); foreach (float x in v) Number(w, x); w.WriteEndArray(); }
    }

    private static void Number(Utf8JsonWriter w, float v) => w.WriteNumberValue(Math.Round((decimal)v, 4));
}

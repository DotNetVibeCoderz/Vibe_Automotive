using System.Numerics;
using Automotive.Net.Visualization;
using ThreeNet;
using ThreeNet.Interop;

namespace Automotive.Net.Adapters.Three;

/// <summary>Creates a ThreeNet scene from a <see cref="SceneModel"/> and plays its animation. Both are Y-up in metres.</summary>
public sealed class ThreeSceneBinding
{
    private readonly List<(Node Node, NodeTrack Track)> _tracks = [];
    private readonly Dictionary<string, Node> _named = [];
    private readonly Node _sun;

    /// <param name="background">0xRRGGBB.</param>
    public ThreeSceneBinding(SceneModel model, uint background = 0xDCE3E1, float brightness = 1)
    {
        Model = model;
        Scene = new Scene { Environment = SceneEnvironment.Default with { Background = MathHelpers.FromHex(background), AmbientIntensity = 0.55f * brightness } };
        _sun = Scene.AddLight(Light.Directional(new(1, 0.97f, 0.92f), 3.0f * brightness) with { CastShadow = true });
        Aim(_sun, new(6, 12, 5));
        Aim(Scene.AddLight(Light.Directional(new(0.85f, 0.93f, 1), 0.9f * brightness)), new(-7, 5, -8));
        Camera = Scene.AddCamera(global::ThreeNet.Camera.Perspective(MathF.PI / 4.5f, 0.05f, 3000), new(5, 3, 5));
        var materials = new Dictionary<SceneMaterial, Material>();
        foreach (var n in model.Nodes) Add(n, null, materials);
    }

    public SceneModel Model { get; }
    public Scene Scene { get; }
    public Node Camera { get; }

    /// <summary>Position of the node the camera should follow.</summary>
    public Vector3 FollowPosition => Model.Camera.Follow is { } name && _named.TryGetValue(name, out var node) ? node.Position : Vector3.Zero;

    /// <summary>Moves animated nodes to a point in time. Call it from the render callback.</summary>
    public void Update(double seconds)
    {
        foreach (var (node, track) in _tracks)
        {
            var (p, r) = track.At((float)seconds);
            if (p is { } position) node.Position = position;
            if (r is { } rotation) node.Rotation = rotation;
        }
    }

    /// <summary>Places the camera on an orbit around the target. Angles in degrees.</summary>
    public void PlaceCamera(float yaw, float pitch, float distance)
    {
        var (sy, cy) = MathF.SinCos(yaw * MathF.PI / 180); var (sp, cp) = MathF.SinCos(pitch * MathF.PI / 180);
        var target = Model.Camera.Target + FollowPosition;
        Camera.Position = target + new Vector3(sy * cp, sp, cy * cp) * distance;
        Camera.LookAt(target);
    }

    private static void Aim(Node light, Vector3 from) { light.Position = from; light.LookAt(Vector3.Zero); }

    private void Add(SceneNode n, Node? parent, Dictionary<SceneMaterial, Material> materials)
    {
        Node node;
        if (n.Shape is { } shape)
        {
            var look = n.Material ?? new(0x8B9694);
            if (!materials.TryGetValue(look, out var material))
                materials[look] = material = Scene.CreateMaterial(MaterialOptions.Pbr(MathHelpers.FromHex(look.Color, look.Opacity), metallic: look.Metallic, roughness: look.Roughness) with { AlphaMode = look.Opacity < 1 ? AlphaMode.Blend : AlphaMode.Opaque });
            node = Scene.AddMesh(Create(shape), material, parent, n.Name);
        }
        else node = parent is null ? Scene.CreateNode(name: n.Name) : parent.CreateChild(n.Name);
        node.Position = n.Position;
        node.Rotation = n.Rotation;
        _named.TryAdd(n.Name, node);
        if (n.Track is { } track) _tracks.Add((node, track));
        foreach (var c in n.Children) Add(c, node, materials);
    }

    private Geometry Create(SceneShape shape)
    {
        switch (shape)
        {
            case BoxShape b: return Scene.CreateBoxGeometry(b.X, b.Y, b.Z);
            case CylinderShape c: return Scene.CreateCylinderGeometry(c.RadiusTop, c.RadiusBottom, c.Height);
            case SphereShape s: return Scene.CreateSphereGeometry(s.Radius);
            case MeshShape m:
                var vertices = new Vertex[m.Positions.Length / 3];
                var normals = Normals(m);
                for (int i = 0; i < vertices.Length; i++) vertices[i] = new Vertex { Position = At(m, i), Normal = normals[i] };
                return Scene.CreateGeometry(vertices, [.. m.Indices.Select(i => (uint)i)]);
            default: throw new NotSupportedException(shape.GetType().Name);
        }
    }

    private static Vector3 At(MeshShape m, int i) => new(m.Positions[i * 3], m.Positions[i * 3 + 1], m.Positions[i * 3 + 2]);

    private static Vector3[] Normals(MeshShape m)
    {
        var n = new Vector3[m.Positions.Length / 3];
        for (int i = 0; i < m.Indices.Length; i += 3)
        {
            int a = m.Indices[i], b = m.Indices[i + 1], c = m.Indices[i + 2];
            var face = Vector3.Cross(At(m, b) - At(m, a), At(m, c) - At(m, a)); // length weights by area
            n[a] += face; n[b] += face; n[c] += face;
        }
        for (int i = 0; i < n.Length; i++) n[i] = n[i].LengthSquared() > 0 ? Vector3.Normalize(n[i]) : Vector3.UnitY;
        return n;
    }
}

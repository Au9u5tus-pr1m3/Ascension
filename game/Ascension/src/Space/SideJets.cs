using Godot;

namespace Ascension;

/// <summary>
/// The steering jets on the prow tips, in sight of the glass bridge. They swing the ship before the engines may push.
/// Each firing is one short burst of cold gas; the ship keeps turning until the jets on the other side stop it.
/// </summary>
public partial class SideJets : Node3D
{
    public static SideJets? I { get; private set; }
    public enum Side { ToPort, ToStarboard, PortUp, StarboardUp }
    sealed class Jet { public ShaderMaterial Gas = null!; public MeshInstance3D[] Cones = []; public OmniLight3D Light = null!; public Node3D Root = null!; public float Age = 99, Hold = 0.5f; }
    readonly Dictionary<Side, Jet> _jets = new(); const float Reach = 26f; readonly RandomNumberGenerator _r = new();
    // On the skin of the prows, facing across the bow or straight up.
    static readonly (Side S, Vector3 At, Vector3 Out)[] Where =
    {
        (Side.ToPort, new(-11.8f, 0.6f, -45.5f), new(1, 0.10f, -0.12f)), (Side.ToStarboard, new(11.8f, 0.6f, -45.5f), new(-1, 0.10f, -0.12f)),
        (Side.PortUp, new(-20.5f, 3.0f, -46f), new(0.05f, 1, -0.05f)), (Side.StarboardUp, new(20.5f, 3.0f, -46f), new(-0.05f, 1, -0.05f)),
    };
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        _r.Seed = 11; var shader = Keep.Load<Shader>("res://shaders/space/gas.gdshader");
        foreach (var (s, at, o) in Where)
        {
            var j = new Jet { Root = new Node3D { Position = at } }; AddChild(j.Root); var z = o.Normalized(); var x = z.Cross(Mathf.Abs(z.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(); j.Root.Basis = new Basis(x, z.Cross(x), z);
            // three small bells in a dark plate
            var plate = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.70f, Height = 0.16f, RadialSegments = 40 }, MaterialOverride = Mats.Get("dark"), RotationDegrees = new Vector3(90, 0, 0) }; j.Root.AddChild(plate);
            for (int i = 0; i < 3; i++) { float a = i * Mathf.Tau / 3; j.Root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.17f, BottomRadius = 0.09f, Height = 0.30f, RadialSegments = 28 }, MaterialOverride = Mats.Get("steel"), RotationDegrees = new Vector3(90, 0, 0), Position = new Vector3(Mathf.Cos(a) * 0.30f, Mathf.Sin(a) * 0.30f, 0.16f) }); }
            j.Gas = new ShaderMaterial { Shader = shader }; j.Gas.SetShaderParameter(Nm.Of("reach"), Reach); j.Gas.SetShaderParameter(Nm.Of("seed"), at.X * 0.7f + at.Y);
            j.Cones = new[] { (0.20f, 5.2f), (0.12f, 3.0f), (0.06f, 1.3f) }.Select(r => { var c = new MeshInstance3D { Mesh = Cone(r.Item1, r.Item2), MaterialOverride = j.Gas, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, 0, 0.3f), Visible = false }; j.Root.AddChild(c); return c; }).ToArray();
            j.Light = new OmniLight3D { Position = new Vector3(0, 0, 1.2f), OmniRange = 16, LightEnergy = 0, LightColor = new Color(0.80f, 0.90f, 1f), ShadowEnabled = false, LightVolumetricFogEnergy = 0, Visible = false }; j.Root.AddChild(j.Light); _jets[s] = j;
        }
    }

    static ArrayMesh Cone(float r0, float r1)
    {
        const int Sides = 36, Rows = 22; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i <= Rows; i++) for (int k = 0; k <= Sides; k++) { float t = i / (float)Rows, r = Mathf.Lerp(r0, r1, Mathf.Pow(t, 0.72f)), a = k / (float)Sides * Mathf.Tau; st.SetUV(new Vector2(k / (float)Sides, t)); st.SetNormal(new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.15f).Normalized()); st.AddVertex(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, t * Reach)); }
        const int W = Sides + 1; for (int i = 0; i < Rows; i++) for (int k = 0; k < Sides; k++) { int a = i * W + k; foreach (int q in new[] { a, a + W, a + 1, a + 1, a + W, a + W + 1 }) st.AddIndex(q); }
        return st.Commit();
    }

    /// <summary>One burst. The sound comes from that side of the bow.</summary>
    public void Fire(Side side, float seconds = 0.6f, float db = 0)
    {
        if (!_jets.TryGetValue(side, out var j)) return; j.Age = 0; j.Hold = seconds; foreach (var c in j.Cones) c.Visible = true; j.Light.Visible = true;
        Sfx.I.At("jet_side", j.Root, db, _r.RandfRange(0.95f, 1.05f), 90);
    }

    public override void _Process(double delta)
    {
        foreach (var j in _jets.Values)
        {
            if (j.Age > 6) continue; j.Age += (float)delta; if (j.Age > 6) { foreach (var c in j.Cones) c.Visible = false; j.Light.Visible = false; continue; }
            j.Gas.SetShaderParameter(Nm.Of("age"), j.Age); j.Gas.SetShaderParameter(Nm.Of("hold"), j.Hold); j.Light.LightEnergy = j.Age < j.Hold ? 2.2f : Mathf.MoveToward(j.Light.LightEnergy, 0, (float)delta * 6);
        }
    }
}

using Godot;

namespace Ascension;

/// <summary>
/// The ships that travel with the Ark: Lanterns, Wardens, Seedrunners, two Harvesters, a Forge and a Cradle, and the small tenders that run between them.
/// They hold station ahead of the bridge, light their engines when the Ark does, go through a gate one at a time before it, and are waiting on the other side.
/// Places are kept in the frame the ship flies in, with the gate ahead; while it is parked the whole formation stands turned with the sky.
/// </summary>
public partial class Fleet : Node3D
{
    // stored, because a plain text makes two small objects each time and this is said 140 times a frame
    static readonly StringName PowerName = "power", LevelName = "level", BackName = "back", WideName = "wide";
    public static Fleet? I { get; private set; }
    /// <summary>Wanted engine strength of the whole fleet, 0 to 1. Each ship follows in its own time.</summary>
    public float Burn;
    /// <summary>Set false to put them all out of sight.</summary>
    public bool Shown = true;

    sealed class Ship
    {
        public string Id = ""; public Vector3 Home; public Node3D Root = null!; public Node3D? Body; public float Late, Radius, Burn, Lead, Go = -1, Come = -1, Phase; public readonly List<ShaderMaterial> Plumes = new(), Flares = new(); public readonly List<MeshInstance3D> Glows = new(), Cones = new(); public ShaderMaterial Strobe = null!;
        public MeshInstance3D Flash = null!; public ShaderMaterial FlashMat = null!; public MeshInstance3D Trail = null!; public ShaderMaterial TrailMat = null!; public bool Away;
    }
    sealed class Tender { public MeshInstance3D Dot = null!; public ShaderMaterial Mat = null!; public Vector3 A, B, Bow; public float T, Time; }
    readonly List<Ship> _ships = new(); readonly List<Tender> _tenders = new(); readonly RandomNumberGenerator _r = new(); float _t; SpaceView.Mode _was; float _fade = 1;

    // id, place ahead of the Ark, and how late it answers; in the order they go through a gate
    static readonly (string Id, Vector3 At, float Late, float Go)[] Order =
    {
        ("lantern", new(-46, 40, -400), 0.2f, 1.0f), ("lantern", new(104, 58, -560), 0.5f, 1.8f),
        ("warden", new(-128, 6, -330), 1.0f, 2.8f), ("warden", new(150, -14, -420), 1.3f, 3.4f), ("warden", new(16, -46, -640), 0.8f, 4.1f),
        ("seedrunner", new(-92, 74, -560), 0.4f, 4.9f), ("seedrunner", new(-66, 64, -592), 0.5f, 5.15f), ("seedrunner", new(140, 92, -760), 0.7f, 5.8f), ("seedrunner", new(168, 82, -790), 0.8f, 6.05f),
        ("harvester", new(-330, -30, -620), 1.9f, 8.35f), ("harvester", new(400, 36, -980), 2.3f, 8.55f), ("forge", new(310, -64, -700), 2.8f, 8.70f), ("cradle", new(-620, 88, -1280), 2.0f, 8.80f),
    };

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    static ShaderMaterial Mat(string path, params (string, Variant)[] v) { var m = new ShaderMaterial { Shader = Keep.Load<Shader>(path) }; foreach (var (k, x) in v) m.SetShaderParameter(k, x); return m; }

    public override void _Ready()
    {
        ProcessPriority = 480; _r.Seed = 77; _was = SpaceView.I?.Now ?? SpaceView.Mode.Neptune;
        foreach (var (id, at, late, go) in Order)
        {
            var s = new Ship { Id = id, Home = at, Late = late, Phase = _r.Randf() * 40, Root = new Node3D { Name = id } }; AddChild(s.Root); s.Body = Exterior.Ship(id, 0); if (s.Body != null) s.Root.AddChild(s.Body);
            if (s.Body != null) foreach (var c in s.Body.GetChildren()) if (c is MeshInstance3D m && m.Name.ToString().StartsWith("glow_engine"))
            {
                float r = m.GetAabb().Size.X * 0.5f; s.Radius = Mathf.Max(s.Radius, r); s.Glows.Add(m); var fm = Mat("res://shaders/ship/plume_flare.gdshader"); s.Flares.Add(fm);
                m.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = fm, Scale = Vector3.One * r * 13, Position = new Vector3(0, 0, r * 1.4f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = r * 10 });
                var pm = Mat("res://shaders/ship/plume.gdshader", ("radius", r), ("reach", r * 24), ("core", 0.5f), ("seed", r * 7 + at.X)); s.Plumes.Add(pm); var cone = new MeshInstance3D { Mesh = Cone(r * 0.8f, r * 1.5f, r * 24), MaterialOverride = pm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 4 }; s.Cones.Add(cone); m.AddChild(cone);
            }
            s.Strobe = Mat("res://shaders/space/spark.gdshader", ("tint", id == "warden" ? new Vector3(1, 0.62f, 0.30f) : new Vector3(0.95f, 0.97f, 1f)), ("size", 0.55f), ("glow_m", 0.7f)); s.Root.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = s.Strobe, Position = new Vector3(0, 7, 2), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-Vector3.One * 60, Vector3.One * 120) });
            s.FlashMat = Mat("res://shaders/ship/plume_flare.gdshader", ("tint", new Color(0.62f, 0.80f, 1f))); s.Flash = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = s.FlashMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, ExtraCullMargin = 9000 }; AddChild(s.Flash);
            s.TrailMat = Mat("res://shaders/space/dash.gdshader"); s.Trail = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = s.TrailMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, CustomAabb = new Aabb(-Vector3.One * 90000, Vector3.One * 180000) }; AddChild(s.Trail); _ships.Add(s);
        }
        for (int i = 0; i < 16; i++) { var t = new Tender { Mat = Mat("res://shaders/space/spark.gdshader", ("tint", i % 3 == 0 ? new Vector3(1f, 0.72f, 0.42f) : new Vector3(0.80f, 0.90f, 1f)), ("size", 0.42f), ("glow_m", 0.5f), ("power", 1.4f)) }; t.Dot = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = t.Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-Vector3.One * 60, Vector3.One * 120) }; AddChild(t.Dot); Errand(t); t.T = _r.Randf() * t.Time; _tenders.Add(t); }
        _Process(0);
    }

    static ArrayMesh Cone(float r0, float r1, float len)
    {
        const int Sides = 18, Rows = 10; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); for (int i = 0; i <= Rows; i++) for (int k = 0; k <= Sides; k++) { float t = i / (float)Rows, r = Mathf.Lerp(r0, r1, t), a = k / (float)Sides * Mathf.Tau; st.SetUV(new Vector2(k / (float)Sides, t)); st.SetNormal(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.02f).Normalized()); st.AddVertex(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, t * len)); }
        const int W = Sides + 1; for (int i = 0; i < Rows; i++) for (int k = 0; k < Sides; k++) { int a = i * W + k; foreach (int q in new[] { a, a + W, a + 1, a + 1, a + W, a + W + 1 }) st.AddIndex(q); } return st.Commit();
    }
    void Errand(Tender t) { Vector3 Port() => _r.Randf() < 0.4f ? new Vector3(_r.RandfRange(-46, 46), _r.RandfRange(6, 26), _r.RandfRange(-40, 40)) : _ships[_r.RandiRange(0, _ships.Count - 1)].Home + new Vector3(_r.RandfRange(-20, 20), _r.RandfRange(-14, 14), _r.RandfRange(-20, 20)); t.A = t.B == Vector3.Zero ? Port() : t.B; do t.B = Port(); while (t.B.DistanceTo(t.A) < 120); t.Bow = new Vector3(_r.RandfRange(-60, 60), _r.RandfRange(-40, 90), 0); t.T = 0; t.Time = t.A.DistanceTo(t.B) / _r.RandfRange(28, 52); }

    // a dash: next to nothing for a moment, then more than the eye can follow
    static float Dash(float t) => t <= 0 ? 0 : 26f * (Mathf.Exp(6.4f * Mathf.Min(t, 1.5f)) - 1);

    public override void _Process(double delta)
    {
        if (SpaceView.I is not { } v) return; float d = (float)delta; _t += d; bool seen = Shown && v.RoomTurn.IsEqualApprox(Basis.Identity); Visible = seen; if (!seen) return;
        // parked, they stand turned with the sky; under way they are where the formation puts them
        bool home = v.Now is SpaceView.Mode.Neptune or SpaceView.Mode.Cruise && !v.Homeward; Basis = home && v.Now == SpaceView.Mode.Neptune ? SpaceMap.TurnSky(v.Turn) * SpaceMap.TurnSky(1).Transposed() : Basis.Identity;
        float cross = v.Now == SpaceView.Mode.Crossing ? v.Cross * SpaceView.CrossSeconds : -1; bool parked = v.Now == SpaceView.Mode.Neptune && v.Turn < 0.001f && v.Away <= 0 || v.Now == SpaceView.Mode.FarSystem && !v.Travelling || v.Now == SpaceView.Mode.Gate && v.Approach >= 1;
        // at the gate the ring is the picture: they draw in before it
        float near = v.Now == SpaceView.Mode.Gate || cross >= 0 && cross < SpaceView.GoAt ? 1 : 0; _fade = Mathf.MoveToward(_fade, near, d * 0.1f + (d == 0 ? 1 : 0));
        for (int i = 0; i < _ships.Count; i++)
        {
            var s = _ships[i]; float go = Order[i].Go; bool first = i < 9; float wish = Mathf.Max(Burn, v.Thrust > 0.05f ? v.Thrust : 0); s.Burn = Mathf.MoveToward(s.Burn, wish, d * (wish > s.Burn ? 0.5f : 0.9f) / (1 + s.Late * 0.4f)); s.Lead = Mathf.Lerp(s.Lead, 90f * s.Burn * (1.2f - s.Late * 0.3f), 1 - Mathf.Exp(-d * 0.10f));
            var at = s.Home.Lerp(new Vector3(s.Home.X * 0.62f, s.Home.Y * 0.8f, s.Home.Z * 0.82f), _fade) + new Vector3(Mathf.Sin(_t * 0.11f + s.Phase) * 4, Mathf.Sin(_t * 0.083f + s.Phase * 2) * 3, Mathf.Sin(_t * 0.061f + s.Phase) * 6 - s.Lead); float dash = 0, burn = s.Burn, flash = 0; bool away = false;
            if (cross >= 0)
            {
                if (cross < SpaceView.OutAt)
                {
                    float t = cross - go; if (t > -0.9f) burn = Mathf.Max(burn, Mathf.Clamp((t + 0.9f) / 0.7f, 0, 1.6f)); if (t > 0) { dash = Dash(t); at.X *= 1 / (1 + dash * 0.0012f); at.Y *= 1 / (1 + dash * 0.0012f); at.Z -= dash; away = dash > 60000; flash = Mathf.Exp(-Mathf.Max(0, t - 1.02f) * 5.5f) * (t > 0.95f ? 1 : 0); }
                }
                else if (!first)
                {
                    float t = cross - SpaceView.OutAt - 1.1f - (i - 9) * 1.15f; if (t < 0) away = true; else { float back = Dash(Mathf.Max(0, 0.95f - t)); at.Z += back; burn = Mathf.Max(burn, 1.2f * Mathf.Exp(-t * 0.8f)); away = back > 60000; flash = t < 0.5f ? Mathf.Exp(-t * 7f) : 0; dash = back; }
                }
            }
            s.Root.Visible = !away; s.Root.Position = at; s.Root.Rotation = new Vector3(Mathf.Sin(_t * 0.05f + s.Phase) * 0.010f, Mathf.Sin(_t * 0.043f + s.Phase) * 0.016f, Mathf.Sin(_t * 0.037f + s.Phase) * 0.03f);
            float f = burn * (1 + 0.05f * Mathf.Sin(_t * 29 + s.Phase)); foreach (var m in s.Glows) m.SetInstanceShaderParameter(LevelName, 0.12f + burn); foreach (var c in s.Cones) c.Visible = burn > 0.02f; foreach (var m in s.Plumes) m.SetShaderParameter(PowerName, Mathf.Min(1.2f, f)); foreach (var m in s.Flares) m.SetShaderParameter(PowerName, f * 0.55f + (dash > 1 ? 0.8f : 0));
            float beat = Mathf.PosMod(_t * 0.62f + s.Phase, 1); s.Strobe.SetShaderParameter(PowerName, beat < 0.07f ? 7f : beat is > 0.14f and < 0.18f ? 4f : 0.12f);
            // the spark where a ship leaves this sky or comes into it
            s.Flash.Visible = flash > 0.01f; if (flash > 0.01f) { var dir = at.Normalized(); float far = Mathf.Min(at.Length(), 30000); s.Flash.Position = dir * far; s.Flash.Scale = Vector3.One * far * (s.Id is "forge" or "harvester" or "cradle" ? 0.20f : 0.12f); s.FlashMat.SetShaderParameter(PowerName, flash * 2.2f); }
            s.Trail.Visible = dash > 60 && !away; if (s.Trail.Visible) { s.Trail.Position = at; s.TrailMat.SetShaderParameter(BackName, Mathf.Min(dash * 0.75f, 40000)); s.TrailMat.SetShaderParameter(WideName, s.Radius * 1.6f); }
            if (s.Trail.Visible) s.TrailMat.SetShaderParameter(PowerName, cross < SpaceView.OutAt ? 1.4f : -1.1f);
        }
        foreach (var t in _tenders) { t.Dot.Visible = parked; if (!parked) continue; t.T += d; if (t.T >= t.Time) Errand(t); float k = t.T / t.Time; k = k * k * (3 - 2 * k); t.Dot.Position = t.A.Lerp(t.B, k) + t.Bow * Mathf.Sin(k * Mathf.Pi); t.Mat.SetShaderParameter(PowerName, (1.0f + 0.5f * Mathf.Sin(_t * 5 + t.Time)) * Mathf.Min(1, Mathf.Min(t.T, t.Time - t.T))); }
        _was = v.Now;
    }
    /// <summary>Everyone back in place at once, for a cut or a loaded save.</summary>
    public void Settle() { foreach (var s in _ships) { s.Lead = 0; s.Burn = Burn; } }
}

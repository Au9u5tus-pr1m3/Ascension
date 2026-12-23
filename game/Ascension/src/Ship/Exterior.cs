using Godot;

namespace Ascension;

/// <summary>
/// The Ark from outside: two armoured hulls, the lit trench between them, five engines and four forward jets.
/// From inside the ship only the prows and the trench walls are drawn, because those are what the glass looks out on.
/// </summary>
public partial class Exterior : Node3D
{
    public static Exterior? I { get; private set; }
    /// <summary>Main engines, 0 to 1. Eases by itself, so it can be set in one step.</summary>
    public float Thrust;
    /// <summary>Forward jets on the prow tips, 0 to 1.</summary>
    public float Brake;
    /// <summary>True when everything is drawn, for the outside camera.</summary>
    public bool Outside { get; private set; }
    /// <summary>Strength of the small windows, for a dimmed or sleeping ship.</summary>
    public float Windows { get => _windows; set { _windows = value; _win?.SetShaderParameter("energy", 4.2f * value); } }

    float _windows = 1f, _thrust, _brake, _heat; ShaderMaterial? _win, _hot, _jet, _engine; readonly List<Node3D> _always = new(), _outer = new();
    sealed class Plume { public MeshInstance3D[] Cones = []; public ShaderMaterial[] Mats = []; public MeshInstance3D Flare = null!; public ShaderMaterial FlareMat = null!; public OmniLight3D? Light; public float Size = 1; public bool Forward; public float Shine; }
    readonly List<Plume> _plumes = new(); static readonly Dictionary<string, Material> Coarse = new(); float _sunFar = -1;

    // centre of each nozzle in ship space and its radius
    static readonly (Vector3 At, float R)[] Mains = { (new(-37, -2.6f, 248), 5f), (new(-23.6f, -2.4f, 248), 5f), (new(0, -2, 249), 8.2f), (new(23.6f, -2.4f, 248), 5f), (new(37, -2.6f, 248), 5f) };
    static readonly (Vector3 At, float R)[] Jets = { (new(-24.4f, -3.5f, -52.6f), 2.75f), (new(-17.9f, -3.3f, -52.6f), 2.75f), (new(17.9f, -3.3f, -52.6f), 2.75f), (new(24.4f, -3.5f, -52.6f), 2.75f) };

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        _win = Glow("plume_window"); _win.SetShaderParameter("energy", 4.2f);
        _hot = Glow("plume_glow"); _hot.SetShaderParameter("cold", new Color("#ff5a14")); _hot.SetShaderParameter("hot", new Color("#ff8a30")); _hot.SetShaderParameter("idle", 1.1f); _hot.SetShaderParameter("peak", 7f); _hot.SetShaderParameter("swim", 0.15f);
        _jet = Glow("plume_glow"); _jet.SetShaderParameter("cold", new Color("#ff7a2a")); _jet.SetShaderParameter("idle", 0.55f); _jet.SetShaderParameter("peak", 15f);
        _engine = Glow("plume_glow"); _engine.SetShaderParameter("cold", new Color("#2c5fae")); _engine.SetShaderParameter("idle", 0.45f); _engine.SetShaderParameter("peak", 17f);
        Add("ark_prows", _always, _ => true); Add("ark_trench", _always, n => !n.StartsWith("roof") && !n.StartsWith("end")); Add("ark_hull", _outer, n => n.StartsWith("hull") || n.StartsWith("stern")); Add("ark_engines", _outer, _ => false);
        foreach (var (at, r) in Mains) _plumes.Add(MakePlume(at, r, r > 6 ? 150 : 112, false)); foreach (var (at, r) in Jets) _plumes.Add(MakePlume(at, r * 0.86f, 58, true));
        ShowFor(false); Drive(0);
    }

    static ShaderMaterial Glow(string s) => new() { Shader = GD.Load<Shader>($"res://shaders/ship/{s}.gdshader") };

    /// <summary>Load one model. Parts the test accepts are drawn again in the mirror for the port side.</summary>
    void Add(string file, List<Node3D> to, Func<string, bool> both)
    {
        var p = $"res://assets/models/ext/{file}.glb"; if (!ResourceLoader.Exists(p) || GD.Load<PackedScene>(p) is not { } s) { GD.Print($"[exterior] no model yet: {file}"); return; }
        var a = s.Instantiate<Node3D>(); AddChild(a); Dress(a); to.Add(a);
        var b = new Node3D { Name = file + "_port", Scale = new Vector3(-1, 1, 1) }; AddChild(b); to.Add(b); int n = 0;
        foreach (var c in a.GetChildren()) if (c is Node3D d && (both(d.Name) || d.Name.ToString().StartsWith("glow_jet"))) { b.AddChild(d.Duplicate()); n++; }
        if (n == 0) { to.Remove(b); b.QueueFree(); }
    }

    void Dress(Node n)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null)
        {
            bool glow = true;
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                var name = mi.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; Material m = name switch { "glow_win" => _win!, "glow_heat" => _hot!, "glow_jet" => _jet!, "glow_engine" => _engine!, _ => Big(name) }; if (!name.StartsWith("glow_")) glow = false; mi.SetSurfaceOverrideMaterial(i, m);
            }
            mi.GIMode = GeometryInstance3D.GIModeEnum.Disabled; mi.LodBias = 1.6f; if (glow) mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach (var c in n.GetChildren()) Dress(c);
    }

    /// <summary>The ship's own materials with their wear drawn at the size of a hull, not a handrail.</summary>
    static Material Big(string name)
    {
        if (Coarse.TryGetValue(name, out var hit)) return hit; var m = Mats.Get(name == "" ? "hull" : name);
        if (m is ShaderMaterial s && s.GetShaderParameter("scale").VariantType == Variant.Type.Float)
        {
            float k = name.StartsWith("hull") ? 1.5f : 0.26f; var d = (ShaderMaterial)s.Duplicate(); d.SetShaderParameter("scale", (float)s.GetShaderParameter("scale") * k); d.SetShaderParameter("pattern_scale", (float)s.GetShaderParameter("pattern_scale") * k);
            if (name == "amber") { d.SetShaderParameter("scratch", 1.0f); d.SetShaderParameter("wear", 1.4f); } if (name == "copper") d.SetShaderParameter("rough", 0.38f); m = d;
        }
        Coarse[name] = m; return m;
    }

    // ------------------------------------------------ exhaust
    static ArrayMesh Cone(float r0, float r1, float r2, float len, int sides = 40, int rows = 26)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i <= rows; i++) for (int j = 0; j <= sides; j++)
        {
            float t = i / (float)rows; t = t * t * 0.6f + t * 0.4f; float r = t < 0.12f ? Mathf.Lerp(r0, r1, Mathf.SmoothStep(0, 1, t / 0.12f)) : Mathf.Lerp(r1, r2, Mathf.Pow((t - 0.12f) / 0.88f, 0.8f)), a = j / (float)sides * Mathf.Tau;
            st.SetUV(new Vector2(j / (float)sides, t)); st.SetNormal(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.02f).Normalized()); st.AddVertex(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, t * len));
        }
        int w = sides + 1; for (int i = 0; i < rows; i++) for (int j = 0; j < sides; j++) { int a = i * w + j; st.AddIndex(a); st.AddIndex(a + 1); st.AddIndex(a + w); st.AddIndex(a + 1); st.AddIndex(a + w + 1); st.AddIndex(a + w); }
        return st.Commit();
    }

    Plume MakePlume(Vector3 at, float r, float len, bool forward)
    {
        var p = new Plume { Forward = forward, Size = r }; var root = new Node3D { Position = at - new Vector3(0, 0, forward ? -r * 0.5f : r * 0.5f), RotationDegrees = forward ? new Vector3(0, 180, 0) : Vector3.Zero }; AddChild(root); (forward ? _always : _outer).Add(root);
        ShaderMaterial Mat(string s, params (string, Variant)[] v) { var m = Glow(s); foreach (var (k, x) in v) m.SetShaderParameter(k, x); return m; }
        float seed = at.X * 0.37f; var ms = new[] { Mat("plume", ("radius", r), ("reach", len), ("seed", seed), ("core", 0f)), Mat("plume", ("radius", r * 0.55f), ("reach", len * 0.62f), ("seed", seed + 4), ("core", 1f)), Mat("plume_heat", ("seed", seed)) };
        var shapes = new[] { Cone(r * 0.80f, r * 0.94f, r * 1.7f, len), Cone(r * 0.50f, r * 0.42f, r * 0.20f, len * 0.62f), Cone(r * 0.9f, r * 1.25f, r * 1.9f, len * 0.7f, 24, 10) };
        p.Mats = ms; p.Cones = shapes.Select((s, i) => { var n = new MeshInstance3D { Mesh = s, MaterialOverride = ms[i], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 4 }; root.AddChild(n); return n; }).ToArray(); ms[2].RenderPriority = -1;
        p.FlareMat = Mat("plume_flare"); p.Flare = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = p.FlareMat, Scale = Vector3.One * r * 7.5f, Position = new Vector3(0, 0, r * 0.9f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = r * 6 }; root.AddChild(p.Flare);
        if (forward ? Mathf.Abs(at.X) < 20 : true) { p.Light = new OmniLight3D { LightColor = new Color("#7fb4ff"), OmniRange = r * 8, OmniAttenuation = 1.1f, ShadowEnabled = false, LightVolumetricFogEnergy = 0, Position = new Vector3(0, 0, r * 1.6f) }; root.AddChild(p.Light); p.Shine = forward ? 5f : 7f; }
        return p;
    }

    /// <summary>From inside, draw only what the glass looks out on. From outside, draw the whole ship and let its shadows reach.</summary>
    public void ShowFor(bool outside)
    {
        Outside = outside; foreach (var n in _outer) n.Visible = outside;
        if (SpaceView.I is { } v && v.Sun != null) { if (_sunFar < 0) _sunFar = v.Sun.DirectionalShadowMaxDistance; v.Sun.DirectionalShadowMaxDistance = outside ? 620 : _sunFar; }
    }

    public override void _Process(double delta) => Drive((float)delta);

    void Drive(float d)
    {
        float step(float now, float want, float up, float down) => Mathf.MoveToward(now, Mathf.Clamp(want, 0, 1), d * (want > now ? up : down));
        _thrust = step(_thrust, Thrust, 0.45f, 0.7f); _brake = step(_brake, Brake, 0.6f, 0.9f); _heat = Mathf.Lerp(_heat, Mathf.Max(_thrust, _brake * 0.6f), 1 - Mathf.Exp(-d * 0.15f));
        _engine?.SetShaderParameter("level", _thrust); _jet?.SetShaderParameter("level", _brake); _hot?.SetShaderParameter("level", _heat);
        float t = (float)Time.GetTicksMsec() * 0.001f;
        foreach (var p in _plumes)
        {
            float k = p.Forward ? _brake : _thrust, f = k * (1 + 0.03f * Mathf.Sin(t * 31 + p.Size) + 0.02f * Mathf.Sin(t * 47)); bool on = k > 0.004f && (p.Forward || Outside);
            foreach (var c in p.Cones) c.Visible = on; p.Flare.Visible = on; if (p.Light != null) { p.Light.Visible = on; p.Light.LightEnergy = p.Shine * f; } if (!on) continue;
            foreach (var m in p.Mats) m.SetShaderParameter("power", f); p.FlareMat.SetShaderParameter("power", f * 0.9f);
        }
    }

    /// <summary>Jump straight to the set thrust and brake, for a cut.</summary>
    public void Snap() { _thrust = Mathf.Clamp(Thrust, 0, 1); _brake = Mathf.Clamp(Brake, 0, 1); _heat = Mathf.Max(_thrust, _brake * 0.6f); Drive(0); }
}

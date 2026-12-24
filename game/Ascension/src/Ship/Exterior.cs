using Godot;

namespace Ascension;

/// <summary>
/// The Ark from outside: two armoured hulls, the lit trench between them, five engines and four forward jets.
/// From inside the ship only the prows are drawn, and for the rooms at the bow the trench as well, because those are what the glass looks out on.
/// Everywhere else the hollows between the hulls are the Stacks (see <see cref="Stacks"/>).
/// Add it once, after SpaceView and Ark: AddChild(new Exterior()). It follows Outside.Shown and the thrust and brake in SpaceView by itself.
/// </summary>
public partial class Exterior : Node3D
{
    public static Exterior? I { get; private set; }
    /// <summary>Main engines, 0 to 1. Eases by itself, so it can be set in one step.</summary>
    public float Thrust;
    /// <summary>Forward jets on the prow tips, 0 to 1.</summary>
    public float Brake;
    /// <summary>Take thrust and brake from SpaceView each frame. Turn off to drive them by hand.</summary>
    public bool Auto = true;
    /// <summary>Extra drawing layer for hulls, so the light thrown up by a planet falls on them and never inside the rooms.</summary>
    public const uint Skin = 1u << 9;
    /// <summary>True when everything is drawn, for the outside camera.</summary>
    public bool IsOutside { get; private set; }
    static readonly string[] GlassRooms = { "glass_bridge", "crown", "bridge_p1", "bridge_s1", "bridge_p3" }; readonly List<ArkModule> _lent = new();
    /// <summary>Strength of the small windows, for a dimmed or sleeping ship.</summary>
    public float Windows { get => _windows; set { _windows = value; _win?.SetShaderParameter(Nm.Of("energy"), 3.4f * value); } }

    float _windows = 1f, _thrust, _brake, _heat; static ShaderMaterial? _win, _hot, _jet, _engine; readonly List<Node3D> _always = new(), _outer = new(), _trench = new(); bool _bow;
    sealed class Plume { public MeshInstance3D[] Cones = []; public ShaderMaterial[] Mats = []; public MeshInstance3D Flare = null!; public ShaderMaterial FlareMat = null!; public OmniLight3D? Light; public float Size = 1; public bool Forward; public float Shine; }
    readonly List<Plume> _plumes = new(); static ShaderMaterial? _hull, _hullFar; float _sunFar = -1; Godot.Environment? _env; bool _fog; float _amb; DirectionalLight3D? _shine, _stars;

    // centre of each nozzle in ship space and its radius
    static readonly (Vector3 At, float R)[] Mains = { (new(-37, -2.6f, 248), 5f), (new(-23.6f, -2.4f, 248), 5f), (new(0, -2, 249), 8.2f), (new(23.6f, -2.4f, 248), 5f), (new(37, -2.6f, 248), 5f) };
    static readonly (Vector3 At, float R)[] Jets = { (new(-24.4f, -3.5f, -52.6f), 2.75f), (new(-17.9f, -3.3f, -52.6f), 2.75f), (new(17.9f, -3.3f, -52.6f), 2.75f), (new(24.4f, -3.5f, -52.6f), 2.75f) };

    public override void _EnterTree() { I = this; global::Ascension.Outside.Shown += ShowFor; }
    public override void _ExitTree() { if (I == this) I = null; global::Ascension.Outside.Shown -= ShowFor; }

    public override void _Ready()
    {
        Lights(); Add("ark_prows", _always, _ => true); Add("ark_trench", _trench, n => !n.StartsWith("roof") && !n.StartsWith("end")); Add("ark_hull", _outer, n => n.StartsWith("hull") || n.StartsWith("stern")); Add("ark_engines", _outer, _ => false); Mouth(Add("ark_bay", _outer, _ => true)); Along();
        Lamps("ark_prows", _always); Lamps("ark_trench", _trench); Lamps("ark_bay", _outer);
        AddChild(_shine = new DirectionalLight3D { Name = "PlanetShine", LightCullMask = Skin, ShadowEnabled = false, LightSpecular = 0.3f, LightVolumetricFogEnergy = 0, LightEnergy = 0, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly });
        // the band of the galaxy is the brightest thing in the sky once the Sun is far behind
        AddChild(_stars = new DirectionalLight3D { Name = "Starlight", LightCullMask = Skin, ShadowEnabled = false, LightSpecular = 0.5f, LightVolumetricFogEnergy = 0, LightEnergy = 0, Visible = false, LightColor = new Color(0.78f, 0.86f, 1f), SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly, Basis = Basis.LookingAt(new Vector3(0.55f, -0.72f, 0.42f), Vector3.Up) });
        foreach (var (at, r) in Mains) _plumes.Add(MakePlume(at, r, r > 6 ? 150 : 112, false)); foreach (var (at, r) in Jets) _plumes.Add(MakePlume(at, r * 0.86f, 58, true));
        ShowFor(false); Drive(0); CallDeferred(nameof(Sync));
    }

    /// <summary>The glowing surfaces, shared by the Ark and the ships that travel with it.</summary>
    static void Lights()
    {
        if (_win != null) return;
        static float Size(string n) => n.StartsWith("hull") ? 1.5f : 0.30f;
        _hull = FineMats.Build("plume_hull", Size, 0.8f, 0.86f, 0.55f); _hullFar = FineMats.Build("plume_hull", n => Size(n) * 1.6f, 0.8f, 0.86f, 0.55f); _hullFar.SetShaderParameter(Nm.Of("soot_aft"), 0f);
        _win = Glow("plume_window"); _win.SetShaderParameter(Nm.Of("energy"), 3.4f);
        _hot = Glow("plume_glow"); _hot.SetShaderParameter(Nm.Of("cold"), new Color("#ff5a14")); _hot.SetShaderParameter(Nm.Of("hot"), new Color("#ff8a30")); _hot.SetShaderParameter(Nm.Of("idle"), 1.1f); _hot.SetShaderParameter(Nm.Of("peak"), 7f); _hot.SetShaderParameter(Nm.Of("swim"), 0.15f);
        _jet = Glow("plume_glow"); _jet.SetShaderParameter(Nm.Of("cold"), new Color("#ff7a2a")); _jet.SetShaderParameter(Nm.Of("idle"), 0.24f); _jet.SetShaderParameter(Nm.Of("peak"), 3.6f);
        _engine = Glow("plume_glow"); _engine.SetShaderParameter(Nm.Of("cold"), new Color("#2c5fae")); _engine.SetShaderParameter(Nm.Of("idle"), 0.35f); _engine.SetShaderParameter(Nm.Of("peak"), 3.0f);
    }
    void Sync() { ShowFor(global::Ascension.Outside.I is { On: true }); Snap(); }
    static ShaderMaterial Glow(string s) => new() { Shader = Keep.Load<Shader>($"res://shaders/ship/{s}.gdshader") };

    /// <summary>Load one model. Parts the test accepts are drawn again in the mirror for the port side.</summary>
    Node3D? Add(string file, List<Node3D> to, Func<string, bool> both)
    {
        var p = $"res://assets/models/ext/{file}.glb"; if (!ResourceLoader.Exists(p) || Keep.Load<PackedScene>(p) is not { } s) { GD.Print($"[exterior] no model yet: {file}"); return null; }
        var a = s.Instantiate<Node3D>(); a.Name = file; AddChild(a); Dress(a); to.Add(a);
        var b = new Node3D { Name = file + "_port", Scale = new Vector3(-1, 1, 1) }; AddChild(b); to.Add(b); int n = 0;
        foreach (var c in a.GetChildren()) if (c is Node3D d && (both(d.Name) || d.Name.ToString().StartsWith("glow_jet"))) { b.AddChild(d.Duplicate()); n++; }
        if (n == 0) { to.Remove(b); b.QueueFree(); } Casters.Give(a, "ext_" + file); Casters.Give(b, "ext_" + file); return a;
    }

    // ------------------------------------------------ what the port windows look along
    // the lab's end windows and the cabin's look past the ship's own flank. From inside the hull is not drawn, so each gets the piece of it that can be seen from there; and the lab, which has a bulkhead in the way, no prow
    readonly Dictionary<string, List<Node3D>> _side = new(); string _from = "?";
    void Along()
    {
        const string p = "res://assets/models/ext/ark_port"; if (!ResourceLoader.Exists(p + ".glb") || Keep.Load<PackedScene>(p + ".glb") is not { } s) return; var a = s.Instantiate<Node3D>(); a.Name = "ark_port"; AddChild(a); Dress(a); Casters.Give(a, "ext_ark_port");
        foreach (var (part, room) in new[] { ("lab", "lab_windows"), ("cabin", "cabin") }) if (a.FindChild(part, true, false) is Node3D n) { n.Visible = false; _side[room] = new() { n }; }
        if (Godot.FileAccess.FileExists(p + ".json")) using (var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(p + ".json"))) foreach (var m in doc.RootElement.GetProperty("markers").EnumerateArray())
        {
            var name = m.GetProperty("name").GetString()!; if (!_side.TryGetValue(name.StartsWith("lamp_lab") ? "lab_windows" : "cabin", out var to)) continue; var at = m.GetProperty("pos"); var q = m.GetProperty("props"); float F(string k, float d) => q.TryGetProperty(k, out var v) ? (float)v.GetDouble() : d;
            var l = new OmniLight3D { Position = new Vector3((float)at[0].GetDouble(), (float)at[1].GetDouble(), (float)at[2].GetDouble()), LightColor = new Color("#ffc58c"), LightEnergy = F("energy", 1.5f), OmniRange = F("range", 9), OmniAttenuation = 1.2f, ShadowEnabled = false, LightCullMask = Skin, LightVolumetricFogEnergy = 0, LightSpecular = 0.5f, Visible = false }; AddChild(l); to.Add(l);
        }
    }
    /// <summary>Which room he looks out of.</summary>
    void Look_(string here) { if (here == _from) return; _from = here; foreach (var (room, l) in _side) foreach (var n in l) n.Visible = room == here; bool prow = here != "lab_windows" || !_side.ContainsKey(here); foreach (var n in new[] { "ark_prows", "ark_prows_port" }) if (GetNodeOrNull<Node3D>(n) is { } q) q.Visible = prow; }

    // ------------------------------------------------ the launch bay
    // the outer face of its door, moved by the Hangar together with the inner one. To port stands its mirror, which never opens
    Node3D? _bay, _outL, _outR, _outPins; Vector3 _outL0, _outR0, _outP0; readonly List<GeometryInstance3D> _bayLines = new(); readonly List<Node3D> _guides = new(); Node3D? _throat; float _gap, _bayWarn;
    void Mouth(Node3D? a)
    {
        if ((_bay = a) == null) return; Node3D? P(string n) => a!.FindChild(n, true, false) as Node3D; _outL = P("mv_out_l"); _outR = P("mv_out_r"); _outPins = P("mv_out_pins"); _outL0 = _outL?.Position ?? default; _outR0 = _outR?.Position ?? default; _outP0 = _outPins?.Position ?? default; _throat = P("glow_throat"); for (int i = 1; i <= 3; i++) if (P($"glow_guide_{i}") is { } g) _guides.Add(g);
        foreach (var root in new[] { a!, GetNodeOrNull<Node3D>("ark_bay_port") }) if (root != null) { foreach (var n in new[] { "line_out_l", "line_out_r" }) if (root.FindChild(n, true, false) is GeometryInstance3D g) { Door.Lined(g); StarSide.Level(g, 0.42f); if (root == a) _bayLines.Add(g); } if (root != a) { StarSide.Level(root.FindChild("glow_throat", true, false) as Node3D, 0.30f); for (int i = 1; i <= 3; i++) StarSide.Level(root.FindChild($"glow_guide_{i}", true, false) as Node3D, 0.12f); } } Bay(0, 0, 0.42f, 0, 0);
    }
    /// <summary>How the door of the launch bay stands: how far the leaves are apart, how far the pins are back, how bright the line in it burns, and whether something is about to pass.</summary>
    public void Bay(float gap, float pins, float lit, float run, float warn)
    {
        if (_bay == null) return; _gap = gap; _bayWarn = warn; if (_outL != null) _outL.Position = _outL0 + new Vector3(0, 0, -6.95f * gap); if (_outR != null) _outR.Position = _outR0 + new Vector3(0, 0, 6.95f * gap); if (_outPins != null) _outPins.Position = _outP0 + new Vector3(0.66f * pins, 0, 0);
        foreach (var g in _bayLines) { g.SetInstanceShaderParameter(Nm.Of("level"), lit); g.SetInstanceShaderParameter(Nm.Of("run"), run); } StarSide.Level(_throat, 0.30f + 0.9f * Mathf.Max(warn, gap)); float t = (float)Time.GetTicksMsec() * 0.001f; for (int i = 0; i < _guides.Count; i++) StarSide.Level(_guides[i], 0.12f + warn * (0.35f + 2.2f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 4.2f + i * 1.0f)), 3)));
        _bay.Visible = IsOutside || gap > 0.001f;
    }

    /// <summary>Work lamps on the hull that wash the plates near the glass. Each has a fitting in the model; both sides get one.</summary>
    void Lamps(string file, List<Node3D> to)
    {
        var p = $"res://assets/models/ext/{file}.json"; if (!Godot.FileAccess.FileExists(p)) return; using var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(p));
        foreach (var m in doc.RootElement.GetProperty("markers").EnumerateArray())
        {
            if (!m.GetProperty("name").GetString()!.StartsWith("lamp")) continue; var a = m.GetProperty("pos"); var at = new Vector3((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble()); var q = m.GetProperty("props"); float F(string k, float d) => q.TryGetProperty(k, out var v) ? (float)v.GetDouble() : d;
            foreach (int s in new[] { 1, -1 }) { var l = new OmniLight3D { Position = at * new Vector3(s, 1, 1), LightColor = new Color("#ffc58c"), LightEnergy = F("energy", 1.2f), OmniRange = F("range", 9), OmniAttenuation = 1.2f, ShadowEnabled = false, LightCullMask = Skin, LightVolumetricFogEnergy = 0, LightSpecular = 0.5f, DistanceFadeEnabled = true, DistanceFadeBegin = 120, DistanceFadeLength = 40 }; AddChild(l); to.Add(l); }
        }
    }

    static void Dress(Node n, bool ark = true)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null)
        {
            bool glow = true;
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                var name = mi.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; Material m = name switch { "glow_win" => _win!, "glow_heat" => _hot!, "glow_jet" => _jet!, "glow_engine" => _engine!, _ when name.StartsWith("glow_") || name.StartsWith("glass") || name == "screen" => Mats.Get(name), _ => ark ? _hull! : _hullFar! }; if (!name.StartsWith("glow_")) glow = false; mi.SetSurfaceOverrideMaterial(i, m);
            }
            mi.GIMode = GeometryInstance3D.GIModeEnum.Disabled; mi.LodBias = 1.6f; mi.Layers = 1 | Skin; if (glow) mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach (var c in n.GetChildren()) Dress(c, ark);
    }

    /// <summary>Another ship of the fleet, dressed and burning gently: harvester, forge, cradle, seedrunner, lantern, warden, or the descender with its gear up. Null when the model is missing. Bow is -Z.</summary>
    public static Node3D? Ship(string id, float burn = 0.35f)
    {
        var p = $"res://assets/models/ext/{id}.glb"; if (!ResourceLoader.Exists(p) || Keep.Load<PackedScene>(p) is not { } s) { GD.Print($"[exterior] no ship called {id}"); return null; }
        Lights(); var n = s.Instantiate<Node3D>(); n.Name = id; Dress(n, false);
        foreach (var c in n.GetChildren()) if (c is MeshInstance3D m && c.Name.ToString().StartsWith("glow_engine"))
        {
            m.SetInstanceShaderParameter(Nm.Of("level"), 0.15f + burn); if (burn <= 0) continue; float r = m.GetAabb().Size.X * 0.5f; var f = Glow("plume_flare"); f.SetShaderParameter(Nm.Of("power"), burn * 0.6f);
            m.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = f, Scale = Vector3.One * r * 11, Position = new Vector3(0, 0, r * 1.4f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = r * 8 });
            var q = Glow("plume"); foreach (var (k, v) in new (string, float)[] { ("power", 0.45f + burn * 0.5f), ("radius", r), ("reach", r * 16), ("core", 0.5f), ("seed", r * 7) }) q.SetShaderParameter(k, v); m.AddChild(new MeshInstance3D { Mesh = Cone(r * 0.8f, r * 0.9f, r * 1.3f, r * 16, 20, 14), MaterialOverride = q, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2 });
        }
        return n;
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
        int w = sides + 1; for (int i = 0; i < rows; i++) for (int j = 0; j < sides; j++) { int a = i * w + j; st.AddIndex(a); st.AddIndex(a + w); st.AddIndex(a + 1); st.AddIndex(a + 1); st.AddIndex(a + w); st.AddIndex(a + w + 1); }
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
        if (forward ? Mathf.Abs(at.X) < 20 : true) { p.Light = new OmniLight3D { LightColor = new Color("#7fb4ff"), OmniRange = forward ? 26 : r * 8, OmniAttenuation = 1.1f, ShadowEnabled = false, LightVolumetricFogEnergy = 0, Position = forward ? new Vector3(Mathf.Sign(at.X) * 7, 1, r * 2.2f) : new Vector3(0, 0, r * 1.6f) }; root.AddChild(p.Light); p.Shine = forward ? 6f : 7f; }      // forward: beside the prow, where the plume swells past it, so that from the chair the edge that hides it is a lit hull and not a black line through the fire
        return p;
    }

    /// <summary>The trench between the hulls: always for the outside camera, and from inside only while he is in one of the rooms at the bow, which look back along the ship.</summary>
    public void Trench(bool bow) { _bow = bow; foreach (var n in _trench) n.Visible = IsOutside || bow; }

    /// <summary>From inside, draw only what the glass looks out on. From outside, draw the whole ship and let its shadows reach.</summary>
    public void ShowFor(bool outside)
    {
        IsOutside = outside; foreach (var n in _outer) n.Visible = outside; if (_bay != null && _gap > 0.001f) _bay.Visible = true; Trench(_bow);
        // the glass rooms are part of the silhouette, wherever Noah happens to be
        if (Ark.I is { } ark) { if (outside) { foreach (var k in GlassRooms) if (ark.Places.TryGetValue(k, out var m) && !m.Visible) { m.Visible = true; _lent.Add(m); } } else { foreach (var m in _lent) if (IsInstanceValid(m)) m.Visible = false; _lent.Clear(); } }
        // no air outside, so no haze: the rooms get theirs back on return
        if (outside && _env == null && GetWorld3D()?.Environment is { } e) { _env = e; _fog = e.VolumetricFogEnabled; _amb = e.AmbientLightEnergy; e.VolumetricFogEnabled = false; e.AmbientLightEnergy = Mathf.Max(_amb, 0.17f); } else if (!outside && _env != null) { _env.VolumetricFogEnabled = _fog; _env.AmbientLightEnergy = _amb; _env = null; }
        if (SpaceView.I is { } v && v.Sun != null) { if (_sunFar < 0) _sunFar = v.Sun.DirectionalShadowMaxDistance; v.Sun.DirectionalShadowMaxDistance = outside ? 620 : _sunFar; }
    }

    public override void _Process(double delta) { Drive((float)delta); Look_(IsOutside || Ark.I is not { } ark ? "" : ark.Here); }

    void Drive(float d)
    {
        if (Auto && SpaceView.I is { } v) { Thrust = v.Thrust; Brake = v.Brake; }
        float step(float now, float want, float up, float down) => Mathf.MoveToward(now, Mathf.Clamp(want, 0, 1), d * (want > now ? up : down));
        _thrust = step(_thrust, Thrust, 0.45f, 0.7f); _brake = step(_brake, Brake, 0.6f, 0.9f); _heat = Mathf.Lerp(_heat, Mathf.Max(_thrust, _brake * 0.6f), 1 - Mathf.Exp(-d * 0.15f));
        _engine?.SetShaderParameter(Nm.Of("level"), _thrust); _jet?.SetShaderParameter(Nm.Of("level"), _brake); _hot?.SetShaderParameter(Nm.Of("level"), _heat);
        if (_shine != null && SpaceView.I is { } sv) { var c = sv.WorldShine; float e = Mathf.Max(c.R, Mathf.Max(c.G, c.B)); _shine.Visible = e > 0.01f; if (e > 0.01f) { _shine.LightColor = new Color(c.R / e, c.G / e, c.B / e).Lerp(new Color(0.80f, 0.90f, 1f), 0.55f); _shine.LightEnergy = e * 0.62f; var to = -sv.WorldDirection; if (to.LengthSquared() > 0.1f) _shine.Basis = Basis.LookingAt(to, Mathf.Abs(to.Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up); } }
        if (_stars != null) { _stars.Visible = IsOutside; float sun = SpaceView.I?.Sun is { Visible: true } q ? q.LightEnergy : 0; _stars.LightEnergy = Mathf.Lerp(0.62f, 0.22f, Mathf.Clamp(sun / 1.1f, 0, 1)); }
        float t = (float)Time.GetTicksMsec() * 0.001f;
        foreach (var p in _plumes)
        {
            float k = p.Forward ? _brake : _thrust, f = k * (1 + 0.03f * Mathf.Sin(t * 31 + p.Size) + 0.02f * Mathf.Sin(t * 47)); bool on = k > 0.004f && (p.Forward || IsOutside);
            foreach (var c in p.Cones) c.Visible = on; p.Flare.Visible = on; if (p.Light != null) { p.Light.Visible = on; p.Light.LightEnergy = p.Shine * f; } if (!on) continue;
            foreach (var m in p.Mats) m.SetShaderParameter(Nm.Of("power"), f); p.FlareMat.SetShaderParameter(Nm.Of("power"), f * 0.22f);
        }
    }

    /// <summary>Jump straight to the set thrust and brake, for a cut.</summary>
    public void Snap() { if (Auto && SpaceView.I is { } v) { Thrust = v.Thrust; Brake = v.Brake; } _thrust = Mathf.Clamp(Thrust, 0, 1); _brake = Mathf.Clamp(Brake, 0, 1); _heat = Mathf.Max(_thrust, _brake * 0.6f); Drive(0); }
}

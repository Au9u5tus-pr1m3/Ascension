using System.Text.Json;
using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The round table in the lab, as a thing: the ring, its five jars, four lenses, four cradles, two glass stores, the arm with the little star,
/// and the world over it. Everything here is on show from anywhere in the room. What it should show is set by <see cref="SurveyTable"/>.
/// </summary>
public partial class LabTable : Node3D
{
    public static readonly float[] JarAz = { -28, -14, 0, 14, 28 }, LensAz = { -72, -62, -52, -42 }, CraftAz = { 43, 54, 65, 76 }; public const float DaysAz = -92, FuelAz = 95, Rim = 1.262f, StandAt = 1.56f, GlobeY = 1.73f;
    static readonly string[] WantSign = { "WantWater", "WantLight", "WantHeat", "WantDepth", "WantDark" };
    /// <summary>The layer of everything here that may throw a shadow in the light of the little star, so that star need not draw the whole hall.</summary>
    public const uint Casts = 1u << 18;
    public LabGlobe Globe { get; private set; } = null!;
    readonly Dictionary<string, Node3D> _part = new(); readonly Dictionary<string, Transform3D> _mark = new(); float _t; Node3D? _star; Vector3 _starAt; OmniLight3D _starLight = null!; MeshInstance3D _flare = null!;
    /// <summary>Everything the table can do by itself runs at this rate: 0 asleep, 1 awake.</summary>
    public float Awake = 1;
    /// <summary>How far the little star has swung from its rest, in degrees.</summary>
    public float Swing;

    /// <summary>A place on the ring: distance from the middle, azimuth in degrees (0 nearest the working eye, growing to its right), height.</summary>
    public static Vector3 P(float r, float az, float y = 0) { float a = Mathf.DegToRad(az); return new Vector3(r * Mathf.Cos(a), y, -r * Mathf.Sin(a)); }

    // ---- one of the five places
    public sealed class Jar { public MeshInstance3D Sign = null!, Base = null!, Ring = null!; public Node3D? Bell; public Vector3 At; public float Level = 0.8f, Want = 0.8f, Fill, Hot; public SampleBody? Life; public OmniLight3D? Lamp; public string Holds = ""; public Color Ink = Hud.Amber; }
    public readonly Jar[] Jars = new Jar[5];
    // ---- one of the four ways of looking
    public sealed class Lens { public MeshInstance3D Sign = null!; public MeshInstance3D? Ring; public Node3D? Knob; public Transform3D At; public float Level = 0.8f, Want = 0.8f, Lift; }
    public readonly Lens[] Lenses = new Lens[4];
    // ---- one of the four cradles, and the craft that belongs in it
    public sealed class Cradle { public MeshInstance3D? Ring; public Transform3D At; public CraftPiece? Craft; public float Glow = 0.4f, Want = 0.4f; public Color Ink = Hud.Amber; public float Turn; }
    public readonly Cradle[] Cradles = new Cradle[4];
    // ---- the two stores
    public sealed class Store { public ShaderMaterial Mat = null!; public MeshInstance3D? Body; public float Level = 0.5f, To = 0.5f, Ghost, GhostTo, Keep, Alarm, Tall = 0.5f; public Vector3 Foot; public MeshInstance3D Sign = null!; public float SignTo = 0.7f, SignNow; }
    public Store Days { get; } = new(); public Store Fuel { get; } = new();

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; const string path = "res://assets/models/ark/lab_windows_table";
        if (ResourceLoader.Exists(path + ".glb") && Keep.Load<PackedScene>(path + ".glb") is { } s) { var m = s.Instantiate<Node3D>(); AddChild(m); Index(m); Callable.From(() => Casters.Give(m, "ark_lab_windows_table")).CallDeferred(); } else GD.Print("[lab] no table yet");
        if (Godot.FileAccess.FileExists(path + ".json"))
        {
            using var d = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path + ".json"));
            foreach (var k in d.RootElement.GetProperty("markers").EnumerateArray()) { Vector3 V(string n) { var a = k.GetProperty(n); return new((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble()); } var r = V("rot"); _mark[k.GetProperty("name").GetString()!] = new Transform3D(Basis.FromEuler(new Vector3(Mathf.DegToRad(r.X), Mathf.DegToRad(r.Y), Mathf.DegToRad(r.Z))), V("pos")); }
        }
        Globe = new LabGlobe { Name = "Globe", Position = new Vector3(0, GlobeY, 0) }; AddChild(Globe); if (_part.TryGetValue("mv_mirror", out var g) && g is MeshInstance3D glass) Globe.Mirror(glass);
        for (int i = 0; i < 5; i++)
        {
            var j = Jars[i] = new Jar { At = M($"jar_{i + 1}", P(1.022f, JarAz[i], 0.966f)).Origin, Bell = Part($"mv_jar_{i + 1}"), Ring = (Part($"glow_jar_{i + 1}") as MeshInstance3D)! }; j.Sign = Signs.Make(WantSign[i], 0.098f); AddChild(j.Sign); j.Sign.Position = j.At + new Vector3(0, 0.080f, 0); j.Base = Signs.Make(WantSign[i], 0.074f, false); AddChild(j.Base); j.Base.Transform = new Transform3D((new Basis(Vector3.Up, Mathf.DegToRad(JarAz[i] + 90)) * new Basis(Vector3.Right, -Mathf.Pi / 2)).Scaled(Vector3.One * 0.074f), j.At + new Vector3(0, -0.0035f, 0));
        }
        for (int i = 0; i < 4; i++) { var l = Lenses[i] = new Lens { At = M($"lens_{i + 1}", new Transform3D(Basis.Identity, P(1.022f, LensAz[i], 0.97f))), Knob = Part($"mv_lens_{i + 1}"), Ring = Part($"glow_lens_{i + 1}") as MeshInstance3D }; l.Sign = Signs.Make(((Scan)i).ToString(), 0.074f, false); AddChild(l.Sign); l.Sign.Transform = l.At * new Transform3D(new Basis(Vector3.Back, -Mathf.DegToRad(LensAz[i])).Scaled(Vector3.One * 0.074f), Vector3.Zero); }
        for (int i = 0; i < 4; i++) Cradles[i] = new Cradle { At = M($"cradle_{i + 1}", new Transform3D(Basis.Identity, P(1.018f, CraftAz[i], 0.97f))), Ring = Part($"glow_craft_{i + 1}") as MeshInstance3D };
        Fit(Days, "days", 1, "Hours", DaysAz); Fit(Fuel, "fuel", 0, "Tank", FuelAz); Fuel.Keep = (float)Stores.ReturnFuel / 100f;
        // the little star
        _star = Part("mv_star"); _starAt = M("star", new Transform3D(Basis.Identity, P(1.017f, 56.5f, 2.205f))).Origin; _starLight = new OmniLight3D { Name = "Star", LightColor = new Color("#ffd3a0"), LightEnergy = 2.3f, OmniRange = 5.5f, OmniAttenuation = 1.25f, LightSize = 0.012f, ShadowEnabled = true, OmniShadowMode = OmniLight3D.ShadowMode.DualParaboloid, ShadowCasterMask = Casts | NoahBody.Seen, ShadowBias = 0.02f, ShadowNormalBias = 0.6f, LightVolumetricFogEnergy = 0.35f, LightSpecular = 0.7f }; AddChild(_starLight);
        _flare = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, Scale = Vector3.One * 0.42f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/flare.gdshader"), RenderPriority = 12 } }; AddChild(_flare);
    }

    Transform3D M(string n, Transform3D or) => _mark.TryGetValue(n, out var t) ? t : or;
    Transform3D M(string n, Vector3 or) => M(n, new Transform3D(Basis.Identity, or));
    public Node3D? Part(string n) => _part.TryGetValue(n, out var p) ? p : null;
    void Index(Node n)
    {
        if (n is Node3D d) _part.TryAdd(n.Name, d);
        if (n is MeshInstance3D { Mesh: { } mesh } mi)
        {
            for (int i = 0; i < mesh.GetSurfaceCount(); i++) { var name = mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; if (name is "mirror" or "store") continue; mi.SetSurfaceOverrideMaterial(i, Mats.Get(name == "glow_star" ? "glow_white" : name == "" ? "graphite" : name)); }
            mi.GIMode = GeometryInstance3D.GIModeEnum.Disabled; mi.Layers |= Casts; var q = n.Name.ToString(); if (q.StartsWith("f_") || q.StartsWith("glow_") || q.StartsWith("glass_") || q.StartsWith("mv_jar") || q.StartsWith("mv_gear") || q.StartsWith("mv_pinion")) mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach (var c in n.GetChildren()) Index(c);
    }
    void Fit(Store s, string name, int kind, string sign, float az)
    {
        s.Mat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/store.gdshader"), RenderPriority = -5 }; s.Mat.SetShaderParameter(Nm.Of("kind"), kind); s.Mat.SetShaderParameter(Nm.Of("tall"), 0.5f); s.Body = Part("mv_" + name) as MeshInstance3D; if (s.Body != null) { s.Body.MaterialOverride = s.Mat; s.Body.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        s.Foot = M("store_" + name, P(1.022f, az, 1.0f)).Origin; s.Sign = Signs.Make(sign, 0.085f); AddChild(s.Sign); s.Sign.Position = s.Foot + new Vector3(0, s.Tall + 0.115f, 0);
    }

    /// <summary>Where a craft stands in its cradle: upright, its bow half turned to the eye.</summary>
    public Transform3D Berth(int i) => new(new Basis(Vector3.Up, Mathf.DegToRad(52)), Cradles[i].At.Origin + new Vector3(0, 0.003f, 0));
    static readonly Color Life = new("#a5d65c");
    /// <summary>The bench is about to show him a jar filling: nothing changes in them until his eyes are there.</summary>
    public bool Wait;
    /// <summary>Put a living thing in one of the five places, or take it away.</summary>
    public void Settle(int i, LifePiece? p)
    {
        if (Wait) return; var j = Jars[i]; string key = p == null ? "" : p.Kind + p.Look; if (j.Holds == key) return; j.Holds = key; j.Life?.QueueFree(); j.Life = null; if (p == null) return;
        var b = SampleBody.Grow(p.Form, p.Look); AddChild(b); float k = Mathf.Min(0.115f / Mathf.Max(0.06f, b.Top), 0.50f); b.Position = j.At - new Vector3(0, 0.002f, 0); b.Scale = Vector3.One * k; b.Shade(0.46f); j.Life = b; j.Fill = 0; j.Lamp ??= new OmniLight3D { LightColor = Life, OmniRange = 0.30f, OmniAttenuation = 0.2f, LightEnergy = 0, ShadowEnabled = false, LightVolumetricFogEnergy = 0, LightSpecular = 0.3f }; if (j.Lamp.GetParent() == null) AddChild(j.Lamp); j.Lamp.Position = j.At + new Vector3(0, 0.150f, 0);
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; float q = 1 - Mathf.Exp(-d * 8); if (Part("mv_gear") is { } gear) gear.RotateY(d * 0.05f * Awake); foreach (var n in new[] { "mv_pinion_1", "mv_pinion_2" }) if (Part(n) is { } p) p.RotateY(-d * 1.6f * Awake);
        if (_star != null) _star.Rotation = new Vector3(0, -Mathf.DegToRad(Swing), 0); var at = new Basis(Vector3.Up, -Mathf.DegToRad(Swing)) * _starAt; _starLight.Position = at; _flare.Position = at; var to = (at - new Vector3(0, GlobeY, 0)).Normalized(); Globe.Star = (GlobalBasis * to).Normalized();
        foreach (var j in Jars)
        {
            j.Level = Mathf.Lerp(j.Level, j.Want, q); j.Fill = Mathf.MoveToward(j.Fill, j.Life != null ? 1 : 0, d * 0.5f); float f = j.Fill * j.Fill * (3 - 2 * j.Fill); Signs.Set(j.Sign, j.Ink, j.Level * (1 - f)); Signs.Set(j.Base, f > 0.5f ? Life : j.Ink, Mathf.Max(0.30f * j.Level, f * 0.9f)); j.Ring?.SetInstanceShaderParameter(Nm.Of("level"), 0.10f + 0.55f * j.Level + 0.4f * f); if (j.Lamp != null) { j.Lamp.LightEnergy = 0.05f * f + 0.4f * f * (1 - f); j.Lamp.Visible = f > 0.01f; } if (j.Life != null) { j.Life.Wake = 0.12f * f; j.Life.Glow = 0.03f * f; j.Life.Spin(_t * 0.15f); }
            if (j.Bell != null) j.Bell.Visible = true;
        }
        foreach (var l in Lenses) { l.Level = Mathf.Lerp(l.Level, l.Want, q); Signs.Set(l.Sign, Hud.Amber, l.Level); l.Ring?.SetInstanceShaderParameter(Nm.Of("level"), 0.06f + 0.6f * l.Level * l.Level); }
        foreach (var c in Cradles) { c.Glow = Mathf.Lerp(c.Glow, c.Want, q); c.Ring?.SetInstanceShaderParameter(Nm.Of("level"), c.Glow); }
        foreach (var s in new[] { Days, Fuel })
        {
            s.Level = Mathf.Lerp(s.Level, s.To, 1 - Mathf.Exp(-d * 3)); s.Ghost = Mathf.Lerp(s.Ghost, s.GhostTo, q); s.SignNow = Mathf.Lerp(s.SignNow, s.SignTo, q); Signs.Set(s.Sign, s.Alarm > 0.5f ? Hud.Alert : Hud.Amber, s.SignNow);
            s.Mat.SetShaderParameter(Nm.Of("clock"), _t); s.Mat.SetShaderParameter(Nm.Of("level"), s.Level); s.Mat.SetShaderParameter(Nm.Of("ghost"), s.Ghost); s.Mat.SetShaderParameter(Nm.Of("keep"), s.Keep); s.Mat.SetShaderParameter(Nm.Of("alarm"), s.Alarm);
        }
    }
}

/// <summary>
/// One of the four landing craft as a piece to be picked up. The plain one is pale and has a dish; the armoured one lies under a dark shield;
/// the deep one carries a tower with a screw through it; the one that can stay has four white tanks and wings.
/// </summary>
public partial class CraftPiece : Node3D
{
    static PackedScene? _scene; public CraftFit Kind { get; private set; } MeshInstance3D? _m; float _dim;
    static readonly string[] Names = { "standard", "armoured", "deep", "long" };
    public CraftPiece(CraftFit fit) => Kind = fit; public CraftPiece() { }
    /// <summary>1 as it is, less when it cannot be sent.</summary>
    public float Dim { set { if (Mathf.Abs(_dim - value) < 0.01f) return; _dim = value; if (_m != null) _m.Transparency = Mathf.Clamp(1 - value, 0, 0.85f); } }
    public override void _Ready()
    {
        const string path = "res://assets/models/ark/lab_windows_craft.glb"; if (_scene == null && ResourceLoader.Exists(path)) _scene = Keep.Load<PackedScene>(path); if (_scene == null) return;
        var all = _scene.Instantiate<Node3D>(); if (all.FindChild("mv_craft_" + Names[(int)Kind], true, false) is MeshInstance3D m) { m.Owner = null; m.GetParent().RemoveChild(m); AddChild(m); m.Transform = Transform3D.Identity; Mats.Dress(m); m.GIMode = GeometryInstance3D.GIModeEnum.Disabled; m.Layers |= LabTable.Casts; m.LodBias = 4; _m = m; Casters.Give(m, "ark_lab_windows_craft"); } all.Free();
    }
}

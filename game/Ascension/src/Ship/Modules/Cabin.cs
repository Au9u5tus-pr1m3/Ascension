using Godot;

namespace Ascension;

/// <summary>
/// Noah's cabin. Gives the soft things their own cloth and wood, dims the ship when he is in here,
/// and keeps one of Mira's forty-eight recordings faintly awake.
/// </summary>
[Module("cabin")]
public partial class Cabin : ArkModule
{
    /// <summary>Raised when Noah uses something here: "bunk", "shelf", "desk" or "window". Return true to take it over; otherwise he just goes and looks.</summary>
    public static Func<string, bool>? OnUse;
    /// <summary>1 while Noah is in the room, 0 outside. Eases between the two.</summary>
    public float Inside { get; private set; }
    /// <summary>Lamps in here, 0 to 1.2. Turn it down for sleep.</summary>
    public float LampLevel { get; set; } = 1f;
    /// <summary>How brightly the first recording glows, on top of its own response to Noah.</summary>
    public float MiraGlow { get; set; }

    Node3D? _lantern, _shade, _bulb, _bulb2, _read, _mira, _cloth; ShaderMaterial? _miraMat; OmniLight3D? _miraLight; readonly Dictionary<Light3D, float> _lamps = new(); float _t, _near, _denied; readonly Dictionary<string, QuietLook> _looks = new(); int _ship = -1; float _shipDb;

    static Color C(string s) => new(s);
    static readonly Dictionary<string, Func<Material?>> Skins = new()
    {
        ["cloth.wall"] = () => PortSide.Shade("cabin_cloth", ("base", C("#3b322a")), ("thread", C("#4d4238")), ("weave", 9f), ("weave_depth", 0.55f), ("nap", 0.5f), ("fuzz", C("#c9a98a")), ("fuzz_amount", 0.4f)),
        ["cloth.pad"] = () => PortSide.Shade("cabin_cloth", ("base", C("#5a4a3b")), ("thread", C("#7a6650")), ("weave", 7f), ("weave_depth", 0.6f), ("nap", 0.7f), ("worn", 0.7f), ("fuzz", C("#e0bd98")), ("fuzz_amount", 0.5f), ("stain", 0.35f)),
        ["cloth.deck"] = () => PortSide.Shade("cabin_cloth", ("base", C("#2c2724")), ("thread", C("#433b34")), ("weave", 5f), ("weave_depth", 0.9f), ("nap", 0.9f), ("worn", 0.9f), ("fuzz", C("#a48c76")), ("fuzz_amount", 0.4f), ("stain", 0.5f)),
        ["cloth.rug"] = () => PortSide.Shade("cabin_cloth", ("base", C("#4a2218")), ("thread", C("#8a6a48")), ("weave", 4.5f), ("weave_depth", 1.1f), ("nap", 0.8f), ("pattern", 1), ("worn", 0.8f), ("fuzz", C("#d49a72")), ("fuzz_amount", 0.5f), ("stain", 0.4f)),
        ["cloth.sheet"] = () => PortSide.Shade("cabin_cloth", ("base", C("#a89a86")), ("thread", C("#c4b7a2")), ("weave", 12f), ("weave_depth", 0.35f), ("nap", 0.4f), ("fuzz", C("#ffe9cc")), ("fuzz_amount", 0.3f), ("stain", 0.25f)),
        ["cloth.blanket"] = () => PortSide.Shade("cabin_cloth", ("base", C("#6a3c20")), ("thread", C("#96602f")), ("weave", 4f), ("weave_depth", 1.0f), ("nap", 1.0f), ("pattern", 2), ("fuzz", C("#ffbe84")), ("fuzz_amount", 0.6f), ("stain", 0.2f)),
        ["cloth.coat"] = () => PortSide.Shade("cabin_cloth", ("base", C("#2b2d30")), ("thread", C("#45474a")), ("weave", 7f), ("weave_depth", 0.8f), ("pattern", 2), ("fuzz", C("#b7b2aa")), ("fuzz_amount", 0.5f)),
        ["cloth.shade"] = () => PortSide.Shade("cabin_cloth", ("base", C("#a07b52")), ("thread", C("#c9a273")), ("weave", 9f), ("weave_depth", 0.5f), ("through", 1.5f), ("through_tint", C("#ff9a4a")), ("stain", 0.3f)),
        ["cloth.lantern"] = () => PortSide.Shade("cabin_cloth", ("base", C("#a98a66")), ("thread", C("#d2b48c")), ("weave", 8f), ("weave_depth", 0.5f), ("through", 1.05f), ("through_tint", C("#ff9f55")), ("stain", 0.35f)),
        ["cloth.paper"] = () => PortSide.Shade("cabin_cloth", ("base", C("#b49c74")), ("thread", C("#8c7048")), ("pattern", 3), ("weave_depth", 0.05f), ("nap", 0.35f), ("fuzz_amount", 0.1f), ("stain", 0.5f)),
        ["leather.pad"] = () => PortSide.Shade("cabin_cloth", ("base", C("#3e2a1c")), ("thread", C("#6d4b31")), ("pattern", 4), ("worn", 0.9f), ("fuzz_amount", 0.12f), ("stain", 0.4f)),
        ["leather.seat"] = () => PortSide.Shade("cabin_cloth", ("base", C("#4a2f1d")), ("thread", C("#8a6040")), ("pattern", 4), ("worn", 1.0f), ("fuzz_amount", 0.1f), ("stain", 0.4f)),
        ["leather.book"] = () => PortSide.Shade("cabin_cloth", ("base", C("#33251c")), ("thread", C("#5e4530")), ("pattern", 4), ("worn", 1.0f), ("fuzz_amount", 0.1f)),
        ["wood.desk"] = () => PortSide.Shade("cabin_wood", ("along", new Vector3(0, 0, 1)), ("pith", new Vector3(-7.95f, 0.52f, 0)), ("rings", 78f), ("polish", 0.62f), ("worn", 0.85f)),
        ["wood.shelf"] = () => PortSide.Shade("cabin_wood", ("along", new Vector3(1, 0, 0)), ("pith", new Vector3(0, 1.1f, 3.9f)), ("rings", 95f), ("polish", 0.55f), ("early", C("#7a4c2a")), ("late", C("#3a1f10"))),
        ["wood.rail"] = () => PortSide.Shade("cabin_wood", ("along", new Vector3(0.7f, 0, 0.7f)), ("pith", new Vector3(-5f, 0.4f, 7f)), ("rings", 26f), ("polish", 0.75f), ("early", C("#6e4325")), ("late", C("#371d0f"))),
        ["wood.rx"] = () => Rail(new Vector3(1, 0, 0)), ["wood.ry"] = () => Rail(new Vector3(0, 1, 0)), ["wood.rz"] = () => Rail(new Vector3(0, 0, 1)),
        ["wood.chair"] = () => PortSide.Shade("cabin_wood", ("along", new Vector3(0, 1, 0.12f)), ("pith", new Vector3(-7.02f, 0, 8.50f)), ("rings", 70f), ("polish", 0.7f), ("early", C("#80512c")), ("late", C("#432512")), ("worn", 1f)),
        ["glow_mira"] = () => { var s = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/glow.gdshader") }; s.SetShaderParameter("tint", new Color(1f, 0.80f, 0.52f)); s.SetShaderParameter("energy", 2.4f); return s; },
    };
    static Material? Rail(Vector3 along) => PortSide.Shade("cabin_wood", ("along", along), ("pith", new Vector3(-5.03f, 0.71f, 7.04f)), ("rings", 60f), ("polish", 0.75f), ("early", C("#6e4325")), ("late", C("#3b2011")), ("worn", 0.9f));
    static readonly Dictionary<string, Material?> Made = new();
    static Material? Skin(string n) { if (!Skins.TryGetValue(n, out var f)) return null; if (!Made.TryGetValue(n, out var m)) Made[n] = m = f(); return m; }

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        if (Model != null) PortSide.Reskin(Model, n => Skin(n) ?? PortSide.Pane(n));
        _lantern = Part("mv_lantern"); _shade = Part("glow_shade"); _bulb = Part("glow_bulb"); _bulb2 = Part("glow_lantern"); _read = Part("glow_reading"); _mira = Part("glow_mira"); PortSide.Level(_mira, 0);
        foreach (var c in GetChildren()) if (c is Light3D l) { if (l.Name == "omni_mira") _miraLight = l as OmniLight3D; else if (l.Name != "spot_window") _lamps[l] = l.LightEnergy; if (l is OmniLight3D o) { o.LightSize = 0.05f; o.ShadowBias = 0.03f; o.ShadowNormalBias = 0.7f; } }
        foreach (var n in new[] { "glow_shade", "glow_lantern", "glow_bulb", "mv_lantern", "glow_reading" }) if (Part(n) is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Look("bunk", "Lie down", 62, 1.6f); Look("shelf", "Touch the recording", 44, 1.1f); Look("desk", "Sit at the desk", 52, 1.2f); Look("window", "Look out", 60, 1.0f);
        if (Mark("fog_out") is { } fo) AddChild(new FogVolume { Position = fo.At.Origin, Size = fo.V("size", new Vector3(8, 10, 24)), Shape = RenderingServer.FogVolumeShape.Box, Material = new FogMaterial { Density = -0.05f, EdgeFade = 0.02f } });        // there is no air out there to catch the light
        _ship = AudioServer.GetBusIndex("Ship"); if (_ship >= 0) _shipDb = AudioServer.GetBusVolumeDb(_ship);
    }

    void Look(string name, string label, float fov, float seconds)
    {
        var q = new QuietLook(); AddChild(q); _looks[name] = q;
        AddUse(name, label, () =>
        {
            if (name == "shelf") { _denied = 1; Sfx.I.At("ui_deny", _mira ?? this, -16); }
            if (OnUse?.Invoke(name) == true) return;
            q.Open(At("view_" + name), fov, seconds);
        }, name == "bunk" ? 1.5f : 1.6f);
    }
    /// <summary>Lie, sit or stand at one of the cabin's places until the player leaves it.</summary>
    public Station? Rest(string name) => _looks.TryGetValue(name, out var q) ? q : null;

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        bool here = PortSide.Inside(this, new Vector3(-9.2f, -0.5f, 3.9f), new Vector3(-2.25f, 3f, 11.1f)); Inside = Mathf.MoveToward(Inside, here ? 1 : 0, d * 0.9f);
        if (_lantern != null) _lantern.Rotation = new Vector3(0.010f * Mathf.Sin(_t * 0.83f), 0, 0.013f * Mathf.Sin(_t * 0.61f + 1));
        float live = LampLevel * (1f + 0.025f * Mathf.Sin(_t * 1.7f) * Mathf.Sin(_t * 0.57f)); foreach (var (l, e) in _lamps) l.LightEnergy = e * live;
        foreach (var g in new[] { _shade, _bulb, _bulb2, _read, _lantern }) PortSide.Level(g, live);
        // she notices him: a slow swell when he is close, a small flinch when he tries to open it
        var m = Mark("mira")?.At.Origin ?? Vector3.Zero; float dist = PortSide.Eye(this) is { } p ? (p - m).Length() : 99; float want = Mathf.Clamp(1.15f - dist / 2.6f, 0, 1); _near = Mathf.Lerp(_near, want, 1 - Mathf.Exp(-d * 0.9f)); _denied = Mathf.MoveToward(_denied, 0, d * 0.7f);
        float glow = _near * (0.62f + 0.38f * Mathf.Sin(_t * 1.15f)) + MiraGlow - _denied * _near * (0.5f + 0.5f * Mathf.Sin(_t * 26f)) * 0.8f; glow = Mathf.Max(0, glow); PortSide.Level(_mira, glow * 0.55f); if (_miraLight != null) { _miraLight.LightEnergy = glow * 0.055f; _miraLight.Visible = Near && glow > 0.01f; }
        if (_ship >= 0 && (here || Inside > 0)) AudioServer.SetBusVolumeDb(_ship, Mathf.Lerp(_shipDb, _shipDb - 13f, PortSide.Ease(Inside)));
    }
    public override void _ExitTree() { if (_ship >= 0 && Inside > 0) AudioServer.SetBusVolumeDb(_ship, _shipDb); }
}

/// <summary>A place to be still: the eye goes there, drifts a little with the pointer, and comes back when asked.</summary>
public partial class QuietLook : Station
{
    Vector3 _lean; float _t; Transform3D _base;
    protected override void Opened() { _lean = Vector3.Zero; _t = 0; _base = ViewAt; }
    protected override void Work(float delta)
    {
        _t += delta; var s = GetViewport().GetVisibleRect().Size; var m = GetViewport().GetMousePosition() / s * 2 - Vector2.One; m += Stick * 0.8f; m = m.Clamp(-Vector2.One, Vector2.One);
        _lean = _lean.Lerp(new Vector3(m.X, m.Y, 0), 1 - Mathf.Exp(-delta * 1.6f));
        ViewAt = _base with { Basis = _base.Basis * Basis.FromEuler(new Vector3(-_lean.Y * 0.30f, -_lean.X * 0.55f, 0)) }; Lean = new Vector3(0, 0.004f * Mathf.Sin(_t * 0.9f), 0);
        if (Input.IsActionJustPressed("use") && _t > 0.4f) Close();
    }
}

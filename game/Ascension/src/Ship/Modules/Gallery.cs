using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>A small dark room that is nearly all window: a long low seat, lamps at the floor, and a brass telescope.</summary>
[Module("gallery")]
public partial class Gallery : ArkModule
{
    Bench _bench = null!; Scope _scope = null!; OmniLight3D _fill = null!;
    /// <summary>The instrument by the glass.</summary>
    public Scope Telescope => _scope;
    public Bench Seat => _bench;
    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model != null) PortSide.Reskin(Model, PortSide.Pane);
        AddChild(_bench = new Bench(this, "bench") { Yaw = 95, Down = 42, Up = 52, Fov = 68 }); AddChild(_scope = new Scope(this));
        if (AddUse("bench", "Sit", _bench.Sit, 2.1f) is { } b) b.When = () => !_bench.Active && !_scope.Active; if (AddUse("scope", "Look through", _scope.Look, 1.5f) is { } s) { s.When = () => !_bench.Active && !_scope.Active; _scope.Offer = s; }
        _well = Parts("recess").Concat(Parts("fine_glass_recess")).ToArray(); foreach (var w in _well) PortSide.Reskin(w, Hull); Outside.Shown += Show; AddChild(_fill = new OmniLight3D { Name = "Shine", Position = new Vector3(0, 1.5f, 7.0f), OmniRange = 7.5f, OmniAttenuation = 0.9f, LightEnergy = 0, LightSpecular = 0.15f, LightVolumetricFogEnergy = 0, ShadowEnabled = false, Visible = false });
    }
    static readonly Dictionary<string, Material?> Plates = new();
    /// <summary>The ship's outer plates seen from three metres off: the same metal, with finer wear than from outside.</summary>
    static Material? Hull(string n)
    {
        if (n is not ("hull" or "hull_pale")) return null; if (Plates.TryGetValue(n, out var had)) return had; var m = (ShaderMaterial)Mats.Get(n).Duplicate(); m.SetShaderParameter(Nm.Of("scale"), 0.55f); m.SetShaderParameter(Nm.Of("bump"), 0.22f); m.SetShaderParameter(Nm.Of("pattern_scale"), 1.6f); m.SetShaderParameter(Nm.Of("scratch"), 0.3f); m.SetShaderParameter(Nm.Of("vary"), 0.34f); return Plates[n] = m;
    }
    // the well in the hull belongs to the view from in here
    Node3D[] _well = []; void Show(bool outside) { foreach (var w in _well) w.Visible = !outside; }
    public override void _ExitTree() => Outside.Shown -= Show;
    public override void _Process(double delta)
    {
        // what the world outside throws in through the glass: as much of it as stands before this window
        if (SpaceView.I is not { } v || !Near) { _fill.Visible = false; return; } var c = v.WorldShine; float k = Mathf.Max(c.R, Mathf.Max(c.G, c.B)), face = Mathf.Clamp(0.42f + 0.75f * GlobalBasis.Z.Dot(v.WorldDirection), 0, 1), e = Mathf.Min(0.9f, k * face * 1.5f);
        _fill.Visible = e > 0.004f; if (_fill.Visible) { _fill.LightColor = new Color(c.R / k, c.G / k, c.B / k); _fill.LightEnergy = e; }
    }
}

/// <summary>
/// The telescope. E puts his eye to it, the mouse turns it on its column, the wheel brings things closer, E steps back.
/// Whatever he holds in the middle is named beside the picture: the Sun or the star, the world below, the gate, the ships that travel with them.
/// </summary>
public partial class Scope : Station
{
    readonly ArkModule _m; readonly Node3D? _yaw, _tube; CanvasLayer _layer = null!; ScopeSheet _sheet = null!;
    Vector2 _aim = new(-0.10f, 0.06f), _want = new(-0.10f, 0.06f); float _near = 8, _nearWant = 8, _dark = 1, _tick; bool _inside, _out; Transform3D _pivot;
    const float Side = 70, Up = 46, Down = 52, Least = 4, Most = 22;
    /// <summary>How much closer things look, and how far the dark round the picture has opened.</summary>
    public float Power => _near;
    public float Open_ => _dark; public bool Inside => _inside; public float Since { get; private set; }
    public string Seen { get; private set; } = ""; public string About { get; private set; } = ""; public float Named { get; private set; } string _held = ""; float _heldFor;
    /// <summary>Which way it points, from the ship.</summary>
    public Vector3 Towards => (_m.GlobalBasis * Turned * Vector3.Back).Normalized();

    public Scope(ArkModule m) { _m = m; Name = "Scope"; _yaw = m.Part("mv_scope_yaw"); _tube = m.Part("mv_scope_tube"); }
    public override void _Ready()
    {
        _pivot = _m.Mark("scope_eye") is { } e ? new Transform3D(Basis.Identity, e.At.Origin + new Vector3(0, 0, 0.70f)) : Transform3D.Identity;
        _layer = new CanvasLayer { Layer = 20, Visible = false }; AddChild(_layer); _layer.AddChild(_sheet = new ScopeSheet(this)); Pose();
    }
    /// <summary>The tube's turn in the room: towards the glass is +Z, left of it is +X.</summary>
    Basis Turned => new Basis(Vector3.Up, _aim.X) * new Basis(Vector3.Right, -_aim.Y);
    void Pose()
    {
        if (_yaw != null) _yaw.Rotation = new Vector3(0, _aim.X, 0); if (_tube != null) _tube.Rotation = new Vector3(-_aim.Y, 0, 0); if (Offer is not { } o || !IsInsideTree()) return;
        // where he stands and where his hand goes turn with it
        var foot = _pivot.Origin + new Basis(Vector3.Up, _aim.X) * new Vector3(0, 0, -1.02f); o.Position = foot with { Y = 0 }; o.Hand = _m.GlobalTransform * new Transform3D(Turned * new Basis(Vector3.Up, Mathf.Pi), _pivot.Origin + Turned * new Vector3(0.075f, 0.02f, -0.43f));
    }
    /// <summary>The offer to look through it, which moves with the eyepiece.</summary>
    public UsePoint? Offer; bool _touched, _aimed; float _rest;
    /// <summary>Until somebody touches it, it stands a little to one side of something worth finding, and follows it as the sky turns.</summary>
    void Rest(float d)
    {
        if (_touched || !_m.Near || SpaceView.I is null || (_rest -= d) > 0) return; _rest = 1; if (_aimed && Noah.I is { } n && n.GlobalPosition.DistanceTo(_m.GlobalPosition) < 11) return;      /* not while he looks at it */ var eye = _m.GlobalTransform * _pivot.Origin; var outward = _m.GlobalBasis.Z; float best = -1; Vector2 to = _aim;
        foreach (var (dir, size, name, _) in Things(eye))
        {
            var at = dir; bool world = size > 0.3f; if (world) { float a = dir.AngleTo(outward); at = a <= size ? outward : dir.Slerp(outward, size / a); } var l = _m.GlobalBasis.Transposed() * at; var q = new Vector2(Mathf.Atan2(l.X, l.Z), Mathf.Asin(Mathf.Clamp(l.Y, -1, 1))); if (!world) q += new Vector2(l.X > 0 ? -0.045f : 0.045f, -0.026f);
            if (q != Held(q)) continue; float s = (name == "Gate 4" ? 3 : world ? 2.5f : size > 0.012f ? 2 : 1) - q.Length() * 0.2f; if (s > best) { best = s; to = q; }
        }
        if (best > 0) { _aimed = true; _aim = _want = to; Pose(); }
    }
    Transform3D Eye(float back) => _m.GlobalTransform * new Transform3D(Turned * new Basis(Vector3.Up, Mathf.Pi), _pivot.Origin + Turned * new Vector3(0, 0, -back));
    /// <summary>Beyond the hull, with nothing of the ship in the way. What he looks at is so far off that it makes no difference.</summary>
    Transform3D Out => _m.GlobalTransform * new Transform3D(Turned * new Basis(Vector3.Up, Mathf.Pi), new Vector3(_pivot.Origin.X, 1.5f, 14.5f));

    MeshInstance3D? _deep; ShaderMaterial? _deepMat;
    /// <summary>With his eye to it the sky fills with stars too faint to see without, and the bright ones are points again, however close he looks.</summary>
    void Sky(bool on)
    {
        if (SpaceView.I?.GetNodeOrNull<MeshInstance3D>("Sky")?.MaterialOverride is not ShaderMaterial sky || SpaceView.I is not { } v) { if (_deep != null) _deep.Visible = false; return; }
        bool shift = v.Now is SpaceView.Mode.Gate or SpaceView.Mode.Crossing; if (!shift) sky.SetShaderParameter(Nm.Of("star_smear"), on ? 0.6f / _near : 1f); if (!on) { if (_deep != null) _deep.Visible = false; return; }
        if (_deep == null) { _deepMat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ship/scope_stars.gdshader"), RenderPriority = -90 }; _deep = new MeshInstance3D { Name = "DeepSky", TopLevel = true, Mesh = new BoxMesh { Size = Vector3.One * 40000 }, MaterialOverride = _deepMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, ExtraCullMargin = 16384, IgnoreOcclusionCulling = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(_deep); }
        bool far = v.Now == SpaceView.Mode.FarSystem; _deep.Visible = true; _deep.GlobalPosition = Cam.GlobalPosition; _deepMat!.SetShaderParameter(Nm.Of("band_map"), sky.GetShaderParameter(far ? "band_far" : "band_home")); _deepMat.SetShaderParameter(Nm.Of("rich"), 1.7f); _deepMat.SetShaderParameter(Nm.Of("turn"), sky.GetShaderParameter(far ? "far_sky" : "home_sky"));
        var to = v.WorldCentre - Cam.GlobalPosition; bool globe = v.Now is SpaceView.Mode.Neptune or SpaceView.Mode.FarSystem && v.GlobeRadius > 0 && to.Length() > v.GlobeRadius; var d = to.Normalized(); _deepMat.SetShaderParameter(Nm.Of("disc"), globe ? new Vector4(d.X, d.Y, d.Z, Mathf.Cos(Mathf.Min(1.55f, Mathf.Asin(v.GlobeRadius / to.Length()) * 1.015f))) : new Vector4(0, 0, 1, 2));
        var g = v.GateDirection; _deepMat.SetShaderParameter(Nm.Of("ring"), new Vector4(g.X, g.Y, g.Z, Mathf.Cos(0.016f)));
    }

    public void Look()
    {
        if (Active || Noah.I is not { HasControl: true }) return; _inside = _out = false; _touched = true; _dark = 1; Since = 0; _want = _aim; NoahBody.I?.Take("stand", Stand(), 0.8f); Sfx.I.Play("cloth", -16); Open(Eye(0.70f), 34, 1.15f);
    }
    /// <summary>Scripted play: point it somewhere.</summary>
    public void Point(Vector3 dir, float near) { var l = _m.GlobalBasis.Transposed() * dir.Normalized(); _want = Held(new Vector2(Mathf.Atan2(l.X, l.Z), Mathf.Asin(Mathf.Clamp(l.Y, -1, 1)))); _nearWant = Mathf.Clamp(near, Least, Most); }
    public void Leave() => _out = true;
    Transform3D Stand() { var l = _pivot.Origin + new Basis(Vector3.Up, _aim.X) * new Vector3(0, 0, -0.98f); return _m.GlobalTransform * new Transform3D(new Basis(Vector3.Up, _aim.X + Mathf.Pi), new Vector3(l.X, 0, l.Z)); }
    static Vector2 Held(Vector2 v) => new(Mathf.Clamp(v.X, -Mathf.DegToRad(Side), Mathf.DegToRad(Side)), Mathf.Clamp(v.Y, -Mathf.DegToRad(Down), Mathf.DegToRad(Up)));

    protected override void Opened() { Pointer.Mode = Input.MouseModeEnum.Captured; Locked = true; _layer.Visible = true; Hud.I.Clean = true; }
    protected override void Closing() { NoahBody.I?.Free(0.8f); Hud.I.Clean = false; }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!Active || !_inside || _out) return; if (e is InputEventMouseMotion m) { float k = 0.0019f * Settings.Look * 5.5f / _near; Turn(-m.Relative.X * k, -m.Relative.Y * k * (Settings.InvertY ? -1 : 1)); }
        if (e is InputEventMouseButton { Pressed: true } b && b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { _nearWant = Mathf.Clamp(_nearWant * (b.ButtonIndex == MouseButton.WheelUp ? 1.18f : 1 / 1.18f), Least, Most); Sfx.I.Play("dial_tick", -22, 0.9f + 0.02f * _nearWant); }
    }
    void Turn(float x, float y) => _want = Held(_want + new Vector2(x, y));

    public override void _Process(double delta)
    {
        base._Process(delta); float d = (float)delta; if (!Active) { Rest(d); if (_layer.Visible) { _dark = Mathf.MoveToward(_dark, 1, d * 2.6f); if (_dark >= 1) _layer.Visible = false; } return; }
        if (Leaving) { _dark = Mathf.MoveToward(_dark, 1, d * 2.2f); return; }
        // the dark closes round the eye on the way in, opens on the sky, and closes again before he steps back
        if (!_inside) { Since += d; if (Since > 0.62f) _dark = Mathf.MoveToward(_dark, 0, d * 2.2f); } else if (_out) _dark = Mathf.MoveToward(_dark, 0, d * 5f); else _dark = Mathf.MoveToward(_dark, 1, d * 1.7f);
    }
    protected override void Work(float d)
    {
        if (!_inside) { if (_dark > 0.001f) return; _inside = true; Since = 0; ViewAt = Out; ViewFov = Wide; Sfx.I.Play("knob", -16, 0.8f); return; }
        Since += d; if (Input.IsActionJustPressed(Nm.Of("leave"))) _out = true;
        if (_out) { if (_dark > 0.001f) return; _inside = false; Sky(false); ViewAt = Eye(0.70f); ViewFov = 34; Seen = _held = ""; Named = 0; Close(); return; }
        var s = Pads.Look + Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")); if (s.LengthSquared() > 0.0001f) Turn(-s.X * d * 3f / _near, -s.Y * d * 3f / _near); if (!Pads.On && Input.IsActionPressed(Nm.Of("hurry"))) _nearWant = Mathf.Min(Most, _nearWant + d * 9);
        if (Pads.On) { float pull = Input.GetActionStrength(Nm.Of("grab")) - Input.GetActionStrength(Nm.Of("grab_alt")); if (Mathf.Abs(pull) > 0.05f) { _nearWant = Mathf.Clamp(_nearWant * Mathf.Exp(pull * d * 1.5f), Least, Most); if ((_pull += Mathf.Abs(pull) * d) > 0.11f) { _pull = 0; Sfx.I.Play("dial_tick", -22, 0.9f + 0.02f * _nearWant); } } }
        // a heavy, well oiled thing: it follows the hand and comes to rest
        var was = _aim; _aim = _aim.Lerp(_want, 1 - Mathf.Exp(-d * 6)); _near = Mathf.Lerp(_near, _nearWant, 1 - Mathf.Exp(-d * 5)); Pose(); NoahBody.I?.Carry(Stand()); ViewAt = Out; ViewFov = Wide;
        _tick += (_aim - was).Length(); if (_tick > 0.030f) { _tick = 0; Sfx.I.Play("dial_tick", -31, 1.25f); }
        Find(d); Sky(true);
    }
    float _pull; float Wide => Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(30)) / _near));

    // ------------------------------------------------ what is it?
    static readonly Dictionary<string, (string, string)> Ships = new()
    {
        ["lantern"] = ("Lantern", "carries our messages"), ["warden"] = ("Warden", "watches over the fleet"), ["seedrunner"] = ("Seedrunner", "looks ahead for us"), ["harvester"] = ("Harvester", "brings fuel up from the giants"), ["forge"] = ("Forge", "makes whatever we need"), ["cradle"] = ("Cradle", "studies living things, far from the rest"),
    };
    IEnumerable<(Vector3 Dir, float Size, string Name, string What)> Things(Vector3 eye)
    {
        if (SpaceView.I is not { } v) yield break; bool home = v.Now is SpaceView.Mode.Neptune or SpaceView.Mode.Cruise;
        if (Fleet.I is { Visible: true } f) foreach (var c in f.GetChildren()) if (c is Node3D { Visible: true } n) foreach (var b in n.GetChildren()) if (Ships.TryGetValue(b.Name, out var what)) { var to = n.GlobalPosition - eye; yield return (to.Normalized(), 24 / Mathf.Max(60, to.Length()), what.Item1, what.Item2); }
        var world = v.GlobeRadius > 0 ? v.WorldCentre - eye : Vector3.Zero; bool globe = v.Now is SpaceView.Mode.Neptune or SpaceView.Mode.FarSystem; float disc = globe && v.GlobeRadius > 0 && world.Length() > v.GlobeRadius ? Mathf.Asin(v.GlobeRadius / world.Length()) : 0; bool Hidden(Vector3 dir) => disc > 0 && dir.AngleTo(world) < disc;
        if (!Hidden(v.StarDirection)) yield return (v.StarDirection, 0.006f, home ? "The Sun" : Gate4System.StarName, home ? v.Voyage <= 0 ? "its light left four hours ago" : "falling behind us" : "the star of this system");
        if (!Hidden(v.GateDirection)) yield return (v.GateDirection, 0.006f, "Gate 4", v.FarSide || v.Homeward ? "the way home" : "the way out");
        if (v.Now == SpaceView.Mode.FarSystem) for (int i = 0; i < v.Bodies.Length && i < Gate4System.Worlds.Length; i++) if (i != v.World && !Hidden(v.Bodies[i])) yield return (v.Bodies[i], 0.008f, Gate4System.Worlds[i].Name, "a world of this star");
        if (disc > 0) yield return (world.Normalized(), disc, home ? "Neptune" : Gate4System.Worlds[Mathf.Clamp(v.World, 0, 3)].Name, home ? "winds of two thousand kilometres an hour" : "the world below us");
    }
    void Find(float d)
    {
        var to = -Cam.GlobalBasis.Z; float slack = Mathf.DegToRad(Wide) * 0.13f, best = 99; string name = "", what = "";
        foreach (var (dir, size, n, w) in Things(Cam.GlobalPosition)) if (dir.AngleTo(to) < size + (size < 0.3f ? slack : 0) && size < best) { best = size; name = n; what = w; }
        if (name != _held) { _held = name; _heldFor = 0; } else _heldFor += d;
        bool on = name != "" && _heldFor > 0.45f; if (on && Seen != name && Named <= 0.01f) { Seen = name; About = what; Sfx.I.Play("ui_tick", -24, 0.8f, "Ui"); } Named = Mathf.MoveToward(Named, on && Seen == name ? 1 : 0, d * 2.6f);
    }
}

/// <summary>What stands round the picture: the dark of the eyepiece, the name of what he has found, and the keys the first time.</summary>
public sealed partial class ScopeSheet : Control
{
    readonly Scope _s = null!; ShaderMaterial _mat = null!; static int _shown; float _keys; public ScopeSheet() { } public ScopeSheet(Scope s) => _s = s;
    const float Round = 0.86f;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _mat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ui/eyepiece.gdshader") };
        var r = new ColorRect { Material = _mat, MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true }; AddChild(r); r.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return; float k = _s.Open_, e = k * k * (3 - 2 * k), t = (float)Time.GetTicksMsec() * 0.001f; bool eye = _s.Inside; _mat.SetShaderParameter(Nm.Of("ratio"), Size.X / Mathf.Max(1, Size.Y)); _mat.SetShaderParameter(Nm.Of("glass"), eye ? 1f : 0f); _mat.SetShaderParameter(Nm.Of("open"), eye ? e * Round : e * 2.9f);
        _mat.SetShaderParameter(Nm.Of("slip"), eye ? new Vector2(Mathf.Sin(t * 0.7f) * 0.6f + Mathf.Sin(t * 1.9f) * 0.3f, Mathf.Cos(t * 0.9f) * 0.6f + Mathf.Sin(t * 2.3f + 1) * 0.3f) * 0.006f : Vector2.Zero);
        if (eye && _s.Since < 0.02f && _keys <= 0) _shown++; _keys = Mathf.MoveToward(_keys, eye && _shown <= 2 && _s.Since is > 1.0f and < 9f ? 1 : 0, (float)delta * 1.6f); QueueRedraw();
    }
    void T(string s, Vector2 p, int size, Color c, Font f) { DrawString(f, p + Vector2.Down, s, HorizontalAlignment.Left, -1, size, new Color(0, 0, 0, 0.7f * c.A)); DrawString(f, p, s, HorizontalAlignment.Left, -1, size, c); }
    public override void _Draw()
    {
        if (!_s.Inside) return; var c = Size / 2; float u = Size.Y / 1080f, R = Round * Size.Y / 2, a = _s.Open_ * _s.Open_;
        for (int i = 0; i < 4; i++) { var q = Vector2.Right.Rotated(i * Mathf.Pi / 2); DrawLine(c + q * (R - 20 * u), c + q * (R - 6 * u), Hud.Amber with { A = 0.30f * a }, 1.3f * u, true); }
        // closer: a short scale on the left edge of the barrel
        float p = Mathf.InverseLerp(Mathf.Log(4), Mathf.Log(22), Mathf.Log(_s.Power)), l0 = Mathf.Pi - 0.30f, l1 = Mathf.Pi + 0.30f; DrawArc(c, R + 26 * u, l0, l1, 40, Hud.Pale with { A = 0.16f * a }, 1.4f * u, true); var m = Vector2.Right.Rotated(Mathf.Lerp(l0, l1, p)); DrawLine(c + m * (R + 20 * u), c + m * (R + 34 * u), Hud.Amber with { A = 0.85f * a }, 2.4f * u, true);
        float n = _s.Named * _s.Named * (3 - 2 * _s.Named) * a;
        if (n > 0.01f) { var o = c + new Vector2(R + 30 * u, 0); DrawLine(o, o + new Vector2(34 * u * n, 0), Hud.Amber with { A = 0.8f * n }, 1.6f * u, true); T(_s.Seen, o + new Vector2(50 * u, 4 * u), (int)(31 * u), Hud.Pale with { A = n }, Hud.Sans); T(_s.About, o + new Vector2(51 * u, 34 * u), (int)(18 * u), Hud.Dim with { A = n }, Hud.Sans); }
        if (_keys > 0.01f) { var o = new Vector2(c.X - R - 330 * u, Size.Y - 150 * u); int i = 0; foreach (var (k, w) in new[] { (Pads.Cap("look"), "turn it"), (Pads.On ? $"{Pads.Cap("grab_alt")} {Pads.Cap("grab")}" : "Wheel", "closer"), (Pads.Cap("leave"), "step back") }) { float y = o.Y + i++ * 36 * u, kw = Hud.SansBold.GetStringSize(k, HorizontalAlignment.Left, -1, (int)(17 * u)).X + 16 * u; DrawRect(new Rect2(o.X, y - 18 * u, kw, 25 * u), Hud.Amber with { A = 0.9f * _keys * a }); DrawString(Hud.SansBold, new Vector2(o.X + 8 * u, y), k, HorizontalAlignment.Left, -1, (int)(17 * u), new Color(0.05f, 0.04f, 0.03f, _keys * a)); T(w, new Vector2(o.X + kw + 12 * u, y), (int)(18 * u), Hud.Pale with { A = 0.85f * _keys * a }, Hud.Sans); } }
    }
}

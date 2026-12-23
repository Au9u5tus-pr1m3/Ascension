using Godot;

namespace Ascension;

/// <summary>
/// Noah's room: his picture, built. The glow of its lamps and the light from outside lie on the model itself (art/parts_cabin.py);
/// this turns them up and down, hangs the right piece of sky in the windows, and looks after the few things he can do here.
/// </summary>
[Module("cabin")]
public partial class Cabin : ArkModule
{
    /// <summary>Raised when he uses something here: "bunk", "chair", "lights", "blinds" or "lumen". Return true to take it over.</summary>
    public static Func<string, bool>? OnUse;
    /// <summary>1 while he is in the room, 0 outside. Eases between the two.</summary>
    public float Inside { get; private set; }
    /// <summary>All lamps in here, 0 to 1.2, on top of what he has chosen at the wall.</summary>
    public float LampLevel { get; set; } = 1f;
    /// <summary>What he has chosen: 0 everything, 1 evening (books and bed), 2 night.</summary>
    public int Mood { get; private set; }
    /// <summary>The blinds: 0 open, 1 down.</summary>
    public float Blind { get; private set; }
    public bool BlindsDown { get; set; }

    /// <summary>Things in here that move are drawn on this layer: they take their light from real lamps, everything else carries its own.</summary>
    public const uint Movers = 1u << 16, Gleam = 1u << 17;
    static readonly Vector4[] Moods = { new(1, 1, 1, 1), new(0.10f, 0.85f, 0.75f, 1), new(0, 0.10f, 0.16f, 1) };
    Vector4 _lamps = new(1, 1, 1, 1); float _t, _sleep, _near; Node3D? _lumen; readonly List<(Light3D L, float E, int Of)> _lights = new(); readonly List<(Node3D N, Vector3 At, int Row, int K)> _slats = new(); Vector3 _sky = new(0.2f, 0.4f, 0.8f); int _ship = -1; float _shipDb; ReflectionProbe? _probe; float _probeAt; Vector4 _probeLamps; Vector3 _probeSky;
    /// <summary>The door to the wash room, to the right of the windows as in his picture.</summary>
    public Door? Wash { get; private set; }
    static readonly StringName LampsP = "lamps", SkyP = "sky";

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model == null) return; PortSide.Reskin(Model, CabinSkins.Get);
        var win = At("win_mid").Origin; foreach (var m in CabinSkins.Lit) m.SetShaderParameter(Nm.Of("win_at"), win);
        _lumen = Part("glow_lumen"); foreach (var p in Parts("mv_").Concat(Parts("glow_chair"))) Layer(p, Movers); if (Part("by_window") is VisualInstance3D by) by.Layers |= Gleam; foreach (var p in Parts("glass_")) if (p is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var c in Model.FindChildren("*", "MeshInstance3D", true, false)) if (c is MeshInstance3D mi) mi.LodBias = 64;      // the light lies on the points of the model: none may be left out
        foreach (var p in Parts("mv_blind_")) { var q = p.Name.ToString().Split('_'); _slats.Add((p, p.Position, int.Parse(q[2]), int.Parse(q[3]))); }
        _probe = GetChildren().OfType<ReflectionProbe>().FirstOrDefault(); if (_probe != null) { _probe.CullMask &= ~(Movers | NoahBody.Seen); _probe.AmbientColor = new Color(0.5f, 0.38f, 0.27f); _probe.AmbientColorEnergy = 0.03f; _probe.BlendDistance = 0.6f; }
        Lights(); if (Mark("door2") is { } dm) AddChild(Wash = new Door { Name = "wash_door", Way = ("cabin", "cabin"), Transform = dm.At });
        if (Mark("fog_out") is { } fo) AddChild(new FogVolume { Transform = fo.At, Size = fo.V("size", new Vector3(8, 10, 24)), Shape = RenderingServer.FogVolumeShape.Box, Material = new FogMaterial { Density = -0.05f, EdgeFade = 0.02f } });        // there is no air out there to catch the light
        _ship = AudioServer.GetBusIndex("Ship"); if (_ship >= 0) _shipDb = AudioServer.GetBusVolumeDb(_ship);
        Uses(); if (Alone) { Inside = 1; foreach (var l in GetTree().Root.FindChildren("*", "", true, false).OfType<BodyLamp>()) l.Level = 0.22f; } Turn(); Shine(0, true);
    }
    static void Layer(Node n, uint l) { if (n is VisualInstance3D v) v.Layers = l; foreach (var c in n.GetChildren()) Layer(c, l); }

    // ------------------------------------------------ real lamps: they light him, the chair and whatever else moves, and put the gleam on everything
    void Lights()
    {
        T Add<T>(T l, Transform3D at, string col, float e, int of, uint mask, float spec = 1) where T : Light3D { l.Transform = at; l.LightColor = new Color(col); l.LightEnergy = e; l.LightCullMask = mask; l.LightSpecular = spec; l.LightVolumetricFogEnergy = 0; AddChild(l); _lights.Add((l, e, of)); return l; }
        // only what moves throws a shadow here: the room itself (700,000 triangles in one piece) would else be drawn eight more times for lamps that never light it
        const uint Move = Movers | NoahBody.Seen; var W = Mark("win_mid")!.At; var win = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(125 + 180)), W.Origin);      // shines along its own -Z, into the room
        var a = Add(new AreaLight3D { AreaSize = new Vector2(8.0f, 2.8f), AreaRange = 9f, ShadowEnabled = true, ShadowCasterMask = Move, ShadowBias = 0.05f, ShadowNormalBias = 1.2f }, win, "#8fb8ff", 1.6f, 3, Move);
        Add(new AreaLight3D { AreaSize = new Vector2(8.0f, 2.8f), AreaRange = 9f, ShadowEnabled = false }, win, "#8fb8ff", 0.024f, 3, Gleam, 12f);        // on what stands still only the gleam: its light is already there
        if (Mark("case_mid") is { } c) Add(new AreaLight3D { AreaSize = new Vector2(3.9f, 2.3f), AreaRange = 7f, ShadowEnabled = false }, c.At * new Transform3D(new Basis(Vector3.Up, Mathf.Pi), new Vector3(0, 0.2f, 0.05f)), "#ffa552", 0.55f, 1, Move);
        Add(new OmniLight3D { OmniRange = 7f, OmniAttenuation = 1.0f, ShadowEnabled = true, ShadowCasterMask = Move, LightSize = 0.3f, ShadowBias = 0.05f }, new Transform3D(Basis.Identity, new Vector3(-4.7f, 3.15f, 6.2f)), "#ffbe82", 0.75f, 0, Move);
        if (Mark("door2") is { } w) Add(new SpotLight3D { SpotRange = 5f, SpotAngle = 50, SpotAngleAttenuation = 0.7f, SpotAttenuation = 0.9f, ShadowEnabled = false }, new Transform3D(Basis.LookingAt(new Vector3(-0.50f, -0.62f, -0.60f)), w.At * new Vector3(0.3f, 3.35f, -2.1f)), "#ffc993", 1.5f, 0, 1 | Move);
        if (Mark("niche") is { } n) Add(new OmniLight3D { OmniRange = 3.4f, OmniAttenuation = 1.2f, ShadowEnabled = false }, n.At, "#ffb672", 0.6f, 2, Move);
        if (Mark("lamp_chair_at") is { } h && Part("mv_chair") is { } chair) { var s = new SpotLight3D { SpotRange = 2.2f, SpotAngle = 52, SpotAngleAttenuation = 0.8f, LightColor = new Color("#ffc489"), LightEnergy = 0.5f, LightSpecular = 0.3f, LightSize = 0.05f, LightVolumetricFogEnergy = 0.06f, ShadowEnabled = true, ShadowCasterMask = Move, ShadowBias = 0.03f }; chair.AddChild(s); s.GlobalTransform = GlobalTransform * h.At; _lights.Add((s, 0.5f, 1)); }
    }

    // ------------------------------------------------ the sky in the windows
    /// <summary>
    /// The ship's flank looks away from everything worth seeing, so while his door is shut the whole sky is turned for this room:
    /// the world hangs across all three windows with its edge falling from left to right. Nobody can tell; no hull is seen from in here.
    /// </summary>
    void Turn()
    {
        if (SpaceView.I is not { } v) return; bool on = Alone || _here || _open; if (!on) { Unturn(); return; } if (!_turned) GD.Print("[cabin] the sky is turned for this room"); _turned = true;
        float A(string k, float d) => Shot.I?.Arg(k) is { Length: > 0 } t ? (float)Shot.F(t) : d; var world = v.WorldCentre; float dist = v.GlobeRadius > 0 ? world.Length() / v.GlobeRadius : 99;
        float far = PortSide.Ease((dist - 5f) / 6f); var b = far <= 0 ? World(v, world, dist, A) : far >= 1 ? Galaxy(v, A) : new Basis(World(v, world, dist, A).GetRotationQuaternion().Slerp(Galaxy(v, A).GetRotationQuaternion(), far));
        v.RoomTurn = (new Basis(new Vector3(0.30f, 0.94f, -0.16f).Normalized(), Drift) * b).Orthonormalized();
    }
    /// <summary>A world near by: where its edge crosses the middle window, seen from the door (compass: 0 the bow, -90 port; and height), how it falls to the right, and where its sun stands round it.</summary>
    static Basis World(SpaceView v, Vector3 world, float dist, Func<string, float, float> A)
    {
        float r = Mathf.Asin(1 / Mathf.Max(dist, 1.001f)); var edge = SpaceMap.Dir(A("cabin_az", -92), A("cabin_el", 4.5f)); var right = edge.Cross(Vector3.Up).Normalized(); var up = right.Cross(edge).Normalized(); float f = Mathf.DegToRad(A("cabin_fall", 24)); var inward = (-up * Mathf.Cos(f) - right * Mathf.Sin(f)).Normalized(); var c1 = (edge * Mathf.Cos(r) + inward * Mathf.Sin(r)).Normalized();
        var c0 = world.Normalized(); var s0 = v.StarDirection; s0 = (s0 - c0 * s0.Dot(c0)).Normalized(); var e1 = (edge - c1 * edge.Dot(c1)).Normalized().Rotated(c1, Mathf.DegToRad(A("cabin_sun", 50))); return new Basis(c1, e1, c1.Cross(e1)) * new Basis(c0, s0, c0.Cross(s0)).Transposed();
    }
    /// <summary>The long dark: the golden heart of the galaxy stands in the windows when he leaves, and over the weeks the sky turns along the band until the gate has risen in its place.</summary>
    static Basis Galaxy(SpaceView v, Func<string, float, float> A)
    {
        if (v.FarSide) return new Basis(new Vector3(0.12f, 0.98f, 0.15f).Normalized(), Mathf.DegToRad(64)); var ship = (v.Homeward ? SpaceMap.HomeSky(1, true) : SpaceMap.TurnSky(1)) * SpaceMap.HomeGalaxy.Transposed(); float k = Mathf.DegToRad(Mathf.Lerp(0, 80, PortSide.Ease(v.Homeward ? 0 : A("cabin_voyage", v.Voyage))));
        var c0 = ship * new Vector3(Mathf.Sin(k), 0, Mathf.Cos(k)); var n0 = ship * Vector3.Up; var c1 = SpaceMap.Dir(A("cabin_gaz", -112), A("cabin_gel", 9)); var right = c1.Cross(Vector3.Up).Normalized(); var up = right.Cross(c1).Normalized(); float t = Mathf.DegToRad(A("cabin_tilt", 20)); var n1 = (up * Mathf.Cos(t) + right * Mathf.Sin(t)).Normalized();
        return new Basis(c1, n1, c1.Cross(n1)) * new Basis(c0, n0, c0.Cross(n0)).Transposed();
    }
    bool _turned, _open, _here; Door? _way;
    void Unturn() { if (!_turned) return; _turned = false; GD.Print("[cabin] the sky is back in its place"); if (SpaceView.I is { } v) v.RoomTurn = Basis.Identity; }
    static bool He => Noah.I is { } n && IsInstanceValid(n) && n.IsInsideTree();
    /// <summary>The sky has to be turned before a gap shows and may only go back once the leaves have met again.</summary>
    void Follow()
    {
        if (_way == null && Ark.I?.Gate("cabin_passage", "cabin") is { } g) { _way = g; g.Moved += open => { if (open && IsInsideTree()) { _open = true; Turn(); } }; }
        if (_open && (_way == null || !_way.Asks)) _open = false;
    }
    /// <summary>The room on its own in a test scene, with nobody in it: always lit, always with its own sky. In the ship it never is, not even in the first moments when Noah is still being made.</summary>
    static bool Alone => Ark.I == null && Noah.I == null;

    /// <summary>Out of sight a stop stops thinking, so what it does to the rest of the ship has to be undone first: the sky goes back, and the hush is lifted.</summary>
    public override void SetNear(bool near, bool visible)
    {
        if (!visible) { Inside = 0; _here = _open = false; Unturn(); Hush(); Quiet(); if (_dimmed && He) { _dimmed = false; Noah.I.Lamp.Level = 1; } }
        base.SetNear(near, visible);
    }
    bool _hushed; void Hush() { if (_ship < 0 || Inside <= 0 && !_hushed) return; _hushed = Inside > 0; AudioServer.SetBusVolumeDb(_ship, Mathf.Lerp(_shipDb, _shipDb - 13f, PortSide.Ease(Inside))); }

    // ------------------------------------------------ every frame
    void Shine(float d, bool now = false)
    {
        bool sleep = Sleeper.I is { Asleep: true }; _sleep = Mathf.MoveToward(_sleep, sleep ? 1 : 0, d * 0.5f); var want = Moods[Mood] * LampLevel * Mathf.Lerp(1, 0.10f, PortSide.Ease(_sleep)); _lamps = now ? want : _lamps.Lerp(want, 1 - Mathf.Exp(-d * 3.2f)); Blind = now ? (BlindsDown ? 1 : 0) : Mathf.MoveToward(Blind, BlindsDown ? 1 : 0, d * 0.55f);
        var w = SpaceView.I is { } v ? v.WorldShine : new Color(0.09f, 0.23f, 0.54f); var sky = (new Vector3(w.R, w.G, w.B) * 6.2f + new Vector3(0.060f, 0.064f, 0.080f)) * (1 - 0.94f * Blind); _sky = now ? sky : _sky.Lerp(sky, 1 - Mathf.Exp(-d * 2.5f));
        foreach (var m in CabinSkins.Lit) { m.SetShaderParameter(LampsP, _lamps); m.SetShaderParameter(SkyP, _sky); }
        PortSide.Level(Part("glow_ceil"), _lamps.X); PortSide.Level(Part("glow_shelf"), _lamps.Y); PortSide.Level(Part("glow_bed"), _lamps.Z); PortSide.Level(Part("glow_chair"), _lamps.Y);
        foreach (var (l, e, of) in _lights) { if (of == 3) { float k = Mathf.Max(_sky.X, Mathf.Max(_sky.Y, _sky.Z)); l.LightEnergy = e * k; l.LightColor = new Color(_sky.X / k, _sky.Y / k, _sky.Z / k).Lerp(Colors.White, 0.15f); } else l.LightEnergy = e * (of switch { 0 => _lamps.X, 1 => _lamps.Y, _ => _lamps.Z }); l.Visible = Near && l.LightEnergy > 0.004f; }
        foreach (var (n, at, row, k) in _slats) { float s = PortSide.Ease(Mathf.Clamp(Blind * 1.2f - (3 - row) * 0.09f, 0, 1)) * 3.02f; n.Position = at - n.Basis.Y * Mathf.Min(s, 3.04f + 0.055f + (k - 1) * 0.012f - (k - 0.5f) * 0.163f); }
        // the mirror of the room is drawn again when its light has changed
        _probeAt -= d; if (_probe != null && (now || _probeAt <= 0 && (_probeLamps.DistanceTo(_lamps) > 0.04f || _probeSky.DistanceTo(_sky) > 0.03f))) { _probeAt = 0.4f; _probeLamps = _lamps; _probeSky = _sky; _probe.MaxDistance = _probe.MaxDistance > 30 ? 30 : 30.01f; }
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; Follow(); bool here = _here = Alone || He && PortSide.Inside(this, new Vector3(-13f, -0.5f, 0.6f), new Vector3(-1.75f, 4.3f, 13.4f)); Inside = Mathf.MoveToward(Inside, here ? 1 : 0, d * 0.9f);
        Turn(); Shine(d);
        // the sealed cylinder: a slow swell when he comes close, and nothing more
        var m = Mark("lumen")?.At.Origin ?? Vector3.Zero; float dist = PortSide.Eye(this) is { } p ? (p - m).Length() : 9; _near = Mathf.Lerp(_near, Mathf.Clamp(1.2f - dist / 2.4f, 0, 1), 1 - Mathf.Exp(-d * 0.9f)); PortSide.Level(_lumen, 0.42f + 0.10f * Mathf.Sin(_t * 0.7f) + _near * (0.55f + 0.35f * Mathf.Sin(_t * 1.3f)));
        Hush(); Play(d);
        // his chest lamp is meant for machines; in here it goes down to almost nothing
        if (He && (here || _dimmed)) { _dimmed = Inside > 0; Noah.I.Lamp.Level = Mathf.Lerp(1, 0.22f, PortSide.Ease(Inside)); }
    }
    bool _dimmed;

    // ------------------------------------------------ what he can do here
    CabinChair _sit = null!; QuietLook _peer = null!; UsePoint? _uLamp, _uBlind; Node3D? _chair; float _chair0, _chairTurn; Transform3D _seat0; AudioStreamPlayer3D? _radio; float _tune, _heard; int _bus = -1; float _busDb;
    /// <summary>How far the chair has been turned from where it usually stands, in radians.</summary>
    public float ChairTurn { get => _chairTurn; set { _chairTurn = Mathf.Wrap(value, -Mathf.Pi, Mathf.Pi); if (_chair != null) _chair.Rotation = new Vector3(0, _chair0 + _chairTurn, 0); } }
    /// <summary>The middle of the seat, as the chair stands now.</summary>
    public Transform3D Seat => _chair == null ? At("chair_sit") : _chair.GlobalTransform * _seat0;
    /// <summary>Where he stands when he gets up: in front of the chair, unless the glass is too near, then beside it.</summary>
    public Transform3D StandUp
    {
        get
        {
            var s = Seat; var foot = s.Origin with { Y = GlobalPosition.Y + 0.02f }; float yaw = s.Basis.GetEuler().Y; var win = At("win_mid"); var into = new Basis(Vector3.Up, Mathf.DegToRad(305)) * Vector3.Forward;
            foreach (float a in new[] { 0f, -0.8f, 0.8f, -1.6f, 1.6f, 2.4f, Mathf.Pi }) { var p = foot + new Basis(Vector3.Up, yaw + a) * new Vector3(0, 0, -0.92f); if ((p - win.Origin).Dot(GlobalBasis * into) > 0.42f) return new Transform3D(new Basis(Vector3.Up, yaw + a * 0.5f), p); }
            return At("use_chair");
        }
    }

    void Uses()
    {
        _chair = Part("mv_chair"); if (_chair != null) { _chair0 = _chair.Rotation.Y; _seat0 = _chair.GlobalTransform.AffineInverse() * At("chair_sit"); } AddChild(_sit = new CabinChair { Name = "sit", Room = this }); AddChild(_peer = new QuietLook { Name = "peer" });
        bool Taken(string n) => OnUse?.Invoke(n) == true;
        AddUse("bunk", "Lie down", () => { if (!Taken("bunk")) _peer.Open(At("view_bunk"), 62, 1.6f); }, 1.9f); AddUse("chair", "Sit down", () => { if (!Taken("chair")) _sit.Sit(); }, 1.9f);
        _uLamp = AddUse("lights", "Dim the lights", () => { if (Taken("lights")) return; Mood = (Mood + 1) % 3; Sfx.I.At("knob", this, -14, 0.9f); Name_(); }, 1.5f); _uBlind = AddUse("blinds", "Close the shutters", () => { if (Taken("blinds")) return; BlindsDown = !BlindsDown; Sfx.I.At("chair_glide", this, -17, 0.72f, 12); Name_(); }, 1.6f);
        AddUse("lumen", "Look closer", () => { if (Taken("lumen")) return; Sfx.I.At("ui_deny", _lumen ?? this, -22, 0.8f, 5); _near = 1.6f; _peer.Open(At("view_lumen"), 40, 1.2f); }, 1.5f); Name_();
    }
    void Name_() { if (_uLamp != null) _uLamp.Label = Mood switch { 0 => "Dim the lights", 1 => "Night light", _ => "Lights up" }; if (_uBlind != null) _uBlind.Label = BlindsDown ? "Open the shutters" : "Close the shutters"; }

    // ------------------------------------------------ the radio
    static readonly string[] Pieces = { "mus_walk", "mus_cruise", "mus_recall", "mus_cruise_2", "mus_title", "mus_cruise_3" };
    /// <summary>Which piece plays, or -1 when the radio is off.</summary>
    public int Station { get; private set; } = -1;
    /// <summary>The next piece, and after the last one silence.</summary>
    public void Tune()
    {
        Sfx.I.At("dial_tick", this, -12, 1, 6); _tune = 1; Station++; if (Station >= Pieces.Length) Station = -1; _radio?.Stop(); if (Station < 0 || Sfx.I.Find(Pieces[Station]) is not { } s) return;
        if (_radio == null) { _radio = new AudioStreamPlayer3D { Bus = "Fx", MaxDistance = 16, UnitSize = 3.2f, AttenuationFilterCutoffHz = 7000, AttenuationFilterDb = -10, VolumeDb = -9 }; (Part("mv_chair") ?? this).AddChild(_radio); _radio.GlobalPosition = At("radio").Origin; _radio.Finished += () => { if (Station >= 0) { Station = (Station + 1) % Pieces.Length; if (Sfx.I.Find(Pieces[Station]) is { } n) { _radio!.Stream = n; _radio.Play(); } } }; }
        _radio.Stream = s; _radio.Play();
    }
    /// <summary>While the radio plays, the ship's own music holds back.</summary>
    void Play(float d)
    {
        bool on = Station >= 0 && _here; _tune = Mathf.MoveToward(_tune, 0, d * 1.6f); _heard = Mathf.MoveToward(_heard, on ? 1 : 0, d * 0.7f); if (_bus < 0) { _bus = AudioServer.GetBusIndex("Music"); if (_bus >= 0) _busDb = AudioServer.GetBusVolumeDb(_bus); }
        if (_bus >= 0 && (_heard > 0 || _held)) { if (!_held) _busDb = AudioServer.GetBusVolumeDb(_bus); _held = _heard > 0; AudioServer.SetBusVolumeDb(_bus, Mathf.Lerp(_busDb, -50, PortSide.Ease(_heard))); }
        if (CabinSkins.Radio is { } r) { r.SetShaderParameter(Nm.Of("level"), Station < 0 ? 0f : 0.45f + 0.35f * Mathf.Sin(_t * 2.3f) * Mathf.Sin(_t * 0.9f + 1) + _tune); r.SetShaderParameter(Nm.Of("power"), Mathf.Lerp(0.25f, 1f, Station < 0 ? 0.55f : 1)); r.SetShaderParameter(Nm.Of("station"), (float)Mathf.Max(0, Station)); }
    }
    bool _held;
    /// <summary>He has gone: the radio stops and the ship's music may be heard again.</summary>
    void Quiet() { if (_held && _bus >= 0) AudioServer.SetBusVolumeDb(_bus, _busDb); _held = false; _heard = 0; if (Station >= 0) { Station = -1; _radio?.Stop(); } }

    // ------------------------------------------------
    public override void _ExitTree() { Inside = 0; Hush(); Quiet(); Unturn(); }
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
    }
}

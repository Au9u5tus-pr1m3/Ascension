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
    public const uint Movers = 1u << 16;
    static readonly Vector4[] Moods = { new(1, 1, 1, 1), new(0.10f, 0.85f, 0.75f, 1), new(0, 0.10f, 0.16f, 1) };
    Vector4 _lamps = new(1, 1, 1, 1); float _t, _sleep, _near; Node3D? _lumen; readonly List<(Light3D L, float E, int Of)> _lights = new(); readonly List<(Node3D N, Vector3 At, int Row, int K)> _slats = new(); Vector3 _sky = new(0.2f, 0.4f, 0.8f); int _ship = -1; float _shipDb; ReflectionProbe? _probe; float _probeAt; Vector4 _probeLamps; Vector3 _probeSky;
    /// <summary>The door to the wash room, to the right of the windows as in his picture.</summary>
    public Door? Wash { get; private set; }
    static readonly StringName LampsP = "lamps", SkyP = "sky";

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model == null) return; PortSide.Reskin(Model, CabinSkins.Get);
        var win = At("win_mid").Origin; foreach (var m in CabinSkins.Lit) m.SetShaderParameter("win_at", win);
        _lumen = Part("glow_lumen"); foreach (var p in Parts("mv_").Concat(Parts("glow_chair"))) Layer(p, Movers); foreach (var p in Parts("glass_")) if (p is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var c in Model.FindChildren("*", "MeshInstance3D", true, false)) if (c is MeshInstance3D mi) mi.LodBias = 64;      // the light lies on the points of the model: none may be left out
        foreach (var p in Parts("mv_blind_")) { var q = p.Name.ToString().Split('_'); _slats.Add((p, p.Position, int.Parse(q[2]), int.Parse(q[3]))); }
        _probe = GetChildren().OfType<ReflectionProbe>().FirstOrDefault(); if (_probe != null) { _probe.CullMask &= ~(Movers | NoahBody.Seen); _probe.AmbientColor = new Color(0.5f, 0.38f, 0.27f); _probe.AmbientColorEnergy = 0.03f; _probe.BlendDistance = 0.6f; }
        Lights(); if (Mark("door2") is { } dm) AddChild(Wash = new Door { Name = "wash_door", Way = ("cabin", "cabin"), Transform = dm.At });
        if (Mark("fog_out") is { } fo) AddChild(new FogVolume { Transform = fo.At, Size = fo.V("size", new Vector3(8, 10, 24)), Shape = RenderingServer.FogVolumeShape.Box, Material = new FogMaterial { Density = -0.05f, EdgeFade = 0.02f } });        // there is no air out there to catch the light
        _ship = AudioServer.GetBusIndex("Ship"); if (_ship >= 0) _shipDb = AudioServer.GetBusVolumeDb(_ship);
        Turn(); Shine(0, true);
    }
    static void Layer(Node n, uint l) { if (n is VisualInstance3D v) v.Layers = l; foreach (var c in n.GetChildren()) Layer(c, l); }

    // ------------------------------------------------ real lamps: they light him, the chair and whatever else moves, and put the gleam on everything
    void Lights()
    {
        T Add<T>(T l, Transform3D at, string col, float e, int of, uint mask, float spec = 1) where T : Light3D { l.Transform = at; l.LightColor = new Color(col); l.LightEnergy = e; l.LightCullMask = mask; l.LightSpecular = spec; l.LightVolumetricFogEnergy = 0; AddChild(l); _lights.Add((l, e, of)); return l; }
        const uint Move = Movers | NoahBody.Seen; var W = Mark("win_mid")!.At; var win = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(125 + 180)), W.Origin);      // shines along its own -Z, into the room
        var a = Add(new AreaLight3D { AreaSize = new Vector2(8.0f, 2.8f), AreaRange = 9f, ShadowEnabled = true, ShadowBias = 0.05f, ShadowNormalBias = 1.2f }, win, "#8fb8ff", 1.6f, 3, Move);
        Add(new AreaLight3D { AreaSize = new Vector2(8.0f, 2.8f), AreaRange = 9f, ShadowEnabled = false }, win, "#8fb8ff", 0.05f, 3, 1, 12f);        // on what stands still only the gleam: its light is already there
        if (Mark("case_mid") is { } c) Add(new AreaLight3D { AreaSize = new Vector2(3.9f, 2.3f), AreaRange = 7f, ShadowEnabled = false }, c.At * new Transform3D(new Basis(Vector3.Up, Mathf.Pi), new Vector3(0, 0.2f, 0.05f)), "#ffa552", 0.55f, 1, Move);
        Add(new OmniLight3D { OmniRange = 7f, OmniAttenuation = 1.0f, ShadowEnabled = true, LightSize = 0.3f, ShadowBias = 0.05f }, new Transform3D(Basis.Identity, new Vector3(-4.7f, 3.15f, 6.2f)), "#ffbe82", 0.75f, 0, Move);
        if (Mark("niche") is { } n) Add(new OmniLight3D { OmniRange = 3.4f, OmniAttenuation = 1.2f, ShadowEnabled = false }, n.At, "#ffb672", 0.6f, 2, Move);
        if (Mark("lamp_chair_at") is { } h && Part("mv_chair") is { } chair) { var s = new SpotLight3D { SpotRange = 2.2f, SpotAngle = 52, SpotAngleAttenuation = 0.8f, LightColor = new Color("#ffc489"), LightEnergy = 1.1f, LightVolumetricFogEnergy = 0.4f, ShadowEnabled = true, ShadowBias = 0.03f }; chair.AddChild(s); s.GlobalTransform = GlobalTransform * h.At; _lights.Add((s, 1.1f, 1)); }
    }

    // ------------------------------------------------ the sky in the windows
    /// <summary>
    /// The ship's flank looks away from everything worth seeing, so while his door is shut the whole sky is turned for this room:
    /// the world hangs across all three windows with its edge falling from left to right. Nobody can tell; no hull is seen from in here.
    /// </summary>
    void Turn()
    {
        if (SpaceView.I is not { } v) return; bool on = Noah.I == null || Inside > 0 || _open; if (!on) { if (_turned) { _turned = false; v.RoomTurn = Basis.Identity; } return; } _turned = true;
        // where the edge of the world should cross the middle window, seen from the door: compass (0 bow, -90 port) and height; the way it falls to the right; and where its sun stands round it
        float A(string k, float d) => Shot.I?.Arg(k) is { Length: > 0 } t ? (float)Shot.F(t) : d; float az = A("cabin_az", -92), el = A("cabin_el", 4.5f), fall = A("cabin_fall", 24), sunRound = A("cabin_sun", 62); var world = v.WorldCentre; float dist = v.GlobeRadius > 0 ? world.Length() / v.GlobeRadius : 99; bool globe = dist is > 1.001f and < 9f;
        Basis b; if (globe)
        {
            float r = Mathf.Asin(1 / dist); var edge = SpaceMap.Dir(az, el); var right = edge.Cross(Vector3.Up).Normalized(); var up = right.Cross(edge).Normalized(); float f = Mathf.DegToRad(fall); var inward = (-up * Mathf.Cos(f) - right * Mathf.Sin(f)).Normalized(); var c1 = (edge * Mathf.Cos(r) + inward * Mathf.Sin(r)).Normalized();
            var c0 = world.Normalized(); var s0 = v.StarDirection; s0 = (s0 - c0 * s0.Dot(c0)).Normalized(); var e1 = (edge - c1 * edge.Dot(c1)).Normalized().Rotated(c1, Mathf.DegToRad(sunRound)); b = new Basis(c1, e1, c1.Cross(e1)) * new Basis(c0, s0, c0.Cross(s0)).Transposed();
        }
        else b = new Basis(new Vector3(0.12f, 0.98f, 0.15f).Normalized(), Mathf.DegToRad(64));
        v.RoomTurn = (new Basis(new Vector3(0.30f, 0.94f, -0.16f).Normalized(), Drift) * b).Orthonormalized();
    }
    bool _turned, _open;

    // ------------------------------------------------ every frame
    void Shine(float d, bool now = false)
    {
        bool sleep = Sleeper.I is { Asleep: true }; _sleep = Mathf.MoveToward(_sleep, sleep ? 1 : 0, d * 0.5f); var want = Moods[Mood] * LampLevel * Mathf.Lerp(1, 0.10f, PortSide.Ease(_sleep)); _lamps = now ? want : _lamps.Lerp(want, 1 - Mathf.Exp(-d * 3.2f)); Blind = now ? (BlindsDown ? 1 : 0) : Mathf.MoveToward(Blind, BlindsDown ? 1 : 0, d * 0.55f);
        var w = SpaceView.I is { } v ? v.WorldShine : new Color(0.09f, 0.23f, 0.54f); var sky = (new Vector3(w.R, w.G, w.B) * 6.5f + new Vector3(0.030f, 0.042f, 0.066f)) * (1 - 0.94f * Blind); _sky = now ? sky : _sky.Lerp(sky, 1 - Mathf.Exp(-d * 2.5f));
        foreach (var m in CabinSkins.Lit) { m.SetShaderParameter(LampsP, _lamps); m.SetShaderParameter(SkyP, _sky); }
        PortSide.Level(Part("glow_ceil"), _lamps.X); PortSide.Level(Part("glow_shelf"), _lamps.Y); PortSide.Level(Part("glow_bed"), _lamps.Z); PortSide.Level(Part("glow_chair"), _lamps.Y);
        foreach (var (l, e, of) in _lights) { if (of == 3) { float k = Mathf.Max(_sky.X, Mathf.Max(_sky.Y, _sky.Z)); l.LightEnergy = e * k; l.LightColor = new Color(_sky.X / k, _sky.Y / k, _sky.Z / k).Lerp(Colors.White, 0.15f); } else l.LightEnergy = e * (of switch { 0 => _lamps.X, 1 => _lamps.Y, _ => _lamps.Z }); l.Visible = Near && l.LightEnergy > 0.004f; }
        foreach (var (n, at, row, k) in _slats) { float s = PortSide.Ease(Mathf.Clamp(Blind * 1.2f - (3 - row) * 0.09f, 0, 1)) * 3.02f; n.Position = at - n.Basis.Y * Mathf.Min(s, 3.04f + 0.055f + (k - 1) * 0.012f - (k - 0.5f) * 0.163f); }
        // the mirror of the room is drawn again when its light has changed
        _probeAt -= d; if (_probe != null && (now || _probeAt <= 0 && (_probeLamps.DistanceTo(_lamps) > 0.04f || _probeSky.DistanceTo(_sky) > 0.03f))) { _probeAt = 0.4f; _probeLamps = _lamps; _probeSky = _sky; _probe.MaxDistance = _probe.MaxDistance > 30 ? 30 : 30.01f; }
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; bool here = Noah.I == null || PortSide.Inside(this, new Vector3(-13f, -0.5f, 0.6f), new Vector3(-1.75f, 4.3f, 13.4f)); Inside = Mathf.MoveToward(Inside, here ? 1 : 0, d * 0.9f);
        Turn(); Shine(d);
        // the sealed cylinder: a slow swell when he comes close, and nothing more
        var m = Mark("lumen")?.At.Origin ?? Vector3.Zero; float dist = PortSide.Eye(this) is { } p ? (p - m).Length() : 9; _near = Mathf.Lerp(_near, Mathf.Clamp(1.2f - dist / 2.4f, 0, 1), 1 - Mathf.Exp(-d * 0.9f)); PortSide.Level(_lumen, 0.42f + 0.10f * Mathf.Sin(_t * 0.7f) + _near * (0.55f + 0.35f * Mathf.Sin(_t * 1.3f)));
        if (_ship >= 0 && (here || Inside > 0)) AudioServer.SetBusVolumeDb(_ship, Mathf.Lerp(_shipDb, _shipDb - 13f, PortSide.Ease(Inside)));
    }
    public override void _ExitTree() { if (_ship >= 0 && Inside > 0) AudioServer.SetBusVolumeDb(_ship, _shipDb); if (_turned && SpaceView.I is { } v) v.RoomTurn = Basis.Identity; }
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

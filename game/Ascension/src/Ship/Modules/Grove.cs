using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The Grove. Empty until the fleet comes home: ribs, black soil, and the light of a tree out of the archive.
/// Then Grow("lean_frond", 0.8f) puts one real living thing after another into the vessel by the overlook, and the hollow answers:
/// the lens comes down, three small suns open, water runs, the cold tree steadies.
/// Kinds: 0 fronds, 1 moss, 2 swimmers, 3 seed spirals, 4 vine, 5 crystal bloom.
/// </summary>
[Module("grove")]
public partial class Grove : ArkModule
{
    public const int Kinds = 6;
    public static readonly string[] KindNames = { "fronds", "moss", "swimmers", "spirals", "vine", "bloom" };
    /// <summary>Which of the six grows from a living thing of this form.</summary>
    public static int KindOf(Form f) => f switch { Form.Frond => 0, Form.Film or Form.Spore => 1, Form.Swimmer => 2, Form.Seed or Form.Shell => 3, Form.Thread => 4, _ => 5 };
    /// <summary>The same, from a survey kind such as "lean_frond", a form such as "Film", or one of the six names.</summary>
    public static int KindOf(string kind) => kind switch
    {
        "lean_frond" => 0, "tide_skin" or "shade_film" or "moor_smoke" => 1, "glass_swimmer" => 2, "count_shell" or "ash_seed" => 3, "brine_thread" or "vent_lace" => 4, "ice_choir" or "night_bell" or "cold_lamp" => 5,
        _ => Enum.TryParse<Form>(kind, true, out var f) ? KindOf(f) : Math.Max(0, Array.IndexOf(KindNames, kind))
    };

    /// <summary>
    /// Plant one living thing the survey brought home and let it grow, to an amount from 0 to 1. The lamps come up by themselves.
    /// The task ends when there is something to look at; the growing goes on. A second thing of the same sort makes the first one fuller.
    /// </summary>
    public async Task Grow(string kind, float amount)
    {
        int k = KindOf(kind); bool first = _want.Max() <= 0; Put(k, _want[k] > 0 ? Mathf.Min(1, _want[k] + 0.35f * amount) : amount); _ripple = 0.02f; if (first && _motes != null) { _motes.AmountRatio = 1; _motes.Restart(); }
        if (IsInsideTree()) await ToSignal(GetTree().CreateTimer(first ? 7.5 : 3.0), SceneTreeTimer.SignalName.Timeout);
    }
    /// <summary>Set how far one of the six should be grown. It takes its own time unless atOnce is set. Remembered in the save.</summary>
    public void Put(int kind, float amount, bool atOnce = false)
    {
        if (kind < 0 || kind >= Kinds) return; _want[kind] = Mathf.Clamp(amount, 0, 1); if (atOnce) _now[kind] = _want[kind];
        if (!Shot.I.Active) { Game.I.S.Flags.RemoveWhere(x => x.StartsWith($"grove:{kind}:")); if (amount > 0) Game.I.S.Flags.Add($"grove:{kind}:{Mathf.RoundToInt(_want[kind] * 100)}"); }
    }
    /// <summary>How far one of the six has grown, 0 to 1.</summary>
    public float Grown(int kind) => _now[kind];
    /// <summary>0 as found, dark and empty; 1 with the small suns open. Growing raises it. Setting it puts the light there at once.</summary>
    public float Dawn { get => _dawn; set { _dawn = Mathf.Clamp(value, 0, 1); _dawnHeld = value > 0; } }
    float _dawn, _ripple; bool _dawnHeld; GpuParticles3D? _motes; AudioStreamPlayer3D? _tone;
    /// <summary>Seconds a kind takes to grow from nothing to full.</summary>
    public float GrowSeconds { get; set; } = 26;
    /// <summary>Bring the lens down early or keep it up, for a story beat. Null follows the life.</summary>
    public float? LensDown { get; set; }
    /// <summary>Hold the inner doors shut for a story beat.</summary>
    public bool Locked { get; set; }
    /// <summary>Raised once, the first time the hollow opens in front of Noah.</summary>
    public event Action? Opened;
    /// <summary>Return true to take over when Noah steps up to the rail. Otherwise he leans in and looks.</summary>
    public static Func<bool>? OnUse;

    readonly float[] _want = new float[Kinds], _now = new float[Kinds]; float _t, _lens = 0; ShaderMaterial? _lines, _points, _soil; GroveLife? _life;
    readonly Node3D?[,] _leaf = new Node3D?[2, 2]; readonly Vector3[,] _leaf0 = new Vector3[2, 2]; readonly float[] _door = new float[2]; readonly Vector3[] _doorAt = new Vector3[2]; readonly bool[] _doorWant = new bool[2]; Node3D? _hollow; readonly List<Node3D> _inner = new();
    readonly Node3D?[] _boom = new Node3D?[3]; Node3D? _drop, _tilt; Vector3 _drop0; Basis _tilt0; readonly List<(SpotLight3D L, float E)> _suns = new(); readonly List<(OmniLight3D L, float E)> _cold = new(); OmniLight3D? _warm, _glow; Vector3 _lifeAt; readonly List<GpuParticles3D> _wet = new(); QuietLook _look = null!; ReflectionProbe? _probe; float _probed; bool _first; readonly List<(SpotLight3D L, float E)> _feet = new(); AudioStreamPlayer3D? _water;

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; var masks = PortSide.Tex("tex_masks"); _lifeAt = Mark("life")?.At.Origin ?? new Vector3(-4.12f, 0.97f, 14.2f); _hollow = Part("hollow");
        // the tree of light
        var at = Mark("tree")?.At.Origin ?? new Vector3(-9.2f, -5.9f, 14.2f); var tree = new ArchiveTree(95); _lines = PortSide.Shade("grove_archive"); _points = PortSide.Shade("grove_points");
        if (_lines != null && _points != null) { _inner.Add(Show(tree.Lines, _lines, at, 1)); _inner.Add(Show(tree.Points, _points, at, 1)); _lines.SetShaderParameter(Nm.Of("life_at"), GlobalTransform * _lifeAt); _points.SetShaderParameter(Nm.Of("life_at"), GlobalTransform * _lifeAt); }
        Cold(at + new Vector3(0, 8.0f, 0), 3.1f, 25, true); Cold(at + new Vector3(0.4f, 3.2f, 0), 0.9f, 10, false); Cold(at + new Vector3(2.6f, 7.2f, 0.4f), 0.55f, 8, false);
        // cold air lies in the bottom of the hollow
        AddFog(new Vector3(-5, -7.0f, 14.2f), new Vector3(31, 4.2f, 23), 0.16f, new Color(0.55f, 0.80f, 0.72f)); AddFog(new Vector3(-5, 1.5f, 14.2f), new Vector3(31, 18, 23), 0.004f, new Color(0.92f, 0.93f, 0.90f)); _mist = AddFog(_lifeAt + new Vector3(0, 0.25f, 0), new Vector3(4.2f, 2.2f, 4.2f), 0f, new Color(0.95f, 0.92f, 0.80f), RenderingServer.FogVolumeShape.Ellipsoid);
        // moving parts
        for (int i = 0; i < 2; i++) { _doorAt[i] = Mark($"door_{i + 1}")?.At.Origin ?? new Vector3(0, 0, i == 0 ? 3.28f : 25.12f); for (int s = 0; s < 2; s++) { _leaf[i, s] = Part($"mv_leaf_{i + 1}{"ab"[s]}"); if (_leaf[i, s] is { } n) _leaf0[i, s] = n.Position; } }
        for (int i = 0; i < 3; i++) _boom[i] = Part($"mv_boom_{i + 1}"); _drop = Part("mv_lens"); if (_drop != null) _drop0 = _drop.Position; _tilt = Part("mv_lens_tilt"); if (_tilt != null) _tilt0 = _tilt.Basis;
        foreach (var n in new[] { "mv_boom_1", "mv_boom_2", "mv_boom_3", "mv_lens", "mv_lens_tilt", "lens_glass", "mv_sun_1", "mv_sun_2", "mv_sun_3" }) if (Part(n) is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        if (Part("lens_glass") is GeometryInstance3D lg && PortSide.Shade("grove_lens") is { } lm) lg.MaterialOverride = lm;
        _soil = PortSide.Shade("grove_soil"); if (_soil != null && Model != null) { _soil.SetShaderParameter(Nm.Of("start"), _lifeAt + new Vector3(0.20f, 0, 0.06f)); PortSide.Reskin(Model, n => n == "soil.life" ? _soil : null); }
        for (int i = 1; i <= 3; i++) if (Mark($"sun_{i}") is { } m) { var l = new SpotLight3D { Name = $"sun_light_{i}", Transform = m.At, LightColor = new Color("#fff1d6"), LightEnergy = 0, SpotRange = 2.6f, SpotAngle = 34, SpotAngleAttenuation = 0.7f, ShadowEnabled = true, LightSize = 0.05f, ShadowBias = 0.012f, ShadowNormalBias = 0.35f, LightVolumetricFogEnergy = 0.7f, Visible = false }; AddChild(l); _suns.Add((l, new[] { 1.25f, 0.85f, 1.05f }[i - 1])); }
        _warm = new OmniLight3D { Position = _lifeAt + new Vector3(0, 0.55f, 0), LightColor = new Color("#d9f0a0"), OmniRange = 5.5f, OmniAttenuation = 1.5f, LightEnergy = 0, LightSpecular = 0.5f, Visible = false }; AddChild(_warm);
        foreach (var c in GetChildren()) { if (c is SpotLight3D s && s.Name.ToString().StartsWith("spot_rib_")) _feet.Add((s, s.LightEnergy)); if (c is ReflectionProbe p) _probe = p; }
        PortSide.Level(Part("glow_sun_far"), 0); for (int i = 1; i <= 3; i++) PortSide.Level(Part($"glow_sun_{i}"), 0.02f); PortSide.Level(Part("glow_drop"), 0.5f); PortSide.Level(Part("glow_feet"), 0.55f);
        _life = new GroveLife(this, _lifeAt); AddChild(_life); _inner.Add(_life);
        for (int i = 0; i < 3; i++) if (_boom[i] is { } b) foreach (var m in Markers.Values.Where(x => x.Name.StartsWith($"drip_{i + 1}_")).Where((_, k) => k % 2 == 0)) _wet.Add(Drips(b, m.At.Origin - b.Position, 5, 1.1f));
        _motes = Motes(); AddChild(_motes); _inner.Add(_motes);
        _look = new QuietLook(); AddChild(_look); var closer = AddUse("grove", "Look closer", () => { if (OnUse?.Invoke() == true) return; _look.Open(At("view_grove"), 50, 1.4f); });
        if (closer != null) closer.When = () => Game.I.S.Stage is not (Stage.Home or Stage.Grove) || _want.Max() > 0; // the first time, planting comes first
        // what grew here before
        foreach (var f in Game.I.S.Flags.Where(x => x.StartsWith("grove:")).ToArray()) { var p = f.Split(':'); if (p.Length == 3 && int.TryParse(p[1], out int k) && int.TryParse(p[2], out int a) && k < Kinds) _want[k] = _now[k] = a / 100f; }
        if (Shot.I.Arg("grow") is { Length: > 0 } q) { _states = q.Split(';'); Pose(_states[0]); }
        if (_now.Max() > 0) { _dawn = _lens = 1; } _first = !Game.I.S.Flags.Contains("grove_seen");
    }
    FogVolume? _mist;

    // for review pictures: --grow 0=0.6 or --grow "none;0=0.6;all=1" --grow-cuts 3 (a new state after every three pictures)
    string[] _states = []; int _cuts; Vector3 _wasEye;
    void Pose(string state) { for (int k = 0; k < Kinds; k++) Put(k, 0, true); _dawn = _lens = 0; foreach (var part in state.Split(',')) { var kv = part.Split('='); float v = kv.Length > 1 ? (float)Shot.F(kv[1]) : 1; if (kv[0] == "all") for (int k = 0; k < Kinds; k++) Put(k, v, true); else if (int.TryParse(kv[0], out int n)) Put(n, v, true); } if (_now.Max() > 0) _dawn = _lens = 1; }

    /// <summary>The green skin on the soil follows the moss.</summary>
    public void Film(float amount) => _soil?.SetShaderParameter(Nm.Of("film"), amount);

    static MeshInstance3D Make(Mesh mesh, Material m) => new() { Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, ExtraCullMargin = 1 };
    MeshInstance3D Show(Mesh mesh, Material m, Vector3 at, float s) { var i = Make(mesh, m); i.Position = at; i.Scale = Vector3.One * s; AddChild(i); return i; }
    void Cold(Vector3 at, float e, float range, bool shadow) { var l = new OmniLight3D { Position = at, LightColor = new Color(0.36f, 1f, 0.72f), LightEnergy = e, OmniRange = range, OmniAttenuation = 1.0f, ShadowEnabled = shadow, LightSize = 0.6f, ShadowBias = 0.06f, ShadowNormalBias = 1.4f, LightSpecular = 0.14f, LightVolumetricFogEnergy = shadow ? 0.38f : 0.2f }; AddChild(l); _cold.Add((l, e)); }
    FogVolume AddFog(Vector3 at, Vector3 size, float density, Color c, RenderingServer.FogVolumeShape shape = RenderingServer.FogVolumeShape.Box) { var f = new FogVolume { Position = at, Size = size, Shape = shape, Material = new FogMaterial { Density = density, Albedo = c, EdgeFade = 0.6f, HeightFalloff = shape == RenderingServer.FogVolumeShape.Box ? 0.35f : 0f } }; AddChild(f); _inner.Add(f); return f; }

    /// <summary>Warm specks that rise from the moss and wander off towards the tree. The cold leaves only ever fall.</summary>
    GpuParticles3D Motes()
    {
        var p = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(0.55f, 0.03f, 0.55f), Direction = new Vector3(-0.15f, 1, 0), Spread = 30, InitialVelocityMin = 0.02f, InitialVelocityMax = 0.075f, Gravity = new Vector3(-0.004f, 0.006f, 0), ScaleMin = 0.0022f, ScaleMax = 0.0058f, TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.10f, TurbulenceNoiseScale = 2.6f, TurbulenceInfluenceMin = 0.03f, TurbulenceInfluenceMax = 0.09f, Color = new Color(0.95f, 0.86f, 0.36f, 1) };
        p.ColorRamp = new GradientTexture1D { Gradient = new Gradient { Offsets = [0f, 0.12f, 0.7f, 1f], Colors = [new Color(1, 1, 1, 0), new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.7f), new Color(1, 1, 1, 0)] } };
        return new GpuParticles3D { Position = _lifeAt + new Vector3(0, 0.05f, 0), Amount = 130, Lifetime = 15, Randomness = 1, ProcessMaterial = p, DrawPass1 = new QuadMesh { Size = Vector2.One * 2 }, MaterialOverride = PortSide.Shade("grove_mote"), LocalCoords = false, Emitting = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-3, -1, -3), new Vector3(6, 5, 6)), AmountRatio = 0.4f };
    }

    static SphereMesh? _bead; static ShaderMaterial? _water2;
    /// <summary>Slow drops from one nozzle.</summary>
    static GpuParticles3D Drips(Node3D parent, Vector3 at, int count, float life, float size = 0.006f)
    {
        _water2 ??= PortSide.Shade("grove_drop"); _bead ??= new SphereMesh { Radius = 1, Height = 2.6f, RadialSegments = 8, Rings = 5 };
        var g = new GpuParticles3D { Amount = count, Lifetime = life, Explosiveness = 0, Randomness = 1, Position = at, DrawPass1 = _bead, LocalCoords = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Emitting = false, VisibilityAabb = new Aabb(new Vector3(-0.4f, -5, -0.4f), new Vector3(0.8f, 5.4f, 0.8f)), ProcessMaterial = new ParticleProcessMaterial { Direction = Vector3.Down, InitialVelocityMin = 0.05f, InitialVelocityMax = 0.1f, Spread = 2, Gravity = new Vector3(0, -6.5f, 0), ScaleMin = size * 0.6f, ScaleMax = size * 1.3f } };
        if (_water2 != null) g.MaterialOverride = _water2; parent.AddChild(g); return g;
    }

    public override void SetNear(bool near, bool visible) { base.SetNear(near, visible); foreach (var (l, _) in _cold) l.Visible = near; if (_warm != null) _warm.Visible = near && Dawn > 0.01f; }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; var eye = PortSide.Eye(this) ?? new Vector3(0, 1.6f, 14); Doors(eye, d);
        if (_states.Length > 1) { if (eye.DistanceTo(_wasEye) > 0.02f) { int per = int.Parse(Shot.I.Arg("grow-cuts", "3")); if (_cuts % per == 0 && _cuts / per < _states.Length) Pose(_states[_cuts / per]); _cuts++; } _wasEye = eye; }
        // life grows like life: quickly at first, then taking its time
        for (int k = 0; k < Kinds; k++) if (_now[k] != _want[k]) _now[k] = Mathf.MoveToward(_now[k], _want[k], d / GrowSeconds * (_want[k] < _now[k] ? 2 : 1.6f - _now[k]));
        float most = _now.Max(), any = _want.Max() > 0 || _dawnHeld ? 1 : 0; _dawn = Mathf.MoveToward(_dawn, any, d / 9f); float a = PortSide.Ease(_dawn); _life?.Step(_now, eye, a, d);
        // the hollow answers
        _lens = Mathf.MoveToward(_lens, LensDown ?? (most > 0.12f ? 1 : 0), d / 5.5f); float k0 = PortSide.Ease(_lens); if (_drop != null) _drop.Position = _drop0 + new Vector3(0, 1.38f * (1 - k0) + 0.004f * Mathf.Sin(_t * 0.7f), 0);
        if (_tilt != null) _tilt.Basis = new Basis(Vector3.Back, Mathf.DegToRad(Mathf.Lerp(62, -7 + 1.2f * Mathf.Sin(_t * 0.43f), k0))) * new Basis(Vector3.Up, 0.015f * Mathf.Sin(_t * 0.31f)) * _tilt0;
        for (int i = 0; i < _suns.Count; i++) { float s = PortSide.Ease(Mathf.Clamp(Dawn * 1.8f - i * 0.4f, 0, 1)); var (l, e) = _suns[i]; l.LightEnergy = e * s; l.Visible = Near && s > 0.003f; PortSide.Level(Part($"glow_sun_{i + 1}"), 0.02f + 1.05f * s); }
        if (_warm != null) { _warm.LightEnergy = 0.30f * a * (0.4f + 0.6f * most) * (1 + 0.06f * Mathf.Sin(_t * 0.9f)); _warm.Visible = Near && _warm.LightEnergy > 0.002f; } PortSide.Level(Part("glow_sun_far"), 0.10f * a);
        if (_mist?.Material is FogMaterial fm) fm.Density = 0.030f * a; _soil?.SetShaderParameter(Nm.Of("wet"), a);
        if (_ripple > 0) { _ripple += d * (1.2f + _ripple * 0.28f); if (_ripple > 26) _ripple = 0; } _lines?.SetShaderParameter(Nm.Of("ripple"), _ripple); _points?.SetShaderParameter(Nm.Of("ripple"), _ripple); if (_motes != null) { bool go = a > 0.25f; if (_motes.Emitting != go) _motes.Emitting = go; _motes.AmountRatio = Mathf.MoveToward(_motes.AmountRatio, 0.35f + 0.4f * most, d * 0.05f); }
        float flick = 0.90f + 0.10f * Mathf.Sin(_t * 1.9f) - ((Mathf.Sin(_t * 5.3f) + Mathf.Sin(_t * 8.7f) + Mathf.Sin(_t * 13.1f)) > 2.35f ? 0.35f * (1 - a) : 0); foreach (var (l, e) in _cold) { l.LightEnergy = e * flick * Mathf.Lerp(1f, 0.42f, a); l.LightSpecular = Mathf.Lerp(0.14f, 0.05f, a); }
        _lines?.SetShaderParameter(Nm.Of("calm"), 0.75f * a); _lines?.SetShaderParameter(Nm.Of("life"), a); _lines?.SetShaderParameter(Nm.Of("level"), Mathf.Lerp(1f, 0.46f, a)); _points?.SetShaderParameter(Nm.Of("level"), Mathf.Lerp(1f, 0.5f, a)); _points?.SetShaderParameter(Nm.Of("calm"), 0.75f * a); _points?.SetShaderParameter(Nm.Of("life"), a); foreach (var (l, e) in _feet) l.LightEnergy = e * Mathf.Lerp(1f, 1.25f, a);
        for (int i = 0; i < 3; i++) if (_boom[i] is { } b) b.Rotation = new Vector3(0, Mathf.DegToRad(new[] { 15f, 26f, 15f }[i]) * Mathf.Sin(_t * new[] { 0.050f, 0.037f, 0.044f }[i] + i * 2.1f), 0);
        foreach (var w in _wet) { bool on = a > 0.4f; if (w.Emitting != on) w.Emitting = on; }
        if (a > 0.3f && _water == null && IsInsideTree()) { var n = new Node3D { Position = _lifeAt - new Vector3(0, 0.2f, 0) }; AddChild(n); _water = Sfx.I.Loop("water_1", n, -8, 9); _tone = Sfx.I.Loop("bed_grove_alive", n, -5, 30); }
        // the mirror of the room is taken again once the light has changed
        if (_probe != null && Mathf.Abs(Dawn - _probed) > 0.32f && (Dawn is >= 1 or <= 0)) { _probed = Dawn; _probe.UpdateMode = ReflectionProbe.UpdateModeEnum.Once; _probe.Position += new Vector3(0, _probed > 0.5f ? 0.001f : -0.001f, 0); }
    }

    void Doors(Vector3 eye, float d)
    {
        bool inside = eye.Z > _doorAt[0].Z + 0.3f && eye.Z < _doorAt[1].Z - 0.3f;
        for (int i = 0; i < 2; i++)
        {
            float dz = Mathf.Abs(eye.Z - _doorAt[i].Z); bool story = Game.I.S.Stage is Stage.Home or Stage.Grove; if (story && _want.Max() <= 0 && i == 0 && !_told && eye.Z < 3) { _first = true; } bool want = !Locked && Mathf.Abs(eye.X) < 3 && Mathf.Abs(eye.Y) < 3 && dz < (_doorWant[i] ? 3.6f : i == 0 && _first ? (story ? 3.25f : 1.9f) : 2.5f);
            if (want != _doorWant[i])
            {
                _doorWant[i] = want; if (IsVisibleInTree() && _leaf[i, 0] is { } n) { if (want && _first) { if (!story) Sfx.I.At("grove_open", n, -2, 1, 30); } else Sfx.I.At(want ? "grove_door_open" : "grove_door_close", n, -8, 1, 12); }
                if (want && _first) { _slow = true; _first = false; _told |= story; Game.I.S.Flags.Add("grove_seen"); Opened?.Invoke(); }
            }
            _door[i] = Mathf.MoveToward(_door[i], _doorWant[i] ? 1 : 0, d / (_doorWant[i] ? (_slow ? 4.4f : 1.5f) : 2.2f)); if (_door[i] >= 1) _slow = false; float k = PortSide.Ease(_door[i]); k = Mathf.Lerp(k, k * k, 0.4f);
            for (int s = 0; s < 2; s++) if (_leaf[i, s] is { } n) n.Position = _leaf0[i, s] + new Vector3((s == 0 ? -1 : 1) * 0.90f * k, 0, 0);
        }
        bool show = inside || _door[0] > 0.001f || _door[1] > 0.001f; if (_hollow != null && _hollow.Visible != show) { _hollow.Visible = show; foreach (var n in _inner) n.Visible = show; foreach (var b in _boom) if (b != null) b.Visible = show; if (_drop != null) _drop.Visible = show; }
    }
    bool _slow, _told;
}

/// <summary>
/// An old Earth tree rebuilt from the archive. A crown is grown towards scattered points, then every twig sends one strand of light
/// all the way down to the root, so the trunk is a bundle of everything above it. Some strands were lost on the way.
/// </summary>
sealed class ArchiveTree
{
    public ArrayMesh Lines { get; } = new(); public ArrayMesh Points { get; } = new();
    readonly List<Vector3> _p = new(); readonly List<int> _up = new(); readonly List<List<int>> _kid = new(); readonly Rng _r;
    readonly List<Vector3> _v = new(), _n = new(); readonly List<Vector2> _uv = new(); readonly List<Color> _c = new(); readonly List<int> _i = new();
    float U(float a, float b) => (float)_r.Range(a, b);
    Vector3 Ball() { while (true) { var v = new Vector3(U(-1, 1), U(-1, 1), U(-1, 1)); if (v.LengthSquared() <= 1) return v; } }
    int Add(Vector3 p, int up) { _p.Add(p); _up.Add(up); _kid.Add(new()); if (up >= 0) _kid[up].Add(_p.Count - 1); return _p.Count - 1; }

    public ArchiveTree(ulong seed) { _r = new Rng(seed); Grow(); Weave(); }

    void Grow()
    {
        const float Step = 0.30f; int at = Add(Vector3.Zero, -1); var dir = Vector3.Up; var p = Vector3.Zero;
        for (int i = 0; i < 12; i++) { dir = (dir + new Vector3(Mathf.Sin(i * 0.7f) * 0.10f + 0.03f, 0, Mathf.Cos(i * 0.9f) * 0.08f)).Normalized(); p += dir * Step; at = Add(p, at); }
        // five boughs begin low, the way an oak's do
        var starts = new List<int> { at }; for (int b = 0; b < 6; b++) { float az = b * 2.399f + 0.4f; int from = 8 + b % 5; var q = _p[from]; var d = new Vector3(Mathf.Cos(az), 0.42f + 0.06f * b, Mathf.Sin(az)).Normalized(); int n = from; for (int i = 0; i < 5; i++) { d = (d + new Vector3(0, 0.05f, 0) + Ball() * 0.12f).Normalized(); q += d * Step; n = Add(q, n); } starts.Add(n); }
        var goal = new List<Vector3>();
        while (goal.Count < 3000)
        {
            var b = Ball(); var g = new Vector3(b.X * 6.1f, 8.0f + b.Y * 5.3f, b.Z * 6.4f); float r = new Vector2(g.X, g.Z).Length(); if (g.Y < 3.0f + r * 0.16f) continue; if (g.Y > 13.6f) continue;
            // a great piece of the crown is missing, and the edge of the loss is ragged
            var m = new Vector3(-3.4f, 10.6f, 3.6f); if ((g - m).Length() < 2.7f + U(-0.7f, 0.5f)) continue; if (b.Length() < 0.42f && _r.Chance(0.6)) continue; goal.Add(g);
        }
        int[] near = new int[goal.Count]; float[] dist = new float[goal.Count]; bool[] dead = new bool[goal.Count]; for (int a = 0; a < goal.Count; a++) { dist[a] = 1e9f; for (int n = 0; n < _p.Count; n++) { float q = goal[a].DistanceSquaredTo(_p[n]); if (q < dist[a]) { dist[a] = q; near[a] = n; } } }
        for (int it = 0; it < 110 && _p.Count < 9000; it++)
        {
            var pull = new Dictionary<int, Vector3>(); for (int a = 0; a < goal.Count; a++) if (!dead[a] && dist[a] < 3.4f * 3.4f) { var v = (goal[a] - _p[near[a]]).Normalized(); pull[near[a]] = pull.TryGetValue(near[a], out var s) ? s + v : v; }
            if (pull.Count == 0) break; int first = _p.Count;
            foreach (var (n, v) in pull) { if (_kid[n].Count > 3) continue; var back = _up[n] >= 0 ? (_p[n] - _p[_up[n]]).Normalized() : Vector3.Up; var nd = (v.Normalized() + back * 0.55f + Ball() * 0.22f + new Vector3(0, 0.05f, 0)).Normalized(); var q = _p[n] + nd * Step; bool dup = false; foreach (int k in _kid[n]) if (_p[k].DistanceSquaredTo(q) < 0.02f) dup = true; if (!dup) Add(q, n); }
            if (_p.Count == first) break;
            for (int a = 0; a < goal.Count; a++) { if (dead[a]) continue; for (int n = first; n < _p.Count; n++) { float q = goal[a].DistanceSquaredTo(_p[n]); if (q < dist[a]) { dist[a] = q; near[a] = n; } } if (dist[a] < 0.43f * 0.43f) dead[a] = true; }
        }
        // ease the kinks out of it
        for (int s = 0; s < 3; s++) for (int n = 1; n < _p.Count; n++) if (_kid[n].Count > 0) { var k = _p[_kid[n].OrderByDescending(x => _kid[x].Count).First()]; _p[n] = _p[n] * 0.5f + (_p[_up[n]] + k) * 0.25f; }
    }

    void Weave()
    {
        int N = _p.Count; var tips = new List<int>(); for (int n = 0; n < N; n++) if (_kid[n].Count == 0) tips.Add(n); var count = new int[N]; for (int n = N - 1; n >= 0; n--) { if (_kid[n].Count == 0) count[n] = 1; if (_up[n] >= 0) count[_up[n]] += count[n]; }
        // frames carried from the root outwards without twisting
        var T = new Vector3[N]; var A = new Vector3[N]; T[0] = Vector3.Up; A[0] = Vector3.Right; for (int n = 1; n < N; n++) { T[n] = (_p[n] - _p[_up[n]]).Normalized(); var a = A[_up[n]]; A[n] = (a - T[n] * a.Dot(T[n])).Normalized(); }
        float R(int c) => 0.0125f * Mathf.Pow(c, 0.53f); var pos = new Dictionary<int, Vector2>[N];
        for (int n = N - 1; n >= 0; n--)
        {
            var d = new Dictionary<int, Vector2>(); if (_kid[n].Count == 0) d[n] = Vector2.Zero; float Rn = R(count[n]); var B = T[n].Cross(A[n]);
            foreach (int k in _kid[n]) { var e = new Vector2(T[k].Dot(A[n]), T[k].Dot(B)); float rk = R(count[k]); var o = _kid[n].Count > 1 && e.Length() > 1e-4f ? e.Normalized() * Mathf.Max(0, Rn - rk) * Mathf.Min(1, e.Length() * 2.2f) : Vector2.Zero; foreach (var (tip, q) in pos[k]) d[tip] = o + q; pos[k] = null!; }
            float far = 1e-5f; foreach (var q in d.Values) far = Mathf.Max(far, q.Length()); if (_kid[n].Count > 1 || n == 0) foreach (int tip in d.Keys.ToArray()) d[tip] = d[tip] * (Rn / far); pos[n] = d; foreach (var (tip, q) in d) Off(tip, n, q);
        }
        int S = 0;
        foreach (int tip in tips)
        {
            var nodes = new List<int>(); for (int n = tip; n >= 0; n = _up[n]) nodes.Add(n); nodes.Reverse(); float id = U(0.02f, 0.98f); var pts = new List<Vector3>(); var wt = new List<float>();
            // roots: the bundle opens and runs out along the floor in seven toes
            var o0 = _off[(tip, 0)]; float az = Mathf.Atan2(o0.Y, o0.X), toe = Mathf.Round(az / (Mathf.Tau / 7)) * Mathf.Tau / 7 + 0.3f; az = Mathf.LerpAngle(az, toe, 0.72f) + U(-0.10f, 0.10f); float run = U(1.1f, 2.35f), Rb = R(count[0]);
            for (int i = 9; i >= 1; i--) { float t = i / 9f; float rad = Rb + (run - Rb) * Mathf.Pow(t, 1.6f); float w = az + Mathf.Sin(t * 5 + id * 9) * 0.10f * t; pts.Add(new Vector3(Mathf.Cos(w) * rad, 0.62f * Mathf.Pow(1 - t, 2.2f) - 0.55f * 0 + 0.02f + U(0, 0.02f), Mathf.Sin(w) * rad)); wt.Add(1 - t * 0.6f); }
            for (int i = 0; i < nodes.Count; i++)
            {
                int n = nodes[i]; var q = _off[(tip, n)]; float Rn = R(count[n]); float r = q.Length() / Mathf.Max(Rn, 1e-5f); if (count[n] > 5) q = q.Normalized() * Rn * Mathf.Pow(r, 0.30f); var B = T[n].Cross(A[n]); float flare = i < 5 ? 1 + 0.55f * Mathf.Pow(1 - i / 5f, 2) : 1; pts.Add(_p[n] + new Vector3(0, i < 3 ? 0.62f * (1 - i / 3f) * 0 : 0, 0) + (A[n] * q.X + B * q.Y) * flare); wt.Add(1f / Mathf.Pow(count[n], 0.30f));
            }
            for (int s = 0; s < 2; s++) for (int i = 1; i < pts.Count - 1; i++) pts[i] = pts[i] * 0.5f + (pts[i - 1] + pts[i + 1]) * 0.25f;
            var ov = new Vector3(6.6f, 7.4f, 0); if (pts.Any(q => q.DistanceTo(ov) < 5.2f)) { var fp = new List<Vector3>(); var fw = new List<float>(); var fi = new List<float>(); for (int i = 0; i < pts.Count - 1; i++) { fp.Add(pts[i]); fw.Add(wt[i]); if (pts[i].DistanceTo(ov) < 5.6f) for (int q = 1; q < 3; q++) { float u = q / 3f; fp.Add(pts[i].CubicInterpolate(pts[i + 1], pts[Math.Max(0, i - 1)], pts[Math.Min(pts.Count - 1, i + 2)], u)); fw.Add(Mathf.Lerp(wt[i], wt[i + 1], u)); } } fp.Add(pts[^1]); fw.Add(wt[^1]); pts = fp; wt = fw; }
            // how much of this strand was saved
            float lost = _r.Chance(0.42) ? U(0.05f, 0.62f) : -1; float holeAt = _r.Chance(0.35) ? U(0.2f, 0.9f) : 9, holeLen = U(0.03f, 0.10f); int M = pts.Count;
            Strand(pts, i => { float t = i / (float)(M - 1); float w = wt[i] * 1.25f; if (t < lost) w *= Mathf.Max(0.0f, 1 - (lost - t) * 9); if (Mathf.Abs(t - holeAt) < holeLen) w = 0; return w; }, i => 0.55f + 0.75f * Mathf.Pow(count[nodes[Mathf.Clamp((int)(i / (float)M * (nodes.Count + 9)) - 9, 0, nodes.Count - 1)]], 0.10f), id, 0); S++;
        }
        // leaves: a few remembered well enough to draw, thousands more only as points
        var pv = new List<Vector3>(); var pu = new List<Vector2>(); var pu2 = new List<Vector2>(); var pc = new List<Color>(); var pi = new List<int>();
        void Dot(Vector3 p, float h, float w) { int b = pv.Count; var c = new Color(U(0, 1), w, U(0, 1), 1); foreach (var (x, y) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) }) { pv.Add(p); pu.Add(new Vector2(x, y)); pu2.Add(new Vector2(h, 0)); pc.Add(c); } pi.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
        foreach (int tip in tips)
        {
            var o = _p[tip]; int k = _r.Int(9, 17); for (int i = 0; i < k; i++) Dot(o + Ball() * 0.42f + new Vector3(0, -0.05f, 0), U(0.85f, 1f), U(0.35f, 1.1f));
            int prev = _up[tip]; for (int i = 0; i < 4 && prev > 0; i++, prev = _up[prev]) if (_r.Chance(0.7)) Dot(_p[prev] + Ball() * 0.3f, 0.85f, U(0.2f, 0.8f));
            int leaves = _r.Chance(0.75) ? _r.Int(1, 4) : 0; for (int i = 0; i < leaves; i++) Leaf(o + Ball() * 0.26f, U(0.075f, 0.15f), U(0, 1), 0.5f, U(0.35f, 0.85f));
        }
        for (int i = 0; i < 700; i++) { var b = Ball(); Dot(new Vector3(-3.2f, 10.2f, 3.4f) + b * 2.9f, 1, U(0.08f, 0.4f)); }       // the missing piece: a scatter of points where it used to be
        for (int i = 0; i < 190; i++) { var o = _p[tips[_r.Int(0, tips.Count)]]; Leaf(o, U(0.07f, 0.12f), U(0, 1), 1f, U(0.7f, 1.1f)); }
        Fill(Lines, _v, _n, _uv, null, _c, _i); Fill(Points, pv, null, pu, pu2, pc, pi);
        GD.Print($"[grove] tree: {N} joints, {S} strands, {_i.Count / 3 + pi.Count / 3} triangles");
    }
    readonly Dictionary<(int, int), Vector2> _off = new(); void Off(int tip, int n, Vector2 q) => _off[(tip, n)] = q;

    void Strand(List<Vector3> p, Func<int, float> weight, Func<int, float> thick, float id, float kind)
    {
        int b = _v.Count; for (int i = 0; i < p.Count; i++) { var t = (p[Math.Min(i + 1, p.Count - 1)] - p[Math.Max(i - 1, 0)]).Normalized(); var c = new Color(id, Mathf.Clamp(weight(i), 0, 1), Mathf.Clamp(thick(i) * 0.6f, 0, 1), kind); foreach (int s in new[] { -1, 1 }) { _v.Add(p[i]); _n.Add(t); _uv.Add(new Vector2(s, i / (float)(p.Count - 1))); _c.Add(c); } if (i > 0) { int k = b + i * 2; _i.AddRange(new[] { k - 2, k - 1, k + 1, k - 2, k + 1, k }); } }
    }
    void Leaf(Vector3 at, float len, float id, float kind, float w)
    {
        var y = (Ball() + new Vector3(0, -0.5f, 0)).Normalized(); var x = y.Cross(Ball().Normalized()).Normalized(); var o = new List<Vector3>(); var up = x.Cross(y);
        foreach (int s in new[] { 1, -1 }) for (int i = 0; i <= 6; i++) { float t = s > 0 ? i / 6f : 1 - i / 6f; float half = Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.Pi) * 0.30f * (1 + 0.22f * Mathf.Sin(t * 22)); o.Add(at + y * len * t + x * len * half * s + up * len * 0.12f * Mathf.Sin(t * Mathf.Pi)); }
        Strand(o, _ => w, _ => 0.55f, id, kind); Strand(new List<Vector3> { at - y * len * 0.35f, at, at + y * len * 0.5f + up * len * 0.12f, at + y * len }, _ => w * 0.8f, _ => 0.5f, id, kind);
    }
    static void Fill(ArrayMesh m, List<Vector3> v, List<Vector3>? n, List<Vector2> uv, List<Vector2>? uv2, List<Color> c, List<int> i)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); if (n != null) a[(int)Mesh.ArrayType.Normal] = n.ToArray(); a[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); if (uv2 != null) a[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.Index] = i.ToArray(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
    }
}

/// <summary>Everything alive in the vessel by the overlook. x runs towards the overlook, z to the left of someone standing there.</summary>
public partial class GroveLife : Node3D
{
    readonly Grove _g; readonly Vector3 _at; readonly RandomNumberGenerator _r = new() { Seed = 95 }; readonly Dictionary<string, Mesh> _mesh = new(); readonly List<float[]> _ground = new(); float _t;
    public GroveLife(Grove g, Vector3 at) { _g = g; _at = at; Name = "life"; Position = at; }
    public GroveLife() { _g = null!; }
    sealed class Frond { public MeshInstance3D M = null!; public float Yaw, Late, Shown, Cap = 1; }
    sealed class Swimmer { public MeshInstance3D M = null!; public Vector3 A, F, P; public float Late, Size, Beat; }
    readonly float[] _full = new float[6]; float _shade, _sum, _nudge = 0.00004f; readonly List<Frond> _fronds = new(); readonly List<Swimmer> _swim = new(); readonly List<MultiMeshInstance3D>[] _set = { new(), new(), new(), new(), new(), new() }; Node3D? _cradle; MeshInstance3D? _globe; Node3D? _stems; readonly List<(MeshInstance3D M, float Late, Vector3 S)> _stem = new(); ShaderMaterial? _fur, _frond, _moss, _spore, _seed, _stemMat, _vine, _vineLeaf, _petal, _crystal, _sepal, _swimmer, _globeMat, _pool; Vector3 _globeAt = new(0.00f, 0.330f, -0.46f); const float GlobeR = 0.158f; MeshInstance3D? _vineStem; StandardMaterial3D? _crumb;

    float Rr(float a, float b) => _r.RandfRange(a, b);
    float Ground(float x, float z) { float best = 9, y = 0; foreach (var p in _ground) { float q = (p[0] - x) * (p[0] - x) + (p[2] - z) * (p[2] - z); if (q < best) { best = q; y = p[1]; } } return y; }
    static List<float[]> Rows(Marker? m, string key) { var l = new List<float[]>(); if (m != null && m.Props.TryGetValue(key, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.Array) foreach (var row in v.EnumerateArray()) { var a = new float[row.GetArrayLength()]; int i = 0; foreach (var x in row.EnumerateArray()) a[i++] = (float)x.GetDouble(); l.Add(a); } return l; }
    static void Set(ShaderMaterial? m, string k, float v) => m?.SetShaderParameter(k, v);

    public override void _Ready()
    {
        const string path = "res://assets/models/ark/grove_life.glb"; if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path)?.Instantiate<Node3D>() is not { } src) { GD.Print("[grove] no living things to plant yet"); return; }
        void Index(Node n) { if (n is MeshInstance3D m && m.Mesh != null) _mesh[n.Name] = m.Mesh; foreach (var c in n.GetChildren()) Index(c); } Index(src);
        _frond = PortSide.Shade("grove_frond"); _moss = PortSide.Shade("grove_moss"); _spore = PortSide.Shade("grove_moss", ("lamps", 1f)); _seed = PortSide.Shade("grove_seed"); _stemMat = PortSide.Shade("grove_vine", ("grow", 1.2f)); _vine = PortSide.Shade("grove_vine"); _vineLeaf = PortSide.Shade("grove_vine", ("is_leaf", true)); _petal = PortSide.Shade("grove_bloom"); _crystal = PortSide.Shade("grove_crystal"); _sepal = PortSide.Shade("grove_crystal", ("hinged", true)); _swimmer = PortSide.Shade("grove_swimmer"); _globeMat = PortSide.Shade("grove_globe"); if (_swimmer != null) _swimmer.RenderPriority = 2; _pool = PortSide.Shade("grove_pool");
        _fur = PortSide.Shade("grove_fur"); if (_g.Mark("pool") is { } pm) _fur?.SetShaderParameter(Nm.Of("pool"), new Vector3(pm.At.Origin.X, pm.At.Origin.Z, pm.F("radius", 0.175f))); if (_g.Part("mossbed") is MeshInstance3D bed && bed.Mesh != null) { bed.Visible = false; _mesh["bed"] = bed.Mesh; const int Layers = 15; Many(1, "bed", _fur, Enumerable.Range(0, Layers).Select(i => (new Transform3D(Basis.Identity, -_at), new Color(i / (Layers - 1f), 0, 0, 0))), false); }
        var moss = Rows(_g.Mark("moss"), "pts"); _ground.AddRange(moss); if (_g.Part("pool") is GeometryInstance3D pool && _pool != null) { pool.MaterialOverride = _pool; foreach (var (sn, i) in new[] { ("sun_a", 1), ("sun_b", 2), ("sun_c", 3) }) if (_g.Mark($"sun_{i}") is { } sm) _pool.SetShaderParameter(sn, sm.At.Origin - pool.Position); pool.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        _crumb = new StandardMaterial3D { AlbedoColor = new Color(0.046f, 0.032f, 0.022f), Roughness = 0.95f }; if (Many(0, "crumb", _crumb, Rows(_g.Mark("crumbs"), "pts").Select(p => (new Transform3D(new Basis(Vector3.Up, p[4]) * new Basis(Vector3.Right, p[4] * 3) * Basis.FromScale(Vector3.One * p[3]), new Vector3(p[0], p[1] + 0.001f, p[2])), new Color(0, 0, 0, 0))), false) is { } cr) { _set[0].Remove(cr); cr.Visible = true; }
        Fronds(); Many(1, "tuft", _moss, moss.Select(p => (new Transform3D(new Basis(Vector3.Up, p[5]).Scaled(Vector3.One * 0.030f * p[4]), new Vector3(p[0], p[1] + 0.012f, p[2])), new Color(p[3], p[5] / Mathf.Tau, 0, 0))), false);
        Many(1, "spore", _spore, Rows(_g.Mark("spores"), "pts").Select(p => (new Transform3D(new Basis(Vector3.Up, p[5]).Scaled(Vector3.One * 0.070f * p[4]), new Vector3(p[0], p[1] + 0.006f, p[2])), new Color(Mathf.Min(1, p[3] + 0.12f), p[5] / Mathf.Tau, 0, 0))), false);
        Water(src); Spirals(); Vine(); Bloom(); src.QueueFree();
    }

    MultiMeshInstance3D? Many(int kind, string mesh, Material? mat, IEnumerable<(Transform3D, Color)> items, bool shadow, Node3D? parent = null)
    {
        if (!_mesh.TryGetValue(mesh, out var me)) return null; var l = items.ToList(); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = me, InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) { mm.SetInstanceTransform(i, l[i].Item1); mm.SetInstanceCustomData(i, l[i].Item2); }
        var n = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, ExtraCullMargin = 0.3f, Visible = false }; (parent ?? this).AddChild(n); _set[kind].Add(n); return n;
    }
    MeshInstance3D? One(string mesh, Material? mat, Vector3 at, Vector3 scale, bool shadow = true, float margin = 0.5f) { if (!_mesh.TryGetValue(mesh, out var me)) return null; var n = new MeshInstance3D { Mesh = me, MaterialOverride = mat, Position = at, Scale = scale, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, ExtraCullMargin = margin, Visible = false }; AddChild(n); return n; }

    void Fronds()
    {
        // one crown: the leaves leave it all round, so there is always one seen from the side with its tip still wound up
        float[] span = [0.60f, 0.52f, 0.46f, 0.54f, 0.62f, 0.52f, 0.50f, 0.44f, 0.56f, 0.34f, 0.32f, 0.26f], cap = [1f, 0.95f, 0.50f, 0.86f, 0.97f, 0.60f, 0.90f, 0.42f, 0.56f, 0.66f, 0.32f, 0.36f];
        for (int i = 0; i < 12; i++)
        {
            float k = i / 11f, a = i * 2.399f + 1.25f, rr = 0.014f + 0.040f * Mathf.Sqrt(k); float x = -0.20f + Mathf.Cos(a) * rr, z = 0.12f + Mathf.Sin(a) * rr; if (One("frond", _frond, new Vector3(x, Ground(x, z) - 0.012f, z), Vector3.One) is not { } m) return;
            float yaw = Mathf.Atan2(Mathf.Cos(a), Mathf.Sin(a)); m.SetInstanceShaderParameter(Nm.Of("phase"), i * 1.7f); m.SetInstanceShaderParameter(Nm.Of("bend"), 0.62f + 0.42f * k + Rr(-0.10f, 0.12f)); m.SetInstanceShaderParameter(Nm.Of("lean"), 0.10f + 0.34f * k + Rr(-0.04f, 0.06f)); m.SetInstanceShaderParameter(Nm.Of("span"), span[i]); m.SetInstanceShaderParameter(Nm.Of("grow"), 0f); m.CustomAabb = new Aabb(new Vector3(-0.5f, -0.1f, -0.5f), new Vector3(1.0f, 0.9f, 1.1f)); m.Rotation = new Vector3(0, yaw, 0); _fronds.Add(new Frond { M = m, Yaw = yaw, Late = 0.80f * Mathf.Pow(k, 0.8f), Cap = cap[i] });
        }
    }

    void Water(Node3D src)
    {
        if (src.FindChild("cradle", true, false) is Node3D c) { c.Owner = null; c.GetParent().RemoveChild(c); AddChild(c); Mats.Dress(c); c.Position = _globeAt; c.Scale = Vector3.One * GlobeR; c.Visible = false; _cradle = c; }
        _globe = One("globe", _globeMat, _globeAt, Vector3.One * GlobeR, false);
        for (int i = 0; i < 11; i++) { if (One("swimmer", _swimmer, _globeAt, Vector3.One * 0.05f, false) is not { } m) return; m.SetInstanceShaderParameter(Nm.Of("phase"), i * 2.1f); _swim.Add(new Swimmer { M = m, A = new Vector3(Rr(0.055f, 0.092f), Rr(0.040f, 0.075f), Rr(0.055f, 0.092f)), F = new Vector3(Rr(0.16f, 0.30f), Rr(0.13f, 0.26f), Rr(0.16f, 0.30f)) * (i % 2 == 0 ? 1 : -1), P = new Vector3(Rr(0, 6), Rr(0, 6), Rr(0, 6)), Late = i / 12f, Size = Rr(0.030f, 0.054f) }); }
    }

    void Spirals()
    {
        var heads = new (float x, float z, float h, float r, float late)[] { (0.27f, 0.17f, 0.125f, 0.066f, 0f), (0.10f, -0.05f, 0.200f, 0.054f, 0.12f), (0.46f, 0.02f, 0.080f, 0.049f, 0.24f), (0.36f, 0.41f, 0.095f, 0.046f, 0.34f), (0.24f, -0.10f, 0.110f, 0.038f, 0.42f) }; int b = 0;
        foreach (var (x, z, h, r, late) in heads)
        {
            float y = Ground(x, z) - 0.01f; var tilt = new Basis(new Vector3(0, 0, 1), -0.24f - 0.05f * b) * new Basis(Vector3.Right, (z - 0.05f) * 1.1f); if (One("stem", _stemMat, new Vector3(x, y, z), new Vector3(0.16f, h, 0.16f)) is { } s) { s.Basis = tilt.Scaled(new Vector3(1, 1, 1)) * Basis.FromScale(new Vector3(0.16f, h, 0.16f)); _stem.Add((s, late, new Vector3(0.16f, h, 0.16f))); }
            var top = new Node3D { Position = new Vector3(x, y, z) + tilt * new Vector3(0, h * 0.985f, 0), Basis = tilt }; AddChild(top); const int N = 116; int hb = b;
            Many(3, "seed", _seed, Enumerable.Range(0, N).Select(i => { float q = (i + 0.5f) / N, a = i * 2.39996f, rad = r * Mathf.Sqrt(q); var p = new Vector3(Mathf.Cos(a) * rad, r * 0.42f * (1 - q * q), Mathf.Sin(a) * rad); var axis = new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a)); var up = (Vector3.Up - axis * q * 1.25f).Normalized(); var side = up.Cross(axis).Normalized(); var fwd = side.Cross(up).Normalized(); float s = r * Mathf.Lerp(0.26f, 0.74f, q); return (new Transform3D(new Basis(side * s, up * s, fwd * s), p), new Color(q, _r.Randf(), hb * 1.9f, late)); }), true, top); b++;
        }
    }

    void Vine()
    {
        if (_g.Part("vine") is MeshInstance3D v) { v.MaterialOverride = _vine; v.Visible = false; _vineStem = v; }
        Many(4, "leaf", _vineLeaf, Rows(_g.Mark("vine"), "leaves").Select((p, i) => (new Transform3D(new Basis(new Quaternion(p[3], p[4], p[5], p[6]).Normalized()).Scaled(Vector3.One * p[7]), new Vector3(p[0], p[1], p[2]) - _at), new Color(p[8], (i * 0.618f) % 1, 0, 0))), true);
    }

    void Bloom()
    {
        const float K = 1.32f; var o = new Vector3(-0.13f, Ground(-0.13f, -0.19f) - 0.012f, -0.19f); Transform3D T(Vector3 at, float yaw, float tilt, float s, float sx = 1) => new(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, tilt) * Basis.FromScale(new Vector3(s * sx, s, s * sx) * K), o + at * K);
        for (int v = 0; v < 3; v++) { int vv = v; Many(5, $"spar_{v + 1}", _crystal, Enumerable.Range(0, v == 0 ? 3 : 4).Select(i => { float a = i * 2.2f + vv * 1.1f, rr = 0.030f + 0.030f * vv + 0.012f * i; return (T(new Vector3(Mathf.Sin(a) * rr, 0, Mathf.Cos(a) * rr), a, 0.16f + 0.17f * vv + 0.06f * i, new[] { 0.215f, 0.160f, 0.120f }[vv] * (1 - 0.10f * i)), new Color(vv * 0.25f + i * 0.08f, _r.Randf(), 0, 0)); }), true); }
        var c = new Vector3(0.005f, 0.155f, 0); Many(5, "sepal", _sepal, Enumerable.Range(0, 7).Select(i => { float a = i / 7f * Mathf.Tau; return (T(c + new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)) * 0.017f, a, 0, 0.115f), new Color(0.35f, _r.Randf(), 1.05f + Rr(-0.08f, 0.08f), 0)); }), true);
        Many(5, "petal", _petal, Enumerable.Range(0, 14).Select(i => { bool inner = i >= 8; float a = (inner ? (i - 8) / 6f : i / 8f) * Mathf.Tau + (inner ? 0.3f : 0.1f), s = inner ? 0.082f : 0.118f; return (T(c + new Vector3(-Mathf.Sin(a), 0.004f, -Mathf.Cos(a)) * (inner ? 0.008f : 0.013f), a, 0, s), new Color(inner ? 0.75f : 0.2f, _r.Randf(), inner ? 0.36f : 0.80f + Rr(-0.10f, 0.12f), 0)); }), true);
        Many(5, "stamen", _petal, Enumerable.Range(0, 21).Select(i => { float a = i * 2.39996f, q = Mathf.Sqrt(i / 21f); return (T(c + new Vector3(-Mathf.Sin(a), 0.006f, -Mathf.Cos(a)) * 0.007f * q, a, 0, 0.060f + 0.016f * _r.Randf()), new Color(0.9f, _r.Randf(), 0.06f + 0.42f * q, 1)); }), false);
    }

    /// <summary>Called every frame with how far each kind has grown.</summary>
    public void Step(float[] now, Vector3 eye, float dawn, float d)
    {
        if (_mesh.Count == 0) return; _t += d; for (int k = 0; k < 6; k++) _full[k] = Mathf.Pow(Mathf.Clamp(now[k], 0, 1), 0.55f); now = _full;        // even a poor sample makes a whole plant; good ones make more of it
        var look = eye - _at; for (int k = 0; k < 6; k++) foreach (var n in _set[k]) n.Visible = now[k] > 0.004f;
        foreach (var m in new[] { _frond, _seed, _stemMat, _vine, _vineLeaf, _petal, _crystal, _sepal }) Set(m, "clock", _t % 3600f);
        // while something is growing its shadow has to be drawn again; a nudge too small to see does it, four times a second
        float sum = 0; for (int k = 0; k < 6; k++) sum += now[k]; _shade -= d; if (Mathf.Abs(sum - _sum) > 0.004f && _shade < 0) { _shade = 0.25f; _sum = sum; _nudge = -_nudge; Position = _at + new Vector3(0, _nudge, 0); }
        foreach (var f in _fronds)
        {
            float g = Mathf.Clamp((now[0] * 1.36f - f.Late * 0.62f) / (1 - f.Late * 0.35f), 0, 1) * f.Cap; f.M.Visible = g > 0.002f; if (!f.M.Visible) continue; f.M.SetInstanceShaderParameter(Nm.Of("grow"), g);
            float want = Mathf.Atan2(look.X - f.M.Position.X, look.Z - f.M.Position.Z), turn = Mathf.Wrap(want - f.Yaw, -Mathf.Pi, Mathf.Pi); f.Shown = Mathf.Lerp(f.Shown, Mathf.Clamp(turn, -0.5f, 0.5f) * 0.55f, 1 - Mathf.Exp(-d * 0.45f)); f.M.SetInstanceShaderParameter(Nm.Of("turn"), f.Shown);
        }
        float ground = Mathf.Max(now[1], 0.50f * PortSide.Ease(Mathf.Clamp(now.Max() * 1.7f, 0, 1))); foreach (var n in _set[1]) n.Visible = ground > 0.004f; Set(_fur, "grow", ground * 1.12f); Set(_moss, "grow", ground * 1.08f - 0.04f); Set(_spore, "grow", Mathf.Max(0, now[1] * 1.2f - 0.12f)); _g.Film(ground); if (_crumb != null) { _crumb.Roughness = Mathf.Lerp(0.95f, 0.58f, dawn); _crumb.AlbedoColor = new Color(0.046f, 0.032f, 0.022f).Lerp(new Color(0.014f, 0.010f, 0.007f), dawn); } Set(_pool, "fill", dawn);
        float w = now[2], rise = PortSide.Ease(Mathf.Clamp(w * 5, 0, 1)), full = PortSide.Ease(Mathf.Clamp(w * 3.2f - 0.35f, 0, 1)); if (_cradle != null) { _cradle.Visible = w > 0.004f; _cradle.Position = _globeAt - new Vector3(0, 0.42f * (1 - rise), 0); } if (_globe != null) { _globe.Visible = full > 0.01f; float s = GlobeR * full * (1 + 0.02f * Mathf.Sin(_t * 6) * (1 - full)); _globe.Scale = new Vector3(s, s, s); } Set(_globeMat, "lit", dawn);
        foreach (var s in _swim)
        {
            float g = PortSide.Ease(Mathf.Clamp((w * 1.25f - 0.35f - s.Late * 0.5f) * 5, 0, 1)); s.M.Visible = g > 0.01f && full > 0.9f; if (!s.M.Visible) continue;
            Vector3 At(float t) => new(s.A.X * Mathf.Sin(t * s.F.X * Mathf.Tau * 0.5f + s.P.X), s.A.Y * Mathf.Sin(t * s.F.Y * Mathf.Tau * 0.5f + s.P.Y), s.A.Z * Mathf.Cos(t * s.F.Z * Mathf.Tau * 0.5f + s.P.Z)); float tt = _t * 0.62f + 0.10f * Mathf.Sin(_t * 0.7f + s.P.X); var p = At(tt); var v = At(tt + 0.05f) - p; float sp = v.Length(); if (sp > 1e-6f) { var f = v / sp; var up = (Vector3.Up + p * -3f).Normalized(); if (Mathf.Abs(f.Dot(up)) > 0.97f) up = Vector3.Right; var b = Basis.LookingAt(-f, up); s.M.Transform = new Transform3D(b.Scaled(Vector3.One * s.Size * g), _globeAt + p); } s.Beat = Mathf.Lerp(s.Beat, Mathf.Clamp(sp * 90, 0.5f, 1.35f), 1 - Mathf.Exp(-d * 2)); s.M.SetInstanceShaderParameter(Nm.Of("beat"), s.Beat);
        }
        Set(_seed, "grow", now[3] * 1.12f); foreach (var (m, late, s) in _stem) { float g = PortSide.Ease(Mathf.Clamp((now[3] * 1.15f - late * 0.8f) * 3.2f, 0, 1)); m.Visible = g > 0.01f; }
        Set(_vine, "grow", now[4]); Set(_vineLeaf, "grow", now[4]); if (_vineStem != null) _vineStem.Visible = now[4] > 0.004f; Set(_petal, "grow", now[5]); Set(_crystal, "grow", now[5]); Set(_sepal, "grow", now[5]);
    }
}

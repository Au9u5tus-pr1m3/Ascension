using Godot;

namespace Ascension;

/// <summary>
/// The lab: a half round hall with five windows, the table that carries a world in the middle of it, and one sealed sample cell in the starboard wall.
/// The hall looks away from everything worth seeing, so the sky is turned for it while he is inside or a door to it stands open.
/// For the bench: Reach(left, point) sends a steel arm to a place in the cell, Grip closes its jaws, Seal drops the shutter, Turn spins the stage.
/// Places in the cell: sample_stage, port_cradle_a, port_cradle_b, port_archive, port_furnace. Tools hang from the turret over the stage.
/// </summary>
[Module("lab_windows")]
public partial class LabWindows : ArkModule
{
    public static LabWindows? I { get; private set; }
    /// <summary>The middle of the round table, on the floor.</summary>
    public static readonly Vector3 TableAt = new(-4.3f, 0, 7.9f);
    /// <summary>The table itself. <see cref="SurveyTable"/> decides what it shows.</summary>
    public LabTable Table { get; private set; } = null!;
    /// <summary>0 the room as it is, 1 its lamps drawn down so that the world over the table is the brightest thing in it.</summary>
    public float Hush;
    /// <summary>1 puts out the room behind him while he works at the cell, so that the sample has the light to itself.</summary>
    public float Night;
    /// <summary>Is he in the hall?</summary>
    public bool Inside { get; private set; }

    // ------------------------------------------------ the sample cell
    sealed class Arm
    {
        public readonly Node3D?[] J = new Node3D?[3]; public readonly Transform3D[] Rest = new Transform3D[3]; public Node3D? JawA, JawB; public Vector3 S, E, W, T; public float A, B, C; public Vector3 Goal, At, Dir = Vector3.Down, Want = Vector3.Down; public float Grip, GripWant; public bool Mine; public Node3D? Handle; public Basis Handle0; public bool Ok; public float Speed = 2.2f; public Vector3 Pole; public Vector3 JawA0, JawB0; public Vector3 GripAxis;
    }
    readonly Arm[] _arm = new Arm[2]; Node3D? _shutter, _stage, _turret; Vector3 _shut0; float _seal, _sealWant, _cell = 1, _cellNow = 1; SpotLight3D? _key; OmniLight3D? _fill; float _key0, _fill0, _t, _work; Color _keyInk; readonly RandomNumberGenerator _r = new() { Seed = 73 }; readonly float[] _idle = new float[2];
    const float Drop = 1.16f;
    /// <summary>Hands off: while true the cell does nothing by itself.</summary>
    public bool InUse { get; set; }
    /// <summary>Degrees the stage turns each second.</summary>
    public readonly float[] Turn = { 5 };
    /// <summary>Which tool faces the sample: 0 warm coil, 1 lamp, 2 press.</summary>
    public int Tool { get; set; }
    /// <summary>Brightness of the cell's lamp, 0 dark to 2.</summary>
    public void Light(int window, float level) => _cell = level;
    /// <summary>Drop or lift the isolation shutter.</summary>
    public void Seal(int window, bool shut) { if ((_sealWant > 0.5f) == shut) return; _sealWant = shut ? 1 : 0; Sfx.I.At("cradle_seal", _shutter ?? this, -2); }
    public bool Sealed(int window) => _sealWant > 0.5f;
    /// <summary>0 raised, 1 down.</summary>
    public float Shutter(int window) => _seal;
    /// <summary>Send an arm's fingertips to a point in world space. way is the direction the fingers point.</summary>
    public void Reach(bool left, Vector3 world, Vector3? way = null, float speed = 2.6f, int window = 0) { var a = _arm[left ? 0 : 1]; if (a is not { Ok: true }) return; a.Goal = GlobalTransform.AffineInverse() * world; a.Want = way is { } w ? (GlobalBasis.Inverse() * w).Normalized() : a.Want; a.Speed = speed; a.Mine = true; }
    /// <summary>Fingertips now, in world space.</summary>
    public Vector3 Tip(bool left, int window = 0) => _arm[left ? 0 : 1] is { Ok: true } a ? GlobalTransform * a.At : GlobalPosition;
    /// <summary>0 open, 1 closed on something small.</summary>
    public void Grip(bool left, float closed, int window = 0) { if (_arm[left ? 0 : 1] is { Ok: true } a) { a.GripWant = Mathf.Clamp(closed, 0, 1); a.Mine = true; } }
    /// <summary>Give the arms back to the ship.</summary>
    public void Release(int window = 0) { foreach (var a in _arm) if (a != null) { a.Mine = false; a.GripWant = 0.2f; } }
    public Node3D? Stage(int window = 0) => _stage;

    // ------------------------------------------------
    readonly Node3D?[] _hoop = new Node3D?[2], _core = new Node3D?[3]; Node3D? _case; Vector3 _ra, _rb; float _caseAt = 0.3f, _caseWant = 0.85f, _caseWait, _hush, _night; readonly List<(Light3D l, float e, float keep)> _mood = new(); AreaLight3D _glass = null!; readonly List<Door> _ways = new(); bool _open;
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model != null) { PortSide.Reskin(Model, PortSide.Pane); PortSide.Reskin(Model, n => n == "deck.hall" ? Floor : null); }
        AddChild(Table = new LabTable { Name = "Table", Position = TableAt });
        _shutter = Part("mv_shutter_1"); if (_shutter is { } s) _shut0 = s.Position; _stage = Part("mv_stage"); _turret = Part("mv_turret"); _key = GetNodeOrNull<SpotLight3D>("spot_cell_1"); _fill = GetNodeOrNull<OmniLight3D>("omni_cell_1"); _key0 = _key?.LightEnergy ?? 0; _keyInk = _key?.LightColor ?? Colors.White; _fill0 = _fill?.LightEnergy ?? 0; PortSide.Level(Part("glow_seal_1"), 0.02f);
        for (int k = 0; k < 2; k++)
        {
            string t = k == 0 ? "l" : "r"; var a = _arm[k] = new Arm(); for (int i = 0; i < 3; i++) a.J[i] = Part($"mv_arm_{t}_{i + 1}"); a.JawA = Part($"mv_jaw_{t}_a"); a.JawB = Part($"mv_jaw_{t}_b"); a.Handle = Part($"mv_handle_{t}"); if (a.Handle != null) a.Handle0 = a.Handle.Basis;
            if (a.J.Any(x => x == null) || Mark($"arm_{t}_s") is not { } ms) continue;
            a.S = ms.At.Origin; a.E = Mark($"arm_{t}_e")!.At.Origin; a.W = Mark($"arm_{t}_w")!.At.Origin; a.T = Mark($"arm_{t}_t")!.At.Origin; a.A = a.S.DistanceTo(a.E); a.B = a.E.DistanceTo(a.W); a.C = a.W.DistanceTo(a.T); a.Pole = (a.E - (a.S + a.W) * 0.5f).Normalized();
            var inv = GlobalTransform.AffineInverse(); for (int i = 0; i < 3; i++) a.Rest[i] = inv * a.J[i]!.GlobalTransform; a.At = a.Goal = a.T; a.Dir = a.Want = (a.T - a.W).Normalized(); if (a.JawA != null) a.JawA0 = a.JawA.Position; if (a.JawB != null) a.JawB0 = a.JawB.Position; if (a.JawA != null && a.JawB != null) a.GripAxis = (a.JawB0 - a.JawA0).Normalized(); a.Grip = a.GripWant = 0.2f; a.Ok = true;
        }
        _case = Part("mv_carrier"); _ra = Mark("rail_a")?.At.Origin ?? Vector3.Zero; _rb = Mark("rail_b")?.At.Origin ?? Vector3.Zero; for (int i = 0; i < 2; i++) _hoop[i] = Part($"mv_hoop_{i + 1}"); for (int i = 0; i < 3; i++) _core[i] = Part($"mv_core_{i + 1}");
        foreach (var l in GetChildren().OfType<Light3D>()) { string n = l.Name; float keep = n.StartsWith("spot_halo") ? 0.16f : n.StartsWith("spot_table") ? 0.62f : n.StartsWith("omni_cove") ? 0.45f : n.StartsWith("omni_rack") || n.StartsWith("omni_core") || n.StartsWith("omni_desk") ? 0.55f : 1; if (l != _key && l != _fill && !n.StartsWith("lamp_")) _mood.Add((l, l.LightEnergy, keep)); }
        // small things and flat ones throw no shadow; the lamps over the table draw only the table, and him; the lamps at the feet of the ribs draw none
        foreach (var f in Parts("f_")) if (f is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var l in GetChildren().OfType<Light3D>()) if (l.Name.ToString() is var n && (n.StartsWith("spot_halo") || n.StartsWith("spot_table"))) l.ShadowCasterMask = LabTable.Casts | NoahBody.Seen;
        foreach (var l in Lamps) if (l.Position.Z is > 3 and < 13) foreach (var x in l.GetChildren().OfType<SpotLight3D>()) x.ShadowEnabled = false;
        // what the world outside throws in through the glass
        AddChild(_glass = new AreaLight3D { Name = "Windows", AreaSize = new Vector2(7.5f, 2.6f), AreaRange = 11f, LightEnergy = 0, LightVolumetricFogEnergy = 0.4f, LightSpecular = 0.55f, ShadowEnabled = false, Position = new Vector3(-8.9f, 1.9f, 7.9f), RotationDegrees = new Vector3(0, -90, 0) });
        foreach (var m in Parts("glow_core_")) PortSide.Level(m, 0.10f);
    }

    static ShaderMaterial? _floor;
    /// <summary>The hall's floor: the ship's deck, polished by nobody ever walking on it.</summary>
    static ShaderMaterial Floor { get { if (_floor != null) return _floor; _floor = (ShaderMaterial)Mats.Get("deck").Duplicate(); _floor.SetShaderParameter(Nm.Of("base"), new Color("#24221f")); _floor.SetShaderParameter(Nm.Of("rough"), 0.24f); _floor.SetShaderParameter(Nm.Of("scratch"), 0.45f); _floor.SetShaderParameter(Nm.Of("grime"), 0.30f); _floor.SetShaderParameter(Nm.Of("clear"), 0.35f); return _floor; } }

    // ------------------------------------------------ the sky in the windows
    /// <summary>Where the edge of the world stands in the windows: compass (0 bow, -90 straight out), height of the edge there, how it falls to the right, and where the star stands round it.</summary>
    public static float SkyAz = -106, SkyEl = 5.5f, SkyFall = 16, SkySun = 118;
    static float Arg(string k, float d) => Shot.I?.Arg(k) is { Length: > 0 } t ? (float)Shot.F(t) : d;
    static bool Alone => Ark.I == null && Noah.I == null;
    void Sky()
    {
        if (_ways.Count == 0 && Ark.I is { } ark) foreach (var n in new[] { "airlock", "P2" }) if (ark.Gate(n, "lab_windows") is { } g) { _ways.Add(g); g.Moved += open => { if (open && IsInsideTree()) { _open = true; TurnSky(); } }; }
        if (_open && !_ways.Any(w => w.Asks)) _open = false; if (Alone || Inside || _open) TurnSky(); 
    }
    void TurnSky()
    {
        if (SpaceView.I is not { } v) return; var world = v.WorldCentre; float dist = v.GlobeRadius > 0 ? world.Length() / v.GlobeRadius : 99; Basis b;
        if (dist is > 1.001f and < 9f)
        {
            float r = Mathf.Asin(1 / dist), f = Mathf.DegToRad(Arg("lab_fall", SkyFall)); var edge = SpaceMap.Dir(Arg("lab_az", SkyAz), Arg("lab_el", SkyEl)); var right = edge.Cross(Vector3.Up).Normalized(); var up = right.Cross(edge).Normalized(); var inward = (-up * Mathf.Cos(f) - right * Mathf.Sin(f)).Normalized(); var c1 = (edge * Mathf.Cos(r) + inward * Mathf.Sin(r)).Normalized();
            var c0 = world.Normalized(); var s0 = v.StarDirection; s0 = (s0 - c0 * s0.Dot(c0)).Normalized(); var e1 = (edge - c1 * edge.Dot(c1)).Normalized().Rotated(c1, Mathf.DegToRad(Arg("lab_sun", SkySun))); b = new Basis(c1, e1, c1.Cross(e1)) * new Basis(c0, s0, c0.Cross(s0)).Transposed();
        }
        else b = new Basis(new Vector3(0.12f, 0.98f, 0.15f).Normalized(), Mathf.DegToRad(64));
        v.RoomTurn = b.Orthonormalized();
    }
    /// <summary>A direction outside as it is seen from in here.</summary>
    public static Vector3 Seen(Vector3 dir) => (SpaceView.I?.RoomTurn ?? Basis.Identity) * dir;
    /// <summary>Out of sight a stop stops thinking, so what it does to the rest of the ship has to be undone first.</summary>
    public override void SetNear(bool near, bool visible) { if (!visible) { Inside = _open = false; } base.SetNear(near, visible); }

    /// <summary>Two-bone reach: puts the wrist where the fingers need it, with the elbow kept up and out.</summary>
    void Pose(Arm a)
    {
        var w = a.At - a.Dir * a.C; var sw = w - a.S; float len = Mathf.Clamp(sw.Length(), Mathf.Abs(a.A - a.B) + 0.02f, a.A + a.B - 0.004f); var dir = sw.Normalized(); w = a.S + dir * len;
        float x = (a.A * a.A - a.B * a.B + len * len) / (2 * len), y = Mathf.Sqrt(Mathf.Max(0, a.A * a.A - x * x)); var pole = (a.Pole - dir * a.Pole.Dot(dir)).Normalized(); var e = a.S + dir * x + pole * y; var g = GlobalTransform;
        void Set(int i, Vector3 at, Vector3 rest, Vector3 now, Vector3 side0, Vector3 side1) { var f0 = Frame(rest, side0); var f1 = Frame(now, side1); a.J[i]!.GlobalTransform = g * new Transform3D(f1 * f0.Inverse() * a.Rest[i].Basis, at); }
        var n0 = (a.E - a.S).Cross(a.W - a.E).Normalized(); var n1 = (e - a.S).Cross(w - e).Normalized();
        Set(0, a.S, a.E - a.S, e - a.S, n0, n1); Set(1, e, a.W - a.E, w - e, n0, n1); Set(2, w, a.T - a.W, a.Dir, n0, n1);
        float o = Mathf.Lerp(0.014f, -0.012f, a.Grip); if (a.JawA != null) a.JawA.Position = a.JawA0 - a.GripAxis * o; if (a.JawB != null) a.JawB.Position = a.JawB0 + a.GripAxis * o;
        // the master end copies the slave, small
        if (a.Handle != null) { var m = (a.At - a.T) * 0.34f; a.Handle.Basis = Basis.FromEuler(new Vector3(-m.Z * 0.5f, -m.Z * 0.35f - m.X * 0.2f, -m.Y * 0.55f)) * a.Handle0; }
    }
    static Basis Frame(Vector3 d, Vector3 side) { var y = d.Normalized(); var z = (side - y * side.Dot(y)).Normalized(); return new Basis(y.Cross(z), y, z); }

    public override void _Process(double delta)
    {
        // Until the survey begins the table sleeps: nobody on board has seen yet what lies behind the gate. Afterwards it keeps the world they were at.
        if (SurveyTable.I == null && Ark.I != null) { bool seen = Game.I.Stage >= Ascension.Core.Stage.Survey; Table.Globe.Whole = seen ? 1 : 0; Table.Awake = seen ? 1 : 0.12f; }
        float d = (float)delta; _t += d; Inside = Noah.I is { } n && IsInstanceValid(n) && n.IsInsideTree() && ToLocal(n.GlobalPosition) is { X: > -9.7f and < 2.2f, Y: > -1 and < 4, Z: > 0 and < 16 }; Sky();
        // the light of the room
        _hush = Mathf.Lerp(_hush, Hush, 1 - Mathf.Exp(-d * 1.8f)); _night = Mathf.Lerp(_night, Night, 1 - Mathf.Exp(-d * 3.2f)); foreach (var (l, e, keep) in _mood) l.LightEnergy = e * Mathf.Lerp(1, keep, _hush) * (1 - _night); PortSide.Level(Part("glow_halo"), Mathf.Lerp(0.42f, 0.10f, _hush));
        if (SpaceView.I is { } v) { var w = v.WorldShine; float k = Mathf.Max(w.R, Mathf.Max(w.G, w.B)); _glass.Visible = Near && k > 0.002f; if (_glass.Visible) { _glass.LightColor = new Color(w.R / k, w.G / k, w.B / k); _glass.LightEnergy = Mathf.Min(1.3f, k * 2.4f); } } else _glass.Visible = false;
        for (int i = 0; i < 2; i++) _hoop[i]?.RotateY(d * (i == 0 ? 0.045f : -0.031f)); for (int i = 0; i < 3; i++) if (_core[i] is { } c && Mathf.Sin(_t * 0.21f + i * 2.1f) > 0.2f) c.RotateY(d * 0.22f);
        // the cell
        _stage?.RotateY(Mathf.DegToRad(Turn[0]) * d); if (_turret is { } tr) tr.Rotation = new Vector3(0, Mathf.LerpAngle(tr.Rotation.Y, Tool * Mathf.Tau / 3, 1 - Mathf.Exp(-d * 2.5f)), 0);
        // the shutter falls like a weight, bounces once, and is winched back slowly
        _seal = Mathf.MoveToward(_seal, _sealWant, d * (_sealWant > _seal ? 1.9f : 0.35f)); float f = _seal; float y = _sealWant > 0.5f ? Mathf.Min(1, f * f * 1.35f) - (f is > 0.86f and < 1 ? 0.03f * Mathf.Sin((f - 0.86f) / 0.14f * Mathf.Pi) : 0) : PortSide.Ease(f); if (_shutter is { } s) s.Position = _shut0 - new Vector3(0, Drop * y, 0);
        PortSide.Level(Part("glow_seal_1"), 0.02f + f * (0.75f + 0.35f * Mathf.Sin(_t * 5f)));
        _cellNow = Mathf.Lerp(_cellNow, _cell * (1 - 0.85f * f), 1 - Mathf.Exp(-d * 4)); _work = Mathf.MoveToward(_work, InUse ? 1 : 0, d * 1.2f); if (_key is { } key) { key.LightEnergy = _key0 * _cellNow * (1 + 0.35f * _work); key.SpotAngle = Mathf.Lerp(62, 33, _work); key.LightColor = _keyInk.Lerp(new Color("#f4f6ff"), _work); } if (_fill is { } o) o.LightEnergy = _fill0 * _cellNow * (1 - 0.72f * _work); PortSide.Level(Part("glow_cell_1"), 0.02f + 0.20f * _cellNow);
        for (int q = 0; q < 2; q++)
        {
            var a = _arm[q]; if (a is not { Ok: true }) continue; if (!a.Mine && !InUse) Idle(a, q, d);
            float r = 1 - Mathf.Exp(-d * a.Speed); a.At = a.At.Lerp(a.Goal, r); a.Dir = (a.Dir.Lerp(a.Want, r) + new Vector3(0, 0, 1e-6f)).Normalized(); a.Grip = Mathf.Lerp(a.Grip, a.GripWant, 1 - Mathf.Exp(-d * 6)); Pose(a);
        }
        foreach (var (g, i) in Parts("glow_lab_").Concat(Parts("glow_port_")).Concat(Parts("glow_desk_")).Select((g, i) => (g, i))) PortSide.Level(g, 0.35f + 0.65f * (Mathf.Sin(_t * (0.6f + i * 0.13f) + i * 2.1f) > -0.4f ? 1 : 0.15f));
        if (_case != null && _rb != _ra)
        {
            _caseWait -= d; if (_caseWait < 0) { _caseAt = Mathf.MoveToward(_caseAt, _caseWant, d * 0.045f); if (Mathf.Abs(_caseAt - _caseWant) < 0.001f) { _caseWant = _r.Randf(); _caseWait = _r.RandfRange(4, 14); } }
            _case.Position = _ra.Lerp(_rb, _caseAt) with { Y = _case.Position.Y };
        }
    }

    // small tidy movements: look at the sample, turn it, think, go back
    void Idle(Arm a, int i, float d)
    {
        _idle[i] -= d; if (_idle[i] > 0) return; _idle[i] = _r.RandfRange(1.6f, 4.8f); a.Speed = _r.RandfRange(1.2f, 2.6f);
        a.Goal = a.T + new Vector3(_r.RandfRange(-0.16f, 0.10f), _r.RandfRange(-0.02f, 0.16f), _r.RandfRange(-0.12f, 0.12f)); a.Want = ((a.T - a.W).Normalized() + new Vector3(_r.RandfRange(-0.3f, 0.3f), _r.RandfRange(-0.3f, 0.1f), _r.RandfRange(-0.3f, 0.3f))).Normalized(); a.GripWant = _r.Randf() < 0.4f ? 0.9f : 0.15f;
    }
}

using Godot;

namespace Ascension;

/// <summary>
/// The two sealed sample cells. The bench game uses the first window (index 0).
/// Reach(left, point) sends a steel arm to a place in the cell; Grip closes its jaws; Seal drops the shutter; Turn spins the stage.
/// Places in the cell: sample_stage, port_cradle_a, port_cradle_b, port_archive, port_furnace. Tools hang from the turret over the stage.
/// </summary>
[Module("lab_windows")]
public partial class LabWindows : ArkModule
{
    sealed class Arm
    {
        public readonly Node3D?[] J = new Node3D?[3]; public readonly Transform3D[] Rest = new Transform3D[3]; public Node3D? JawA, JawB; public Vector3 S, E, W, T; public float A, B, C; public Vector3 Goal, At, Dir = Vector3.Down, Want = Vector3.Down; public float Grip, GripWant; public bool Mine; public Node3D? Handle; public Basis Handle0; public bool Ok; public float Speed = 2.2f; public Vector3 Pole; public Vector3 JawA0, JawB0; public Vector3 GripAxis;
    }
    readonly Arm[,] _arm = new Arm[2, 2]; readonly Node3D?[] _shutter = new Node3D?[2], _stage = new Node3D?[2], _turret = new Node3D?[2]; readonly Vector3[] _shut0 = new Vector3[2]; readonly float[] _seal = new float[2], _sealWant = new float[2]; readonly float[] _cell = { 1, 0.55f }, _cellNow = { 1, 0.55f };
    readonly SpotLight3D?[] _key = new SpotLight3D?[2]; readonly OmniLight3D?[] _fill = new OmniLight3D?[2]; readonly float[] _key0 = new float[2], _fill0 = new float[2]; Node3D? _case; Vector3 _ra, _rb; float _t, _caseAt = 0.3f, _caseWant = 0.85f, _caseWait; readonly RandomNumberGenerator _r = new() { Seed = 73 }; readonly float[] _idle = new float[4];
    const float Drop = 1.16f;
    /// <summary>The middle of the round table, on the floor.</summary>
    public static readonly Vector3 TableAt = new(-4.3f, 0, 7.9f);

    // ------------------------------------------------ for the bench game
    /// <summary>Hands off: while true the first cell does nothing by itself.</summary>
    public bool InUse { get; set; }
    /// <summary>Degrees the stage turns each second, for each window.</summary>
    public readonly float[] Turn = { 5, -3.5f };
    /// <summary>Which tool faces the sample: 0 warm coil, 1 lamp, 2 press.</summary>
    public int Tool { get; set; }
    /// <summary>Brightness of a cell's lamp, 0 dark to 2.</summary>
    public void Light(int window, float level) => _cell[window] = level;
    /// <summary>Drop or lift the isolation shutter.</summary>
    public void Seal(int window, bool shut) { if ((_sealWant[window] > 0.5f) == shut) return; _sealWant[window] = shut ? 1 : 0; Sfx.I.At("cradle_seal", _shutter[window] ?? this, -2); }
    public bool Sealed(int window) => _sealWant[window] > 0.5f;
    /// <summary>0 raised, 1 down.</summary>
    public float Shutter(int window) => _seal[window];
    /// <summary>Send an arm's fingertips to a point in world space. way is the direction the fingers point.</summary>
    public void Reach(bool left, Vector3 world, Vector3? way = null, float speed = 2.6f, int window = 0) { var a = _arm[window, left ? 0 : 1]; if (a is not { Ok: true }) return; a.Goal = GlobalTransform.AffineInverse() * world; a.Want = way is { } w ? (GlobalBasis.Inverse() * w).Normalized() : a.Want; a.Speed = speed; a.Mine = true; }
    /// <summary>Fingertips now, in world space.</summary>
    public Vector3 Tip(bool left, int window = 0) => _arm[window, left ? 0 : 1] is { Ok: true } a ? GlobalTransform * a.At : GlobalPosition;
    /// <summary>0 open, 1 closed on something small.</summary>
    public void Grip(bool left, float closed, int window = 0) { if (_arm[window, left ? 0 : 1] is { Ok: true } a) { a.GripWant = Mathf.Clamp(closed, 0, 1); a.Mine = true; } }
    /// <summary>Give the arms back to the ship.</summary>
    public void Release(int window = 0) { foreach (int s in new[] { 0, 1 }) if (_arm[window, s] is { } a) { a.Mine = false; a.GripWant = 0.2f; } }
    public Node3D? Stage(int window = 0) => _stage[window];
    /// <summary>Return true to take over when Noah steps up to window 0 or 1. Otherwise he just watches.</summary>
    public static Func<int, bool>? OnUse;
    public UsePoint? Use { get; private set; }

    // ------------------------------------------------
    QuietLook _look = null!;
    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model != null) PortSide.Reskin(Model, PortSide.Pane);
        for (int w = 0; w < 2; w++)
        {
            string n = w == 0 ? "" : "2", u = w == 0 ? "" : "_2"; _shutter[w] = Part($"mv_shutter_{w + 1}"); if (_shutter[w] is { } s) _shut0[w] = s.Position; _stage[w] = Part("mv_stage" + u); _turret[w] = Part("mv_turret" + u);
            _key[w] = GetNodeOrNull<SpotLight3D>($"spot_cell_{w + 1}"); _fill[w] = GetNodeOrNull<OmniLight3D>($"omni_cell_{w + 1}"); _key0[w] = _key[w]?.LightEnergy ?? 0; _fill0[w] = _fill[w]?.LightEnergy ?? 0; PortSide.Level(Part($"glow_seal_{w + 1}"), 0.02f);
            for (int k = 0; k < 2; k++)
            {
                string t = k == 0 ? "l" : "r"; var a = _arm[w, k] = new Arm(); for (int i = 0; i < 3; i++) a.J[i] = Part($"mv_arm{n}_{t}_{i + 1}"); a.JawA = Part($"mv_jaw{n}_{t}_a"); a.JawB = Part($"mv_jaw{n}_{t}_b"); a.Handle = Part($"mv_handle_{t}{n}"); if (a.Handle != null) a.Handle0 = a.Handle.Basis;
                if (a.J.Any(x => x == null) || Mark($"arm{n}_{t}_s") is not { } ms) continue;
                a.S = ms.At.Origin; a.E = Mark($"arm{n}_{t}_e")!.At.Origin; a.W = Mark($"arm{n}_{t}_w")!.At.Origin; a.T = Mark($"arm{n}_{t}_t")!.At.Origin; a.A = a.S.DistanceTo(a.E); a.B = a.E.DistanceTo(a.W); a.C = a.W.DistanceTo(a.T); a.Pole = (a.E - (a.S + a.W) * 0.5f).Normalized();
                var inv = GlobalTransform.AffineInverse(); for (int i = 0; i < 3; i++) a.Rest[i] = inv * a.J[i]!.GlobalTransform; a.At = a.Goal = a.T; a.Dir = a.Want = (a.T - a.W).Normalized(); if (a.JawA != null) a.JawA0 = a.JawA.Position; if (a.JawB != null) a.JawB0 = a.JawB.Position; if (a.JawA != null && a.JawB != null) a.GripAxis = (a.JawB0 - a.JawA0).Normalized(); a.Grip = a.GripWant = 0.2f; a.Ok = true;
            }
        }
        _case = Part("mv_carrier"); _ra = Mark("rail_a")?.At.Origin ?? Vector3.Zero; _rb = Mark("rail_b")?.At.Origin ?? Vector3.Zero;
        _look = new QuietLook(); AddChild(_look); Use = AddUse("lab", "Work at the window", () => { if (OnUse?.Invoke(0) == true) return; _look.Open(At("view_lab"), 56, 1f); });
        AddUse("lab_2", "Look in", () => { if (OnUse?.Invoke(1) == true) return; var v = Mark("view_lab"); if (v == null) return; var o = v.At; o.Origin += (Mark("use_lab_2")?.At.Origin ?? Vector3.Zero) - (Mark("use_lab")?.At.Origin ?? Vector3.Zero); _look.Open(GlobalTransform * o, 56, 1f); });
    }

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
        if (a.Handle != null) { var m = (a.At - a.T) * 0.34f; a.Handle.Basis = Basis.FromEuler(new Vector3(-m.Z * 0.5f, m.Z * 0.35f + m.X * 0.2f, m.Y * 0.55f)) * a.Handle0; }
    }
    static Basis Frame(Vector3 d, Vector3 side) { var y = d.Normalized(); var z = (side - y * side.Dot(y)).Normalized(); return new Basis(y.Cross(z), y, z); }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        for (int w = 0; w < 2; w++)
        {
            _stage[w]?.RotateY(Mathf.DegToRad(Turn[w]) * d); if (_turret[w] is { } tr) tr.Rotation = new Vector3(0, Mathf.LerpAngle(tr.Rotation.Y, w == 0 ? Tool * Mathf.Tau / 3 : Mathf.Floor(_t / 9f) * Mathf.Tau / 3, 1 - Mathf.Exp(-d * 2.5f)), 0);
            // the shutter falls like a weight, bounces once, and is winched back slowly
            _seal[w] = Mathf.MoveToward(_seal[w], _sealWant[w], d * (_sealWant[w] > _seal[w] ? 1.9f : 0.35f)); float f = _seal[w]; float y = _sealWant[w] > 0.5f ? Mathf.Min(1, f * f * 1.35f) - (f is > 0.86f and < 1 ? 0.03f * Mathf.Sin((f - 0.86f) / 0.14f * Mathf.Pi) : 0) : PortSide.Ease(f); if (_shutter[w] is { } s) s.Position = _shut0[w] - new Vector3(0, Drop * y, 0);
            PortSide.Level(Part($"glow_seal_{w + 1}"), 0.02f + f * (0.75f + 0.35f * Mathf.Sin(_t * 5f)));
            _cellNow[w] = Mathf.Lerp(_cellNow[w], _cell[w] * (1 - 0.85f * f), 1 - Mathf.Exp(-d * 4)); if (_key[w] is { } k) k.LightEnergy = _key0[w] * _cellNow[w]; if (_fill[w] is { } o) o.LightEnergy = _fill0[w] * _cellNow[w]; PortSide.Level(Part($"glow_cell_{w + 1}"), 0.02f + 0.20f * _cellNow[w]);
            for (int q = 0; q < 2; q++)
            {
                var a = _arm[w, q]; if (a is not { Ok: true }) continue;
                if (!a.Mine && !(w == 0 && InUse)) Idle(a, w * 2 + q, d);
                float r = 1 - Mathf.Exp(-d * a.Speed); a.At = a.At.Lerp(a.Goal, r); a.Dir = (a.Dir.Lerp(a.Want, r) + new Vector3(0, 0, 1e-6f)).Normalized(); a.Grip = Mathf.Lerp(a.Grip, a.GripWant, 1 - Mathf.Exp(-d * 6)); Pose(a);
            }
        }
        foreach (var (g, i) in Parts("glow_lab_").Concat(Parts("glow_port_")).Select((g, i) => (g, i))) PortSide.Level(g, 0.35f + 0.65f * (Mathf.Sin(_t * (0.6f + i * 0.13f) + i * 2.1f) > -0.4f ? 1 : 0.15f));
        if (_case != null && _rb != _ra)
        {
            _caseWait -= d; if (_caseWait < 0) { _caseAt = Mathf.MoveToward(_caseAt, _caseWant, d * 0.045f); if (Mathf.Abs(_caseAt - _caseWant) < 0.001f) { _caseWant = _r.Randf(); _caseWait = _r.RandfRange(2, 7); } }
            _case.Position = _ra.Lerp(_rb, _caseAt) with { Y = _case.Position.Y };
        }
    }

    // small tidy movements: look at the sample, turn it, think, go back
    void Idle(Arm a, int i, float d)
    {
        _idle[i] -= d; if (_idle[i] > 0) return; _idle[i] = _r.RandfRange(1.6f, 4.8f); a.Speed = _r.RandfRange(1.2f, 2.6f);
        a.Goal = a.T + new Vector3(_r.RandfRange(-0.10f, 0.16f), _r.RandfRange(-0.02f, 0.16f), _r.RandfRange(-0.12f, 0.12f)); a.Want = ((a.T - a.W).Normalized() + new Vector3(_r.RandfRange(-0.3f, 0.3f), _r.RandfRange(-0.3f, 0.1f), _r.RandfRange(-0.3f, 0.3f))).Normalized(); a.GripWant = _r.Randf() < 0.4f ? 0.9f : 0.15f;
    }
}

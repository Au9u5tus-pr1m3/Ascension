using Godot;

namespace Ascension;

/// <summary>
/// A jointed arm finishes a mechanical hand, touching each knuckle and waiting for the finger to answer.
/// Further along, three hot nozzles draw a hull bell, one line at a time.
/// </summary>
[Module("fabrication")]
public partial class Fabrication : ArkModule
{
    public static Fabrication? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    /// <summary>Set false to hold the arm still, for a story beat.</summary>
    public bool Working { get; set; } = true;
    /// <summary>1 is the usual pace of the ring printer.</summary>
    public float PrintSpeed { get; set; } = 1f;

    Node3D? _f1, _f2, _f3, _f4, _ring, _bell; readonly List<Node3D> _fingers = new(); readonly List<Basis> _fingerHome = new(); readonly List<float> _flex = new(), _flexV = new(); readonly List<Vector3> _taps = new();
    Vector3 _sh, _tip, _from, _to, _rest; float _l1 = 0.8f, _l2 = 0.74f, _tool = 0.4f, _t, _k, _time = 1, _wait, _turn, _spark; int _at, _step; OmniLight3D? _hot, _flash; float _hotE; GpuParticles3D? _burst; readonly RandomNumberGenerator _r = new() { Seed = 23 }; readonly QuietLook _look = new();

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _f1 = Part("mv_fab_1"); _f2 = Part("mv_fab_2"); _f3 = Part("mv_fab_3"); _f4 = Part("mv_fab_4"); _ring = Part("mv_print_ring"); _bell = Part("mv_print_bell"); _hot = GetNodeOrNull<OmniLight3D>("omni_print"); _hotE = _hot?.LightEnergy ?? 0;
        if (Mark("fab_pose") is { } p) { _sh = p.At.Origin; _l1 = p.F("l1", 0.8f); _l2 = p.F("l2", 0.74f); _tool = p.F("tool", 0.4f); }
        for (int i = 1; Mark($"tap_{i}") is { } m; i++) _taps.Add(m.At.Origin);
        foreach (var f in Parts("mv_fab_finger_")) { _fingers.Add(f); _fingerHome.Add(f.Basis); _flex.Add(0); _flexV.Add(0); }
        if (_taps.Count > 0) { _rest = _taps[0] + new Vector3(0, 0.10f, 0); _tip = _from = _to = _rest; _burst = StarSide.Sparks(this, _taps[0], Vector3.Up, 16, 1.3f, 0.4f); _flash = new OmniLight3D { LightColor = new Color("#ffd2a0"), OmniRange = 1.1f, LightEnergy = 0, LightVolumetricFogEnergy = 0 }; AddChild(_flash); }
        AddChild(_look); AddUse("bench", "Watch it work", () => _look.Open(At("view_bench"), 46, 1.0f)); Pose();
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d;
        if (_taps.Count > 0)
        {
            if (_wait > 0) _wait -= d; else if (Working || _step != 0) { _k += d / _time; if (_k >= 1) Next(); }
            float e = _k <= 0 ? 0 : _k >= 1 ? 1 : _k * _k * _k * (_k * (_k * 6 - 15) + 10); _tip = _from.Lerp(_to, e); if (_step == 2) _tip.Y += 0.035f * Mathf.Sin(e * Mathf.Pi); Pose();
        }
        // fingers answer like something half asleep
        for (int i = 0; i < _fingers.Count; i++) { _flexV[i] += (-_flex[i] * 46f - _flexV[i] * 6.5f) * d; _flex[i] += _flexV[i] * d; float idle = 0.018f * Mathf.Sin(_t * (0.5f + i * 0.13f) + i * 1.7f); _fingers[i].Basis = _fingerHome[i] * new Basis(Vector3.Right, -Mathf.Clamp(_flex[i] + idle, -0.12f, 0.75f)); }
        _spark = Mathf.MoveToward(_spark, 0, d * 5f); if (_flash != null) _flash.LightEnergy = _spark * (0.6f + 0.4f * Mathf.Sin(_t * 90));
        // the printer
        _turn += d * PrintSpeed * 0.21f; if (_ring != null) _ring.Basis = new Basis(Vector3.Up, _turn); if (_bell != null) _bell.Basis = new Basis(Vector3.Up, -_turn * 0.18f);
        float glow = 0.85f + 0.15f * Mathf.Sin(_t * 11f) * Mathf.Sin(_t * 3.7f); if (_hot != null) _hot.LightEnergy = _hotE * glow * PrintSpeed; StarSide.Level(Part("glow_print"), 0.55f + 0.35f * glow * PrintSpeed); StarSide.Level(Part("glow_nozzle"), 1.2f * glow * PrintSpeed);
    }

    // touch, listen, lift, move on
    void Next()
    {
        _k = 0; _from = _to; var tap = _taps[_at % _taps.Count];
        switch (_step)
        {
            case 0: _to = tap; _time = 0.55f; _step = 1; break;
            case 1:
                Touch(tap); _wait = _r.RandfRange(0.25f, 1.1f); _to = tap + new Vector3(0, 0.055f, 0); _time = 0.40f; _step = 2; if (_r.Randf() < 0.35f) _step = 0; break;
            default:
                _at = (_at + 1 + _r.RandiRange(0, _taps.Count - 2)) % _taps.Count; bool rest = _r.Randf() < 0.14f; _to = (rest ? _rest + new Vector3(0, 0.12f, 0) : _taps[_at] + new Vector3(0, 0.055f, 0)); _time = Mathf.Clamp(_from.DistanceTo(_to) * 7f, 0.45f, 1.1f); if (rest) _wait = _r.RandfRange(1.5f, 3.5f); _step = 0; if (Near && IsVisibleInTree() && _f3 != null) Sfx.I.At("crawl_servo", _f3, -15, 0.72f, 7); break;
        }
    }
    void Touch(Vector3 at)
    {
        int f = -1; float bd = 9; for (int i = 0; i < _fingers.Count; i++) { float x = _fingers[i].Position.DistanceTo(at); if (_fingers[i].GetParent() is Node3D pr && pr != Model) x = 9; if (x < bd) { bd = x; f = i; } }
        if (f >= 0) { _flexV[f] += _r.RandfRange(2.4f, 4.6f); if (f + 1 < _fingers.Count) _flexV[f + 1] += _r.RandfRange(0.2f, 1.2f); }
        if (!Near || !IsVisibleInTree()) return; if (_r.Randf() < 0.45f && _burst != null) { _burst.Position = at; _burst.Restart(); _spark = 1.4f; if (_flash != null) _flash.Position = at + new Vector3(0, 0.05f, 0); Sfx.I.At("spark", _burst, -16, _r.RandfRange(0.9f, 1.2f), 7); } else if (_f4 != null) Sfx.I.At("dial_tick", _f4, -14, 0.8f, 6);
    }
    void Pose()
    {
        if (_f1 == null || _f2 == null || _f3 == null || _f4 == null) return; var (y, a, b) = StarSide.Reach(_sh, _tip + new Vector3(0, _tool, 0), _l1, _l2); static Basis T(float g) => new(Vector3.Right, Mathf.DegToRad(g));
        _f1.Basis = new Basis(Vector3.Up, Mathf.DegToRad(y)); _f2.Basis = T(a); _f3.Basis = T(b); _f4.Basis = T(180 - a - b) * new Basis(Vector3.Up, 0.5f * Mathf.Sin(_t * 0.6f));
    }
}

using Godot;

namespace Ascension;

/// <summary>The belt creeps, the drums turn, and every few seconds something goes in and does not come out the same shape.</summary>
[Module("scrap_recovery")]
public partial class ScrapRecovery : ArkModule
{
    public static ScrapRecovery? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    /// <summary>0 stopped, 1 the usual pace.</summary>
    public float Speed { get; set; } = 1f;

    sealed class Piece { public Node3D Node = null!; public Vector3 Home; public Basis Turn; public float S; public bool Biting; }
    readonly List<Piece> _p = new(); Node3D? _belt, _a, _b, _press; Vector3 _beltHome, _pressHome; float _pitch = 0.135f, _z0 = 1.3f, _span = 7.5f, _run, _spin, _load, _t, _next, _say, _cycle, _pressAt, _dent; GpuParticles3D? _sparks, _dust; OmniLight3D? _flash; readonly RandomNumberGenerator _r = new() { Seed = 77 }; Node3D? _cube, _needle; Basis _needleHome; float _bar = 0.3f; bool _thud; readonly QuietLook _look = new();

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _belt = Part("mv_belt"); _a = Part("mv_drum_a"); _b = Part("mv_drum_b"); _press = Part("mv_press"); _cube = Part("mv_press_cube"); _needle = Part("mv_pack_needle"); _needleHome = _needle?.Basis ?? Basis.Identity; _beltHome = _belt?.Position ?? default; _pressHome = _press?.Position ?? default;
        if (Mark("belt") is { } m) { _pitch = m.F("pitch", _pitch); _z0 = m.F("z0", _z0); _span = m.F("z1", _z0 + _span) - _z0; }
        foreach (var n in Parts("mv_scrap_")) _p.Add(new Piece { Node = n, Home = n.Position, Turn = n.Basis, S = n.Position.Z - _z0 });
        if (Mark("fx_bite") is { } f) { _sparks = StarSide.Sparks(this, f.At.Origin, new Vector3(0, 0.5f, -1), 30, 2.6f, 0.6f); _flash = new OmniLight3D { Position = f.At.Origin + new Vector3(0, 0, -0.1f), LightColor = new Color("#ffb060"), OmniRange = 2.4f, LightEnergy = 0, LightVolumetricFogEnergy = 0.5f }; AddChild(_flash); }
        if (Mark("fx_dust") is { } q) { _dust = StarSide.Steam(this, q.At.Origin, new Vector3(0, 0.6f, -1), 0.35f, 18, 2.6f, 0.42f, 0.10f, new Vector3(0.7f, 0.1f, 0.1f), "#b9a58c"); _dust.AmountRatio = 0.2f; }
        AddChild(_look); AddUse("belt", "Watch the belt", () => _look.Open(At("view_belt"), 52, 1.0f));
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d; _load = 0;
        foreach (var p in _p) if (p.Biting) _load = Mathf.Max(_load, Mathf.Sin(Mathf.Clamp((p.S - (_span - 0.62f)) / 0.62f, 0, 1) * Mathf.Pi));
        float v = 0.092f * Speed * (1 - 0.35f * _load * (0.6f + 0.4f * Mathf.Sin(_t * 9))); _run += v * d; _spin += d * Speed * 0.62f * (1 - 0.55f * _load * (0.5f + 0.5f * Mathf.Sin(_t * 7.3f)));
        if (_belt != null) _belt.Position = _beltHome + new Vector3(0, 0, _run % _pitch); if (_a != null) _a.Basis = new Basis(Vector3.Right, -_spin); if (_b != null) _b.Basis = new Basis(Vector3.Right, _spin);   // the bite pulls inwards
        foreach (var p in _p)
        {
            p.S += v * d; if (p.S >= _span) { p.S -= _span; p.Biting = false; }
            float k = Mathf.Clamp((p.S - (_span - 0.62f)) / 0.62f, 0, 1); if (k > 0 && !p.Biting) { p.Biting = true; _next = 0.1f; }
            // taken by the teeth: tips up, shakes, is drawn down and in
            var shake = k > 0 ? new Vector3(Mathf.Sin(_t * 41 + p.Home.X) * 0.006f, Mathf.Sin(_t * 53) * 0.008f, 0) * k : Vector3.Zero; float lift = 0.16f * Mathf.Sin(k * Mathf.Pi) - 0.10f * k * k;
            p.Node.Position = new Vector3(p.Home.X, p.Home.Y + lift, _z0 + p.S) + shake; p.Node.Basis = new Basis(Vector3.Right, -0.75f * k * k) * p.Turn * Basis.FromScale(new Vector3(1, 1, Mathf.Lerp(1, 0.55f, k * k))); p.Node.Visible = p.S > 0.02f && k < 0.985f;
        }
        bool seen = Near && IsVisibleInTree();
        if (_load > 0.05f && (_next -= d) <= 0) { _next = _r.RandfRange(0.10f, 0.55f); if (seen) { if (_sparks != null) { _sparks.Position = (Mark("fx_bite")?.At.Origin ?? default) + new Vector3(_r.RandfRange(-0.7f, 0.7f), 0, 0); _sparks.Restart(); if (_t > _say) { _say = _t + _r.RandfRange(2.2f, 7.5f); Sfx.I.At(_r.Randf() < 0.45f ? "clamp" : "spark", _sparks, _r.RandfRange(-21, -15), _r.RandfRange(0.5f, 0.8f), 11); } } _dent = 2.2f; } }
        _dent = Mathf.MoveToward(_dent, 0, d * 9); if (_flash != null) _flash.LightEnergy = _dent; if (_dust != null) _dust.AmountRatio = 0.15f + 0.85f * _load;
        Squeeze(d, seen);
    }

    // the press: down fast, then slow and hard, a long hold, and back
    void Squeeze(float d, bool seen)
    {
        _cycle = (_cycle + d * Speed) % 13f; float c = _cycle, at = c < 2 ? 0 : c < 4.2f ? 0.86f * StarSide.Ease((c - 2) / 2.2f) : c < 6.4f ? 0.86f + 0.14f * StarSide.Ease((c - 4.2f) / 2.2f) : c < 8.4f ? 1 : 1 - StarSide.Ease((c - 8.4f) / 3f); _pressAt = at; bool on = at > 0.85f;
        if (on != _thud) { _thud = on; if (seen && _press != null) Sfx.I.At(on ? "clamp" : "rcs_puff", _press, on ? -9 : -16, on ? 0.45f : 0.6f, 11); }
        // the pump set's dial climbs as the press leans in, and trembles with the drums
        _bar = Mathf.Lerp(_bar, 0.28f + 0.10f * Mathf.Min(at, 0.86f) + 0.50f * Mathf.Max(0, at - 0.86f) / 0.14f, 1 - Mathf.Exp(-d * 2.6f)); if (_needle != null) _needle.Basis = _needleHome * new Basis(Vector3.Back, Mathf.DegToRad(-250 * (_bar + 0.006f * Mathf.Sin(_t * 31) * (0.4f + _load))));
        if (_press != null) _press.Position = _pressHome - new Vector3(0, 0.285f * at, 0); if (_cube != null) _cube.Scale = new Vector3(1 + 0.012f * Mathf.Max(0, at - 0.86f) / 0.14f, 1 - 0.045f * Mathf.Max(0, at - 0.86f) / 0.14f, 1);
    }
}

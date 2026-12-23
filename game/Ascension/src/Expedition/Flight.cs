using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>How hard the engines are pushed on the way out. Quick costs fuel, gentle costs days.</summary>
public sealed record Burn(string Name, double Days, double Fuel, string Words);

/// <summary>Engines, noise and shake. Everything that makes the ship feel as if it is moving goes through here.</summary>
public partial class Flight : Node
{
    public static Flight? I { get; private set; }
    public static readonly Burn[] Burns = { new("Gentle", 171, 20, "Slow and thrifty. More left for the far side, less time to use it."), new("Steady", 136, 27, "What I'd do. A bit of each."), new("Hard", 104, 37, "Every day counts, and so does every drop.") };
    /// <summary>Wanted engine and jet strength, 0 to 1. The sound, light and shake follow.</summary>
    public float Thrust, Brake; float _th, _br; AudioStreamPlayer? _eng, _brk; bool _burning, _braking; double _engAt = -1, _brkAt = -1; double _t;
    /// <summary>Extra shake from the story, in metres.</summary>
    public float Jolt;
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    public float Now => _th;

    /// <summary>Light the main engines: twelve seconds of build, then the steady roar.</summary>
    public void Ignite() { _burning = true; _engAt = _t + 12.0; Sfx.I.Play("engine_ignite", 0, 1, "Ship"); }
    public void Cut() { _burning = false; _engAt = -1; Thrust = 0; Sfx.I.Play("engine_cut", 0, 1, "Ship"); Drop(ref _eng); }
    public void FireJets() { _braking = true; _brkAt = _t + 3.0; Sfx.I.Play("brake_start", 0, 1, "Ship"); }
    public void StopJets() { _braking = false; _brkAt = -1; Brake = 0; Sfx.I.Play("brake_end", 0, 1, "Ship"); Drop(ref _brk); }
    void Drop(ref AudioStreamPlayer? p) { if (p == null) return; var q = p; p = null; var t = CreateTween(); t.TweenProperty(q, "volume_db", -60f, 0.15); t.TweenCallback(Callable.From(q.QueueFree)); }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += delta;
        if (_burning && _engAt > 0 && _t >= _engAt) { _engAt = -1; _eng = Sfx.I.Bed("engine_loop", 0); }
        if (_braking && _brkAt > 0 && _t >= _brkAt) { _brkAt = -1; _brk = Sfx.I.Bed("brake_loop", 0); }
        _th = Mathf.Lerp(_th, Thrust, 1 - Mathf.Exp(-d * (Thrust > _th ? 1.2f : 6f))); _br = Mathf.Lerp(_br, Brake, 1 - Mathf.Exp(-d * (Brake > _br ? 2f : 5f)));
        if (SpaceView.I is { } v) { v.Thrust = _th; v.Brake = _br; }
        Jolt = Mathf.MoveToward(Jolt, 0, d * 0.012f); if (Noah.I != null) Noah.I.Tremor = _th * _th * 0.0052f + _br * 0.0034f + Jolt;
        if (GlassBridge.I?.Helm is { } h) h.Lever = Mathf.Max(_th, 0);
        Hull(d);
    }

    // the hull finds its size: a tick of metal somewhere near, now and then, and one long groan when the engines first lean on it
    Node3D? _spot; float _tick = 24, _groan; bool _leaning; readonly RandomNumberGenerator _r = new();
    void Hull(float d)
    {
        if (Noah.I is not { } n || Outside.I is { On: true }) return; float load = Mathf.Max(_th, _br); _groan = Mathf.Max(0, _groan - d);
        if (load > 0.45f && !_leaning) { _leaning = true; if (_groan <= 0) { _groan = 40; Sfx.I.Play("hull_groan", -7, _r.RandfRange(0.94f, 1.04f), "Ship"); } } else if (load < 0.15f) _leaning = false;
        _tick -= d * (1 + 5 * load); if (_tick > 0) return; _tick = _r.RandfRange(18, 60); if (_spot == null) { _spot = new Node3D(); AddChild(_spot); }
        float a = _r.RandfRange(0, Mathf.Tau); _spot.GlobalPosition = n.GlobalPosition + new Vector3(Mathf.Cos(a) * _r.RandfRange(4, 9), _r.RandfRange(-1, 5), Mathf.Sin(a) * _r.RandfRange(4, 9)); Sfx.I.At("hull_tick", _spot, -2, _r.RandfRange(0.9f, 1.08f), 26);
    }
}

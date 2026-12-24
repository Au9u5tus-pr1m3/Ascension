using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Three buses and one isolator. Kill the power, move the breaker you want, bring the power back. Out of order, it arcs.</summary>
public partial class SwitchgearJob : JobStation
{
    public override Job Kind => Job.Switchgear; public override string UseName => "switchgear"; public override float Torch => Mathf.Lerp(0.85f, 0.45f, Leaned); protected override string Hands => "Drag a lever up or down. Isolator off first, then one breaker home, then isolator on";
    protected override (string, string, string) Words => ("jb_switch_how", "jb_switch_engines", "jb_switch_engines");
    Switchgear G => (Switchgear)Stop; int _on = -1, _drag = -1, _arcs; float _iso = 1, _isoWant = 1; readonly float[] _c = new float[4], _v = new float[4]; readonly Vector3[] _g = new Vector3[4]; float _still, _kick, _took, _stay, _grasp; int _step, _held; float _wait; bool _ask;
    static readonly string[] Names = { "Isolator", "Engines", "Sensors", "Lab" }, Subs = { "", "stop with more fuel left", "clearer scans, sooner", "samples read in half the time" };

    protected override void Start() { _arcs = 0; _iso = _isoWant = 1; _drag = _held = -1; _still = _took = _stay = 0; _step = 0; _ask = false; for (int i = 1; i <= 3; i++) { _c[i] = G.Closed(i); _v[i] = 0; var f = Frame(i, _c[i]); _g[i] = f.AffineInverse() * G.Grip(i).Origin; } }
    Transform3D Frame(int i, float c) { var h = G.Hinge(i); return new Transform3D(h.Basis * new Basis(Vector3.Right, Mathf.DegToRad(Switchgear.OpenAngle) * (1 - c)), h.Origin); }
    Vector3 At(int i, float c) => Frame(i, c) * _g[i];
    Vector3 Iso => G.Knob;

    protected override void Do(float d)
    {
        if (Auto) Robot(d); var spots = new List<(int, Vector3)> { (0, Iso) }; for (int i = 1; i <= 3; i++) spots.Add((i, At(i, _c[i])));
        if (_drag < 0) { int was = _on; _on = Nearest(spots, 110); if (_on != was && _on >= 0) Sfx.I.Play("ui_move", -20, 1, "Ui"); if (_ask || _iso != _isoWant) { } else if (Clicked && _on == 0) Take(0); else if (Clicked && _on > 0) { _drag = _on; Take(_on); } } else if (!Holding && !Auto) _drag = -1;
        if (Input.IsActionJustPressed(Nm.Of("confirm")) && _on >= 0) { if (_on == 0) { if (!_ask && _iso == _isoWant) Take(0); } else _v[_on] = _c[_on] > 0.5f ? -2.4f : 2.4f; }
        // his hand gets there first, then the thing moves
        _took += d; _grasp = Noah.I.Hand.There && Leaned > 0.8f ? _grasp + d : 0; bool there = _grasp > 0.13f || _took > 0.85f; if (_ask && there) { _ask = false; Toggle(); }      // a hand closes before it pulls
        _iso = Mathf.MoveToward(_iso, _isoWant, d * 2.2f); G.SetIsolator(_iso); _kick = Mathf.Max(0, _kick - d * 3);
        for (int i = 1; i <= 3; i++)
        {
            float was = _c[i]; if (_drag == i && !Auto && !there) _v[i] = 0; else if (_drag == i && !Auto) { float best = _c[i], bd = float.MaxValue; for (int k = -14; k <= 14; k++) { float q = Mathf.Clamp(_c[i] + k * 0.02f, 0, 1); if (OnScreen(At(i, q)) is { } p && p.DistanceTo(Pointer) < bd) { bd = p.DistanceTo(Pointer); best = q; } } _v[i] = Mathf.Lerp(_v[i], Mathf.Clamp((best - _c[i]) * 12, -2.6f, 2.6f), 1 - Mathf.Exp(-d * 9)); } else if (_v[i] != 0 && _drag != i) { _v[i] += (_c[i] > 0.62f ? 3.5f : _c[i] < 0.3f ? -2.5f : 0) * d; }
            _c[i] = Mathf.Clamp(_c[i] + _v[i] * d, 0, 1); if (_c[i] is 0 or 1) { if (Mathf.Abs(_v[i]) > 0.4f) { Sfx.I.At("breaker_throw", G, _c[i] >= 1 ? 0 : -6, _c[i] >= 1 ? 1 : 0.86f); if (Flight.I != null) Flight.I.Jolt = 0.0016f; } _v[i] = 0; }
            bool crossed = (was < 0.93f && _c[i] >= 0.93f) || (was > 0.93f && _c[i] <= 0.93f); if (crossed && _iso > 0.35f) { _arcs++; G.Arc(i, 1); _c[i] = 0.70f; _v[i] = -1.6f; _drag = -1; _kick = 1; if (Flight.I != null) Flight.I.Jolt = 0.004f; Say.I.Queue("jb_switch_arc"); }
            G.SetBreaker(i, _c[i]); G.SetLoad(i, _c[i] > 0.97f ? 0.74f : 0.05f);
        }
        bool work = _drag > 0 || _ask || _iso != _isoWant; _stay = work ? 0.45f : Mathf.Max(0, _stay - d); if (_held >= 0 && _stay > 0 && !Auto)
        {
            var at = _held == 0 ? Iso : At(_held, _c[_held]); var me = (Cam.GlobalPosition - at).Normalized(); bool left = Lefty(at); LeanTo(at, 0.66f, d);
            HandOn(_held == 0 ? Grip(at + me * 0.03f, me + Vector3.Up * 0.25f, left, Vector3.Up * 0.8f) : Grip(at, Vector3.Up + me * 0.6f, left), _held == 0 ? "grip" : "lever", work ? 0.7f : 0.1f, d, left, 24, "palm_rubber", -9);
        }
        else { LeanTo(null, 0.66f, d); HandOff(); }
        int shut = Enumerable.Range(1, 3).Count(i => _c[i] > 0.97f), moving = Enumerable.Range(1, 3).Count(i => _c[i] is > 0.1f and < 0.97f); bool set = _iso > 0.98f && _isoWant > 0.5f && shut == 1 && moving == 0 && _touched; _still = set ? _still + d : 0; if (_still > 0.9f) { int w = Enumerable.Range(1, 3).First(i => _c[i] > 0.97f); Game.I.S.Jobs.Power = (PowerRoute)w; Finish(Math.Max(0.4, 1 - 0.25 * _arcs), new[] { "", "jb_switch_engines", "jb_switch_sensors", "jb_switch_lab" }[w]); }
    }
    protected override TestHands.Next? Coach()
    {
        if (Leaned > 0.05f && !(_drag > 0 && _c[2] < 0.97f)) return null; if (_iso > 0.5f && _c[2] < 0.97f) return _isoWant > 0.5f ? new(TestHands.Act.Click, Go(OnScreen(Iso))) : null; if (_iso > 0.02f && _isoWant < 0.5f) return null;
        if (_c[2] < 0.97f) return new(TestHands.Act.Drag, Go(OnScreen(At(2, _c[2]))), Go(OnScreen(At(2, 1)))); return _isoWant < 0.5f ? new(TestHands.Act.Click, Go(OnScreen(Iso))) : null;
    }
    void Take(int i) { _held = i; _took = 0; _stay = 0.45f; if (i == 0) _ask = true; Sfx.I.Play("servo_hand", -10); }
    bool _touched; void Toggle() { _isoWant = _isoWant > 0.5f ? 0 : 1; if (_isoWant < 0.5f) _touched = true; Sfx.I.At("lever", G, -2, _isoWant > 0.5f ? 1.05f : 0.9f); }
    void Robot(float d) { _wait -= d; if (_wait > 0) return; if (_step == 0) { Toggle(); _step = 1; _wait = 1; } else if (_step == 1) { _v[2] = 2.4f; _step = 2; _wait = 1.6f; } else if (_step == 2) { if (_c[2] < 0.97f) { _step = 1; _wait = 0.6f; return; } Toggle(); _step = 3; } }
    public override void Paint(JobSheet s)
    {
        if (OnScreen(Iso) is { } p0) s.Tag(p0, _iso > 0.5f ? "Isolator: live" : "Isolator: safe", "", _on == 0 || (!_touched && T % 1.2f < 0.6f)); for (int i = 1; i <= 3; i++) if (OnScreen(At(i, _c[i])) is { } p) s.Tag(p, Names[i], Subs[i], _on == i || _drag == i);
        if (_kick > 0) s.DrawRect(new Rect2(Vector2.Zero, s.Size), new Color(0.65f, 0.78f, 1f, 0.35f * _kick * _kick));
    }
}

/// <summary>Three rings, three trim weights. Slide each weight round its ring until the shiver dies.</summary>
public partial class GyroJob : JobStation
{
    public override Job Kind => Job.Gyroscope; public override string UseName => "gyro"; protected override string Hands => "Take hold of an amber weight and slide it round its ring until the shaking stops";
    protected override (string, string, string) Words => ("jb_gyro_how", "jb_gyro_good", "jb_gyro_fair"); protected override float Lift => 150;
    Gyroscope G => (Gyroscope)Stop; readonly float[] _at = new float[3], _true = new float[3], _w = { 1, 1, 1 }; int _on = -1, _drag = -1; float _still; readonly float[,] _trace = new float[3, 160]; int _head; float _tick, _grab; AudioStreamPlayer? _hum; bool _used; float _leave;
    protected override void Start() { _leave = 0; for (int i = 0; i < 3; i++) { _true[i] = Rand(0, Mathf.Tau); _at[i] = _true[i] + Rand(1.5f, 2.7f) * (Rand(0, 1) < 0.5f ? -1 : 1); } _still = 0; _used = false; _hum = Sfx.I.Bed("ui_scan_loop", -50, "Ui"); }
    protected override void Closing() { base.Closing(); G.Held = 0; _hum?.QueueFree(); _hum = null; }
    protected override void Left() { for (int i = 0; i < 3; i++) G.Wobble[i] = _w[i] * 0.6f; }
    Vector3 Bead(int i, float a) { var n = Gyroscope.Axis[i]; var u = (Mathf.Abs(n.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(n).Normalized(); var v = n.Cross(u); return G.Ring(i) is { } r ? r.GlobalTransform * ((u * Mathf.Cos(a) + v * Mathf.Sin(a)) * Gyroscope.Rim[i]) : G.GlobalPosition; }
    protected override void Do(float d)
    {
        G.Held = Mathf.MoveToward(G.Held, 1, d); if (_drag < 0) { _on = Nearest(Enumerable.Range(0, 3).Select(i => (i, Bead(i, _at[i]))), 95); if (Clicked && _on >= 0) { _drag = _on; _used = true; Sfx.I.Play("clamp", -8, 1.3f); } } else if (!Holding) { _drag = -1; Sfx.I.Play("clamp", -12, 1.1f); }
        if (_drag >= 0) { float best = _at[_drag], bd = float.MaxValue, px = GetViewport().GetVisibleRect().Size.Y / 1080f; for (int k = -90; k <= 90; k++) { float off = k / 90f, a = _at[_drag] + Mathf.Sign(off) * off * off * 3.0f; if (OnScreen(Bead(_drag, a)) is { } p) { float cost = p.DistanceTo(Pointer) + Mathf.Abs(a - _at[_drag]) * 45 * px; if (cost < bd) { bd = cost; best = a; } } } float mv = Mathf.Clamp(best - _at[_drag], -d * 2.4f, d * 2.4f); _at[_drag] += mv; _grab += Mathf.Abs(mv); if (_grab > 0.09f) { _grab = 0; Sfx.I.Play("dial_tick", -14, 0.9f + _drag * 0.12f); } }
        if (Auto) { _used = true; for (int i = 0; i < 3; i++) _at[i] = Mathf.LerpAngle(_at[i], _true[i], 1 - Mathf.Exp(-d * 2)); }
        float worst = 0, sum = 0; for (int i = 0; i < 3; i++) { float w = Mathf.Abs(Mathf.Sin((_at[i] - _true[i]) / 2)); w = w < 0.035f ? 0 : w; _w[i] = Mathf.Lerp(_w[i], w, 1 - Mathf.Exp(-d * 6)); G.Wobble[i] = _w[i]; worst = Mathf.Max(worst, _w[i]); sum += _w[i]; }
        if (Flight.I != null) Flight.I.Jolt = 0.0011f * sum; if (_hum != null) { _hum.VolumeDb = Mathf.Lerp(-42, -13, Mathf.Min(1, sum / 1.6f)); _hum.PitchScale = 0.55f + 0.25f * sum; }
        _tick += d; while (_tick > 0.02f) { _tick -= 0.02f; _head = (_head + 1) % 160; for (int i = 0; i < 3; i++) _trace[i, _head] = (Mathf.Sin(T * (31 + i * 9)) * 0.7f + Mathf.Sin(T * (47 + i * 5) + i) * 0.3f) * _w[i]; }
        _still = worst < 0.05f && _drag < 0 ? _still + d : 0;
        // held, never tapped: a tap is what skips Atlas's words elsewhere, and here it used to end the job at its worst
        _leave = _used && Input.IsActionPressed(Nm.Of("confirm")) ? _leave + d / 1.2f : 0; if (_still > 1.0f) Finish(1); else if (_leave >= 1) Finish(Mathf.Clamp(1 - sum / 3 * 1.35f, 0.1f, 0.95f));
    }
    protected override TestHands.Next? Coach()
    {
        int i = _drag >= 0 && _w[_drag] > 0.02f ? _drag : Array.FindIndex(_w, w => w > 0.05f); if (i < 0) return new(TestHands.Act.Move, Test!.At); if (_drag >= 0 && _drag != i) return new(TestHands.Act.Move, Test!.At);
        float go = Mathf.AngleDifference(_at[i], _true[i]); return new(TestHands.Act.Drag, Go(OnScreen(Bead(i, _at[i]))), Go(OnScreen(Bead(i, _at[i] + Mathf.Clamp(go, -0.35f, 0.35f)))));
    }
    public override void Paint(JobSheet s)
    {
        float u = s.U; for (int i = 0; i < 3; i++) { var prev = OnScreen(Bead(i, _at[i] - 0.34f)); for (int k = -16; k <= 17; k++) { var q = OnScreen(Bead(i, _at[i] + k * 0.02f)); if (prev is { } a && q is { } b) s.DrawLine(a, b, Hud.Amber with { A = (_on == i || _drag == i ? 0.75f : 0.35f) * (1 - Mathf.Abs(k) / 18f) }, 4 * u, true); prev = q; } if (OnScreen(Bead(i, _at[i])) is { } p) { s.DrawCircle(p, (_drag == i ? 12 : 9) * u, Hud.Amber); s.Ring(p, _on == i || _drag == i ? 24 : 17, Hud.Amber with { A = 0.8f }, 2); } }
        var names = new[] { "Outer ring", "Middle ring", "Inner ring" }; float w = 230 * u, x0 = s.Size.X / 2 - 1.5f * w - 40 * u, y = s.Size.Y - 150 * u; for (int i = 0; i < 3; i++) { float x = x0 + i * (w + 40 * u); var c = _w[i] < 0.05f ? Hud.Pale : Hud.Amber; Vector2? pv = null; for (int k = 0; k < 160; k += 2) { var q = new Vector2(x + k / 160f * w, y - _trace[i, (_head + 1 + k) % 160] * 34 * u); if (pv is { } a) s.DrawLine(a, q, c with { A = 0.25f + 0.65f * k / 160f }, 1.8f * u, true); pv = q; } s.Left(new Vector2(x, y + 52 * u), names[i], 17, _drag == i ? Hud.Amber : Hud.Dim); s.Left(new Vector2(x + w - 60 * u, y + 52 * u), _w[i] < 0.05f ? "still" : $"{_w[i] * 100:0}%", 17, c, Hud.Mono); }
        if (_used)
        {
            s.Centre(new Vector2(s.Size.X / 2, s.Size.Y - 54 * u), "Hold Space to leave it as it is", 16, _leave > 0 ? Hud.Amber : Hud.Dim);
            if (_leave > 0) { float hw = 110 * u, hy = s.Size.Y - 40 * u; s.DrawLine(new Vector2(s.Size.X / 2 - hw, hy), new Vector2(s.Size.X / 2 + hw, hy), Hud.Dim with { A = 0.4f }, 2 * u); s.DrawLine(new Vector2(s.Size.X / 2 - hw, hy), new Vector2(s.Size.X / 2 - hw + 2 * hw * Mathf.Min(1, _leave), hy), Hud.Amber, 2 * u); }
        }
    }
}

/// <summary>Twelve glass strands and one break. Send a light down each until one doesn't answer, then hold the two ends together.</summary>
public partial class FibreJob : JobStation
{
    public override Job Kind => Job.FibreArch; public override string UseName => "fibre"; public override float Torch => Mathf.Lerp(0.8f, 0.45f, _near); protected override string Hands => _found ? "Drag the loose plug to its socket and hold it still while the glass joins" : "Click a strand to send a light down it. One of them will not answer";
    protected override (string, string, string) Words => ("jb_fibre_how", "jb_fibre_good", "jb_fibre_fair");
    FibreArch G => (FibreArch)Stop; int _dead, _on = -1, _tests; bool _found, _held; float _join, _slow; readonly float[] _pulse = new float[13]; readonly int[] _known = new int[13]; Vector3 _plug, _vel; float _auto;
    float _near; Transform3D _wide;
    protected override void Start() { _near = 0; _wide = ViewAt; _dead = RandInt(3, 11); _found = _held = false; _tests = 0; _join = 0; _slow = 0; _on = -1; for (int i = 1; i <= 12; i++) { _pulse[i] = 0; _known[i] = 0; G.SetLive(i, 0.05f); G.SetMark(i, 0); } }
    protected override void Closing() { base.Closing(); for (int i = 1; i <= 12; i++) { G.SetMark(i, 0); if (i != _dead || Over) G.SetLive(i, 1); } }
    protected override void Left() { G.SetSeat(_dead, 1); G.SetLive(_dead, 1); }
    Vector3 Sock(int i) => G.Socket(i).Origin;
    protected override void Do(float d)
    {
        for (int i = 1; i <= 12; i++) if (_pulse[i] > 0) { _pulse[i] = Mathf.Max(0, _pulse[i] - d / 0.9f); float p = _pulse[i]; G.SetLive(i, i == _dead ? (p > 0.72f ? 0.35f * GD.Randf() : 0.02f) : (_known[i] == 1 && p <= 0 ? 0.32f : 0.25f + 0.75f * p)); } else if (_known[i] == 1) G.SetLive(i, 0.3f);
        if (!_found) { int was = _on; _on = Nearest(Enumerable.Range(1, 12).Select(i => (i, Sock(i))), 70); if (Auto) { _auto -= d; if (_auto <= 0) { _auto = 0.35f; _on = ++_tests; Test(_on); return; } } if (was != _on) { if (was > 0) G.SetMark(was, 0); if (_on > 0) { G.SetMark(_on, 1); Sfx.I.Play("ui_move", -20, 1, "Ui"); } } if (_on > 0) { var at = Sock(_on); bool left = Lefty(at); HandOn(Touch(at, Vector3.Up + (Cam.GlobalPosition - at).Normalized() * 0.5f, left), "point", 0, d, left); } else HandOff(); if ((Clicked || Input.IsActionJustPressed(Nm.Of("confirm"))) && _on > 0) { _tests++; Test(_on); } return; }
        _slow += d; var so = G.Socket(_dead); var n = so.Basis.Z.Normalized(); var goal = so.Origin; _near = Mathf.MoveToward(_near, 1, d / 1.4f); { float k = Ease(_near); var eye = goal + (_wide.Origin - goal).Normalized() * 0.86f + _wide.Basis.X * 0.05f; var look = goal + _wide.Basis.X * 0.035f - _wide.Basis.Y * 0.03f; var near = new Transform3D(Basis.LookingAt((look - eye).Normalized(), Vector3.Up), eye); ViewAt = new Transform3D(new Basis(_wide.Basis.GetRotationQuaternion().Slerp(near.Basis.GetRotationQuaternion(), k)), _wide.Origin.Lerp(near.Origin, k)); } var plane = new Plane(Cam.GlobalBasis.Z, goal + n * 0.012f); if (Auto) { _held = true; _plug = _plug.Lerp(goal, 1 - Mathf.Exp(-d * 3)); }
        else if (Clicked && OnScreen(_plug) is { } sp && sp.DistanceTo(Pointer) < 90 * GetViewport().GetVisibleRect().Size.Y / 1080f) { _held = true; Sfx.I.Play("fibre_pick", -4); } else if (!Holding && _held) { _held = false; }
        if (_held && !Auto && Ray(plane) is { } hit) { var sway = new Vector3(Mathf.Sin(T * 1.9f) + 0.5f * Mathf.Sin(T * 4.3f), Mathf.Cos(T * 1.5f) + 0.4f * Mathf.Sin(T * 3.7f), Mathf.Sin(T * 1.1f)) * 0.0045f; _vel = _vel.Lerp((hit + sway - _plug) * 9, 1 - Mathf.Exp(-d * 10)); _plug += _vel * d; } else if (!_held) { _plug = _plug.Lerp(goal + so.Basis * new Vector3(0.01f, -0.085f, 0.06f), 1 - Mathf.Exp(-d * 3)); }
        var off = _plug - goal; float err = (off - Cam.GlobalBasis.Z * off.Dot(Cam.GlobalBasis.Z)).Length(); _err = err; _join = Mathf.Clamp(_join + (_held && err < 0.016f ? d / 1.7f : -d * 0.8f), 0, 1); G.HoldPlug(_dead, _plug); G.SetLive(_dead, _join * 0.6f * (0.6f + 0.4f * GD.Randf())); G.SetMark(_dead, 0.5f + 0.5f * _join); {       // the hand lies across the picture, back up and towards him, so that he sees finger and thumb on the plug and not a fist from behind
            bool left = Lefty(_plug); var b = Cam.GlobalBasis; float s = left ? 1 : -1; HandOn(Pinch(_plug, b.Y * 0.75f + b.Z * 0.65f - b.X * s * 0.25f, left, b.X * s * 0.70f - b.Z * 0.40f), _held ? "pinch" : "open", _held ? 0.6f : 0, d, left, 30); }
        if (_join >= 1) { G.Join(_dead); for (int i = 1; i <= 12; i++) G.SetLive(i, 1); Finish(Mathf.Clamp(1.25f - _slow / 26f, 0.35f, 1)); }
    }
    float _err;
    protected override TestHands.Next? Coach()
    {
        if (!_found) { for (int i = 1; i <= 12; i++) if (_known[i] == 0) return new(TestHands.Act.Click, Go(OnScreen(Sock(i)))); return null; } return new(TestHands.Act.Drag, Go(OnScreen(_plug)), Go(OnScreen(Sock(_dead))));
    }
    void Test(int i)
    {
        if (i is < 1 or > 12) return; _pulse[i] = 1; if (i != _dead) { _known[i] = 1; Sfx.I.Play("sample_light", -10, 0.8f + i * 0.05f); return; }
        _known[i] = -1; _found = true; Sfx.I.Play("spark", -6); G.SetMark(i, 0); G.Kill(i); _plug = Sock(i) + G.Socket(i).Basis * new Vector3(0.01f, -0.085f, 0.06f); _vel = Vector3.Zero; for (int k = 1; k <= 12; k++) if (k != i) G.SetMark(k, 0);
    }
    public override void Paint(JobSheet s)
    {
        if (!_found) { for (int i = 1; i <= 12; i++) if (OnScreen(Sock(i)) is { } p) { bool on = i == _on; s.Ring(p, on ? 22 : 13, (_known[i] == 1 ? Hud.Pale with { A = 0.35f } : Hud.Amber with { A = on ? 1 : 0.5f }), on ? 2.4f : 1.4f); if (_pulse[i] > 0) s.Ring(p, 13 + 40 * (1 - _pulse[i]), Hud.Pale with { A = _pulse[i] * 0.6f }, 1.5f); } return; }
        if (OnScreen(Sock(_dead)) is { } q) { s.Ring(q, 30, Hud.Pale with { A = 0.35f }, 1.6f); if (_join > 0) s.Ring(q, 30, Hud.Amber, 4, 0, _join); } if (OnScreen(_plug) is { } r) s.Ring(r, _held ? 14 : 20, Hud.Amber, 2.4f);
    }
}

using Godot;

namespace Ascension;

/// <summary>
/// The lift up to the crown. He steps on, a rail comes up round him, it takes his weight gently, carries him up past its own winding gear and
/// through the iris in the crown's floor, sits down on its locks, and the rail sinks away. The model is art/parts_lift.py: the numbers here are the same.
/// Everything is worked out in the physics step and drawn in between, he and the pad together, so nothing jerks.
/// </summary>
public partial class Approach
{
    public const float Rise = 5.2f; const float RailHigh = 0.96f, LidLow = -0.47f, Share = 0.80f, IrisShut = 46, Seconds = 5.7f;
    Node3D? _pad, _lid, _weight, _wheel, _pinion; readonly Node3D?[] _stage = new Node3D?[3]; Vector3 _pad0, _lid0, _weight0; readonly List<(MeshInstance3D Ring, float Y)> _rings = new(); OmniLight3D? _lamp;
    float _y, _dip, _rail, _lidUp, _lit; int _way; bool _busy, _railWant, _fresh; double _since = 9;
    /// <summary>1 shut, 0 open: the iris in the crown's floor, and the gate in its rail.</summary>
    public float Iris { get; private set; } = 1; public float Gate { get; private set; } = 1;
    /// <summary>How high the pad stands, and whether somebody is on his way.</summary>
    public float Height => _y; public bool Riding => _busy;
    /// <summary>The lift stands below and the iris over the shaft is shut: from here nothing of the crown can be seen.</summary>
    public bool Closed => !_busy && _y < 0.01f && Iris >= 1;
    Vector3 Middle => GlobalTransform * _pad0;

    void BuildLift()
    {
        _pad = Part("mv_lift"); _lid = Part("mv_lift_lid"); _weight = Part("mv_lift_weight"); _wheel = Part("mv_lift_wheel"); _pinion = Part("mv_lift_pinion"); for (int i = 0; i < 3; i++) _stage[i] = Part($"mv_lift_s{i + 1}");
        _pad0 = _pad?.Position ?? new Vector3(-1.75f, 0, 3); _lid0 = _lid?.Position ?? _pad0; _weight0 = _weight?.Position ?? default; foreach (var r in Parts("glow_shaft_")) if (r is MeshInstance3D m) _rings.Add((m, m.Position.Y));
        if (_pad != null) { _lamp = new OmniLight3D { Position = new Vector3(0.12f, 0.9f, 0), OmniRange = 1.9f, LightEnergy = 0, LightColor = new Color("#ffc890"), OmniAttenuation = 1.3f, LightVolumetricFogEnergy = 0, Visible = false }; _pad.AddChild(_lamp); }
        // the unseen wall round the pad was made to be met from outside; it has to hold him from inside too, or he steps off the back of the pad into the works.
        // And of the wall along the path a strip as high as a kerb was left across the way in: he would catch his foot on it
        foreach (var w in FindChildren("*", nameof(CollisionShape3D), true, false)) if (w is CollisionShape3D { Shape: ConcavePolygonShape3D c })
            { c.Data = c.Data.Chunk(3).Where(t => !t.All(v => Mathf.Abs(v.X + 0.85f) < 0.03f && v.Y < 0.05f && Mathf.Abs(v.Z - 3) < 0.9f)).SelectMany(t => t).ToArray(); c.BackfaceCollision = true; }
        if (AddUse("lift", "Go up to the crown", () => Ride(true), 1.6f) is { } u) u.When = () => Offer(u, true); Pose();
    }
    /// <summary>Is there something to offer here, and what is it called? Not in the moment he has just arrived.</summary>
    public bool Offer(UsePoint u, bool up)
    {
        u.Label = Mathf.Abs(_y - (up ? 0 : Rise)) > 0.02f ? "Call the lift" : up ? "Go up to the crown" : "Go down"; if (_busy) return false;
        if (_fresh && (_since > 5 || Noah.I is { } n && new Vector2(n.GlobalPosition.X - Middle.X, n.GlobalPosition.Z - Middle.Z).Length() > 1.0f)) _fresh = false; return !_fresh;
    }

    /// <summary>Carry Noah between the approach and the crown. Fetches the lift first when it is at the other end.</summary>
    public async void Ride(bool up) => await RideTo(up);
    public async Task RideTo(bool up)
    {
        if (_busy || Noah.I is not { } n) return; _busy = true; float from = up ? 0 : Rise, to = up ? Rise : 0;
        if (Mathf.Abs(_y - from) > 0.01f)
        {
            _railWant = false; var far = Sfx.I.At(up ? "lift_down" : "lift_up", _pad ?? this, -7, 1.18f, 14); await Slide(from, null, 4.8f); Sfx.I.At("lift_seat", _pad ?? this, -6); if (!IsInstanceValid(n) || Flat(n.GlobalPosition - Middle) > 2.6f) { _busy = false; return; }        // he has walked away
        }
        n.CanUse = false; var mid = Middle with { Y = GlobalPosition.Y + from }; await Walk(n, mid); n.CanMove = false; n.SetPhysicsProcess(false);
        // the rail comes up round him while he finds his place
        _railWant = true; Sfx.I.At("lift_rail", _pad ?? this, -4); var p0 = n.GlobalPosition; float yaw = n.Look.X; if (NoahBody.Real) n.Body.Take("stand", Under(n, yaw), 0.5f);
        for (float t = 0; t < 0.95f;) { t += await Tick(); float k = Ease(Mathf.Min(t / 0.6f, 1)); n.GlobalPosition = p0.Lerp(mid, k); if (NoahBody.Real) n.Body.Carry(Under(n, yaw)); }
        _hold = new Basis(Vector3.Up, yaw - 0.85f) * Vector3.Forward; _holds = NoahBody.Real; _held = false;
        Sfx.I.At(up ? "lift_up" : "lift_down", _pad ?? this, 0, 1, 14); await Slide(to, n, Seconds, yaw); Sfx.I.At("lift_seat", _pad ?? this); if (_held) n.Body.HandTo(false, null, "rest", 0.4f); _holds = _held = false; _railWant = false; Sfx.I.At("lift_rail_down", _pad ?? this, -5);
        // down onto its locks: a few millimetres, felt more than seen
        for (float t = 0; t < 0.6f;) { t += await Tick(); float k = Mathf.Min(t / 0.6f, 1); _dip = -0.007f * Mathf.Sin(Mathf.Pi * k) * (1 - k); _sole = Foot * Ease(k); Hold(n, to, yaw); } _dip = 0; Hold(n, to, yaw); _sole = 0;
        if (NoahBody.Real) n.Body.Free(0.4f); n.Place(n.GlobalPosition, Mathf.RadToDeg(n.Look.X), Mathf.RadToDeg(n.Look.Y)); n.SetPhysicsProcess(true); n.CanMove = n.CanUse = true; _fresh = true; _since = 0; while (_rail > 0.02f) await Tick(); _busy = false;
    }
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static float Ease(float t) => t * t * (3 - 2 * t);
    Transform3D Under(Noah n, float yaw) => new(new Basis(Vector3.Up, yaw), n.GlobalPosition);
    void Hold(Noah n, float y, float yaw)
    {
        n.GlobalPosition = Middle with { Y = GlobalPosition.Y + y + _dip - _sole }; if (!NoahBody.Real) return; n.Body.Carry(Under(n, yaw));
        // a hand round the rail, as one does: the palm on the leather (the ring is 0.576 out), so the wrist a palm's length nearer and a palm's thickness higher
        if (_holds && _rail > 0.98f) { n.Body.HandTo(false, new Transform3D(Basis.LookingAt(_hold, Vector3.Up), n.GlobalPosition + _hold * 0.488f + new Vector3(0, RailHigh + 0.043f, 0)), "grip", _held ? 0.05f : 0.6f); _held = true; }
    }
    Vector3 _hold; bool _holds, _held; float _sole; const float Foot = 0.0092f;        // his body stands this much into every floor; so there is no drop when he is let go
    async Task<float> Tick() { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); return (float)GetPhysicsProcessDeltaTime() * (float)Say.Pace; }

    /// <summary>On his own feet to a point, slower as he comes near. He can look where he likes meanwhile.</summary>
    async Task Walk(Noah n, Vector3 to)
    {
        n.CanMove = true; float t = 0; while (t < 3 && IsInstanceValid(n)) { t += await Tick(); var v = to - n.GlobalPosition; v.Y = 0; float far = v.Length(); if (far < 0.05f) break; var w = new Basis(Vector3.Up, -n.Look.X) * (v / far * Mathf.Clamp(far / 0.7f, 0.16f, 0.74f)); n.Drive = new Vector2(w.X, w.Z); } if (IsInstanceValid(n)) n.Drive = null;
    }
    /// <summary>The way of the pad: it leans into it, runs evenly, and takes longer to stop than to start.</summary>
    static float Along(float x) { const float a = 0.28f, b = 0.36f, v = 1 / (1 - a / 2 - b / 2); if (x < a) { float q = x / a; return v * a * (q * q * q - q * q * q * q / 2); } if (x > 1 - b) { float q = (1 - x) / b; return 1 - v * b * (q * q * q - q * q * q * q / 2); } return v * (a / 2 + x - a); }
    async Task Slide(float to, Noah? n, float seconds, float yaw = 0) { float from = _y, t = 0; _way = Math.Sign(to - from); while (t < seconds) { t = Mathf.Min(seconds, t + await Tick()); _y = Mathf.Lerp(from, to, Along(t / seconds)); if (n != null) Hold(n, _y, yaw); } _y = to; _way = 0; }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)(delta * Say.Pace); _since += delta; _rail = Mathf.MoveToward(_rail, _railWant ? 1 : 0, d / 0.9f);
        // the floor closes behind the pad and is out of its way in time; the iris opens before his head is there and shuts when it is past
        bool lid = _way > 0 ? _y > 0.62f : _way < 0 ? _y > 2.35f : _y > 0.3f, open = _way > 0 ? _y > 1.15f : _way < 0 ? _y > Rise - 2.35f : _y > Rise - 0.3f, way = _way >= 0 && _y > Rise - 0.6f && (_way > 0 || !_railWant); float was = Iris;
        _lidUp = Mathf.MoveToward(_lidUp, lid ? 1 : 0, d / 1.0f); Iris = Mathf.MoveToward(Iris, open ? 0 : 1, d / 1.35f); Gate = Mathf.MoveToward(Gate, way ? 0 : 1, d / 1.0f); if (Crown.I is { } c && IsInstanceValid(c)) { if (was is 0 or 1 && Iris != was) Sfx.I.At("lift_iris", c.Part("mv_gate") ?? c, was == 1 ? -4 : -7, was == 1 ? 1 : 0.96f, 9); c.Lift(Iris * IrisShut, 1 - Gate); } Pose();
    }
    void Pose()
    {
        float y = _y + _dip; if (_pad != null) _pad.Position = _pad0 + new Vector3(0, y, 0); for (int i = 0; i < 3; i++) if (_stage[i] is { } s) s.Position = new Vector3(0, Ease(_rail) * RailHigh * (i + 1) / 3, 0); if (_lid != null) _lid.Position = _lid0 + new Vector3(0, Mathf.Lerp(LidLow, 0, Ease(_lidUp)), 0); if (_weight != null) _weight.Position = _weight0 - new Vector3(0, y * Share, 0);
        if (_wheel != null) _wheel.Rotation = new Vector3(y / 0.43f, 0, 0); if (_pinion != null) _pinion.Rotation = new Vector3(-y / 0.1218f + 0.09f, 0, 0);
    }
    public override void _Process(double delta)
    {
        // light runs up the wall with his eyes; without him the shaft only glimmers
        float d = (float)delta, on = _busy && _rail > 0.05f ? 1 : 0; _lit = Mathf.MoveToward(_lit, on, d * 1.6f); if (_lamp != null) { _lamp.Visible = _lit > 0.01f && Near; _lamp.LightEnergy = 0.55f * _lit; } float eye = _y + 1.7f;
        foreach (var (m, y) in _rings) { float q = (y - eye) / 0.62f; m.SetInstanceShaderParameter(Nm.Of("level"), 0.32f + _lit * (0.25f + 2.1f * Mathf.Exp(-q * q))); }
    }
}

public partial class Crown
{
    readonly Node3D?[] _blade = new Node3D?[10]; Node3D? _rail; readonly List<CollisionShape3D> _bar = new();
    void BuildGate()
    {
        // the same up here: the unseen wall behind the glass has to hold him from inside, or he walks out of the ship
        foreach (var w in FindChildren("*", nameof(CollisionShape3D), true, false)) if (w is CollisionShape3D { Shape: ConcavePolygonShape3D c }) c.BackfaceCollision = true;
        for (int i = 0; i < 10; i++) _blade[i] = Part($"mv_iris_{i}"); _rail = Part("mv_gate"); if (_rail == null) return; var b = new StaticBody3D { Name = "gate_bar", Position = _rail.Position }; AddChild(b);
        foreach (float a in new[] { 52f, 90f, 128f }) { float r = Mathf.DegToRad(a); var s = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.62f, 1.15f, 0.06f) }, Position = new Vector3(Mathf.Sin(r) * 0.86f, 0.575f, Mathf.Cos(r) * 0.86f), Rotation = new Vector3(0, r, 0) }; b.AddChild(s); _bar.Add(s); }
        Lift(46, 0);
    }
    /// <summary>shut: how far the blades of the iris are turned in, in degrees. open: how far the gate in the rail stands open, 0 to 1. The lift works both.</summary>
    public void Lift(float shut, float open)
    {
        foreach (var b in _blade) if (b != null) b.Rotation = new Vector3(0, Mathf.DegToRad(shut), 0); if (_rail == null) return; float k = open * open * (3 - 2 * open); _rail.Rotation = new Vector3(0, Mathf.DegToRad(105 * k), 0); bool off = open > 0.5f; foreach (var s in _bar) if (s.Disabled != off) s.SetDeferred(CollisionShape3D.PropertyName.Disabled, off);
    }
}

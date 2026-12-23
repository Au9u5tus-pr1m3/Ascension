using Godot;

namespace Ascension;

/// <summary>The glass bow. Holds the chair and hushes the ship's noise.</summary>
[Module("glass_bridge")]
public partial class GlassBridge : ArkModule
{
    public static GlassBridge? I { get; private set; }
    public Helm Helm { get; private set; } = null!;
    public UsePoint? Seat { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    protected override void Built()
    {
        Helm = new Helm(this); AddChild(Helm); AddChild(new BowMirror(this));
        foreach (var n in new[] { "zone_rail", "zone_posts", "mv_keel" }) if (Part(n) is MeshInstance3D thin) thin.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;     // too fine for their shadows to be missed
        Seat = AddUse("chair", "Take the chair", Helm.Sit, 2.4f); if (Seat != null) Seat.When = () => !Helm.Active;
    }
    public override void SetNear(bool near, bool visible) { base.SetNear(near, visible); }
}

/// <summary>The short way to the bridge, with the lift up to the crown and the doors to the glass.</summary>
[Module("approach")]
public partial class Approach : ArkModule
{
    public static Approach? I { get; private set; }
    const float Rise = 5.2f; Node3D? _pad, _doorL, _doorR; float _at, _open; bool _busy; Vector3 _pad0, _l0, _r0; bool _was;
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    protected override void Built()
    {
        _pad = Part("mv_lift"); _doorL = Part("mv_door_l"); _doorR = Part("mv_door_r"); _pad0 = _pad?.Position ?? Vector3.Zero; _l0 = _doorL?.Position ?? Vector3.Zero; _r0 = _doorR?.Position ?? Vector3.Zero;
        var u = AddUse("lift", "Go up to the crown", () => Ride(true), 1.5f); if (u != null) u.When = () => !_busy;
    }
    /// <summary>Carry Noah between the approach and the crown.</summary>
    public async void Ride(bool up)
    {
        if (_busy) return; _busy = true; var n = Noah.I; n.CanMove = false; n.CanUse = false; float want = up ? 0 : 1;
        if (Mathf.Abs(_at - want) > 0.01f) { Sfx.I.At("lift_start", _pad ?? this); await Slide(_at, want, 1.4f, false); Sfx.I.At("lift_stop", _pad ?? this); }
        var c = GlobalTransform * (_pad0 with { Y = up ? 0 : Rise }); var from = n.GlobalPosition; float yaw0 = n.Look.X;
        float t = 0; while (t < 1) { t = Mathf.Min(1, t + await Tick() / 0.95f); float k = t * t * (3 - 2 * t); n.GlobalPosition = new Vector3(Mathf.Lerp(from.X, c.X, k), c.Y, Mathf.Lerp(from.Z, c.Z, k)); }
        Sfx.I.At("lift_start", n); var hum = Sfx.I.Swell("lift_loop", -2); await Slide(want, 1 - want, 5.2f, true); Sfx.I.Fade(hum, 0.35f); Sfx.I.At("lift_stop", n);
        var off = up ? Crown.I?.At("use_lift").Origin ?? c + new Vector3(0.95f, 0, 0) : GlobalTransform * new Vector3(-0.35f, 0, 3.0f); from = n.GlobalPosition; off.Y = from.Y;
        t = 0; while (t < 1) { t = Mathf.Min(1, t + await Tick() / 0.9f); float k = t * t * (3 - 2 * t); n.GlobalPosition = from.Lerp(off, k); }
        n.CanMove = true; n.CanUse = true; _busy = false;
    }
    async Task<float> Tick() { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); return (float)GetPhysicsProcessDeltaTime() * (float)Say.Pace; }
    async Task Slide(float a, float b, float seconds, bool carry)
    {
        float t = 0; while (t < 1) { t = Mathf.Min(1, t + await Tick() / seconds); float k = t * t * t * (t * (t * 6 - 15) + 10); _at = Mathf.Lerp(a, b, k); if (_pad != null) _pad.Position = _pad0 + new Vector3(0, _at * Rise, 0); if (carry) { var p = Noah.I.GlobalPosition; Noah.I.GlobalPosition = new Vector3(p.X, GlobalPosition.Y + _at * Rise, p.Z); } }
    }
    public override void _Process(double delta)
    {
        if (Noah.I == null || _doorL == null || _doorR == null) return;
        var p = GlobalTransform.AffineInverse() * Noah.I.GlobalPosition; bool want = Mathf.Abs(p.X) < 1.6f && p.Z > -3.4f && p.Z < 2.9f && Mathf.Abs(p.Y) < 2;
        if (want != _was) { _was = want; Sfx.I.At(want ? "door_open" : "door_close", _doorL, -3); }
        _open = Mathf.MoveToward(_open, want ? 1 : 0, (float)delta * 1.5f); float k = _open * _open * (3 - 2 * _open);
        _doorL.Position = _l0 + new Vector3(-0.82f * k, 0, 0); _doorR.Position = _r0 + new Vector3(0.82f * k, 0, 0);
    }
}

/// <summary>The observatory above the approach, and the ear Noah turns to the gates.</summary>
[Module("crown")]
public partial class Crown : ArkModule
{
    public static Crown? I { get; private set; }
    public Node3D? Yoke, Ear; public UsePoint? Use; public ListenStation Station { get; private set; } = null!;
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    protected override void Built()
    {
        Yoke = Part("mv_yoke"); Ear = Part("mv_ear"); Station = new ListenStation(this); AddChild(Station);
        AddUse("lift", "Go down", () => Approach.I?.Ride(false), 1.4f);
        Use = AddUse("ear", "Listen", Station.Begin, 1.6f); if (Use != null) Use.When = () => !Station.Active && Station.Allowed;
    }
}

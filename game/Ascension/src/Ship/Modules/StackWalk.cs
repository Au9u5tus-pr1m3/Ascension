using Godot;

namespace Ascension;

/// <summary>
/// The walk through a forward hollow: steps down between lit racks, a round landing with a bench, steps up, and a long bridge between the towers.
/// His capsule climbs a ramp; the real steps are there for his feet only (<see cref="NoahBody.Footing"/>).
/// </summary>
[Module("stack_walk")]
public partial class StackWalk : ArkModule
{
    Bench? _bench; public Bench Seat => _bench!;
    protected override void Built()
    {
        Stacks.Air(Model); StackLook.Solid(this, "footing", true, NoahBody.Footing); StackLook.Far(Model, false);
        // crawler points on the towers beside the walk differ from side to side: keep our own
        string other = Name == "stacks_s" ? "way_tower_p" : "way_tower_s"; foreach (var k in Markers.Keys.Where(k => k.StartsWith(other)).ToList()) Markers.Remove(k);
        // to port the door is at the head of the steps and the gap in the rail at the far end; to starboard it is the other way about
        bool port = Name != "stacks_s"; foreach (var (part, on) in new[] { ("mv_head_hull", port), ("mv_end_core", port), ("mv_head_core", !port), ("mv_end_hull", !port) }) if (Part(part) is { } n) n.Visible = on;
        if (GetNodeOrNull<SpotLight3D>(port ? "spot_d" : "spot_c") is { } spare) { spare.LightEnergy = 0; spare.SpotRange = 0.01f; spare.ShadowEnabled = false; }
        AddChild(_bench = new Bench(this, "bench")); if (AddUse("bench", "Sit", _bench.Sit, 1.7f) is { } u) u.When = () => !_bench.Active;
    }
    public override void SetNear(bool near, bool visible) { base.SetNear(near, visible); StackLook.Far(Model, !near); }
}

/// <summary>A seat with a view. E sits down, the mouse looks round, E stands up again. Needs the markers view_, sit_ and use_ of the same name.</summary>
public partial class Bench : Station
{
    readonly ArkModule _m; readonly string _n; Transform3D _seat; Vector2 _look, _want; public float Yaw = 80, Down = 58, Up = 40, Fov = 64;
    public Bench(ArkModule m, string name) { _m = m; _n = name; Name = "seat_" + name; }
    public void Sit() { if (Active || Noah.I is not { HasControl: true }) return; _seat = _m.At("view_" + _n); _look = _want = Vector2.Zero; NoahBody.I?.Take("sit", _m.At("sit_" + _n), 1.1f); Sfx.I.Play("cloth", -14); Open(_seat, Fov, 1.3f); }
    protected override void Opened() => Input.MouseMode = Input.MouseModeEnum.Captured;
    protected override void Closing() { NoahBody.I?.Free(0.9f); Sfx.I.Play("cloth", -16, 1.1f); }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!Active || Leaving || e is not InputEventMouseMotion m) return; float k = 0.0019f * Settings.Look; Turn(-m.Relative.X * k, -m.Relative.Y * k * (Settings.InvertY ? -1 : 1));
    }
    void Turn(float x, float y) => _want = new Vector2(Mathf.Clamp(_want.X + x, -Mathf.DegToRad(Yaw), Mathf.DegToRad(Yaw)), Mathf.Clamp(_want.Y + y, -Mathf.DegToRad(Down), Mathf.DegToRad(Up)));
    protected override void Work(float d)
    {
        var s = Input.GetVector(Nm.Of("look_left"), Nm.Of("look_right"), Nm.Of("look_up"), Nm.Of("look_down")); if (s.LengthSquared() > 0.001f) Turn(-s.X * d * 1.8f, -s.Y * d * 1.3f); _look = _look.Lerp(_want, 1 - Mathf.Exp(-d * 9));
        // he leans a little the way he looks, further when he looks down over the edge
        float down = Mathf.Max(0, -_look.Y); var b = _seat.Basis; ViewAt = new Transform3D(b * Basis.FromEuler(new Vector3(_look.Y, _look.X, 0)), _seat.Origin - b.X * _look.X * 0.10f - b.Z * down * 0.20f - b.Y * down * 0.04f); if (Input.IsActionJustPressed(Nm.Of("use"))) Close();
    }
}

using Godot;

namespace Ascension;

/// <summary>
/// Rides the lift, measures how smooth it is, and photographs it from his eyes and from outside.
///   -- --gpu --scene scenes/test_lift.tscn --only approach,crown,glass_bridge,J1        captures/lift_*.jpg and lift.log
/// </summary>
public partial class LiftTest : Node3D
{
    public override void _Ready() { ProcessPriority = 100; AddChild(Keep.Load<PackedScene>("res://scenes/ark.tscn").Instantiate()); _ = Go(); }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    bool _measure; readonly List<(double T, float Eye, float Pad, float X, float Z)> _m = new(); double _t;
    public override void _Process(double delta) { _t += delta; if (!_measure || Approach.I?.Part("mv_lift") is not { } pad) return; var e = Noah.I.Eye.GlobalPosition; _m.Add((_t, e.Y, pad.GetGlobalTransformInterpolated().Origin.Y, e.X, e.Z)); }
    async Task Ride(bool up, string name)
    {
        var a = Approach.I!; _m.Clear(); _measure = true; double t0 = _t; var ride = a.RideTo(up); while (!ride.IsCompleted) await Frame(); _measure = false;
        // the jolt is the change of speed from one frame to the next, sideways and up; the gap is how far his eyes stray from their height over the pad
        float jolt = 0, gap = 0, top = 0; double at = 0; for (int i = 2; i < _m.Count; i++) { float d1 = (float)(_m[i].T - _m[i - 1].T), d0 = (float)(_m[i - 1].T - _m[i - 2].T); if (d1 < 1e-4 || d0 < 1e-4) continue; float v1 = (_m[i].Eye - _m[i - 1].Eye) / d1, v0 = (_m[i - 1].Eye - _m[i - 2].Eye) / d0; top = Mathf.Max(top, Mathf.Abs(v1)); if (Mathf.Abs(v1 - v0) > jolt) { jolt = Mathf.Abs(v1 - v0); at = _m[i].T - t0; } }
        var on = _m.Where(q => q.Pad > 0.05f + a.GlobalPosition.Y && q.Pad < Approach.Rise - 0.05f + a.GlobalPosition.Y).Select(q => q.Eye - q.Pad).ToList(); if (on.Count > 0) gap = on.Max() - on.Min();
        Shot.I.Log($"{name}: {_t - t0:0.0} s, {_m.Count} frames, fastest {top:0.00} m/s, worst jolt {jolt:0.000} m/s from one frame to the next at {at:0.0} s, his eyes keep their height over the pad within {gap * 1000:0.0} mm, Noah is in {Ark.I!.Here} at {Noah.I.GlobalPosition}, free {Noah.I.HasControl}, iris {a.Iris:0.00} gate {a.Gate:0.00}");
    }
    async Task Look(double t, float yaw, float pitch, string name) { while (_t - _go < t - 0.25) await Frame(); Noah.I.Look = new Vector2(Mathf.DegToRad(yaw), Mathf.DegToRad(pitch)); while (_t - _go < t) await Frame(); Shot.I.Grab($"res://captures/lift_{name}.jpg"); }
    async Task From(double t, Camera3D cam, Vector3 at, Vector3 to, float fov, string name) { while (_t - _go < t - 0.12) await Frame(); cam.LookAtFromPosition(at, to, Vector3.Up); cam.Fov = fov; cam.ResetPhysicsInterpolation(); cam.MakeCurrent(); while (_t - _go < t) await Frame(); Shot.I.Grab($"res://captures/lift_{name}.jpg"); }
    double _go;

    /// <summary>
    /// He rides up and then wanders about the crown at random, as somebody does who tries everything: he must never fall, come out through a wall or hang fast.
    ///   --headless --fixed-fps 60 -- --scene scenes/test_lift.tscn --roam 120        (--old 1: with walls that hold from outside only, as they were)
    /// </summary>
    async Task Roam(double secs)
    {
        await Wait(3); var n = Noah.I; n.CanMove = n.CanUse = true; n.Place(Approach.I!.GlobalPosition + new Vector3(-0.30f, 0.02f, 3.0f), 90); await Wait(1.5); await Approach.I.RideTo(true); await Wait(1.5); var c = Crown.I!; var inv = c.GlobalTransform.AffineInverse(); var home = n.GlobalPosition; var rng = new Random(7);
        if (Shot.I.Arg("old", "0") == "1") foreach (var w in c.FindChildren("*", nameof(CollisionShape3D), true, false)) if (w is CollisionShape3D { Shape: ConcavePolygonShape3D q }) q.BackfaceCollision = false;
        double leg = 0, held = 0, t = 0; int legs = 0, fell = 0, left = 0, hung = 0; float far = 0, low = 0; var spot = home; var cells = new HashSet<(int, int)>(); void Back() { n.Place(home, rng.Next(360)); spot = home; held = 0; }
        while (t < secs)
        {
            await Frame(); double d = GetProcessDeltaTime(); t += d; if ((leg -= d) <= 0) { legs++; leg = 0.3 + rng.NextDouble() * 2.2; n.Look = new Vector2((float)(rng.NextDouble() * Math.Tau), -0.1f); n.Drive = new Vector2((float)(rng.NextDouble() - 0.5) * 1.4f, -1); n.DriveHurry = rng.NextDouble() < 0.6; }
            var l = inv * n.GlobalPosition; float r = new Vector2(l.X, l.Z).Length(); far = Mathf.Max(far, r); low = Mathf.Min(low, l.Y); cells.Add((Mathf.FloorToInt(l.X * 2), Mathf.FloorToInt(l.Z * 2)));
            if (l.Y < -0.25f) { if (fell++ < 4) Shot.I.Log($"PROBLEM: crown: fell at {l:0.00}"); Back(); } else if (r > 2.9f) { if (left++ < 4) Shot.I.Log($"PROBLEM: crown: came out through the wall at {l:0.00}"); Back(); }
            else if (n.GlobalPosition.DistanceTo(spot) > 0.12f) { spot = n.GlobalPosition; held = 0; } else if ((held += d) > 8) { if (hung++ < 4) Shot.I.Log($"PROBLEM: crown: cannot get away from {l:0.00}"); Back(); }
        }
        n.Drive = null; n.DriveHurry = false; var say = $"roamed crown: {t:0} s, {legs} legs, over {cells.Count * 0.25f:0} square metres; fell {fell}, out through the wall {left}, hung {hung}; farthest {far:0.00} m from the middle, lowest {low:0.00} m"; Shot.I.Log(say); GD.Print(say); GetTree().Quit();
    }

    async Task Go()
    {
        if (double.TryParse(Shot.I.Arg("roam", ""), System.Globalization.CultureInfo.InvariantCulture, out double roam)) { await Roam(roam); return; }
        await Wait(5); Hud.I.Visible = false; var n = Noah.I; var o = Approach.I!.GlobalPosition; void At(Vector3 p, float yaw, float pitch = 0) { n.CanMove = n.CanUse = true; n.Place(p, yaw, pitch); } At(o + new Vector3(-0.30f, 0.02f, 3.0f), 90); await Wait(1.5);
        Shot.I.Grab("res://captures/lift_front.jpg"); await Wait(0.5); await Ride(true, "up"); await Wait(1.2); await Ride(false, "down"); await Wait(1);
        At(o + new Vector3(-0.30f, 0.02f, 3.0f), 90); await Wait(1.2); _go = _t; var r = Approach.I.RideTo(true);
        await Look(1.9, 90, -50, "a_rail"); await Look(3.0, 78, -34, "b_hand"); await Look(4.3, 90, 66, "e_iris"); await Look(5.0, 58, 2, "c_weight"); await Look(5.75, -90, 2, "d_gear"); await Look(6.75, -90, 4, "f_fibre"); await Look(7.7, -90, 14, "g_rise"); await Look(8.6, -90, 0, "h_top"); while (!r.IsCompleted) await Frame(); await Look(_t - _go + 0.4, -90, -48, "i_gate");
        // down again, from outside
        var cam = new Camera3D { Near = 0.03f, Far = 120000 }; AddChild(cam); cam.AddChild(new BodyLamp()); var c = o + new Vector3(-1.75f, 5.2f, 3); await Wait(0.6); _go = _t; r = Approach.I.RideTo(false);
        await From(1.6, cam, c + new Vector3(1.9f, 1.75f, 0.9f), c + new Vector3(0, 0.7f, 0), 58, "j_down"); await From(3.6, cam, c + new Vector3(1.5f, 1.8f, 0.5f), c + new Vector3(0, -0.2f, 0), 58, "k_closing"); await From(4.5, cam, c + new Vector3(1.35f, 1.9f, 0.4f), c + new Vector3(0, -0.1f, 0), 54, "l_shut");
        await From(5.2, cam, o + new Vector3(0.75f, 1.55f, 3.5f), o + new Vector3(-1.75f, 1.6f, 3), 72, "m_arrives"); await From(6.1, cam, o + new Vector3(0.75f, 1.55f, 3.5f), o + new Vector3(-1.75f, 1.0f, 3), 72, "n_arrives"); while (!r.IsCompleted) await Frame(); await From(_t - _go + 0.8, cam, o + new Vector3(0.75f, 1.75f, 3.5f), o + new Vector3(-1.75f, 0.7f, 3), 72, "o_home");
        // the empty shaft: the floor that closed behind the pad
        n.CanMove = false; r = Approach.I.RideTo(true); await Wait(3.6); cam.LookAtFromPosition(o + new Vector3(0.2f, 1.7f, 3.6f), o + new Vector3(-1.75f, 0.2f, 3), Vector3.Up); await Wait(0.2); Shot.I.Grab("res://captures/lift_p_floor.jpg"); cam.LookAtFromPosition(o + new Vector3(-1.0f, 0.6f, 3.1f), o + new Vector3(-1.85f, 3.2f, 3), Vector3.Up); await Wait(0.3); Shot.I.Grab("res://captures/lift_q_under.jpg"); while (!r.IsCompleted) await Frame();
        Shot.I.SaveLog("res://captures/lift.png"); Shot.I.Log("LIFT DONE"); GetTree().Quit();
    }
}

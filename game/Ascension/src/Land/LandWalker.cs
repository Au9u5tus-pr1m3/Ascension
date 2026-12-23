using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>Plays a whole visit through the real controls: walks the ways, scans, kneels, takes, helps the team, and comes home when it is time. For tests and for pictures.</summary>
public partial class LandWalker : Node
{
    public LandVisit Visit = null!; List<(float X, float Z)> _way = new(); int _leg; Vector3 _goal; float _stuck, _t, _shot; Vector3 _was; string _doing = ""; LandThing? _thing; readonly HashSet<LandThing> _seen = new(); int _pic; readonly RandomNumberGenerator _r = new() { Seed = 3 }; float _every;
    readonly List<double> _ms = new();
    public override void _Ready() { LandKeys.Auto = true; _every = (float)Shot.F(Shot.I.Arg("shots", "0")); RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); _ = Run(); }
    public override void _Process(double delta) { _t += (float)delta; _ms.Add(delta * 1000); if (_every > 0 && (_shot -= (float)delta) < 0) { _shot = _every; Shot.I.Grab($"res://captures/w{_pic++:00}.jpg"); Shot.I.Log($"w{_pic - 1:00} {_doing} at {Visit.Feet.X:0},{Visit.Feet.Z:0} danger {Visit.Run.Danger:0.00} body {Visit.Run.Body:0.00} gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()):0.0}"); } }
    public override void _ExitTree() { if (_ms.Count > 60) { var l = _ms.Skip(30).OrderBy(x => x).ToList(); Shot.I.Log($"frames {l.Count}: middle {l[l.Count / 2]:0.0} ms, worst twentieth {l[(int)(l.Count * 0.95)]:0.0} ms, worst {l[^1]:0.0} ms, over 25 ms: {l.Count(x => x > 25)}"); } }
    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    float D => LandTime.Of(this);

    async Task Run()
    {
        try
        {
            var v = Visit; await Say_("look", 2.5f); await Call(); int most = int.Parse(Shot.I.Arg("finds", "9"));
            while (v.Run.End == null)
            {
                float back = v.Feet.Length() / (v.Run.Data.Walk.Hurry * v.Run.Pace) * 1.7f; if (v.Run.Left < back + 20 || v.Run.Stage >= LandStage.Worse || v.Run.Body < 0.35f || most <= 0) break; if (v.Crew.Asking is { } ask && ask.Who.Where.DistanceTo(v.Feet) < 90) { if (await To(ask.Who.Where, 2.0f, "to the team")) { Look(ask.Who.Where, 1); await Wait(0.4f); LandKeys.Hold = true; ask.Who.Use.Used?.Invoke(); float g = 0; while (v.Crew.Asking == ask && g < 24 && v.Run.End == null) { g += D; await Frame(); } LandKeys.Hold = false; } }
                if (v.Run.Full || v.Run.Carried.Count >= 4 && _r.Randf() < 0.5f) { var m = v.Crew.Machines.OrderBy(x => x.Where.DistanceTo(v.Feet)).First(); if (m.Where.DistanceTo(v.Feet) < 120 && await To(m.Where, 2.0f, "to hand over") && m.Use.Enabled) { m.Use.Used?.Invoke(); await Wait(1); } else if (v.Run.Full) break; }
                _thing = v.Things.Where(t => !t.Spot.Gone && !t.Spot.Find.Deep && !_seen.Contains(t)).OrderBy(t => t.GlobalPosition.DistanceTo(v.Feet) + _r.RandfRange(0, 25)).FirstOrDefault(); if (_thing == null) break; _seen.Add(_thing); most--;
                if (!await To(_thing.GlobalPosition, 6, "to a find")) continue; _doing = "reading"; LandKeys.Scan = true; float w = 0; while (!v.Run.Known(_thing.Spot.Find) && w < 6 && v.Run.End == null) { Look(_thing.Heart, D * 5); w += D; await Frame(); } LandKeys.Scan = false; Shot.I.Log($"read {_thing.Spot.Find.Form} {_thing.Spot.Find.Nature}: {v.Run.Known(_thing.Spot.Find)} after {w:0.0}s"); if (!v.Run.Known(_thing.Spot.Find)) continue; if (_thing.Spot.Find.Deep || _thing.Spot.Find.Nature == Nature.Danger && _r.Randf() < 0.7f) continue; await Wait(1.2f);
                if (!await To(_thing.GlobalPosition, 1.5f, "close")) continue; _doing = "taking"; Look(_thing.Grip, 1); await Wait(0.2f); _ = v.Take(_thing); w = 0; while (w < 14 && v.Run.End == null) { w += D; if (_thing.Resting && w > 1.2f) LandKeys.Press(); await Frame(); if (!v.Busy && w > 1.5f) break; } Shot.I.Log($"took {_thing.Spot.Gone} after {w:0.0}s, carrying {v.Run.Carried.Count}"); LandKeys.Clear_();
            }
            if (v.Run.End == null) { await To(v.Craft.GlobalTransform * new Vector3(0, 0, 8.6f), 0.8f, "home", true); await Straight(v.Craft.Door, 8); await Straight(v.Craft.Seat.GlobalPosition + new Vector3(0, 0, 0.7f), 5); await Wait(0.6f); if (v.Craft.Aboard(v.Feet)) v.Craft.Seat.Used?.Invoke(); else Shot.I.Log($"PROBLEM not aboard at {v.Feet:0.0}"); }
        }
        catch (Exception e) { Shot.I.Log("PROBLEM walker " + e); }
        if (Noah.I != null) { Noah.I.Drive = null; Noah.I.DriveHurry = false; }
    }
    async Task Say_(string s, float t) { _doing = s; await Wait(t); }
    async Task Wait(float s) { if (Noah.I != null) Noah.I.Drive = Vector2.Zero; while (s > 0 && Visit.Run.End == null) { s -= D; await Frame(); } }
    async Task Call() { LandKeys.Scan = true; await Wait(1.6f); LandKeys.Scan = false; }
    void Look(Vector3 at, float k) { var n = Noah.I; var v = at - n.Eye.GlobalPosition; float yaw = Mathf.Atan2(-v.X, -v.Z), pit = Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()); k = Mathf.Clamp(k, 0, 1); n.Look = new Vector2(n.Look.X + Mathf.AngleDifference(n.Look.X, yaw) * k, Mathf.Lerp(n.Look.Y, pit, k)); }
    async Task<bool> Straight(Vector3 to, float most) { var n = Noah.I; while (most > 0 && Visit.Run.End == null) { most -= D; var v = (to - Visit.Feet) with { Y = 0 }; if (v.Length() < 0.3f) break; Look(n.Eye.GlobalPosition + v.Normalized() * 5, D * 6); n.Drive = new Vector2(0, -1); n.DriveHurry = false; await Frame(); } n.Drive = Vector2.Zero; return true; }
    /// <summary>Walk there by a way the ground allows, round what stands in it.</summary>
    async Task<bool> To(Vector3 to, float near, string why, bool hurry = true)
    {
        if (Visit.Craft.Aboard(Visit.Feet) || Visit.Feet.Length() < 40 && Mathf.Abs(Visit.Feet.X) < 1.6f && Visit.Feet.Z is > 0 and < 8) await Straight(Visit.Craft.GlobalTransform * new Vector3(0, 0, 9), 9);
        _doing = why; var n = Noah.I; _way = Visit.Way.Find(Visit.Feet.X, Visit.Feet.Z, to.X, to.Z); if (_way.Count == 0) _way.Add((to.X, to.Z)); _leg = 0; _stuck = 0; _was = Visit.Feet; float all = 0, side = 0; while (Visit.Run.End == null)
        {
            float d = D; all += d; var f = Visit.Feet; if (new Vector2(to.X - f.X, to.Z - f.Z).Length() < near) { n.Drive = Vector2.Zero; return true; } while (_leg < _way.Count - 1 && new Vector2(_way[_leg].X - f.X, _way[_leg].Z - f.Z).Length() < 3) _leg++; var g = new Vector3(_way[_leg].X, f.Y, _way[_leg].Z); var v = g - f; Look(n.Eye.GlobalPosition + v.Normalized() * 8 + new Vector3(0, -0.4f, 0), d * 3.2f); n.Drive = new Vector2(side, -1).Normalized(); n.DriveHurry = hurry && all > 0.4f;
            _stuck += d; if (_stuck > 1.2f) { float moved = f.DistanceTo(_was); _was = f; _stuck = 0; if (moved < 0.7f) { side = side == 0 ? (_r.Randf() < 0.5f ? 1 : -1) : -side; LandKeys.Jet = true; if (all > 50) Shot.I.Log($"stuck at {f.X:0.0},{f.Y:0.0},{f.Z:0.0}"); } else { side = 0; LandKeys.Jet = false; } } if (all > 150) { Shot.I.Log($"gave up on {why} at {f:0}"); LandKeys.Jet = false; n.Drive = Vector2.Zero; return false; } await Frame();
        }
        n.Drive = Vector2.Zero; return false;
    }
}

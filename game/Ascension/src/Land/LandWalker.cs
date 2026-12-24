using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>Plays a whole visit through the real controls: walks the ways, scans, kneels, takes, helps the team, and comes home when it is time. For tests and for pictures.</summary>
public partial class LandWalker : Node
{
    public LandVisit Visit = null!; List<(float X, float Z)> _way = new(); int _leg; Vector3 _goal; float _stuck, _t, _shot; Vector3 _was; string _doing = ""; LandThing? _thing; readonly HashSet<LandThing> _seen = new(); int _pic; readonly RandomNumberGenerator _r = new() { Seed = 3 }; float _every;
    readonly List<double> _ms = new();
    // with "--pad 1" what he wishes goes through a made-up controller: the sticks, A, the triggers and the left shoulder
    readonly bool _thumbs = FakePad.On; Vector3? _gaze; float _tap; int _jetA;
    void Thumb(float d)
    {
        // he means to walk towards what he looks for, and the stick can say so before his head has come round
        var n = Noah.I; if (n == null) return; var go = n.Drive ?? Vector2.Zero; if (_gaze is { } g0) { var v0 = g0 - n.Eye.GlobalPosition; var r = new Basis(Vector3.Up, Mathf.AngleDifference(n.Look.X, Mathf.Atan2(-v0.X, -v0.Z))) * new Vector3(go.X, 0, go.Y); go = new Vector2(r.X, r.Z); } FakePad.Left(go); FakePad.Button(JoyButton.LeftStick, n.DriveHurry && n.HasControl && !Pads.Hurry && _t % 0.5f > 0.25f); n.Drive = null; n.DriveHurry = false; if (_gaze is { } at && n.CanLook) FakePad.LookAt(at, Mathf.Max(d, 0.001f)); else FakePad.Right(Vector2.Zero); _gaze = null;
        _tap -= d; FakePad.Triggers(LandKeys.Scan ? 1 : 0, 0); if (_tap > -0.1f || LandKeys.Hold || _held) FakePad.Button(JoyButton.A, _held = _tap > 0 || LandKeys.Hold); FakePad.Button(JoyButton.LeftShoulder, LandKeys.Jet);
    }
    bool _held; void Press() { if (_thumbs) { if (_tap < -0.35f) _tap = 0.1f; } else LandKeys.Press(); }
    async Task Use_(UsePoint u) { if (!_thumbs) { u.Used?.Invoke(); return; } _aiming = true; bool ok = await FakePad.Use(this, u); _aiming = false; if (!ok) Shot.I.Log($"PROBLEM: with a controller he cannot use '{u.Label}', {u.GlobalPosition.DistanceTo(Visit.Feet):0.0} m away, sees '{Noah.I.Aimed?.Label}', enabled {u.Enabled}"); }
    bool _aiming; async Task Take_(LandThing t) { if (_thumbs) await Use_(t.Use); else _ = Visit.Take(t); }
    public override void _Ready() { LandKeys.Auto = !_thumbs; _every = (float)Shot.F(Shot.I.Arg("shots", "0")); RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); _ = Run(); }
    public override void _Process(double delta) { _t += (float)delta; if (_thumbs && !_aiming) Thumb((float)delta); _ms.Add(delta * 1000); if (_every > 0 && (_shot -= (float)delta) < 0) { _shot = _every; Shot.I.Grab($"res://captures/w{_pic++:00}.jpg"); Shot.I.Log($"w{_pic - 1:00} {_doing} at {Visit.Feet.X:0},{Visit.Feet.Z:0} danger {Visit.Run.Danger:0.00} body {Visit.Run.Body:0.00} gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()):0.0} frames {(_ms.Count > _from ? _ms.Skip(_from).Average() : 0):0.0}"); _from = _ms.Count; } } int _from;
    public override void _ExitTree() { if (_ms.Count > 60) { var l = _ms.Skip(30).OrderBy(x => x).ToList(); Shot.I.Log($"frames {l.Count}: middle {l[l.Count / 2]:0.0} ms, worst twentieth {l[(int)(l.Count * 0.95)]:0.0} ms, worst {l[^1]:0.0} ms, over 17.5 ms: {l.Count(x => x > 17.5)}, over 25 ms: {l.Count(x => x > 25)}, screen {DisplayServer.ScreenGetRefreshRate():0} Hz"); } }
    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    float D => LandTime.Of(this);

    async Task Run()
    {
        try
        {
            if (Shot.I.Arg("green") != "") { await Green(); return; } var v = Visit; await Say_("look", 2.5f); await Call(); int most = int.Parse(Shot.I.Arg("finds", "9"));
            while (v.Run.End == null)
            {
                float back = v.Feet.Length() / (v.Run.Data.Walk.Hurry * v.Run.Pace) * 1.7f; if (v.Run.Left < back + 20 || v.Run.Stage >= LandStage.Worse || v.Run.Body < 0.35f || most <= 0) break; if (v.Crew.Asking is { } ask && ask.Who.Where.DistanceTo(v.Feet) < 90) { if (await To(ask.Who.Where, 2.0f, "to the team")) { Look(ask.Who.Where, 1); await Wait(0.4f); if (!_thumbs) LandKeys.Hold = true; await Use_(ask.Who.Use); LandKeys.Hold = true; float g = 0; while (v.Crew.Asking == ask && g < 24 && v.Run.End == null) { g += D; await Frame(); } LandKeys.Hold = false; } }
                if (v.Run.Full || v.Run.Carried.Count >= 4 && _r.Randf() < 0.5f) { var m = v.Crew.Machines.OrderBy(x => x.Where.DistanceTo(v.Feet)).First(); if (m.Where.DistanceTo(v.Feet) < 120 && await To(m.Where, 2.0f, "to hand over") && m.Use.Enabled) { await Use_(m.Use); await Wait(1); } else if (v.Run.Full) break; }
                _thing = v.Things.Where(t => !t.Spot.Gone && !t.Spot.Find.Deep && !_seen.Contains(t)).OrderBy(t => t.GlobalPosition.DistanceTo(v.Feet) + _r.RandfRange(0, 25)).FirstOrDefault(); if (_thing == null) break; _seen.Add(_thing); most--;
                if (!await To(_thing.GlobalPosition, 6, "to a find")) continue; _doing = "reading"; LandKeys.Scan = true; float w = 0; while (!v.Run.Known(_thing.Spot.Find) && w < 6 && v.Run.End == null) { Look(_thing.Heart, D * 5); w += D; await Frame(); } LandKeys.Scan = false; Shot.I.Log($"read {_thing.Spot.Find.Form} {_thing.Spot.Find.Nature}: {v.Run.Known(_thing.Spot.Find)} after {w:0.0}s"); if (!v.Run.Known(_thing.Spot.Find)) continue; if (_thing.Spot.Find.Deep || _thing.Spot.Find.Nature == Nature.Danger && _r.Randf() < 0.7f) continue; await Wait(1.2f);
                if (!await To(_thing.GlobalPosition, 1.5f, "close")) continue; _doing = "taking"; Look(_thing.Grip, 1); await Wait(0.2f); await Take_(_thing); w = 0; while (w < 14 && v.Run.End == null) { w += D; if (_thing.Resting && w > 1.2f) Press(); await Frame(); if (!v.Busy && w > 1.5f) break; } Shot.I.Log($"took {_thing.Spot.Gone} after {w:0.0}s, carrying {v.Run.Carried.Count}"); LandKeys.Clear_();
            }
            if (v.Run.End == null) { await To(v.Craft.GlobalTransform * new Vector3(0, 0, 8.6f), 0.8f, "home", true); await Straight(v.Craft.Door, 8); await Straight(v.Craft.Seat.GlobalPosition + new Vector3(0, 0, 0.7f), 5); await Wait(0.6f); if (v.Craft.Aboard(v.Feet)) { await Use_(v.Craft.Seat); if (_thumbs) { for (float q = 0; q < 4 && !Choose.IsOpen && v.Run.End == null; q += D) await Frame(); await Wait(0.6f); _aiming = true; if (Choose.IsOpen) { await FakePad.Flick(this, Vector2.Right); await FakePad.Flick(this, Vector2.Left); await FakePad.Press(this, JoyButton.A); } FakePad.Rest(); } } else Shot.I.Log($"PROBLEM not aboard at {v.Feet:0.0}"); }
        }
        catch (Exception e) { Shot.I.Log("PROBLEM walker " + e); }
        if (Noah.I != null) { Noah.I.Drive = null; Noah.I.DriveHurry = false; }
    }
    /// <summary>As somebody would who has never been here: looks about, strolls to what catches his eye, never lifts the scanner, takes what looks worth it, wanders too far, and finds his way back by the lamps alone.</summary>
    async Task Green()
    {
        var v = Visit; _doing = "looks out"; for (float t = 0; t < 6; t += D) { var n = Noah.I; n.Look = new Vector2(Mathf.DegToRad(180) + 0.75f * Mathf.Sin(t * 1.05f), -0.05f); await Frame(); } int took = 0; for (int i = 0; i < 4 && v.Run.End == null && !v.Sight.Go; i++)
        {
            var f = v.Feet; var t = v.Things.Where(x => !x.Spot.Gone && !x.Spot.Find.Deep && !_seen.Contains(x)).OrderBy(x => x.GlobalPosition.DistanceTo(f)).FirstOrDefault(); if (t == null) break; _seen.Add(t); if (!await To(t.GlobalPosition, 4.4f, "strolls to something", false)) continue; _doing = "looks at it"; for (float q = 0; q < 1.6f; q += D) { Look(t.Heart, D * 4); await Frame(); } var m = v.Sight.Marks.Find(x => x.Find && x.At == t.Heart); Shot.I.Log($"green: {t.Spot.Find.Form} {t.Spot.Find.Nature} worth {t.Spot.Find.Value:0.00}, the mark says {m?.Worth} bites {m?.Bites}"); if (m == null || m.Worth <= 0) continue;
            if (!await To(t.GlobalPosition, 1.5f, "close", false)) continue; _doing = "taking"; Look(t.Grip, 1); await Wait(0.3f); await Take_(t); float w = 0; while (w < 14 && v.Run.End == null) { w += D; if (t.Resting && w > 1.2f) Press(); await Frame(); if (!v.Busy && w > 1.5f) break; } if (t.Spot.Gone) took++; LandKeys.Clear_(); if (took >= 2) break;
        }
        _doing = "wanders off"; var far = v.Places.OrderByDescending(p => p.X * p.X + p.Z * p.Z).FirstOrDefault(p => p.Id != "bones"); if (far != null && !v.Sight.Go) { var way = v.Way.Find(v.Feet.X, v.Feet.Z, far.X, far.Z); foreach (var (x, z) in way) { if (v.Sight.Go || v.Run.End != null) break; float l = 6; while (l > 0 && !v.Sight.Go && v.Run.End == null) { l -= D; var g = new Vector3(x, v.Feet.Y, z) - v.Feet; if (new Vector2(g.X, g.Z).Length() < 2.6f) break; Look(Noah.I.Eye.GlobalPosition + g.Normalized() * 8, D * 3); Noah.I.Drive = new Vector2(0, -1); Noah.I.DriveHurry = true; await Frame(); } } }
        Shot.I.Log($"green: told to go at danger {v.Run.Danger:0.00}, {v.Feet.Length():0} m out, needs {v.Need:0} s, spare {v.Sight.Spare:0} s"); _doing = "follows the lamps"; var lamps = v.World.Lamps.All; float t0 = _t; var here = lamps.OrderBy(q => q.At.DistanceSquaredTo(v.Feet)).First(); float along = here.Along + 0.1f; int lost = 0; while (along > 9 && v.Run.End == null)
        {
            var f = v.Feet; var next = lamps.Where(q => q.Along < along - 1).OrderBy(q => q.At.DistanceTo(f) + (q.Along < along - 24 ? 60 : 0)).FirstOrDefault(); if (next.At == default) break; float w = 0; bool ok = false; while (w < 9 && v.Run.End == null) { w += D; var g = (next.At - v.Feet) with { Y = 0 }; if (g.Length() < 2.2f) { ok = true; break; } Look(Noah.I.Eye.GlobalPosition + g.Normalized() * 8 + new Vector3(0, -0.3f, 0), D * 4); Noah.I.Drive = new Vector2(w > 4 ? 0.8f : 0, -1).Normalized(); Noah.I.DriveHurry = true; LandKeys.Jet = w > 2.5f; await Frame(); } LandKeys.Jet = false; if (!ok) lost++; along = next.Along;
        }
        Shot.I.Log($"green: back by the lamps in {_t - t0:0} s, {lost} hard to reach, {v.Feet.Length():0} m from the lander"); _doing = "home"; await To(v.Craft.GlobalTransform * new Vector3(0, 0, 9), 1.0f, "home"); await Straight(v.Craft.GlobalTransform * new Vector3(0, 0, 8.6f), 4); await Straight(v.Craft.Door, 8); await Straight(v.Craft.Seat.GlobalPosition + new Vector3(0, 0, 0.7f), 5); await Wait(0.6f); if (v.Craft.Aboard(v.Feet)) v.Craft.Seat.Used?.Invoke(); else Shot.I.Log($"PROBLEM not aboard at {v.Feet:0.0}");
    }
    async Task Say_(string s, float t) { _doing = s; await Wait(t); }
    async Task Wait(float s) { if (Noah.I != null) Noah.I.Drive = Vector2.Zero; while (s > 0 && Visit.Run.End == null) { s -= D; await Frame(); } }
    async Task Call() { LandKeys.Scan = true; await Wait(1.6f); LandKeys.Scan = false; }
    void Look(Vector3 at, float k) { if (_thumbs) { _gaze = at; return; } var n = Noah.I; var v = at - n.Eye.GlobalPosition; float yaw = Mathf.Atan2(-v.X, -v.Z), pit = Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()); k = Mathf.Clamp(k, 0, 1); n.Look = new Vector2(n.Look.X + Mathf.AngleDifference(n.Look.X, yaw) * k, Mathf.Lerp(n.Look.Y, pit, k)); }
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

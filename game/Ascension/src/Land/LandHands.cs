using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>His hands: the scanner in the left, which reads and calls, and the right, which takes. And the six carriers.</summary>
public partial class LandVisit
{
    public SurveyData Kinds = null!; Node3D _tool = null!; LandTool _scan = null!; bool _busy, _raised; float _up, _pulse, _read, _kneel; object? _aim; Vector3 _kneelTo; LandThing? _shown; bool _quiet; readonly Dictionary<LandThing, LandHud.Mark> _marks = new(); int _found;
    /// <summary>What the scanner is on, and how far it has read.</summary>
    public (object? What, float Read) Aiming => (_aim, _read); public bool Busy => _busy;

    void Hands() { _scan = new LandTool(); _tool = _scan; AddChild(_scan); _scan.Visible = false; ProcessPriority = 20; }
    void Raise(bool on) { if (_raised == on) return; _raised = on; if (on) { if (_scan.GetParent() is { } p) p.RemoveChild(_scan); _scan.Visible = true; N.Body.Hold(true, _scan, "raise"); if (_scan.GetParent() == null) AddChild(_scan); Sfx.I.Play("land_scan_up", -12); _pulse = 0.35f; } else { N.Body.Hold(true, null); _scan.Visible = false; Sfx.I.Play("land_scan_down", -16); _aim = null; _read = 0; _scan.Hum(0); } }

    void Work(float d)
    {
        var n = N; Raise(LandKeys.Scanning && !_busy && !_asking && n.CanLook && !Craft.Aboard(Feet)); n.Steady = _raised && _aim != null ? 0.5f : 1; _up = Mathf.MoveToward(_up, _raised ? 1 : 0, d * 4.5f); Sight.Raised = _up; if (_raised) Scanning(d); else { Sight.Aim = null; Sight.Reading = 0; } _scan.Step(d, _raised, _read, _aim != null);
        if (LandKeys.Drop && !_busy) PutDown(); Glance(d);
        if (_job is { } job) { var w = job(); _kneelTo = w.Look; _kneel = Mathf.MoveToward(_kneel, w.Down, d / 0.45f); Put(w.Hand, w.Fingers, w.Pose); } else if (_lent && !_busy) { _kneel = Mathf.MoveToward(_kneel, 0, d / 0.4f); if (_kneel <= 0) Arms(false); }
        // eyes go down with him when he kneels
        if (_lent) n.Eye.GlobalTransform = n.EyeHome; if (_kneel > 0 && n.HasControl == false && !n.Behind) { float k = _kneel * _kneel * (3 - 2 * _kneel); var e = n.Eye.GlobalTransform; var o = e.Origin + new Vector3(0, -0.80f * k, 0); var flat = (_kneelTo - o) with { Y = 0 }; o += flat.Normalized() * Mathf.Min(0.26f, Mathf.Max(0, flat.Length() - 0.30f)) * k; var want = Basis.LookingAt((_kneelTo - o).Normalized(), Vector3.Up); n.Eye.GlobalTransform = new Transform3D(new Basis(e.Basis.GetRotationQuaternion().Slerp(want.GetRotationQuaternion(), Mathf.Min(1, k * 1.25f))), o); n.Eye.Fov = Mathf.Lerp(n.BaseFov, 48, k); }
        foreach (var t in Things) if (!t.Spot.Gone) t.Use.Enabled = !t.Spot.Find.Deep && !_busy;
    }

    // ------------------------------------------------ reading
    void Scanning(float d)
    {
        var n = N; var o = n.Eye.GlobalPosition; var way = -n.Eye.GlobalBasis.Z; if ((_pulse -= d) < 0) { _pulse = D.Scan.PulseEvery; Call(); }
        // whatever is nearest to the middle of his sight, near things a little before far ones
        object? best = null; float score = 0.965f; void Try(object what, Vector3 at, float reach, float wide) { var v = at - o; float l = v.Length(); if (l > reach || l < 0.2f) return; float s = v.Dot(way) / l + wide / Mathf.Max(l, 1.5f); if (what == _aim) s += 0.012f; if (s > score) { score = s; best = what; } }
        foreach (var t in Things) if (!t.Spot.Gone) Try(t, t.Heart, D.Scan.Reach, 0.06f); if (best == null) foreach (var p in Places) if (!Run.Read.Contains(p.Id)) Try(p, new Vector3(p.X, p.Y + 3, p.Z), 62, 1.1f);
        if (best is LandThing q && Hits(o, q.Heart + (o - q.Heart).Normalized() * 0.5f)) best = null; if (best != _aim) { _aim = best; _read = 0; }
        Vector3? at = best switch { LandThing t => t.Heart, LandPlace p => new Vector3(p.X, p.Y + 3, p.Z), _ => null }; Sight.Aim = at; bool known = best is LandThing k && Run.Known(k.Spot.Find); if (best == null) { Sight.Reading = 0; _scan.Hum(0); return; }
        if (known) { Sight.Reading = 0; Card((LandThing)best!, 0.6f); return; } _read += d / (D.Scan.Seconds * (best is LandPlace ? 1.6f : 1)); Sight.Reading = Mathf.Min(1, _read); _scan.Hum(0.2f + 0.8f * _read); if (_read < 1) return; _read = 0; _scan.Hum(0); Sfx.I.Play("land_read", -6); _scan.Flash();
        if (best is LandThing g) Learnt(g); else if (best is LandPlace pl) { LandDid.Now("place"); Run.LearnPlace(pl.Id, pl.Worth); Hud.I.Toast($"{pl.Name} · recorded", 4); LandTalk.Any("ld_read_" + pl.Id, true, true); }
    }
    void Learnt(LandThing t)
    {
        LandDid.Now("read"); Run.Learn(t.Spot.Find); t.Lit(1); Note(t); Card(t, 7); var f = t.Spot.Find; string id = f.Deep ? "ld_deepfind" : f.Nature switch { Nature.Danger => "ld_saw_danger", Nature.Useful => "ld_kind_" + f.Kind, _ => "ld_saw_inert" }; if (f.Deep) Crew.Wanted(t); if (!LandTalk.Once(id, f.Nature == Nature.Useful)) LandTalk.Any("ld_seen"); t.Use.Label = f.Deep ? "" : "Take the " + LandWords.Name(f, Kinds).ToLowerInvariant();
    }
    void Card(LandThing t, float seconds) { var f = t.Spot.Find; if (_shown != t) { _shown = t; Sight.CardHead = LandWords.Name(f, Kinds); Sight.CardKind = LandWords.Class(f); Sight.CardLines = LandWords.Lines(f, Kinds); Sight.CardWorth = LandWords.Worth(f); Sight.CardRisk = LandWords.Risk(f); } Sight.CardAt = t.Heart; Sight.CardUntil = Math.Max(Sight.CardUntil, Sight.Now + seconds); if (seconds > 1) Sight.CardUntil = Sight.Now + seconds; }

    /// <summary>The scanner calls: a ring runs out over the ground, and what is worth a look answers when it gets there.</summary>
    void Call()
    {
        LandDid.Now("call"); var f = Feet; Fx.Pulse(f, D.Scan.Pulse); Sfx.I.Play("land_ping", -9); foreach (var t in Things) { if (t.Spot.Gone) continue; float away = t.GlobalPosition.DistanceTo(f); if (away > D.Scan.Pulse) continue; _ = Answer(t, away / LandFx.PulseSpeed); }
    }
    async Task Answer(LandThing t, float after) { await Wait(after); if (!IsInsideTree() || t.Spot.Gone || !_live) return; bool first = !_marks.ContainsKey(t); Note(t); t.Answer(); if (Sfx.I.Find("land_answer") != null) Sfx.I.At("land_answer", t, first ? -4 : -12, t.Spot.Find.Deep ? 0.7f : 1, 80); if (first && ++_found == 1) LandTalk.Once("ld_answer", true); }
    /// <summary>Put a mark on a thing, or bring its mark up to date.</summary>
    void Note(LandThing t)
    {
        var f = t.Spot.Find; bool read = Run.Known(f), known = read || _glanced.Contains(t); if (!_marks.TryGetValue(t, out var m)) { _marks[t] = m = new() { At = t.Heart, Find = true }; Sight.Marks.Add(m); } m.Until = known ? double.MaxValue : Sight.Now + 40; if (!Sight.Marks.Contains(m)) Sight.Marks.Add(m); m.Text = read ? LandWords.Name(f, Kinds) : ""; m.Worth = known ? f.Nature == Nature.Inert ? 0 : LandWords.Worth(f) < 0.34f ? 1 : LandWords.Worth(f) < 0.67f ? 2 : 3 : -1; m.Bites = known && f.Nature == Nature.Danger; m.Sub = f.Deep && known ? "deep" : ""; m.Tint = !known ? Hud.Amber : f.Nature == Nature.Danger ? Hud.Alert : f.Nature == Nature.Useful ? new Color(0.76f, 0.88f, 0.30f) : Hud.Dim; m.Shape = f.Deep ? 1 : 0;
    }
    // what stands right in front of him he can judge without the scanner: whether it is worth a carrier, and whether it bites
    readonly HashSet<LandThing> _glanced = new(); readonly Dictionary<LandThing, float> _seeing = new(); float _notice; bool _called; float _out2;
    void Glance(float d)
    {
        var o = N.Eye.GlobalPosition; var way = -N.Eye.GlobalBasis.Z; bool look = (_notice -= d) < 0; if (look) _notice = 0.3f; foreach (var t in Things)
        {
            if (t.Spot.Gone) continue; var v = t.Heart - o; float l = v.Length(); if (l > 17) continue; float s = v.Dot(way) / Mathf.Max(l, 0.1f); if (look && s > 0.3f && (!_marks.TryGetValue(t, out var m) || m.Until < Sight.Now + 6) && !Hits(o, t.Heart - v / l * 0.5f)) Note(t);
            if (l < 6.5f && s > 0.90f && !_glanced.Contains(t)) { float k = _seeing.GetValueOrDefault(t) + d; _seeing[t] = k; if (k > 0.55f && !Hits(o, t.Heart - v / l * 0.5f)) { _glanced.Add(t); Note(t); Sfx.I.Play("land_answer", -18, 1.3f); } }
        }
        // the first steps off the ramp set the scanner going by itself, so he sees at once what it is for
        if (!_called && !Craft.Aboard(Feet) && (_out2 += d) > 1.1f) { _called = true; Call(); }
    }
    void Unmark(LandThing t) { if (_marks.Remove(t, out var m)) Sight.Marks.Remove(m); }

    /// <summary>Room for him to kneel there, no stone in the way.</summary>
    bool Room(Vector3 at) { var q = new PhysicsShapeQueryParameters3D { Shape = _room, Transform = new Transform3D(Basis.Identity, at + new Vector3(0, 0.95f, 0)), CollisionMask = 1, Exclude = [N.GetRid()] }; return GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count == 0; } readonly CapsuleShape3D _room = new() { Radius = 0.26f, Height = 1.1f };
    // ------------------------------------------------ his own arms
    // From inside, a man on one knee sees his knee and not his hand. So while he works with his hands only his arms are in the picture: Noah is told that a job has his eyes.
    Station? _own; bool _lent; Func<(Vector3 Look, Vector3 Hand, Vector3 Fingers, string Pose, float Down)>? _job; public float Stooped => _kneel;
    bool Arms(bool on)
    {
        var n = N; if (!on) { if (_lent && _own != null) n.Give(_own); _lent = false; return false; } if (n.Behind) return false; if (_own == null) { _own = new Station { Name = "Arms" }; AddChild(_own); } n.Take(_own); n.Body.Whole = false; return _lent = true;
    }
    /// <summary>Bend down to something and put a hand on it for as long as it takes; null when it is done.</summary>
    public void Lend(Func<(Vector3 Look, Vector3 Hand, Vector3 Fingers, string Pose, float Down)>? job) { _job = job; if (job != null) { Raise(false); Arms(true); } else N.Body.HandTo(false, null); }
    /// <summary>His right hand: where the tips of the fingers go, and which way they point.</summary>
    void Put(Vector3 tips, Vector3 way, string pose) { way = way.Normalized(); var z = -way; var x = (Mathf.Abs(way.Y) > 0.97f ? N.Eye.GlobalBasis.X : Vector3.Up.Cross(z)).Normalized(); var y = z.Cross(x).Normalized(); N.Body.HandTo(false, new Transform3D(new Basis(x, y, z), tips - way * 0.155f + y * 0.025f), pose, 0.3f); }
    // ------------------------------------------------ taking
    /// <summary>Kneel, wait for the thing to rest between two beats, and close his hand. Moving or E gets him up again.</summary>
    public async Task Take(LandThing t)
    {
        if (_busy || !_live || t.Spot.Gone) return; var f = t.Spot.Find; if (Run.Full) { Hud.I.Toast("Six carriers, all full. [alt] puts down the least of them.", 4); Sfx.I.Play("land_no", -8); LandTalk.Once("ld_six", true); return; }
        _busy = true; var n = N; Raise(false); n.CanMove = n.CanLook = n.CanUse = false; LandSign.NoAsk(); LandKeys.Clear_(); var grip = t.Grip; _kneelTo = grip; var flat = (grip - Feet) with { Y = 0 }; if (flat.Length() < 0.05f) flat = new Basis(Vector3.Up, n.Look.X) * Vector3.Forward; float yaw = Mathf.Atan2(-flat.X, -flat.Z); bool low = grip.Y - Feet.Y < 0.75f;
        bool inside = Arms(true); Vector3 stand = Feet; float away = flat.Length(), near = low ? inside ? 0.66f : 0.56f : 0.62f; if (away > near) { stand += flat.Normalized() * (away - near); foreach (float turn_ in new[] { 0f, 0.5f, -0.5f, 1f, -1f, 1.6f, -1.6f }) { var p = grip - flat.Normalized().Rotated(Vector3.Up, turn_) * near; p.Y = R.Near(p.X, p.Z); if (!Room(p)) continue; stand = p; flat = (grip - p) with { Y = 0 }; yaw = Mathf.Atan2(-flat.X, -flat.Z); break; } } stand.Y = Mathf.Max(R.Near(stand.X, stand.Z), Feet.Y - 0.4f); var from = Feet; Sfx.I.Play("land_kneel", -12); if (low && !inside) n.Body.Take("crouch", new Transform3D(new Basis(Vector3.Up, yaw), stand), 0.5f); float yaw0 = n.Look.X, turn = Mathf.AngleDifference(yaw0, yaw);
        for (float u = 0; u < 1; u += LandTime.Of(this) / 0.5f) { float k = u * u * (3 - 2 * u); _kneel = low ? k : 0.35f * k; n.Body.Whole = n.Behind; n.Look = new Vector2(yaw0 + turn * k, Mathf.Lerp(n.Look.Y, low ? -0.5f : -0.2f, k * 0.3f)); n.GlobalPosition = from.Lerp(stand, k); await Frame(); }
        _kneel = low ? 1 : 0.35f; t.Near(true); n.Body.Whole = n.Behind; Reach(t, 0, 1); bool got = false, first = !_quiet; float held = 0, wait = 0.32f; LandKeys.Clear_();
        while (_live && !t.Spot.Gone)
        {
            float d = LandTime.Of(this); wait -= d; held += d; Reach(t, 0, 1); Sight.Beat = t.Resting ? 1 - t.Pulse : -t.Pulse; Sight.BeatAt = grip; LandSign.Ask(Hud.Click, t.Lively ? t.Resting ? "Now" : "Wait for it to rest" : "Take it"); if (LandKeys.Stop && held > 0.5f) break;
            if (LandKeys.Clicked && wait <= 0) { if (t.Resting || !t.Lively) { got = true; break; } wait = 0.8f; t.Flinch(); n.Tremor = 0.004f; Sfx.I.At("land_flinch", t, -4, 1, 10); if (f.Nature == Nature.Danger) { Run.Sting(0.5f); break; } LandTalk.Once("ld_flinch"); }
            await Frame();
        }
        LandSign.NoAsk(); Sight.Beat = 0; Sight.BeatAt = null; if (got)
        {
            _quiet = true; Sfx.I.At("land_take", t, -4, (float)GD.RandRange(0.94, 1.06), 12); for (float u = 0; u < 1; u += LandTime.Of(this) / 0.22f) { Reach(t, 0, 1 - u * u); await Frame(); } for (float u = 0; u < 1; u += LandTime.Of(this) / 0.5f) { Reach(t, u * u * (3 - 2 * u), 0); await Frame(); } bool sting = f.Nature == Nature.Danger && !Run.Known(f); if (Run.Take(f, t.Spot.Extra)) { t.Spot.Gone = true; t.Leave(); Unmark(t); Sight.Slot(Run.Carried.Count - 1); Sfx.I.Play("land_stow", -8); Fx.Took(grip, f.Nature != Nature.Inert); if (!sting && !(Run.Carried.Count == 1 && LandTalk.Any("ld_first", false, true))) LandTalk.Any("ld_took"); }
        }
        t.Near(false); n.Body.HandTo(false, null); if (low && !inside) n.Body.Free(0.45f); for (float u = 1; u > 0; u -= LandTime.Of(this) / 0.4f) { _kneel = (low ? 1 : 0.35f) * u; await Frame(); } _kneel = 0; Arms(false); if (_live) { n.CanMove = n.CanLook = n.CanUse = true; } _busy = false;
    }
    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    /// <summary>His right hand at the thing: it waits over it (over 1), closes (0), then draws it up and towards him.</summary>
    void Reach(LandThing t, float draw, float over)
    {
        var g = _kneelTo; var flat = ((g - N.GlobalPosition) with { Y = 0 }).Normalized(); float s = (float)Time.GetTicksMsec() * 0.001f; var side = flat.Cross(Vector3.Up); bool thin = t.Spot.Find.Form is Form.Film or Form.Frond or Form.Thread or Form.Swimmer; g += (-flat * 0.30f + Vector3.Up * 0.34f) * draw + (-flat * 0.05f + Vector3.Up * (0.10f + 0.008f * Mathf.Sin(s * 1.7f)) + side * (0.03f + 0.005f * Mathf.Sin(s * 1.1f))) * over;
        Put(g, flat * 0.72f + new Vector3(0, -0.70f + 0.25f * draw, 0), over > 0.4f ? "reach" : thin ? "pinch" : "grip"); if (draw > 0) t.Drawn(draw);
    }

    void PutDown() { if (Run.Drop() is not { } o) return; Sfx.I.Play("land_drop", -8); Hud.I.Toast($"Put down: {(Run.Known(o.Find) ? LandWords.Name(o.Find, Kinds) : "something unread")}", 3); var f = Feet + new Basis(Vector3.Up, N.Look.X) * new Vector3(0.35f, 0, -0.8f); var s = new FindSpot { Find = o.Find, Extra = o.Extra, X = f.X, Y = R.Near(f.X, f.Z), Z = f.Z, Yaw = GD.Randf() * 6.28f, Id = 900 + Things.Count }; var t = LandThing.Make(s, World.Look, R); AddChild(t); Things.Add(t); t.Use.Used = () => _ = Take(t); if (Run.Known(o.Find)) { t.Lit(1); Note(t); t.Use.Label = "Take the " + LandWords.Name(o.Find, Kinds).ToLowerInvariant(); } }
    /// <summary>The team has drilled out what lay deep: it is theirs now, and safe.</summary>
    public void Dug(LandThing t) { if (t.Spot.Gone) return; Run.Reward(t.Spot.Find); t.Spot.Gone = true; t.Leave(); Unmark(t); }
    /// <summary>Everything he carries goes to a machine of the team.</summary>
    public int HandOver() { int n = Run.Hand(); if (n > 0) { Sfx.I.Play("land_hand", -6); Hud.I.Toast(n == 1 ? "One with the team, safe" : $"{n} with the team, safe", 4); } return n; }
}

/// <summary>What the scanner calls things and what it says about them. It reads what can be read in the field: warmth, a beat, how it answers. The lab decides what they are.</summary>
public static class LandWords
{
    static bool Alive(Find f) => f.Nature != Nature.Inert; static bool Ice => LandTalk.Where == "ice";
    public static string Name(Find f, SurveyData d) => f.Nature == Nature.Useful && d.Kind(f.Kind) is { } k ? k.Name : (f.Form, Alive(f)) switch
    {
        (Form.Lantern, true) => "Burning bell", (Form.Lantern, _) => "Stone bell", (Form.Seed, true) => "Restless pod", (Form.Seed, _) => "Old pod", (Form.Film, true) => "Creeping skin", (Form.Film, _) => "Dry skin", (Form.Spore, true) => "Biting smoke", (Form.Spore, _) => "Spent puff", (Form.Thread, true) => "Grasping knot", (Form.Thread, _) => "Cast thread", (Form.Crystal, true) => "Wet crystal", (Form.Crystal, _) => "Plain crystal", (Form.Swimmer, true) => "Needle shoal", (Form.Swimmer, _) => "Empty skins", (Form.Shell, true) => "Snapping shell", (Form.Shell, _) => "Empty shell", (Form.Frond, true) => "Clasping frond", _ => "Dead frond",
    };
    public static string Class(Find f) => (f.Nature == Nature.Inert ? "NO BEAT" : f.Nature == Nature.Danger ? "UNEVEN BEAT" : "STEADY BEAT") + (f.Deep ? " · DEEP" : "");
    public static string[] Lines(Find f, SurveyData d)
    {
        var l = new List<string>(); if (f.Nature == Nature.Useful && d.Kind(f.Kind) is { } k) l.AddRange(Wrap(k.Grows, 40)); else l.AddRange(Wrap(f.Nature == Nature.Danger ? f.Form switch { Form.Spore => "It drifts towards warmth, and settles on it.", Form.Film => "It thickens under your shadow.", Form.Swimmer => "They turn together to face you.", Form.Shell => "It opens as you lean closer.", Form.Lantern => "Too bright, and it knows you are here.", Form.Thread => Ice ? "It has already let go of the ice." : "It has already let go of the rock.", _ => "Warmer than the ground, and never still." } : f.Form switch { Form.Shell => "Whatever counted in here has stopped.", Form.Crystal => "It grew. It was never alive.", Form.Lantern => Ice ? "Once a light. Now a salt cast of one." : "Once a light. Now a lime cast of one.", _ => Ice ? "No warmer than the ice it lies on." : "The same warmth as the stone it lies on." }, 40));
        l.Add(f.Deep ? "Out of reach by hand. The team can drill." : f.Nature switch { Nature.Danger => "Take it at rest, or it takes hold of you.", Nature.Useful => f.Value > 0.55 ? "The Grove could use this." : "Small, but it would grow.", _ => f.Value > 0.5 ? "The lab would still like to see it." : "Hardly worth a carrier." }); return l.ToArray();
    }
    public static float Worth(Find f) => f.Nature switch { Nature.Useful => (float)(0.35 + 0.65 * f.Value), Nature.Danger => (float)(0.15 + 0.35 * f.Value), _ => (float)(0.08 + 0.3 * f.Value) };
    public static float Risk(Find f) => f.Nature switch { Nature.Danger => (float)(0.6 + 0.4 * f.Value), Nature.Useful => 0.12f, _ => 0 };
    static IEnumerable<string> Wrap(string s, int w) { var b = ""; foreach (var x in s.Split(' ')) { if (b.Length + x.Length + 1 > w) { yield return b; b = x; } else b = b == "" ? x : b + " " + x; } if (b != "") yield return b; }
}

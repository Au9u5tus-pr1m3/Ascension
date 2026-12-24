using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Noah on the ground. Turns what he and the world do into steps of <see cref="LandRun"/>, and what the rules say back into pictures, sound and words.
/// This part holds the walk itself: feet, jets, water, weather, harm, the way home. His hands are in LandHands.cs.
/// </summary>
public partial class LandVisit : Node3D, ILandOne
{
    public static LandVisit? I { get; private set; }
    public LandWorld World = null!; public LandRun Run { get; private set; } = null!; public LandHud Sight = null!; public LandFx Fx = null!; public LandCrew Crew = null!; public LandCraft Craft = null!; public readonly List<LandThing> Things = new(); public List<LandPlace> Places = new(); public LandWay Way = null!;
    LandFloor _floor = null!; readonly TaskCompletionSource<LandTale> _done = new(); LandSense _s; bool _live; LandData D => Run.Data; Relief R => World.Land; Noah N => Noah.I;
    float _g0, _w0, _h0, _snap0; string _floor0 = ""; bool _covered; float _look, _fall, _climb, _wade; bool _jet; Vector3 _was; float _out; float _still; public bool Falling { get; private set; } public bool Covered => _covered;
    /// <summary>Where his feet are.</summary>
    public Vector3 Feet => N.GlobalPosition;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; if (IsInstanceValid(Sight)) Sight.QueueFree(); Restore(); LandKeys.Clear(); }

    /// <summary>Lay out finds, places and the team on a world that is ready. He may still be sitting in the lander.</summary>
    public void Begin(LandWorld world, LandData d, SurveyData sd, LandingOrder o, LandCraft craft)
    {
        World = world; Craft = craft; Run = new LandRun(d, o); Kinds = sd; var (finds, places) = LandFinds.Place(R, o, d, sd); LandFinds.Settle(finds, world.Stands, R); Places = places; Way = new LandWay(R, R.Sea > -900 ? R.Sea + R.Tide * 0.2f : -1000, stands: world.Stands); LandTalk.Fresh(world.Kind.ToString().ToLowerInvariant());
        foreach (var f in finds) { var t = LandThing.Make(f, world.Look, R); AddChild(t); Things.Add(t); var q = t; t.Use.Used = () => _ = Take(q); }
        _floor = new LandFloor(); AddChild(_floor); _floor.Start(R); _floor.Keep(new[] { Vector3.Zero }, 60, true); Fx = new LandFx { Visit = this, World = world }; AddChild(Fx); AddChild(new LandTorch { Name = "Torch", Visit = this }); Crew = new LandCrew { Visit = this }; AddChild(Crew); Crew.Start(o);
        Sight = new LandHud { Run = Run, Feet = () => Feet, Yaw = () => N.Look.X, Shown = 0, Map = LandMap.Draw(R, world.Kind) }; Hud.I.AddChild(Sight); Hands(); AddChild(new LandSounds { World = world, Craft = craft, Ear = () => Noah.I != null ? Noah.I.Eye.GlobalPosition : Vector3.Zero, Roof = () => _covered });
    }

    /// <summary>The ramp is down and he is free to go. Ends when he is home or has fallen.</summary>
    public Task<LandTale> Play()
    {
        var n = N; _g0 = n.Gravity; _w0 = n.WalkSpeed; _h0 = n.HurrySpeed; _snap0 = n.StepSnap; _floor0 = n.FloorKind; n.StepSnap = 0.45f; n.Off = Noah.Far; n.CanMove = n.CanLook = n.CanUse = true; _was = Feet; _live = true; Sight.Shown = 1; Craft.Seat.Used = () => _ = Leave(); Craft.Seat.Enabled = true; return _done.Task;
    }
    void Restore() { if (_g0 <= 0 || Noah.I is not { } n || !IsInstanceValid(n)) return; n.Gravity = _g0; n.WalkSpeed = _w0; n.HurrySpeed = _h0; n.StepSnap = _snap0; n.FloorKind = _floor0; n.Off = Noah.Near; n.Push = Vector3.Zero; n.Tremor = 0; n.Steady = 1; n.Body.Strain = 0; n.Body.Hold(true, null); _job = null; Arms(false); }

    // ------------------------------------------------ feet
    public override void _PhysicsProcess(double delta)
    {
        if (Run == null || Noah.I == null) return; float d = (float)delta; var keep = new List<Vector3> { _live ? Feet : Vector3.Zero }; _floor.Keep(keep); if (!_live) return; var n = N; var f = Feet; var flat = new Vector3(n.Velocity.X, 0, n.Velocity.Z);
        // still water and the sea, over his feet
        float sea = World.Look.HasSea ? World.SeaNow : -1000, ground = R.Near(f.X, f.Z), top = Mathf.Max(ground < sea ? sea : -1000, R.Pool(f.X, f.Z) ?? -1000); _wade = Craft.Aboard(f) ? 0 : Mathf.Max(0, top - f.Y); bool aboard = Craft.Aboard(f);
        float slow = Mathf.Lerp(1, 0.42f, Mathf.Clamp(_wade / 1.2f, 0, 1)) * Run.Pace, hill = aboard ? 0 : Mathf.Max(0, R.Grade(f.X, f.Z, 0.6f) is var (gx, gz) && flat.LengthSquared() > 0.01f ? (gx * flat.X + gz * flat.Z) / flat.Length() : 0); slow *= 1 - 0.42f * Mathf.Clamp((hill - 0.25f) / 0.8f, 0, 1);
        n.Gravity = Run.W.Gravity; n.WalkSpeed = D.Walk.Speed * slow; n.HurrySpeed = D.Walk.Hurry * slow; var push = Vector3.Zero;
        // jets: a short hard push, then they have to fill again
        bool want = LandKeys.Jets && n.HasControl && !_busy && !aboard; bool jet = want && _throwT <= 0 && (_jet || Run.Jet > 0.3f) && Run.Burn(d); if (jet) { push.Y = Run.W.Gravity + D.Jets.Push; if (flat.LengthSquared() > 0.2f) push += flat.Normalized() * D.Jets.Forward; } if (jet != _jet) Fx.Jet(jet); _jet = jet;
        // the wind leans on him, deep water turns him back, and so does the edge of what the lander can see
        if (n.Airborne) push += new Vector3(World.Look.WindWay.X, 0, World.Look.WindWay.Y) * 2.2f * Mathf.Max(0, Run.Wind - 0.5f);
        if (_wade > 1.25f) { var (sx, sz) = R.Grade(f.X, f.Z, 3); var up = new Vector3(sx, 0, sz); if (up.LengthSquared() > 1e-5f) push += up.Normalized() * 26 * Mathf.Min(1.4f, _wade - 1.1f); }
        float far = new Vector2(f.X, f.Z).Length(); _out = Mathf.Clamp((far - D.Walk.Limit) / 12, 0, 1.6f); if (_out > 0) push += new Vector3(-f.X, 0, -f.Z).Normalized() * 24 * _out; if (R.Fire && !aboard) Hot(d, f, ref push); n.Push = push;
        // a knee-high step does not stop him
        if (n.HasControl && n.IsOnWall() && flat.Length() < 0.6f * n.WalkSpeed) { var i = n.Drive ?? Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")); if (i.Length() > 0.3f) { var way = (new Basis(Vector3.Up, n.Look.X) * new Vector3(i.X, 0, i.Y)).Normalized(); var t = n.GlobalTransform; if (!n.TestMove(t, new Vector3(0, 0.62f, 0)) && !n.TestMove(t.Translated(new Vector3(0, 0.62f, 0)), way * 0.22f)) { n.GlobalPosition += new Vector3(0, 2.6f * d, 0) + way * 0.5f * d; _climb = 0.2f; } } } _climb -= d;
        // how hard he comes down
        if (n.Airborne) _fall = Mathf.Max(_fall, -n.Velocity.Y); else if (_fall > 0) { if (_wade < 0.6f) { Run.Drop_(_fall); if (_fall > 4) { Fx.Land(_fall); } } _fall = 0; }
        if ((_look -= d) < 0) { _look = 0.25f; var o = f + new Vector3(0, 1.5f, 0); _covered = !aboard && Hits(o, o + new Vector3(0, 15, 0)) && Hits(o, o + new Vector3(5, 12, 3)); }
        if (f.Y < ground - 3) { Shot.I?.Log($"PROBLEM [land] he fell through the ground at {f:0.0}"); n.Place(new Vector3(f.X, ground + 0.4f, f.Z), Mathf.RadToDeg(n.Look.X), Mathf.RadToDeg(n.Look.Y)); }
    }
    /// <summary>He likes to be seen from behind: in the cabin that waits, and goes on where he left it once he is out.</summary>
    public bool Outside { get => _after || Noah.I is { Behind: true }; set => _after = value; }
    bool _after; float _throwT, _burn = 9; Vector3 _throw;
    /// <summary>On the running rock the suit throws him off by itself, in one arc to the nearest ground that will hold him. It costs him, but never everything.</summary>
    void Hot(float d, Vector3 f, ref Vector3 push)
    {
        _burn += d; if (_throwT > 0) { _throwT -= d; push = _throw; if (_throwT <= 0) Fx.Jet(false); return; } if (_wade <= 0.02f || _burn < 0.4f) return;
        _burn = 0; Run.Scald(D.Body.Lava); Fx.Hurt(0.34f); Sight.Hurt(); LandTalk.Any("ld_burnt"); Sfx.I.Play("land_spit", -3, 0.8f); if (Ground_(f) is not { } to) { push.Y = Run.W.Gravity * 3; return; }
        const float A = 0.16f; float g = Run.W.Gravity, top = 1.1f; var way = (to - f) with { Y = 0 }; float far = way.Length(); way /= Mathf.Max(far, 0.01f); for (float r = 0.5f; r < far; r += 0.5f) top = Mathf.Max(top, R.Near(f.X + way.X * r, f.Z + way.Z * r) - f.Y + 0.7f); top = Mathf.Max(top, to.Y - f.Y + 0.9f); float up = Mathf.Sqrt(2 * g * top), T = up / g + Mathf.Sqrt(2 * Mathf.Max(0.2f, top - (to.Y - f.Y)) / g); var v = way * (far / T * (1 + 0.40f * T)); var had = N.Velocity; _throw = new Vector3((v.X - had.X) / A, (up - Mathf.Max(had.Y, -0.5f)) / A + g, (v.Z - had.Z) / A); _throwT = A; push = _throw; Fx.Jet(true); Sfx.I.Play("land_jet", -4);
    }
    /// <summary>The nearest place that is neither hot nor steep, a wall counted as a longer way.</summary>
    Vector3? Ground_(Vector3 f)
    {
        Vector3? best = null; float least = 1e9f; for (int i = 0; i < 32; i++) { float a = i * Mathf.Tau / 32, c = Mathf.Cos(a), s = Mathf.Sin(a); for (float r = 1; r < 22; r += 0.75f) { float x = f.X + c * r, z = f.Z + s * r; if (R.Pool(x, z) != null || R.Pool(x + c * 0.9f, z + s * 0.9f) != null) continue; var (gx, gz) = R.Grade(x, z, 0.8f); if (gx * gx + gz * gz > 0.5f) continue; float y = R.Near(x, z), cost = r + Mathf.Max(0, y - f.Y) * 1.5f; if (cost < least) { least = cost; best = new Vector3(x, y, z); } break; } } return best;
    }
    bool Hits(Vector3 a, Vector3 b) => GetWorld3D().DirectSpaceState.IntersectRay(new PhysicsRayQueryParameters3D { From = a, To = b, CollisionMask = 1 }).Count > 0;
    /// <summary>What he stands on, for the sound of his steps.</summary>
    string Underfoot(Vector3 f)
    {
        if (Craft.Aboard(f)) return "metal"; if (_wade > 0.06f) return "water"; if (World.Ice is { } ic) return ic.OnGlass(f) ? "glass" : "ice"; if (World.Burning) return R.Covered(1, f.X, f.Z) > 0.5f || Mathf.Abs(f.Y - R.Near(f.X, f.Z)) > 0.45f ? "glass" : "ash"; if (Mathf.Abs(f.Y - R.Near(f.X, f.Z)) > 0.45f) return "stone"; return R.Covered(3, f.X, f.Z) > 0.55f ? "stone" : R.Covered(2, f.X, f.Z) > 0.5f ? "sand" : R.Covered(0, f.X, f.Z) > 0.42f ? "moss" : "stone";
    }

    // ------------------------------------------------ every frame
    public override void _Process(double delta)
    {
        // the cabin is too small to look at him from behind: that waits until he is out again
        if (Noah.I is { } nb && Craft != null) { bool cab = Craft.Aboard(nb.GlobalPosition); if (cab && nb.Behind) { nb.Behind = false; _after = true; } else if (_after && !cab && nb.HasControl && nb.GlobalPosition.DistanceTo(Craft.Door) > 1.2f) { nb.Behind = true; _after = false; } }
        if (!_live || Run == null) return; float d = Mathf.Min((float)delta, 0.1f); var n = N; var f = Feet; bool aboard = Craft.Aboard(f); float speed = new Vector2(n.Velocity.X, n.Velocity.Z).Length();
        _s = new LandSense { X = f.X, Y = f.Y, Z = f.Z, Speed = speed, Aboard = aboard, Sheltered = _covered, Wade = _wade, Loud = Mathf.Clamp((speed > 3 ? 0.45f : 0.1f) + (_up > 0.5f ? 0.4f : 0) + (_jet ? 0.8f : 0), 0, 1) }; Run.Step(d, _s); Hear(); Weather(d); n.FloorKind = Underfoot(f); n.Body.Strain = Run.Strain; World.Look.Feet = f; World.Look.HasFeet = 1;
        Work(d); Words(d, f, aboard); Fx.Step(d, f); n.Tremor = Fx.Shake; if (Run.End is { } e && _live) { _live = false; _ = Over(e); }
    }

    void Weather(float d)
    {
        var L = World.Look; float k = 1 - Mathf.Exp(-d * 0.8f); L.Storm = Mathf.Lerp(L.Storm, Run.Storm, k); L.Wind = Mathf.Lerp(L.Wind, Run.Wind, k); L.Cover = Mathf.Lerp(L.Cover, 0.42f + 0.5f * Run.Storm, k); L.Rain = Mathf.Lerp(L.Rain, Run.Rain, k); L.Murk = Mathf.Lerp(L.Murk, Run.Murk, k); L.Dark = Mathf.Lerp(L.Dark, Run.Dark, k); L.Chill = Mathf.Lerp(L.Chill, Run.Chill, k); World.TideNow = Mathf.Lerp(World.TideNow, Run.Tide, k * 0.5f); World.Worry = Mathf.Lerp(World.Worry, Run.Danger, k); World.Sunk = Relief.Ease(0.10f, 0.96f, Run.Danger); World.Front = Run.Of(Hazard.Storm) != null || World.Burning ? Relief.Ease(0.10f, Run.W.Worse + 0.06f, Run.Danger) : 0.35f * Run.Danger;
    }

    /// <summary>What the rules have to say.</summary>
    void Hear()
    {
        while (Run.Notes.TryDequeue(out var a)) switch (a.What)
            {
                case "stage": Stage_((LandStage)a.Id); break;
                case "met": if (!LandTalk.Any("ld_met_" + ((Hazard)a.Id).ToString().ToLowerInvariant(), true, true)) LandTalk.Any("ld_again", true); break;
                case "hurt": Sight.Hurt(); Fx.Hurt(Mathf.Clamp(float.TryParse(a.Text, out var q) ? q : a.X, 0.05f, 0.5f)); break;
                case "landed": Sight.Hurt(); Fx.Hurt(0.12f); LandTalk.Any("ld_landed"); break;
                case "sting": Sight.Hurt(); Fx.Hurt(0.14f); LandTalk.Any("ld_sting", true); break;
                case "body": Fx.Body(a.Id); LandTalk.Any("ld_body" + a.Id, true); break; case "mend": if (a.Id == 0) LandTalk.Any("ld_mended"); break;
                case "jet_empty": Sfx.I.Play("land_jet_empty", -10); break; case "full_now": LandTalk.Any("ld_full"); break; case "read": break; case "place": break; case "end": break;
                default: if (a.What.StartsWith("warn_")) { var k = Run.Strikes.Find(s => s.Id == a.Id); if (k != null) { Fx.Coming(k); Sight.Warn(); if (Run.Body < 0.99f || Run.Danger < 0.8f) LandTalk.Any("ld_" + a.What); } } else if (a.What.StartsWith("hit_")) { var k = Run.Strikes.Find(s => s.Id == a.Id); if (k != null) Fx.Strike(k); } break;
            }
    }

    void Stage_(LandStage s)
    {
        string w = World.Kind.ToString().ToLowerInvariant(); switch (s) { case LandStage.Turning: LandTalk.Any($"ld_turn_{w}", true); break; case LandStage.Warning: LandTalk.Any($"ld_warn_{w}", true); Sfx.I.Play("land_warn", -4); Sight.Warn(); break; case LandStage.Worse: LandTalk.Any($"ld_worse_{w}", true); Sfx.I.Play("land_warn", 0, 1.12f); Sight.Warn(); Crew.Home(); break; case LandStage.Last: LandTalk.Any("ld_last", true); Sfx.I.Play("land_warn", 2, 1.26f); Sight.Warn(); break; case LandStage.Over: LandTalk.Any("ld_over", true); Sfx.I.Play("land_warn", 3, 1.4f); Sight.Warn(); break; }
    }

    // ------------------------------------------------ words: where he is, what is worth doing
    float _wayAt, _wayLong; Task? _wayJob; bool _go; /// <summary>Seconds it would take him to get back from here.</summary>
    public float Need { get; private set; }
    float _idle; string _here = ""; float _name; readonly HashSet<string> _been = new();
    void Words(float d, Vector3 f, bool aboard)
    {
        // a place gives its name when he comes to it
        if ((_name -= d) < 0) { _name = 0.5f; string here = ""; foreach (var p in Places) if (new Vector2(p.X - f.X, p.Z - f.Z).Length() < p.Round + 9) { here = p.Id; if (_been.Add(p.Id)) { Hud.I.Toast(p.Name, 5); Sfx.I.Play("land_place", -10); LandTalk.Any("ld_at_" + p.Id, false, true); } } _here = here; }
        if (_out > 0.2f) { Hud.I.Toast("The lander loses you beyond this line. Turn back.", 2); }
        if (Run.Time > 14 && !aboard && !Say.I.Busy && LandTalk.Quiet > 2.5) LandTalk.Once("ld_clock", true);   // once in a game: what the line at the top is
        if (_wade > 1.15f) LandTalk.Once("ld_deep");
        if (World.Ice is { Met: true } && _been.Add("deepone")) { LandTalk.Now("ld_deepone"); Run.LearnPlace("deepone", 2.4); }
        var (head, sub) = Run.Stage switch { >= LandStage.Over => ("Get aboard", "It lifts with you or without you"), LandStage.Last => ("Get back to the lander", "It cannot stand here much longer"), LandStage.Worse => ("Get back to the lander", "What you carry counts only if it gets home"), _ => (Run.Carried.Count + Run.Safe.Count == 0 ? "Find something worth carrying home" : Run.Full ? "All six are full. Hand them to the team, or take them home" : "Fill the six carriers, or go home with what you have", Run.Safe.Count > 0 ? $"{Run.Safe.Count} with the team, safe" : "") };
        if (_go && Run.Stage < LandStage.Last) (head, sub) = ("Get back to the lander", "Follow the lamps, or the light over it"); else if (Crew.Asking is { } ask && Run.Stage < LandStage.Worse) { head = ask.Head; sub = ask.Sub; } if (aboard && Run.Time > 20) { head = "Lift off when you are ready"; sub = Run.Carried.Count > 0 ? $"{Run.Carried.Count} aboard" : ""; } LandSign.Goal(head, sub);
        // the way home from here in seconds, at a run, with a little to spare
        if ((_wayAt -= d) < 0 && _wayJob is not { IsCompleted: false }) { _wayAt = 1.2f; float x = f.X, z = f.Z; _wayJob = Task.Run(() => { var w = Way.Find(x, z, 0, 9); float l = 0; float px = x, pz = z; foreach (var (a, b) in w) { l += MathF.Sqrt((a - px) * (a - px) + (b - pz) * (b - pz)); px = a; pz = b; } _wayLong = w.Count == 0 ? MathF.Sqrt(x * x + z * z) * 1.3f : l; }); }
        Need = aboard ? 0 : 7 + _wayLong / Mathf.Max(0.8f, D.Walk.Hurry * Run.Pace * 0.86f); Sight.Need = Need; float spare = (float)((Run.W.Worse - Run.Danger) * Run.Long) - Need; Sight.Spare = spare; bool go = !aboard && (spare < 0 || Run.Stage >= LandStage.Worse); if (go && !_go) { Sfx.I.Play("land_warn", -8, 0.9f); Sight.Warn(); } _go = go; Sight.Go = go; World.Lamps.Calling = go ? 1 : spare < 70 ? 0.45f : 0; Craft.Beacon = go ? 2 : Run.Stage >= LandStage.Warning ? 1 : 0;
        bool still = _marks.Count == 0; /* he has not called with the scanner yet */ if (still && Run.Time > 48 && !aboard && !Say.I.Busy && LandTalk.Quiet > 3) LandTalk.Once("ld_scanner", true); LandSign.Hint(go || _busy || aboard && Run.Time > 20 ? "" : Tip(f));
        if (Run.Carried.Count > 0 && !LandDid.Yet("hand") && !aboard && !go && !Say.I.Busy && LandTalk.Quiet > 3 && Crew.Nearest(f) < 26) LandTalk.Once("ld_team", true);
        Sight.Shown = aboard && Run.Time < 2 ? 0 : 1; _idle += d; if (_idle > 26 && !Say.I.Busy && LandTalk.Quiet > 24 && Run.Stage < LandStage.Worse) { _idle = 0; LandTalk.Any("ld_idle_" + World.Kind.ToString().ToLowerInvariant()); }
    }

    /// <summary>One line in the corner: what he has not done yet in this game, when he could do it. Once he has done it, it never comes back.</summary>
    string Tip(Vector3 f)
    {
        string jets = LandDid.Yet("jets") || Run.Time > 240 ? "" : "     [confirm]  jets"; if (Run.Jet < 0.9f) LandDid.Now("jets"); if (N.Behind) LandDid.Now("behind");
        if (!LandDid.Yet("call")) return Pads.Both("Right mouse  raise the scanner" + jets, "Hold [grab_alt]  raise the scanner" + jets); if (!LandDid.Yet("read") && Run.Time < 400) return "Keep the scanner on a thing to read it" + jets; if (Run.Full) return "[alt]  put down what is worth least";
        if (Run.Carried.Count > 0 && !LandDid.Yet("hand") && Crew.Nearest(f) < 26) return "[use] at one of the team  hand over what you carry"; if (_here != "" && !LandDid.Yet("place") && !Run.Read.Contains(_here)) return "Keep the scanner on this place to record it"; return jets != "" ? "[confirm]  jets" : !LandDid.Yet("behind") && Run.Time < 120 ? "[behind]  over his shoulder" : "";
    }

    // ------------------------------------------------ the end of it
    bool _asking;
    async Task Leave()
    {
        if (_asking || !_live) return; _asking = true; if (Run.Stage < LandStage.Worse && Run.Time > 5 && !LandKeys.Auto) { N.CanLook = N.CanMove = false; int a = await Choose.Ask("Lift off?", new("Lift off", Run.Carried.Count > 0 ? $"{Run.Carried.Count} in the carriers{(Run.Safe.Count > 0 ? $", {Run.Safe.Count} with the team" : "")}." : "With empty carriers."), new("Not yet", "There is still time out there.")); N.CanLook = N.CanMove = true; if (a != 0) { _asking = false; return; } }
        Run.Leave(); _asking = false;
    }
    async Task Over(LandEnd e)
    {
        Craft.Seat.Enabled = false; Sight.Shown = 0; LandSign.Hint(""); World.Lamps.Calling = 0; Craft.Beacon = 0; LandSign.Goal(""); LandSign.NoAsk(); Raise(false); N.Push = Vector3.Zero;
        if (e == LandEnd.Fell) { Falling = true; N.CanMove = N.CanUse = false; Fx.Fall(); LandTalk.Any("ld_fell", true); await Wait(4.2f); }
        Restore(); _done.TrySetResult(Run.Tale(Things.Where(t => !t.Spot.Gone).Select(t => t.Spot.Find)));
    }
    public async Task Wait(float s) { while (s > 0 && IsInsideTree()) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); s -= LandTime.Of(this); } }
}

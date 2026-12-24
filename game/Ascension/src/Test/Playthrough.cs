using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Plays the expedition by itself, on foot and through the same controls as a person, and writes down what goes wrong.
///   -- --scene scenes/ark.tscn --play 1 [--stage Cruise] [--until Survey] [--speed 6] [--caps 1] [--shots 12] [--behind 1] [--pad 1]
/// With --pad 1 everything he does goes through a made-up controller (<see cref="FakePad"/>): sticks, buttons and nothing else.
/// </summary>
public partial class Playthrough : Node
{
    static Noah N => Noah.I; static Helm H => GlassBridge.I!.Helm; static Ark A => Ark.I!; float _speed; double _clock; Stage _was = (Stage)(-1); bool _caps; int _stuck; string _until = ""; ulong _t0;

    public override void _Ready()
    {
        _speed = (float)Shot.F(Shot.I.Arg("speed", "6")); Engine.TimeScale = _speed; Engine.MaxPhysicsStepsPerFrame = 32; Say.Haste = _speed; _caps = Shot.I.Arg("caps", "1") != "0"; _until = Shot.I.Arg("until"); _t0 = Time.GetTicksMsec(); Say.I.Clear(); Go(); if (Shot.I.Arg("shots") is { Length: > 0 } e) Pictures(Shot.F(e));
    }
    /// <summary>--shots 12: a picture every so many seconds of the game, with the place he is in.</summary>
    async void Pictures(double every)
    {
        try { while (true) { double t = 0; while (t < every) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) return; t += GetProcessDeltaTime(); } await Drive.Cap(this, $"{Game.I.Stage}_{A.Here}{(N.HasControl ? "" : "_x")}"); } } catch (Exception) { }
    }
    public override void _ExitTree() { Engine.TimeScale = 1; Say.Haste = 1; }
    void Log(string s) { Shot.I.Log($"[play {(Time.GetTicksMsec() - _t0) / 1000.0:0.0}s day {Game.I.S.Clock.Days:0}] {s}"); Shot.I.SaveLog("res://captures/live.png"); }
    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); float d = (float)GetProcessDeltaTime(); _clock += d; return d; }
    async Task Wait(double s) { double t = 0; while (t < s) t += await Frame(); }
    async Task<bool> Until(Func<bool> f, double max, string what) { double t = 0; while (!f()) { t += await Frame(); if (t > max) { Log($"PROBLEM: waited {max:0}s for {what}, at {A.Here}, stage {Game.I.Stage}"); return false; } } return true; }
    Task Cap(string name) => _caps ? Drive.Cap(this, name) : Task.CompletedTask;

    async void Go()
    {
        try
        {
            await Until(() => A.Here != "", 20, "Noah to be somewhere"); await Wait(1.5);
            if (Shot.I.Arg("job") is { Length: > 0 } one) { await OneJob(one); goto done; }
            while (true)
            {
                var s = Game.I.Stage; if (s != _was) { Log($"STAGE {s}{Kept(s)}"); if (DisplayServer.GetName() != "headless") Log($"video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB; {DiskCheck.Memory()}"); _was = s; } if (_until != "" && s.ToString() == _until) break;
                switch (s)
                {
                    case Stage.Prologue: case Stage.Waking: await Wake(); break;
                    case Stage.FirstWalk: await WalkTo("glass_bridge"); await Cap("bridge"); await Until(() => Game.I.Stage != s, 90, "the bridge talk"); break;
                    case Stage.Listen: await Listen(); break;
                    case Stage.Plot: await Plot(); break;
                    case Stage.Launch: await Chair(); await Press(s, 40); break;
                    case Stage.Cruise: await Cruise(); break;
                    case Stage.Braking: await Chair(); await Press(s, 40); break;
                    case Stage.AtGate: await Chair(); await Cap("gate"); await Press(s, 40); break;
                    case Stage.Crossing: case Stage.ReturnCrossing: for (int i = 0; i < 12 && Game.I.Stage == s; i++) { await Wait(3.7); await Cap(s == Stage.Crossing ? "cross" : "return"); } await Until(() => Game.I.Stage != s, 40, "the crossing"); break;
                    case Stage.Arrival: await Cap("arrival"); await Until(() => Game.I.Stage != s, 60, "arrival"); break;
                    case Stage.Survey: await Survey(); break;
                    case Stage.Recall: await Chair(); await Press(s, 60); break;
                    case Stage.Homeward: await Cruise(s); break;
                    case Stage.Home: await Until(() => A.Goal != "" || Game.I.Stage != s, 40, "Atlas at home"); if (H.Seated) await Stand(); await WalkTo("grove"); await Until(() => Game.I.Stage != s, 10, "the Grove"); break;
                    case Stage.Grove: await Grove(); break;
                    default: await Wait(3); await Cap("free"); goto done;
                }
                await Frame();
            }
            done:
            Log($"PLAYED THROUGH to {Game.I.Stage}, {N.Walked:0} m on foot, stuck {_stuck} times, {Performance.GetMonitor(Performance.Monitor.TimeFps):0} fps now");
        }
        catch (OperationCanceledException) { return; }
        catch (Exception e) { Log($"PROBLEM: the player crashed: {e}"); }
        Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }

    /// <summary>Keep the save made at each stage, and check that nothing is lost when it is read back.</summary>
    static string Kept(Stage s)
    {
        if (s == Stage.Waking) return ""; Game.I.Save(); var p = Game.SaveFile; if (p == null) return ", PROBLEM: no save"; var a = File.ReadAllText(p); File.WriteAllText(ProjectSettings.GlobalizePath($"user://snap_{s}.json"), a); var b = Game.Again(a);
        if (a == b) return $", save ok ({a.Length / 1024} KB)"; var x = a.Split('\n'); var y = b.Split('\n'); int i = 0; while (i < x.Length && i < y.Length && x[i] == y[i]) i++; return $", PROBLEM: the save changes when read back at line {i}: {x.ElementAtOrDefault(i)?.Trim()} / {y.ElementAtOrDefault(i)?.Trim()}";
    }

    // ---------------------------------------------------------------- walking
    List<Vector3> Along(string key, Vector3 from)
    {
        var s = Ark.Map.First(x => x.Key == key); var m = A.Places[key]; var xf = m.GlobalTransform; var l = new List<Vector3>();
        if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var pts)) foreach (var q in pts.EnumerateArray()) l.Add(xf * new Vector3((float)q[0].GetDouble(), 0, (float)q[1].GetDouble())); else if (s.Id == "node") l.Add(s.At); else if (key == "glass_bridge") l.Add(xf * new Vector3(0, 0, -0.6f)); else if (key == "waking_pod") l.Add(xf * new Vector3(0, 0, -0.6f)); else l.Add(s.At);
        if (key == "cabin") { l.Clear(); l.Add(xf * new Vector3(-0.35f, 0, 7)); l.Add(xf * new Vector3(-2.6f, 0, 7)); l.Add(xf * new Vector3(-5.2f, 0, 6.6f)); }
        if (l.Count > 1 && l[^1].DistanceTo(from) < l[0].DistanceTo(from)) l.Reverse(); return l;
    }
    static int Near(List<Vector3> l, Vector3 p) { int n = 0; for (int k = 1; k < l.Count; k++) if (l[k].DistanceTo(p) < l[n].DistanceTo(p)) n = k; return n; }
    static List<Vector3> Fine(List<Vector3> l) { var o = new List<Vector3>(); for (int i = 0; i < l.Count; i++) { if (i > 0) { int n = Math.Max(1, (int)Mathf.Ceil(l[i].DistanceTo(l[i - 1]))); for (int k = 1; k < n; k++) o.Add(l[i - 1].Lerp(l[i], k / (float)n)); } o.Add(l[i]); } return o; }
    /// <summary>Walk to a place, or to a spot inside it.</summary>
    async Task WalkTo(string place, Vector3? spot = null)
    {
        if (A.Here == "crown" && place != "crown") { await Use(A.Places["crown"], "lift"); await Until(() => A.Here == "approach" && N.CanMove, 20, "the lift down"); }
        var route = Ark.Route(A.Here, place); if (route.Count == 0) { Log($"PROBLEM: no way from {A.Here} to {place}"); return; } var pts = new List<Vector3>(); var at = N.GlobalPosition;
        // each stop's path is followed from where he comes in to where he leaves, which may be a door half way along it
        for (int i = 0; i < route.Count; i++)
        {
            var seg = Fine(Along(route[i], at)); if (seg.Count == 0) continue; int a = Near(seg, at), b;
            if (i < route.Count - 1) { var next = Fine(Along(route[i + 1], seg[a])); b = 0; float best = 1e9f; for (int k = 0; k < seg.Count; k++) { float d = next.Count == 0 ? 0 : seg[k].DistanceTo(next[Near(next, seg[k])]); if (d < best - 0.01f) { best = d; b = k; } } }
            else b = spot is { } sp ? Near(seg, sp) : seg.Count > 2 ? seg.Count / 2 : seg.Count - 1;
            for (int k = a; ; k += Math.Sign(b - a)) { if (i > 0 || k != a) pts.Add(seg[k]); if (k == b) break; } if (pts.Count > 0) at = pts[^1];
        }
        if (spot is { } s2) pts.Add(s2); foreach (var p in pts) await Step(p); N.Drive = null; N.DriveHurry = false; if (_pad) FakePad.Rest();
    }
    /// <summary>The same walk with a controller: the left stick goes where the way goes, the right one turns him to it, and the left one pressed makes him hurry.</summary>
    async Task PadStep(Vector3 to)
    {
        double t = 0, still = 0; var last = N.GlobalPosition; while (true)
        {
            float d = await Frame(); t += d; var v = to - N.GlobalPosition; v.Y = 0; float far = v.Length(); if (far < 0.36f) return; FakePad.Turn(Mathf.Atan2(-v.X, -v.Z), -0.06f, d); var rel = new Basis(Vector3.Up, -N.Look.X) * (v / far); FakePad.Left(new Vector2(rel.X, rel.Z)); FakePad.Button(JoyButton.LeftStick, N.HasControl && !Pads.Hurry && Shot.I.Arg("pace") != "walk" && t % 0.6 > 0.3);
            if (!N.HasControl) { still = 0; continue; } still = N.GlobalPosition.DistanceTo(last) < 0.25f * d ? still + d : 0; last = N.GlobalPosition; if (still > 1.6) { _stuck++; Log($"STUCK in {A.Here} at {A.Places[A.Here].GlobalTransform.AffineInverse() * N.GlobalPosition:0.00} going to {to:0.00}, stick {rel.X:0.00} {rel.Z:0.00}"); N.GlobalPosition = to + new Vector3(0, 0.02f, 0); N.ResetPhysicsInterpolation(); return; }
        }
    }
    bool _pad = FakePad.On;
    Task Button(JoyButton b) => FakePad.Press(this, b);
    async Task Step(Vector3 to)
    {
        if (_pad) { await PadStep(to); return; } double t = 0; var last = N.GlobalPosition; double still = 0; N.DriveHurry = Shot.I.Arg("pace") != "walk";
        while (true)
        {
            float d = await Frame(); t += d; var v = to - N.GlobalPosition; v.Y = 0; if (v.Length() < 0.34f) return; float yaw = Mathf.Atan2(-v.X, -v.Z); N.Look = new Vector2(Mathf.LerpAngle(N.Look.X, yaw, 1 - Mathf.Exp(-d * 14)), -0.06f); N.Drive = new Vector2(0, -1);
            if (!N.HasControl) { still = 0; continue; } still = N.GlobalPosition.DistanceTo(last) < 0.25f * d ? still + d : 0; last = N.GlobalPosition;
            if (still > 1.6) { _stuck++; Log($"STUCK in {A.Here} at {A.Places[A.Here].GlobalTransform.AffineInverse() * N.GlobalPosition:0.00} going to {to:0.00}"); N.GlobalPosition = to + new Vector3(0, 0.02f, 0); N.ResetPhysicsInterpolation(); return; }
        }
    }
    async Task<bool> Use(ArkModule m, string name)
    {
        var u = UsePoint.All.FirstOrDefault(x => m.IsAncestorOf(x) && x.Name == "use_" + name) ?? m.GetNodeOrNull<UsePoint>("use_" + name); if (u == null) { Log($"PROBLEM: {m.Name} has no use_{name}"); return false; }
        await WalkTo(m.Name, u.GlobalPosition); double t = 0;
        if (_pad)
        {
            for (int i = 0; i < 6; i++)
            {
                while (N.Aimed != u) { float d = await Frame(); t += d; var v = (u.Hand?.Origin ?? u.GlobalPosition + new Vector3(0, 1.2f, 0)) - N.Eye.GlobalPosition; FakePad.Turn(Mathf.Atan2(-v.X, -v.Z), Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), d); if (t > 8) { FakePad.Rest(); Log($"PROBLEM: cannot aim at {m.Name}/use_{name} with the stick: {v.Length():0.0} m away, available {u.Available}, control {N.HasControl}, aimed at {N.Aimed?.Name}"); return false; } }
                FakePad.Rest(); int was = N.Uses; await Button(JoyButton.A); if (N.Uses > was) return true;
            }
            Log($"PROBLEM: A does not take use_{name}"); return false;
        }
        while (N.Aimed != u) { float d = await Frame(); t += d; var v = (u.Hand?.Origin ?? u.GlobalPosition + new Vector3(0, 1.2f, 0)) - N.Eye.GlobalPosition; N.Look = new Vector2(Mathf.LerpAngle(N.Look.X, Mathf.Atan2(-v.X, -v.Z), 1 - Mathf.Exp(-d * 10)), Mathf.Lerp(N.Look.Y, Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), 1 - Mathf.Exp(-d * 10))); if (t > 5) { Log($"PROBLEM: cannot aim at {m.Name}/use_{name}: {v.Length():0.0} m away, available {u.Available}, control {N.HasControl}, aimed at {N.Aimed?.Name}"); return false; } }
        for (int i = 0; i < 40; i++) { if (N.Aimed == u && N.UseNow()) return true; float d = await Frame(); var v = (u.Hand?.Origin ?? u.GlobalPosition + new Vector3(0, 1.2f, 0)) - N.Eye.GlobalPosition; N.Look = new Vector2(Mathf.Atan2(-v.X, -v.Z), Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length())); } Log($"PROBLEM: use_{name} would not take"); return false;
    }

    // ---------------------------------------------------------------- the parts of the story
    async Task Wake() { int n = 0; while (Game.I.Stage == Stage.Waking) { await Wait(0.5); if (n++ == 14 || n == 60 || n == 120) await Cap("waking"); if (_pad) await Button(JoyButton.A); else PodEyes.I?.UseNow(); if (n > 900) { Log("PROBLEM: still waking"); return; } } }
    async Task Listen()
    {
        if (A.Here != "crown") { await Until(() => Crown.I!.Station.Allowed, 10, "the ear to be wanted"); await Use(A.Places["approach"], "lift"); await Until(() => A.Here == "crown" && N.CanMove, 20, "the lift up"); } await Cap("crown"); await Use(A.Places["crown"], "ear"); var st = Crown.I!.Station; double t = 0; int c = 0;
        while (st.Now != ListenStation.Step.Off || !st.Active) { float d = await Frame(); t += d; if (_pad) await Sticks(st); else st.Help(d); if (t > 6 && c == 0) { c = 1; await Cap("listen"); } if (st.Now == ListenStation.Step.Match && c == 1) { await Wait(1.5); c = 2; await Cap("match"); } if (st.Now == ListenStation.Step.Name && c == 2 && st.NameT > 6) { c = 3; await Cap("name"); } if (st.Now == ListenStation.Step.Name && st.NameT > 7) { if (_pad) await Button(JoyButton.A); else st.UseNow(); } if (t > 120) { Log("PROBLEM: listening never ended"); break; } if (Game.I.Stage != Stage.Listen) break; }
        await Until(() => Game.I.Stage != Stage.Listen && !st.Active, 20, "the reading to close");
    }
    /// <summary>The ear by hand: steer back to the gate, then slide the lines until they lie on each other.</summary>
    async Task Sticks(ListenStation st)
    {
        await Task.CompletedTask; if (st.Now == ListenStation.Step.Gather && st.GateOnScreen is { } g) { var v = (g - GetViewport().GetVisibleRect().Size / 2) / 130; FakePad.Left(v.LimitLength(1)); }
        else if (st.Now == ListenStation.Step.Match) { float off = st.Shift - st.Slide; FakePad.Left(new Vector2(Mathf.Abs(off) < 0.5f ? 0 : Mathf.Sign(off) * Mathf.Clamp(Mathf.Abs(off) / 14, 0.36f, 1), 0)); } else FakePad.Rest();
    }
    async Task Chair() { if (H.Settled) return; if (!H.Seated) await Use(A.Places["glass_bridge"], "chair"); await Until(() => H.Settled, 40, "the chair to reach the glass"); }
    async Task Stand() { await Until(() => !H.Strapped, 60, "the straps"); if (_pad) for (int i = 0; i < 8 && H.Settled; i++) { await Button(JoyButton.B); await Wait(0.5); } else H.Rise(); await Until(() => !H.Seated && N.HasControl, 30, "standing up"); }
    async Task Press(Stage s, double max) { double t = 0; while (Game.I.Stage == s) { t += await Frame(); if ((int)(t * 2) != (int)((t - 0.02) * 2)) { if (_pad) await Button(JoyButton.A); else H.UseNow(); } if (H.Strapped) { await Wait(16); await Cap(s.ToString().ToLowerInvariant()); await Until(() => Game.I.Stage != s, 120, $"{s} to finish"); return; } if (t > max) { Log($"PROBLEM: {s} would not start"); return; } } }
    async Task Plot()
    {
        await Chair(); await Cap("chair"); double t = 0; while (Game.I.Stage == Stage.Plot) { t += await Frame(); if (Choose.IsOpen) { await Wait(1); await Cap("choose"); if (_pad) { FakePad.Rest(); await FakePad.Flick(this, Vector2.Left); await FakePad.Flick(this, Vector2.Right); await Button(JoyButton.A); await Wait(0.5); if (Choose.IsOpen) Log("PROBLEM: A does not pick a card"); } else Choose.Pick(1); await Wait(0.5); } else if (_pad) { var l = N.Eye.GlobalBasis.Inverse() * SpaceView.I!.GateDirection; float d = (float)GetProcessDeltaTime(), k = 0.5f / Mathf.Max(d, 0.012f); FakePad.Right(new Vector2(FakePad.Need(Mathf.Atan2(l.X, -l.Z) / 2.2f * k), FakePad.Need(-Mathf.Asin(Mathf.Clamp(l.Y, -1, 1)) / 1.6f * k))); } else H.LookTo(N.Eye.GlobalPosition + SpaceView.I!.GateDirection * 100, 0.8f); if (t > 90) { Log("PROBLEM: the gate was never found"); return; } } if (_pad) FakePad.Rest(); H.LookFree();
    }
    /// <summary>A long leg: the jobs as they are called, then bed until Atlas wakes him.</summary>
    async Task Cruise(Stage leg = Stage.Cruise)
    {
        if (H.Seated) await Stand(); double t = 0; int slept = 0; await Cap("under_way");
        while (Game.I.Stage == leg)
        {
            t += await Frame(); if (t > 1500) { Log($"PROBLEM: {leg} never ended"); return; } var story = Expedition.I!;
            if (story.Open.Count > 0) { await DoJob(story.Open[0]); continue; }
            if (story.MaySleep && N.HasControl) { if (++slept > 3) { Log("PROBLEM: he cannot get to sleep"); return; } await SleepOnce(); }
        }
    }
    async Task DoJob(Job j)
    {
        var story = Expedition.I!; var c = Game.I.S.Clock; {{ var place = Expedition.PlaceOf[j]; Log($"job {j} at {place}"); c.Speed = 1; if (Jobs.I!.All.TryGetValue(j, out var st)) { bool ok = await Use(A.Places[place], st.UseName); if (ok) { await Until(() => st.Active, 5, $"{j} to open"); await Wait(2); bool hand = Shot.I.Arg("hands") != "" || _pad; TestHands? hands = null; PadJob? thumbs = null; if (_pad) { Engine.TimeScale = 1.5; st.PadTest = thumbs = new PadJob(); } else if (hand) { Engine.TimeScale = 1.5; st.Test = hands = new TestHands(); } else st.Auto = true; await Wait(hand ? 3 : 0); await Cap("job_" + place); if (hand) { double ev = double.Parse(Shot.I.Arg("every", "0")), since = 0; for (int k = 0; k < (ev > 0 ? 9 : 2) && st.Active; k++) { double w = 0; while (w < 9 && st.Active) { double f = await Frame(); w += f; if (ev > 0 && (since += f) > ev) { since = 0; await Cap($"job_{place}_x"); } } if (st.Active) await Cap($"job_{place}_{k + 2}"); } } await Until(() => !st.Active && Game.I.S.Jobs.Done(j), 150, $"{j} to finish"); if (st.Active) { Log($"PROBLEM: {j} not done by hand after {st.Took:0}s"); await Cap("stuck_" + place); st.Test = null; st.PadTest = null; FakePad.Rest(); st.Auto = true; await Until(() => !st.Active, 60, "auto finish"); } Log($"job {j} done, quality {Game.I.S.Jobs.Of(j):0.00}{(hand ? $", by hand in {st.Took:0.0}s with {hands?.Clicks ?? thumbs?.Presses} presses{(thumbs != null ? $" and {thumbs.Flicks} flicks of the stick; his hands felt {Pads.Felt.Knocks} knocks" : "")}" : "")}"); if (hand) { st.Test = null; st.PadTest = null; if (_pad) FakePad.Rest(); Engine.TimeScale = _speed; } } else { story.JobDone(j, 0.5); } } else { await WalkTo(place); await Cap("stop_" + place); story.JobDone(j, 0.5); } }}
    }
    /// <summary>--job all or --job Gyroscope: go straight to a job (or each in turn) and do it.</summary>
    async Task OneJob(string which)
    {
        await Until(() => Game.I.Stage == Stage.Cruise && Expedition.I != null && N.HasControl, 20, "the cruise"); foreach (var j in Expedition.PlaceOf.Keys) { if (which != "all" && !which.Split(',').Contains(j.ToString())) continue; Expedition.I!.Open.Clear(); Expedition.I.Open.Add(j); Game.I.S.FlightProgress = 0.5; ShipMap.Ride(Expedition.PlaceOf[j]); await Wait(0.3); await Until(() => A.Here == Expedition.PlaceOf[j] && N.HasControl, 20, "the sled"); await Wait(0.5); await DoJob(j); }
    }
    async Task SleepOnce() { Log("going to bed"); if (await Use(A.Places["cabin"], "bunk")) { await Wait(3); await Cap("lying_down"); await Until(() => Sleeper.I!.Asleep, 60, "sleep"); await Wait(6); await Cap("asleep"); await Until(() => !Sleeper.I!.Active && N.HasControl, 90, "waking up"); await Cap("woken"); } }
    async Task Survey()
    {
        await Until(() => SurveyDirector.I is { Begun: true }, 20, "the survey"); await Wait(1); if (H.Seated) await Stand(); await WalkTo("lab_windows"); await Until(() => SurveyTable.I is { Woken: true }, 25, "the table to wake"); await Wait(3); await Cap("survey_table");
        await Use(A.Places["lab_windows"], "table"); await Until(() => SurveyTable.I!.Active, 12, "the table in his hands"); SurveyDirector.I!.AutoPlay(40); int n = 0; while (Game.I.Stage == Stage.Survey) { await Wait(12); if (n++ < 6) await Cap("survey"); if (n > 60) { Log("PROBLEM: the survey never ended"); return; } }
    }
    async Task Grove()
    {
        await Cap("grove"); await Until(() => UsePoint.All.Any(u => u.Label == "Plant it"), 40, "the planting place"); var u = UsePoint.All.First(x => x.Label == "Plant it"); u.Name = "use_plant"; await Use(A.Places["grove"], "plant"); await Wait(12); await Cap("growing"); await Wait(12); await Cap("grown"); await Until(() => Hud.I.GetChildren().OfType<EndCard>().Any() || Game.I.Stage != Stage.Grove, 90, "the closing card"); await Wait(9); await Cap("card"); await Until(() => Game.I.Stage != Stage.Grove, 120, "the ending"); 
    }
}

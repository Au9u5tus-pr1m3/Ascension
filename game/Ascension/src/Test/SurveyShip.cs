using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The survey in the whole ship, played the way a person plays it: on foot, with E, the mouse and the space bar, from the chair on the bridge until everybody is aboard and the ship turns for home.
///   -- --scene scenes/test_survey_ship.tscn --stage Survey [--by hand|look] [--caps 1] [--pad 1]
///   hand   every step through real key and mouse events, each one checked (needs no graphics card: run it --headless, where the pointer is ours)
///   --down 0 leaves out going down himself, --road short leaves out the crew and the bench, --road far takes the ship to another world first (--to 1 ice, 2 ember) and does everything there
///   --pad 1  the same with the made-up controller and nothing else: it may run on the card too, because no pointer is needed. The team's machines are led with the sticks
///   look   the same road for pictures on the card: the pointer cannot be moved there, so what is pressed is called by name
/// Results go to captures/ship.log, pictures to captures/ss_NAME.jpg.
/// </summary>
public partial class SurveyShip : Node3D
{
    (int site, int craft) _own; int _bad, _n; Vector2 _ptr; bool _down, _look; static Noah N => Noah.I; static SurveyTable T => SurveyTable.I!; static SurveyRules R => SurveyDirector.I!.R; static TableSheet Sh => T.Sheet;
    public override void _Ready() { _look = Shot.I.Arg("by", "hand") == "look"; if (_look) foreach (var a in InputMap.GetActions()) InputMap.ActionEraseEvents(a); AddChild(Keep.Load<PackedScene>("res://scenes/ark.tscn")!.Instantiate()); _ = Go(); }
    void Say_(string s) { Shot.I.Log("[ship] " + s); Shot.I.SaveLog("res://captures/ship.log"); }
    void Check(string what, bool ok, string more = "") { Say_($"{(ok ? "pass" : "FAIL")}  {what}{(more == "" ? "" : "  · " + more)}"); if (!ok) _bad++; }
    async Task Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); }
    async Task Wait(double s) { for (double t = 0; t < s; t += GetProcessDeltaTime()) await Frame(); }
    async Task<bool> Until(Func<bool> f, double most) { for (double t = 0; t < most; t += GetProcessDeltaTime()) { if (f()) return true; await Frame(); } return f(); }
    async Task Cap(string name) { if (_look || FakePad.On && DisplayServer.GetName() != "headless") { await Wait(0.4); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/ss_{name}.jpg"); } }

    // ---- his hands
    static void Send(InputEvent e) => Input.ParseInputEvent(e);
    async Task Tap(Godot.Key k, double hold = 0.08) { foreach (bool d in new[] { true, false }) { Send(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = d }); await Wait(d ? hold : 0.1); } }
    void Aim(Vector2 p) { Send(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = p - _ptr + new Vector2(1, 0), ButtonMask = _down ? MouseButtonMask.Left : 0 }); _ptr = p; }
    void Grip(bool down) { _down = down; Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = _ptr, GlobalPosition = _ptr }); }
    async Task<bool> Click(Instrument s, string id, double hold = 0.06)
    {
        if (!await Until(() => s.Where(id) != null, 4)) { Check("something to press: " + id, false, string.Join(' ', s.Offered)); return false; } if (_look) { s.PointAt(id); await Wait(0.25); return s.Press(id); }
        if (FakePad.On) { var why = await FakePad.Pick(this, s, id, Math.Max(0.09, hold)); if (why != "") Check("the stick finds " + id, false, why); await Wait(0.1); return why == ""; }
        Aim(s.Where(id)!.Value); await Wait(0.12); Grip(true); await Wait(hold); Grip(false); await Wait(0.15); return true;
    }
    /// <summary>He steps back from what he holds: E, or B on a controller.</summary>
    async Task Back() { if (FakePad.On) await FakePad.Press(this, JoyButton.B); else await Tap(Godot.Key.E); }
    /// <summary>He lets the days run, or stops them: the space bar, or the right trigger.</summary>
    void Days(bool run) { if (FakePad.On) FakePad.Triggers(0, run ? 1 : 0); else Send(new InputEventKey { PhysicalKeycode = Godot.Key.Space, Keycode = Godot.Key.Space, Pressed = run }); }
    /// <summary>E, where the ship says that E does something.</summary>
    async Task<bool> Use(string name)
    {
        UsePoint? u = null; if (!await Until(() => (u = UsePoint.All.FirstOrDefault(x => x.Name == name && x.IsVisibleInTree() && x.Available)) != null, 8)) { Check("a place to use: " + name, false); return false; }
        await Walk(u!.GlobalPosition with { Y = N.GlobalPosition.Y }, 0.45f); double on = 0; for (double t = 0; t < 5 && on < 0.3; t += GetProcessDeltaTime()) { Face(u.Hand?.Origin ?? u.GlobalPosition + new Vector3(0, 1.2f, 0), 12); await Frame(); on = N.Aimed == u ? on + GetProcessDeltaTime() : 0; }
        if (N.Aimed != u) { Check("he can point at " + name, false, $"{N.Aimed?.Name ?? "nothing"}, {N.GlobalPosition.DistanceTo(u.GlobalPosition):0.0} m away"); return false; } if (_look) return N.UseNow(); if (FakePad.On) { int was = N.Uses; await FakePad.Press(this, JoyButton.A); Check($"A works {name}", N.Uses > was); return true; } await Tap(Godot.Key.E); return true;
    }
    void Face(Vector3 at, float speed) { var v = at - N.Eye.GlobalPosition; float q = 1 - Mathf.Exp(-(float)GetProcessDeltaTime() * speed); N.Look = new Vector2(Mathf.LerpAngle(N.Look.X, Mathf.Atan2(-v.X, -v.Z), q), Mathf.Lerp(N.Look.Y, Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), q)); }
    async Task Walk(Vector3 to, float near = 0.35f)
    {
        double still = 0; var last = N.GlobalPosition; for (double t = 0; t < 25; t += GetProcessDeltaTime()) { var v = (to - N.GlobalPosition) with { Y = 0 }; if (v.Length() < near) break; N.Look = new Vector2(Mathf.LerpAngle(N.Look.X, Mathf.Atan2(-v.X, -v.Z), 0.14f), Mathf.Lerp(N.Look.Y, -0.05f, 0.1f)); N.Drive = new Vector2(0, -1); N.DriveHurry = v.Length() > 2.5f; await Frame(); still = N.GlobalPosition.DistanceTo(last) < 0.004f ? still + GetProcessDeltaTime() : 0; last = N.GlobalPosition; if (still > 1.5) { Say_($"he is stuck at {N.GlobalPosition:0.0} on the way to {to:0.0}"); break; } }
        N.Drive = null; N.DriveHurry = false;
    }
    /// <summary>Along the ship's own paths, stop by stop.</summary>
    async Task WalkTo(string place)
    {
        foreach (var key in Ark.Route(Ark.I!.Here, place)) { var m = Ark.I!.Places[key]; var xf = m.GlobalTransform; var l = new List<Vector3>(); if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var pts)) foreach (var q in pts.EnumerateArray()) l.Add(xf * new Vector3((float)q[0].GetDouble(), 0, (float)q[1].GetDouble())); else l.Add(xf.Origin); if (l.Count > 1 && l[^1].DistanceTo(N.GlobalPosition) < l[0].DistanceTo(N.GlobalPosition)) l.Reverse(); int a = 0; for (int i = 1; i < l.Count; i++) if (l[i].DistanceTo(N.GlobalPosition) < l[a].DistanceTo(N.GlobalPosition)) a = i; int b = key == place ? l.Count / 2 : l.Count - 1; for (int i = Math.Min(a, b); i <= b; i++) await Walk(l[i]); }
    }

    /// <summary>--calm 1: he hears Atlas out before he does the next thing, as most people would.</summary>
    async Task Listen() { if (Shot.I.Arg("calm") != "") { await Wait(0.6); await Until(() => !Say.I.Busy, 18); } }

    // ---- the road
    async Task Go()
    {
        try { await Play(); } catch (OperationCanceledException) { return; } catch (Exception e) { Check("no errors", false, e.ToString()); }
        Say_(_bad == 0 ? "ALL PASS" : _bad + " FAILED"); Say_("SHIP DONE"); Shot.I.SaveLog("res://captures/ship.log"); GetTree().Quit(_bad == 0 ? 0 : 1);
    }

    async Task Play()
    {
        await Until(() => Ark.I is { Here: not "" } && SurveyDirector.I is { Begun: true }, 40); await Wait(2); if (FakePad.On) await FakePad.Tap(this, JoyButton.DpadLeft); var helm = GlassBridge.I!.Helm; Check("the survey has begun and he sits on the bridge", SurveyDirector.I is { Begun: true } && helm.Seated); await Cap("bridge"); await Until(() => Hud.I.ObjectiveNow != "", 20); Check("he is told where to go", Hud.I.ObjectiveNow == "Go to the lab" && Ark.I!.Goal == "lab_windows", $"{Hud.I.ObjectiveNow}, {Ark.I!.Goal}");
        if (_look) helm.Rise(); else await Back(); Check("he gets up", await Until(() => !helm.Seated && N.HasControl, 12)); await WalkTo("lab_windows"); Check("he is in the lab", Ark.I!.Here == "lab_windows", Ark.I!.Here); Check("the table wakes for him", await Until(() => T.Woken, 6)); if (N.GlobalPosition.DistanceTo(T.Hall.GlobalTransform * LabWindows.TableAt) < 9) { for (double t = 0; t < 2.2; t += GetProcessDeltaTime()) { Face(T.G.Middle, 6); await Frame(); } } await Cap("wakes"); await Wait(2.5); for (double t = 0; t < 0.6; t += GetProcessDeltaTime()) { Face(T.G.Middle, 6); await Frame(); } await Cap("awake"); await Listen();
        await Until(() => Hud.I.ObjectiveNow == "Take hold of the table", 12); Check("he is told to take hold of it", Hud.I.ObjectiveNow == "Take hold of the table", Hud.I.ObjectiveNow); await Use("use_table"); Check("E takes hold of the table", await Until(() => T.Active && Sh.Offers("lens0"), 6)); await Wait(1.2); Check("a lens is what he is shown first", T.Next == SurveyTable.Hint.Look, T.Next.ToString()); await Cap("held"); await Listen(); await Cap("held2");

        if (Shot.I.Arg("road") == "far")
        {
            int to = int.Parse(Shot.I.Arg("to", "1")); await Until(() => Sh.Offers("world" + to), 6); await Click(Sh, "world" + to); await Wait(0.9); Check("another world can be asked about", T.Showing == SurveyTable.Card.World && T.World == to); await Cap("far_ask"); double had = R.Fuel; await Click(Sh, "go"); Check("the ship sets out", await Until(() => R.S.HeadingFor == to || R.S.World == to, 3)); await Wait(2.5); await Cap("far_way"); Check("and arrives", await Until(() => R.S.World == to && T.G.World == to && T.G.Whole > 0.95f, 40), $"{had - R.Fuel:0.0} fuel, {R.S.Worlds[to].Sites.Count} places to find"); await Wait(1.5); await Cap("far_there"); await Listen();
        }
        // looking, until there is somewhere to land
        double fuel = R.Fuel; for (int i = 0; i < 8 && !R.Here.Sites.Any(s => R.StageOf(s) == Found.Landing); i++)
        {
            await Until(() => !R.Busy && T.Showing == SurveyTable.Card.None, 12); await Listen(); if (i == 1) await Cap("trace"); int lens = new[] { 0, 3, 1, 2, 3, 0, 1, 2 }[i]; await Click(Sh, "lens" + lens); await Wait(0.3); if (i == 0) { Check("then the ring in his hand", T.Lens == lens && T.Next == SurveyTable.Hint.Swing, T.Next.ToString()); await Cap("lens"); }
            if (_look || i > 0) { var (x, y, z) = R.BestPole((Scan)lens); T.Go(new Vector3((float)x, (float)y, (float)z)); } else if (FakePad.On) { FakePad.Left(new Vector2(0.8f, -0.2f)); await Wait(0.4); FakePad.Rest(); await Wait(0.1); await FakePad.Press(this, JoyButton.A); } else { Aim(new Vector2(820, 520)); await Wait(0.2); Grip(true); await Wait(0.05); for (int k = 1; k <= 12; k++) { Aim(new Vector2(820 + 26 * k, 520 - 8 * k)); await Wait(0.03); } Grip(false); } await Wait(0.3); Check($"pass {i + 1} runs", R.S.Scanning != null || R.Here.Passes.Count > i); if (i < 2) { await Wait(2.4); await Cap("pass" + i); }
        }
        await Until(() => !R.Busy, 12); await Wait(1.6); Check("somewhere to land is found, and it cost fuel", R.Here.Sites.Any(s => R.StageOf(s) == Found.Landing) && R.Fuel < fuel - 2, $"{fuel - R.Fuel:0.0} fuel"); Check("now the craft are what he is shown", await Until(() => T.Next == SurveyTable.Hint.Craft, 4), T.Next.ToString()); await Cap("craft"); await Listen();
        SiteState Best() => R.Here.Sites.Where(s => R.StageOf(s) == Found.Landing && s.Finds.Count > 0 && R.TeamAt(s.Id) == null).OrderByDescending(s => s.Finds.Count(f => f.Nature == Nature.Useful)).First(); async Task Turn(SiteState s) { if (Sh.Offers("site" + s.Id)) return; T.Choose(s.Id); await Wait(1.2); T.Shut(); await Wait(0.3); }
        async Task<bool> Land(string how) { var s = Best(); await Turn(s); int k = Enumerable.Range(0, 4).First(i => i < R.S.Craft.Count && R.S.Craft[i].Status == CraftStatus.Ready); await Click(Sh, "craft" + k); await Wait(0.4); Check("a craft is in his hand", T.Held != 0); if (how == "crew" && R.S.Landings == 0) { Check("and the places to set it down are shown", T.Next == SurveyTable.Hint.Ground, T.Next.ToString()); await Listen(); await Cap("ground"); } await Click(Sh, "site" + s.Id); await Wait(0.7); Check("the card says what it would mean", T.Showing == SurveyTable.Card.Set); await Cap("set_" + how); return await Click(Sh, how); }
        if (Shot.I.Arg("road") != "short") await Crew(); await Down(); await Home();

        // the place itself on the table: the scout before anyone lands, the crawler when a crew calls
        async Task OnTable(bool scout)
        {
            if (scout) { var at = Best(); await Turn(at); await Click(Sh, "site" + at.Id); await Wait(0.8); await Click(Sh, "scout"); } else await Click(Sh, "c1"); var g = T.Relief; string who = scout ? "the scout" : "the crawler"; ulong t0 = Time.GetTicksMsec(); while (!(g.Open && !g.Waiting && g.Show >= 1) && Time.GetTicksMsec() - t0 < 45000) await Frame(); Check($"the place stands on the table for {who}", g.Plan != null && g.Show >= 1, $"{g.Plan?.Terrain}, ready after {(Time.GetTicksMsec() - t0) / 1000.0:0.0} s"); if (g.Plan is not { } p) return; double t = 0; int found = 0, took = 0, n = 0; bool held = false;
            while (g.Open && (g.Scout != null || g.Crawl != null) && t < 80)
            {
                await Frame(); t += GetProcessDeltaTime(); if (t > 3.5 + n * 5 && n < 3) await Cap((scout ? "scout" : "crawl") + n++); float x = 0, z = 0; bool there = false; if (g.Scout is { } s) { found = s.Marked.Count; var q = p.Spots.Where(v => !v.Seen).OrderBy(v => GroundPlan.Dist(v.X, v.Z, s.X, s.Z)).FirstOrDefault(); var b = p.Perils.FirstOrDefault(v => !v.Known); x = q?.X ?? b?.X ?? 0; z = q?.Z ?? b?.Z ?? 0; }
                else if (g.Crawl is { } c) { took = c.Taken.Count; var q = took >= c.Cases || took > 0 && t > 40 ? null : p.Spots.Where(v => !c.Taken.Contains(v)).OrderBy(v => GroundPlan.Dist(v.X, v.Z, 0, 0)).FirstOrDefault(); x = q?.X ?? 0; z = q?.Z ?? 0; there = GroundPlan.Dist(x, z, c.X, c.Z) < p.R * 0.026f || p.Perils.Any(k => k.Kind == Hazard.Quakes && k.Heat > 0.1f); }
                if (_look) { g.Steer = there ? null : new Vector2(x, z); continue; } if (T.See(g.On(x, z)) is { } a) Aim(a); if (!scout && !there != held) { held = !there; Grip(held); }
            }
            if (held) Grip(false); if (scout) Check("he finds things with the light", found > 0, $"{found} of {p.Spots.Count} in {t:0} s"); else Check("he leads the crawler to something and it is taken", took > 0, $"{took} in {t:0} s"); Check("and the globe is back", await Until(() => !g.Open && T.G.Whole > 0.6f, 8)); await Wait(0.6); if (Sh.Offers("ok")) { await Cap("scouted"); await Click(Sh, "ok"); } await Wait(0.5);
        }

        // or through the machine's own eyes, where the landing has the ground: a script of the landing steers
        async Task Eyes(bool scout)
        {
            LandEyes.Auto = !FakePad.On; string who = scout ? "the scout" : "the crawler"; if (scout) { var at = Best(); await Turn(at); await Click(Sh, "site" + at.Id); await Wait(0.8); await Click(Sh, "scout"); } else await Click(Sh, "c1"); Check($"he looks through {who}'s own eyes", await Until(() => Landing.Away, 20)); if (FakePad.On) { _ = Pictures(scout ? "eye_scout" : "eye_crawl"); var said = await PadEyes.Run(this); Check($"he leads {who} with the sticks", !said.StartsWith("PROBLEM"), said); } else { await Wait(9); await Cap(scout ? "eye_scout" : "eye_crawl"); } Check($"and is back at the table", await Until(() => !Landing.Away && T.Active && !T.Suspended, 400)); await Wait(1.6); var was = Landing.I.Last; Check($"{who} brings something back", was != null && was.Marked.Count + was.Brought.Count + was.Met.Count > 0, was == null ? "nothing" : $"marked {was.Marked.Count}, brought {was.Brought.Count}, met {was.Met.Count}, harm {was.Harm:0.00}"); if (Sh.Offers("ok")) { await Cap("scouted"); await Click(Sh, "ok"); } await Wait(0.5);
        }

        async Task Crew()
        {
        if (TableGround.Plays(Best(), How.Drone)) await OnTable(true); else if (Landfall.Plays.Contains(How.Drone)) await Eyes(true);
        await Land("crew"); Check("a crew is on its way", R.S.Teams.Count == 1 && T.Held == 0); for (int i = 0; i < 5; i++) { await Wait(1.3); await Cap("fly" + i); }

        // he walks away, and is called back
        if (_look) T.Close(); else await Back(); Check("he lets go of the table", await Until(() => !T.Active && N.HasControl, 4)); await Wait(1); Check("the days run without him", !SurveyDirector.I!.Hold); await Walk(T.Hall.GlobalTransform * new Vector3(0, 0.02f, 3)); Check("a crew calls, and he is told", await Until(() => SurveyDirector.I.Asked, 60) && await Until(() => Hud.I.ObjectiveNow == "A crew is calling", 12), Hud.I.ObjectiveNow); Face(T.G.Middle, 99); await Frame(); await Cap("calling"); double day = Game.I.S.Clock.Days; await Wait(2); Check("and the days wait for his answer", Game.I.S.Clock.Days - day < 0.01);
        await Use("use_table"); Check("their card is open when he comes back", await Until(() => T.Active && T.Showing is SurveyTable.Card.Call or SurveyTable.Card.Event, 6), T.Showing.ToString()); await Wait(0.8); await Cap("call"); await Listen(); if (R.Site(T.Site) is { } at_ && Sh.Offers("c1")) { if (TableGround.Plays(at_, How.Crawler)) await OnTable(false); else if (Landfall.Plays.Contains(How.Crawler)) await Eyes(false); await Cap("led"); }
        for (int i = 0; i < 12 && R.S.Teams.Any(t => t.Phase is not TeamPhase.Climbing); i++) { if (T.Showing == SurveyTable.Card.Event) await Click(Sh, "c0"); else if (T.Showing == SurveyTable.Card.Call) await Click(Sh, R.S.Teams[0].Finds.Count > 0 || i > 6 ? "c3" : "c0"); else { if (!_look) Days(true); if (!FakePad.On) Aim(new Vector2(960, 1010)); await Until(() => T.Showing != SurveyTable.Card.None, 40); if (!_look) Days(false); } await Wait(0.8); }
        Check("they come up", R.S.Teams.All(t => t.Phase == TeamPhase.Climbing)); await Wait(3); await Cap("climb"); await Until(() => R.S.Teams.Count == 0 && !SurveyDirector.I.Asked, 40); await Wait(1);

        // the bench: from the table when something came, on foot otherwise
        if (R.S.Samples.Count > 0)
        {
            Check("the table says that samples wait", await Until(() => Sh.Offers("bench"), 5)); await Cap("waits"); await Click(Sh, "bench"); var lab = T.Bench!; Check("one press turns him to the bench", await Until(() => lab.Active && lab.Now != null, 5)); await Wait(2.2); await Cap("bench"); await Listen(); int had = R.S.Samples.Count; await Click(lab.Sheet, "testPress"); await Wait(0.8); if (_look) { lab.Pose(LabTest.Press, 0.6f); await Wait(0.6); await Cap("press"); lab.Take(LabTest.Press); } else await Other(); await Wait(0.6);
            foreach (var f in R.S.Samples) { f.Nature = Nature.Useful; f.Spoiled = false; if (f.Kind == "") f.Kind = "tide_skin"; } await Click(lab.Sheet, "toCradleA", 0.8); Check("it goes to a Cradle", await Until(() => R.S.Samples.Count < had, 6)); if (await Until(() => lab.Gift != null, 1)) { Check("he turns round and a jar on the table fills", await Until(() => lab.Turned && T.T.Jars[(int)lab.Gift!.Value].Life != null, 6), lab.Gift?.ToString() ?? ""); await Wait(2.2); await Cap("jar"); await Until(() => lab.Gift == null, 9); } await Wait(1); if (lab.Active) { if (_look) lab.Close(); else await Back(); } Check("and he is back at the table", await Until(() => !lab.Active && T.Active && !T.Suspended, 6)); await Wait(0.8);
        }

        }
        // going down himself: from the table to the hangar, down, and back
        async Task Down()
        {
            if (Shot.I.Arg("down", "1") == "0") return;
            await Until(() => !R.Busy, 10); Landing.Auto = true; Landing.NoRide = Shot.I.Arg("ride", "0") == "0"; void Mine(int a, int b) => _own = (a, b); T.GoingDown += Mine; await Land("self"); T.GoingDown -= Mine; Check("choosing to go himself lets him go", await Until(() => !T.Active && N.HasControl, 5)); await Until(() => Hud.I.ObjectiveNow == "Your craft is ready", 12); Check("and he is told where she stands", Hud.I.ObjectiveNow == "Your craft is ready" && Ark.I!.Goal == "hangar", $"{Hud.I.ObjectiveNow}, {Ark.I!.Goal}"); await WalkTo("hangar"); Check("he is in the hangar", Ark.I!.Here == "hangar", Ark.I!.Here); int landings = R.S.Landings; await Use("use_own_craft"); Check("he goes down", await Until(() => Landing.Away, 8), $"place {_own.site}, craft {_own.craft}, {(Landing.Away ? "away" : R.CanGoDown(_own.site, _own.craft).Why)}, he can still press {N.Aimed?.Name ?? "nothing"}"); Check("and comes home", await Until(() => !Landing.Away && N.HasControl, 1500)); await Wait(3); Check("the ship is as he left it", Ark.I!.Visible && SurveyDirector.I is { Begun: true } && !SurveyDirector.I.Hold && N.CanMove, $"in {Ark.I!.Here}, {R.S.Samples.Count} samples, {R.S.Landings - landings} landing more"); await Cap("home");
            await WalkTo("lab_windows"); Check("and he can walk back to the lab", Ark.I!.Here == "lab_windows", Ark.I!.Here);
        }

        // the way home
        async Task Home()
        {
        await Until(() => Hud.I.ObjectiveNow != "", 10); if (!T.Active) await Use("use_table"); Check("he is at the table again", await Until(() => T.Active, 5)); await Wait(1.5); for (int i = 0; i < 6 && T.Showing != SurveyTable.Card.None; i++) { if (T.Showing is SurveyTable.Card.Call) await Click(Sh, "c3"); else if (T.Showing is SurveyTable.Card.Event or SurveyTable.Card.Fleet) await Click(Sh, "c0"); else T.Shut(); await Wait(0.6); }
        await Click(Sh, "days"); await Wait(0.6); Check("the days on the rim ask whether to go home", T.Showing == SurveyTable.Card.Home); await Cap("ask"); await Click(Sh, "home", 1.4); Check("holding it down says yes", R.S.Leaving); Check("the survey ends and the next part begins", await Until(() => Game.I.Stage == Ascension.Core.Stage.Recall, 60), Game.I.Stage.ToString()); Check("the table lets him go", await Until(() => !T.Active && N.HasControl, 5)); await Wait(3); Say_($"after the survey: {Hud.I.ObjectiveNow}, goal {Ark.I!.Goal}"); await Cap("recall");
        }
    }
    /// <summary>What he sees through the machine's eyes, every few seconds while he leads it.</summary>
    async Task Pictures(string name) { await Until(() => Landing.I.GetChildren().OfType<LandEyes>().Any(e => e.Sees), 120); for (int i = 0; i < 8 && Landing.Away; i++) { await Wait(i == 0 ? 1.5 : 6); if (Landing.Away) await Cap(name + i); } }
    async Task Other() { if (FakePad.On) { await FakePad.Press(this, JoyButton.B); return; } foreach (bool d in new[] { true, false }) { Send(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = d, Position = _ptr, GlobalPosition = _ptr }); await Wait(0.1); } }
}

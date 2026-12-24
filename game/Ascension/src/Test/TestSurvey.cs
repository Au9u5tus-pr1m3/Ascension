using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the survey table and the sample bench, in the real lab with the real sky.
///   -- --survey-tests                       run the rule tests and quit
///   -- --states table,lens,set,call         set each state up, take captures/sv_NAME.jpg of it, then quit
///   -- --play 1                             leave it running to play by hand
///   -- --hands 1                            play it through real mouse, key and controller events and check what happens
///   -- --auto 20                            let the survey play itself in 20 seconds and print what came home
/// Survey states: room table jar lens ring sweep trace hover site set held fly down call call_hurt event fleet world giant home report ice ember late five.
/// Lab states are listed in <see cref="SetLab"/>. Options: --seed n, --settle seconds, --prefix name, --own 1 (the plain chamber, not the ship's lab).
/// </summary>
public partial class TestSurvey : Node3D
{
    [Export] public string What = "survey";
    SpaceView? _space; SurveyDirector _d = null!; SurveyTable _st = null!; LabWindows? _hall; readonly List<string> _states = new(); int _i = -1; float _t, _settle, _more; ulong _seed; string _prefix = "sv_";

    public override void _Ready()
    {
        if (Shot.I.Args.ContainsKey("survey-tests"))
        {
            SurveyTests.Log = s => GD.Print(s); bool ok = SurveyTests.RunAll(Godot.FileAccess.GetFileAsString("res://data/survey_rules.json"), Godot.FileAccess.GetFileAsString("res://data/survey_events.json"), 200); GetTree().Quit(ok ? 0 : 1); return;
        }
        _seed = ulong.Parse(Shot.I.Arg("seed", "95")); _settle = (float)Shot.F(Shot.I.Arg("settle", "1.6")); _prefix = Shot.I.Arg("prefix", What == "lab" ? "lab_" : "sv_");
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() });
        var floor = new StaticBody3D { Position = new Vector3(0, -0.5f, 0) }; floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60, 1, 90) } }); AddChild(floor);
        AddChild(new Noah { Position = What == "lab" ? new Vector3(0, 0.02f, -29) : new Vector3(-1.2f, 0.02f, 6.2f) });
        if (What == "survey") { _space = new SpaceView(); AddChild(_space); _space.SetMode(SpaceView.Mode.FarSystem); }
        TableGround.Always = true; _d = new SurveyDirector(); AddChild(_d); _states.AddRange(Shot.I.Arg("states", What == "lab" ? "" : "table").Split(',', StringSplitOptions.RemoveEmptyEntries));
        if (What == "survey") { Fresh(); _hall = (LabWindows)ArkModule.Create("lab_windows"); AddChild(_hall); _lab = new LabStation(); _hall.AddChild(_lab); _lab.Fit(_hall); _st = new SurveyTable { Bench = _lab }; _hall.AddChild(_st); _st.Fit(_hall); Noah.I.Place(new Vector3(-1.2f, 0.02f, 6.2f), 62); }
        if (Shot.I.Args.ContainsKey("hands")) { _states.Clear(); _ = Hands(); } else if (Shot.I.Args.ContainsKey("auto")) { _states.Clear(); _ = Auto(Shot.F(Shot.I.Arg("auto", "20"))); } else CallDeferred(nameof(Next));
    }

    void Next()
    {
        _i++; _t = 0; _more = 0; if (_i >= _states.Count) { if (!Shot.I.Args.ContainsKey("play")) { Shot.I.Log("TOUR DONE"); Shot.I.SaveLog($"res://captures/{_prefix.TrimEnd('_')}.log"); GetTree().Quit(); } return; }
        var state = _states[_i]; try { if (What == "lab") SetLab(state); else SetSurvey(state); } catch (Exception e) { Shot.I.Log($"[test] {state}: {e}"); }
    }

    public override void _Process(double delta)
    {
        if (_i < 0 || _i >= _states.Count || Shot.I.Args.ContainsKey("play") && _states.Count == 1) return; _t += (float)delta; float wait = _settle + _more + (_i == 0 ? 3.4f : 0); if (_t < wait) return;
        if (DisplayServer.GetName() != "headless") Shot.I.Grab($"res://captures/{_prefix}{_states[_i]}.jpg"); if (What == "survey") Shot.I.Log($"[words] {_states[_i]}: {_st.Sheet.Words}, {Engine.GetFramesPerSecond()} fps, can press: {string.Join(' ', _st.Sheet.Offered)}"); else Shot.I.Log($"[fps] {_states[_i]}: {Engine.GetFramesPerSecond()}"); Shot.I.SaveLog($"res://captures/{_prefix.TrimEnd('_')}_so_far.log"); Next();
    }

    // ---------------------------------------------------------------- setting a scene
    static readonly string[] Told = { "sv_table", "sv_five", "sv_trace", "sv_land", "sv_fit", "sv_storm", "sv_launch", "sv_scout", "sv_guide", "sv_worlds", "sv_harvest", "sv_run", "sv_call", "sv_lab", "sv_lab_first" };
    void Fresh(double day = Gate4.TravelDays, double fuel = 62, bool jobs = true)
    {
        Game.I.NewGame(); var g = Game.I.S; g.Seed = _seed; g.Stage = Stage.Survey; g.Clock.Days = day; g.Stores.Fuel = fuel; if (jobs) { g.Jobs.Quality[Job.Gyroscope] = 0.7; g.Jobs.Quality[Job.FibreArch] = 0.7; }
        foreach (var f in Told) g.Flags.Add(f); Say.I.Clear(); _d.Speak = false; _d.Begin();
    }
    void Run(double days, Func<bool>? until = null) { for (double d = 0; d < days; d += 0.25) { Game.I.S.Clock.Days += 0.25; _d.R.Tick(); _d.R.Notes.Clear(); if (until?.Invoke() == true) return; } }
    void Scans(params Scan[] scans) { foreach (var s in scans) { _d.R.StartScan(s); Run(30, () => !_d.R.Busy); } }
    /// <summary>Enough passes that most places are known.</summary>
    void Seen(int n) { for (int i = 0; i < n; i++) Scans((Scan)(new[] { 0, 3, 1, 2 }[i % 4])); }
    SiteState Good(int skip = 0) => _d.R.Here.Sites.Where(s => _d.R.StageOf(s) == Found.Landing).OrderByDescending(s => s.Finds.Count(f => f.Nature == Nature.Useful) - Math.Abs(s.Lon - _d.R.Data.Faces[_d.R.S.World][1]) * 0.02).Skip(skip).FirstOrDefault() ?? _d.R.Here.Sites[0];
    TeamState Send(SiteState s, CraftFit fit) { var c = _d.R.Ready.First(x => x.Fit == fit); _d.R.Launch(s.Id, c.Id); return _d.R.TeamAt(s.Id)!; }
    void Later(double s, Action a) => GetTree().CreateTimer(s).Timeout += () => { try { a(); } catch (Exception e) { Shot.I.Log($"[test] later: {e}"); } };
    void Fill(params string[] kinds) { foreach (var k in kinds) { var kd = _d.R.Data.Kind(k)!; _d.R.S.Cradles[0].Pieces.Add(new LifePiece { Kind = k, Name = kd.Name, Form = kd.Form, World = kd.World, Vigour = 0.7, Look = (ulong)(k.Length * 77) }); } }

    void SetSurvey(string state)
    {
        SurveyRules r() => _d.R; bool open = _st.Active, take = state != "room"; Fresh(); if (_st.Active && _st.Showing != SurveyTable.Card.None) _st.Shut(); _st.PutBack(); _st.Wake(); if (open && !take) { _st.Close(); _more = 2.4f; } double at = open ? 0.35 : 2.2; if (!open) _more = 2.6f; void Do(double after, Action a) { Later(at + after, a); _more = Mathf.Max(_more, (float)(at + after) + 0.4f); }
        switch (state)
        {
            case "room": Seen(6); Fill("tide_skin", "lean_frond"); Send(Good(), CraftFit.Standard); Run(20); _more += 1; break;
            case "table": Seen(3); break;
            case "jar": Seen(2); Fill("tide_skin"); Do(0.3, () => _st.Sheet.PointAt("jar4")); break;
            case "lens": Do(0.2, () => _st.Sheet.PointAt("lens0")); break;
            case "ring": Seen(3); Do(0.2, () => _st.TakeLens(1)); Do(0.4, () => Aim(new Vector2(960, 520))); Do(0.5, () => Grip(true)); Do(0.6, () => Aim(new Vector2(1010, 560))); Do(0.7, () => Aim(new Vector2(1180, 660))); break;
            case "sweep": Do(0.2, () => { _st.TakeLens(0); var a = r().BestPole(Scan.Atmosphere); _st.Go(new Vector3((float)a.X, (float)a.Y, (float)a.Z)); }); _more += 2.3f; break;
            case "trace": Seen(1); break;
            case "hover": Seen(6); Do(0.2, () => _st.Sheet.PointAt("site" + Good(1).Id)); break;
            case "site": Seen(5); Do(0.2, () => _st.Choose(Good().Id)); _more += 0.9f; break;
            case "held": Seen(6); Do(0.2, () => _st.TakeCraft(0)); Do(0.5, () => _st.Sheet.PointAt("site" + Good(1).Id)); _more += 0.6f; break;
            case "set": Seen(6); Do(0.2, () => _st.TakeCraft(2)); Do(0.6, () => _st.SetOn(Good().Id)); _more += 1.2f; break;
            case "scout": case "scout_end": case "scout_ice": case "scout_ember": case "crawl": case "crawl_end": case "crawl_ice": case "crawl_ember":
                Game.I.S.Stores.Fuel = 90; if (state.EndsWith("ice") || state.EndsWith("ember")) { r().GoTo(state.EndsWith("ice") ? 1 : 2); Run(80, () => !r().Busy); if (_space != null) _ = _space.GoToWorld(r().S.World, 0); } Seen(6); { var g = Rich(); if (state.StartsWith("crawl")) { Send(g, CraftFit.Standard); Run(80, () => r().TeamAt(g.Id)!.Phase is TeamPhase.Calling or TeamPhase.Deciding); if (r().TeamAt(g.Id) is { Phase: TeamPhase.Deciding } dt) r().Choose(dt.Id, 0); g.Scouted = true; foreach (var f in g.Finds) f.Marked = true; } Do(0.3, () => { _st.Choose(g.Id); if (state.StartsWith("crawl")) _st.Guide(); else _st.Scout(); _ = Lead(state); }); } _more += 90; break;
            case "fly1": case "fly2": case "fly3": case "fly4": case "fly5": case "fly6": case "fly7": case "fly8": case "fly9": Seen(6); Do(0.2, () => _st.TakeCraft(1)); Do(0.6, () => _st.SetOn(Good().Id)); Do(1.0, () => _st.SendCrew()); _more += state[3] - '0' - 0.4f; break;
            case "fly": Seen(6); Do(0.2, () => _st.TakeCraft(1)); Do(0.6, () => _st.SetOn(Good().Id)); Do(1.0, () => _st.SendCrew()); _more += (float)Shot.F(Shot.I.Arg("into", "2.8")); break;
            case "down": Seen(6); Fill("tide_skin", "lean_frond", "night_bell"); Send(Good(), CraftFit.Standard); Run(12); Send(Good(1), CraftFit.Armoured); Run(20); Send(Good(2), CraftFit.LongStay); Run(6); break;
            case "call": case "call_hurt": Seen(6); var t = Send(Good(), CraftFit.LongStay); Run(80, () => t.Phase is TeamPhase.Calling or TeamPhase.Deciding); t.Phase = TeamPhase.Calling; t.Event = ""; t.Finds.Add(new Find { Id = 1, Form = Form.Frond, Kind = "lean_frond", Value = 0.5 }); if (state == "call_hurt") { t.Hurt = true; t.BadNews = true; t.News = r().Data.Hazards[Hazard.Quakes].Hurt; } else if (t.News == "") t.News = r().Data.Truths[r().Site(t.Site)!.Truth].Learnt; _more += 2.2f; break;
            case "event": Seen(6); var e = Send(Good(), CraftFit.Standard); Run(80, () => e.Phase is TeamPhase.Calling or TeamPhase.Deciding); r().StartEvent(e, r().Data.Event("breathing_sand")!); _more += 2.2f; break;
            case "fleet": Seen(3); r().SendHarvester(); r().Run("harvester")!.Event = "hv_storm"; r().Run("harvester")!.CalledAt = Game.I.S.Clock.Days; _more += 2.2f; break;
            case "world": Seen(3); Fill("night_bell"); Do(0.2, () => _st.ChooseWorld(1)); _more += 0.8f; break;
            case "giant": Seen(3); Do(0.2, () => _st.ChooseWorld(3)); _more += 0.8f; break;
            case "home": Seen(3); Fill("tide_skin", "lean_frond", "ice_choir"); Do(0.2, () => _st.AskHome()); _more += 0.8f; break;
            case "report": Seen(5); Do(0.2, () => { _st.Choose(Good().Id); _st.Scout(); }); _more += 6; break;
            case "ice": case "ember": Game.I.S.Stores.Fuel = 90; r().GoTo(state == "ice" ? 1 : 2); Run(80, () => !r().Busy); if (_space != null) _ = _space.GoToWorld(r().S.World, 0); Seen(6); _more += 5.5f; Do(4.2, () => _st.Choose(Good().Id)); break;
            case "late": Seen(6); Run(760); Game.I.S.Stores.Fuel = 27; Send(Good(), CraftFit.Standard); Run(12); break;
            case "five": Seen(6); Fill("tide_skin", "lean_frond", "ash_seed"); foreach (var k in new[] { "ice_choir", "night_bell" }) { var kd = r().Data.Kind(k)!; r().S.Cradles[1].Pieces.Add(new LifePiece { Kind = k, Name = kd.Name, Form = kd.Form, World = kd.World, Vigour = 0.7, Look = 5 }); } _more += 2; break;
        }
        _d.R.Notes.Clear(); if (state is not ("ice" or "ember") && _space != null && _space.World != _d.R.S.World) _ = _space.GoToWorld(_d.R.S.World, 0); if (!open && take) Later(0.2, () => _st.Take());
    }

    SiteState Rich() => _d.R.Here.Sites.Where(s => _d.R.StageOf(s) == Found.Landing).OrderByDescending(s => s.Hazards.Count * 2 + s.Finds.Count).First();
    /// <summary>A hand for the small ground: goes from thing to thing, and takes the picture on the way.</summary>
    async Task Lead(string state)
    {
        var g = _st.Relief; ulong t0 = Time.GetTicksMsec(); while (!(g.Open && !g.Waiting && g.Show >= 1) && Time.GetTicksMsec() - t0 < 45000) { _t = 0; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } if (!g.Open) { Shot.I.Log("[ground] it never opened"); _more = 0; _t = 0; return; } double t = 0, shot = state.EndsWith("_end") ? 13 : 6.5; bool taken = false; var p = g.Plan!; Shot.I.Log($"[ground] {p.Terrain}, {p.Spots.Count} finds, {string.Join(' ', p.Perils.Select(q => q.Kind))}, {p.R:0} m");
        while (g.Open && (g.Scout != null || g.Crawl != null))
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); double d = GetProcessDeltaTime(); t += d; if (g.Scout is { } s) { var next = p.Spots.Where(q => !q.Seen).OrderBy(q => GroundPlan.Dist(q.X, q.Z, s.X, s.Z)).FirstOrDefault(); var bad = p.Perils.FirstOrDefault(q => !q.Known); g.Steer = next != null ? new Vector2(next.X, next.Z) : bad != null ? new Vector2(bad.X, bad.Z) : Vector2.Zero; }
            else if (g.Crawl is { } c) { var next = c.Taken.Count >= c.Cases ? null : p.Spots.Where(q => !c.Taken.Contains(q)).OrderBy(q => GroundPlan.Dist(q.X, q.Z, 0, 0)).FirstOrDefault(); float x = next?.X ?? 0, z = next?.Z ?? 0; g.Steer = GroundPlan.Dist(x, z, c.X, c.Z) < p.R * 0.02f ? null : new Vector2(x, z); }
            if (!taken && t > shot) { taken = true; if (DisplayServer.GetName() != "headless") Shot.I.Grab($"res://captures/{_prefix}{state}_at.jpg"); Shot.I.Log($"[words] {state}: {_st.Sheet.Words}, {Engine.GetFramesPerSecond()} fps"); }
        }
        Shot.I.Log($"[ground] {state} over after {t:0.0} s"); _t = 0; _more = 1.2f;
    }

    LabStation? _lab;
    /// <summary>
    /// Lab states: a form's name (film, shell, ...) shows it at rest. With _warm, _wrong, _press, _light, _litwrong or _dark it shows that test.
    /// With _bench it shows the sheet with every test done and the pointer on a Cradle.
    /// </summary>
    void SetLab(string state)
    {
        if (_lab == null)
        {
            Fresh(); FillTray(); ArkModule? m = null; if (!Shot.I.Args.ContainsKey("own")) { m = ArkModule.Create("lab_windows"); m.Position = new Vector3(0, 0, -34); AddChild(m); }
            _lab = new LabStation { Position = m == null ? new Vector3(0, 1.1f, -31) : Vector3.Zero }; AddChild(_lab); _lab.Fit(m); _lab.OpenBench();
        }
        var p = state.Split('_', 2); if (!Enum.TryParse<Form>(p[0], true, out var form)) form = Form.Film; var s = _d.R.S.Samples.First(x => x.Form == form); s.Done.Clear(); s.Spoiled = false; s.Nature = p.Length > 1 && p[1].Contains("wrong") ? Nature.Danger : Nature.Useful; s.Tell = LabTest.Warm;
        GetTree().CreateTimer(_i == 0 ? 1.4 : 0.05).Timeout += () =>
        {
            _lab.Bring(s.Id); if (p.Length < 2) return; switch (p[1])
            {
                case "warm": case "wrong": _lab.Pose(LabTest.Warm, 0.74f, p[1] == "wrong" ? Reading.Wrong : Reading.Alive); break;
                case "press": _lab.Pose(LabTest.Press, 0.7f, Reading.Alive); break;
                case "light": _lab.Pose(LabTest.Light, 0.02f, Reading.Alive); break;
                case "litwrong": _lab.Pose(LabTest.Light, _lab.Shift, Reading.Wrong); break;
                case "dark": _lab.Pose(LabTest.Dark, 0, Reading.Alive); break;
                case "answer": s.Done.AddRange(new[] { LabTest.Warm, LabTest.Press }); _lab.Show(LabTest.Press, Reading.Alive); break;
                case "gift": s.Kind = "tide_skin"; s.Nature = Nature.Useful; s.Done.Add(LabTest.Warm); _more += 6.4f; _lab.SendTo(Place.CradleA); break;
                case "bench": s.Done.AddRange(new[] { LabTest.Warm, LabTest.Press, LabTest.Light }); _d.R.S.Cradles[0].Pieces.Clear(); foreach (var k in new[] { "night_bell", "tide_skin" }) { var kd = _d.R.Data.Kind(k)!; _d.R.S.Cradles[0].Pieces.Add(new LifePiece { Kind = k, Name = kd.Name, Form = kd.Form, World = 0, Vigour = 0.6 }); } _lab.Sheet.PointAt("toCradleA"); break;
            }
        };
    }
    void FillTray()
    {
        var site = _d.R.Here.Sites[0]; site.TruthKnown = true; _d.R.S.Samples.Clear(); int id = 900; double now = Game.I.S.Clock.Days; foreach (var f in Enum.GetValues<Form>()) { id++; _d.R.S.Samples.Add(new SampleState { Id = id, Form = f, Nature = Nature.Useful, Kind = "tide_skin", Value = 0.6, Site = site.Id, Arrived = now, Wilts = now + 200, Look = (ulong)(id * 7919) * _seed }); }
    }

    // ================================================================ played by hand: real events in, results checked
    int _bad; Vector2 _ptr; bool _down;
    void Check(string what, bool ok, string more = "") { Shot.I.Log($"[hands] {(ok ? "pass" : "FAIL")}  {what}{(more == "" ? "" : "  · " + more)}"); if (!ok) _bad++; }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    async Task<bool> Until(Func<bool> f, double most) { for (double t = 0; t < most; t += 0.05) { if (f()) return true; await Wait(0.05); } return f(); }
    void Aim(Vector2 p) { p = GetViewport().GetFinalTransform() * p; Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = p - _ptr + new Vector2(1, 0), ButtonMask = _down ? MouseButtonMask.Left : 0 }); _ptr = p; }
    void Grip(bool down) { _down = down; Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = _ptr, GlobalPosition = _ptr }); }
    async Task<bool> Click(Instrument s, string id, double hold = 0.06) { if (s.Where(id) is not { } p) { Check("something to press: " + id, false, string.Join(' ', s.Offered)); return false; } Aim(p); await Wait(0.12); Grip(true); await Wait(hold); Grip(false); await Wait(0.15); return true; }
    async Task Other() { foreach (bool d in new[] { true, false }) { Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = d, Position = _ptr, GlobalPosition = _ptr }); await Wait(0.1); } }
    async Task Tap(Godot.Key k) { foreach (bool d in new[] { true, false }) { Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = d }); await Wait(0.1); } }
    async Task Tap(JoyButton b, double hold = 0.1) { Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = true, Device = FakePad.Device }); await Wait(hold); Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = false, Device = FakePad.Device }); await Wait(0.12); }

    async Task Push(float x, float y) { void Set(float k) { Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = x * k, Device = FakePad.Device }); Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = y * k, Device = FakePad.Device }); } Set(1); await Wait(0.12); Set(0); await Wait(0.12); }

    async Task Hands()
    {
        try { await Wait(0.3); if (FakePad.On) { if (What == "lab") await ThumbsLab(); else await ThumbsSurvey(); } else if (What == "lab") await HandsLab(); else await HandsSurvey(); } catch (Exception e) { Check("no errors", false, e.ToString()); }
        Shot.I.Log($"[hands] {(_bad == 0 ? "ALL PASS" : _bad + " FAILED")}"); Shot.I.SaveLog($"res://captures/{_prefix}hands.log"); GetTree().Quit(_bad == 0 ? 0 : 1);
    }

    /// <summary>The small ground by hand: the pointer leads the light; the button held down leads the crawler, and is let go beside a find.</summary>
    async Task ByHand(How how)
    {
        var g = _st.Relief; ulong t0 = Time.GetTicksMsec(); while (!(g.Open && !g.Waiting && g.Show >= 1) && Time.GetTicksMsec() - t0 < 45000) await Wait(0.05); string n = how == How.Drone ? "the scout" : "the crawler"; Check($"the place stands on the table for {n}", g.Open && g.Plan != null && (how == How.Drone ? g.Scout != null : g.Crawl != null)); if (g.Plan is not { } p) return; await Wait(0.3); double t = 0; Vector2? On(float x, float z) => _st.See(g.On(x, z)); int found = 0, took = 0; float far = 0; bool held = false;
        while (g.Open && (g.Scout != null || g.Crawl != null) && t < 70)
        {
            if (g.Scout is { } s) { found = s.Marked.Count; var q = p.Spots.Where(x => !x.Seen).OrderBy(x => GroundPlan.Dist(x.X, x.Z, s.X, s.Z)).FirstOrDefault(); var b = p.Perils.FirstOrDefault(x => !x.Known); if (On(q?.X ?? b?.X ?? 0, q?.Z ?? b?.Z ?? 0) is { } a) Aim(a); }
            else if (g.Crawl is { } c) { took = c.Taken.Count; far = Mathf.Max(far, GroundPlan.Dist(c.X, c.Z, 0, 0)); var q = took >= c.Cases || took > 0 && t > 40 ? null : p.Spots.Where(x => !c.Taken.Contains(x)).OrderBy(x => GroundPlan.Dist(x.X, x.Z, 0, 0)).FirstOrDefault(); float x = q?.X ?? 0, z = q?.Z ?? 0; bool there = GroundPlan.Dist(x, z, c.X, c.Z) < p.R * 0.026f, quake = p.Perils.Any(k => k.Kind == Hazard.Quakes && k.Heat > 0.1f); if (On(x, z) is { } a) Aim(a); bool want = !there && !quake; if (want != held) { held = want; Grip(want); } }
            await Wait(0.08); t += 0.08;
        }
        if (held) Grip(false); if (how == How.Drone) Check("the light finds what it rests on", found > 0, $"{found} of {p.Spots.Count} in {t:0} s"); else Check("it walks where he points and takes what is there", far > p.R * 0.1f && took > 0, $"{took} taken in {t:0} s, {far:0} m out"); Check("and the globe comes back", await Until(() => !g.Open && _st.G.Whole > 0.5f, 8));
    }
    /// <summary>Press at one place, move to another, let go.</summary>
    async Task Drag(Vector2 from, Vector2 to, int steps = 14) { Aim(from); await Wait(0.12); Grip(true); await Wait(0.06); for (int i = 1; i <= steps; i++) { Aim(from.Lerp(to, i / (float)steps)); await Wait(0.025); } await Wait(0.08); Grip(false); await Wait(0.15); }
    async Task HandsSurvey()
    {
        Fresh(); _st.Wake(); await Wait(1); _st.Take(); var sh = _st.Sheet; SurveyRules r() => _d.R; Check("he takes hold of the table", await Until(() => _st.Active && sh.Offers("jar0"), 5)); await Wait(3.2); double day = Game.I.S.Clock.Days, fuel = r().Fuel; var mid = new Vector2(960, 470);
        // turning the globe
        var turn = _st.G.Turn; await Drag(mid, mid + new Vector2(170, 20)); await Wait(0.3); Check("dragging turns the globe", _st.G.Turn.GetRotationQuaternion().AngleTo(turn.GetRotationQuaternion()) > 0.15f); await Drag(mid + new Vector2(170, 20), mid);
        // a pass
        await Click(sh, "lens0"); Check("a click takes a lens", _st.Lens == 0); Aim(mid); await Wait(0.25); Check("the ring follows the hand", _st.Ring != Vector3.Zero); await Drag(new Vector2(800, 520), new Vector2(1120, 430)); Check("letting go starts the pass", r().S.Scanning == Scan.Atmosphere && _st.Lens < 0); Check("it costs fuel", r().Fuel < fuel - 1); Check("the pass takes seconds", await Until(() => r().Here.Passes.Count == 1, 9)); Check("the days moved with it", Game.I.S.Clock.Days > day + 8);
        // the ones that find something: along the best ring, as if he had aimed well
        for (int i = 0; i < 6 && r().Here.Sites.Count(s => r().StageOf(s) == Found.Landing) < 2; i++) { int lens = new[] { 3, 1, 2, 0, 3, 1 }[i]; await Until(() => !r().Busy, 9); await Wait(0.3); await Click(sh, "lens" + lens); var (x, y, z) = r().BestPole((Scan)lens); _st.Go(new Vector3((float)x, (float)y, (float)z)); await Wait(0.2); } await Until(() => !r().Busy, 9); await Wait(0.8);
        var places = sh.Offered.Where(x => x.StartsWith("site")).ToList(); Check("places can be seen and pressed", places.Count >= 2, places.Count + " on the globe"); var land = r().Here.Sites.Where(s => r().StageOf(s) == Found.Landing && sh.Offers("site" + s.Id)).ToList(); Check("somewhere to land", land.Count > 0); if (land.Count == 0) return; var target = land[0];
        await Click(sh, "site" + target.Id); await Wait(0.9); Check("a click opens a place and the days wait", _st.Showing == SurveyTable.Card.Site && _d.Hold); Check("the scout is offered", sh.Offers("scout")); await Click(sh, "scout"); if (TableGround.Plays(target, How.Drone)) await ByHand(How.Drone); Check("the scout goes and comes back", await Until(() => _st.Showing == SurveyTable.Card.Down, 9) && target.Scouted, string.Join(' ', target.Met)); await Click(sh, "ok"); await Wait(0.6);
        // a craft
        await Click(sh, "craft0"); Check("a click picks up a craft", _st.Held != 0); await Wait(0.4); await Click(sh, "site" + target.Id); await Wait(0.8); Check("it can be set on a place", _st.Showing == SurveyTable.Card.Set && sh.Offers("crew") && sh.Offers("self")); fuel = r().Fuel; await Click(sh, "crew"); Check("a crew goes", r().S.Teams.Count == 1 && r().Fuel < fuel - 4 && _st.Held == 0); if (ResourceLoader.Exists("res://assets/models/ext/descender.glb") && DisplayServer.GetName() != "headless") Check("the real craft is outside the glass", _hall!.GetChildren().OfType<LanderPass>().Any()); await Wait(1.5); Check("the days run on their own", !_d.Hold && _d.Rate > 0.5);
        double before = Game.I.S.Clock.Days; Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Godot.Key.Space, Keycode = Godot.Key.Space, Pressed = true }); Aim(new Vector2(960, 1000)); await Wait(1); Check("Space lets the days run", _d.Rush && Game.I.S.Clock.Days > before + 3, $"{Game.I.S.Clock.Days - before:0.0} days in a second"); bool called = await Until(() => _st.Showing is SurveyTable.Card.Call or SurveyTable.Card.Event, 40); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Godot.Key.Space, Keycode = Godot.Key.Space, Pressed = false }); Check("the crew calls, the card opens and the days stop", called && await Until(() => _d.Rate == 0, 0.3)); await Wait(0.8);
        for (int i = 0; i < 4 && _st.Showing == SurveyTable.Card.Event; i++) { await Tap(Godot.Key.Key1); await Wait(0.6); } await Until(() => _st.Showing == SurveyTable.Card.Call, 30); await Wait(0.5);
        if (sh.Offers("c1")) { await Click(sh, "c1"); if (TableGround.Plays(target, How.Crawler)) await ByHand(How.Crawler); await Wait(0.3); Check("he can take them himself", await Until(() => sh.Working == null && _st.Showing is SurveyTable.Card.Call, 9)); await Wait(0.6); } var team = r().S.Teams.FirstOrDefault(); await Click(sh, "c3"); Check("they come up when told", team == null || team.Phase == TeamPhase.Climbing, team?.Phase.ToString() ?? "gone"); Check("nothing is open any more", _st.Showing == SurveyTable.Card.None);
        // the controller
        await Push(-1, 0); string a = sh.Focus; await Push(0, 1); await Push(1, 0); string b = sh.Focus; Check("the stick moves between things", Instrument.Pad && a != "" && b != "" && a != b, $"{a} then {b}"); sh.PointAt("world1"); await Tap(JoyButton.A); await Wait(0.5); Check("another world can be asked about", _st.Showing == SurveyTable.Card.World); _st.Shut();
        // samples, and leaving
        await Until(() => r().S.Teams.Count == 0, 30); await Wait(0.5); if (r().S.Samples.Count > 0) { await Click(sh, "bench"); Check("the bench is one press away", await Until(() => _lab!.Active, 3)); await Wait(1.6); await Tap(Godot.Key.E); Check("and gives him back to the table", await Until(() => !_lab!.Active && !_st.Suspended, 4) && _st.Active); await Wait(0.6); }
        await Tap(Godot.Key.E); Check("E lets go of the table", await Until(() => !_st.Active, 4)); Check("nothing holds the days", !_d.Hold);
    }

    async Task HandsLab()
    {
        Fresh(); FillTray(); ArkModule? m = null; if (!Shot.I.Args.ContainsKey("own")) { m = ArkModule.Create("lab_windows"); m.Position = new Vector3(0, 0, -34); AddChild(m); } _lab = new LabStation { Position = m == null ? new Vector3(0, 1.1f, -31) : Vector3.Zero }; AddChild(_lab); _lab.Fit(m); _lab.OpenBench(); var sh = _lab.Sheet; var r = _d.R; await Wait(2.4);
        SampleState S(Form f, Nature n) { var s = r.S.Samples.First(x => x.Form == f); s.Nature = n; s.Done.Clear(); s.Spoiled = false; return s; } Vector2 At(float x, float y) => _lab.OnScreen(new Vector3(x, y, 0)) ?? Vector2.Zero;
        // warmth: near and held, it answers; let go, it cools
        var film = S(Form.Film, Nature.Useful); _lab.Bring(film.Id); await Wait(1.2); await Click(sh, "testWarm"); Check("a click takes up the cup", _lab.Test == LabTest.Warm); await Wait(0.4); Aim(At(0.04f, _lab.Body!.Top + 0.07f)); await Wait(0.3); Check("nothing happens until it is held", _lab.Warmth < 0.02f && !_lab.Begun); Grip(true); Check("holding it close warms the sample", await Until(() => _lab.Warmth > 0.66f, 6)); Grip(false); await Wait(0.5); Check("a living film moves", _lab.Seen == Reading.Alive && _lab.Body.Wake > 0.4f, $"{_lab.Seen}, moving {_lab.Body.Wake:0.00}"); await Other(); Check("the other button puts the tool down and stays at the bench", _lab.Test == null && _lab.Active);
        // press: down, up, and it springs back
        await Tap(Godot.Key.Key3); Check("the 3 key takes up the press", _lab.Test == LabTest.Press); await Wait(0.5); float top = _lab.Body.Top; for (float k = 0; k <= 1; k += 0.1f) { Aim(At(0, Mathf.Lerp(top + 0.10f, top * 0.55f, k))); await Wait(0.07); } await Wait(0.5); Check("the pad bears down", _lab.Depth > 0.25f, $"depth {_lab.Depth:0.00}"); Aim(At(0, top + 0.12f)); await Wait(1.1); Check("the trace shows what came back", _lab.Trace.Count > 60 && _lab.Trace.TakeLast(60).Max(Mathf.Abs) > 0.05f, $"{_lab.Seen}"); Check("the press goes back by itself and the answer stays", await Until(() => _lab.Test == null && _lab.Answer != null, 4), _lab.Answer?.ToString() ?? "");
        // light, on another one: slide the comb until it locks
        var thread = S(Form.Thread, Nature.Useful); _lab.Bring(thread.Id); await Wait(1.2); await Tap(Godot.Key.Key2); await Wait(1.3); Check("the 2 key takes up the lamp", _lab.Test == LabTest.Light && _lab.Begun); if (_lab.Seen == Reading.Still) { Grip(true); await Wait(0.06); Grip(false); } for (float k = 0; k <= 1 && !_lab.Matched; k += 0.05f) { Aim(At(Mathf.Lerp(0, _lab.Shift, k) / 0.95f, 0.1f)); await Wait(0.08); } await Wait(0.4); Check("the comb locks on the lines", _lab.Matched || _lab.Seen == Reading.Murky, $"{_lab.Seen}, comb {_lab.Comb:0.000}, lines {_lab.Shift:0.000}"); Check("and so does the lamp", await Until(() => _lab.Test == null, 4)); Check("what was done is on record", film.Done.Count == 2 && thread.Done.Count == 1, string.Join(' ', film.Done)); _lab.Bring(film.Id); await Wait(1.2);
        // send it to a Cradle
        int kinds = r.S.Cradles[0].Pieces.Count; await Click(sh, "toCradleA", 0.2); Check("a short press sends nothing", _lab.Sending == null); await Click(sh, "toCradleA", 0.8); Check("holding it down sends it", _lab.Sending == Place.CradleA); Check("it takes in the Cradle", await Until(() => _lab.Said != null, 5) && r.S.Cradles[0].Pieces.Count == kinds + 1, _lab.Said?.Text ?? ""); if (_lab.Gift is { } full && m is LabWindows lw) { Check("he turns round to the table and the jar fills", await Until(() => _lab.Turned && lw.Table.Jars[(int)full].Life != null, 6), full.ToString()); Check("and back to the bench", await Until(() => _lab.Gift == null, 8) && _lab.Active); } await Until(() => _lab.Now != null, 4); await Wait(1); Check("the next one comes up", _lab.Now != null && _lab.Body != null);
        // something dangerous, sent without a test: that Cradle seals and what was in it is gone
        var shell = S(Form.Shell, Nature.Danger); _lab.Bring(shell.Id); await Wait(1.2); int tray = r.S.Samples.Count; await Click(sh, "toCradleA", 0.8); Check("a missed danger seals the Cradle", await Until(() => _lab.Said != null, 5) && _lab.Said!.Sealed && r.S.Cradles[0].Sealed && r.S.Cradles[0].Pieces.Count == 0 && !r.S.Cradles[1].Sealed, _lab.Said?.Text ?? ""); Check("the tray is untouched", r.S.Samples.Count == tray - 1, r.S.Samples.Count + " waiting"); await Wait(5);
        // a controller at the bench
        var was = _lab.Now?.Id; await Tap(JoyButton.RightShoulder); await Wait(1.1); Check("the shoulder buttons change the sample", _lab.Now?.Id != was); string trail = sh.Focus; for (int i = 0; i < 9 && !sh.Focus.StartsWith("test"); i++) { await Push(-1, i % 2 == 0 ? 0 : -0.6f); trail += " " + sh.Focus; } Shot.I.Log($"[hands] the stick went {trail}"); string on = sh.Focus; await Push(0, 1); Check("the pad moves down the tests", sh.Focus != on && sh.Focus.StartsWith("test"), $"{on} then {sh.Focus}"); await Tap(JoyButton.A); Check("A takes up the tool", _lab.Test != null, _lab.Test?.ToString() ?? "none"); await Tap(JoyButton.B); Check("B puts it down", _lab.Test == null && _lab.Active);
        // too much heat kills
        var frond = S(Form.Frond, Nature.Useful); _lab.Bring(frond.Id); await Wait(1.2); await Tap(Godot.Key.Key1); await Wait(0.5); Aim(At(0, _lab.Body!.Top + 0.07f)); Grip(true); Check("too much heat kills it", await Until(() => frond.Spoiled, 9), $"warmth {_lab.Warmth:0.00}, steady {_lab.Steady:0.00}, {_lab.Test?.ToString() ?? "no tool"}, {_lab.Answer}, on the bench {_lab.Now?.Id} of {frond.Id}"); Grip(false); await Until(() => _lab.Test == null, 3); await Click(sh, "toFurnace", 0.8); Check("the furnace takes it", await Until(() => _lab.Said != null, 5) && r.Sample(frond.Id) == null); await Wait(3.6); await Tap(Godot.Key.E); Check("E leaves the bench", await Until(() => !_lab.Active, 3));
    }

    // ================================================================ the same with a controller and nothing else: "--hands 1 --pad 1"
    /// <summary>Everything that can be pressed now can be got to with the stick.</summary>
    void Whole(Instrument s, string where) { var w = s.Ways(); var lost = s.Offered.Where(id => !w.ContainsKey(id)).ToList(); Check($"the stick gets to everything: {where}", lost.Count == 0, lost.Count == 0 ? $"{w.Count} things" : "not to " + string.Join(' ', lost)); }
    /// <summary>Step to a thing with the left stick, as somebody does who sees where it is, and press A.</summary>
    async Task<bool> Thumb(Instrument s, string id, double hold = 0.09, bool press = true)
    {
        var why = await FakePad.Pick(this, s, id, hold, press); if (why != "") Check($"the stick finds {id}", false, why); return why == "";
    }
    /// <summary>The small ground with the stick: it leads the light, or the crawler, which stops beside a find when he lets go.</summary>
    async Task ByThumb(How how)
    {
        var g = _st.Relief; ulong t0 = Time.GetTicksMsec(); while (!(g.Open && !g.Waiting && g.Show >= 1) && Time.GetTicksMsec() - t0 < 45000) await Wait(0.05); string n = how == How.Drone ? "the scout" : "the crawler"; Check($"the place stands on the table for {n}", g.Open && g.Plan != null); if (g.Plan is not { } p) return; double t = 0; int found = 0, took = 0; float far = 0;
        while (g.Open && (g.Scout != null || g.Crawl != null) && t < 70)
        {
            Vector2? goal = null; Vector2 me = default; bool go = true; if (g.Scout is { } s) { found = s.Marked.Count; me = new Vector2(s.X, s.Z); var q = p.Spots.Where(x => !x.Seen).OrderBy(x => GroundPlan.Dist(x.X, x.Z, s.X, s.Z)).FirstOrDefault(); var b = p.Perils.FirstOrDefault(x => !x.Known); goal = new Vector2(q?.X ?? b?.X ?? 0, q?.Z ?? b?.Z ?? 0); }
            else if (g.Crawl is { } c) { took = c.Taken.Count; me = new Vector2(c.X, c.Z); far = Mathf.Max(far, GroundPlan.Dist(c.X, c.Z, 0, 0)); var q = took >= c.Cases || took > 0 && t > 40 ? null : p.Spots.Where(x => !c.Taken.Contains(x)).OrderBy(x => GroundPlan.Dist(x.X, x.Z, 0, 0)).FirstOrDefault(); goal = new Vector2(q?.X ?? 0, q?.Z ?? 0); go = GroundPlan.Dist(goal.Value.X, goal.Value.Y, c.X, c.Z) >= p.R * 0.026f && !p.Perils.Any(k => k.Kind == Hazard.Quakes && k.Heat > 0.1f); }
            if (goal is { } to && _st.See(g.On(to.X, to.Y)) is { } a && _st.See(g.On(me.X, me.Y)) is { } z) FakePad.Left(go && a.DistanceTo(z) > 4 ? (a - z).Normalized() * Mathf.Clamp(a.DistanceTo(z) / 60, 0.45f, 1) : Vector2.Zero); await Wait(0.06); t += 0.06;
        }
        FakePad.Rest(); if (how == How.Drone) Check("the stick leads the light to what is there", found > 0, $"{found} of {p.Spots.Count} in {t:0} s"); else Check("the stick leads the crawler and it takes what is there", far > p.R * 0.1f && took > 0, $"{took} taken in {t:0} s, {far:0} m out"); Check("and the globe comes back", await Until(() => !g.Open && _st.G.Whole > 0.5f, 8));
    }
    async Task ThumbsSurvey()
    {
        Fresh(); _st.Wake(); await Wait(1); _st.Take(); var sh = _st.Sheet; SurveyRules r() => _d.R; await FakePad.Tap(this, JoyButton.DpadLeft); Check("the game knows it is a controller", Pads.On && Instrument.Pad, Pads.Cap("use")); Check("he takes hold of the table", await Until(() => _st.Active && sh.Offers("jar0"), 5)); await Wait(3.2); double fuel = r().Fuel; Whole(sh, "the table");
        var turn = _st.G.Turn; string on = sh.Focus; FakePad.Right(new Vector2(0.9f, 0.1f)); await Wait(0.8); FakePad.Rest(); await Wait(0.3); Check("the right stick turns the globe and picks nothing", _st.G.Turn.GetRotationQuaternion().AngleTo(turn.GetRotationQuaternion()) > 0.15f && sh.Focus == on, $"{on} then {sh.Focus}");
        // the cross steps as the stick does
        on = sh.Focus; await FakePad.Tap(this, JoyButton.DpadLeft); string a = sh.Focus; await FakePad.Tap(this, JoyButton.DpadDown); await FakePad.Tap(this, JoyButton.DpadRight); Check("the cross steps from thing to thing", a != on || sh.Focus != a, $"{on}, {a}, {sh.Focus}");
        // a pass
        await Thumb(sh, "lens0"); Check("A takes a lens", _st.Lens == 0); await Wait(0.2); var ring = _st.Ring; FakePad.Left(new Vector2(0.8f, -0.2f)); await Wait(0.4); FakePad.Rest(); await Wait(0.1); Check("the stick moves the ring", _st.Ring != Vector3.Zero && _st.Ring.AngleTo(ring) > 0.05f); ring = _st.Ring; FakePad.Button(JoyButton.RightShoulder, true); await Wait(0.4); FakePad.Button(JoyButton.RightShoulder, false); await Wait(0.1); Check("the shoulder turns it", _st.Ring.AngleTo(ring) > 0.05f);
        await FakePad.Tap(this, JoyButton.B); Check("B puts the lens back and stays at the table", _st.Lens < 0 && _st.Active); await Thumb(sh, "lens0"); await Wait(0.2); await FakePad.Tap(this, JoyButton.A); Check("A lets the ring go", r().S.Scanning == Scan.Atmosphere && _st.Lens < 0 && r().Fuel < fuel - 1); Check("the pass is made", await Until(() => r().Here.Passes.Count == 1, 9));
        for (int i = 0; i < 6 && r().Here.Sites.Count(s => r().StageOf(s) == Found.Landing) < 2; i++) { int lens = new[] { 3, 1, 2, 0, 3, 1 }[i]; await Until(() => !r().Busy, 9); await Wait(0.3); await Thumb(sh, "lens" + lens); var (x, y, z) = r().BestPole((Scan)lens); _st.Go(new Vector3((float)x, (float)y, (float)z)); await Wait(0.2); } await Until(() => !r().Busy, 9); await Wait(0.8);
        Whole(sh, "places on the globe"); var land = r().Here.Sites.Where(s => r().StageOf(s) == Found.Landing && sh.Offers("site" + s.Id)).ToList(); Check("somewhere to land", land.Count > 0); if (land.Count == 0) return; var target = land[0];
        await Thumb(sh, "site" + target.Id); await Wait(0.9); Check("A opens a place and the days wait", _st.Showing == SurveyTable.Card.Site && _d.Hold); Whole(sh, "a place"); await FakePad.Tap(this, JoyButton.B); Check("B closes the card and stays at the table", _st.Showing == SurveyTable.Card.None && _st.Active); await Wait(0.3); await Thumb(sh, "site" + target.Id); await Wait(0.9);
        if (sh.Offers("scout")) { await Thumb(sh, "scout"); if (TableGround.Plays(target, How.Drone)) await ByThumb(How.Drone); Check("the scout goes and comes back", await Until(() => _st.Showing == SurveyTable.Card.Down, 9) && target.Scouted); Whole(sh, "what the scout saw"); await Thumb(sh, "ok"); await Wait(0.6); } if (_st.Showing != SurveyTable.Card.None) { await FakePad.Tap(this, JoyButton.B); await Wait(0.3); }
        await Thumb(sh, "craft0"); Check("A picks up a craft", _st.Held != 0); await Wait(0.4); Whole(sh, "a craft in his hand"); await FakePad.Tap(this, JoyButton.B); Check("B puts her back", _st.Held == 0 && _st.Active); await Wait(0.2); await Thumb(sh, "craft0"); await Wait(0.3); await Thumb(sh, "site" + target.Id); await Wait(0.8); Check("it can be set on a place", _st.Showing == SurveyTable.Card.Set && sh.Offers("crew") && sh.Offers("self")); Whole(sh, "who goes"); fuel = r().Fuel; await Thumb(sh, "crew"); Check("a crew goes", r().S.Teams.Count == 1 && r().Fuel < fuel - 4 && _st.Held == 0); await Wait(1.5);
        double before = Game.I.S.Clock.Days; FakePad.Triggers(0, 1); await Wait(1); Check("the right trigger lets the days run", _d.Rush && Game.I.S.Clock.Days > before + 3, $"{Game.I.S.Clock.Days - before:0.0} days in a second"); bool called = await Until(() => _st.Showing is SurveyTable.Card.Call or SurveyTable.Card.Event, 40); FakePad.Rest(); Check("the crew calls and the card opens", called); await Wait(0.8);
        for (int i = 0; i < 4 && _st.Showing == SurveyTable.Card.Event; i++) { Whole(sh, "something happened"); await FakePad.Tap(this, JoyButton.B); Check("B does not run away from a question", _st.Showing == SurveyTable.Card.Event && _st.Active); await Thumb(sh, "c0"); await Wait(0.6); } await Until(() => _st.Showing == SurveyTable.Card.Call, 30); await Wait(0.5); Whole(sh, "the crew calls");
        if (sh.Offers("c1")) { await Thumb(sh, "c1"); if (TableGround.Plays(target, How.Crawler)) await ByThumb(How.Crawler); await Wait(0.3); Check("he can take them himself", await Until(() => sh.Working == null && _st.Showing is SurveyTable.Card.Call, 9)); await Wait(0.6); } var team = r().S.Teams.FirstOrDefault(); await Thumb(sh, "c3"); Check("they come up when told", team == null || team.Phase == TeamPhase.Climbing, team?.Phase.ToString() ?? "gone");
        await Wait(0.4); await Thumb(sh, "world1"); await Wait(0.5); Check("another world can be asked about", _st.Showing == SurveyTable.Card.World); Whole(sh, "another world"); await FakePad.Tap(this, JoyButton.B); Check("and left again with B", _st.Showing == SurveyTable.Card.None && _st.Active);
        await Until(() => r().S.Teams.Count == 0, 30); await Wait(0.5); if (r().S.Samples.Count > 0) { Whole(sh, "with samples waiting"); await Thumb(sh, "bench"); Check("the bench is one press away", await Until(() => _lab!.Active, 3)); await Wait(1.6); await FakePad.Tap(this, JoyButton.B); Check("and B gives him back to the table", await Until(() => !_lab!.Active && !_st.Suspended, 4) && _st.Active); await Wait(0.6); }
        await FakePad.Tap(this, JoyButton.B); Check("B lets go of the table", await Until(() => !_st.Active, 4)); Check("nothing holds the days", !_d.Hold);
    }
    async Task ThumbsLab()
    {
        Fresh(); FillTray(); ArkModule? m = null; if (!Shot.I.Args.ContainsKey("own")) { m = ArkModule.Create("lab_windows"); m.Position = new Vector3(0, 0, -34); AddChild(m); } _lab = new LabStation { Position = m == null ? new Vector3(0, 1.1f, -31) : Vector3.Zero }; AddChild(_lab); _lab.Fit(m); _lab.OpenBench(); var sh = _lab.Sheet; var r = _d.R; await FakePad.Tap(this, JoyButton.DpadLeft); await Wait(2.4); Whole(sh, "the bench");
        SampleState S(Form f, Nature n) { var s = r.S.Samples.First(x => x.Form == f); s.Nature = n; s.Done.Clear(); s.Spoiled = false; return s; }
        // warmth: A held, the stick brings it near
        var film = S(Form.Film, Nature.Useful); _lab.Bring(film.Id); await Wait(1.2); await Thumb(sh, "testWarm"); Check("A takes up the cup", _lab.Test == LabTest.Warm); await Wait(0.6); Check("nothing happens until it is held", _lab.Warmth < 0.02f && !_lab.Begun); FakePad.Left(new Vector2(-0.35f, 0.8f)); FakePad.Button(JoyButton.A, true); await Wait(0.7); FakePad.Left(Vector2.Zero); Check("holding A close to it warms the sample", await Until(() => _lab.Warmth > 0.66f, 8), $"{_lab.Warmth:0.00}"); FakePad.Button(JoyButton.A, false); await Wait(0.5); Check("a living film moves", _lab.Seen == Reading.Alive, $"{_lab.Seen}"); await FakePad.Tap(this, JoyButton.B); Check("B puts the tool down and stays at the bench", await Until(() => _lab.Test == null, 1.5) && _lab.Active); await Wait(0.4); if (!_lab.Active) return;
        // press
        await Thumb(sh, "testPress"); Check("A takes up the press", _lab.Test == LabTest.Press); await Wait(0.5); float deep = 0; for (double t = 0; t < 3 && deep < 0.35f; t += 0.03) { FakePad.Left(new Vector2(0, 0.7f)); await Wait(0.03); deep = Mathf.Max(deep, _lab.Depth); if (Shot.I.Arg("tell") != "" && (int)(t * 33) % 10 == 0) GD.Print($"press t {t:0.00} depth {_lab.Depth:0.000} top {_lab.Body?.Top:0.000} test {_lab.Test} seen {_lab.Seen} spoiled {film.Spoiled} left {Input.GetVector("left", "right", "fwd", "back")} {_lab.Told}"); } Check("the pad bears down with the stick", deep > 0.25f && !film.Spoiled, $"depth {deep:0.00}"); FakePad.Left(new Vector2(0, -0.95f)); await Wait(0.6); FakePad.Rest(); Check("let go, the press goes back by itself and the answer stays", await Until(() => _lab.Test == null && _lab.Answer != null, 7), _lab.Answer?.ToString() ?? $"depth {_lab.Depth:0.00}");
        // light
        var thread = S(Form.Thread, Nature.Useful); _lab.Bring(thread.Id); await Wait(1.2); await Thumb(sh, "testLight"); await Wait(1.3); Check("A takes up the lamp", _lab.Test == LabTest.Light && _lab.Begun); if (_lab.Seen == Reading.Still) await FakePad.Tap(this, JoyButton.A); for (double t = 0; t < 9 && !_lab.Matched && _lab.Test != null; t += 0.03) { float off = _lab.Shift - _lab.Comb; FakePad.Left(Mathf.Abs(off) < 0.012f ? Vector2.Zero : new Vector2(Mathf.Sign(off) * Mathf.Clamp(Mathf.Abs(off) * 9, 0.45f, 1), 0)); await Wait(0.03); } FakePad.Rest(); await Wait(0.3); Check("the comb locks on the lines", _lab.Matched || _lab.Seen == Reading.Murky || _lab.Test == null, $"{_lab.Seen}, comb {_lab.Comb:0.000}, lines {_lab.Shift:0.000}"); await Until(() => _lab.Test == null, 4); Check("what was done is on record", thread.Done.Count == 1, string.Join(' ', thread.Done)); await Wait(0.3);
        // dark
        if (sh.Offers("testDark")) { await Thumb(sh, "testDark"); Check("A puts out the light", _lab.Test == LabTest.Dark); Check("and it comes back by itself", await Until(() => _lab.Test == null, 9)); } _lab.Bring(film.Id); await Wait(1.2);
        // send it
        int kinds = r.S.Cradles[0].Pieces.Count; Whole(sh, "the ways out"); await Thumb(sh, "toCradleA", 0.2); Check("a short press sends nothing", _lab.Sending == null); await Thumb(sh, "toCradleA", 0.8); Check("holding A sends it", _lab.Sending == Place.CradleA || _lab.Said != null); Check("it takes in the Cradle", await Until(() => _lab.Said != null, 5) && r.S.Cradles[0].Pieces.Count == kinds + 1, _lab.Said?.Text ?? ""); await Until(() => _lab.Gift == null && _lab.Now != null, 14); await Wait(1.2);
        var was = _lab.Now?.Id; await FakePad.Tap(this, JoyButton.RightShoulder); await Wait(1.1); Check("the shoulder buttons change the sample", _lab.Now?.Id != was); await FakePad.Tap(this, JoyButton.B); Check("B leaves the bench", await Until(() => !_lab.Active, 3));
    }

    async Task Auto(double seconds)
    {
        await Wait(0.3); Fresh(); if (What == "survey") { _st.Wake(); _st.Take(); await Wait(2); } double t0 = Time.GetTicksMsec() / 1000.0; _d.AutoPlay(seconds); var worlds = new HashSet<int>(); bool done = await Until(() => { worlds.Add(_d.R.S.World); return _d.Finished; }, seconds * 1.6 + 5); var got = _d.Result;
        Shot.I.Log($"[auto] {(done ? "finished" : "DID NOT FINISH")} in {Time.GetTicksMsec() / 1000.0 - t0:0.0} s of {seconds:0}: {got.Life.Count} kinds ({string.Join(", ", got.Life.Select(l => l.Name))}), {got.Landings} landings, {got.ScansMade} scans, {worlds.Count} worlds, {got.CraftLost} craft lost, {got.CradlesSealed} Cradles sealed, {got.DaysUsed:0} days, recalled {got.Recalled}, {got.Untested} left untested"); Check("the table is given back", await Until(() => !_st.Active, 4)); Shot.I.SaveLog($"res://captures/{_prefix}auto.log"); GetTree().Quit(done ? 0 : 1);
    }
}

using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the survey and the lab.
///   -- --survey-tests                       run the rule tests and quit
///   -- --states start,site,call,event       set each state up, take captures/sv_NAME.jpg of it, then quit
///   -- --play survey                        leave it running to play by hand
///   -- --hands 1                            play it through real mouse, key and controller events and check what happens (works without a screen)
///   -- --auto 20                            let the survey play itself in 20 seconds and print what came home
/// Survey states: start scan site site_known mid call call_hurt event event2 fleet lost ice ember giant late.
/// Lab states are listed in <see cref="SetLab"/>. Options: --seed n, --settle seconds, --prefix name, --own 1 (the plain chamber, not the ship's lab).
/// </summary>
public partial class TestSurvey : Node3D
{
    [Export] public string What = "survey";
    SpaceView? _space; SurveyDirector _d = null!; SurveyStation _st = null!; readonly List<string> _states = new(); int _i = -1; float _t, _settle; ulong _seed; string _prefix = "sv_";
    static readonly CraftFit[] Craft = { CraftFit.Standard, CraftFit.Armoured, CraftFit.DeepSampler, CraftFit.LongStay };

    public override void _Ready()
    {
        if (Shot.I.Args.ContainsKey("survey-tests"))
        {
            SurveyTests.Log = s => GD.Print(s); bool ok = SurveyTests.RunAll(Godot.FileAccess.GetFileAsString("res://data/survey_rules.json"), Godot.FileAccess.GetFileAsString("res://data/survey_events.json"), 200); GetTree().Quit(ok ? 0 : 1); return;
        }
        _seed = ulong.Parse(Shot.I.Arg("seed", "95")); _settle = (float)Shot.F(Shot.I.Arg("settle", "1.6")); _prefix = Shot.I.Arg("prefix", What == "lab" ? "lab_" : "sv_");
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() });
        var floor = new StaticBody3D { Position = new Vector3(0, -0.5f, 0) }; floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60, 1, 90) } }); AddChild(floor);
        AddChild(new Noah { Position = new Vector3(0, 0.02f, -29) });
        if (What == "survey") { _space = new SpaceView(); AddChild(_space); _space.SetMode(SpaceView.Mode.FarSystem); }
        _d = new SurveyDirector(); AddChild(_d); _states.AddRange(Shot.I.Arg("states", What == "lab" ? "" : "start").Split(',', StringSplitOptions.RemoveEmptyEntries));
        if (What == "survey") { _st = new SurveyStation(); AddChild(_st); }
        if (Shot.I.Args.ContainsKey("hands")) { _states.Clear(); _ = Hands(); } else if (Shot.I.Args.ContainsKey("auto")) { _states.Clear(); _ = Auto(Shot.F(Shot.I.Arg("auto", "20"))); } else CallDeferred(nameof(Next));
    }

    void Next()
    {
        _i++; _t = 0; if (_i >= _states.Count) { if (!Shot.I.Args.ContainsKey("play")) { Shot.I.SaveLog($"res://captures/{_prefix.TrimEnd('_')}.log"); GetTree().Quit(); } return; }
        var state = _states[_i]; try { if (What == "lab") SetLab(state); else SetSurvey(state); } catch (Exception e) { Shot.I.Log($"[test] {state}: {e}"); }
    }

    public override void _Process(double delta)
    {
        if (_i < 0 || _i >= _states.Count || Shot.I.Args.ContainsKey("play") && _states.Count == 1) return; _t += (float)delta; float wait = _settle + (_i == 0 ? 3.4f : 0); if (_t < wait) return;
        Shot.I.Grab($"res://captures/{_prefix}{_states[_i]}.jpg"); if (What == "survey") Shot.I.Log($"[words] {_states[_i]}: {_st.Sheet.Words}, {Engine.GetFramesPerSecond()} fps, can press: {string.Join(' ', _st.Sheet.Offered)}"); else Shot.I.Log($"[fps] {_states[_i]}: {Engine.GetFramesPerSecond()}"); Next();
    }

    // ---------------------------------------------------------------- setting a scene
    void Fresh(double day = Gate4.TravelDays, double fuel = 62, bool jobs = true)
    {
        Game.I.NewGame(); var g = Game.I.S; g.Seed = _seed; g.Stage = Stage.Survey; g.Clock.Days = day; g.Stores.Fuel = fuel; g.Jobs.Craft = Craft.ToList(); if (jobs) { g.Jobs.Quality[Job.Gyroscope] = 0.7; g.Jobs.Quality[Job.FibreArch] = 0.7; g.Jobs.Power = PowerRoute.Sensors; }
        foreach (var f in new[] { "sv_open", "sv_site", "sv_craft", "sv_call", "sv_wait", "sv_lab", "sv_upkeep", "sv_lab_teach" }) g.Flags.Add(f); Say.I.Clear(); _d.Speak = false; _d.Begin();
    }
    void Run(double days, Func<bool>? until = null) { for (double d = 0; d < days; d += 0.25) { Game.I.S.Clock.Days += 0.25; _d.R.Tick(); _d.R.Notes.Clear(); if (until?.Invoke() == true) return; } }
    void Scans(params Scan[] scans) { foreach (var s in scans) { _d.R.StartScan(s); Run(30, () => !_d.R.Busy); } }
    SiteState Good(int skip = 0) => _d.R.Here.Sites.OrderByDescending(s => s.Finds.Count(f => f.Nature == Nature.Useful) - Math.Abs(s.Lon + 14) * 0.02).Skip(skip).First();
    TeamState Send(SiteState s, CraftFit fit) { var c = _d.R.Ready.First(x => x.Fit == fit); _d.R.Launch(s.Id, c.Id); return _d.R.TeamAt(s.Id)!; }

    void SetSurvey(string state)
    {
        var r = () => _d.R; bool open = _st.Active;
        switch (state)
        {
            case "start": Fresh(); break;
            case "scan": Fresh(); r().StartScan(Scan.Heat); Game.I.S.Clock.Days += 4.5; break;
            case "site": Fresh(); Scans(Scan.Atmosphere, Scan.Radio); break;
            case "site_known": Fresh(); Scans(Scan.Atmosphere, Scan.Radio, Scan.Heat, Scan.Night); break;
            case "mid": case "lost": Fresh(); Scans(Scan.Atmosphere, Scan.Night, Scan.Heat); Send(Good(), CraftFit.Standard); Run(12); r().SendHarvester(); Send(Good(1), CraftFit.Armoured); Run(9); Send(Good(2), CraftFit.LongStay); Run(14); r().SendForge(); break;
            case "call": case "call_hurt": Fresh(); Scans(Scan.Atmosphere, Scan.Radio, Scan.Night); var t = Send(Good(), state == "call" ? CraftFit.Standard : CraftFit.LongStay); Run(80, () => t.Phase is TeamPhase.Calling or TeamPhase.Deciding); t.Phase = TeamPhase.Calling; t.Event = ""; Send(Good(1), CraftFit.Armoured); Run(10); t.Finds.Add(new Find { Form = Form.Frond, Kind = "lean_frond", Value = 0.5 }); if (state == "call_hurt") { t.Hurt = true; t.BadNews = true; t.News = r().Data.Hazards[Hazard.Quakes].Hurt; } else if (t.News == "") t.News = r().Data.Truths[r().Site(t.Site)!.Truth].Learnt; break;
            case "event": case "event2": Fresh(); Scans(Scan.Atmosphere, Scan.Heat); var e = Send(Good(), state == "event" ? CraftFit.Standard : CraftFit.Armoured); Run(80, () => e.Phase is TeamPhase.Calling or TeamPhase.Deciding); if (state == "event2") e.Hurt = true; r().StartEvent(e, r().Data.Event(state == "event" ? "breathing_sand" : "early_tide")!); break;
            case "fleet": Fresh(); Scans(Scan.Atmosphere); r().SendHarvester(); r().Run("harvester")!.Event = "hv_storm"; r().Run("harvester")!.CalledAt = Game.I.S.Clock.Days; break;
            case "ice": case "ember": case "giant": Fresh(); Scans(Scan.Atmosphere); r().GoTo(state == "ice" ? 1 : state == "ember" ? 2 : 3); Run(80, () => !r().Busy); if (state != "giant") Scans(Scan.Heat, Scan.Radio); if (_space != null) _ = _space.GoToWorld(r().S.World, 0); break;
            case "late": Fresh(Gate4.TravelDays); Scans(Scan.Atmosphere, Scan.Night, Scan.Heat, Scan.Radio); Run(700); Game.I.S.Stores.Fuel = 29; Send(Good(), CraftFit.Standard); Send(Good(1), CraftFit.LongStay); Run(12); break;
        }
        _d.R.Notes.Clear(); if (_space != null && _space.World != _d.R.S.World) _ = _space.GoToWorld(_d.R.S.World, 0);
        if (!open) _st.Open(new Transform3D(Basis.Identity, new Vector3(0, 1.45f, -34)), SurveyStation.Fov); else _st.Sheet.Begin();
        var pick = state switch { "site" => Good(), "site_known" => Good(1), "ice" or "ember" => _d.R.Here.Sites[1], _ => null }; if (pick != null) GetTree().CreateTimer(open ? 0.3 : 3.2).Timeout += () => _st.Sheet.Press("site" + pick.Id);
        if (state == "lost") { var gone = _d.R.S.Teams[1]; GetTree().CreateTimer(open ? 0.2 : 2.6).Timeout += () => { _d.R.S.Losses.Add(new LossRecord { Craft = gone.Craft, Site = gone.Site, Cause = Hazard.Tide, Skipped = Scan.Radio, RiskLo = 0.08, RiskHi = 0.27, Text = _d.R.Data.Hazards[Hazard.Tide].Gone }); _d.R.CraftOf(gone.Craft)!.Status = CraftStatus.Lost; _d.R.S.Teams.Remove(gone); }; }
        if (state == "mid") GetTree().CreateTimer(open ? 0.4 : 3.6).Timeout += () => _st.Sheet.PointAt("scanRadio");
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
    async Task Tap(Godot.Key k) { foreach (bool d in new[] { true, false }) { Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = d }); await Wait(0.1); } }
    async Task Tap(JoyButton b, double hold = 0.1) { Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = true }); await Wait(hold); Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = false }); await Wait(0.12); }

    async Task Push(float x, float y) { void Set(float k) { Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = x * k }); Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = y * k }); } Set(1); await Wait(0.12); Set(0); await Wait(0.12); }

    async Task Hands()
    {
        try { await Wait(0.3); if (What == "lab") await HandsLab(); else await HandsSurvey(); } catch (Exception e) { Check("no errors", false, e.ToString()); }
        Shot.I.Log($"[hands] {(_bad == 0 ? "ALL PASS" : _bad + " FAILED")}"); Shot.I.SaveLog($"res://captures/{_prefix}hands.log"); GetTree().Quit(_bad == 0 ? 0 : 1);
    }

    async Task HandsSurvey()
    {
        Fresh(); _st.Open(new Transform3D(Basis.Identity, new Vector3(0, 1.45f, -34)), SurveyStation.Fov); var sh = _st.Sheet; var r = _d.R; await Wait(4.2); double day = Game.I.S.Clock.Days;
        Check("nothing is chosen for the player at the start", !sh.Busy && r.S.Scanning == null); await Click(sh, "scanAtmosphere"); Check("a short press starts no pass", r.S.Scanning == null); await Click(sh, "scanAtmosphere", 0.6); Check("holding it down starts a pass", r.S.Scanning == Scan.Atmosphere); Check("the pass runs by in seconds", await Until(() => r.Here.Scans.Contains(Scan.Atmosphere), 9)); await Wait(0.4);
        var places = sh.Offered.Where(x => x.StartsWith("site")).ToList(); Check("several places can be reached", places.Count >= 4, places.Count + " on screen"); await Click(sh, places[0]); Check("a click opens a place", sh.Busy && sh.Offers("land")); await Click(sh, "use2"); await Click(sh, "land", 0.2); Check("a short press doesn't land anybody", r.S.Teams.Count == 0); await Click(sh, "land", 0.8); Check("holding it down launches", r.S.Teams.Count == 1 && !sh.Busy, string.Join(' ', r.S.Teams.Select(t => t.Phase)));
        await Tap(Godot.Key.Key2); Check("number keys start a pass", r.S.Scanning == Scan.Heat || r.Here.Scans.Contains(Scan.Heat)); int guard = 0; while (!sh.Offers("push") && !sh.Offers("choice0") && guard++ < 60) { if (!sh.Busy && !_d.Jumping && !r.Busy) await Tap(Godot.Key.R); await Wait(0.3); }
        Check("the team calls and the clock waits", sh.Busy && _d.Hold); if (sh.Offers("choice0")) { await Tap(Godot.Key.Key1); await Wait(0.8); }
        guard = 0; while (!sh.Offers("push") && guard++ < 80) { if (sh.Offers("choice0")) await Tap(Godot.Key.Key1); else if (!sh.Busy && !_d.Jumping && !r.Busy) await Tap(Godot.Key.R); else if (sh.Offers("goon")) await Click(sh, "goon"); await Wait(0.3); }
        // the same card on a controller
        await Push(1, 0); string a = sh.Focus; await Push(1, 0); if (sh.Focus == a) await Push(-1, 0); string b = sh.Focus; Check("the controller moves between answers", Instrument.Pad && a != "" && b != "" && a != b, $"{a} then {b}"); var team = r.S.Teams.FirstOrDefault(t => t.Phase == TeamPhase.Calling); await Tap(JoyButton.A); Check("A gives the order", team != null && team.Phase != TeamPhase.Calling, team?.Phase.ToString() ?? "no team");
        await Wait(0.6); if (!sh.Busy) { await Tap(JoyButton.RightShoulder); Check("the shoulder buttons go from place to place", sh.Busy); } await Tap(JoyButton.B); await Wait(0.3); Check("B closes the card first", _st.Active && !sh.Busy); await Tap(Godot.Key.Escape); Check("Escape leaves the chair", await Until(() => !_st.Active, 3)); Check("the days moved on", Game.I.S.Clock.Days > day + 20, $"{Game.I.S.Clock.Days - day:0} d");
    }

    async Task HandsLab()
    {
        Fresh(); FillTray(); ArkModule? m = null; if (!Shot.I.Args.ContainsKey("own")) { m = ArkModule.Create("lab_windows"); m.Position = new Vector3(0, 0, -34); AddChild(m); } _lab = new LabStation { Position = m == null ? new Vector3(0, 1.1f, -31) : Vector3.Zero }; AddChild(_lab); _lab.Fit(m); _lab.OpenBench(); var sh = _lab.Sheet; var r = _d.R; await Wait(2.4);
        SampleState S(Form f, Nature n) { var s = r.S.Samples.First(x => x.Form == f); s.Nature = n; s.Done.Clear(); s.Spoiled = false; return s; } Vector2 At(float x, float y) => _lab.OnScreen(new Vector3(x, y, 0)) ?? Vector2.Zero;
        // warmth: near and held, it answers; let go, it cools
        var film = S(Form.Film, Nature.Useful); _lab.Bring(film.Id); await Wait(1.2); await Click(sh, "testWarm"); Check("a click takes up the cup", _lab.Test == LabTest.Warm); await Wait(0.4); Aim(At(0.04f, _lab.Body!.Top + 0.07f)); await Wait(0.3); Check("nothing happens until it is held", _lab.Warmth < 0.02f && !_lab.Begun); Grip(true); Check("holding it close warms the sample", await Until(() => _lab.Warmth > 0.66f, 6)); Grip(false); await Wait(0.5); Check("a living film moves", _lab.Seen == Reading.Alive && _lab.Body.Wake > 0.4f, $"{_lab.Seen}, moving {_lab.Body.Wake:0.00}"); await Tap(Godot.Key.Escape); Check("Escape puts the tool down and stays at the bench", _lab.Test == null && _lab.Active);
        // press: down, up, and it springs back
        await Tap(Godot.Key.Key3); Check("the 3 key takes up the press", _lab.Test == LabTest.Press); await Wait(0.5); float top = _lab.Body.Top; for (float k = 0; k <= 1; k += 0.1f) { Aim(At(0, Mathf.Lerp(top + 0.10f, top * 0.55f, k))); await Wait(0.07); } await Wait(0.5); Check("the pad bears down", _lab.Depth > 0.25f, $"depth {_lab.Depth:0.00}"); Aim(At(0, top + 0.12f)); await Wait(1.1); Check("the trace shows what came back", _lab.Trace.Count > 60 && _lab.Trace.TakeLast(60).Max(Mathf.Abs) > 0.05f, $"{_lab.Seen}"); await Tap(Godot.Key.Escape);
        // light, on another one: slide the comb until it locks
        var thread = S(Form.Thread, Nature.Useful); _lab.Bring(thread.Id); await Wait(1.2); await Tap(Godot.Key.Key2); await Wait(1.3); Check("the 2 key takes up the lamp", _lab.Test == LabTest.Light && _lab.Begun); if (_lab.Seen == Reading.Still) { Grip(true); await Wait(0.06); Grip(false); } for (float k = 0; k <= 1 && !_lab.Matched; k += 0.05f) { Aim(At(Mathf.Lerp(0, _lab.Shift, k) / 0.95f, 0.1f)); await Wait(0.08); } await Wait(0.4); Check("the comb locks on the lines", _lab.Matched || _lab.Seen == Reading.Murky, $"{_lab.Seen}, comb {_lab.Comb:0.000}, lines {_lab.Shift:0.000}"); await Tap(Godot.Key.Escape); Check("what was done is on record", film.Done.Count == 2 && thread.Done.Count == 1, string.Join(' ', film.Done)); _lab.Bring(film.Id); await Wait(1.2);
        // send it to a Cradle
        int kinds = r.S.Cradles[0].Pieces.Count; await Click(sh, "toCradleA", 0.2); Check("a short press sends nothing", _lab.Sending == null); await Click(sh, "toCradleA", 0.8); Check("holding it down sends it", _lab.Sending == Place.CradleA); Check("it takes in the Cradle", await Until(() => _lab.Said != null, 5) && r.S.Cradles[0].Pieces.Count == kinds + 1, _lab.Said?.Text ?? ""); await Wait(3.4); Check("the next one comes up", _lab.Now != null && _lab.Body != null);
        // something dangerous, sent without a test: that Cradle seals and what was in it is gone
        var shell = S(Form.Shell, Nature.Danger); _lab.Bring(shell.Id); await Wait(1.2); int tray = r.S.Samples.Count; await Click(sh, "toCradleA", 0.8); Check("a missed danger seals the Cradle", await Until(() => _lab.Said != null, 5) && _lab.Said!.Sealed && r.S.Cradles[0].Sealed && r.S.Cradles[0].Pieces.Count == 0 && !r.S.Cradles[1].Sealed, _lab.Said?.Text ?? ""); Check("the tray is untouched", r.S.Samples.Count == tray - 1, r.S.Samples.Count + " waiting"); await Wait(5);
        // a controller at the bench
        var was = _lab.Now?.Id; await Tap(JoyButton.RightShoulder); await Wait(1.1); Check("the shoulder buttons change the sample", _lab.Now?.Id != was); for (int i = 0; i < 6 && !sh.Focus.StartsWith("test"); i++) await Push(-1, i % 2 == 0 ? 0 : -0.6f); string on = sh.Focus; await Push(0, 1); Check("the pad moves down the tests", sh.Focus != on && sh.Focus.StartsWith("test"), $"{on} then {sh.Focus}"); await Tap(JoyButton.A); Check("A takes up the tool", _lab.Test != null, _lab.Test?.ToString() ?? "none"); await Tap(JoyButton.B); Check("B puts it down", _lab.Test == null && _lab.Active);
        // too much heat kills
        var frond = S(Form.Frond, Nature.Useful); _lab.Bring(frond.Id); await Wait(1.2); await Tap(Godot.Key.Key1); await Wait(0.5); Aim(At(0, _lab.Body!.Top + 0.07f)); Grip(true); Check("too much heat kills it", await Until(() => frond.Spoiled, 9)); Grip(false); await Tap(Godot.Key.Escape); await Click(sh, "toFurnace", 0.8); Check("the furnace takes it", await Until(() => _lab.Said != null, 5) && r.Sample(frond.Id) == null); await Wait(3.6); await Tap(Godot.Key.Escape); Check("Escape leaves the bench", await Until(() => !_lab.Active, 3));
    }

    async Task Auto(double seconds)
    {
        await Wait(0.3); Fresh(); if (What == "survey") _st.Open(new Transform3D(Basis.Identity, new Vector3(0, 1.45f, -34)), SurveyStation.Fov); double t0 = Time.GetTicksMsec() / 1000.0; _d.AutoPlay(seconds); var worlds = new HashSet<int>(); bool done = await Until(() => { worlds.Add(_d.R.S.World); return _d.Finished; }, seconds * 1.6 + 5); var got = _d.Result;
        Shot.I.Log($"[auto] {(done ? "finished" : "DID NOT FINISH")} in {Time.GetTicksMsec() / 1000.0 - t0:0.0} s of {seconds:0}: {got.Life.Count} kinds ({string.Join(", ", got.Life.Select(l => l.Name))}), {got.Landings} landings, {got.ScansMade} scans, {worlds.Count} worlds, {got.CraftLost} craft lost, {got.CradlesSealed} Cradles sealed, {got.DaysUsed:0} days, recalled {got.Recalled}, {got.Untested} left untested"); Check("the chair is given back", await Until(() => !_st.Active, 4)); Shot.I.SaveLog($"res://captures/{_prefix}auto.log"); GetTree().Quit(done ? 0 : 1);
    }
}

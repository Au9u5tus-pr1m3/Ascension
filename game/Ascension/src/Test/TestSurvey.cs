using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the survey and the lab.
///   -- --survey-tests                       run the rule tests and quit
///   -- --states start,site,call,event       set each state up, take captures/sv_NAME.jpg of it, then quit
///   -- --play survey                        leave it running to play by hand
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
        CallDeferred(nameof(Next));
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
}

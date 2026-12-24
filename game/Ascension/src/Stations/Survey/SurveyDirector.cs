using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Keeps the survey running wherever Noah is. Lets the days run and stops them for every decision, raises alerts,
/// speaks Atlas's lines and flies the landing craft outside. What he sees and touches is <see cref="SurveyTable"/>.
/// Add one to the scene at the Survey stage and call <see cref="Begin"/>. It carries on from a saved survey by itself.
/// </summary>
public partial class SurveyDirector : Node
{
    public static SurveyDirector? I { get; private set; }
    /// <summary>Something needs the player. Kinds: scan, arrived, call, event, fleet, hurt, lost, samples, fuel, early, late, recall, done.</summary>
    public event Action<string, string>? Alert;
    /// <summary>Every note from the rules, for the screens.</summary>
    public event Action<Note>? Noted;
    public SurveyRules R { get; private set; } = null!;
    public bool Begun => R != null;
    /// <summary>True once every craft is aboard and the fleet is ready to leave.</summary>
    public bool Finished => R != null && R.S.Finished;
    /// <summary>What is coming home. The lab can still add to it on the way back.</summary>
    public SurveyResult Result => R.Result();
    /// <summary>False keeps Atlas quiet.</summary>
    public bool Speak = true;
    /// <summary>A choice is in his hands, so the days wait.</summary>
    public bool Hold;
    /// <summary>He has asked for the days to run.</summary>
    public bool Rush;
    /// <summary>Real seconds that one pass and one passage take.</summary>
    public const float PassSeconds = 5.4f, TripSeconds = 7.5f;
    /// <summary>Days a second at this moment.</summary>
    public double Rate { get; private set; }
    /// <summary>Real seconds since anything happened or was done.</summary>
    public float Quiet { get; private set; }
    static SurveyData? _data;

    public override void _EnterTree() { I = this; ProcessPriority = -10; }
    public override void _ExitTree() { if (I == this) I = null; }

    public static SurveyData Data => _data ??= SurveyData.Parse(Godot.FileAccess.GetFileAsString("res://data/survey_rules.json"), Godot.FileAccess.GetFileAsString("res://data/survey_events.json"));

    /// <summary>Start the survey, or pick up a saved one.</summary>
    public void Begin()
    {
        R = new SurveyRules(Game.I.S, Data); if (Finished) return;      // on the way home only the lab is still open
        Game.I.S.Clock.DaysPerSecond = 0;
        if (SpaceView.I is { } v) { if (v.Now != SpaceView.Mode.FarSystem) v.SetMode(SpaceView.Mode.FarSystem); if (v.World != R.S.World) _ = v.GoToWorld(R.S.World, 0); }
        if (R.S.HeadingFor >= 0) Fly();
    }

    // ---------------------------------------------------------------- playing by itself
    SurveyPilot? _pilot; double _autoLeft, _autoSpan; float _autoWait;
    /// <summary>True while the survey is playing itself.</summary>
    public bool AutoPlaying => _pilot != null && !Finished;
    /// <summary>Play a sensible survey through the rules in about this many real seconds: passes, landings, answers, the lab, then home. For automatic playthroughs; the table shows it all.</summary>
    public void AutoPlay(double seconds, bool speak = false) { if (!Begun) Begin(); if (Finished) return; Speak = speak; _pilot = new SurveyPilot(Game.I.S.Seed); _autoSpan = _autoLeft = Math.Max(1, seconds); _autoWait = 0; }
    void Auto(double d)
    {
        // the last tenth is for getting everyone aboard
        _autoLeft -= d; double days = Math.Max(10, R.DaysLeft - 260), span = _autoSpan * 0.9, left = _autoLeft - _autoSpan * 0.1; if (left <= 0 && !R.S.Leaving) R.Leave(); double rate = R.S.Leaving ? 60 / Math.Max(1, _autoSpan * 0.1) : Math.Clamp(days / Math.Max(0.5, left), 0.5, 4 * R.S.WindowDays / span);
        if (SpaceView.I is { Travelling: false } v && v.World != R.S.World) _ = v.GoToWorld(R.S.World, 0);
        Game.I.S.Clock.Days += rate * d; _autoWait -= (float)d; for (int i = 0; i < 12 && _autoWait <= 0 && !Finished; i++) if (!_pilot!.Act(R)) break; if (_autoWait <= 0) _autoWait = (float)Math.Min(0.1, _autoSpan / 600);
    }

    // ---------------------------------------------------------------- time
    /// <summary>Somebody is waiting for an answer.</summary>
    public bool Asked => R.Waiting.Any() || R.S.Runs.Any(r => r.Event != "");
    /// <summary>Something has happened or he has done something: the days go back to their calm pace.</summary>
    public void Touch() => Quiet = 0;

    public override void _Process(double delta)
    {
        if (!Begun || Finished) return; var clock = Game.I.S.Clock; float d = (float)delta; SpaceView.CloudDrift = (float)(R.C.StormSpeed * (clock.Days - R.S.ArrivalDay));
        if (_pilot != null) { clock.DaysPerSecond = 0; if (!GetTree().Paused) Auto(delta); R.Tick(); Drain(); Face(); return; }
        clock.DaysPerSecond = Rate = Pace(d); R.Tick(); Drain(); Face(); Teach();
    }
    /// <summary>
    /// How fast the days go. Never while anybody needs an answer or he has a choice in his hands. A pass and a passage take seconds.
    /// With people down there the days go calmly, and faster the longer nothing happens. With nothing going on they all but stop.
    /// </summary>
    double Pace(float d)
    {
        if (Hold || GetTree().Paused || Game.I.HoldClock || Asked || Game.I.Stage != Stage.Survey) return 0; var c = R.C; double span = Math.Max(1, R.S.BusyUntil - R.S.BusyFrom); if (R.S.Scanning != null) { Quiet = 0; return span / PassSeconds; }
        if (R.S.HeadingFor >= 0) { Quiet = 0; return span / TripSeconds; } Quiet += d; if (!R.Ahead().Any()) return Rush ? c.BriskDaysPerSecond : 0.25;
        double rate = c.DaysPerSecond + (c.BriskDaysPerSecond - c.DaysPerSecond) * Math.Clamp((Quiet - 6) / 8, 0, 1); rate *= 1 + 1.5 * Math.Clamp((Quiet - 20) / 10, 0, 1); return Rush ? Math.Max(rate, c.BriskDaysPerSecond * 1.6) : rate;
    }

    /// <summary>The world keeps the side with the landing sites turned to the glass, as a ship in the right orbit would see it.</summary>
    void Face()
    {
        if (SpaceView.I is not { } v || v.Now != SpaceView.Mode.FarSystem || v.Travelling) return; int w = v.World; if (w >= R.Data.Faces.Length || w == 3) { v.SpinRate = 0.02f; return; }
        float off = Mathf.Wrap(v.Below.Lon - (float)R.Data.Faces[w][1], -180f, 180f), gear = w == 1 ? 0.15f : 1f; v.SpinRate = Mathf.Abs(off) < 0.03f ? 0 : Mathf.Clamp(off * 0.9f, -15, 15) / gear;
    }

    /// <summary>Things that are worth saying once, when they are first true.</summary>
    void Teach()
    {
        if (!Speak || Say.I.Busy) return;
        if (Quiet > 5 && !Hold && R.S.Teams.Count > 0 && R.S.Samples.Count == 0 && SurveyTable.I is { Active: true }) Once("sv_run", "sv_teach_run_1");
        else if (R.S.Landings > 1 && R.S.Harvests == 0 && R.SpareFuel < 22 && !Asked) Once("sv_harvest", "sv_teach_harvest_1");
        else if (R.S.Landings > 1 && !Asked && Enum.GetValues<Want>().Any(w => R.Filled(w) == null && !R.WorldsFor(w).Contains(R.S.World)) && (R.FilledCount > 0 || R.S.Landings > 2)) Once("sv_worlds", "sv_teach_worlds_1");
    }

    // ---------------------------------------------------------------- notes, alerts and lines
    /// <summary>Pass on whatever the rules have to say. Screens call this straight after an order.</summary>
    public void Drain() { while (R.Notes.TryDequeue(out var n)) { Handle(n); Noted?.Invoke(n); } }

    void Stop(string kind, string text) { Quiet = 0; Rush = false; Game.I.S.Clock.Speed = 1; Alert?.Invoke(kind, text); }
    void Handle(Note n)
    {
        var site = n.Site > 0 ? R.Site(n.Site) : null; var where = site != null ? R.SiteName(n.Site) : ""; bool here = site != null && site.World == R.S.World && SpaceView.I is { Travelling: false }; Quiet = 0;
        switch (n.Kind)
        {
            case "scan":
                Stop("scan", R.Data.Scans[R.LastScan].Name); Sfx.I.Play("ui_scan_done", -11, 1, "Ui"); if (n.Text == "landing" && Once("sv_land", "sv_teach_land_1") || n.Text == "trace" && Once("sv_trace", "sv_teach_trace_1")) break;
                if (n.Text == "nothing") Line("scan_none", true); else if (n.Text == "blurred") Line("scan_blur", true); else if (Chance(0.6)) Line("scan_" + R.LastScan switch { Scan.Atmosphere => "air", Scan.Heat => "heat", Scan.Radio => "radio", _ => "night" }, true); break;
            case "arrived": Stop("arrived", ""); Line("arrive_" + new[] { "living", "ice", "ember", "giant" }[R.S.World]); break;
            case "launch": Craft(true, here); if (here) Out(site!, true); _wentAt = Time.GetTicksMsec(); if (Speak && here && !Game.I.S.Flags.Contains("sv_launch")) Say.I.Clear(); if (!Once("sv_launch", "sv_teach_launch_1") && Chance(0.5)) Line("launch", true); break;
            case "call": Stop("call", where); Sfx.I.Play("team_call", -4, 1, "Ui"); if (!Once("sv_call", "sv_teach_call_1") && Chance(0.35)) Line("call", true); break;
            case "event": Stop("event", where); Sfx.I.Play("team_call", -4, 1.12f, "Ui"); if (Chance(0.6)) Line("event", true); break;
            case "hurt": Stop("hurt", where); Sfx.I.Play("ui_warning", -9, 1, "Ui"); Line("hurt"); break;
            case "lost": Stop("lost", where); Sfx.I.Play("team_lost", -2, 1, "Ui"); Line("lost"); break;
            case "lifted": if (here) Out(site!, false); break;
            case "stay": Line("stay", true); break;
            case "home": Craft(false, false); foreach (var c in R.S.Craft.Where(c => c.Status == CraftStatus.Damaged).ToArray()) R.Repair(c.Id); if (n.Text != "0") { Alert?.Invoke("samples", where); if (!Once("sv_lab", "sv_teach_lab_1")) Line("home", true); } else Line("homeempty", true); break;
            case "wilt": Alert?.Invoke("samples", where); Line("wilt", true); break;
            case "fuel": Stop("fuel", ""); Sfx.I.Play("ui_warning", -10, 1, "Ui"); Line("fuel"); break;
            case "fuelno": Sfx.I.Play("ui_warning", -10, 1.1f, "Ui"); Line("fuelno"); break;
            case "fuelturn": Stop("fuel", ""); Line("fuelturn"); break;
            case "fleetcall": Stop("fleet", ""); Sfx.I.Play("team_call", -6, 0.9f, "Ui"); Line("fleetcall", true); break;
            case "fleethome": Alert?.Invoke("fleet", n.Text); Line(n.Text, true); break;
            case "craft": Line("craft", true); break;
            case "scouted": Line("scouted"); break;
            case "guided": Line(n.Text == "0" ? "guidedbad" : "guided", true); break;
            case "back": foreach (var c in R.S.Craft.Where(c => c.Status == CraftStatus.Damaged).ToArray()) R.Repair(c.Id); break;
            case "early": Stop("early", ""); Sfx.I.Play("ui_warning", -8, 0.94f, "Ui"); Line("early"); break;
            case "late": Stop("late", ""); Sfx.I.Play("ui_alert", -2, 1, "Ui"); Line("late"); break;
            case "recall": Stop("recall", ""); Sfx.I.Play("ui_alert", 0, 1, "Ui"); if (Speak) Say.I.Clear(); Line("recall"); break;
            case "done": Stop("done", ""); Game.I.S.Clock.DaysPerSecond = 0; if (!R.S.Recalled) Line(R.KindsHome switch { >= 3 => "donegood", > 0 => "donesome", _ => "donepoor" }); break;
        }
    }
    /// <summary>A craft goes or comes. By the launch bay he hears all of it; anywhere else in the ship it is a weight let go or set down, a long way off through the hull. In the lab she passes the windows and is heard there.</summary>
    static void Craft(bool goes, bool seen)
    {
        if (Landing.Away) return; string at = Ark.I?.Here ?? ""; if (at == "hangar") return;      // there he sees her go, and Hangar.cs is heard
        if (at is "crawler_bay" or "heat_exchange") { Sfx.I.Play(goes ? "craft_launch" : "craft_return", -13); return; }
        if (!(goes && seen && LabWindows.I is { Inside: true })) Sfx.I.Play("craft_dock", -7, goes ? 1.12f : 1, "Ship");
    }
    /// <summary>A craft drops away or comes back: past the lab's windows while he stands there, and over the world for whoever looks from the bridge.</summary>
    void Out(SiteState s, bool down)
    {
        if (SpaceView.I is not { } v) return; v.FlyCraft((float)s.Lat, (float)s.Lon, down, 8);
        if (_pilot == null && LabWindows.I is { Inside: true, Visible: true } hall && GetTree().GetNodesInGroup("lander_pass").Count == 0) { var to = v.SurfacePoint((float)s.Lat, (float)s.Lon) is { } p ? p : v.WorldCentre + v.SurfaceNormal((float)s.Lat, (float)s.Lon) * v.GlobeRadius; LanderPass.Fly(hall, hall.GlobalBasis.Inverse() * LabWindows.Seen(to.Normalized()), down); }
    }

    static bool Chance(double p) => GD.Randf() < p;
    static readonly Dictionary<string, string[]> Sets = new();
    /// <summary>One line from a set in data/lines_survey.json. Small talk is dropped if Atlas is already speaking.</summary>
    public void Line(string set, bool small = false)
    {
        if (!Speak || (small && Say.I.Busy)) return;
        if (!Sets.TryGetValue(set, out var ids)) { var l = new List<string>(); for (int i = 1; Say.I.Has($"sv_{set}_{i}"); i++) l.Add($"sv_{set}_{i}"); Sets[set] = ids = l.ToArray(); if (ids.Length == 0) GD.PushWarning($"[survey] no lines for '{set}'"); }
        if (ids.Length > 0) Say.I.OneOf(ids);
    }
    /// <summary>Lines that teach something, said once in a game. True when they were said now.</summary>
    public bool Once(string flag, params string[] ids) { if (!Speak || !Game.I.S.Flags.Add(flag)) return false; foreach (var id in ids) Say.I.While(() => !Late(id), id); return true; }
    ulong _wentAt;
    /// <summary>A lesson whose moment has passed is left out: he has done the thing already, or it is over.</summary>
    bool Late(string id)
    {
        var s = R.S; bool looked = s.Scanning != null || s.Worlds.Any(w => w.Passes.Count > 0), down = s.Landings > 0, tested = s.Samples.Any(x => x.Done.Count > 0), sent = s.Cradles.Any(c => c.Pieces.Count > 0 || c.Sealed); return id switch
        {
            "sv_teach_ring_1" => looked, "sv_teach_trace_1" => down || R.Here.Sites.Any(x => R.StageOf(x) == Found.Landing), "sv_teach_land_1" => down || SurveyTable.I is { Held: not 0 }, "sv_teach_fit_1" => down || SurveyTable.I is { Held: 0 }, "sv_teach_launch_1" => Time.GetTicksMsec() - _wentAt > 3500,
            "sv_teach_storm_1" or "sv_teach_scout_1" => SurveyTable.I is not { Showing: SurveyTable.Card.Site or SurveyTable.Card.Set }, "sv_teach_call_1" or "sv_teach_guide_1" or "sv_teach_guide_2" => !R.Waiting.Any(), "sv_teach_fly_1" or "sv_teach_lead_1" => SurveyTable.I is not { Relief.Open: true }, "sv_teach_run_1" => Asked || !R.Ahead().Any(), "sv_teach_lab_1" => s.Samples.Count == 0 || LabStation.AtWork,
            "sv_lab_open_1" => !LabStation.AtWork || tested, "sv_lab_teach_1" or "sv_lab_teach_2" => !LabStation.AtWork || tested || sent, "sv_lab_teach_3" => !LabStation.AtWork || sent, _ => false
        };
    }

    // ---------------------------------------------------------------- orders that also move something outside
    public Act Do(Func<SurveyRules, Act> order) { var a = order(R); if (!a.Ok && a.Why != "") Sfx.I.Play("ui_back", -10, 0.8f, "Ui"); Quiet = 0; Drain(); return a; }
    /// <summary>Let the ring go. pole is in the world's own frame.</summary>
    public Act StartPass(Scan s, Vector3 pole) { var a = Do(r => r.StartPass(s, pole.X, pole.Y, pole.Z)); return a; }
    public Act GoTo(int world) { var a = Do(r => r.GoTo(world)); if (a.Ok) Fly(); return a; }
    void Fly() { if (SpaceView.I is { } v) _ = v.GoToWorld(R.S.HeadingFor, TripSeconds); }

    /// <summary>What needs the player now, most pressing first: for the strip of alert icons (UI-20).</summary>
    public IEnumerable<(string kind, string text)> Needs()
    {
        if (!Begun || Finished) yield break;
        foreach (var t in R.Waiting) yield return (t.Phase == TeamPhase.Deciding ? "event" : "call", R.SiteName(t.Site));
        foreach (var r in R.S.Runs) if (r.Event != "") yield return ("fleet", r.Who);
        if (R.S.Samples.Count > 0) yield return ("samples", R.S.Samples.Count.ToString());
    }
}

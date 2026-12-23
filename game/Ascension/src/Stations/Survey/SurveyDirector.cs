using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Keeps the survey running wherever Noah is. Moves the rules on with the ship's clock, raises alerts,
/// speaks Atlas's lines, flies the landing craft outside the glass, and lets quiet stretches run by quickly.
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
    /// <summary>A decision is on the screen, so the in-world clock waits.</summary>
    public bool Hold;
    /// <summary>The survey screen is open: scans and passages run by in seconds.</summary>
    public bool AutoRun;
    static SurveyData? _data;
    double _jumpTo = -1, _jumpRate; float _quiet;

    public override void _EnterTree() { I = this; ProcessPriority = 10; }
    public override void _ExitTree() { if (I == this) I = null; }

    public static SurveyData Data => _data ??= SurveyData.Parse(Godot.FileAccess.GetFileAsString("res://data/survey_rules.json"), Godot.FileAccess.GetFileAsString("res://data/survey_events.json"));

    /// <summary>Start the survey, or pick up a saved one.</summary>
    public void Begin()
    {
        R = new SurveyRules(Game.I.S, Data); if (Finished) return;      // on the way home only the lab is still open
        Game.I.S.Clock.DaysPerSecond = R.C.DaysPerSecond;
        if (SpaceView.I is { } v) { if (v.Now != SpaceView.Mode.FarSystem) v.SetMode(SpaceView.Mode.FarSystem); if (v.World != R.S.World) _ = v.GoToWorld(R.S.World, 0); }
        if (R.S.HeadingFor >= 0) Fly();
    }

    // ---------------------------------------------------------------- playing by itself
    SurveyPilot? _pilot; double _autoLeft, _autoSpan; float _autoWait;
    /// <summary>True while the survey is playing itself.</summary>
    public bool AutoPlaying => _pilot != null && !Finished;
    /// <summary>Play a sensible survey through the rules in about this many real seconds: scans, landings, answers, the lab, then home. For automatic playthroughs.</summary>
    public void AutoPlay(double seconds, bool speak = false) { if (!Begun) Begin(); if (Finished) return; Speak = speak; _pilot = new SurveyPilot(Game.I.S.Seed); _autoSpan = _autoLeft = Math.Max(1, seconds); _autoWait = 0; }
    void Auto(double d)
    {
        // the last tenth is for getting everyone aboard
        _autoLeft -= d; double days = R.DaysLeft, span = _autoSpan * 0.9, left = _autoLeft - _autoSpan * 0.1; if (left <= 0 && !R.S.Leaving) R.Leave(); double rate = R.S.Leaving ? 60 / Math.Max(1, _autoSpan * 0.1) : Math.Clamp(days / Math.Max(0.5, left), 0.5, 4 * R.S.WindowDays / span);
        if (SpaceView.I is { Travelling: false } v && v.World != R.S.World) _ = v.GoToWorld(R.S.World, 0);
        Game.I.S.Clock.Days += rate * d; _autoWait -= (float)d; for (int i = 0; i < 12 && _autoWait <= 0 && !Finished; i++) if (!_pilot!.Act(R)) break; if (_autoWait <= 0) _autoWait = (float)Math.Min(0.1, _autoSpan / 600);
    }

    // ---------------------------------------------------------------- time
    public bool Jumping => _jumpTo > Game.I.S.Clock.Days;
    /// <summary>Run the clock on to a day, over some real seconds. Stops early if anybody needs the player.</summary>
    public void Jump(double day, double seconds) { double now = Game.I.S.Clock.Days; if (day <= now) return; _jumpTo = day; _jumpRate = (day - now) / Math.Max(0.2, seconds); }
    public void StopJump() => _jumpTo = -1;
    /// <summary>Run on until the next thing happens.</summary>
    public void RunOn()
    {
        if (!Begun || Finished || Hold || R.Waiting.Any() || R.S.Runs.Any(r => r.Event != "")) return;
        double now = Game.I.S.Clock.Days, next = R.Ahead().Select(a => a.day).Where(d => d > now + 0.01).DefaultIfEmpty(now + 25).Min(); Jump(next + 0.02, Math.Clamp((next - now) * 0.055, 0.7, 2.8));
    }

    public override void _Process(double delta)
    {
        if (!Begun || Finished) return; var clock = Game.I.S.Clock; if (_pilot != null) { clock.DaysPerSecond = 0; if (!GetTree().Paused) Auto(delta); R.Tick(); Drain(); Face(); return; } bool stopped = Hold || GetTree().Paused || Game.I.HoldClock;
        clock.DaysPerSecond = Hold ? 0 : R.C.DaysPerSecond;
        if (AutoRun && !stopped && R.Busy && !Jumping && !R.Waiting.Any()) Jump(R.S.BusyUntil + 0.02, Math.Max(1.2, (R.S.BusyUntil - clock.Days) / (R.S.BusyUntil - R.S.BusyFrom) * (R.S.Scanning != null ? 4.2 : 6.5)));
        if (Jumping && !stopped) { clock.Days = Math.Min(_jumpTo, clock.Days + _jumpRate * delta); if (clock.Days >= _jumpTo - 1e-6) _jumpTo = -1; }
        R.Tick(); Drain(); Face();
        if (AutoRun && !stopped && !Jumping) { _quiet += (float)delta; if (_quiet > 6 && R.S.Teams.Count > 0 && !R.Waiting.Any()) Once("sv_wait", "sv_teach_wait_1"); }
        if (R.S.Landings > 0 && R.Run("harvester") == null && R.SpareFuel < 26) Once("sv_upkeep", "sv_teach_upkeep_1");
    }

    /// <summary>The world keeps the side with the landing sites turned to the glass, as a ship in the right orbit would see it.</summary>
    void Face()
    {
        if (SpaceView.I is not { } v || v.Now != SpaceView.Mode.FarSystem || v.Travelling) return; int w = v.World; if (w >= R.Data.Faces.Length || w == 3) { v.SpinRate = 0.02f; return; }
        float off = Mathf.Wrap(v.Below.Lon - (float)R.Data.Faces[w][1], -180f, 180f), gear = w == 1 ? 0.15f : 1f; v.SpinRate = Mathf.Abs(off) < 0.03f ? 0 : Mathf.Clamp(off * 0.9f, -15, 15) / gear;
    }

    // ---------------------------------------------------------------- notes, alerts and lines
    /// <summary>Pass on whatever the rules have to say. Screens call this straight after an order.</summary>
    public void Drain() { while (R.Notes.TryDequeue(out var n)) { Handle(n); Noted?.Invoke(n); } }

    void Stop(string kind, string text) { StopJump(); Game.I.S.Clock.Speed = 1; Alert?.Invoke(kind, text); }
    void Handle(Note n)
    {
        var site = n.Site > 0 ? R.Site(n.Site) : null; var where = site != null ? R.SiteName(n.Site) : ""; bool here = site != null && site.World == R.S.World && SpaceView.I is { Travelling: false }; _quiet = 0;
        switch (n.Kind)
        {
            case "scan": Stop("scan", R.Data.Scans[R.LastScan].Name); Sfx.I.Play("ui_scan_done", -6, 1, "Ui"); if (n.Text == "clear" || Chance(0.6)) Line("scan_" + R.LastScan switch { Scan.Atmosphere => "air", Scan.Heat => "heat", Scan.Radio => "radio", _ => "night" }); else Line("scan_blur"); Once("sv_site", "sv_teach_site_1"); break;
            case "arrived": Stop("arrived", ""); Line("arrive_" + new[] { "living", "ice", "ember", "giant" }[R.S.World]); break;
            case "launch": Sfx.I.Play("craft_launch", -4); if (here) SpaceView.I?.FlyCraft((float)site!.Lat, (float)site.Lon, true, 8); if (Chance(0.6)) Line("launch", true); break;
            case "landed": Sfx.I.Play("craft_entry", -16); break;
            case "call": Stop("call", where); Sfx.I.Play("team_call", -4, 1, "Ui"); if (!Once("sv_call", "sv_teach_call_1") && Chance(0.4)) Line("call", true); break;
            case "event": Stop("event", where); Sfx.I.Play("team_call", -4, 1.12f, "Ui"); if (Chance(0.7)) Line("event", true); break;
            case "hurt": Stop("hurt", where); Sfx.I.Play("ui_warning", -4, 1, "Ui"); Line("hurt"); break;
            case "lost": Stop("lost", where); Sfx.I.Play("team_lost", 0, 1, "Ui"); Line("lost"); break;
            case "lifted": if (here) SpaceView.I?.FlyCraft((float)site!.Lat, (float)site.Lon, false, 8); break;
            case "stay": Line("stay", true); break;
            case "home": Sfx.I.Play("craft_return", -5); if (n.Text != "0") { Alert?.Invoke("samples", where); if (!Once("sv_lab", "sv_teach_lab_1")) Line("home", true); } else Line("homeempty", true); break;
            case "wilt": Alert?.Invoke("samples", where); Line("wilt", true); break;
            case "fuel": Stop("fuel", ""); Sfx.I.Play("ui_warning", -8, 1, "Ui"); Line("fuel"); break;
            case "fuelno": Sfx.I.Play("ui_warning", -6, 1, "Ui"); Line("fuelno"); break;
            case "fuelturn": Stop("fuel", ""); Line("fuelturn"); break;
            case "fleetcall": Stop("fleet", ""); Sfx.I.Play("team_call", -6, 0.9f, "Ui"); Line("fleetcall", true); break;
            case "fleethome": Alert?.Invoke("fleet", n.Text); Line(n.Text, true); break;
            case "craft": Line("craft", true); break;
            case "early": Stop("early", ""); Sfx.I.Play("ui_warning", -4, 1, "Ui"); Line("early"); break;
            case "late": Stop("late", ""); Sfx.I.Play("ui_alert", -2, 1, "Ui"); Line("late"); break;
            case "recall": Stop("recall", ""); Sfx.I.Play("ui_alert", 0, 1, "Ui"); if (Speak) Say.I.Clear(); Line("recall"); break;
            case "done": Stop("done", ""); Game.I.S.Clock.DaysPerSecond = 0; if (!R.S.Recalled) Line(R.KindsHome >= 3 ? "donegood" : "donepoor"); break;
        }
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
    public bool Once(string flag, params string[] ids) { if (!Speak || !Game.I.S.Flags.Add(flag)) return false; Say.I.Queue(ids); return true; }

    // ---------------------------------------------------------------- orders that also move something outside
    public Act Do(Func<SurveyRules, Act> order) { var a = order(R); if (!a.Ok && a.Why != "") Sfx.I.Play("ui_back", -10, 0.8f, "Ui"); Drain(); return a; }
    public Act StartScan(Scan s) { var a = Do(r => r.StartScan(s)); if (a.Ok) Sfx.I.Play("ui_scan_loop", -14, 1, "Ui"); return a; }
    public Act GoTo(int world) { var a = Do(r => r.GoTo(world)); if (a.Ok) Fly(); return a; }
    void Fly() { double days = Math.Max(1, R.S.BusyUntil - Game.I.S.Clock.Days); if (SpaceView.I is { } v) _ = v.GoToWorld(R.S.HeadingFor, (float)(AutoRun ? 6.5 : days / R.C.DaysPerSecond)); }

    /// <summary>What needs the player now, most pressing first: for the strip of alert icons (UI-20).</summary>
    public IEnumerable<(string kind, string text)> Needs()
    {
        if (!Begun || Finished) yield break;
        foreach (var t in R.Waiting) yield return (t.Phase == TeamPhase.Deciding ? "event" : "call", R.SiteName(t.Site));
        foreach (var r in R.S.Runs) if (r.Event != "") yield return ("fleet", r.Who);
        if (R.S.Samples.Count > 0) yield return ("samples", R.S.Samples.Count.ToString());
    }
}

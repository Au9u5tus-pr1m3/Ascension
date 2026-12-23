using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>The flight: leaving Neptune, the weeks between, the stop at the gate, the jump, and the first look at the far side.</summary>
public partial class Expedition
{
    // ---------------------------------------------------------------- 5. launch
    const float TurnTime = 17f, BurnTime = 44f;
    async Task Launch()
    {
        if (_cold) { Stand(Stage.Launch); await Arrive("glass_bridge", OnBridge, 0); }
        if (!H.Settled) { Lead("glass_bridge", "Take the chair", "The launch switch is on the right arm"); await Seated(); }
        Say.Queue("pl_ok"); await Throw(0, "Lift the launch guard", "Launch", "Launch", "The first switch on the right arm");
        double fuel0 = S.Stores.Fuel; Sfx.I.Play("launch_clamps", 0, 1, "Ship"); await Wait(1.6); Say.Queue("la_go"); await Wait(2.0);

        // The ship comes about on its side jets: the sky wheels until the gate stands ahead over the curve of the planet.
        S.Clock.DaysPerSecond = 0.0004; var sight = new SkySight { Locked = true, Label = "Gate 4", Sub = "coming about", Target = Space.GateDirection }; Hud.I.AddChild(sight); var jets = SideJets.I; bool said = false; int n = 0; H.LookAhead(0.5f, 0.0f);
        (float at, SideJets.Side side, float hold)[] puffs = { (0.0f, SideJets.Side.ToPort, 0.9f), (0.5f, SideJets.Side.PortUp, 0.6f), (1.5f, SideJets.Side.ToPort, 0.6f), (3.1f, SideJets.Side.ToPort, 0.35f), (12.2f, SideJets.Side.ToStarboard, 0.8f), (12.9f, SideJets.Side.StarboardUp, 0.6f), (14.0f, SideJets.Side.ToStarboard, 0.5f), (15.6f, SideJets.Side.ToStarboard, 0.25f) };
        await Over(TurnTime, k =>
        {
            float s = k * TurnTime; while (n < puffs.Length && s >= puffs[n].at) { jets?.Fire(puffs[n].side, puffs[n].hold, n is 0 or 4 ? 2 : -2); Fly.Jolt = 0.0022f; n++; }
            Space.Turn = Swing(k); sight.Target = Space.GateDirection; H.Press = 0; if (s > 2.4f && !said) { said = true; Say.Queue("la_turn"); } if (s > 3f) H.LookFree();
        });
        Space.Turn = 1; sight.Target = Space.GateDirection; sight.Sub = $"dead ahead, {Gate4.RangeAu:0} AU"; _ = Later(9, () => { if (IsInstanceValid(sight)) sight.Finish(); }); await Wait(0.6); Say.Queue("la_ahead"); await Wait(0.8); if (Fleet.I is { } fl) fl.Burn = 1; await Wait(1.8);     // the others go first

        // Only then do the engines push. It starts as a lean and never stops growing.
        Fly.Ignite(); S.Clock.DaysPerSecond = 0.012; Sfx.I.Music("mus_cruise", 20, -9, true); var plan = Plan; _ = Later(7, () => Say.Queue("la_shake")); _ = Later(21, () => Say.Queue("la_bye")); _ = Later(BurnTime - 6, () => Say.Queue("la_cut"));
        await Over(BurnTime, k =>
        {
            float s = k * BurnTime, build = Mathf.Clamp((s - 3.0f) / 14f, 0, 1); Fly.Thrust = Mathf.Lerp(0.14f, 1f, build * build * (3 - 2 * build)) * (0.93f + 0.07f * Mathf.Sin(s * 0.9f)); Space.Away = SpaceView.Flown(Mathf.Clamp((s - 3.0f) / (BurnTime - 3f), 0, 1));
            H.Press = 0.075f * Fly.Thrust; H.Wide = 5f * build; S.Stores.Fuel = fuel0 - plan.Fuel * 0.55 * k;
        });
        Fly.Cut(); if (Fleet.I is { } fl2) fl2.Burn = 0; H.Press = -0.03f; _ = Settle(2.5f); Space.SetMode(SpaceView.Mode.Cruise); S.Clock.DaysPerSecond = 0; Hud.I.Bars(0); await Wait(4.0); await Say.Line("la_quiet"); H.Strapped = false; H.ResetSwitches(); Hud.I.Clean = false; Say.Queue("la_up"); S.FlightProgress = 0.01; Open.Clear();
    }
    /// <summary>A push, a long even turn, and a stop.</summary>
    static float Swing(float k) { const float A = 0.24f, B = 0.72f, Peak = 1f / (B - A + (A + 1 - B) * 0.5f); return Mathf.Clamp(Peak * (k < A ? 0.5f * k * k / A : k < B ? 0.5f * A + k - A : 0.5f * A + B - A + (k - B) - 0.5f * (k - B) * (k - B) / (1 - B)), 0, 1); }
    /// <summary>Let the seat and the view come back to rest.</summary>
    async Task Settle(float seconds) { float p = H.Press, w = H.Wide; await Over(seconds, k => { H.Press = p * (1 - Ease(k)); H.Wide = w * (1 - Ease(k)); }); }
    async Task Later(double s, Action a) { try { await Wait(s); a(); } catch (OperationCanceledException) { } catch (ObjectDisposedException) { } }

    // ---------------------------------------------------------------- 6. cruise
    /// <summary>Three jobs on the way out, one after another down the spine, then bed. The others come later: fitting the craft before the survey, the hole in the skin and the heat exchange on the way home.</summary>
    static readonly (Job job, string call)[] Outbound = { (Job.FibreArch, "jb_fibre_call"), (Job.Gyroscope, "jb_gyro_call"), (Job.Switchgear, "jb_switch_call") }, Inbound = { (Job.Airlock, "jb_air_call"), (Job.HeatExchange, "jb_heat_call") };
    public const double CruiseEnd = 0.985;
    /// <summary>Raised when something needs him, so a sleeper can be woken.</summary>
    public event Action<string>? Needed;
    /// <summary>True once the work is done and he may sleep the rest of the way.</summary>
    public bool MaySleep { get; private set; }

    async Task Cruise()
    {
        if (_cold) { Stand(Stage.Cruise); await Arrive("glass_bridge", OnBridge, 180); }
        double span = Plan.Days; Sfx.I.Music("mus_cruise", 4, -10, true); if (First("cruise_on")) { await Wait(1); Say.Queue("cr_1"); }
        await Leg(Outbound, "cr_bed", "cr_bed2", CruiseEnd, 1 / 6.0, span, p => { Space.Voyage = (float)p; Space.Away = 60 + (float)p * 1e5f; if (H.Active) H.Readout = Readout(p, span); }, "Under way to Gate 4");
        Needed?.Invoke("gate");
    }

    /// <summary>One long leg of the voyage: the jobs one at a time, then bed. Days pass by themselves; asleep they fly.</summary>
    async Task Leg((Job job, string call)[] jobs, string bed, string bedLeft, double end, double rate, double span, Action<double> show, string title)
    {
        Open.Clear(); MaySleep = false; double since = 0; int at = 0; string leg = title.Contains("home") ? "in" : "out"; while (at < jobs.Length && (S.Jobs.Done(jobs[at].job) || Flag($"leg_{leg}_{at}"))) { if (!S.Jobs.Done(jobs[at].job)) Open.Add(jobs[at].job); at++; }
        Board(title); show(S.FlightProgress);
        while (S.FlightProgress < end)
        {
            await Frame(); double dt = GetTree().Paused ? 0 : GetProcessDeltaTime() * Say.Pace; bool held = Game.I.HoldClock || GetTree().Paused; S.Clock.DaysPerSecond = rate; if (!held) S.FlightProgress = Math.Min(end, S.FlightProgress + GetProcessDeltaTime() * rate * S.Clock.Speed * S.Clock.Boost / span); show(S.FlightProgress);
            if (held || Sleeper.I is { Asleep: true }) continue; since += dt; bool free = Open.Count == 0;
            // the next job comes a little after the last is done, or after a good while if he lets it lie
            if (at < jobs.Length && (at == 0 ? since > 9 : free ? since > 14 : since > 260)) { var (job, call) = jobs[at]; S.Flags.Add($"leg_{leg}_{at}"); at++; since = 0; if (!S.Jobs.Done(job)) { Open.Add(job); Needed?.Invoke("job"); Sfx.I.Play("ui_objective", -4, 0.9f, "Ui"); Say.Queue(call); } Board(title); }
            if (MaySleep && Awake) { MaySleep = false; Board(title); }
            if (at >= jobs.Length && !MaySleep && !Awake && (free ? since > 7 : since > 200)) { MaySleep = true; Say.Queue(free ? bed : bedLeft); Board(title); }
        }
        S.Clock.DaysPerSecond = 0; S.Clock.Speed = 1; S.Clock.Boost = 1; MaySleep = false;
    }
    /// <summary>For tests: the work is over and the bed is his.</summary>
    public void MayRest() { Open.Clear(); MaySleep = true; Board(); }
    /// <summary>He has been woken for the end of this leg and stays up for it.</summary>
    bool Awake => S.Stage == Stage.Homeward && S.FlightProgress > 0.82;
    static string Readout(double p, double span) => $"{Gate4.RangeAu * (1 - p):0} AU   {(1 - p) * span:0} days";
    string _title = "Under way to Gate 4";
    /// <summary>Show what there is to do, and light the way to it.</summary>
    public void Board(string title = "")
    {
        if (title != "") _title = title; if (S.Stage is not (Stage.Cruise or Stage.Braking or Stage.Homeward or Stage.Survey)) return; Open.RemoveAll(S.Jobs.Done); if (S.Stage == Stage.Survey) return;
        if (Open.Count > 0) { Ark.Goal = PlaceOf[Open[0]]; Hud.I.Objective(NameOf[Open[0]], Open.Count > 1 ? "Also waiting: " + string.Join(", ", Open.Skip(1).Select(j => NameOf[j].ToLowerInvariant())) : JobWords[Open[0]]); }
        else if (MaySleep) { Ark.Goal = "cabin"; Hud.I.Objective("Get some sleep", "Your cabin, port side"); }
        else if (Awake) { Ark.Goal = "glass_bridge"; Hud.I.Objective("Coming home", "Watch Neptune come in from the bridge"); }
        else { Ark.Goal = ""; Hud.I.Objective(_title, S.Stage == Stage.Braking ? "" : "Walk the ship. Atlas will call"); }
    }
    static readonly Dictionary<Job, string> JobWords = new() { [Job.FibreArch] = "Find the dark strand and join it", [Job.Gyroscope] = "Take the wobble out of the rings", [Job.Switchgear] = "Give the spare power somewhere to go", [Job.HeatExchange] = "Set the valves before we brake", [Job.Hangar] = "Fit out the landing craft", [Job.Airlock] = "Weld the hole in the outer skin" };
    /// <summary>A job is finished. Called by the job stations.</summary>
    public void JobDone(Job j, double quality) { S.Jobs.Quality[j] = Math.Clamp(quality, 0.05, 1); Open.Remove(j); Game.I.Save(); Board(); }

    // ---------------------------------------------------------------- 7. braking
    async Task Braking()
    {
        if (_cold) { Stand(Stage.Braking); await Arrive("glass_bridge", OnBridge, 180); }
        Space.Approach = 0; Space.SetMode(SpaceView.Mode.Gate); await Until(() => Sleeper.I is not { Active: true }); if (!H.Settled) { if (!Flag("woken")) Say.Queue("bk_call"); Lead("glass_bridge", "Stop at the gate", "Take the chair on the bridge"); await Seated(); }
        Hud.I.Objective("Stop at the gate"); await Offer("Fire the forward jets", "Stop at the gate", "Take the chair on the bridge"); H.Strapped = true; Hud.I.Clean = true; Hud.I.Objective(""); Hud.I.Bars(1); Sfx.I.Music("", 6);
        double heat = S.Jobs.Done(Job.HeatExchange) ? S.Jobs.Of(Job.HeatExchange) : 0.75, fuel0 = S.Stores.Fuel, burn = Plan.Fuel * 0.45 * (1.35 - 0.45 * heat) * (S.Jobs.Power == PowerRoute.Engines ? 0.8 : 1); Fly.FireJets(); Say.Queue("bk_1"); S.Clock.DaysPerSecond = 0.03; var far = Sfx.I.Bed("gate_far", -50); var near = Sfx.I.Bed("gate_near", -60);
        _ = Later(17, () => Say.Queue("bk_2")); _ = Later(33, () => Say.Queue("bk_3"));
        await Over(48, k => { float s = k * 48; Fly.Brake = Mathf.Clamp((s - 0.5f) / 2.5f, 0, 1) * Mathf.Clamp((46f - s) / 5f, 0.35f, 1); H.Press = -0.055f * Fly.Brake; Space.Approach = Ease(Mathf.Pow(k, 0.86f)); S.Stores.Fuel = Math.Max(Stores.ReturnFuel + 4, fuel0 - burn * k); H.LookAhead(s < 4 || (s > 15 && s < 19) ? 0.25f : 0, 0.02f); if (far != null) far.VolumeDb = Mathf.Lerp(-40, -4, Ease(Mathf.Min(1, k * 1.5f))) - (k > 0.75f ? (k - 0.75f) * 60 : 0); if (near != null) near.VolumeDb = Mathf.Lerp(-50, -3, Ease(Mathf.Clamp((k - 0.6f) / 0.4f, 0, 1))); });
        Fly.StopJets(); H.LookFree(); _ = Settle(1.8f); far?.QueueFree(); _gateHum = near; S.Clock.DaysPerSecond = 0; S.FlightProgress = 1; Space.Approach = 1; Hud.I.Bars(0); await Wait(2.4); Hud.I.Clean = false; H.Strapped = false;
    }
    AudioStreamPlayer? _gateHum; Tween? _humming;
    /// <summary>The gate meets him loud and falls back into the ship while he waits before it.</summary>
    void Hum(bool on)
    {
        _humming?.Kill(); _humming = null; if (on) _gateHum ??= Sfx.I.Bed("gate_near", -20); if (_gateHum is not { } g || !IsInstanceValid(g)) return; _humming = CreateTween();
        if (on) { _humming.TweenProperty(g, "volume_db", -11f, 14).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Sine); return; }
        _gateHum = null; _humming.TweenProperty(g, "volume_db", -60f, 0.6); _humming.TweenCallback(Callable.From(g.QueueFree));
    }

    /// <summary>Offer one plain action from the chair, and call him back to it if he wanders off.</summary>
    async Task Offer(string label, string head, string sub)
    {
        while (true) { if (!H.Settled) { Lead("glass_bridge", head, sub); await Seated(); Hud.I.Objective(head); } var p = H.Offered(label); while (!p.IsCompleted && H.Settled) await Frame(); if (p.IsCompletedSuccessfully) return; H.Withdraw(); }
    }
    async Task Throw(int which, string lift, string thr, string head, string sub)
    {
        if (!H.Settled) { Lead("glass_bridge", head, "Take the chair on the bridge"); await Seated(); } Hud.I.Objective(head, sub);
        var t = H.Switch(which, lift, thr); while (!t.IsCompleted) { await Frame(); if (!H.Seated) { Lead("glass_bridge", head, "Take the chair on the bridge"); await Seated(); Hud.I.Objective(head, sub); } }
        H.Strapped = true; Hud.I.Objective(""); Hud.I.Clean = true; Hud.I.Bars(1);
    }

    async Task AtGate()
    {
        if (_cold) { Stand(Stage.AtGate); await Arrive("glass_bridge", OnBridge, 0); }
        Hum(true); Say.Queue("bk_hold"); await Throw(1, "Lift the crossing guard", "Cross", "Cross", "The second switch on the right arm");
    }

    // ---------------------------------------------------------------- 8. the crossing
    /// <summary>One unbroken shot: up to the lip, the stars let go, the tunnel, and out.</summary>
    async Task Pass(bool home)
    {
        const float T = SpaceView.CrossSeconds; H.LookAhead(0.6f, 0.0f); Space.Cross = 0; Space.SetMode(SpaceView.Mode.Crossing); var jump = Sfx.I.Play("jump_pass", 0, 1, "Ship"); int step = 0;      // 9 s to the lip, 2 s of stretch, then the tunnel: one file
        await Over(T, k =>
        {
            float s = k * T; Space.Cross = k;
            if (step == 0 && s >= SpaceView.LipAt) { step = 2; Hum(false); }
            if (step == 2 && s >= SpaceView.OutAt) { step = 3; Sfx.I.Fade(jump, 0.05f); Sfx.I.Play("jump_stop", 0, 1, "Ship"); }
            if (step == 3 && s >= SpaceView.NewDawn) { step = 4; Sfx.I.Play("jump_arrive", 0, 1, "Ship"); }
            float q = s - SpaceView.GoAt, pull = Mathf.Clamp((s - SpaceView.LipAt) / 2f, 0, 1), after = s - SpaceView.OutAt;
            Fly.Jolt = s < SpaceView.LipAt ? 0.0010f * s / 9 : q < 0 ? 0.0010f + 0.0018f * pull : after < 0 ? 0.0034f * Mathf.Exp(-q * 1.1f) + 0.0004f + 0.0017f * Mathf.Clamp((q - 4) / 12, 0, 1) : 0.0040f * Mathf.Exp(-after * 3.4f);
            H.Press = s < SpaceView.LipAt ? 0.02f * s / 9 : q < 0 ? 0.02f + 0.05f * pull * pull : after < 0 ? 0.035f + 0.09f * Mathf.Exp(-q * 1.6f) : -0.09f * Mathf.Exp(-after * 1.3f);
            H.Wide = q < 0 ? -5f * pull * pull : after < 0 ? 11f + 10f * Mathf.Exp(-q * 1.2f) : 11f * Mathf.Exp(-after * 2.6f);
            if (s < SpaceView.LipAt) H.LookAhead(s < 2 ? 0.6f : 0.12f, 0.02f); else if (s < SpaceView.OutAt + 1.5f) H.LookAhead(0.5f, 0.02f); else H.LookFree();
        });
        Space.Cross = 1; H.Press = 0; H.Wide = 0;
    }
    async Task Crossing()
    {
        if (_cold) { Stand(Stage.Crossing); H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); H.Strapped = true; Hud.I.Clean = true; Hud.I.Bars(1); }
        await Wait(0.4); Say.Queue("cx_go"); _ = Later(SpaceView.NewDawn + 3.2, () => { Say.Queue("cx_1", "cx_2", "cx_3"); }); _ = Later(SpaceView.NewDawn + 1.2, () => { if (Space.Now == SpaceView.Mode.Crossing) Hud.I.AddChild(new SystemCard()); });
        await Pass(false); Space.SetMode(SpaceView.Mode.FarSystem); _ = Space.GoToWorld(0, 0); S.Flags.Add("system_seen");
    }

    // ---------------------------------------------------------------- 9. the far side
    async Task Arrival()
    {
        if (_cold) { Stand(Stage.Arrival); H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); Hud.I.AddChild(new SystemCard()); await Wait(3); await Say.Lines("cx_1", "cx_2", "cx_3"); }
        Hud.I.Bars(1); await Until(() => !Say.Busy); await Wait(0.8); await Say.Line("ar_star"); await Wait(0.8); Hud.I.Bars(0); Hud.I.Clean = false; H.Strapped = false; H.ResetSwitches(); S.Survey = null; Sfx.I.Music("mus_survey", 8, -9, true); await Say.Lines("ar_1", "ar_2");
    }

    // ---------------------------------------------------------------- 10b. the way home
    async Task Homeward()
    {
        if (_cold) { Stand(Stage.Homeward); await Arrive("glass_bridge", OnBridge, 180); }
        double span = Gate4.TravelDays; Sfx.I.Music("mus_cruise", 6, -10, true); if (First("homeward_on")) Say.Queue("hw_1"); if (_dir == null && S.Survey != null) { _dir = new SurveyDirector { Name = "Survey" }; GetParent().AddChild(_dir); _dir.Begin(); Survey_Lab(); }
        double was = S.FlightProgress;
        await Leg(Inbound, "hw_bed", "hw_bed", 1, 1 / 4.0, span, p =>
        {
            if (was < 0.3 && p >= 0.3) Say.Queue("hw_2"); if (was < 0.82 && p >= 0.82) { Space.SetMode(SpaceView.Mode.Neptune); Space.Homeward = true; Needed?.Invoke("home"); } if (p > 0.82) Space.Departure = 1 - Ease((float)((p - 0.82) / 0.18)); was = p; if (H.Active) H.Readout = Readout(p, span);
        }, "On the way home");
        Space.Departure = 0; Needed?.Invoke("home");
    }
}

using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// The first expedition, from opening his eyes to the first life in the Grove. One method per stage, in order.
/// Each stage can also be started cold, from a save or a test.
/// </summary>
public partial class Expedition : Node
{
    public static Expedition? I { get; private set; }
    public Ark Ark = null!; public SpaceView Space = null!; public Flight Fly = null!;
    static GameState S => Game.I.S; static Noah N => Noah.I; static Helm H => GlassBridge.I!.Helm; static Say Say => Say.I;
    readonly Dictionary<string, Action> _onEnter = new(); bool _cold = true;
    /// <summary>Jobs waiting to be done, in the order they were called.</summary>
    public readonly List<Job> Open = new();
    public static readonly Dictionary<Job, string> PlaceOf = new() { [Job.Switchgear] = "switchgear", [Job.Gyroscope] = "gyroscope", [Job.FibreArch] = "fibre_arch", [Job.HeatExchange] = "heat_exchange", [Job.Hangar] = "hangar", [Job.Airlock] = "airlock" };
    public static readonly Dictionary<Job, string> NameOf = new() { [Job.Switchgear] = "Switchgear", [Job.Gyroscope] = "Gyroscope", [Job.FibreArch] = "Fibre arch", [Job.HeatExchange] = "Heat exchange", [Job.Hangar] = "Hangar", [Job.Airlock] = "Airlock" };

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    // ---------------------------------------------------------------- waiting
    async Task Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); }
    async Task Wait(double s) { double t = 0; while (t < s) { await Frame(); if (!GetTree().Paused) t += GetProcessDeltaTime() * Say.Pace; } }
    async Task Until(Func<bool> f) { while (!f()) await Frame(); }
    async Task Over(double s, Action<float> step) { double t = 0; while (t < 1) { await Frame(); if (GetTree().Paused) continue; t = Math.Min(1, t + GetProcessDeltaTime() * Say.Pace / s); step((float)t); } }
    static float Ease(float t) => t * t * (3 - 2 * t);
    static bool Flag(string f) => S.Flags.Contains(f);
    /// <summary>True the first time this is asked in a game.</summary>
    static bool First(string f) => S.Flags.Add(f);
    void Lead(string place, string text, string sub = "") { Ark.Goal = place; Hud.I.Objective(text, sub); }

    public async void Run()
    {
        Ark.Entered += OnEnter;
        try
        {
            while (true)
            {
                var s = S.Stage; GD.Print($"[expedition] {s}");
                switch (s)
                {
                    case Stage.Prologue: case Stage.Waking: await Waking(); Next(Stage.FirstWalk); break;
                    case Stage.FirstWalk: await FirstWalk(); Next(Stage.Listen); break;
                    case Stage.Listen: await Listen(); Next(Stage.Plot); break;
                    case Stage.Plot: await Plot(); Next(Stage.Launch); break;
                    case Stage.Launch: await Launch(); Next(Stage.Cruise); break;
                    case Stage.Cruise: await Cruise(); Next(Stage.Braking); break;
                    case Stage.Braking: await Braking(); Next(Stage.AtGate); break;
                    case Stage.AtGate: await AtGate(); Next(Stage.Crossing); break;
                    case Stage.Crossing: await Crossing(); Next(Stage.Arrival); break;
                    case Stage.Arrival: await Arrival(); Next(Stage.Survey); break;
                    case Stage.Survey: await Survey(); Next(Stage.Recall); break;
                    case Stage.Recall: await Recall(); Next(Stage.ReturnCrossing); break;
                    case Stage.ReturnCrossing: await ReturnCrossing(); Next(Stage.Homeward); break;
                    case Stage.Homeward: await Homeward(); Next(Stage.Home); break;
                    case Stage.Home: await HomeAgain(); Next(Stage.Grove); break;
                    case Stage.Grove: await GroveStage(); Next(Stage.Free); break;
                    default: await Roam(); return;
                }
                _cold = false;
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (Exception e) { GD.PushError($"[expedition] {S.Stage}: {e}"); Shot.I.Log($"EXPEDITION FAILED at {S.Stage}: {e.Message}"); }
    }
    void Next(Stage s) => Game.I.SetStage(s);

    void OnEnter(string place)
    {
        if (_onEnter.Remove(place, out var a)) a();
        if (place == "cabin" && S.Stage > Stage.Waking && First("cabin_seen")) Say.Queue("cb_1", "cb_2");
        N.FloorKind = place switch { "glass_bridge" => "glass", "core_p2" or "core_s2" => "grate", "cabin" => "soft", "grove" => "soft", _ => "metal" };
    }

    /// <summary>Put the world as it should be at the start of a stage: used for saves and tests.</summary>
    void Stand(Stage s)
    {
        S.Clock.DaysPerSecond = 0; S.Clock.Boost = 1; Shutter(s <= Stage.FirstWalk);
        if (s <= Stage.Launch) { Space.Departure = 0; Space.SetMode(SpaceView.Mode.Neptune); }
        else if (s == Stage.Cruise) { Space.Departure = 1; Space.SetMode(SpaceView.Mode.Cruise); }
        else if (s == Stage.Braking) { Space.Approach = 0; Space.SetMode(SpaceView.Mode.Gate); }
        else if (s is Stage.AtGate or Stage.Crossing) { Space.Approach = 1; Space.SetMode(SpaceView.Mode.Gate); }
        else if (s <= Stage.Recall) { Space.SetMode(SpaceView.Mode.FarSystem); if (Space.World != (S.Survey?.World ?? 0)) _ = Space.GoToWorld(S.Survey?.World ?? 0, 0); }
        else if (s == Stage.ReturnCrossing) { Space.FarSide = true; Space.Approach = 1; Space.SetMode(SpaceView.Mode.Gate); }
        else if (s == Stage.Homeward) { Space.Homeward = true; Space.Departure = 1; Space.SetMode(SpaceView.Mode.Cruise); }
        else { Space.Homeward = true; Space.Departure = 0; Space.SetMode(SpaceView.Mode.Neptune); }
        Hud.I.ShowClock = s > Stage.Listen;
    }
    async Task Arrive(string at, Vector3 pos, float yaw)
    {
        if (!_cold) return; N.Place(pos, yaw); await Frame(); await Frame(); await Wait(0.4); _ = Hud.I.Fade(0, 1.6f); if (Shot.I.Arg("still") != "") Hud.I.FadeNow(0);
    }
    static readonly Vector3 OnBridge = new(0.9f, 0.02f, -9.6f);

    /// <summary>The short crossing on the starboard side is shut until the first walk is over.</summary>
    void Shutter(bool shut) { if (Ark.Places.TryGetValue("S1", out var m) && m is Junction j) j.Shut("w", shut); }

    // ---------------------------------------------------------------- 1. waking
    async Task Waking()
    {
        Stand(Stage.Waking); Hud.I.FadeNow(1); Hud.I.Clean = true; Hud.I.Objective(""); N.CanMove = false; N.CanUse = false; N.CanLook = false; N.Lamp.Visible = false; N.FloorKind = "metal";
        var pod = WakingPod.I ?? throw new InvalidOperationException("no pod"); N.Place(pod.StandOutside.Origin with { Y = 0.02f }, 180); var w = new PodEyes(pod); AddChild(w); await Wait(0.6);
        pod.Frost = 1; pod.RoomLight = 0; w.Begin(); Sfx.I.Music("mus_waking", 6f, -8f); await Wait(1.6);
        // the eyes open twice before they stay open
        await Hud.I.Fade(0.35f, 1.5f / (float)Say.Pace); await Hud.I.Fade(1f, 0.5f); await Wait(0.8); _ = Hud.I.Fade(0f, 2.6f); await Wait(1.2); pod.ArmAway(); await Wait(1.6);
        await Say.Lines("wk_1", "wk_2", "wk_3", "wk_4"); await Say.Line("wk_5"); w.FreeLook = true;
        await w.Offer("Lift your hand"); await w.LiftHand(); await Say.Lines("wk_6", "wk_7", "wk_8", "wk_9"); w.LowerHand();
        _ = Say.Line("wk_10"); await Wait(1.2); await w.Offer("Wipe the glass"); await w.Wipe(); pod.CrawlerLook(); await Wait(2.2);
        await Say.Line("wk_11"); await Wait(0.8); await Say.Lines("wk_12", "wk_13", "wk_14"); await Say.Lines("wk_15", "wk_16", "wk_17", "wk_18", "wk_19", "wk_20", "wk_21", "wk_22", "wk_23", "wk_24", "wk_25");
        pod.RoomLight = 1; await Say.Lines("wk_26", "wk_27"); await w.Offer("Pull the release"); await w.Release();
        await w.StepOut(); w.QueueFree(); N.CanMove = N.CanUse = N.CanLook = true; N.Lamp.Visible = true; Hud.I.Clean = false; pod.RoomDoorFree = true; Say.Queue("fw_out"); Sfx.I.Music("", 8);
        Hud.I.Toast("WASD to walk, mouse to look, E to use. Shift to hurry.", 7);
    }

    // ---------------------------------------------------------------- 2. the long way to the bridge
    async Task FirstWalk()
    {
        if (_cold) { Stand(Stage.FirstWalk); if (WakingPod.I is { } p) { p.RoomDoorFree = true; p.RoomLight = 1; p.Frost = 0; } await Arrive("waking_pod", Ark.Places["waking_pod"].GlobalPosition + new Vector3(0, 0.02f, -1.6f), 180); }
        Shutter(true); Lead("glass_bridge", "Go to the bridge", "Follow the lamps"); Ark.Closed.Add(("S1", "bridge_s1")); Sfx.I.Music("mus_walk", 6, -9, true);
        _onEnter["S1"] = () => Say.Queue("fw_block"); _onEnter["fabrication"] = () => Say.Queue("fw_fab", "fw_body"); _onEnter["scrap_recovery"] = () => Say.Queue("fw_scrap"); _onEnter["core_s2"] = () => Say.Queue("fw_core");
        _onEnter["fibre_arch"] = () => Say.Queue("fw_fibre"); _onEnter["mind_archive"] = () => Say.Queue("fw_archive"); _onEnter["approach"] = () => { Say.Clear(); Say.Queue("fw_j1"); };
        await Until(() => Ark.Here == "glass_bridge"); Ark.Goal = ""; Hud.I.Objective(""); Shutter(false); Ark.Closed.Clear(); await Wait(1.4); Sfx.I.Music("", 6);
        await Say.Lines("br_1", "br_2", "br_3", "br_4", "br_5", "br_6");
    }

    // ---------------------------------------------------------------- 3. listen
    async Task Listen()
    {
        if (_cold) { Stand(Stage.Listen); await Arrive("glass_bridge", OnBridge, 0); }
        Hud.I.ShowClock = true; await Until(() => Crown.I != null); var ear = Crown.I!.Station; ear.Allowed = true; Lead("crown", "Listen to the gate", "Take the lift up to the crown");
        _onEnter["crown"] = () => { Say.Queue("ls_1"); Hud.I.Objective("Listen to the gate", "Put your eye to the great ear"); Ark.Goal = ""; };
        var done = new TaskCompletionSource(); void Ok() => done.TrySetResult(); ear.Done += Ok; if (Ark.Here == "crown") OnEnter("crown"); await done.Task; ear.Done -= Ok; await Frame();
    }

    // ---------------------------------------------------------------- 4. find the gate, choose the burn
    async Task Plot()
    {
        if (_cold) { Stand(Stage.Plot); await Arrive("glass_bridge", OnBridge, 0); }
        Lead("glass_bridge", "Set a course", "Take the chair on the bridge"); _onEnter["glass_bridge"] = () => { if (First("pl_sit")) Say.Queue("pl_sit"); }; if (Ark.Here == "glass_bridge") OnEnter("glass_bridge");
        await Seated(); if (First("pl_front")) Say.Queue("pl_front"); await Say.Line("pl_find"); Hud.I.Objective("Find the gate", "Look for a light that bends the stars round it");
        var sight = new SkySight(); Hud.I.AddChild(sight); float hold = 0, t = 0;
        while (hold < 1)
        {
            await Frame(); float d = (float)GetProcessDeltaTime() * (float)Say.Pace; t += d; if (!H.Settled) { hold = 0; if (!H.Seated) { sight.Visible = false; await Seated(); sight.Visible = true; } continue; }
            sight.Target = Space.GateDirection; float off = Mathf.RadToDeg((-N.Eye.GlobalBasis.Z).AngleTo(Space.GateDirection)); hold = Mathf.Clamp(hold + (off < 2.6f ? d / 2.2f : -d), 0, 1); sight.Hold = hold; Space.GateGlint = Mathf.Clamp((t - 9) / 12, 0, 1);
        }
        sight.Locked = true; sight.Label = "Gate 4"; sight.Sub = $"{Gate4.RangeAu:0} AU, open {Gate4.YearsLeft:0} more years"; Space.GateGlint = 0.5f; Sfx.I.Play("ui_lock", -2, 1, "Ui"); await Say.Line("pl_lock"); Say.Queue("pl_plan"); await Wait(1.6);
        int pick = await Choose.Ask("How hard shall we push?", Flight.Burns.Select(b => new Choose.Option(b.Name, b.Words, $"{b.Days:0} days, {b.Fuel:0}% of the fuel")).ToArray());
        S.Flags.RemoveWhere(f => f.StartsWith("burn_")); S.Flags.Add("burn_" + pick); Space.GateGlint = 0; sight.Finish(); Hud.I.Objective("");
    }
    static Burn Plan { get { for (int i = 0; i < 3; i++) if (S.Flags.Contains("burn_" + i)) return Flight.Burns[i]; return Flight.Burns[1]; } }

    async Task Seated() { while (!H.Settled) { await Until(() => H.Settled || Ark.Here == "glass_bridge"); if (!H.Settled) await Until(() => H.Settled || Ark.Here != "glass_bridge"); } Ark.Goal = ""; }

    // ---------------------------------------------------------------- 5. launch
    async Task Launch()
    {
        if (_cold) { Stand(Stage.Launch); await Arrive("glass_bridge", OnBridge, 0); }
        if (!H.Settled) { Lead("glass_bridge", "Take the chair", "The launch switch is on the right arm"); await Seated(); }
        Say.Queue("pl_ok"); Hud.I.Objective("Launch", "Lift the guard, then throw the switch"); var thrown = H.Switch(0, "Lift the launch guard", "Launch"); while (!thrown.IsCompleted) { await Frame(); if (!H.Seated) { Lead("glass_bridge", "Take the chair", "The launch switch is on the right arm"); await Seated(); Hud.I.Objective("Launch", "Lift the guard, then throw the switch"); } }
        H.Strapped = true; Hud.I.Objective(""); Hud.I.Clean = true; Hud.I.Bars(1); double fuel0 = S.Stores.Fuel; Sfx.I.Play("launch_clamps"); await Wait(0.8); Say.Queue("la_go"); Fly.Ignite(); S.Clock.DaysPerSecond = 0.022; H.LookAhead(0.35f, 0.04f); await Wait(2.2); H.LookFree();
        // twelve seconds of build, then a minute of push while Neptune falls away
        _ = Later(17, () => Say.Queue("la_shake")); _ = Later(44, () => Say.Queue("la_bye")); _ = Later(66.5, () => Say.Queue("la_cut")); Sfx.I.Music("mus_cruise", 20, -9, true); var plan = Plan;
        await Over(72, k => { float s = k * 72; Fly.Thrust = Mathf.Clamp((s - 6.5f) / 8f, 0.12f, 1) * (0.86f + 0.14f * Mathf.Sin(s * 0.9f)); Space.Departure = Mathf.Pow(Mathf.Clamp((s - 7f) / 65f, 0, 1), 1.55f); S.Stores.Fuel = fuel0 - plan.Fuel * 0.55 * k; });
        Fly.Cut(); Space.Departure = 1; Space.SetMode(SpaceView.Mode.Cruise); S.Clock.DaysPerSecond = 0; Hud.I.Bars(0); await Wait(4.5); await Say.Line("la_quiet"); H.Strapped = false; H.ResetSwitches(); Hud.I.Clean = false; Say.Queue("la_up"); S.FlightProgress = 0.015; Open.Clear();
    }
    async Task Later(double s, Action a) { try { await Wait(s); a(); } catch (OperationCanceledException) { } }

    // ---------------------------------------------------------------- 6. cruise
    static readonly (double at, Job job, string call)[] Calls = { (0.05, Job.Switchgear, "jb_switch_call"), (0.17, Job.Gyroscope, "jb_gyro_call"), (0.31, Job.FibreArch, "jb_fibre_call"), (0.46, Job.Hangar, "jb_hangar_call"), (0.62, Job.Airlock, "jb_air_call"), (0.79, Job.HeatExchange, "jb_heat_call") };
    public const double CruiseEnd = 0.985;
    /// <summary>Raised when a job is called, so a sleeper can be woken.</summary>
    public event Action<string>? Needed;

    async Task Cruise()
    {
        if (_cold) { Stand(Stage.Cruise); await Arrive("glass_bridge", OnBridge, 180); }
        var plan = Plan; double span = plan.Days; Sfx.I.Music("mus_cruise", 4, -10, true); if (First("cruise_on")) { await Wait(1); Say.Queue("cr_1"); } Hud.I.Toast("F and G change how fast time runs. Tab for the ship. V to look from outside.", 8);
        foreach (var c in Calls) if (S.FlightProgress > c.at && !S.Jobs.Done(c.job) && !Open.Contains(c.job)) Open.Add(c.job);
        double was = S.FlightProgress; Board();
        while (S.FlightProgress < CruiseEnd)
        {
            await Frame(); S.Clock.DaysPerSecond = 1 / 6.0; double days = Game.I.HoldClock || GetTree().Paused ? 0 : GetProcessDeltaTime() * S.Clock.DaysPerSecond * S.Clock.Speed * S.Clock.Boost;
            S.FlightProgress = Math.Min(CruiseEnd, S.FlightProgress + days / span); double p = S.FlightProgress; if (H.Active) H.Readout = Readout(p, span);
            foreach (var c in Calls) if (was < c.at && p >= c.at && !S.Jobs.Done(c.job)) { Open.Add(c.job); S.Clock.Speed = 1; S.Clock.Boost = 1; Needed?.Invoke("job"); Sfx.I.Play("ui_objective", -4, 0.9f, "Ui"); Say.Queue(c.call); Board(); }
            if (was < 0.5 && p >= 0.5) Say.Queue("cr_half"); was = p;
        }
        S.Clock.DaysPerSecond = 0; S.Clock.Speed = 1; S.Clock.Boost = 1; Needed?.Invoke("gate");
    }
    static string Readout(double p, double span) => $"{Gate4.RangeAu * (1 - p):0} AU   {(1 - p) * span:0} days";
    /// <summary>Show what there is to do, and light the way to the oldest job.</summary>
    public void Board()
    {
        if (S.Stage is not (Stage.Cruise or Stage.Braking)) return; Open.RemoveAll(S.Jobs.Done);
        if (Open.Count == 0) { Ark.Goal = ""; Hud.I.Objective("Under way to Gate 4", "Walk the ship, sleep, or hurry the clock"); }
        else { Ark.Goal = PlaceOf[Open[0]]; Hud.I.Objective(NameOf[Open[0]], Open.Count > 1 ? "Also waiting: " + string.Join(", ", Open.Skip(1).Select(j => NameOf[j].ToLowerInvariant())) : "Follow the lamps"); }
    }
    /// <summary>A job is finished. Called by the job stations.</summary>
    public void JobDone(Job j, double quality) { S.Jobs.Quality[j] = Math.Clamp(quality, 0.05, 1); Open.Remove(j); Game.I.Save(); Board(); }

    // ---------------------------------------------------------------- 7. braking
    async Task Braking()
    {
        if (_cold) { Stand(Stage.Braking); await Arrive("glass_bridge", OnBridge, 180); }
        Space.Approach = 0; Space.SetMode(SpaceView.Mode.Gate); if (!H.Settled) { Say.Queue("bk_call"); if (Open.Count > 0) Say.Queue("cr_left"); Lead("glass_bridge", "Stop at the gate", "Take the chair on the bridge"); await Seated(); }
        Hud.I.Objective("Stop at the gate"); await H.Press("Fire the forward jets"); H.Strapped = true; Hud.I.Clean = true; Hud.I.Objective(""); Hud.I.Bars(1); Sfx.I.Music("", 6);
        double heat = S.Jobs.Of(Job.HeatExchange), fuel0 = S.Stores.Fuel, burn = Plan.Fuel * 0.45 * (1.35 - 0.45 * heat) * (S.Jobs.Power == PowerRoute.Engines ? 0.8 : 1); Fly.FireJets(); Say.Queue("bk_1"); S.Clock.DaysPerSecond = 0.03; var far = Sfx.I.Bed("gate_far", -50); var near = Sfx.I.Bed("gate_near", -60);
        _ = Later(17, () => Say.Queue("bk_2")); _ = Later(33, () => Say.Queue("bk_3"));
        await Over(48, k => { float s = k * 48; Fly.Brake = Mathf.Clamp((s - 0.5f) / 2.5f, 0, 1) * Mathf.Clamp((46f - s) / 5f, 0.35f, 1); Space.Approach = Ease(Mathf.Pow(k, 0.86f)); S.Stores.Fuel = Math.Max(Stores.ReturnFuel + 4, fuel0 - burn * k); H.LookAhead(s < 4 || (s > 15 && s < 19) ? 0.25f : 0, 0.02f); if (far != null) far.VolumeDb = Mathf.Lerp(-40, -4, Ease(Mathf.Min(1, k * 1.5f))) - (k > 0.75f ? (k - 0.75f) * 60 : 0); if (near != null) near.VolumeDb = Mathf.Lerp(-50, -3, Ease(Mathf.Clamp((k - 0.6f) / 0.4f, 0, 1))); });
        Fly.StopJets(); H.LookFree(); far?.QueueFree(); _gateHum = near; S.Clock.DaysPerSecond = 0; S.FlightProgress = 1; Space.Approach = 1; Hud.I.Bars(0); await Wait(2.4); Hud.I.Clean = false; H.Strapped = false;
    }
    AudioStreamPlayer? _gateHum;
    void Hum(bool on) { if (on && _gateHum == null) _gateHum = Sfx.I.Bed("gate_near", -4); if (!on && _gateHum != null) { var h = _gateHum; _gateHum = null; var t = CreateTween(); t.TweenProperty(h, "volume_db", -60f, 1.2); t.TweenCallback(Callable.From(h.QueueFree)); } }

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
    async Task Pass(bool home)
    {
        double patch = S.Jobs.Of(Job.Airlock); H.LookAhead(0.6f, 0.0f); Space.Cross = 0; Space.SetMode(SpaceView.Mode.Crossing); Sfx.I.Play("cross_enter", 0, 1, "Ship"); _ = Later(8.0, () => Hum(false)); bool inside = false, still = false, sun = false; const float T = 46f;
        await Over(T, k =>
        {
            float s = k * T; Space.Cross = k; Fly.Jolt = (s < 9 ? 0.0012f * s / 9 : s < 38 ? 0.0032f * (float)(1.3 - 0.7 * patch) * Mathf.Sin(Mathf.Pi * Mathf.Clamp((s - 8) / 31f, 0, 1)) : 0);
            if (!inside && s >= 8.7f) { inside = true; Sfx.I.Play("cross_inside", 0, 1, "Ship"); } if (!still && s >= 38.7f) { still = true; Sfx.I.Play("cross_silence", 0, 1, "Ship"); } if (!sun && s >= 41f) { sun = true; Sfx.I.Play("cross_arrive", 0, 1, "Ship"); }
            if (s > 6 && s < 36) H.LookAhead(0.12f, 0.02f); else if (s >= 36) H.LookFree();
        });
        Space.Cross = 1;
    }
    async Task Crossing()
    {
        if (_cold) { Stand(Stage.Crossing); H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); H.Strapped = true; Hud.I.Clean = true; Hud.I.Bars(1); }
        await Wait(0.4); Say.Queue("cx_go"); await Pass(false); Space.SetMode(SpaceView.Mode.FarSystem); _ = Space.GoToWorld(0, 0);
        // a crossing on a hull that was never patched costs something
        if (S.Jobs.Of(Job.Airlock) < 0.35) { S.Stores.Materials = Math.Max(5, S.Stores.Materials - 12); S.Flags.Add("hull_torn"); }
    }

    // ---------------------------------------------------------------- 9. the far side
    async Task Arrival()
    {
        if (_cold) { Stand(Stage.Arrival); H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); }
        Hud.I.Bars(1); await Wait(5.5); await Say.Lines("cx_1", "cx_2", "cx_3"); await Wait(1.2); Hud.I.Bars(0); Hud.I.Clean = false; H.Strapped = false; H.ResetSwitches(); S.Survey = null; Sfx.I.Music("mus_survey", 8, -9, true); await Say.Lines("ar_1", "ar_2");
    }

    SurveyDirector? _dir; SurveyStation? _glass;
    /// <summary>The survey screen, opened from the chair.</summary>
    void OpenSurvey()
    {
        if (_glass == null) { _glass = new SurveyStation { Name = "SurveyGlass" }; GetParent().AddChild(_glass); _glass.Back = () => (H.SeatEye(), 66); _glass.Closed += () => { N.Take(H); H.Suspended = false; Input.MouseMode = Input.MouseModeEnum.Captured; }; }
        H.Suspended = true; Hud.I.NoPrompt(); Hud.I.Hint(""); _glass.Open(new Transform3D(N.Eye.GlobalBasis, new Vector3(0, 1.45f, -26f) + GlassBridge.I!.GlobalPosition * 0 + new Vector3(0, 0, -8.6f)), SurveyStation.Fov, 1.8f);
    }
    async Task Survey()
    {
        if (_cold) { Stand(Stage.Survey); H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); Sfx.I.Music("mus_survey", 4, -9, true); }
        _dir = new SurveyDirector { Name = "Survey" }; GetParent().AddChild(_dir); _dir.Begin(); Survey_Lab(); bool told = false;
        while (!_dir.Finished)
        {
            await Frame(); if (_glass is { Active: true }) continue;
            if (H.Settled && !H.Suspended) { Hud.I.Objective("Survey the worlds", ""); Ark.Goal = ""; var p = H.Press("Open the survey glass"); while (!p.IsCompleted && H.Settled && !_dir.Finished) await Frame(); if (p.IsCompleted) { OpenSurvey(); if (!told) told = true; } else H.Withdraw(); continue; }
            if (!H.Seated) { var needs = _dir.Needs().Where(n => n.kind is not "samples").ToList(); bool jars = _dir.R.S.Samples.Count > 0; Hud.I.Objective(needs.Count > 0 ? "A team is calling" : "Survey the worlds", needs.Count > 0 ? "Answer from the chair" : jars ? "Samples are waiting in the lab, port side" : "Run it from the chair, or work in the lab"); Ark.Goal = needs.Count > 0 ? "glass_bridge" : jars ? "lab_windows" : "glass_bridge"; if (jars && First("ar_lab")) Say.Queue("ar_lab"); }
        }
        if (_glass is { Active: true }) _glass.Close(); await Until(() => _glass is not { Active: true });
    }
    LabStation? _lab;
    void Survey_Lab()
    {
        if (_lab != null || !Ark.Places.TryGetValue("lab_windows", out var m)) return; _lab = new LabStation { Name = "Lab" }; m.AddChild(_lab); _lab.Fit(m); var u = m.AddUse("lab", "Work at the window", () => _lab.OpenBench(), 1.8f); if (u != null) u.When = () => SurveyDirector.I is { Begun: true } && !_lab.Active;
    }

    // ---------------------------------------------------------------- 10. going home
    async Task Recall()
    {
        if (_cold) { Stand(Stage.Recall); await Arrive("glass_bridge", OnBridge, 0); }
        S.Clock.DaysPerSecond = 0; if (Space.World != 0) { Hud.I.Toast("Turning back to the gate", 6); await Space.GoToWorld(0, 9 / (float)Say.Pace); } bool forced = S.Survey?.Recalled ?? false; Say.Queue(forced ? "rc_1" : "rc_early"); Sfx.I.Music(forced ? "mus_recall" : "", 3, -8, true);
        await Throw(1, "Lift the crossing guard", "Go home", "Go home", "The second switch on the right arm"); Say.Clear(); await Hud.I.Fade(1, 0.9f); Space.FarSide = true; Space.Approach = 1; Space.SetMode(SpaceView.Mode.Gate); Hum(true); await Wait(0.6); await Hud.I.Fade(0, 1.4f); await Wait(2.2);
    }
    async Task ReturnCrossing()
    {
        if (_cold) { Stand(Stage.ReturnCrossing); H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); H.Strapped = true; Hud.I.Clean = true; Hud.I.Bars(1); await Wait(1.5); }
        Sfx.I.Music("", 2); await Pass(true); Space.Homeward = true; Space.Departure = 1; Space.SetMode(SpaceView.Mode.Cruise); S.Stores.Fuel = Math.Max(0, S.Stores.Fuel - Stores.ReturnFuel); await Wait(3.0); await Say.Line("rx_1"); Hud.I.Bars(0); Hud.I.Clean = false; H.Strapped = false; H.ResetSwitches(); S.FlightProgress = 0;
    }
    async Task Homeward()
    {
        if (_cold) { Stand(Stage.Homeward); await Arrive("glass_bridge", OnBridge, 180); }
        double span = Gate4.TravelDays; Say.Queue("hw_1"); Sfx.I.Music("mus_cruise", 6, -10, true); Hud.I.Objective("On the way home", "Sleep, or hurry the clock"); Ark.Goal = "cabin"; double was = S.FlightProgress; if (_dir == null && S.Survey != null) { _dir = new SurveyDirector { Name = "Survey" }; GetParent().AddChild(_dir); _dir.Begin(); Survey_Lab(); }
        while (S.FlightProgress < 1) { await Frame(); S.Clock.DaysPerSecond = 1 / 4.0; double days = Game.I.HoldClock || GetTree().Paused ? 0 : GetProcessDeltaTime() * S.Clock.DaysPerSecond * S.Clock.Speed * S.Clock.Boost; S.FlightProgress = Math.Min(1, S.FlightProgress + days / span); if (was < 0.3 && S.FlightProgress >= 0.3) Say.Queue("hw_2"); if (was < 0.82 && S.FlightProgress >= 0.82) { Space.SetMode(SpaceView.Mode.Neptune); Space.Homeward = true; } if (S.FlightProgress > 0.82) Space.Departure = 1 - Ease((float)((S.FlightProgress - 0.82) / 0.18)); was = S.FlightProgress; if (H.Active) H.Readout = Readout(S.FlightProgress, span); }
        S.Clock.DaysPerSecond = 0; S.Clock.Speed = 1; S.Clock.Boost = 1; Space.Departure = 0; Needed?.Invoke("home");
    }

    // ---------------------------------------------------------------- 11. home and the Grove
    async Task HomeAgain()
    {
        if (_cold) { Stand(Stage.Home); await Arrive("glass_bridge", OnBridge, 0); }
        S.Clock.DaysPerSecond = 0.0005; if (S.Survey is { } sv) S.Stores.Knowledge = sv.Knowledge; Sfx.I.Music("", 5); await Wait(1.5); await Say.Lines("hm_1", "hm_2"); Lead("grove", "Carry it to the Grove", "Port side, past the seed vault"); await Until(() => Ark.Here == "grove"); Ark.Goal = "";
    }
    async Task GroveStage()
    {
        if (_cold) { Stand(Stage.Grove); await Arrive("grove", Ark.Places["grove"].GlobalPosition + new Vector3(0, 0.02f, 1.2f), 180); }
        Hud.I.Objective(""); Sfx.I.Play("grove_open"); await Wait(2.5); await Say.Lines("gr_1", "gr_2"); Hud.I.Objective("Plant what you brought", "In the middle of the Grove"); var end = new GroveEnding(Ark.Places["grove"]); AddChild(end); await end.Planted; Hud.I.Objective(""); N.CanUse = false; Say.Queue("gr_3"); await Wait(3.5); await end.Grow(); await Say.Lines("gr_4", "gr_5"); await Wait(2); await Say.Lines("gr_6", "gr_7"); await end.Card(); N.CanUse = true;
    }
    async Task Roam()
    {
        if (_cold) { Stand(Stage.Free); await Arrive("glass_bridge", OnBridge, 0); }
        Ark.Goal = ""; Hud.I.Objective("The first expedition is over", "The ship is yours to walk"); Say.Queue("fr_1"); await Wait(12); Hud.I.Objective("");
    }
}

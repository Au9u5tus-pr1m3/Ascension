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

    /// <summary>Lines about a place, only while he is in it.</summary>
    void There(string place, params string[] ids) => Say.While(() => Ark.Here == place, ids);

    static readonly Dictionary<string, string[]> Words = new() { ["fabrication"] = ["fw_fab", "fw_body"], ["scrap_recovery"] = ["fw_scrap"], ["core_s2"] = ["fw_core"], ["stacks_s"] = ["fw_stacks", "fw_bench"], ["stacks_p"] = ["fw_stacks", "fw_bench"], ["fibre_arch"] = ["fw_fibre"], ["mind_archive"] = ["fw_archive"] };

    void OnEnter(string place)
    {
        if (_onEnter.Remove(place, out var a)) a();
        // his own room: what Lumen left him stands on the shelf there, so it is told there, once he knows who they are
        if (place == "cabin" && S.Stage > Stage.Waking) { if (First("cabin_seen")) { There(place, "cb_1"); if (S.Heard.Contains("wk_25")) There(place, "cb_2"); } if (S.Heard.Contains("wk_20") && !S.Heard.Contains("wk_25")) There(place, "wk_23", "wk_24", "wk_25", "wk_26"); }
        if (place.StartsWith("gallery") && First("gallery_seen")) There(place, "gl_1"); if (place.StartsWith("stacks")) First("stacks_seen");
        // what Atlas says about a place he says on the first walk, or, if he was in the middle of something then, the next time it is quiet there
        if (S.Stage >= Stage.FirstWalk && Words.TryGetValue(place, out var about) && (S.Stage == Stage.FirstWalk || !Say.Busy) && about.Where(x => !S.Heard.Contains(x)).ToArray() is { Length: > 0 } fresh) There(place, fresh);
        N.FloorKind = place switch { "glass_bridge" => "glass", "core_p2" or "core_s2" or "stacks_p" or "stacks_s" => "grate", "cabin" => "soft", "grove" => "soft", _ => "metal" };
    }

    /// <summary>Put the world as it should be at the start of a stage: used for saves and tests.</summary>
    void Stand(Stage s)
    {
        S.Clock.DaysPerSecond = 0; S.Clock.Boost = 1; Shutter(s <= Stage.FirstWalk);
        if (s <= Stage.Launch) { Space.Departure = 0; Space.SetMode(SpaceView.Mode.Neptune); }
        else if (s == Stage.Cruise) { Space.Departure = 1; Space.Voyage = (float)S.FlightProgress; Space.SetMode(SpaceView.Mode.Cruise); }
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
        pod.Frost = 1; pod.RoomLight = 0; w.Begin(); Director.I.Light(5); Sfx.I.Music("mus_waking", 6f, -8f); await Wait(1.6);
        // the eyes open twice before they stay open
        await Hud.I.Fade(0.35f, 1.5f / (float)Say.Pace); await Hud.I.Fade(1f, 0.5f); await Wait(0.8); _ = Hud.I.Fade(0f, 2.6f); await Wait(1.2); pod.ArmAway(); await Wait(1.6);
        Say.MaySkip = true; _ = Later(9, () => { if (S.Stage == Stage.Waking && Say.MaySkip) Hud.I.Toast("[confirm]: next line", 5); });
        await Say.Lines("wk_1", "wk_2", "wk_3", "wk_4"); await Say.Line("wk_5"); w.FreeLook = true;
        await w.Offer("Lift your hand"); await w.LiftHand(); await Say.Lines("wk_6", "wk_7", "wk_8", "wk_9"); w.LowerHand();
        _ = Say.Line("wk_10"); await Wait(1.2); await w.Offer("Wipe the glass"); await w.Wipe(); pod.CrawlerLook(); await Wait(2.2);
        // he learns how long he slept and what the work is, standing still. From there on he may leave, and the rest of the talk goes along with him
        await Say.Line("wk_11"); await Wait(0.8); await Say.Lines("wk_12", "wk_13", "wk_14", "wk_15", "wk_16", "wk_17"); pod.RoomLight = 1;
        Say.Queue("wk_27"); bool inside = true; _ = Later(13, () => { if (inside) WhoSentUs(); }); await Wait(2.5); await w.Offer("Pull the release"); inside = false; await w.Release(); Say.MaySkip = false;
        await w.StepOut(); w.QueueFree(); N.CanMove = N.CanUse = N.CanLook = true; N.Lamp.Visible = true; Hud.I.Clean = false; pod.RoomDoorFree = true; There("waking_pod", "fw_out"); Sfx.I.Music("", 8);
        Hud.I.Toast(Pads.Both("W A S D to walk, mouse to look, E to use, Shift to hurry. The small map shows the way.", "Left stick to walk, press it to hurry. Right stick to look, [use] to use. The small map shows the way."), 7);
    }

    bool _asked;
    /// <summary>"By who?" The first real talk between the two. In the pod if he stays in it, or else on the way, once Atlas has shown him where to go. Once.</summary>
    void WhoSentUs() { if (_asked || S.Heard.Contains("wk_20")) return; _asked = true; Say.Queue("wk_18", "wk_19", "wk_20", "wk_21", "wk_22"); }

    // ---------------------------------------------------------------- 2. the long way to the bridge
    async Task FirstWalk()
    {
        if (_cold) { Stand(Stage.FirstWalk); if (WakingPod.I is { } p) { p.RoomDoorFree = true; p.RoomLight = 1; p.Frost = 0; } await Arrive("waking_pod", Ark.Places["waking_pod"].GlobalPosition + new Vector3(0, 0.02f, -1.6f), 180); }
        Shutter(true); Lead("glass_bridge", "Go to the bridge", "Follow the lamps"); _ = Later(16, () => { if (S.Stage == Stage.FirstWalk) Hud.I.Toast(NoahBody.Real ? Pads.Both("Tab opens the whole ship. C looks over your shoulder.", "[map] opens the whole ship. Press the right stick to look over your shoulder.") : "[map] opens the whole ship.", 7); }); Ark.Closed.Add(("S1", "bridge_s1")); Sfx.I.Music("mus_walk", 6, -9, true);
        _onEnter["S1"] = () => { Say.While(() => !S.Flags.Contains("stacks_seen"), "fw_block"); WhoSentUs(); }; _ = Later(30, () => { if (S.Stage == Stage.FirstWalk) WhoSentUs(); }); _onEnter["approach"] = () => { Say.Clear(); Say.Queue("fw_j1"); };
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
    /// <summary>Days from Neptune to the gate with the burn he chose.</summary>
    public static double PlanDays => Plan.Days;
    static Burn Plan { get { for (int i = 0; i < 3; i++) if (S.Flags.Contains("burn_" + i)) return Flight.Burns[i]; return Flight.Burns[1]; } }

    async Task Seated() { while (!H.Settled) { await Until(() => H.Settled || Ark.Here == "glass_bridge"); if (!H.Settled) await Until(() => H.Settled || Ark.Here != "glass_bridge"); } Ark.Goal = ""; }

    // 5 to 9, from the launch to the far side, are in Voyage.cs

    // the survey itself is in SurveyStage.cs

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
        Sfx.I.Music("", 2); _ = Later(SpaceView.NewDawn + 1.2, () => { if (Space.Now == SpaceView.Mode.Crossing) Hud.I.AddChild(new SystemCard { Home = true }); }); _ = Later(SpaceView.NewDawn + 4.0, () => Say.Queue("rx_1")); await Pass(true); Space.Homeward = true; Space.Departure = 1; Space.SetMode(SpaceView.Mode.Cruise); S.Stores.Fuel = Math.Max(0, S.Stores.Fuel - Stores.ReturnFuel); await Wait(1.0); Hud.I.Bars(0); Hud.I.Clean = false; H.Strapped = false; H.ResetSwitches(); S.FlightProgress = 0;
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

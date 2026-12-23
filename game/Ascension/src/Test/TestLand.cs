using System.Globalization;
using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the landing sites. -- --type living --seed 7 --tour res://land.txt, one picture a line:
///   name x,z,up,yaw,pitch[,fov] [tide=0.5] [cover=0.6] ... x and z in metres from the lander, up above the ground (or "@12" for a fixed height). Yaw 180 looks out of the ramp.
/// </summary>
public partial class TestLand : Node3D
{
    readonly LandWorld _w = new() { Name = "World" }; Camera3D _cam = null!; readonly WorldEnvironment _env = new();
    public override void _Ready()
    {
        Hud.I.Clean = true; _cam = new Camera3D { Near = 0.05f, Far = 20000, Fov = 64, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(_cam); _cam.MakeCurrent(); AddChild(_env); AddChild(_w); RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); _ = Run();
    }
    /// <summary>--how foot: walk it. With --auto 1 a script plays the whole visit, and --shots 8 takes a picture every so many seconds.</summary>
    async Task Visit(string how, WorldKind kind)
    {
        _cam.QueueFree(); var G = "res://data/"; var d = LandData.Parse(Godot.FileAccess.GetFileAsString(G + "land.json")); var sd = SurveyData.Parse(Godot.FileAccess.GetFileAsString(G + "survey_rules.json"), Godot.FileAccess.GetFileAsString(G + "survey_events.json")); int id = 1; ulong seed = ulong.Parse(Shot.I.Arg("seed", "7")); var sites = SiteMaker.Make(seed, Gate4System.Worlds[(int)kind], sd, () => id++); var site = sites[int.Parse(Shot.I.Arg("site", "0")) % sites.Count];
        var craft = new LandCraft { Name = "Craft", Position = new Vector3(0, _w.Land.Near(0, 0), 0) }; AddChild(craft); var n = new Noah { Name = "Noah" }; AddChild(n); n.Place(craft.Door, 180); craft.RampNow(1); AddChild(new LandSign { Name = "Sign" }); var v = new LandVisit { Name = "Visit" }; AddChild(v); v.Begin(_w, d, sd, new LandingOrder { Site = site, How = How.OnFoot }, craft); Hud.I.Clean = false; _w.Hasten = true; await Frames(20); _w.Hasten = false;
        Shot.I.Log($"site {site.Id} {site.Terrain} {site.Truth}, {string.Join(", ", site.Hazards.Select(h => $"{h.Kind} {h.Strength:0.0}"))}; {v.Things.Count} things to find"); if (Shot.I.Arg("time0") is { Length: > 0 } t0) v.Run.Skip(F(t0)); if (Shot.I.Arg("auto") != "") AddChild(new LandWalker { Visit = v }); if (Shot.I.Arg("limit") is { Length: > 0 } lim) GetTree().CreateTimer(F(lim)).Timeout += () => v.Run.CallOff(); var tale = await v.Play();
        Shot.I.Log($"LANDING OVER: {tale.End} after {tale.Seconds / 60:0.0} min, brought {tale.Brought.Count}, sent up {tale.SentUp.Count}, lost {tale.Lost.Count}, marked {tale.Marked.Count}, met {string.Join(", ", tale.Met)}, knowledge {tale.Knowledge:0.0}, walked {n.Walked:0} m");
    }
    /// <summary>--go 1: the whole landing as the survey calls it, from the seat in the craft to the way home, played by a script. --noride 1 leaves the ride out.</summary>
    async Task Whole(WorldKind kind)
    {
        _cam.QueueFree(); _w.QueueFree(); await Frames(1); var space = new SpaceView { Name = "Space" }; AddChild(space); await Frames(4); space.SetMode(SpaceView.Mode.FarSystem); await space.GoToWorld((int)kind, 0); var n = new Noah { Name = "Noah" }; AddChild(n); await Frames(3); Hud.I.Clean = false; if (Shot.I.Arg("speed") is { Length: > 0 } sp) Engine.TimeScale = F(sp); int id = 1; ulong seed = ulong.Parse(Shot.I.Arg("seed", "7")); var sd = SurveyData.Parse(Godot.FileAccess.GetFileAsString("res://data/survey_rules.json"), Godot.FileAccess.GetFileAsString("res://data/survey_events.json"));
        var site = SiteMaker.Make(seed, Gate4System.Worlds[(int)kind], sd, () => id++)[int.Parse(Shot.I.Arg("site", "0"))]; site.Seed = seed; Landing.Auto = Shot.I.Arg("auto") != ""; Landing.NoRide = Shot.I.Arg("noride") != ""; Landing.Stay = F(Shot.I.Arg("stay", "0")); AddChild(new LandShots { Every = F(Shot.I.Arg("every", "3")) }); if (Shot.I.Arg("limit") is { Length: > 0 } lim) GetTree().CreateTimer(F(lim)).Timeout += () => { if (Landing.I.Visit is { } v) v.Run.CallOff(); };
        Shot.I.Log($"site {site.Id} {site.Terrain}, {site.Finds.Count} finds; hook {(Landfall.Go != null ? "set" : "MISSING")}"); var r = await Landfall.Go!(site, How.OnFoot); Shot.I.Log($"RESULT taken {string.Join(",", r.Taken)} lost {string.Join(",", r.Lost)} marked {string.Join(",", r.Marked)} met {string.Join(",", r.Met)} fell {r.Fell} gave up {r.GaveUp} {r.Minutes:0.0} min; site now holds {site.Finds.Count}"); await Frames(10);
    }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Run()
    {
        try
        {
            var kind = Shot.I.Arg("type", "living") switch { "ice" => WorldKind.Ice, "ember" => WorldKind.Ember, _ => WorldKind.Living };
            if (Shot.I.Arg("trip") != "") { GetTree().Root.CallDeferred(Node.MethodName.AddChild, new LandTrip { Name = "Trip" }); return; }
            if (Shot.I.Arg("go") != "") { await Whole(kind); throw new OperationCanceledException(); }
            _w.Slice = double.Parse(Shot.I.Arg("slice", "200"), CultureInfo.InvariantCulture); await _w.Build(kind, ulong.Parse(Shot.I.Arg("seed", "7")), Shot.I.Arg("ground")); Shot.I.Log($"[land] longest piece of building in one frame: {_w.Worst:0} ms"); _env.Environment = _w.Env; Hud.I.FadeNow(0);
            if (Shot.I.Arg("how") is { Length: > 0 } how) { await Visit(how, kind); throw new OperationCanceledException(); }
            if (Shot.I.Arg("craft") != "") { var c = new LandCraft { Position = new Vector3(0, _w.Land.Near(0, 0), 0) }; AddChild(c); c.RampNow(1); var mu = LandMachine.Make(_w, 1); AddChild(mu); mu.Place(new Vector3(4.6f, 0, 8), new Vector3(0.5f, 0, 1)); await Frames(4); }
            var file = Shot.I.Arg("tour", "res://land.txt"); if (!Godot.FileAccess.FileExists(file)) { Shot.I.Log("no tour"); return; }
            foreach (var line in Godot.FileAccess.GetFileAsString(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (line[0] == '#') continue; var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); var v = p[1].Split(','); float x = F(v[0]), z = F(v[1]), y = v[2][0] == '@' ? F(v[2][1..]) : Mathf.Max(_w.Land.Height(x, z), _w.Look.HasSea ? _w.SeaNow : -1e9f) + F(v[2]); _cam.Fov = v.Length > 5 ? F(v[5]) : 64; _cam.Position = new Vector3(x, y, z); _cam.RotationDegrees = new Vector3(F(v[4]), F(v[3]), 0);
                _w.Without(""); foreach (var o in p.Skip(2)) { var q = o.Split('='); if (q[0] == "no") { _w.Without(q[1]); continue; } float k = F(q[1]); switch (q[0]) { case "tide": _w.TideNow = k; break; case "cover": _w.Look.Cover = k; break; case "storm": _w.Look.Storm = k; break; case "wind": _w.Look.Wind = k; break; case "front": _w.Front = k; break; case "rain": _w.Look.Rain = k; break; case "murk": _w.Look.Murk = k; break; case "dark": _w.Look.Dark = k; break; case "flash": _w.Look.Flash = k; break; case "chill": _w.Look.Chill = k; break; case "swell": _w.Look.Swell = k; break; case "expo": _w.Env.TonemapExposure = k; break; case "clock": _w.Look.Clock = k; break; case "dbg": _w.Debug((int)k); break; } }
                _w.Hasten = true; await Frames(3); for (int i = 0; i < 400 && _w.Laying; i++) await Frames(1); await Frames(int.Parse(Shot.I.Arg("settle", "26"))); double g = 0, c = 0; int n = int.Parse(Shot.I.Arg("time", "24")); for (int i = 0; i < n; i++) { await Frames(1); g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); c += RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()) + RenderingServer.GetFrameSetupTimeCpu(); }
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[0]}.jpg"); Shot.I.Log($"{p[0]}: gpu {g / Math.Max(n, 1):0.0} ms, cpu {c / Math.Max(n, 1):0.0} ms");
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { Shot.I.Log("PROBLEM " + e); GD.PushError(e.ToString()); }
        Shot.I.Log("TOUR DONE"); Shot.I.SaveLog("res://captures/land.log"); GetTree().Quit();
    }
}

/// <summary>A picture every so many seconds, with what the frame cost.</summary>
public partial class LandShots : Node
{
    public float Every = 3; float _t; int _n; readonly List<double> _ms = new(); double _worst;
    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); }
    public override void _Process(double delta) { _ms.Add(delta * 1000); _worst = Math.Max(_worst, delta * 1000); if ((_t += (float)delta) < Every) return; _t = 0; Shot.I.Grab($"res://captures/g{_n:00}.jpg"); var c = GetViewport().GetCamera3D(); Shot.I.Log($"g{_n++:00} gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()):0.0} worst frame {_worst:0} ms, eye {c?.GlobalPosition:0}, {Hud.I.ObjectiveNow}"); _worst = 0; }
    public override void _ExitTree() { var l = _ms.Skip(30).OrderBy(x => x).ToList(); if (l.Count > 10) Shot.I.Log($"frames {l.Count}: middle {l[l.Count / 2]:0.0} ms, worst twentieth {l[(int)(l.Count * 0.95)]:0.0} ms, over 34 ms: {l.Count(x => x > 34)}"); }
}

/// <summary>
/// From table to table inside the whole game: --scene scenes/test_land.tscn --trip 1 --stage Survey --at lab. Uncovers a site, sets a craft on it and chooses to go down himself, as a player would;
/// boards in the hangar, lets a script play the ground, comes home, and writes down what the survey holds afterwards. --stay 60 leaves after so many seconds, --fell 1 lets him fall.
/// </summary>
public partial class LandTrip : Node
{
    static void Log(string s) => Shot.I.Log("[trip] " + s); SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task<bool> Until(Func<bool> f, double most, string what) { double t = 0; while (!f()) { await Frame(); t += GetProcessDeltaTime(); if (t > most) { Log($"PROBLEM waited {most:0} s for {what}, at {Ark.I?.Here}, stage {Game.I.Stage}"); return false; } } return true; }
    async Task Wait(double s) { while (s > 0) { await Frame(); s -= GetProcessDeltaTime(); } }
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; GetTree().ChangeSceneToFile("res://scenes/ark.tscn"); try { await Go(); } catch (Exception e) { Log("PROBLEM " + e); } Shot.I.Log("TOUR DONE"); Shot.I.SaveLog("res://captures/land.log"); GetTree().Quit();
    }
    static long Video => (long)(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576);
    async Task Go()
    {
        if (!await Until(() => SurveyTable.I != null && Ark.I is { Here: "lab_windows" } && SurveyDirector.I is { Begun: true }, 60, "the lab")) return; await Wait(2.5); var d = SurveyDirector.I!; var r = d.R; Log($"in the lab, day {Game.I.S.Clock.Days:0}, video memory {Video} MB"); var shots = new LandShots { Every = (float)Shot.F(Shot.I.Arg("every", "3")) }; AddChild(shots);
        foreach (int k in new[] { 0, 3, 1, 2, 0, 3 }) { r.StartScan((Scan)k); for (double q = 0; q < 30 && r.Busy; q += 0.25) { Game.I.S.Clock.Days += 0.25; r.Tick(); r.Notes.Clear(); } } var t = SurveyTable.I!; t.Wake(); await Wait(0.4); t.Take(); await Until(() => t.Active, 5, "the table"); await Wait(1.8);
        var site = r.Here.Sites.Where(s => r.StageOf(s) == Found.Landing).Skip(int.Parse(Shot.I.Arg("site", "0"))).FirstOrDefault(); if (site == null) { Log("PROBLEM no site to land on"); return; } var c = r.S.Craft.First(x => r.CanGoDown(site.Id, x.Id).Ok); int craft = r.S.Craft.IndexOf(c); t.TakeCraft(craft); await Wait(0.8); t.SetOn(site.Id); await Wait(1.2); Log($"site {site.Id} {site.Terrain} seed {site.Seed}, {site.Finds.Count} finds, {string.Join(" ", site.Hazards.Select(h => h.Kind))}; craft {c.Id} {c.Fit}"); int before = r.S.Samples.Count, finds = site.Finds.Count; t.GoDown(); await Until(() => !t.Active, 6, "the table to let go"); await Wait(1.5); Log($"goal '{Ark.I!.Goal}', objective '{Hud.I.ObjectiveNow}', star {SpaceView.I!.StarDirection:0.00}, world {SpaceView.I.WorldDirection:0.00}, radius {SpaceView.I.GlobeRadius:0}, centre {SpaceView.I.WorldCentre:0}");
        if (!Ark.I.Places.TryGetValue("hangar", out var h) || h.FindChild("use_own_craft", true, false) is not UsePoint u) { Log("PROBLEM no place to board"); return; } Noah.I.Place(u.GlobalPosition + h.GlobalBasis * new Vector3(-0.9f, 0.02f, 0), Mathf.RadToDeg(h.GlobalRotation.Y) - 90); await Until(() => Ark.I.Here == "hangar", 6, "the hangar"); await Wait(1.6); Log($"at {Ark.I.Here}, looks at '{Noah.I.Aimed?.Label}'");
        Landing.Auto = true; Landing.NoRide = Shot.I.Arg("noride") != ""; Landing.Stay = (float)Shot.F(Shot.I.Arg("stay", "0")); if (Noah.I.Aimed == u) Noah.I.UseNow(); else { Log("PROBLEM he cannot see the hatch: used anyway"); u.Used?.Invoke(); } if (!await Until(() => Landing.Away, 8, "the landing to begin")) return; Log("away"); if (Shot.I.Arg("fell") != "") _ = Fell(); long most = 0; double left = 900; while (Landing.Away && left > 0) { await Frame(); left -= GetProcessDeltaTime(); most = Math.Max(most, Video); } if (left <= 0) { Log("PROBLEM he never came home"); return; }
        await Wait(4); Log($"home: at {Ark.I.Here}, walks {Noah.I.HasControl}, gravity {Noah.I.Gravity}, eye environment {(Noah.I.Eye.Environment == null ? "the ship's" : "STILL THE GROUND'S")}, ship seen {ArkScene.I!.Ark.Visible}, story awake {ArkScene.I.IsProcessing()}, own words {Hud.I.Veil}, most video memory {most} MB, now {Video} MB"); Log($"samples {before} to {r.S.Samples.Count}, site finds {finds} to {site.Finds.Count}, visits {site.Visits}, met {string.Join(" ", site.Met)}, craft {c.Status}, objective '{Hud.I.ObjectiveNow}'"); await Wait(3);
    }
    async Task Fell() { while (Landing.I.Visit is not { } v || v.Run.Time < 8) { await Frame(); if (!Landing.Away) return; } for (int i = 0; i < 9 && Landing.I.Visit is { } v && v.Run.End == null; i++) { v.Run.Sting(1); await Wait(0.7); } }
}

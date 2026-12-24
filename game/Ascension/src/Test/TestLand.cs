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
        if (Shot.I.Arg("vsync") != "") { DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Enabled); Engine.MaxFps = 0; } Hud.I.Clean = true; _cam = new Camera3D { Near = 0.05f, Far = 20000, Fov = 64, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(_cam); _cam.MakeCurrent(); AddChild(_env); AddChild(_w); RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); _ = Run();
    }
    /// <summary>--how foot: walk it. With --auto 1 a script plays the whole visit, and --shots 8 takes a picture every so many seconds.</summary>
    async Task Visit(string how, WorldKind kind)
    {
        _cam.QueueFree(); var G = "res://data/"; var d = LandData.Parse(Godot.FileAccess.GetFileAsString(G + "land.json")); var sd = SurveyData.Parse(Godot.FileAccess.GetFileAsString(G + "survey_rules.json"), Godot.FileAccess.GetFileAsString(G + "survey_events.json")); int id = 1; ulong seed = ulong.Parse(Shot.I.Arg("seed", "7")); var sites = SiteMaker.Make(seed, Gate4System.Worlds[(int)kind], sd, () => id++); var site = sites[int.Parse(Shot.I.Arg("site", "0")) % sites.Count];
        var craft = new LandCraft { Name = "Craft", Position = new Vector3(0, _w.Land.Near(0, 0), 0) }; AddChild(craft); var n = new Noah { Name = "Noah" }; AddChild(n); n.Place(craft.Door, 180); craft.RampNow(1); AddChild(new LandSign { Name = "Sign" }); var v = new LandVisit { Name = "Visit" }; AddChild(v); v.Begin(_w, d, sd, new LandingOrder { Site = site, How = How.OnFoot }, craft); Hud.I.Clean = false; _w.Hasten = true; await Frames(20); _w.Hasten = false;
        Shot.I.Log($"site {site.Id} {site.Terrain} {site.Truth}, {string.Join(", ", site.Hazards.Select(h => $"{h.Kind} {h.Strength:0.0}"))}; {v.Things.Count} things to find"); if (Shot.I.Arg("time0") is { Length: > 0 } t0) v.Run.Skip(F(t0)); if (Shot.I.Arg("pose") != "") { _ = v.Play(); await Poses(v, int.Parse(Shot.I.Arg("pose"))); return; } if (Shot.I.Arg("auto") != "") AddChild(new LandWalker { Visit = v }); if (Shot.I.Arg("limit") is { Length: > 0 } lim) GetTree().CreateTimer(F(lim)).Timeout += () => v.Run.CallOff(); var tale = await v.Play();
        Shot.I.Log($"LANDING OVER: {tale.End} after {tale.Seconds / 60:0.0} min, brought {tale.Brought.Count}, sent up {tale.SentUp.Count}, lost {tale.Lost.Count}, marked {tale.Marked.Count}, met {string.Join(", ", tale.Met)}, knowledge {tale.Knowledge:0.0}, walked {n.Walked:0} m");
    }
    /// <summary>--pose N: he kneels to the first N finds and takes them, lifts a stone off a foot of the team and holds a drill, with a picture at each point. Half a minute instead of a whole walk.</summary>
    async Task Poses(LandVisit v, int most)
    {
        var n = Noah.I; LandKeys.Auto = true; int pic = 0; bool out_ = Shot.I.Arg("behind") != ""; float zz = Shot.I.Arg("dark") is { Length: > 0 } k ? F(k) : 0; if (zz > 0) v.Run.Skip(zz); async Task Snap(string what) { Shot.I.Grab($"res://captures/p{pic:00}.jpg"); Shot.I.Log($"p{pic:00} {what}, arm {n.Body.HandThere(false)} far {n.Body.HandFar(false)} eye {n.Eye.GlobalPosition:0.0}"); pic++; await Frames(3); }
        async Task Time_(float s) { while (s > 0) { s -= LandTime.Of(this); await Frames(1); } }
        void Stand(Vector3 at, Vector3 look, float off) { var way = (at with { Y = 0 }).LengthSquared() > 1 ? -(at with { Y = 0 }).Normalized() : Vector3.Back; var p = at + way * off; p.Y = _w.Land.Near(p.X, p.Z) + 0.05f; var t = look - p; n.Place(p, Mathf.RadToDeg(Mathf.Atan2(-t.X, -t.Z)), -22); n.Behind = out_; }
        var done = new HashSet<Form>(); int i = 0; foreach (var t in v.Things.OrderBy(t => t.Spot.Find.Nature == Nature.Inert)) { if (i >= most) break; if (t.Spot.Find.Deep || !done.Add(t.Spot.Find.Form)) continue; i++; Stand(t.GlobalPosition, t.GlobalPosition, 1.5f); await Time_(0.8f); await Snap($"before {t.Spot.Find.Form} {t.Spot.Find.Nature}"); var job = v.Take(t); await Time_(1.3f); await Snap("over it"); for (int q = 0; q < 200 && !t.Resting; q++) await Frames(1); LandKeys.Press(); await Time_(0.45f); await Snap("drawn"); await job; await Time_(0.3f); }
        var m = v.Crew.Machines[0]; m.Place(new Vector3(7, 0, 11), new Vector3(0.3f, 0, 1)); await Time_(0.3f); Stand(m.Where, m.Where, 2.4f); await Frames(2); v.Crew.Call(m, true); await Time_(1); await Snap("caught"); var help = v.Crew.Help(m); await Time_(0.9f); await Snap("gets a grip"); LandKeys.Hold = true; await Time_(1.8f); await Snap("lifts"); await help; LandKeys.Hold = false; await Time_(0.35f); await Snap("rolls off"); await Time_(1.2f); await Snap("free");
        v.Crew.Call(m, false); await Time_(0.6f); help = v.Crew.Help(m); await Time_(1.5f); await Snap("holds the drill"); await help; await Time_(0.6f); await Snap("done");
        if (_w.Burning)
        {
            var R = _w.Land; Vector2? shore = null; Vector2 into = default; for (float x = 24; x < 90 && shore == null; x += 3) for (float z = 40; z < 110; z += 0.5f) if (R.Pool(x, z) != null && R.Pool(x, z - 1) == null) { shore = new Vector2(x, z - 1.2f); into = new Vector2(0, 1); break; }
            if (shore is { } sh) { n.Place(new Vector3(sh.X, R.Near(sh.X, sh.Y) + 0.05f, sh.Y), 180, -18); await Time_(1); await Snap($"at the river {sh:0}"); float was = v.Run.Body; n.Drive = new Vector2(0, -1); await Time_(1.5f); await Snap($"steps in, body {v.Run.Body:0.00}"); n.Drive = null; await Time_(0.6f); await Snap($"thrown out, body {v.Run.Body:0.00}"); await Time_(1.6f); await Snap($"body {was:0.00} to {v.Run.Body:0.00}, on fire still {R.Pool(n.GlobalPosition.X, n.GlobalPosition.Z) != null}"); } else Shot.I.Log("PROBLEM no shore found");
        }
        v.Run.CallOff(); await Time_(1);
    }
    /// <summary>--go 1: the whole landing as the survey calls it, from the seat in the craft to the way home, played by a script. --noride 1 leaves the ride out.</summary>
    async Task Whole(WorldKind kind)
    {
        _cam.QueueFree(); _w.QueueFree(); await Frames(1); var space = new SpaceView { Name = "Space" }; AddChild(space); await Frames(4); space.SetMode(SpaceView.Mode.FarSystem); await space.GoToWorld((int)kind, 0); var n = new Noah { Name = "Noah" }; AddChild(n); await Frames(3); Hud.I.Clean = false; if (Shot.I.Arg("speed") is { Length: > 0 } sp) Engine.TimeScale = F(sp); int id = 1; ulong seed = ulong.Parse(Shot.I.Arg("seed", "7")); var sd = SurveyData.Parse(Godot.FileAccess.GetFileAsString("res://data/survey_rules.json"), Godot.FileAccess.GetFileAsString("res://data/survey_events.json"));
        var site = SiteMaker.Make(seed, Gate4System.Worlds[(int)kind], sd, () => id++)[int.Parse(Shot.I.Arg("site", "0"))]; site.Seed = seed; Landing.Auto = Shot.I.Arg("auto") != ""; Landing.NoRide = Shot.I.Arg("noride") != ""; Landing.Stay = F(Shot.I.Arg("stay", "0")); AddChild(new LandShots { Every = F(Shot.I.Arg("every", "3")) }); if (Shot.I.Arg("limit") is { Length: > 0 } lim) GetTree().CreateTimer(F(lim)).Timeout += () => { if (Landing.I.Visit is { } v) v.Run.CallOff(); };
        Shot.I.Log($"site {site.Id} {site.Terrain}, {site.Finds.Count} finds; hook {(Landfall.Go != null ? "set" : "MISSING")}"); LandEyes.Auto = Shot.I.Arg("auto") != ""; foreach (var how in Shot.I.Arg("eyes") switch { "drone" => new[] { How.Drone }, "crawler" => new[] { How.Crawler }, "both" => new[] { How.Drone, How.Crawler }, _ => new[] { How.OnFoot } }) { var go = Landfall.Go!(site, how); if (FakePad.On && how != How.OnFoot) Shot.I.Log($"[thumbs] {how}: {await PadEyes.Run(this)}"); var r = await go; Shot.I.Log($"RESULT {how} taken {string.Join(",", r.Taken)} lost {string.Join(",", r.Lost)} marked {string.Join(",", r.Marked)} met {string.Join(",", r.Met)} fell {r.Fell} gave up {r.GaveUp} {r.Minutes:0.0} min; site now holds {site.Finds.Count}"); await Frames(10); }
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
                _w.Without(""); foreach (var o in p.Skip(2)) { var q = o.Split('='); if (q[0] == "no") { _w.Without(q[1]); continue; } float k = F(q[1]); switch (q[0]) { case "tide": _w.TideNow = k; break; case "cover": _w.Look.Cover = k; break; case "storm": _w.Look.Storm = k; break; case "wind": _w.Look.Wind = k; break; case "front": _w.Front = k; break; case "rain": _w.Look.Rain = k; break; case "murk": _w.Look.Murk = k; break; case "dark": _w.Look.Dark = k; break; case "flash": _w.Look.Flash = k; break; case "chill": _w.Look.Chill = k; break; case "swell": _w.Look.Swell = k; break; case "expo": _w.Env.TonemapExposure = k; break; case "clock": _w.Look.Clock = k; break; case "sunk": _w.Sunk = k; break; case "worry": _w.Worry = k; break; case "surge": _w.Ice?.Surge(); break; case "swim": _w.Ice?.Pass(k); break; case "dbg": _w.Debug((int)k); break; case "warp": _w.Bend(k, k); break; case "seawarp": _w.Bend(18, k); break; } }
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
/// boards in the hangar, lets a script play the ground, comes home, and writes down what the survey holds afterwards. --stay 60 leaves after so many seconds, --fell 1 lets him fall, --linger 30 stands in the hangar that long after he is home.
/// </summary>
public partial class LandTrip : Node
{
    /// <summary>True when the ship is there already (the finished game has no test scenes: --scene scenes/ark.tscn --trip 1).</summary>
    public bool Aboard;
    static void Log(string s) => Shot.I.Log("[trip] " + s); SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task<bool> Until(Func<bool> f, double most, string what) { double t = 0; while (!f()) { await Frame(); t += GetProcessDeltaTime(); if (t > most) { Log($"PROBLEM waited {most:0} s for {what}, at {Ark.I?.Here}, stage {Game.I.Stage}"); return false; } } return true; }
    async Task Wait(double s) { while (s > 0) { await Frame(); s -= GetProcessDeltaTime(); } }
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; if (!Aboard) GetTree().ChangeSceneToFile("res://scenes/ark.tscn"); try { await Go(); } catch (Exception e) { Log("PROBLEM " + e); } Shot.I.Log("TOUR DONE"); Shot.I.SaveLog("res://captures/land.log"); if (Aboard) Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
    static long Video => (long)(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576);
    async Task Go()
    {
        if (!await Until(() => SurveyTable.I != null && Ark.I is { Here: "lab_windows" } && SurveyDirector.I is { Begun: true }, 60, "the lab")) return; await Wait(2.5); var d = SurveyDirector.I!; var r = d.R; Log($"in the lab, day {Game.I.S.Clock.Days:0}, video memory {Video} MB"); var shots = new LandShots { Every = (float)Shot.F(Shot.I.Arg("every", "3")) }; AddChild(shots); int far = int.Parse(Shot.I.Arg("world", "0")); if (far != r.S.World) { Game.I.S.Stores.Fuel = 100; var a = d.GoTo(far); Log($"course for world {far}: {a.Ok} {a.Why}"); if (!await Until(() => r.S.World == far && r.S.HeadingFor < 0 && SpaceView.I is { Travelling: false }, 60, "the other world")) return; await Wait(1); Game.I.S.Stores.Fuel = 100; Log($"there on day {Game.I.S.Clock.Days:0}"); }
        foreach (int k in new[] { 0, 3, 1, 2, 0, 3 }) { r.StartScan((Scan)k); for (double q = 0; q < 30 && r.Busy; q += 0.25) { Game.I.S.Clock.Days += 0.25; r.Tick(); r.Notes.Clear(); } } var t = SurveyTable.I!; t.Wake(); await Wait(0.4); t.Take(); await Until(() => t.Active, 5, "the table"); await Wait(1.8);
        var site = r.Here.Sites.Where(s => r.StageOf(s) == Found.Landing).Skip(int.Parse(Shot.I.Arg("site", "0"))).FirstOrDefault(); if (site == null) { Log("PROBLEM no site to land on"); return; } if (Shot.I.Arg("scout") != "")
        {
            LandEyes.Auto = true; t.Choose(site.Id); await Wait(1.4); Log($"plays {string.Join(" ", Landfall.Plays)}; scout {r.CanScout(site.Id).Ok} {r.CanScout(site.Id).Why}"); t.Scout(); if (!await Until(() => Landing.Away, 8, "the drone's eyes")) return; double left = 240; while (Landing.Away && left > 0) { await Frame(); left -= GetProcessDeltaTime(); } await Wait(3); Log($"after the drone: table {t.Active}, suspended {t.Suspended}, marked {site.Finds.Count(f => f.Marked)} of {site.Finds.Count}, met {string.Join(" ", site.Met)}, camera {GetViewport().GetCamera3D()?.GetParent()?.Name}, mouse {Pointer.Mode}, own words {Hud.I.Veil}, ship seen {ArkScene.I!.Ark.Visible}, story awake {ArkScene.I.IsProcessing()}");
        }
        var c = r.S.Craft.First(x => r.CanGoDown(site.Id, x.Id).Ok); int craft = r.S.Craft.IndexOf(c); t.TakeCraft(craft); await Wait(0.8); t.SetOn(site.Id); await Wait(1.2); Log($"site {site.Id} {site.Terrain} seed {site.Seed}, {site.Finds.Count} finds, {string.Join(" ", site.Hazards.Select(h => h.Kind))}; craft {c.Id} {c.Fit}"); t.GoDown(); await Until(() => !t.Active, 6, "the table to let go"); await Wait(1.5); Log($"goal '{Ark.I!.Goal}', objective '{Hud.I.ObjectiveNow}', star {SpaceView.I!.StarDirection:0.00}, world {SpaceView.I.WorldDirection:0.00}, radius {SpaceView.I.GlobeRadius:0}, centre {SpaceView.I.WorldCentre:0}");
        home0 = Noah.I.GlobalPosition; if (!Ark.I.Places.TryGetValue("hangar", out var h) || h.FindChild("use_own_craft", true, false) is not UsePoint u) { Log("PROBLEM no place to board"); return; } Noah.I.Place(u.GlobalPosition + h.GlobalBasis * new Vector3(-0.9f, 0.02f, 0), Mathf.RadToDeg(h.GlobalRotation.Y) - 90); await Until(() => Ark.I.Here == "hangar", 6, "the hangar"); await Wait(1.6); Log($"at {Ark.I.Here}, looks at '{Noah.I.Aimed?.Label}'");
        if (!await Down(d, u, c, site.Id, Shot.I.Arg("fell") != "", false)) return; if (Shot.I.Arg("twice") == "") return;
        // once more: another place, the ride skipped with the space bar, and this time he falls
        Log("---- second landing"); Noah.I.Place(home0, 137); await Until(() => Ark.I.Here == "lab_windows", 8, "the lab again"); await Wait(1.5); r.S.Craft.ForEach(x => { if (x.Status is CraftStatus.Turnaround or CraftStatus.Repairing) { x.Status = CraftStatus.Ready; x.Until = 0; } }); t.Take(); await Until(() => t.Active, 5, "the table"); await Wait(1.5); var two = r.Here.Sites.Where(s => r.StageOf(s) == Found.Landing && s.Id != site.Id).FirstOrDefault() ?? site; var c2 = r.S.Craft.FirstOrDefault(x => r.CanGoDown(two.Id, x.Id).Ok); if (c2 == null) { Log("PROBLEM no craft for a second landing"); return; } t.TakeCraft(r.S.Craft.IndexOf(c2)); await Wait(0.6); t.SetOn(two.Id); await Wait(0.8); t.GoDown(); await Until(() => !t.Active, 6, "the table to let go"); await Wait(1.5); Noah.I.Place(u.GlobalPosition + h.GlobalBasis * new Vector3(-0.9f, 0.02f, 0), Mathf.RadToDeg(h.GlobalRotation.Y) - 90); await Until(() => Ark.I.Here == "hangar", 6, "the hangar"); await Wait(1.2); await Down(d, u, c2, two.Id, true, true);
    }
    Vector3 home0 = new(0, 0, 0);
    async Task<bool> Down(SurveyDirector d, UsePoint u, CraftState c, int id, bool fell, bool skip)
    {
        var r = d.R; var site = r.Site(id)!; int before = r.S.Samples.Count, finds = site.Finds.Count; Landing.Auto = !FakePad.On; Landing.NoRide = Shot.I.Arg("noride") != ""; Landing.Stay = fell ? 0 : (float)Shot.F(Shot.I.Arg("stay", "0")); if (FakePad.On) { if (!await FakePad.Use(this, u)) Log("PROBLEM he cannot board with a controller"); _ = Thumbs(); } else if (Noah.I.Aimed == u) Noah.I.UseNow(); else { Log("PROBLEM he cannot see the hatch: used anyway"); u.Used?.Invoke(); } if (!await Until(() => Landing.Away, 8, "the landing to begin")) return false; Log("away"); ulong t0 = Time.GetTicksMsec(); if (fell) _ = Fell(); if (skip) { LandKeys.Auto = true; LandKeys.Jet = true; } long most = 0; double left = DisplayServer.GetName() == "headless" ? 5000 : 900; bool ground = false, paused = false; while (Landing.Away && left > 0) { await Frame(); left -= GetProcessDeltaTime(); most = Math.Max(most, Video); if (!ground && Landing.I.Visit is { } v) { ground = true; LandKeys.Jet = false; Log($"on the ground after {(Time.GetTicksMsec() - t0) / 1000.0:0} s; {(c.Status == CraftStatus.Turnaround ? "a save made now has the craft home again" : $"PROBLEM a save made now has the craft {c.Status}")}"); } if (ground && !paused && !fell && Landing.I.Visit is { } w && w.Run.Time > 6) { paused = true; if (w.Sight.Marks.Find(m => m.Text == "Lander") is { } sign) { float off = sign.At.DistanceTo(w.Craft.GlobalPosition); Log($"{(off < 9 ? "" : "PROBLEM ")}the sign of the lander stands {off:0.0} m from the lander"); } if (Shot.I.Arg("time0") is { Length: > 0 } sk) w.Run.Skip((float)Shot.F(sk)); await Menu(); } } if (left <= 0) { Log("PROBLEM he never came home"); return false; }
        await Wait(Shot.F(Shot.I.Arg("linger", "4"))); Log($"home: at {Ark.I!.Here}, walks {Noah.I.HasControl}, gravity {Noah.I.Gravity}, eye environment {(Noah.I.Eye.Environment == null ? "the ship's" : "STILL THE GROUND'S")}, ship seen {ArkScene.I!.Ark.Visible}, story awake {ArkScene.I.IsProcessing()}, own words {Hud.I.Veil}, ship's hum {AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex("Ship")):0} dB, most video memory {most} MB, now {Video} MB, nodes {GetTree().GetNodeCount()}"); Log($"samples {before} to {r.S.Samples.Count}, site finds {finds} to {site.Finds.Count}, visits {site.Visits}, met {string.Join(" ", site.Met)}, craft {c.Status}, objective '{Hud.I.ObjectiveNow}'"); await Wait(3); return true;
    }
    /// <summary>What a player does with a controller between the hatch and the ground: he walks to his seat, straps in, and lowers the ramp when he is down.</summary>
    async Task Thumbs()
    {
        try
        {
            await Until(() => Landing.I.Craft is { Seat.Enabled: true } && Noah.I.HasControl, 20, "the seat"); await Wait(1.2); var seat = Landing.I.Craft!.Seat; await FakePad.Go(this, seat.GlobalPosition, 0.75f, 7); if (!await FakePad.Use(this, seat)) Log("PROBLEM he cannot strap in with a controller"); else Log("strapped in with A");
            if (Shot.I.Arg("skipride") != "") { await Wait(6); FakePad.Button(JoyButton.A, true); double w = 0; while (w < 12 && Landing.I.Visit == null) { await Frame(); w += GetProcessDeltaTime(); } FakePad.Button(JoyButton.A, false); }
            // without a picture the clock runs far ahead of the ground that is being made: hence the long wait
            UsePoint? ramp = null; await Until(() => (ramp = UsePoint.All.FirstOrDefault(x => x.Label == "Lower the ramp" && x.Available)) != null && Noah.I.HasControl, DisplayServer.GetName() == "headless" ? 3000 : 200, "the ramp"); await Wait(0.8); if (ramp == null) return; await FakePad.Go(this, ramp.GlobalPosition, 0.9f, 7); if (!await FakePad.Use(this, ramp)) Log("PROBLEM he cannot lower the ramp with a controller"); else Log("lowered the ramp with A");
        }
        catch (Exception e) { Log("PROBLEM thumbs " + e.Message); }
    }
    /// <summary>Escape on the ground: the menu opens, the weather waits, and it goes on afterwards.</summary>
    async Task Menu() { void Key() { Input.ParseInputEvent(new InputEventAction { Action = "menu", Pressed = true }); Input.ParseInputEvent(new InputEventAction { Action = "menu", Pressed = false }); } Input.ActionPress(Nm.Of("menu")); await Frame(); await Frame(); Input.ActionRelease(Nm.Of("menu")); await Wait(0.4); bool open = GetTree().Paused; double at = Landing.I.Visit?.Run.Time ?? 0; var f = Noah.I.GlobalPosition; await Wait(1.5); double later = Landing.I.Visit?.Run.Time ?? 0; Input.ActionPress(Nm.Of("menu")); await Frame(); await Frame(); Input.ActionRelease(Nm.Of("menu")); await Wait(0.4); Log($"{(open && later - at < 0.05 && !GetTree().Paused ? "the menu holds the weather" : "PROBLEM with the menu")}: opened {open}, time ran {later - at:0.00} s, he moved {Noah.I.GlobalPosition.DistanceTo(f):0.00} m, shut again {!GetTree().Paused}"); }
    async Task Fell() { while (Landing.I.Visit is not { } v || v.Run.Time < 8) { await Frame(); if (!Landing.Away) return; } for (int i = 0; i < 9 && Landing.I.Visit is { } v && v.Run.End == null; i++) { v.Run.Sting(1); await Wait(0.7); } }
}

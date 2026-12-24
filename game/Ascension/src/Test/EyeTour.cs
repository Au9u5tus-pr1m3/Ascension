using System.Globalization;
using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Plays the game from a written list, at walking pace and through the same controls as a person, and films what he sees as rows of small pictures.
/// Nothing has to be compiled to look somewhere else:
///   -- --gpu --window 1920x1080 --scene scenes/test_eye.tscn --stage Cruise --views eye --max 110        (the list is res://eye.txt; --open res://scenes/title.tscn starts elsewhere)
/// The other test drivers can be filmed too: add their options (--chair 1, --bed 1, --trip 1 ...) and leave the list with nothing but "film" and "wait".
/// One thing a line:
///   wait 2 · until here crown 20 · until stage Listen 60 · until control|seated|settled|quiet|choice|prompt|asleep|table|away 30 · log words
///   place x,z[,yaw[,pitch[,y]]] in the world · in PLACE x,z[,yaw[,pitch[,y]]] in the frame of a stop · go PLACE · to x,z · walk seconds[,yaw] · back seconds · hurry 0|1
///   look yaw,pitch[,seconds] · turn degrees,seconds · eye x,y,z[,seconds] looks at a point · mouse dx,dy[,seconds]
///   tap ACTION · hold ACTION seconds · aim NAME · use NAME (walks up, looks at it, presses E) · behind 0|1 · hud 0|1 · speed x · haste x · quiet
///   shot NAME · film NAME seconds [per second] [width] [columns or columnsxrows: a new sheet when one is full] [x0,y0,x1,y1 of the picture, or -] [starts after so many seconds] (goes on while the list does) · reel waits for every film to end
///   snap SHEET [width] [columnsxrows] adds one picture to a sheet
///   cam x,y,z,pitch,yaw[,fov] · by x,y,z tx,ty,tz [fov] a camera that goes along with Noah, in his own frame · cam off
///   gate looks for the gate from the chair · choose n · switch 0|1 offers the launch or the crossing · skin 0|1 draws the hull · bay 0..1 [warn] the door of the launch bay · ride 0|1 the bay made ready for his craft · launch n, arrive n a crew's craft through that door · press works what the chair offers · sit · leave · rest · job NAME · hands · progress x · far n
/// </summary>
public partial class EyeTour : Node
{
    public bool Aboard; static Noah N => Noah.I; static Helm H => GlassBridge.I!.Helm; double _t; Camera3D? _cam; Func<Transform3D>? _by; bool _hurry; readonly List<Reel> _reels = new(); readonly Dictionary<string, Reel> _snaps = new();
    sealed class Reel { public string Name = ""; public double Every, Next, End; public int W = 480, Cols = 4, Rows, Sheet; public Rect2 Part = new(0, 0, 1, 1); public readonly List<Image> F = new(); public readonly List<string> Says = new(); }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); static float[] V(string s) => s.Split(',').Select(F).ToArray();
    void Log(string s) => Shot.I.Log("[eye] " + s);
    async Task Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Wait(double s) { for (double t = 0; t < s; t += GetProcessDeltaTime()) await Frame(); }
    async Task<bool> Until(Func<bool> f, double most, string what) { for (double t = 0; t < most; t += GetProcessDeltaTime()) { try { if (f()) return true; } catch (NullReferenceException) { } await Frame(); } Log($"PROBLEM: waited {most:0} s for {what}, {Where()}"); return false; }
    static string Where() => $"in {Ark.I?.Here}, stage {Game.I.Stage}, objective '{Hud.I.ObjectiveNow}', goal '{Ark.I?.Goal}'{(Noah.I is { } n && IsInstanceValid(n) ? $", at {n.GlobalPosition:0.00}, looks {Mathf.RadToDeg(n.Look.X):0},{Mathf.RadToDeg(n.Look.Y):0}, control {n.HasControl}, offered '{n.Aimed?.Label}'" : "")}";

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = 900; if (!Aboard) { GetTree().Root.CallDeferred(Node.MethodName.AddChild, new EyeTour { Aboard = true, Name = "Eye" }); GetTree().ChangeSceneToFile(Shot.I.Arg("open", "res://scenes/ark.tscn")); return; }
        if (Shot.I.Arg("keys") == "") foreach (var a in InputMap.GetActions()) InputMap.ActionEraseEvents(a); _ = Go();      // nobody who uses the PC meanwhile reaches the game; the list presses actions, not keys
    }
    async Task Go()
    {
        try { foreach (var l in Godot.FileAccess.GetFileAsString(Shot.I.Arg("eye", "res://eye.txt")).Split('\n')) { var s = l.Trim(); if (s != "" && s[0] != '#') await Do(s.Split(' ', StringSplitOptions.RemoveEmptyEntries)); } }
        catch (Exception e) { Log($"PROBLEM: {e}"); }
        while (_reels.Count > 0) await Frame(); foreach (var r in _snaps.Values) Develop(r, $"_{r.Sheet}"); Log("EYE DONE"); Shot.I.SaveLog("res://captures/eye.png"); GetTree().Quit();
    }

    async Task Do(string[] p)
    {
        float A(int i, float d) => p.Length > i ? F(p[i]) : d;
        switch (p[0])
        {
            case "wait": await Wait(A(1, 1)); break;
            case "log": Log($"{_t:0.0} s  {string.Join(' ', p.Skip(1))}: {Where()}"); break;
            case "until": await Till(p); break;
            case "place": { var v = V(p[1]); N.Place(new Vector3(v[0], v.Length > 4 ? v[4] : 0.02f, v[1]), v.Length > 2 ? v[2] : Mathf.RadToDeg(N.Look.X), v.Length > 3 ? v[3] : 0); break; }
            case "in": { var m = Ark.I!.Places[p[1]]; var v = V(p[2]); N.Place(m.GlobalTransform * new Vector3(v[0], v.Length > 4 ? v[4] : 0.02f, v[1]), (v.Length > 2 ? v[2] : 0) + m.GlobalRotationDegrees.Y, v.Length > 3 ? v[3] : 0); break; }
            case "go": await Along(ShipPaths.Way(N.GlobalPosition, p[1]).Skip(1).ToList(), p[1]); break;
            case "to": { var v = V(p[1]); await Along(new() { new(v[0], v[1]) }, p[1]); break; }
            case "walk": { var v = V(p[1]); if (v.Length > 1) N.Look = new Vector2(Mathf.DegToRad(v[1]), N.Look.Y); N.DriveHurry = _hurry; N.Drive = new Vector2(0, -1); await Wait(v[0]); N.Drive = null; N.DriveHurry = false; break; }
            case "back": N.Drive = new Vector2(0, 1); await Wait(A(1, 1)); N.Drive = null; break;
            case "hurry": _hurry = p[1] != "0"; break;
            case "look": { var v = V(p[1]); await Gaze(new Vector2(Mathf.DegToRad(v[0]), Mathf.DegToRad(v[1])), v.Length > 2 ? v[2] : 0); break; }
            case "turn": { var v = V(p[1]); float from = N.Look.X; for (double t = 0; t < v[1]; t += GetProcessDeltaTime()) { N.Look = new Vector2(from + Mathf.DegToRad(v[0]) * (float)(t / v[1]), N.Look.Y); await Frame(); } break; }
            case "eye": { var v = V(p[1]); var d = new Vector3(v[0], v[1], v[2]) - N.Eye.GlobalPosition; await Gaze(new Vector2(Mathf.Atan2(-d.X, -d.Z), Mathf.Atan2(d.Y, new Vector2(d.X, d.Z).Length())), v.Length > 3 ? v[3] : 0); break; }
            case "mouse": { var v = V(p[1]); float s = v.Length > 2 ? v[2] : 0.4f; for (double t = 0; t < s; t += GetProcessDeltaTime()) { Drive.Mouse(new Vector2(v[0], v[1]) * (float)(GetProcessDeltaTime() / s)); await Frame(); } break; }
            case "tap": if (p[1] == "use" && PodEyes.I is { } pe) { pe.UseNow(); await Frame(); break; } await Tap(p[1]); break;      // in the pod a press between two frames can be missed
            case "hold": Input.ActionPress(p[1]); await Wait(A(2, 1)); Input.ActionRelease(p[1]); break;
            case "aim": await Aim(p[1], false); break;
            case "use": await Aim(p[1], true); break;
            case "behind": N.Behind = p[1] != "0"; break;
            case "hud": Hud.I.Visible = p[1] != "0"; if (MiniMap.I is { } mm) mm.Off = p[1] == "0"; break;
            case "speed": Engine.TimeScale = A(1, 1); Engine.MaxPhysicsStepsPerFrame = 32; break;
            case "haste": Say.Haste = A(1, 1); break;
            case "quiet": Say.I.Clear(); break;
            case "shot": await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[1]}.jpg"); Log($"{p[1]}: {Where()}"); break;
            case "film": { double every = 1 / A(3, 12), from = _t + A(7, 0); var grid = p.Length > 5 ? p[5].Split('x') : new[] { "4" }; _reels.Add(new Reel { Name = p[1], Every = every, Next = from, End = from + A(2, 2) - every * 0.5, W = (int)A(4, 480), Cols = (int)F(grid[0]), Rows = grid.Length > 1 ? (int)F(grid[1]) : 0, Part = p.Length > 6 && p[6].Contains(',') && V(p[6]) is { Length: 4 } q ? new Rect2(q[0], q[1], q[2] - q[0], q[3] - q[1]) : new Rect2(0, 0, 1, 1) }); break; }
            case "snap": { if (!_snaps.TryGetValue(p[1], out var r)) { var g = p.Length > 3 ? p[3].Split('x') : new[] { "2", "4" }; _snaps[p[1]] = r = new Reel { Name = p[1], W = (int)A(2, 960), Cols = (int)F(g[0]), Rows = (int)F(g[1]) }; } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); im.Resize(r.W, r.W * im.GetHeight() / im.GetWidth(), Image.Interpolation.Trilinear); r.F.Add(im); r.Says.Add($"{Ark.I?.Here} {(N != null && IsInstanceValid(N) ? $"{N.GlobalPosition:0.0} {Mathf.RadToDeg(N.Look.X):0}" : "")}"); Log($"{r.Name}_{r.Sheet} picture {r.F.Count}: {Where()}"); if (r.F.Count == r.Cols * r.Rows) { Develop(r, $"_{r.Sheet++}"); r.F.Clear(); r.Says.Clear(); } break; }
            case "reel": while (_reels.Count > 0) await Frame(); break;
            case "cam": if (p[1] == "off") { _by = null; N.Eye.MakeCurrent(); N.Body.Whole = N.Behind; } else { var v = V(p[1]); var at = new Transform3D(Basis.FromEuler(new Vector3(Mathf.DegToRad(v[3]), Mathf.DegToRad(v[4]), 0)), new Vector3(v[0], v[1], v[2])); Camera(() => at, v.Length > 5 ? v[5] : 60); } break;
            case "by": { var a = V(p[1]); var b = V(p[2]); Camera(() => { var f = new Transform3D(new Basis(Vector3.Up, N.Body.Stance is "" ? N.Look.X : N.Body.Head.Basis.GetEuler().Y), N.Body.Stance is "" ? N.GlobalPosition : N.Body.Head.Origin with { Y = N.Body.Head.Origin.Y - 1.2f }); var at = f * new Vector3(a[0], a[1], a[2]); return new Transform3D(Basis.LookingAt(f * new Vector3(b[0], b[1], b[2]) - at, Vector3.Up), at); }, A(3, 50)); break; }
            case "gate": for (double t = 0; t < A(1, 6); t += GetProcessDeltaTime()) { H.LookTo(N.Eye.GlobalPosition + SpaceView.I!.GateDirection * 100, 0.35f); await Frame(); } H.LookFree(); break;
            case "gaze": { var v = V(p[1]); for (double t = 0; t < (v.Length > 2 ? v[2] : 1.5f); t += GetProcessDeltaTime()) { H.LookTo(GlassBridge.I!.GlobalTransform * new Vector3(0, 1.33f, -23.6f) + Basis.FromEuler(new Vector3(Mathf.DegToRad(v[1]), Mathf.DegToRad(v[0]), 0)) * Vector3.Forward * 100, 0.6f); await Frame(); } H.LookFree(); break; }
            case "listen": { double t = 0; var st = Crown.I!.Station; while (t < A(1, 60) && st.Now != ListenStation.Step.Off) { float d = (float)GetProcessDeltaTime(); t += d; if (st.Now != ListenStation.Step.Gather || t > 5) st.Help(d); if (st.Now == ListenStation.Step.Name && st.NameT > 7) st.UseNow(); await Frame(); } Log($"the ear: {t:0} s, {st.Now}"); break; }
            case "lamp": { var v = V(p[1]); var k = N.Lamp.GetChildren().OfType<SpotLight3D>().First(); k.SpotAngle = v[0]; k.LightSize = v[1]; k.ShadowBlur = v[2]; k.ShadowBias = v[3]; k.ShadowNormalBias = v[4]; k.SpotAngleAttenuation = v[5]; break; }
            case "choose": await Until(() => Choose.IsOpen, 20, "a choice"); await Wait(1.2); Choose.Pick((int)A(1, 1)); await Wait(0.6); break;
            case "press": H.UseNow(); await Wait(0.2); break;
            case "switch": _ = H.Switch((int)A(1, 0), "Lift the cover", (int)A(1, 0) == 0 ? "Launch" : "Go through"); await Wait(0.2); break;
            case "skin": Exterior.I?.ShowFor(p[1] != "0"); break;
            case "bay": if (Hangar.I is { } hb) { hb.DoorHeld = true; hb.BayDoor = A(1, 1); hb.Warn = A(2, 0) > 0; } break;
            case "launch": _ = Hangar.I?.Launch((int)A(1, 1)); break;
            case "arrive": _ = Hangar.I?.Arrive((int)A(1, 1)); break;
            case "ride": if (Hangar.I is { } hr) hr.Ride = p[1] != "0"; break;
            case "sit": H.SitNow(); break;
            case "leave": H.Leave(); break;
            case "rest": Expedition.I!.MayRest(); break;
            case "job": { var j = Enum.Parse<Job>(p[1]); Expedition.I!.Open.Clear(); Expedition.I.Open.Add(j); break; }
            case "hands": foreach (var j in Jobs.I!.All.Values) if (j.Active) j.Test = new TestHands(); break;
            case "auto": foreach (var j in Jobs.I!.All.Values) if (j.Active) j.Auto = true; break;
            case "progress": Game.I.S.FlightProgress = A(1, 0.5f); break;
            case "far": await SpaceView.I!.GoToWorld((int)A(1, 0), 0); break;
            case "do": await Table(p); break;
            default: Log($"PROBLEM: '{p[0]}' is not something I can do"); break;
        }
    }
    async Task Till(string[] p)
    {
        double most = p.Length > 2 && p[1] is not ("here" or "stage" or "goal") ? F(p[2]) : p.Length > 3 ? F(p[3]) : 30; await Until(p[1] switch
        {
            "here" => () => Ark.I!.Here == p[2], "stage" => () => Game.I.Stage.ToString() == p[2], "goal" => () => Ark.I!.Goal == p[2], "control" => () => N.HasControl && Ark.I!.Here != "", "seated" => () => H.Seated, "settled" => () => H.Settled, "quiet" => () => !Say.I.Busy, "choice" => () => Choose.IsOpen,
            "asleep" => () => Sleeper.I!.Asleep, "awake" => () => !Sleeper.I!.Active, "table" => () => SurveyTable.I!.Active, "woken" => () => SurveyTable.I!.Woken, "away" => () => Landing.Away, "ground" => () => Landing.I.Visit != null, "home" => () => !Landing.Away, "space" => () => Landing.Away && Landing.I.Visit == null && Landing.I.Last != null, "aimed" => () => N.Aimed != null, "job" => () => Jobs.I!.All.Values.Any(j => j.Active), "nojob" => () => Jobs.I!.All.Values.All(j => !j.Active), "ship" => () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, "film" => () => Prologue.Now is { Rolling: true }, "pod" => () => PodEyes.I != null, "free" => () => !H.Strapped, "prompt" => () => Asked, _ => () => true
        }, most, string.Join(' ', p.Skip(1)));
    }
    async Task Table(string[] p)
    {
        var t = SurveyTable.I!; int n = p.Length > 2 && int.TryParse(p[2], out int k) ? k : 0; var r = SurveyDirector.I!.R; SiteState? Site() => r.Here.Sites.Where(s => r.StageOf(s) == Found.Landing).Skip(n).FirstOrDefault();
        switch (p[1])
        {
            case "scans": foreach (int q in new[] { 0, 3, 1, 2, 0, 3 }) { r.StartScan((Scan)q); for (double z = 0; z < 30 && r.Busy; z += 0.25) { Game.I.S.Clock.Days += 0.25; r.Tick(); r.Notes.Clear(); } } break;
            case "wake": t.Wake(); break; case "take": t.Take(); break; case "close": t.Close(); break; case "lens": t.TakeLens(n); break; case "craft": t.TakeCraft(n); break; case "choose": if (Site() is { } s1) t.Choose(s1.Id); break; case "set": if (Site() is { } s2) t.SetOn(s2.Id); break; case "send": t.SendCrew(); break; case "down": t.GoDown(); break; case "scout": LandEyes.Auto = p.Length > 3; t.Scout(); break; case "guide": LandEyes.Auto = p.Length > 3; t.Guide(); break; case "bench": t.GoBench(); break; case "world": t.ChooseWorld(n); break; case "travel": t.Travel(); break; case "home": t.AskHome(); break; case "leave": t.GoHome(); break; case "back": t.PutBack(); break;
            case "play": SurveyDirector.I.AutoPlay(n == 0 ? 40 : n); break;
        }
        await Frame();
    }

    void Camera(Func<Transform3D> at, float fov) { if (_cam == null || !IsInstanceValid(_cam)) { _cam = new Camera3D { Near = 0.03f, Far = 120000, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off }; GetTree().CurrentScene.AddChild(_cam); } _cam.Environment = N.Eye.Environment; _cam.Attributes = N.Eye.Attributes; _by = at; _cam.Fov = fov; _cam.GlobalTransform = at(); _cam.MakeCurrent(); }
    async Task Tap(string action) { await Frame(); Input.ActionPress(action); await Frame(); await Frame(); Input.ActionRelease(action); await Frame(); }
    async Task Gaze(Vector2 to, float secs) { var from = N.Look; if (secs <= 0) { N.Look = to; return; } for (double t = 0; t < secs; t += GetProcessDeltaTime()) { float k = Mathf.SmoothStep(0, 1, (float)(t / secs)); N.Look = new Vector2(Mathf.LerpAngle(from.X, to.X, k), Mathf.Lerp(from.Y, to.Y, k)); await Frame(); } N.Look = to; }
    static HBoxContainer? _box; static bool Asked => (_box ??= Hud.I.FindChildren("*", nameof(HBoxContainer), true, false).OfType<HBoxContainer>().FirstOrDefault()) is { Visible: true };
    static Vector3 Point(UsePoint u) => u.Hand?.Origin ?? u.GlobalPosition + new Vector3(0, 1.2f, 0);

    /// <summary>Walks along a line the way a person does: eyes on the way a step and a half ahead, turning without a jerk.</summary>
    async Task Along(List<Vector2> way, string name)
    {
        if (way.Count == 0) { Log($"PROBLEM: no way to {name}, {Where()}"); return; } int at = 0; double still = 0, all = 0; var last = N.GlobalPosition; N.DriveHurry = _hurry; float len = 0;
        while (at < way.Count)
        {
            await Frame(); double d = GetProcessDeltaTime(); all += d; var here = new Vector2(N.GlobalPosition.X, N.GlobalPosition.Z); if (!N.HasControl) { still = 0; N.Drive = null; continue; } var to = way[at] - here; bool end = at == way.Count - 1; if (to.Length() < (end ? 0.22f : 0.55f) || (!end && to.Length() < 1.1f && to.Dot(way[at + 1] - way[at]) < 0)) { at++; continue; }
            float yaw = Mathf.Atan2(-to.X, -to.Y), off = Mathf.AngleDifference(N.Look.X, yaw); N.Look = new Vector2(Mathf.LerpAngle(N.Look.X, yaw, 1 - Mathf.Exp(-(float)d * 4.5f)), Mathf.Lerp(N.Look.Y, -0.05f, 1 - Mathf.Exp(-(float)d * 3))); N.Drive = new Vector2(Mathf.Sin(-off), -Mathf.Cos(off)).LimitLength(1);
            var now = N.GlobalPosition; float step = new Vector2(now.X - last.X, now.Z - last.Z).Length(); len += step; still = step < 0.25f * d ? still + d : 0; last = now; if (still > 2.2) { Log($"STUCK on the way to {name} at point {at} of {way.Count} ({way[at]:0.00}): {Where()}"); N.Place(new Vector3(way[at].X, N.GlobalPosition.Y + 0.02f, way[at].Y), Mathf.RadToDeg(yaw)); still = 0; }
        }
        N.Drive = null; N.DriveHurry = false; Log($"walked {len:0} m to {name} in {all:0.0} s");
    }
    async Task Aim(string name, bool press)
    {
        UsePoint? u = null; if (!await Until(() => (u = UsePoint.All.Where(x => (x.Name == "use_" + name || x.Label == name.Replace('_', ' ')) && x.Available).OrderBy(x => x.GlobalPosition.DistanceTo(N.GlobalPosition)).FirstOrDefault()) != null, 10, $"something called {name}; there is {string.Join(", ", UsePoint.All.Where(x => x.Available).Select(x => $"{x.Name} '{x.Label}'"))}")) return;
        for (int pass = 0; pass < 2; pass++) { if (pass == 1) { var way = new Vector2(u!.GlobalPosition.X - N.GlobalPosition.X, u.GlobalPosition.Z - N.GlobalPosition.Z); float far = way.Length() - 0.75f; if (N.Aimed == u || far < 0.1f) break; var stop = new Vector2(N.GlobalPosition.X, N.GlobalPosition.Z) + way.Normalized() * far; await Along(new() { stop }, name); }
        for (double t = 0; t < 4; t += GetProcessDeltaTime()) { var v = Point(u) - N.Eye.GlobalPosition; float k = 1 - Mathf.Exp(-(float)GetProcessDeltaTime() * 6); N.Look = new Vector2(Mathf.LerpAngle(N.Look.X, Mathf.Atan2(-v.X, -v.Z), k), Mathf.Lerp(N.Look.Y, Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), k)); await Frame(); if (N.Aimed == u && t > 0.9 || pass == 0 && t > 1.2) break; } }
        Log($"{name}: offered '{N.Aimed?.Label}' from {N.GlobalPosition:0.00}, {new Vector2(u!.GlobalPosition.X - N.GlobalPosition.X, u.GlobalPosition.Z - N.GlobalPosition.Z).Length():0.00} m from the spot"); if (!press) return; if (N.Aimed != u) { Log($"PROBLEM: {name} is not what he is offered"); return; } await Tap("use");
    }

    public override void _Process(double delta)
    {
        if (!Aboard) return; _t += delta / Math.Max(0.01, Engine.TimeScale); if (_by is { } by && _cam != null && IsInstanceValid(_cam)) { _cam.GlobalTransform = by(); if (!_cam.Current) _cam.MakeCurrent(); if (Noah.I is { } n) n.Body.Whole = true; } if (_reels.Count == 0) return; Image? full = null;
        for (int i = _reels.Count - 1; i >= 0; i--)
        {
            var r = _reels[i]; if (_t >= r.Next && _t <= r.End + 0.001)
            {
                r.Next = Math.Max(r.Next + r.Every, _t + r.Every * 0.4); if (full == null) { full = GetViewport().GetTexture().GetImage(); full.Convert(Image.Format.Rgb8); } var s = full.GetSize(); var c = new Rect2I((int)(r.Part.Position.X * s.X), (int)(r.Part.Position.Y * s.Y), (int)(r.Part.Size.X * s.X), (int)(r.Part.Size.Y * s.Y)); var im = full.GetRegion(c); im.Resize(r.W, r.W * c.Size.Y / c.Size.X, Image.Interpolation.Bilinear); r.F.Add(im); r.Says.Add($"{_t:0.0} {Ark.I?.Here}"); if (r.Rows > 0 && r.F.Count == r.Cols * r.Rows) { Develop(r, $"_{r.Sheet++}"); r.F.Clear(); r.Says.Clear(); }
            }
            if (_t > r.End) { _reels.RemoveAt(i); Develop(r, r.Rows > 0 ? $"_{r.Sheet}" : ""); }
        }
    }
    void Develop(Reel r, string more)
    {
        if (r.F.Count == 0) return; int w = r.F[0].GetWidth(), h = r.F[0].GetHeight(), rows = (r.F.Count + r.Cols - 1) / r.Cols; var sheet = Image.CreateEmpty(w * r.Cols + 2 * (r.Cols - 1), h * rows + 2 * (rows - 1), false, Image.Format.Rgb8); for (int i = 0; i < r.F.Count; i++) sheet.BlitRect(r.F[i], new Rect2I(0, 0, w, h), new Vector2I(i % r.Cols * (w + 2), i / r.Cols * (h + 2)));
        sheet.SaveJpg(ProjectSettings.GlobalizePath($"res://captures/{r.Name}{more}.jpg"), 0.9f); Log($"film {r.Name}{more}: {r.F.Count} pictures, from {r.Says[0]} to {r.Says[^1]}");
    }
}

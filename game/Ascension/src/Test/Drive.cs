using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Small tools the scripted runs share: press a key the way a person does, wait in real time, take a picture.</summary>
public static class Drive
{
    static int _n; static bool _taking;
    public static bool Caps => Shot.I.Arg("caps", "1") != "0";
    public static async Task Frame(Node n) => await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame);
    /// <summary>Real seconds, whatever speed the game is running at.</summary>
    public static async Task Wait(Node n, double s) { var t = Time.GetTicksMsec(); while ((Time.GetTicksMsec() - t) / 1000.0 < s) await Frame(n); }
    public static async Task<bool> Until(Node n, Func<bool> f, double max, string what) { var t = Time.GetTicksMsec(); while (!f()) { await Frame(n); if ((Time.GetTicksMsec() - t) / 1000.0 > max) { Log($"PROBLEM: waited {max:0}s for {what}"); return false; } } return true; }
    public static async Task Cap(Node n, string name)
    {
        if (!Caps || _taking) return; _taking = true; float ts = (float)Engine.TimeScale; if (ts > 1) Engine.TimeScale = 0.05; for (int i = 0; i < (ts > 1 ? 14 : 2); i++) await Frame(n);
        await n.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/pt_{_n++:000}_{name}.jpg"); Engine.TimeScale = ts; _taking = false;
    }
    /// <summary>Press and let go of the first key an action has.</summary>
    public static async Task Tap(Node n, string action, double hold = 0.05)
    {
        if (FakePad.On) { await FakePad.Tap(n, action, Math.Max(hold, 0.09)); return; }
        if (InputMap.ActionGetEvents(action).OfType<InputEventKey>().FirstOrDefault() is not { } k) return;
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k.PhysicalKeycode, Keycode = k.PhysicalKeycode, Pressed = true }); await Wait(n, hold);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k.PhysicalKeycode, Keycode = k.PhysicalKeycode, Pressed = false }); await Frame(n); await Frame(n);
    }
    public static void Mouse(Vector2 by) => Input.ParseInputEvent(new InputEventMouseMotion { Relative = by, ScreenRelative = by });
    public static void Log(string s) { Shot.I.Log($"[run {Time.GetTicksMsec() / 1000.0:0.0}s] {s}"); Shot.I.SaveLog("res://captures/live.png"); }
    public static void Finish(Node n, string s) { Log(s); Shot.I.SaveLog("res://captures/play.png"); n.GetTree().Quit(); }
}

/// <summary>Works the title by itself: looks through the settings, then begins, or carries on from the save.</summary>
public partial class TitleDriver : Node
{
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; Drive.Log("title"); await Drive.Wait(this, 5.5); await Drive.Cap(this, "title"); bool go = Shot.I.Arg("continue") != "";
        if (Shot.I.Arg("front") != "")
        {
            int downs = Game.HasSave ? 3 : 2; for (int i = 0; i < downs; i++) { await Drive.Tap(this, "back"); await Drive.Wait(this, 0.12); } await Drive.Tap(this, "use"); await Drive.Wait(this, 0.9); await Drive.Cap(this, "settings");
            for (int k = 0; k < 4; k++) { await Drive.Tap(this, "right"); await Drive.Wait(this, 0.15); } await Drive.Wait(this, 0.3); Drive.Log($"graphics back to {Settings.Quality}, sound {Settings.Master:0.0}"); await Drive.Tap(this, "fwd"); await Drive.Wait(this, 0.15); await Drive.Tap(this, "use"); await Drive.Wait(this, 0.6);
        }
        if (go && Game.HasSave) { Drive.Log("pressing Continue"); await Drive.Tap(this, "use"); return; }
        if (Game.HasSave) { await Drive.Tap(this, "back"); await Drive.Wait(this, 0.15); await Drive.Tap(this, "use"); await Drive.Wait(this, 0.6); if (Shot.I.Arg("front") != "") await Drive.Cap(this, "sure"); await Drive.Tap(this, "back"); await Drive.Wait(this, 0.15); }
        Drive.Log("pressing Begin"); for (int i = 0; i < 40 && !Director.I.Busy; i++) { await Drive.Tap(this, "use"); await Drive.Wait(this, 0.5); }      // on the very first start the menu may still be on its way
    }
}

/// <summary>Opens every kept save from the title and checks that Noah wakes in the right place with something to do.</summary>
public partial class SaveTour : Node
{
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 3); var list = Shot.I.Arg("saves") is { Length: > 1 } w ? w.Split(',') : Enum.GetNames<Stage>().Skip(2).ToArray(); int good = 0;
        foreach (var s in list)
        {
            var from = ProjectSettings.GlobalizePath($"user://snap_{s}.json"); if (!File.Exists(from)) { Drive.Log($"no kept save for {s}"); continue; } File.Copy(from, ProjectSettings.GlobalizePath("user://save.json"), true);
            if (GetTree().CurrentScene is not TitleScene) { Director.I.Goto("res://scenes/title.tscn"); await Drive.Until(this, () => GetTree().CurrentScene is TitleScene && !Director.I.Busy, 25, "the title"); await Drive.Wait(this, 1); }
            var t = Time.GetTicksMsec(); Director.I.Continue(); if (!await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 40, $"the ship from {s}")) continue; double load = (Time.GetTicksMsec() - t) / 1000.0; await Drive.Wait(this, 5.5);
            Drive.Log($"{s}: opened in {load:0.0}s, at {Ark.I!.Here}, stage {Game.I.Stage}, chair {Helm.I?.Seated}, walks {Noah.I.HasControl}, goal '{Ark.I.Goal}', objective '{Hud.I.ObjectiveNow}', {Performance.GetMonitor(Performance.Monitor.TimeFps):0} fps"); await Drive.Cap(this, "save_" + s); good++;
        }
        Drive.Finish(this, $"SAVES DONE, {good} of {list.Length} opened");
    }
}

/// <summary>"--pkeys 1" presses the keys of the prologue the way a person would: stop it, start it, captions off and on, then hold Escape to leave.</summary>
public partial class FilmKeys : Node
{
    // "--pad 1": the same with a controller, where A stops it, Y takes the captions away and B, held, leaves
    static void Key(Godot.Key k, bool down) { if (FakePad.On) { FakePad.Button(k switch { Godot.Key.Space => JoyButton.A, Godot.Key.C => JoyButton.Y, _ => JoyButton.B }, down); return; } Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down }); }
    async Task Tap(Godot.Key k) { Key(k, true); await Drive.Wait(this, 0.08); Key(k, false); await Drive.Wait(this, 0.1); }
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 4); Director.I.StartNew(); await Drive.Until(this, () => Prologue.Now is { Rolling: true }, 40, "the film to roll"); await Drive.Wait(this, 3); if (Prologue.Now is not { } p) { Drive.Finish(this, "PROBLEM: no film"); return; }
        await Tap(Godot.Key.Space); double b = p.T; await Drive.Wait(this, 1.2); double c = p.T; await Drive.Cap(this, "film_paused"); Drive.Log($"space stops it: {c - b:0.00}s went by" + (c - b < 0.05 ? " ok" : " PROBLEM"));
        await Tap(Godot.Key.Space); await Drive.Wait(this, 1.2); Drive.Log($"space starts it: {p.T - c:0.00}s went by" + (p.T - c > 0.8 ? " ok" : " PROBLEM")); bool s0 = p.Subs; await Tap(Godot.Key.C); bool s1 = p.Subs; await Tap(Godot.Key.C); Drive.Log($"C turns captions {s0}, {s1}, {p.Subs}" + (s0 && !s1 && p.Subs ? " ok" : " PROBLEM"));
        await Tap(Godot.Key.Escape); await Drive.Wait(this, 0.6); Drive.Log($"a short Escape does nothing: {Prologue.Now == p}" + (Prologue.Now == p ? " ok" : " PROBLEM")); Key(Godot.Key.Escape, true); await Drive.Wait(this, 0.6); await Drive.Cap(this, "film_skip"); await Drive.Wait(this, 1.2); Key(Godot.Key.Escape, false);
        bool there = await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 40, "the ship"); Drive.Finish(this, $"holding Escape leaves the film: {there}, stage {Game.I.Stage}. FILM KEYS DONE");
    }
}

/// <summary>"--plain 1" is the game exactly as a player starts it: his settings, full screen, the screen's own pace. It skips the film, looks round the pod and leaves.</summary>
public partial class PlainTest : Node
{
    void Look(string name) { var v = GetViewport(); Drive.Log($"{name}: window {DisplayServer.WindowGetSize()} {DisplayServer.WindowGetMode()}, screen {DisplayServer.ScreenGetSize()} at {DisplayServer.ScreenGetRefreshRate():0} Hz, vsync {DisplayServer.WindowGetVsyncMode()}, quality {Settings.Quality}, 3D scale {v.Scaling3DScale:0.00} {v.Scaling3DMode}, {Performance.GetMonitor(Performance.Monitor.TimeFps):0} fps, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB; {DiskCheck.Memory()}"); }
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 7); Look("title"); await Drive.Cap(this, "plain_title"); await Drive.Tap(this, "back"); await Drive.Wait(this, 0.3); await Drive.Tap(this, "use");
        await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 60, "the ship"); await Drive.Wait(this, 14); Look("pod"); await Drive.Cap(this, "plain_pod"); Drive.Finish(this, "PLAIN DONE");
    }
}

/// <summary>"--loop 8" begins a new game again and again, prologue and all, to catch anything that only goes wrong now and then.</summary>
public partial class LoopTest : Node
{
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 4); int n = int.Parse(Shot.I.Arg("loop"));
        for (int i = 1; i <= n; i++)
        {
            if (GetTree().CurrentScene is not TitleScene) { Director.I.Goto("res://scenes/title.tscn"); await Drive.Until(this, () => GetTree().CurrentScene is TitleScene && !Director.I.Busy, 25, "the title"); await Drive.Wait(this, 0.6 + 0.3 * (i % 3)); }
            var t = Time.GetTicksMsec(); Director.I.StartNew(); if (!await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 60, "the ship after the prologue")) break; await Drive.Wait(this, 1.2);
            Drive.Log($"round {i}: prologue to pod in {(Time.GetTicksMsec() - t) / 1000.0:0.0}s, stage {Game.I.Stage}, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB, objects {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount):0}");
        }
        Drive.Finish(this, "LOOP DONE");
    }
}

/// <summary>Goes through the things that sit on top of the game: map, sled, outside view, pause, settings, time keys, the chair and the bunk.</summary>
public partial class UiTour : Node
{
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 3); var from = ProjectSettings.GlobalizePath("user://snap_Cruise.json"); if (File.Exists(from)) File.Copy(from, ProjectSettings.GlobalizePath("user://save.json"), true); Director.I.Continue();
        await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 40, "the ship"); await Drive.Wait(this, 4); var c = Game.I.S.Clock; await Drive.Cap(this, "hud");
        await Drive.Tap(this, "faster"); await Drive.Wait(this, 0.3); int a = c.Speed; await Drive.Tap(this, "faster"); await Drive.Wait(this, 0.3); int b = c.Speed; await Drive.Tap(this, "slower"); await Drive.Tap(this, "slower"); await Drive.Wait(this, 0.2); Drive.Log($"time keys, which only work at the survey: {a}, {b}, back to {c.Speed}" + (a == 1 && b == 1 && c.Speed == 1 ? " ok" : " PROBLEM"));
        await Drive.Tap(this, "map"); await Drive.Wait(this, 1.2); Drive.Log($"map open {ShipMap.I!.Shown}"); await Drive.Tap(this, "right"); await Drive.Tap(this, "right"); await Drive.Wait(this, 0.4); await Drive.Cap(this, "map"); var was = Ark.I!.Here; await Drive.Tap(this, "use"); await Drive.Wait(this, 4.5); Drive.Log($"sled from {was} to {Ark.I.Here}, walks {Noah.I.HasControl}, feet at {Noah.I.GlobalPosition:0.0}" + (was == Ark.I.Here ? " PROBLEM" : " ok")); await Drive.Cap(this, "sled");
        if (Shot.I.Arg("ui") != "3") foreach (var to in Ark.Map.Where(s => s.Id != "node" && !s.Key.StartsWith("bridge") && !s.Key.StartsWith("core") && s.Key != "cabin_passage" && s.Key != "approach").Select(s => s.Key))
        { ShipMap.Ride(to); await Drive.Wait(this, 3.6); var p = Noah.I.GlobalPosition; await Drive.Wait(this, 0.4); bool ok = (Ark.I.Here == to || (to, Ark.I.Here) is ("crown", "approach") or ("cabin", "cabin_passage") or ("waking_pod", "S1")) && Noah.I.IsOnFloor() && Noah.I.HasControl; Drive.Log($"sled to {to}: at {Ark.I.Here}, {p:0.00}, floor {Noah.I.IsOnFloor()}" + (ok ? " ok" : " PROBLEM")); if (Shot.I.Arg("ui") == "2") await Drive.Cap(this, "stop_" + to); }
        await Drive.Tap(this, "outside"); await Drive.Wait(this, 3); Drive.Log($"outside {Outside.I!.On}" + (Outside.I.On ? " ok" : " PROBLEM")); await Drive.Cap(this, "outside"); Drive.Mouse(new Vector2(700, -60)); await Drive.Wait(this, 1.2); await Drive.Cap(this, "outside_b"); await Drive.Tap(this, "outside"); await Drive.Wait(this, 2); Drive.Log($"back inside {!Outside.I.On}, walks {Noah.I.HasControl}");
        await Drive.Tap(this, "menu"); await Drive.Wait(this, 1); Drive.Log($"paused {GetTree().Paused}" + (GetTree().Paused ? " ok" : " PROBLEM")); await Drive.Cap(this, "pause"); await Drive.Tap(this, "back"); await Drive.Tap(this, "use"); await Drive.Wait(this, 0.8); await Drive.Cap(this, "pause_settings"); await Drive.Tap(this, "menu"); await Drive.Wait(this, 0.6); await Drive.Tap(this, "menu"); await Drive.Wait(this, 0.8); await Drive.Tap(this, "back"); await Drive.Tap(this, "back"); await Drive.Tap(this, "use"); await Drive.Wait(this, 0.9); await Drive.Cap(this, "pause_controls"); await Drive.Tap(this, "menu"); await Drive.Wait(this, 0.6); Drive.Log($"paused {GetTree().Paused}, walks {Noah.I.HasControl}" + (GetTree().Paused ? " PROBLEM" : " ok"));
        double walked = Noah.I.Walked; Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = true }); await Drive.Wait(this, 1.2); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = false }); Drive.Log($"W walks {Noah.I.Walked - walked:0.0} m" + (Noah.I.Walked - walked > 0.8 ? " ok" : " PROBLEM"));
        Drive.Finish(this, "UI TOUR DONE");
    }
}

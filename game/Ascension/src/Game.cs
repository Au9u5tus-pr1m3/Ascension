using System.Text.Json;
using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Autoload. Holds the saved state, runs the clock and saves the game.</summary>
public partial class Game : Node
{
    public static Game I { get; private set; } = null!;
    public GameState S { get; private set; } = new();
    /// <summary>Raised on the main thread whenever the stage moves on.</summary>
    public event Action<Stage>? StageChanged;
    /// <summary>True while the in-world clock is held (menus, mini-games, story beats).</summary>
    public bool HoldClock { get; set; }

    const string SavePath = "user://save.json";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, IncludeFields = false };

    public override void _EnterTree()
    {
        I = this; Slim.Run(); Open(true);
        ProcessMode = ProcessModeEnum.Always;
        InputSetup.Install(); AddChild(new Pads());
        // the garbage collector does its long rounds beside the game, not in the middle of a frame
        System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
    }

    public override void _Process(double delta)
    {
        S.OpenSeconds += delta; Complain();
        if (!GetTree().Paused && !HoldClock) S.Clock.Advance(delta);
    }

    public Stage Stage => S.Stage;

    public void SetStage(Stage s, bool save = true)
    {
        S.Stage = s;
        GD.Print($"[stage] {s}");
        StageChanged?.Invoke(s);
        if (save) Save();
    }

    public void NewGame() { Spare(); S = new GameState(); }
    /// <summary>Starting again keeps a copy of the game that was there, as save_before.json beside it.</summary>
    static void Spare() { try { if (SaveFile is { } f) File.Copy(f, Path.Combine(Path.GetDirectoryName(f) ?? ".", "save_before.json"), true); } catch (Exception e) { GD.PushWarning($"No spare of the old save: {e.Message}"); } }

    // A save goes to the game's own folder in Windows. When that drive is full it goes beside the game instead, and whichever is newer is the one that opens.
    static string Beside => OS.HasFeature("editor") ? ProjectSettings.GlobalizePath("res://captures/save.json") : Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", "save.json");
    static string[] Places => new[] { ProjectSettings.GlobalizePath(SavePath), Beside };
    /// <summary>The newest save, wherever it is.</summary>
    public static string? SaveFile { get { Written(); try { return Places.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault(); } catch { return null; } } }
    public static bool HasSave => SaveFile != null;
    ulong _said;

    // writing it down is another thread's work: with a virus guard looking on, a file can take a fiftieth of a second or more, and that would be a jolt in his walk every 45 seconds
    static Task _writing = Task.CompletedTask; volatile string? _trouble;
    /// <summary>Wait until the last save is on the disk: before one is read, and before the game closes.</summary>
    static void Written() { try { _writing.Wait(4000); } catch { } }
    public override void _ExitTree() { Written(); Open(false); }
    /// <summary>
    /// running.txt is there while the game is open. Is it still there at the next start, then the last session was cut off, and the engine may have left half a pipeline cache behind:
    /// it throws such a file away and builds everything again, a minute without a picture. The start file puts the shipped one back when it finds this (docs/build/play_ascension.bat).
    /// </summary>
    static void Open(bool yes) { try { var p = ProjectSettings.GlobalizePath("user://running.txt"); if (yes) File.WriteAllText(p, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}"); else File.Delete(p); } catch { } }
    public void Save()
    {
        string text; try { text = JsonSerializer.Serialize(S, Json); } catch (Exception e) { GD.PushWarning($"Save failed: {e.Message}"); return; }
        var places = Places; _writing = _writing.ContinueWith(_ => Write(places, text), TaskScheduler.Default);
    }
    void Write(string[] places, string text)
    {
        string why = ""; foreach (var p in places)
        {
            try { File.WriteAllText(p + ".tmp", text); File.Move(p + ".tmp", p, true); return; }
            catch (Exception e) { why += e.Message + " "; try { File.Delete(p + ".tmp"); } catch { } }
        }
        _trouble = why;
    }
    void Complain()
    {
        if (_trouble is not { } why) return; _trouble = null; GD.PushWarning($"Save failed: {why}");
        if (_said == 0 || Time.GetTicksMsec() - _said > 180000) { _said = Time.GetTicksMsec(); Hud.I?.Toast("Your progress could not be saved. Is the drive full?", 9); }
    }

    /// <summary>A save read and written again, to check nothing is lost on the way.</summary>
    public static string Again(string text) => JsonSerializer.Serialize(JsonSerializer.Deserialize<GameState>(text, Json), Json);

    public bool Load()
    {
        try
        {
            if (SaveFile is not { } f) return false;
            var s = JsonSerializer.Deserialize<GameState>(File.ReadAllText(f), Json);
            if (s == null) return false;
            S = s;
            return true;
        }
        catch (Exception e) { GD.PushWarning($"Load failed: {e.Message}"); return false; }
    }
}

/// <summary>Input actions, defined in code so there is one place to change them.</summary>
public static class InputSetup
{
    public static void Install()
    {
        Key("fwd", Godot.Key.W, Godot.Key.Up); Key("back", Godot.Key.S, Godot.Key.Down);
        Key("left", Godot.Key.A, Godot.Key.Left); Key("right", Godot.Key.D, Godot.Key.Right);
        Key("use", Godot.Key.E); Key("hurry", Godot.Key.Shift); Key("cancel", Godot.Key.Q); Key("behind", Godot.Key.C);
        Key("leave", Godot.Key.E); Pad("leave", JoyButton.B);      // the same key that starts a thing also ends it; on a controller A works things, so B leaves
        Key("map", Godot.Key.Tab, Godot.Key.M); Key("outside", Godot.Key.V); Key("faster", Godot.Key.F);
        Key("slower", Godot.Key.G); Key("confirm", Godot.Key.Space, Godot.Key.Enter);
        Key("alt", Godot.Key.R); Key("menu", Godot.Key.Escape); Key("next", Godot.Key.X); Key("prev", Godot.Key.Z);
        Pad("use", JoyButton.A); Pad("confirm", JoyButton.A); Pad("cancel", JoyButton.B); Pad("alt", JoyButton.X);
        Pad("outside", JoyButton.Y); Pad("hurry", JoyButton.LeftStick); Pad("map", JoyButton.Back); Pad("map", JoyButton.Touchpad); Pad("menu", JoyButton.Start);
        Pad("next", JoyButton.RightShoulder); Pad("prev", JoyButton.LeftShoulder);
        Pad("faster", JoyButton.DpadUp); Pad("slower", JoyButton.DpadDown); Pad("behind", JoyButton.RightStick);
        Pad("pad_up", JoyButton.DpadUp); Pad("pad_down", JoyButton.DpadDown); Pad("pad_left", JoyButton.DpadLeft); Pad("pad_right", JoyButton.DpadRight);
        Axis("fwd", JoyAxis.LeftY, -1); Axis("back", JoyAxis.LeftY, 1); Axis("left", JoyAxis.LeftX, -1); Axis("right", JoyAxis.LeftX, 1);
        Axis("look_left", JoyAxis.RightX, -1); Axis("look_right", JoyAxis.RightX, 1); Axis("look_up", JoyAxis.RightY, -1); Axis("look_down", JoyAxis.RightY, 1);
        Mouse("grab", MouseButton.Left); Mouse("grab_alt", MouseButton.Right);
        Axis("grab", JoyAxis.TriggerRight, 1); Axis("grab_alt", JoyAxis.TriggerLeft, 1); foreach (var t in new[] { "grab", "grab_alt" }) InputMap.ActionSetDeadzone(t, 0.35f);      // a finger that only rests on a trigger presses nothing
    }
    /// <summary>For tests: only the controller with this number counts.</summary>
    public static void Only(int device) { foreach (var a in InputMap.GetActions()) foreach (var e in InputMap.ActionGetEvents(a)) if (e is InputEventJoypadButton or InputEventJoypadMotion) e.Device = device; }
    static void Ensure(string a) { if (!InputMap.HasAction(a)) InputMap.AddAction(a, 0.2f); }
    static void Key(string a, params Key[] keys) { Ensure(a); foreach (var k in keys) InputMap.ActionAddEvent(a, new InputEventKey { PhysicalKeycode = k }); }
    // Device -1 is any controller: the one in his hands need not be the first that Windows counts
    static void Pad(string a, JoyButton b) { Ensure(a); InputMap.ActionAddEvent(a, new InputEventJoypadButton { ButtonIndex = b, Device = -1 }); }
    static void Axis(string a, JoyAxis ax, float v) { Ensure(a); InputMap.ActionAddEvent(a, new InputEventJoypadMotion { Axis = ax, AxisValue = v, Device = -1 }); }
    static void Mouse(string a, MouseButton b) { Ensure(a); InputMap.ActionAddEvent(a, new InputEventMouseButton { ButtonIndex = b }); }
}

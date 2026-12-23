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
        I = this;
        ProcessMode = ProcessModeEnum.Always;
        InputSetup.Install();
    }

    public override void _Process(double delta)
    {
        S.OpenSeconds += delta;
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
    public static string? SaveFile { get { try { return Places.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault(); } catch { return null; } } }
    public static bool HasSave => SaveFile != null;
    ulong _said;

    public void Save()
    {
        string text; try { text = JsonSerializer.Serialize(S, Json); } catch (Exception e) { GD.PushWarning($"Save failed: {e.Message}"); return; }
        foreach (var p in Places)
        {
            try { File.WriteAllText(p + ".tmp", text); File.Move(p + ".tmp", p, true); return; }
            catch (Exception e) { GD.PushWarning($"Save failed: {e.Message}"); try { File.Delete(p + ".tmp"); } catch { } }
        }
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
        Key("slower", Godot.Key.G); Key("hold", Godot.Key.P); Key("confirm", Godot.Key.Space, Godot.Key.Enter);
        Key("alt", Godot.Key.R); Key("menu", Godot.Key.Escape); Key("next", Godot.Key.X); Key("prev", Godot.Key.Z);
        Pad("use", JoyButton.A); Pad("confirm", JoyButton.A); Pad("cancel", JoyButton.B); Pad("alt", JoyButton.X);
        Pad("outside", JoyButton.Y); Pad("hurry", JoyButton.LeftStick); Pad("map", JoyButton.Back); Pad("menu", JoyButton.Start);
        Pad("next", JoyButton.RightShoulder); Pad("prev", JoyButton.LeftShoulder);
        Pad("faster", JoyButton.DpadUp); Pad("slower", JoyButton.DpadDown); Pad("hold", JoyButton.DpadLeft);
        Axis("fwd", JoyAxis.LeftY, -1); Axis("back", JoyAxis.LeftY, 1); Axis("left", JoyAxis.LeftX, -1); Axis("right", JoyAxis.LeftX, 1);
        Axis("look_left", JoyAxis.RightX, -1); Axis("look_right", JoyAxis.RightX, 1); Axis("look_up", JoyAxis.RightY, -1); Axis("look_down", JoyAxis.RightY, 1);
        Mouse("grab", MouseButton.Left); Mouse("grab_alt", MouseButton.Right);
        Axis("grab", JoyAxis.TriggerRight, 1); Axis("grab_alt", JoyAxis.TriggerLeft, 1);
    }
    static void Ensure(string a) { if (!InputMap.HasAction(a)) InputMap.AddAction(a, 0.2f); }
    static void Key(string a, params Key[] keys) { Ensure(a); foreach (var k in keys) InputMap.ActionAddEvent(a, new InputEventKey { PhysicalKeycode = k }); }
    static void Pad(string a, JoyButton b) { Ensure(a); InputMap.ActionAddEvent(a, new InputEventJoypadButton { ButtonIndex = b }); }
    static void Axis(string a, JoyAxis ax, float v) { Ensure(a); InputMap.ActionAddEvent(a, new InputEventJoypadMotion { Axis = ax, AxisValue = v }); }
    static void Mouse(string a, MouseButton b) { Ensure(a); InputMap.ActionAddEvent(a, new InputEventMouseButton { ButtonIndex = b }); }
}

using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Autoload. Moves between the big scenes: title, prologue, the ship.</summary>
public partial class Director : Node
{
    public static Director I { get; private set; } = null!;
    public bool Busy { get; private set; }

    public override void _EnterTree() { I = this; ProcessMode = ProcessModeEnum.Always; }

    public async void Goto(string scene, float fadeOut = 0.8f, float fadeIn = 1.2f)
    {
        if (Busy) return; Busy = true; if (fadeIn < 0) Dark(); else Light(1);
        if (fadeOut > 0) await Hud.I.Fade(1, fadeOut); else Hud.I.FadeNow(1);
        Say.I.Clear(); Hud.I.Objective(""); Hud.I.NoPrompt(); Hud.I.Bars(0);
        // leave the old scene first, in the dark, and let all it held be cleaned away before anything new is loaded
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Shot.Doing = "leaving the old scene"; GetTree().UnloadCurrentScene(); Shot.Doing = "letting the film go"; if (!scene.Contains("prologue")) Keep.DropFilm(); await Keep.Sweep(this);
        Shot.Doing = "reading " + scene; ResourceLoader.LoadThreadedRequest(scene);
        while (ResourceLoader.LoadThreadedGetStatus(scene) == ResourceLoader.ThreadLoadStatus.InProgress) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (ResourceLoader.LoadThreadedGet(scene) is PackedScene p) { Shot.Doing = "opening " + scene; GetTree().ChangeSceneToPacked(p); } else GD.PushError($"Cannot open {scene}");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        // sweep up now, while it is dark, what the building left behind: later the same round stops the picture for a thirtieth of a second, some steps into the game
        GC.Collect(); Busy = false; Shot.Doing = "playing " + scene;
        if (fadeIn >= 0) _ = Hud.I.Fade(0, fadeIn);
    }

    // Between the film and the pod there is nothing to see while the ship is read. A slow beat says that something is there.
    AudioStreamPlayer? _beat;
    void Dark() { _beat ??= Sfx.I.Swell("dark_pulse", 0, 2.5f, "Ui"); }
    /// <summary>The first light has come: the beat in the dark goes.</summary>
    public void Light(float seconds = 4) { if (_beat is not { } b) return; _beat = null; Sfx.I.Fade(b, seconds); }

    public void StartNew() { Early.First("film"); Game.I.NewGame(); Goto("res://scenes/prologue.tscn", 1.2f, 0f); }
    public void Continue() { Early.First("ship", true); if (Game.I.Load()) Goto(Game.I.Stage == Stage.Prologue ? "res://scenes/prologue.tscn" : "res://scenes/ark.tscn"); else StartNew(); }
    public void AfterPrologue() { Early.First("ship", true); Game.I.SetStage(Stage.Waking); Goto("res://scenes/ark.tscn", 0f, -1f); }
}

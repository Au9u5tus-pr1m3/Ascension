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
        if (Busy) return; Busy = true;
        if (fadeOut > 0) await Hud.I.Fade(1, fadeOut); else Hud.I.FadeNow(1);
        Say.I.Clear(); Hud.I.Objective(""); Hud.I.NoPrompt(); Hud.I.Bars(0);
        // leave the old scene first, in the dark, and let all it held be cleaned away before anything new is loaded
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Shot.Doing = "leaving the old scene"; GetTree().UnloadCurrentScene(); Shot.Doing = "letting the film go"; if (!scene.Contains("prologue")) Keep.DropFilm(); await Keep.Sweep(this);
        Shot.Doing = "reading " + scene; ResourceLoader.LoadThreadedRequest(scene);
        while (ResourceLoader.LoadThreadedGetStatus(scene) == ResourceLoader.ThreadLoadStatus.InProgress) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (ResourceLoader.LoadThreadedGet(scene) is PackedScene p) { Shot.Doing = "opening " + scene; GetTree().ChangeSceneToPacked(p); } else GD.PushError($"Cannot open {scene}");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Busy = false; Shot.Doing = "playing " + scene;
        if (fadeIn >= 0) _ = Hud.I.Fade(0, fadeIn);
    }

    public void StartNew() { Game.I.NewGame(); Goto("res://scenes/prologue.tscn", 1.2f, 0f); }
    public void Continue() { if (Game.I.Load()) Goto(Game.I.Stage == Stage.Prologue ? "res://scenes/prologue.tscn" : "res://scenes/ark.tscn"); else StartNew(); }
    public void AfterPrologue() { Game.I.SetStage(Stage.Waking); Goto("res://scenes/ark.tscn", 0f, -1f); }
}

using Godot;

namespace Ascension;

/// <summary>What is still heard after he has left the ship for the title: --scene scenes/ark.tscn --stage Launch --play 1 --speed 1 --caps 0 --leave 48. Names every sound that goes on before, and four seconds after.</summary>
public partial class LeaveTest : Node
{
    static string Going() => string.Join(", ", Sfx.I.GetChildren().OfType<AudioStreamPlayer>().Where(p => p.Playing && p.VolumeDb > -59).Select(p => $"{p.Stream?.ResourcePath.GetFile()} {p.Bus} {p.VolumeDb:0}"));
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, Shot.F(Shot.I.Arg("leave"))); Shot.I.Log($"[leave] in the ship, stage {Game.I.Stage}: {Going()}"); Director.I.Goto("res://scenes/title.tscn"); await Drive.Wait(this, 1); await Drive.Until(this, () => !Director.I.Busy, 60, "the title"); await Drive.Wait(this, 4); string after = Going(); Shot.I.Log($"[leave] at the title: {after}"); if (after.Split(", ").Any(s => s != "" && !s.StartsWith("mus_"))) Shot.I.Log("PROBLEM: something of the ship goes on"); Shot.I.SaveLog("res://captures/views.png"); GetTree().Quit();
    }
}

using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Sits down, stands up with the same key, and calls the chair back from the glass, at real speed, for the pictures to be looked at:
///   -- --scene scenes/ark.tscn --stage Cruise --chair 1 --shot res://captures/ch.jpg --every 0.7 --count 90
/// </summary>
public partial class ChairTest : Node
{
    static Noah N => Noah.I; static Helm H => GlassBridge.I!.Helm;
    async Task Wait(double s) { double t = 0; while (t < s) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); t += GetProcessDeltaTime(); } }
    async Task Until(Func<bool> f, string what) { double t = 0; while (!f()) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); t += GetProcessDeltaTime(); if (t > 40) { Shot.I.Log($"PROBLEM: waited for {what}"); return; } } Shot.I.Log($"{what} after {t:0.0}s"); }
    async Task Tap(string action) { Input.ActionPress(action); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Input.ActionRelease(action); }
    async Task Use()
    {
        var u = GlassBridge.I!.Seat!; double t = 0; while (N.Aimed != u && t < 6) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); t += GetProcessDeltaTime(); var v = u.GlobalPosition + new Vector3(0, 1.2f, 0) - N.Eye.GlobalPosition; N.Look = new Vector2(Mathf.Atan2(-v.X, -v.Z), Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length())); }
        Shot.I.Log($"offer: {u.Label}"); await Tap("use");
    }
    public override async void _Ready()
    {
        try
        {
            await Until(() => N.HasControl && Ark.I!.Here == "glass_bridge", "on the bridge"); await Wait(1.5); N.Place(new Vector3(0.2f, 0.02f, -9.4f), 0); await Wait(0.6); await Use(); await Until(() => H.Settled, "at the glass"); await Wait(2);
            Shot.I.Log("E to stand"); await Tap("leave"); await Until(() => !H.Seated && N.HasControl, "standing"); await Wait(1.5); Shot.I.Log($"the chair is {H.Where}, he stands at {N.GlobalPosition:0.00}");
            H.Leave(); await Wait(1.2); await Use(); await Wait(0.4); await Until(() => H.Settled, "called and at the glass"); await Wait(1); await Tap("leave"); await Until(() => !H.Seated && N.HasControl, "standing again"); await Wait(1);
        }
        catch (ObjectDisposedException) { return; }
        Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
}

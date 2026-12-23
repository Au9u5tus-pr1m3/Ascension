using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Goes to everything in the ship that offers a prompt, presses E, takes a picture, presses E again and checks that he can walk on:
///   -- --scene scenes/ark.tscn --stage Free --uses all        (or a list of places: --uses cabin,seed_vault)
/// Pictures: captures/use_PLACE_NAME.jpg. The log names everything that keeps hold of him, does nothing, or cannot be reached.
/// </summary>
public partial class UseTest : Node
{
    static Noah N => Noah.I;
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { double t = 0; while (t < s) { await Frame(); t += GetProcessDeltaTime(); } }
    async Task<bool> Until(Func<bool> f, double most) { double t = 0; while (!f()) { await Frame(); t += GetProcessDeltaTime(); if (t > most) return false; } return true; }
    async Task Tap(string action) { Input.ActionPress(action); await Frame(); await Frame(); Input.ActionRelease(action); }
    public override async void _Ready()
    {
        try
        {
            await Until(() => N.HasControl && Ark.I!.Here != "", 60); await Wait(2); var ark = Ark.I!; var want = Shot.I.Arg("uses"); int good = 0, bad = 0;
            foreach (var place in ark.Places.Keys.Where(k => want is "all" or "1" || want.Split(',').Contains(k)).ToList())
            {
                var m = ark.Places[place]; foreach (var u in UsePoint.All.Where(x => m.IsAncestorOf(x)).ToList())
                {
                    if (!IsInstanceValid(u)) continue; string name = $"{place}_{u.Name.ToString().Replace("use_", "")}"; var at = u.GlobalPosition; if (place == "glass_bridge") continue;
                    float yaw = Mathf.RadToDeg(u.GlobalBasis.GetEuler().Y); if (!await Until(() => N.HasControl, 12)) { Shot.I.Log($"PROBLEM {name}: he is still held by the one before"); bad++; } var stand = u.Hand == null ? at + u.GlobalBasis.Z * 0.7f : at; N.Place(stand with { Y = at.Y + 0.02f }, yaw); await Wait(1.6);
                    if (!u.Available) { Shot.I.Log($"{name}: \"{u.Label}\" is not offered now (enabled {u.Enabled}, drawn {u.IsVisibleInTree()}, asked {u.When?.Invoke() ?? true}, he stands at {N.GlobalPosition:0.00} in {ark.Here})"); continue; }
                    double t = 0; while (N.Aimed != u && t < 3) { var to = u.Hand?.Origin ?? at + new Vector3(0, 1.2f, 0); var v = to - N.Eye.GlobalPosition; N.Look = new Vector2(Mathf.Atan2(-v.X, -v.Z), Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length())); await Frame(); t += GetProcessDeltaTime(); }
                    if (N.Aimed != u) { Shot.I.Log($"PROBLEM {name}: no prompt from {N.GlobalPosition:0.00}, he sees {N.Aimed?.Name}"); bad++; continue; }
                    string label = u.Label; var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? default; await Tap("use"); await Wait(2.6); bool held = !N.HasControl; float moved = (GetViewport().GetCamera3D()?.GlobalPosition ?? default).DistanceTo(eye);
                    if (DisplayServer.GetName() != "headless") { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/use_{name}.jpg"); }
                    int taps = 0; while (!N.HasControl && taps < 4) { await Tap("leave"); taps++; await Until(() => N.HasControl, 5); }
                    if (!N.HasControl) { Shot.I.Log($"PROBLEM {name}: \"{label}\" does not let him go"); bad++; } else { Shot.I.Log($"{name}: \"{label}\", {(held ? $"takes him ({moved:0.0} m), {taps} press to leave" : "works at once")}{(u.Label != label ? $", now \"{u.Label}\"" : "")}, he is in {ark.Here}"); good++; }
                    await Wait(0.6);
                }
            }
            Shot.I.Log($"USES DONE, {good} work, {bad} problems");
        }
        catch (ObjectDisposedException) { return; }
        Shot.I.SaveLog("res://captures/live.png"); Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
}

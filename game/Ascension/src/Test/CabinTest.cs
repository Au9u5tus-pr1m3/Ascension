using Godot;

namespace Ascension;

/// <summary>
/// Walks Noah into his room and out again on the real ship, and writes down what the sky does.
///   -- --scene scenes/test_cabin.tscn --stage Cruise --views cabin        pictures and captures/views.log
/// The sky may only be turned while he is in the room or its door stands open; anywhere else it must be in its place.
/// </summary>
public partial class CabinTest : Node3D
{
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { var t = Time.GetTicksMsec(); while ((Time.GetTicksMsec() - t) / 1000.0 < s) await Frame(); }
    // SpaceView clears RoomTurn once it has used it, so the Sun is asked instead: it shines from StarDirection unless the sky was turned
    static string Sky => (SpaceView.I!.Sun.GlobalBasis.Z).Dot(SpaceView.I.StarDirection) > 0.9999f ? "in its place" : "TURNED";
    void Note(string s) { int b = AudioServer.GetBusIndex("Ship"); Shot.I.Log($"{s}: here {Ark.I!.Here}, sky {Sky}, ship bus {(b < 0 ? 0 : AudioServer.GetBusVolumeDb(b)):0.0} dB, door {Ark.I.Gate("cabin_passage", "cabin")?.Open ?? -1:0.00}"); }

    public override void _Ready() { foreach (var a in InputMap.GetActions()) InputMap.ActionEraseEvents(a); AddChild(Keep.Load<PackedScene>("res://scenes/ark.tscn").Instantiate()); _ = Go(); }
    async Task Go()
    {
        try
        {
            while (Ark.I is not { Here: not "" }) await Frame(); await Wait(5); var n = Noah.I; Hud.I.Visible = false; Say.I.Clear(); n.CanUse = false; n.CanMove = true;
            Note("1 on the bridge"); await Shot_("ct_bridge"); if (Shot.I.Arg("cabin_only") != "") { End(); return; }
            var home = Ark.I.Places["cabin_passage"].GlobalPosition; n.Place(home + new Vector3(-0.35f, 0.05f, 4.0f), 180); await Wait(1.5); Note("2 in the passage, four steps from his door"); await Shot_("ct_passage");
            n.Place(home + new Vector3(-0.35f, 0.05f, 7.0f), 90); await Frame(); Note("3 before the door"); for (int i = 0; i < 6; i++) { await Wait(0.14); Note($"4 door opening {i}"); await Shot_($"ct_open_{i}"); }
            n.Drive = new Vector2(0, -1); await Wait(1.3); await Shot_("ct_step"); Note("5 stepping in"); await Wait(1.2); n.Drive = Vector2.Zero; await Wait(2.0); Note("6 inside, door behind him"); await Shot_("ct_inside");
            n.Place(home + new Vector3(-2.6f, 0.05f, 7.0f), -90); await Wait(0.8); n.Drive = new Vector2(0, -1); await Wait(1.6); n.Drive = Vector2.Zero; Note("7 back out"); await Wait(2.2); Note("8 door shut behind him"); await Shot_("ct_out");
            n.Place(new Vector3(0.9f, 0.05f, -9.6f), 0); await Wait(1.2); Note("9 on the bridge again"); await Shot_("ct_bridge2");
        }
        catch (Exception e) { Shot.I.Log($"PROBLEM: {e}"); }
        End();
    }
    void End() { Shot.I.Log("CABIN DONE"); Shot.I.SaveLog("res://captures/views.png"); GetTree().Quit(); }
    async Task Shot_(string f) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{f}.jpg"); }
}

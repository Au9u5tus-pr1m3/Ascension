using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene: the whole ship, photographed from a list. -- --scene scenes/test_bow.tscn --stage Plot --views res://views.txt
/// Lines: "cam x,y,z,pitch,yaw,roll,fov name", "walk x,z,pitch,yaw name" (Noah stands there), "sit pitch,yaw name" (in the chair at the glass), "wait seconds", "out 1" (the outside view), "shut J1 w" (close one side of a junction).
/// </summary>
public partial class BowTour : Node3D
{
    public override void _Ready() { AddChild(Keep.Load<PackedScene>("res://scenes/ark.tscn").Instantiate()); _ = Go(); }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    async Task Go()
    {
        await Wait(Shot.F(Shot.I.Arg("shot-time", "4"))); if (Shot.I.Arg("hud") == "") Hud.I.Visible = false;
        if (SpaceView.I is { } sky0 && !sky0.RoomTurn.IsEqualApprox(Basis.Identity)) { Shot.I.Log("PROBLEM: the sky is still turned for his room"); sky0.RoomTurn = Basis.Identity; }
        var cam = new Camera3D { Near = 0.03f, Far = 120000 }; AddChild(cam); cam.AddChild(new BodyLamp()); bool first = true;
        foreach (var line in Godot.FileAccess.GetFileAsString(Shot.I.Arg("views")).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 2 || p[0].StartsWith('#')) continue; if (p[0] == "shut") { if (Ark.I?.Places.TryGetValue(p[1], out var jn) == true && jn is Junction j) j.Shut(p[2], true); continue; }
            var v = p[1].Split(',').Select(x => (float)Shot.F(x)).ToArray();
            if (p[0] == "wait") { await Wait(v[0]); continue; } if (p[0] == "glow") { SpaceView.HomeGlow = v[0]; continue; } if (p[0] == "gate") { SpaceView.I!.Approach = v[0]; continue; }
            if (p[0] == "out") { Outside.I?.Toggle(v[0] > 0); await Wait(2.6); continue; }
            if (p[0] == "walk") { var n = Noah.I; n.Eye.MakeCurrent(); n.CanMove = false; n.Place(new Vector3(v[0], 0.02f, v[1]), v[3], v[2]); }
            else if (p[0] == "sit") { Noah.I.Eye.MakeCurrent(); GlassBridge.I?.Helm.SitNow(); GlassBridge.I?.Helm.LookTo(GlassBridge.I.GlobalTransform * new Vector3(0, 1.33f, -23.6f) + Basis.FromEuler(new Vector3(Mathf.DegToRad(v[0]), Mathf.DegToRad(v[1]), 0)) * Vector3.Forward * 50, 0.8f); await Wait(1.2); }
            else { cam.Position = new Vector3(v[0], v[1], v[2]); cam.RotationDegrees = new Vector3(v[3], v[4], v[5]); cam.Fov = v.Length > 6 ? v[6] : 62; cam.ResetPhysicsInterpolation(); cam.MakeCurrent(); var at = new Vector3(v[0], 0.02f, v[2]); if (Noah.I.GlobalPosition.DistanceTo(at) > 3) Noah.I.Place(at, v[4], 0); }
            await Wait(first ? 1.6 : 0.9); first = false; int f = 0; ulong t0 = Time.GetTicksUsec(); while (f < 30) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); f++; }
            Shot.I.Log($"{p[2]}: {(Time.GetTicksUsec() - t0) / 30000.0:0.00} ms a frame"); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[2]}.jpg");
        }
        Shot.I.SaveLog("res://captures/views.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
}

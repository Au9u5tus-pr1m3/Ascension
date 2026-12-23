using Godot;

namespace Ascension;

/// <summary>
/// Review scene: one stretch of the ship on its own.
///   -- --module gyroscope --cam 0,1.66,1,0,180,0
/// or many pictures in one run: -- --views res://views.txt, each line "module x,y,z,rx,ry,rz,fov name".
/// </summary>
public partial class ViewModule : Node3D
{
    Camera3D? _cam;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() });
        if (Shot.I.Args.ContainsKey("bright")) AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0), LightEnergy = 0.8f });
        if (Shot.I.Arg("space") is { Length: > 0 }) { var sp = new SpaceView(); AddChild(sp); sp.SetMode(SpaceView.Mode.Neptune); }
        if (Shot.I.Arg("views") is { Length: > 0 } f) { _ = Tour(f); return; }
        AddChild(ArkModule.Create(Shot.I.Arg("module", "gyroscope")));
    }

    async Task Tour(string file)
    {
        _cam = new Camera3D { Near = 0.03f, Far = 5000 }; AddChild(_cam); _cam.MakeCurrent(); _cam.AddChild(new BodyLamp());
        string have = ""; ArkModule? m = null;
        foreach (var line in Godot.FileAccess.GetFileAsString(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 3 || p[0].StartsWith('#')) continue;
            var v = p[1].Split(',').Select(x => (float)Shot.F(x)).ToArray();
            if (p[0] != have) { m?.QueueFree(); m = ArkModule.Create(p[0]); AddChild(m); have = p[0]; await Wait(1.0); }
            _cam.Position = new Vector3(v[0], v[1], v[2]); _cam.RotationDegrees = new Vector3(v[3], v[4], v[5]); _cam.Fov = v.Length > 6 ? v[6] : 62; _cam.ResetPhysicsInterpolation();
            await Wait(0.7); int frames = 0; ulong t0 = Time.GetTicksUsec();
            while (frames < 60) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); frames++; }
            Shot.I.Log($"{p[2]}: {(Time.GetTicksUsec() - t0) / 60000.0:0.00} ms a frame at {GetViewport().GetVisibleRect().Size}");
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Shot.I.Grab($"res://captures/{p[2]}.jpg");
        }
        Shot.I.SaveLog("res://captures/views.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
}

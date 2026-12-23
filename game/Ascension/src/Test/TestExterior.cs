using Godot;

namespace Ascension;

/// <summary>Review scene for the ship from outside. -- --gpu --scene scenes/test_exterior.tscn --tour 1 [--set all|craft|in] [--space neptune]</summary>
public partial class TestExterior : Node3D
{
    Exterior _x = null!; Camera3D _cam = null!; SpaceView? _v;
    static readonly (string Name, Vector3 At, Vector3 To, float Fov, bool Out, float Thrust, float Brake)[] Views =
    {
        ("bow", new(-150, 62, -178), new(4, -6, 60), 38, true, 0.9f, 0),
        ("stern", new(128, 74, 372), new(6, -4, 130), 38, true, 1, 0),
        ("station", new(0, 78, 408), new(0, -2, 120), 38, true, 1, 0),
        ("prow", new(-34, 13, -92), new(4, 0, -24), 42, true, 0.6f, 0),
        ("brake", new(-86, 24, -150), new(0, -2, -20), 42, true, 0, 1),
        ("trench", new(-9, 24, -2), new(4, -4, 70), 58, true, 0.5f, 0),
        ("flank", new(120, -14, 60), new(38, -4, 92), 48, true, 0.7f, 0),
        ("in_bridge", new(0, 1.66f, -22), new(-9, 0.6f, -44), 66, false, 0, 0),
        ("in_bridge2", new(2, 1.66f, -14), new(20, 1.5f, -34), 66, false, 0, 0.8f),
        ("in_cross", new(9, 1.66f, 1.2f), new(15, 0.6f, 24), 70, false, 0, 0),
        ("in_cross2", new(14, 1.66f, 95), new(10, -1, 74), 70, false, 0, 0),
    };

    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); _cam = new Camera3D { Near = 0.05f, Far = 120000 }; AddChild(_cam); _cam.MakeCurrent();
        _v = new SpaceView(); AddChild(_v); _v.SetMode(Shot.I.Arg("space", "neptune") == "cruise" ? SpaceView.Mode.Cruise : SpaceView.Mode.Neptune);
        _x = new Exterior(); AddChild(_x); if (Shot.I.Args.ContainsKey("ship")) { AddChild(ArkModule.Create("glass_bridge")); var g = GetChild(GetChildCount() - 1) as Node3D; if (g != null) g.Position = new Vector3(0, 0, -8); }
        if (Shot.I.Args.ContainsKey("tour")) _ = Tour(); else Aim(Views[0]);
    }
    void Aim((string Name, Vector3 At, Vector3 To, float Fov, bool Out, float Thrust, float Brake) v) { _cam.LookAtFromPosition(v.At, v.To, Vector3.Up); _cam.Fov = v.Fov; _cam.ResetPhysicsInterpolation(); _x.ShowFor(v.Out); _x.Thrust = v.Thrust; _x.Brake = v.Brake; _x.Snap(); if (_v != null) { _v.Thrust = v.Thrust * 0.3f; _v.Brake = v.Brake * 0.3f; } }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    async Task Tour()
    {
        await Wait(1.2); var want = Shot.I.Arg("views", "").Split(',', StringSplitOptions.RemoveEmptyEntries); var only = Shot.I.Arg("pick", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (var v in Views) { if (only.Length > 0 && !only.Contains(v.Name)) continue; Aim(v); await Wait(0.8); ulong t0 = Time.GetTicksUsec(); for (int i = 0; i < 40; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Shot.I.Log($"{v.Name}: {(Time.GetTicksUsec() - t0) / 40000.0:0.00} ms a frame"); Shot.I.Grab($"res://captures/ext_{v.Name}.jpg"); }
        Shot.I.SaveLog("res://captures/ext.png"); GetTree().Quit();
    }
}

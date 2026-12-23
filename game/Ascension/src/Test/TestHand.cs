using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the hand. -- --gpu --scene scenes/test_hand.tscn --tour 1 saves every pose to captures/hand_*.jpg.
/// Without --tour it steps through the poses on screen.
/// </summary>
public partial class TestHand : Node3D
{
    HandRig _h = null!; Camera3D _cam = null!; float _t; int _i;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() });
        AddChild(ArkModule.Create(Shot.I.Arg("module", "gyroscope")));
        _cam = new Camera3D { Near = 0.03f, Far = 4000, Fov = 60 }; AddChild(_cam); _cam.MakeCurrent(); _cam.AddChild(new BodyLamp());
        _h = new HandRig(); _cam.AddChild(_h); View(0);
        if (Shot.I.Args.ContainsKey("tour")) _ = Tour();
    }

    void Aim(Vector3 at, Vector3 deg, float fov = 60) { _cam.Position = at; _cam.RotationDegrees = deg; _cam.Fov = fov; _cam.ResetPhysicsInterpolation(); }
    void Put(Vector3 at, Vector3 deg) => _h.Transform = new Transform3D(Basis.FromEuler(deg * Mathf.Pi / 180f), at);

    /// <summary>0: as in the concept pictures. 1: close, from above. 2: thumb side. 3: palm.</summary>
    void View(int v)
    {
        Aim(new Vector3(-0.35f, 1.66f, 1.6f), new Vector3(-9, 186, 0), 60);
        switch (v)
        {
            case 0: Put(new(0.235f, -0.185f, -0.44f), new(14, 34, -10)); break;
            case 1: Put(new(0.03f, -0.115f, -0.215f), new(38, 12, 0)); break;
            case 2: Put(new(0.06f, -0.02f, -0.30f), new(4, 78, 0)); break;
            case 3: Put(new(0.0f, -0.09f, -0.26f), new(82, 0, 180)); break;
        }
    }

    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    async Task Tour()
    {
        await Wait(1.2);
        var list = Shot.I.Arg("poses", "") is { Length: > 0 } a ? a.Split(',') : HandRig.PoseNames.ToArray();
        foreach (var v in Shot.I.Arg("angles", "0,1,2").Split(',').Select(int.Parse))
        {
            View(v);
            foreach (var p in v == 0 ? list : list.Where(x => x is "rest" or "point" or "grip" or "pinch" or "flat")) { _h.Pose(p, 0.2f); await Wait(0.55); Shot.I.Grab($"res://captures/hand_{v}_{p}.jpg"); }
        }
        Shot.I.SaveLog("res://captures/hand.png"); GetTree().Quit();
    }

    public override void _Process(double delta)
    {
        if (Shot.I.Args.ContainsKey("tour")) return;
        _t += (float)delta; if (_t < 1.5f) return; _t = 0; var n = HandRig.PoseNames.ToArray(); _h.Pose(n[_i++ % n.Length], 0.3f);
    }
}

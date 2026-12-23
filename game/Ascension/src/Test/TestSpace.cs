using System.Globalization;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for everything outside the hull. -- --space neptune|depart|cruise|gate|cross|living|ice|ember|giant|trip [--v 0..1] [--scan heat] [--amount 1]
/// Other options: --yaw, --pitch, --fov, --hull 1 (a few dark frames to judge scale), --craft lat,lon, --back 1 (homeward).
/// </summary>
public partial class TestSpace : Node3D
{
    SpaceView _v = null!; Camera3D _cam = null!; float _t;
    static float Num(string k, float d) => Shot.I.Args.TryGetValue(k, out var s) ? float.Parse(s, CultureInfo.InvariantCulture) : d;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() });
        _cam = new Camera3D { Position = new Vector3(0, 1.45f, -26), Fov = Num("fov", 62), Near = 0.05f, Far = 120000 }; AddChild(_cam);
        _cam.RotationDegrees = new Vector3(Num("pitch", 0), Num("yaw", 0), 0); _cam.MakeCurrent();
        if (Shot.I.Args.ContainsKey("hull")) Frames();
        _v = new SpaceView(); AddChild(_v); float v = Num("v", 0);
        if (Shot.I.Args.ContainsKey("back")) _v.FarSide = true;
        switch (Shot.I.Arg("space", "neptune"))
        {
            case "neptune": _v.SetMode(SpaceView.Mode.Neptune); break;
            case "depart": _v.Departure = v; _v.Thrust = 0.8f; _v.SetMode(SpaceView.Mode.Neptune); break;
            case "cruise": _v.Thrust = v; _v.SetMode(SpaceView.Mode.Cruise); break;
            case "gate": _v.Approach = v; _v.Brake = 0.3f; _v.SetMode(SpaceView.Mode.Gate); break;
            case "cross": _v.Approach = 1; _v.Cross = v; _v.SetMode(SpaceView.Mode.Crossing); break;
            case "living": Far(0); break; case "ice": Far(1); break; case "ember": Far(2); break; case "giant": Far(3); break;
            case "trip": Far((int)Num("from", 0)); _ = _v.GoToWorld((int)Num("to", 1), 1000); _v._Process(v * 1000); break;
        }
        if (Shot.I.Args.ContainsKey("craft")) { var p = Shot.I.Arg("craft").Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); _v.FlyCraft(p[0], p[1], Num("up", 0) < 0.5f, Num("craft-time", 3)); }
    }

    void Far(int i) { _v.SetMode(SpaceView.Mode.FarSystem); _ = _v.GoToWorld(i, 0); }

    public override void _Process(double delta)
    {
        _t += (float)delta; if (Shot.I.Args.ContainsKey("scan")) _v.ShowScan(Shot.I.Arg("scan"), Num("amount", 1));
    }

    /// <summary>A stand-in for the glass bow, to judge scale and contrast.</summary>
    void Frames()
    {
        var m = Mats.Get("steel");
        void Bar(Vector3 a, Vector3 b) { var c = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.045f, BottomRadius = 0.045f, Height = a.DistanceTo(b), RadialSegments = 12 }, MaterialOverride = m }; AddChild(c); c.Position = (a + b) / 2; var y = (b - a).Normalized(); var x = y.Cross(Mathf.Abs(y.Z) > 0.9f ? Vector3.Up : Vector3.Back).Normalized(); c.Basis = new Basis(x, y, x.Cross(y)); }
        Vector3 A = new(-3.2f, 4.6f, -36), B = new(3.2f, 4.6f, -36), C = new(5.2f, 2.6f, -34.5f), D = new(5.2f, 0, -34.5f), E = new(-5.2f, 0, -34.5f), F = new(-5.2f, 2.6f, -34.5f);
        foreach (var (a, b) in new[] { (A, B), (B, C), (C, D), (D, E), (E, F), (F, A) }) Bar(a, b);
        foreach (var (p, q) in new[] { (A, new Vector3(-5, 6, -22)), (B, new Vector3(5, 6, -22)), (C, new Vector3(7.5f, 3.4f, -22)), (F, new Vector3(-7.5f, 3.4f, -22)), (D, new Vector3(7.5f, 0, -22)), (E, new Vector3(-7.5f, 0, -22)) }) Bar(p, q);
    }
}

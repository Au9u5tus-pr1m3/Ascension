using System.Globalization;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for everything outside the hull. -- --space neptune|depart|cruise|gate|cross|living|ice|ember|giant|trip [--v 0..1] [--scan heat] [--amount 1]
/// Other options: --yaw, --pitch, --fov, --at x,y,z, --hull 1 (a few dark frames to judge scale), --craft lat,lon, --craft-time s, --back 1 (homeward), --wait s, --mark lat,lon;lat,lon (rings laid on the ground), --bare 1 (no space at all: what is left is the cost of everything else).
/// Many pictures in one go: --tour res://tour.txt, one per line: name space=gate v=0.5 pitch=-10. Saved to res://captures/name.jpg, with the graphics card's own timing.
/// </summary>
public partial class TestSpace : Node3D
{
    SpaceView _v = null!; Camera3D _cam = null!; Node3D? _frames; Dictionary<string, string> _a = new(); readonly List<string> _tour = new(); int _at = -1; float _t, _gpu, _peak; int _n; string _name = "";
    readonly List<Node3D> _marks = new();
    float Num(string k, float d) => _a.TryGetValue(k, out var s) ? float.Parse(s, CultureInfo.InvariantCulture) : d;
    string Str(string k, string d) => _a.TryGetValue(k, out var s) ? s : d;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); Hud.I.ShowDot = false;
        _cam = new Camera3D { Near = 0.05f, Far = 120000 }; AddChild(_cam); _cam.MakeCurrent();
        _v = new SpaceView(); AddChild(_v); _a = Shot.I.Args;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        if (_a.TryGetValue("tour", out var f))
        {
            foreach (var l in Godot.FileAccess.GetFileAsString(f).Split('\n')) if (l.Trim() != "" && l[0] != '#') _tour.Add(l.Trim());
            Hud.I.FadeNow(0); return;
        }
        Set();
    }

    void Set()
    {
        _cam.Fov = Num("fov", 62); _cam.RotationDegrees = new Vector3(Num("pitch", 0), Num("yaw", 0), 0);
        var at = Str("at", "0,1.45,-26").Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); _cam.Position = new Vector3(at[0], at[1], at[2]);
        if (_a.ContainsKey("hull") && _frames == null) Frames(); if (_frames != null) _frames.Visible = _a.ContainsKey("hull");
        _v.Visible = !_a.ContainsKey("bare"); _v.Thrust = Num("thrust", 0); _v.Brake = Num("brake", 0); _v.Departure = 0; _v.Approach = 0; _v.Cross = 0; _v.Homeward = false; _v.GateGlint = Num("glint", 0); _v.FarSide = _a.ContainsKey("back"); _v.ShowScan("", 0); float v = Num("v", 0);
        switch (Str("space", "neptune"))
        {
            case "neptune": _v.SetMode(SpaceView.Mode.Neptune); break;
            case "depart": _v.Departure = v; _v.Homeward = _v.FarSide; _v.SetMode(SpaceView.Mode.Neptune); break;
            case "cruise": _v.Homeward = _v.FarSide; _v.SetMode(SpaceView.Mode.Cruise); break;
            case "gate": _v.Approach = v; _v.SetMode(SpaceView.Mode.Gate); break;
            case "cross": _v.Approach = 1; _v.Cross = v; _v.SetMode(SpaceView.Mode.Crossing); break;
            case "living": Far(0); break; case "ice": Far(1); break; case "ember": Far(2); break; case "giant": Far(3); break;
            case "trip": Far((int)Num("from", 0)); _ = _v.GoToWorld((int)Num("to", 1), 1000); _v._Process(v * 1000); break;
        }
        if (_a.TryGetValue("craft", out var c)) { var p = c.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); _v.FlyCraft(p[0], p[1], Num("up", 0) < 0.5f, Num("craft-time", 3)); }
        foreach (var x in _marks) x.QueueFree(); _marks.Clear();
        if (_a.TryGetValue("mark", out var mk)) foreach (var part in mk.Split(';'))
        {
            var q = part.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); if (_v.SurfacePoint(q[0], q[1]) is not { } at0) continue;
            float size = _v.GlobeRadius * 0.012f; var ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = size * 0.9f, OuterRadius = size, Rings = 48 }, MaterialOverride = Mats.Get("glow_amber") }; AddChild(ring); _marks.Add(ring);
            ring.Position = at0; var up = _v.SurfaceNormal(q[0], q[1]); var side = up.Cross(Mathf.Abs(up.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(); ring.Basis = new Basis(side, up, side.Cross(up));
        }
        if (_a.ContainsKey("scan")) _v.ShowScan(Str("scan", "heat"), Num("amount", 1));
    }

    void Far(int i) { _v.SetMode(SpaceView.Mode.FarSystem); _ = _v.GoToWorld(i, 0); }

    public override void _Process(double delta)
    {
        if (_tour.Count == 0) return;
        _t += (float)delta; _n++;
        if (_at < 0) { if (_n > 20) Next(); return; }
        if (_n > 8) { float g = (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); _gpu += g; _peak = Mathf.Max(_peak, g); }
        if (_t < Num("wait", 0.45f) || _n < 24) return;
        Shot.I.Grab($"res://captures/{_name}.jpg"); var b = _v.Below; var gd = _v.GateDirection; Shot.I.Log($"{_name}: below {b.Lat:0},{b.Lon:0} gate {Mathf.RadToDeg(Mathf.Atan2(gd.X, -gd.Z)):0},{Mathf.RadToDeg(Mathf.Asin(gd.Y)):0} gpu {_gpu / Mathf.Max(_n - 8, 1):0.00} ms, peak {_peak:0.00}, {_n} frames"); Next();
    }

    void Next()
    {
        _at++; if (_at >= _tour.Count) { Shot.I.SaveLog("res://captures/tour.log"); GetTree().Quit(); SetProcess(false); return; }
        var w = _tour[_at].Split(' ', StringSplitOptions.RemoveEmptyEntries); _name = w[0]; _a = w.Skip(1).Select(x => x.Split('=')).ToDictionary(x => x[0], x => x.Length > 1 ? x[1] : "1");
        _t = 0; _n = 0; _gpu = 0; _peak = 0; Set();
    }

    /// <summary>A stand-in for the glass bow, to judge scale and contrast.</summary>
    void Frames()
    {
        _frames = new Node3D(); AddChild(_frames); var m = Mats.Get("steel");
        void Bar(Vector3 a, Vector3 b) { var c = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.045f, BottomRadius = 0.045f, Height = a.DistanceTo(b), RadialSegments = 12 }, MaterialOverride = m }; _frames.AddChild(c); c.Position = (a + b) / 2; var y = (b - a).Normalized(); var x = y.Cross(Mathf.Abs(y.Z) > 0.9f ? Vector3.Up : Vector3.Back).Normalized(); c.Basis = new Basis(x, y, x.Cross(y)); }
        Vector3 A = new(-3.2f, 4.6f, -36), B = new(3.2f, 4.6f, -36), C = new(5.2f, 2.6f, -34.5f), D = new(5.2f, 0, -34.5f), E = new(-5.2f, 0, -34.5f), F = new(-5.2f, 2.6f, -34.5f);
        foreach (var (a, b) in new[] { (A, B), (B, C), (C, D), (D, E), (E, F), (F, A) }) Bar(a, b);
        foreach (var (p, q) in new[] { (A, new Vector3(-5, 6, -22)), (B, new Vector3(5, 6, -22)), (C, new Vector3(7.5f, 3.4f, -22)), (F, new Vector3(-7.5f, 3.4f, -22)), (D, new Vector3(7.5f, 0, -22)), (E, new Vector3(-7.5f, 0, -22)) }) Bar(p, q);
    }
}

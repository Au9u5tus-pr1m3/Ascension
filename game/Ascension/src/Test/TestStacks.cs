using Godot;

namespace Ascension;

/// <summary>
/// The hollows with a few stops round them, without the rest of the ship:  --scene scenes/test_stacks.tscn --views res://views.txt --stops core_p2,stacks_p,bridge_p1
/// Each line of the views file is "x,y,z,pitch,yaw,roll,fov name [step]" in ship space. For every view it also measures what the hollows cost, by taking them away. "--leak 1" makes open space magenta, looks all round from every path and counts it.
/// </summary>
public partial class TestStacks : Node3D
{
    Camera3D _cam = null!; Stacks _st = null!; readonly List<ArkModule> _stops = new();
    public override void _Ready()
    {
        var env = Gfx.Interior(); AddChild(new WorldEnvironment { Environment = env }); if (Shot.I.Arg("leak") != "") env.BackgroundColor = new Color(1, 0, 1); else { var sp = new SpaceView(); AddChild(sp); sp.SetMode(SpaceView.Mode.Neptune); sp.SunShut = Shot.I.Arg("sun") == ""; if (sp.SunShut) sp.Sun.Visible = false; }
        _cam = new Camera3D { Near = 0.03f, Far = 5000 }; AddChild(_cam); _cam.MakeCurrent(); _cam.AddChild(new BodyLamp()); var stops = Shot.I.Arg("stops", "core_p2,stacks_p,bridge_p1").Split(',');
        foreach (var k in stops) { if (Ark.Map.FirstOrDefault(x => x.Key == k) is not { } s) { GD.Print($"[test] no stop {k}"); continue; } var m = ArkModule.Create(s.Id); m.Name = s.Key; m.Position = s.At; m.RotationDegrees = new Vector3(0, s.Yaw, 0); AddChild(m); _stops.Add(m); }
        if (Shot.I.Arg("ext") != "") AddChild(new Exterior { Name = "Exterior" });
        _st = new Stacks { Name = "Stacks" }; AddChild(_st); _st.See(stops.ToHashSet()); _ = Shot.I.Arg("leak") != "" ? Leaks() : Tour(Shot.I.Arg("views", "res://views.txt"));
    }
    async Task Tour(string file)
    {
        var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true); await Wait(1.5);
        foreach (var line in Godot.FileAccess.GetFileAsString(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 2 || p[0].StartsWith('#')) continue; var v = p[0].Split(',').Select(x => (float)Shot.F(x)).ToArray();
            _cam.Position = new Vector3(v[0], v[1], v[2]); _cam.RotationDegrees = new Vector3(v[3], v[4], v[5]); _cam.Fov = v.Length > 6 ? v[6] : 64; _cam.ResetPhysicsInterpolation(); if (p.Length > 2) foreach (var m in _stops) { bool on = p[2].Split('+').Contains(m.Name.ToString()); m.SetNear(on, true); if (on) m.Kindle(999); }
            await Wait(0.8); double g = await Cost(vp); ulong dc = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), tr = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[1]}.jpg"); _st.Visible = false; await Wait(0.25); double g0 = await Cost(vp); _st.Visible = true; await Wait(0.1);
            Shot.I.Log($"{p[1],-14} gpu {g:0.00} ms, hollows {g - g0:0.00} ms, draws {dc}, tris {tr / 1000}k");
        }
        Shot.I.SaveLog("res://captures/views.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
    /// <summary>Every three metres along the walks and crossings, look all round and count what is open space. A picture is kept of every place that has some.</summary>
    async Task Leaks()
    {
        await Wait(1.5); int all = 0, n = 0; foreach (var m in _stops)
        {
            if (m.Mark("path") is not { } p || !p.Props.TryGetValue("pts", out var v)) continue; var pts = v.EnumerateArray().Select(q => new Vector2((float)q[0].GetDouble(), (float)q[1].GetDouble())).ToArray(); var ys = p.Props.TryGetValue("ys", out var h) ? h.EnumerateArray().Select(q => (float)q.GetDouble()).ToArray() : new float[pts.Length]; float run = 9;
            for (int i = 0; i < pts.Length; i++)
            {
                if (i > 0) run += pts[i].DistanceTo(pts[i - 1]); if (run < 3 && i < pts.Length - 1) continue; run = 0; var at = m.GlobalTransform * new Vector3(pts[i].X, ys[i] + 1.74f, pts[i].Y);
                foreach (var (pitch, yaw) in new[] { (0f, 0f), (0, 90), (0, 180), (0, -90), (88, 0), (-88, 0) })
                {
                    _cam.Position = at; _cam.RotationDegrees = new Vector3(pitch, yaw, 0); _cam.Fov = 90; _cam.ResetPhysicsInterpolation(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    var img = GetViewport().GetTexture().GetImage(); int bad = 0; for (int y = 2; y < img.GetHeight(); y += 5) for (int x = 2; x < img.GetWidth(); x += 5) { var c = img.GetPixel(x, y); if (c.R > 0.45f && c.B > 0.45f && c.G < 0.32f * (c.R + c.B)) bad++; } n++;
                    if (bad > 0) { all++; Shot.I.Log($"open space: {m.Name} at {at:0.0} pitch {pitch} yaw {yaw}: {bad} of {img.GetWidth() * img.GetHeight() / 25}"); if (bad > 3) Shot.I.Grab($"res://captures/leak_{m.Name}_{i}_{pitch:0}_{yaw:0}.jpg"); }
                }
            }
        }
        Shot.I.Log($"{n} looks, {all} with open space"); Shot.I.SaveLog("res://captures/views.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
    async Task<double> Cost(Rid vp) { double g = 0; for (int i = 0; i < 40; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp); } return g / 40; }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
}

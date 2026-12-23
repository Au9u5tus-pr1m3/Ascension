using System.Globalization;
using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the landing sites. -- --type living --seed 7 --tour res://land.txt, one picture a line:
///   name x,z,up,yaw,pitch[,fov] [tide=0.5] [cover=0.6] ... x and z in metres from the lander, up above the ground (or "@12" for a fixed height). Yaw 180 looks out of the ramp.
/// </summary>
public partial class TestLand : Node3D
{
    readonly LandWorld _w = new() { Name = "World" }; Camera3D _cam = null!; readonly WorldEnvironment _env = new();
    public override void _Ready()
    {
        Hud.I.Clean = true; _cam = new Camera3D { Near = 0.05f, Far = 20000, Fov = 64, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(_cam); _cam.MakeCurrent(); AddChild(_env); AddChild(_w); RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); _ = Run();
    }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Run()
    {
        try
        {
            var kind = Shot.I.Arg("type", "living") switch { "ice" => WorldKind.Ice, "ember" => WorldKind.Ember, _ => WorldKind.Living }; await _w.Build(kind, ulong.Parse(Shot.I.Arg("seed", "7"))); _env.Environment = _w.Env; Hud.I.FadeNow(0);
            var file = Shot.I.Arg("tour", "res://land.txt"); if (!Godot.FileAccess.FileExists(file)) { Shot.I.Log("no tour"); return; }
            foreach (var line in Godot.FileAccess.GetFileAsString(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (line[0] == '#') continue; var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); var v = p[1].Split(','); float x = F(v[0]), z = F(v[1]), y = v[2][0] == '@' ? F(v[2][1..]) : Mathf.Max(_w.Land.Height(x, z), _w.Look.HasSea ? _w.SeaNow : -1e9f) + F(v[2]); _cam.Fov = v.Length > 5 ? F(v[5]) : 64; _cam.Position = new Vector3(x, y, z); _cam.RotationDegrees = new Vector3(F(v[4]), F(v[3]), 0);
                foreach (var o in p.Skip(2)) { var q = o.Split('='); float k = F(q[1]); switch (q[0]) { case "tide": _w.TideNow = k; break; case "cover": _w.Look.Cover = k; break; case "storm": _w.Look.Storm = k; break; case "wind": _w.Look.Wind = k; break; case "expo": _w.Env.TonemapExposure = k; break; case "clock": _w.Look.Clock = k; break; case "dbg": _w.Debug((int)k); break; } }
                await Frames(int.Parse(Shot.I.Arg("settle", "26"))); double g = 0, c = 0; int n = int.Parse(Shot.I.Arg("time", "24")); for (int i = 0; i < n; i++) { await Frames(1); g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); c += RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()) + RenderingServer.GetFrameSetupTimeCpu(); }
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[0]}.jpg"); Shot.I.Log($"{p[0]}: gpu {g / Math.Max(n, 1):0.0} ms, cpu {c / Math.Max(n, 1):0.0} ms");
            }
        }
        catch (Exception e) { Shot.I.Log("PROBLEM " + e); GD.PushError(e.ToString()); }
        Shot.I.Log("TOUR DONE"); Shot.I.SaveLog("res://captures/land.log"); GetTree().Quit();
    }
}

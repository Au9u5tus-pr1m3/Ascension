using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// "--perf 1" measures what a frame costs at every stop, looking both ways, and what each effect adds at the worst of them.
/// Results go to captures/perf.log.
/// </summary>
public partial class PerfTour : Node
{
    readonly System.Text.StringBuilder _b = new(); Godot.Environment _e = null!; Rid _vp;
    static readonly string[] Tries = { "all", "-lampsh", "-allsh", "-volfog", "-ssr", "-ssil", "-ssao", "-glow", "-crawl", "-body", "-spots", "q2", "q1", "atl4k", "x0.77", "x1.0" };
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 3); await Drive.Until(this, () => GetTree().CurrentScene is TitleScene && !Director.I.Busy, 60, "the title"); await Drive.Wait(this, 1); var from = ProjectSettings.GlobalizePath("user://snap_Cruise.json"); if (File.Exists(from)) File.Copy(from, ProjectSettings.GlobalizePath("user://save.json"), true); Director.I.Continue();
        await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 40, "the ship"); await Drive.Wait(this, 4); Say.I.Clear(); Hud.I.Clean = true; Noah.I.CanUse = false; _e = ArkScene.I!.GetChildren().OfType<WorldEnvironment>().First().Environment; _vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(_vp, true); DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        _b.AppendLine($"{RenderingServer.GetVideoAdapterName()} at {GetWindow().Size}, scale {GetViewport().Scaling3DScale:0.00}, screen {DisplayServer.ScreenGetSize()} {DisplayServer.ScreenGetRefreshRate():0} Hz"); var all = new List<(double ms, Vector3 at, float yaw, string name)>();
        if (Shot.I.Arg("perf") == "2") foreach (var (k, q, yaw) in new[] { ("seed_vault", 0.94f, 0f), ("heat_exchange", 0.94f, 0f), ("gyroscope", 0.06f, 180f), ("J2", 0f, -90f), ("fibre_arch", 0.5f, 180f), ("glass_bridge", 0f, 0f), ("crawler_bay", 0.06f, 180f), ("grove", 0.5f, 0f) }) { var sl = Ark.Map.First(x => x.Key == k); all.Add((100 - all.Count, k == "glass_bridge" ? sl.At + new Vector3(0.9f, 0.02f, -1.5f) : sl.Id == "node" ? sl.At + new Vector3(0, 0.02f, 0) : Along(Ark.I!.Places[k], sl, q), yaw, k)); }
        else foreach (var s in Ark.Map)
        {
            var m = Ark.I!.Places[s.Key]; var pts = new List<(Vector3, float)>(); if (s.Id == "glass_bridge") { pts.Add((s.At + new Vector3(0.9f, 0.02f, -1.5f), 0)); pts.Add((s.At + new Vector3(1.6f, 0.02f, -9f), 160)); } else if (s.Id == "crown" || s.Key == "cabin" || s.Key == "waking_pod") continue; else if (s.Id == "node") { pts.Add((s.At + new Vector3(0, 0.02f, 0), 0)); pts.Add((s.At + new Vector3(0, 0.02f, 0), 90)); pts.Add((s.At + new Vector3(0, 0.02f, 0), 180)); pts.Add((s.At + new Vector3(0, 0.02f, 0), -90)); } else foreach (float q in new[] { 0.06f, 0.5f, 0.94f }) { var p = Along(m, s, q); pts.Add((p, s.Yaw + 180)); if (q > 0.4f) pts.Add((p, s.Yaw)); }
            foreach (var (p, yaw) in pts) { Noah.I.Place(p, yaw, -3); await Drive.Wait(this, 0.9); var (g, c) = await Cost(26); all.Add((g, p, yaw, s.Key)); _b.AppendLine($"{s.Key,-16} yaw {yaw,5:0}  gpu {g,5:0.0} ms  cpu {c,5:0.0} ms  draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),5}  tris {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000,6}k"); }
            Save();
        }
        _b.AppendLine(); _b.AppendLine("worst places, and what each thing costs there"); _b.AppendLine($"{"",-22}" + string.Join(" ", Tries.Select(t => t.PadLeft(8))));
        foreach (var w in all.OrderByDescending(x => x.ms).DistinctBy(x => x.name).Take(Shot.I.Arg("perf") == "2" ? 8 : 5))
        {
            Noah.I.Place(w.at, w.yaw, -3); await Drive.Wait(this, 0.8); _b.Append($"{w.name,-16} {w.yaw,5:0}");
            foreach (var t in Tries) { var undo = Try(t); await Drive.Wait(this, 0.35); var (g, _) = await Cost(24); _b.Append($" {g,8:0.0}"); undo(); await Drive.Wait(this, 0.1); }
            _b.AppendLine(); Save();
        }
        Drive.Finish(this, "PERF DONE\n" + _b);
    }
    void Save() { var d = Shot.I.Arg("out") is { Length: > 0 } o ? o : ProjectSettings.GlobalizePath("res://captures"); try { File.WriteAllText(d + "/perf.log", _b.ToString()); } catch { } }
    static Vector3 Along(ArkModule m, Ark.Slot s, float q)
    {
        if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var pts)) { var l = pts.EnumerateArray().Select(a => new Vector3((float)a[0].GetDouble(), 0.02f, (float)a[1].GetDouble())).ToList(); float z = q * s.Length; for (int i = 1; i < l.Count; i++) if (l[i].Z >= z) return m.GlobalTransform * l[i - 1].Lerp(l[i], (z - l[i - 1].Z) / Mathf.Max(0.01f, l[i].Z - l[i - 1].Z)); return m.GlobalTransform * l[^1]; }
        return m.GlobalTransform * new Vector3(0, 0.02f, q * s.Length);
    }
    async Task<(double g, double c)> Cost(int n) { double g = 0, c = 0; for (int i = 0; i < n; i++) { await Drive.Frame(this); g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(_vp); c += RenderingServer.ViewportGetMeasuredRenderTimeCpu(_vp) + RenderingServer.GetFrameSetupTimeCpu(); } return (g / n, c / n); }
    Action Try(string t)
    {
        switch (t)
        {
            case "-volfog": { float d = _e.VolumetricFogLength; _e.VolumetricFogEnabled = false; ArkScene.I!.SetProcess(false); return () => { ArkScene.I!.SetProcess(true); _e.VolumetricFogEnabled = true; }; }
            case "-ssr": _e.SsrEnabled = false; return () => _e.SsrEnabled = true; case "-ssil": _e.SsilEnabled = false; return () => _e.SsilEnabled = true; case "-ssao": _e.SsaoEnabled = false; return () => _e.SsaoEnabled = true; case "-glow": _e.GlowEnabled = false; return () => _e.GlowEnabled = true;
            case "-lampsh": case "-allsh": { var l = GetTree().Root.FindChildren("*", "Light3D", true, false).OfType<Light3D>().Where(x => x.ShadowEnabled && (t == "-allsh" || x.GetParent() is FloorLamp)).ToList(); foreach (var x in l) x.ShadowEnabled = false; return () => { foreach (var x in l) x.ShadowEnabled = true; }; }
            case "-body": { var l = GetTree().Root.FindChildren("*", "Light3D", true, false).OfType<Light3D>().Where(x => x.ShadowEnabled && x.GetParent() is BodyLamp).ToList(); foreach (var x in l) x.ShadowEnabled = false; return () => { foreach (var x in l) x.ShadowEnabled = true; }; }
            case "-spots": { var l = GetTree().Root.FindChildren("*", "Light3D", true, false).OfType<Light3D>().Where(x => x.ShadowEnabled && x.GetParent() is ArkModule).ToList(); foreach (var x in l) x.ShadowEnabled = false; return () => { foreach (var x in l) x.ShadowEnabled = true; }; }
            case "q2": RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftLow); return () => RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
            case "q1": RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftVeryLow); return () => RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
            case "atl4k": GetViewport().PositionalShadowAtlasSize = 4096; return () => GetViewport().PositionalShadowAtlasSize = 8192;
            case "-crawl": { var c = ArkScene.I!.GetNodeOrNull<Node3D>("Crawlers"); if (c == null) return () => { }; c.Visible = false; c.ProcessMode = ProcessModeEnum.Disabled; return () => { c.Visible = true; c.ProcessMode = ProcessModeEnum.Inherit; }; }
            case "-probes": { var l = GetTree().Root.FindChildren("*", "ReflectionProbe", true, false).OfType<ReflectionProbe>().Where(x => x.Visible).ToList(); foreach (var x in l) x.Visible = false; return () => { foreach (var x in l) x.Visible = true; }; }
            case "x0.77": case "x1.0": { float s = GetViewport().Scaling3DScale; GetViewport().Scaling3DScale = (float)Shot.F(t[1..]); return () => GetViewport().Scaling3DScale = s; }
        }
        return () => { };
    }
}

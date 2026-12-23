using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// What a frame costs the graphics card. Results go to captures/perf.log.
///   --perf 1    every stop, looking both ways, then what each effect adds at the five worst of them
///   --perf 2    the eight places that were dearest in the first build
///   --perf 3    only the places in --at key:part:yaw,key:part:yaw (part: 0 to 1 along the way, or x/y/z in the ship's space; yaw 0 looks to the bow, 180 to the stern)
///   --only a,b  the table for these stops alone        --half 1 | 2   the first or the second half of the ship, so that a run stays short
///   --tries a,b these experiments (none for none)      --third 1      with the camera over his shoulder, so that he is in the picture whole
///   --rest 1    what is hidden in "rest", by the engine's own names
///   --who 1     which lamps draw their shadows again, and what makes them
///   --ab 1      takes a picture of each place without and with each experiment, the world standing still, and says how far the two are apart
/// Every experiment is measured between looks at the untouched picture, so that a PC that is busy with something else does not spoil it.
/// If a file override.cfg beside project.godot says "[debug] settings/stdout/print_gpu_profile=true", the table also says where the time goes, pass by pass.
/// </summary>
public partial class PerfTour : Node
{
    readonly System.Text.StringBuilder _b = new(); Godot.Environment _e = null!; Rid _vp;
    static readonly string[] Usual = { "-lampsh", "-allsh", "-volfog", "-ssr", "-ssil", "-ssao", "-glow", "-crawl", "-body", "-spots", "q2", "q1", "atl4k", "x0.77", "x1.0" };
    static string Arg(string k, string d = "") => Shot.I.Arg(k, d);
    sealed record Spot(string Name, Vector3 At, float Yaw);

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 3); await Drive.Until(this, () => GetTree().CurrentScene is TitleScene && !Director.I.Busy, 60, "the title"); await Drive.Wait(this, 1); var from = ProjectSettings.GlobalizePath("user://snap_Cruise.json"); if (File.Exists(from)) File.Copy(from, ProjectSettings.GlobalizePath("user://save.json"), true); Director.I.Continue();
        await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 40, "the ship"); await Drive.Wait(this, 4); Say.I.Clear(); Hud.I.Clean = true; Noah.I.CanUse = false; _e = ArkScene.I!.GetChildren().OfType<WorldEnvironment>().First().Environment; _vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(_vp, true); DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        if (Arg("third") != "") { Noah.I.Behind = true; await Drive.Wait(this, 1); }
        _b.AppendLine($"{RenderingServer.GetVideoAdapterName()} at {GetWindow().Size}, scale {GetViewport().Scaling3DScale:0.00}, screen {DisplayServer.ScreenGetSize()} {DisplayServer.ScreenGetRefreshRate():0} Hz, {DateTime.Now:HH:mm}{(Noah.I.Behind ? ", camera over his shoulder" : "")}"); string mode = Arg("perf"); var all = new List<(double ms, Spot s)>(); var tries = Arg("tries") switch { "" => Usual, "none" => [], var t => t.Split(',') };
        if (mode == "2") foreach (var (k, q, yaw) in new[] { ("seed_vault", 0.94f, 0f), ("heat_exchange", 0.94f, 0f), ("gyroscope", 0.06f, 180f), ("J2", 0f, -90f), ("fibre_arch", 0.5f, 180f), ("glass_bridge", 0f, 0f), ("crawler_bay", 0.06f, 180f), ("grove", 0.5f, 0f) }) all.Add((100 - all.Count, Find(k, q, yaw)));
        else if (mode == "3") foreach (var a in Arg("at").Split(',', StringSplitOptions.RemoveEmptyEntries)) { var p = a.Split(':'); float yaw = p.Length > 2 ? (float)Shot.F(p[2]) : 0; all.Add((100 - all.Count, p.Length > 1 && p[1].Contains('/') && p[1].Split('/').Select(x => (float)Shot.F(x)).ToArray() is [var x, var y, var z] ? new Spot(p[0], new Vector3(x, y, z), yaw) : Find(p[0], p.Length > 1 ? (float)Shot.F(p[1]) : 0.5f, yaw))); }
        if (mode != "3" && mode != "2" || Arg("ab") == "" && mode == "3") foreach (var s in mode == "3" ? all.Select(x => x.s).ToList() : Everywhere().ToList()) { await Stand(s, 0.9); all.Add((await Line(s), s)); Save(); }
        if (Arg("ab") != "") { foreach (var (_, s) in all.ToList()) await Pictures(s, tries); Drive.Finish(this, "PERF DONE\n" + _b); return; }
        Sum(); if (tries.Length > 0)
        {
            _b.AppendLine(); _b.AppendLine("what each thing costs in the dearest places: how much quicker (-) or slower (+) a frame is without it or with it, and in which pass");
            foreach (var (_, w) in all.OrderByDescending(x => x.ms).DistinctBy(x => mode == "3" ? $"{x.s}" : x.s.Name).Take(mode is "2" or "3" ? 99 : 5)) { await Stand(w, 0.8); await Compare(w, tries); Save(); }
        }
        Drive.Finish(this, "PERF DONE\n" + _b);
    }
    void Save() { var d = Arg("out") is { Length: > 0 } o ? o : ProjectSettings.GlobalizePath("res://captures"); try { File.WriteAllText(d + "/perf.log", _b.ToString()); } catch { } }

    // ------------------------------------------------ where to stand
    static Spot Find(string k, float q, float yaw) { var sl = Ark.Map.First(x => x.Key == k); return new Spot(k, k == "glass_bridge" && q < 0.3f ? sl.At + new Vector3(0.9f, 0.02f, -1.5f) : sl.Id == "node" ? sl.At + new Vector3(0, 0.02f, 0) : k == "glass_bridge" ? sl.At + new Vector3(1.6f, 0.02f, -9f) : Along(Ark.I!.Places[k], sl, q), yaw); }
    static IEnumerable<Spot> Everywhere()
    {
        var only = Arg("only").Split(',', StringSplitOptions.RemoveEmptyEntries); int half = int.Parse(Arg("half", "0")), n = 0, mid = Ark.Map.Length * 11 / 20;
        foreach (var s in Ark.Map)
        {
            n++; if (only.Length > 0 && !only.Contains(s.Key) || half == 1 && n > mid || half == 2 && n <= mid) continue; var m = Ark.I!.Places[s.Key]; if (m.Model == null) continue; Spot P(Vector3 at, float yaw) => new(s.Key, at, yaw);
            if (s.Id == "glass_bridge") { yield return P(s.At + new Vector3(0.9f, 0.02f, -1.5f), 0); yield return P(s.At + new Vector3(1.6f, 0.02f, -9f), 160); }
            else if (s.Id == "cabin") { foreach (float yaw in new[] { 90f, 0, 180, -90 }) yield return P(m.GlobalTransform * new Vector3(-5.2f, 0.02f, 6.4f), yaw); }
            else if (s.Id == "waking_pod") { yield return P(s.At + new Vector3(0, 0.02f, -1.2f), 0); yield return P(s.At + new Vector3(0, 0.02f, -2.4f), 180); }
            else if (s.Id == "crown") { yield return P(s.At + new Vector3(0.35f, 0.02f, 0), 0); yield return P(s.At + new Vector3(0, 0.02f, 1.4f), 180); }
            else if (s.Id == "node") foreach (float yaw in new[] { 0f, 90, 180, -90 }) yield return P(s.At + new Vector3(0, 0.02f, 0), yaw);
            else foreach (float q in new[] { 0.06f, 0.5f, 0.94f }) { var p = Along(m, s, q); yield return P(p, s.Yaw + 180); if (q > 0.4f) yield return P(p, s.Yaw); if (q == 0.5f && Arg("sides") != "") { yield return P(p, s.Yaw + 90); yield return P(p, s.Yaw - 90); } }
        }
    }
    static Vector3 Along(ArkModule m, Ark.Slot s, float q)
    {
        if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var pts)) { var l = pts.EnumerateArray().Select(a => new Vector3((float)a[0].GetDouble(), 0.02f, (float)a[1].GetDouble())).ToList(); float z = q * s.Length; for (int i = 1; i < l.Count; i++) if (l[i].Z >= z) return m.GlobalTransform * l[i - 1].Lerp(l[i], (z - l[i - 1].Z) / Mathf.Max(0.01f, l[i].Z - l[i - 1].Z)); return m.GlobalTransform * l[^1]; }
        return m.GlobalTransform * new Vector3(0, 0.02f, q * s.Length);
    }
    async Task Stand(Spot s, double settle) { Noah.I.Place(s.At, s.Yaw, -3); await Drive.Wait(this, settle); }

    // ------------------------------------------------ measuring
    static double Middle(List<double> l) { l.Sort(); return l.Count == 0 ? 0 : l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2; }
    /// <summary>The middle of n frames: one hiccup of the PC does not count. Other pictures that are drawn beside the main one (the mirror under the bridge) count too; Aside is their share.</summary>
    async Task<(double g, double c)> Cost(int n)
    {
        var g = new List<double>(); var c = new List<double>(); var b = new List<double>(); var others = GetTree().Root.FindChildren("*", "SubViewport", true, false).OfType<SubViewport>().ToList(); foreach (var v in others) RenderingServer.ViewportSetMeasureRenderTime(v.GetViewportRid(), true);
        for (int i = 0; i < n; i++) { await Drive.Frame(this); double more = 0; foreach (var v in others) if (IsInstanceValid(v) && v.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled) more += RenderingServer.ViewportGetMeasuredRenderTimeGpu(v.GetViewportRid()); b.Add(more); g.Add(more + RenderingServer.ViewportGetMeasuredRenderTimeGpu(_vp)); c.Add(RenderingServer.ViewportGetMeasuredRenderTimeCpu(_vp) + RenderingServer.GetFrameSetupTimeCpu()); Passes(); }
        Aside = Middle(b); return (Middle(g), Middle(c));
    }
    double Aside;
    long Info(RenderingServer.ViewportRenderInfoType t, RenderingServer.ViewportRenderInfo i) => (long)RenderingServer.ViewportGetRenderInfo(_vp, t, i);
    async Task<double> Line(Spot s)
    {
        double g, c; while (true) { _pass.Clear(); _drawn.Clear(); _passes = 0; (g, c) = await Cost(26); if (!Busy || !await Pause()) break; } if (Busy) _bad.Add(s); else _good.Add((g, s)); const RenderingServer.ViewportRenderInfoType See = RenderingServer.ViewportRenderInfoType.Visible, Sh = RenderingServer.ViewportRenderInfoType.Shadow; const RenderingServer.ViewportRenderInfo Tri = RenderingServer.ViewportRenderInfo.PrimitivesInFrame, Dr = RenderingServer.ViewportRenderInfo.DrawCallsInFrame;
        _b.AppendLine($"{(Busy ? "(disturbed) " : "")}{s.Name,-16} yaw {s.Yaw,5:0}  gpu {g,5:0.0} ms  cpu {c,5:0.0} ms  draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),5}  tris {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000,6}k   picture {Info(See, Tri) / 1000,5}k in {Info(See, Dr),4}, shadows {Info(Sh, Tri) / 1000,6}k in {Info(Sh, Dr),4}, robots {(CrawlerLife.I?.Awake ?? 0),2}{(Aside > 0.05 ? $", mirror {Aside:0.0} ms of it" : "")}");
        if (_passes > 0) _b.AppendLine("      " + string.Join("  ", _pass.Where(p => p.Value / _passes > 0.045).OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value / _passes:0.0}")) + $"   | shadow pictures drawn: {string.Join(", ", _drawn.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value / _passes:0.#}"))}"); _drawn.Clear();
        if (Arg("who") != "") await Who();
        return g;
    }

    /// <summary>
    /// The last step of a picture, building it up to the size of the screen, takes the same time whatever is in it: 1.6 to 1.7 ms on this card. When it takes longer, somebody else
    /// is using the card as well, and the numbers of that moment are worth nothing: wait a little and look again. Only with print_gpu_profile, see above.
    /// </summary>
    const double Calm = 1.95; bool Busy => _passes > 0 && _pass.GetValueOrDefault("fsr2") / _passes > Calm; double _paused; readonly List<Spot> _bad = new(); readonly List<(double ms, Spot s)> _good = new();
    async Task<bool> Pause() { if (_paused > (double)Shot.F(Arg("patience", "40"))) return false; _paused += 1.2; await Drive.Wait(this, 0.8); return true; }
    void Sum() { if (_good.Count == 0) return; _b.AppendLine(); _b.AppendLine($"{_good.Count} views measured in quiet, dearest: {string.Join(", ", _good.OrderByDescending(x => x.ms).Take(12).Select(x => $"{x.s.Name} {x.s.At.Z:0}/{x.s.Yaw:0} {x.ms:0.0}"))}; over 14.5 ms: {_good.Count(x => x.ms > 14.5)}"); if (_bad.Count > 0) _b.AppendLine($"disturbed by something else on the card, to be measured again: --only {string.Join(",", _bad.Select(x => x.Name).Distinct())}"); }

    // what the engine itself measured, pass by pass
    readonly Dictionary<string, double> _pass = new(), _drawn = new(); int _passes; static readonly Dictionary<string, string> _group = new();
    static string Group(string n) => _group.TryGetValue(n, out var g) ? g : _group[n] = n.Contains("Shadow") && !n.StartsWith("Cull") ? "shadows" : n.Contains("Depth Pre-Pass") ? "depth" : n.Contains("SSAO/SSIL") ? "depth mips" : n.StartsWith("Process ") ? n[8..].ToLowerInvariant() : n.Contains("Opaque Pass") ? "surfaces" : n.Contains("Motion") ? "surfaces that move" : n.Contains("Transparent") ? "glass" : n.Contains("Volumetric") ? "air" : n.Contains("FSR2") ? "fsr2" : n.Contains("Copy Final") ? "copy" : n.Contains("Canvas") || n.Contains("2D") ? "2d" : n is "Tonemap" or "Glow" ? n.ToLowerInvariant() : n.Contains("Particles") ? "particles" : n.Contains("Reflection") ? "probes" : n.Contains("Sky") ? "sky" : "rest";
    void Passes()
    {
        if (RenderingServer.GetRenderingDevice() is not { } rd) return; uint n = (uint)rd.GetCapturedTimestampsCount(); if (n < 24) return; _passes++; ulong t = rd.GetCapturedTimestampGpuTime(0);
        for (uint i = 0; i + 1 < n; i++)
        {
            var name = rd.GetCapturedTimestampName(i); ulong u = rd.GetCapturedTimestampGpuTime(i + 1); if (name.Length > 0 && name[0] is not ('<' or '>') && !name.StartsWith("vp_")) { var g = Group(name); _pass[g] = _pass.GetValueOrDefault(g) + (u > t ? (u - t) / 1e6 : 0); if (g == "rest" && Arg("rest") != "") _pass["(" + name + ")"] = _pass.GetValueOrDefault("(" + name + ")") + (u > t ? (u - t) / 1e6 : 0); if (name.StartsWith("Cull ") && (name.Contains("Shadow") || name.Contains("Directional"))) { var k = name.Contains("Spot") ? "spot" : name.Contains("Omni") ? "omni side" : name.Contains("Area") ? "area" : "sun split"; _drawn[k] = _drawn.GetValueOrDefault(k) + 1; } }
            t = u;
        }
    }

    /// <summary>Which lamps are drawn again although they never move, and what moves in their reach.</summary>
    async Task Who()
    {
        var geo = GetTree().Root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Where(g => g.IsVisibleInTree() && g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off).ToList(); var was = geo.Select(g => g.GlobalTransform).ToList(); var lights = Lights(_ => true).Where(l => l.IsVisibleInTree() && l is not DirectionalLight3D).ToList(); var lw = lights.Select(l => l.GlobalTransform).ToList(); for (int i = 0; i < 5; i++) await Drive.Frame(this);
        var moved = geo.Where((g, i) => !g.GlobalTransform.IsEqualApprox(was[i]) || g is MeshInstance3D { Skeleton: { IsEmpty: false } } && g.Name.ToString().StartsWith("noah")).ToList(); var cam = GetViewport().GetCamera3D().GlobalPosition; int still = 0;
        foreach (var (l, i) in lights.Select((l, i) => (l, i)))
        {
            float d = l.GlobalPosition.DistanceTo(cam); if (l.DistanceFadeEnabled && d > l.DistanceFadeShadow + l.DistanceFadeLength) continue; var box = l.GlobalTransform * l.GetAabb(); var by = moved.Where(g => (g.Layers & l.LightCullMask) != 0 && box.Intersects(g.GlobalTransform * g.GetAabb())).Select(Whose).GroupBy(x => x).Select(x => x.Count() > 1 ? $"{x.Key} x{x.Count()}" : x.Key).ToList(); bool own = !l.GlobalTransform.IsEqualApprox(lw[i]); if (!own && by.Count == 0) { still++; continue; }
            _b.AppendLine($"        {l.GetParent()?.GetParent()?.Name}/{l.GetParent()?.Name}/{l.Name} at {d:0.0} m: {(own ? "moves itself " : "")}{string.Join(", ", by)}");
        }
        _b.AppendLine($"        {still} more lamps in reach stay as they are");
    }
    static string Whose(Node n) { string own = n.Name; for (Node? p = n; p != null; p = p.GetParent()) { if (p is Crawler) return "a robot"; if (p is Carrier) return "a carrier"; if (p is NoahBody) return "Noah"; if (p is Door) return "a door"; if (p.Name.ToString().StartsWith("mv_")) own = p.Name; if (p is ArkModule m) return $"{m.Name}:{own}"; } return own; }

    /// <summary>Wait until the card has built what an experiment needs: shader changes and shadows switched off make new pipelines.</summary>
    async Task Ready(double least) { await Drive.Wait(this, least); double was = Pipes(), t = 0; var from = Time.GetTicksMsec(); while (t < 0.25 && Time.GetTicksMsec() - from < 9000) { await Drive.Wait(this, 0.1); double now = Pipes(); t = now == was ? t + 0.1 : 0; was = now; } }
    static double Pipes() => new[] { Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface, Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization }.Sum(m => Performance.GetMonitor(m));
    async Task<(double g, Dictionary<string, double> by)> Look(int n) { _pass.Clear(); _drawn.Clear(); _passes = 0; var (g, _) = await Cost(n); var d = new Dictionary<string, double>(); if (_passes > 0) foreach (var (k, v) in _pass) d[k] = v / _passes; _pass.Clear(); _drawn.Clear(); _passes = 0; return (g, d); }
    async Task Compare(Spot s, string[] tries)
    {
        await Look(12); var bases = new List<double>(); var plain = new List<Dictionary<string, double>>(); var got = tries.ToDictionary(t => t, _ => new List<(double g, Dictionary<string, double> by)>()); int rounds = int.Parse(Arg("rounds", "2"));
        static Dictionary<string, double> Mean(IEnumerable<Dictionary<string, double>> l) { var r = new Dictionary<string, double>(); int n = 0; foreach (var d in l) { n++; foreach (var (k, v) in d) r[k] = r.GetValueOrDefault(k) + v; } foreach (var k in r.Keys.ToList()) r[k] /= n; return r; }
        for (int round = 0; round < rounds; round++) foreach (var t in tries)
        {
            var a = await Look(12); var undo = Try(t); await Ready(0.25); var g = await Look(14); undo(); await Ready(0.15); var b = await Look(12);
            for (; new[] { a, g, b }.Any(x => x.by.GetValueOrDefault("fsr2") > Calm) && await Pause();) { a = await Look(12); undo = Try(t); await Ready(0.25); g = await Look(14); undo(); await Ready(0.15); b = await Look(12); } bases.Add(a.g); bases.Add(b.g); plain.Add(a.by); plain.Add(b.by);
            var mid = Mean([a.by, b.by]); var diff = new Dictionary<string, double>(); foreach (var k in mid.Keys.Union(g.by.Keys)) diff[k] = g.by.GetValueOrDefault(k) - mid.GetValueOrDefault(k); got[t].Add((g.g - (a.g + b.g) / 2, diff));
        }
        var all = Mean(plain); _b.AppendLine($"{s.Name,-16} yaw {s.Yaw,5:0}   as it is {Middle(bases),5:0.0} ms   {string.Join("  ", all.Where(p => p.Value > 0.045).OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value:0.0}"))}");
        foreach (var t in tries) { var by = Mean(got[t].Select(x => x.by)); _b.AppendLine($"      {t,-14} {got[t].Average(x => x.g),6:+0.00;-0.00} ms   ({string.Join(" ", got[t].Select(x => x.g.ToString("+0.0;-0.0")))})   {string.Join("  ", by.Where(p => Math.Abs(p.Value) >= 0.06).OrderBy(p => p.Value).Select(p => $"{p.Key} {p.Value:+0.00;-0.00}"))}"); }
    }

    // ------------------------------------------------ pictures
    /// <summary>The world stands still, so that the two pictures differ by the experiment and nothing else.</summary>
    async Task Pictures(Spot s, string[] tries)
    {
        await Stand(s, 1.2); GetTree().Paused = true; Engine.TimeScale = 0; string file = $"{s.Name}_{s.Yaw:0}_{s.At.Z:0}"; for (int i = 0; i < 40; i++) await Drive.Frame(this); var a = await Take($"ab_{file}_0"); for (int i = 0; i < 16; i++) await Drive.Frame(this); var again = await Take("");
        _b.AppendLine($"{s.Name,-16} yaw {s.Yaw,5:0}  the same picture twice: {Apart(a, again)}");
        foreach (var t in tries) { var undo = Try(t); await Ready(0.1); for (int i = 0; i < 40; i++) await Drive.Frame(this); string name = $"ab_{file}_{t.Replace("-", "no_").Replace(".", "").Replace(":", "_").Replace("+", "_")}"; var b = await Take(name); _b.AppendLine($"{"",-27} {t,-10} {Apart(a, b)}"); Between(a, b).SaveJpg((Arg("out") is { Length: > 0 } o ? o : ProjectSettings.GlobalizePath("res://captures")) + $"/{name}_diff.jpg", 0.85f); undo(); await Ready(0.1); for (int i = 0; i < 24; i++) await Drive.Frame(this); Save(); }
        Engine.TimeScale = 1; GetTree().Paused = false;
    }
    async Task<Image> Take(string name) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var i = GetViewport().GetTexture().GetImage(); i.Convert(Image.Format.Rgb8); if (name != "") i.SaveJpg((Arg("out") is { Length: > 0 } o ? o : ProjectSettings.GlobalizePath("res://captures")) + $"/{name}.jpg", 0.93f); return i; }
    /// <summary>Where the two differ, eight times as strong, at half the size.</summary>
    static Image Between(Image a, Image b) { var p = (Image)a.Duplicate(); var q = (Image)b.Duplicate(); p.Resize(a.GetWidth() / 2, a.GetHeight() / 2, Image.Interpolation.Bilinear); q.Resize(p.GetWidth(), p.GetHeight(), Image.Interpolation.Bilinear); var x = p.GetData(); var y = q.GetData(); for (int i = 0; i < x.Length; i++) x[i] = (byte)Math.Min(255, Math.Abs(x[i] - y[i]) * 8); return Image.CreateFromData(p.GetWidth(), p.GetHeight(), false, Image.Format.Rgb8, x); }
    /// <summary>In steps of 256: the average difference, that of the worst patch of 40 by 40 points, and where it is.</summary>
    static string Apart(Image a, Image b)
    {
        int w = a.GetWidth(), h = a.GetHeight(); var x = a.GetData(); var y = b.GetData(); const int Q = 40; double sum = 0, worst = 0; int wx = 0, wy = 0; for (int v = 0; v + Q <= h; v += Q) for (int u = 0; u + Q <= w; u += Q) { double s = 0; for (int j = 0; j < Q; j += 2) { int k = ((v + j) * w + u) * 3; for (int i = 0; i < Q * 3; i++, k++) s += Math.Abs(x[k] - y[k]); } s /= Q / 2 * Q * 3; sum += s; if (s > worst) { worst = s; wx = u; wy = v; } }
        return $"on average {sum / (h / Q * (w / Q)):0.00} of 256, worst patch {worst:0.0} at {wx},{wy}";
    }

    // ------------------------------------------------ experiments
    IEnumerable<Light3D> Lights(Func<Light3D, bool> f) => GetTree().Root.FindChildren("*", "Light3D", true, false).OfType<Light3D>().Where(x => x.ShadowEnabled && f(x));
    static Action All(IEnumerable<Action> undo) { var l = undo.ToList(); return () => { foreach (var a in l) a(); }; }
    Action NoShadow(Func<Light3D, bool> f) => All(Lights(f).ToList().Select<Light3D, Action>(x => { x.ShadowEnabled = false; return () => x.ShadowEnabled = true; }));
    IEnumerable<GeometryInstance3D> Geo(Func<GeometryInstance3D, bool> f) => GetTree().Root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Where(f);
    Action Hide(Func<GeometryInstance3D, bool> f) => All(Geo(g => g.Visible && f(g)).ToList().Select<GeometryInstance3D, Action>(x => { x.Visible = false; return () => x.Visible = true; }));
    Action NoCast(Func<GeometryInstance3D, bool> f) => All(Geo(g => g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off && f(g)).ToList().Select<GeometryInstance3D, Action>(x => { var was = x.CastShadow; x.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; return () => x.CastShadow = was; }));
    static bool Within<T>(Node n) where T : Node { for (Node? p = n; p != null; p = p.GetParent()) if (p is T) return true; return false; }
    static bool Part(Node n, string prefix) { for (Node? p = n; p is not null and not ArkModule; p = p.GetParent()) if (p.Name.ToString().StartsWith(prefix)) return true; return false; }
    Action Try(string t)
    {
        if (t == "old") t = "code:old+oldsun+-twins+mirror+crown";      // the ship as it was before the third pass
        if (t.Contains('+')) return All(t.Split('+').Select(Try).ToList());
        switch (t)
        {
            case "-volfog": { _e.VolumetricFogEnabled = false; ArkScene.I!.SetProcess(false); return () => { ArkScene.I!.SetProcess(true); _e.VolumetricFogEnabled = true; }; }
            case "-ssr": _e.SsrEnabled = false; return () => _e.SsrEnabled = true; case "-ssil": _e.SsilEnabled = false; return () => _e.SsilEnabled = true; case "-ssao": _e.SsaoEnabled = false; return () => _e.SsaoEnabled = true; case "-glow": _e.GlowEnabled = false; return () => _e.GlowEnabled = true;
            case "-lampsh": return NoShadow(x => x.GetParent() is FloorLamp); case "-allsh": return NoShadow(_ => true); case "-body": return NoShadow(x => x.GetParent() is BodyLamp); case "-spots": return NoShadow(x => x.GetParent() is ArkModule); case "-sunsh": return NoShadow(x => x is DirectionalLight3D); case "-hissh": return NoShadow(x => Within<NoahBody>(x)); case "-weldsh": return NoShadow(x => Within<WeldFx>(x));
            case "-mvcast": return NoCast(g => Within<ArkModule>(g) && Part(g, "mv_")); case "-robotcast": return NoCast(g => Within<Crawler>(g) || Within<Carrier>(g)); case "-hiscast": return NoCast(g => Within<NoahBody>(g)); case "-doorcast": return NoCast(g => Within<Door>(g)); case "-movecast": return NoCast(g => Within<ArkModule>(g) && Part(g, "mv_") || Within<Crawler>(g) || Within<Carrier>(g) || Within<NoahBody>(g) || Within<Door>(g));
            case "-fine": return Hide(g => Part(g, "fine_")); case "-hullfine": return Hide(g => Part(g, "hull_glass")); case "-noah": return Hide(g => Within<NoahBody>(g)); case "-outside": return Hide(g => Within<Exterior>(g)); case "-stacks": return Hide(g => Within<Stacks>(g)); case "-doors": return Hide(g => Within<Door>(g)); case "-sky": return Hide(g => g.Name == "Sky"); case "-fleet": return Hide(g => Within<Fleet>(g)); case "-robots": return Hide(g => Within<Crawler>(g) || Within<Carrier>(g));
            case "q2": RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftLow); return () => RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
            case "q1": RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftVeryLow); return () => RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
            case "sunq2": RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftLow); return () => RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
            case "atl4k": GetViewport().PositionalShadowAtlasSize = 4096; return () => GetViewport().PositionalShadowAtlasSize = 8192;
            case "sun1": if (SpaceView.I?.Sun is { } sun) { ArkScene.I!.SetProcess(false); var was = sun.DirectionalShadowMode; sun.DirectionalShadowMode = was == DirectionalLight3D.ShadowMode.Parallel4Splits ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Orthogonal; return () => { sun.DirectionalShadowMode = was; ArkScene.I!.SetProcess(true); }; } break;
            case "-lights": return All(GetTree().Root.FindChildren("*", "Light3D", true, false).OfType<Light3D>().Where(x => x.Visible && x is not DirectionalLight3D).ToList().Select<Light3D, Action>(x => { x.Visible = false; return () => x.Visible = true; }));
            case "-fills": return All(GetTree().Root.FindChildren("*", "OmniLight3D", true, false).OfType<Light3D>().Where(x => x.Visible && !x.ShadowEnabled).ToList().Select<Light3D, Action>(x => { x.Visible = false; return () => x.Visible = true; }));
            case "-crawl": { var c = ArkScene.I!.GetNodeOrNull<Node3D>("Crawlers"); if (c == null) return () => { }; c.Visible = false; c.ProcessMode = ProcessModeEnum.Disabled; return () => { c.Visible = true; c.ProcessMode = ProcessModeEnum.Inherit; }; }
            case "-sun": if (SpaceView.I is { } sp) { ArkScene.I!.SetProcess(false); bool shut = sp.SunShut; sp.SunShut = true; return () => { sp.SunShut = shut; ArkScene.I!.SetProcess(true); }; } break;
            case "oldsun": if (SpaceView.I?.Sun is { } os) { float was = os.LightAngularDistance; bool inside = os.ShadowEnabled; os.LightAngularDistance = 0.12f; Daylight.Always = true; Daylight.Rule(os, true); return () => { os.LightAngularDistance = was; Daylight.Always = false; Daylight.Rule(os, inside); }; } break;
            case "allsun": if (SpaceView.I?.Sun is { } al) { bool inside = al.ShadowEnabled; Daylight.Always = true; Daylight.Rule(al, true); return () => { Daylight.Always = false; Daylight.Rule(al, inside); }; } break;
            case "pcss": if (SpaceView.I?.Sun is { } ps) { float was = ps.LightAngularDistance; ps.LightAngularDistance = 0.12f; return () => ps.LightAngularDistance = was; } break;
            case "-twins":
                {
                    var undo = new List<Action>(); foreach (var g in GetTree().Root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToList())
                    {
                        var m = g is SkinTwin k ? k.Of : g.Name == "twin" ? g.GetParent() as MeshInstance3D : null; if (m != null) { bool seen = g.Visible; m.CastShadow = GeometryInstance3D.ShadowCastingSetting.On; g.SetProcess(false); g.Visible = false; undo.Add(() => { m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Visible = seen; g.SetProcess(true); }); }        // hidden, not told to cast nothing: then they would be drawn in the picture itself
                        else if (Within<Crawler>(g) && g.Mesh is ArrayMesh { ShadowMesh: { } sm } am) { am.ShadowMesh = null; undo.Add(() => am.ShadowMesh = sm); }
                    }
                    return All(undo);
                }
            case "hard": return All(Lights(x => x.LightSize > 0).ToList().Select<Light3D, Action>(x => { float was = x.LightSize; x.LightSize = 0; return () => x.LightSize = was; }));
            case "mirror": BowMirror.Always = true; return () => BowMirror.Always = false;
            case "crown": if (Ark.I!.Places.TryGetValue("crown", out var cr) && !cr.Visible) { bool lit = Ark.I.Here is "approach"; cr.SetNear(lit, true); if (lit) { cr.Kindle(1); cr.Kindle(99); } return () => cr.SetNear(false, false); } break;
            case "twice": return () => { };      // nothing at all: how far two measurements of the same thing are apart
            case "-probes": return All(GetTree().Root.FindChildren("*", "ReflectionProbe", true, false).OfType<ReflectionProbe>().Where(x => x.Visible).ToList().Select<ReflectionProbe, Action>(x => { x.Visible = false; return () => x.Visible = true; }));
            case "x0.77": case "x1.0": case "x0.6": case "x0.5": { float s = GetViewport().Scaling3DScale; GetViewport().Scaling3DScale = (float)Shot.F(t[1..]); return () => GetViewport().Scaling3DScale = s; }
            case "plain": { var m = GetViewport().Scaling3DMode; GetViewport().Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear; return () => GetViewport().Scaling3DMode = m; }
        }
        if (t.StartsWith("code:"))
        {
            // other versions of shaders, put into the folder res://lab/NAME for a test: ship__weld_robot.gdshader.txt stands for shaders/ship/weld_robot.gdshader
            var dir = ProjectSettings.GlobalizePath($"res://lab/{t[5..]}"); var undo = new List<Action>(); if (!Directory.Exists(dir)) { _b.AppendLine($"no folder {dir}"); return () => { }; }
            foreach (var f in Directory.GetFiles(dir, "*.txt")) { if (Keep.Load<Shader>("res://shaders/" + Path.GetFileName(f)[..^4].Replace("__", "/")) is not { } sh) continue; var was = sh.Code; sh.Code = File.ReadAllText(f); undo.Add(() => sh.Code = was); } return All(undo);
        }
        if (t.StartsWith("near")) { float far = (float)Shot.F(t[4..]); var eye = GetViewport().GetCamera3D().GlobalPosition; return NoShadow(x => x is not DirectionalLight3D && x.GlobalPosition.DistanceTo(eye) > far); }      // near8: no shadows from lamps farther than 8 m
        if (t.StartsWith("lod")) { float was = GetViewport().MeshLodThreshold; GetViewport().MeshLodThreshold = (float)Shot.F(t[3..]); return () => GetViewport().MeshLodThreshold = was; }
        _b.AppendLine($"no experiment called {t}"); return () => { };
    }
}

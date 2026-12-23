using Godot;

namespace Ascension;

/// <summary>
/// Checks the shell of the ship on the real scene, doors and all. -- --scene scenes/test_shell.tscn --stage Cruise --views shell --shell walk|leaks|doors|routes|cost, or several with +
///   walk   Noah hurries through ten doors and back (--rounds 1: one way, --pace walk: no hurry, --way hangar: from the bridge to the hangar): every frame is timed, and every door must be open before he gets there
///   leaks  flat magenta outside: a small camera stands every metre along every path, looks all round, and counts what is not seen through a window
///   doors  the same, standing in every doorway while the door is open
///   cost   what a frame costs the card in the eight dearest places of the first build, to set beside the numbers it had then
///   waste  what every script throws away each time it runs, and how long it takes, the worst first (needs no graphics card)
///   routes prints the ways the maps and lamps will show, and the list of doors (needs no graphics card)
/// Results go to captures/shell.log, pictures of the worst places beside it. art/leak_test.py finds the same holes without the graphics card.
/// </summary>
public partial class ShellTest : Node3D
{
    readonly System.Text.StringBuilder _b = new();
    void Say_(string s) { _b.AppendLine(s); Shot.I.Log(s); try { File.WriteAllText(ProjectSettings.GlobalizePath("res://captures/shell.log"), _b.ToString()); } catch { } }
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { var t = Time.GetTicksMsec(); while ((Time.GetTicksMsec() - t) / 1000.0 < s) await Frame(); }

    // somebody may be using this PC while the test has the front window: nothing he presses may reach the game
    public override void _Ready() { foreach (var a in InputMap.GetActions()) InputMap.ActionEraseEvents(a); AddChild(Keep.Load<PackedScene>("res://scenes/ark.tscn")!.Instantiate()); _ = Go(); }
    async Task Go()
    {
        try
        {
            while (Ark.I is not { Here: not "" }) await Frame(); await Wait(Shot.F(Shot.I.Arg("settle", "5"))); Hud.I.Visible = false; Say.I.Clear(); Noah.I.CanUse = false;
            foreach (var what in Shot.I.Arg("shell", "walk").Split('+')) switch (what) { case "leaks": await Leaks(false); break; case "doors": await Leaks(true); break; case "routes": Routes(); break; case "cost": await Cost(); break; case "pics": await Pics(); break; case "waste": await Waste(); break; default: await Walk(); break; }
        }
        catch (Exception e) { Say_($"PROBLEM: {e}"); }
        Say_("SHELL DONE"); Shot.I.SaveLog("res://captures/views.png"); GetTree().Quit();
    }

    async Task Cost()
    {
        var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true); DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); Noah.I.CanMove = false; double sum = 0, old = 0;
        foreach (var (k, q, yaw, was) in new[] { ("seed_vault", 0.94f, 0f, 14.4), ("heat_exchange", 0.94f, 0f, 15.5), ("gyroscope", 0.06f, 180f, 13.7), ("J2", 0f, -90f, 15.3), ("fibre_arch", 0.5f, 180f, 12.5), ("glass_bridge", 0f, 0f, 9.9), ("crawler_bay", 0.06f, 180f, 13.5), ("grove", 0.5f, 0f, 13.3) })
        {
            var s = Ark.Map.First(x => x.Key == k); var at = k == "glass_bridge" ? s.At + new Vector3(0.9f, 0, -1.5f) : s.Id == "node" ? s.At : Along(k, s.At) is { } l ? l[Mathf.Clamp((int)(q * l.Count), 0, l.Count - 1)] : s.At; Noah.I.Place(at with { Y = 0.02f }, yaw, -3); await Wait(1.4);
            double g = 0, c = 0; for (int i = 0; i < 40; i++) { await Frame(); g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp) / 40; c += (RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp) + RenderingServer.GetFrameSetupTimeCpu()) / 40; } sum += g; old += was;
            Say_($"{k,-14} yaw {yaw,4:0}: card {g,5:0.0} ms, was {was:0.0}; processor {c:0.0} ms, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draws, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000}k triangles; drawn: {string.Join(' ', Ark.I!.Drawn)}");
        }
        Say_($"all eight: {sum / 8:0.0} ms on average, was {old / 8:0.0}");
    }

    /// <summary>The ways the maps, the lamps and the door lines will show, with and without the crossing that is shut on the first walk.</summary>
    void Routes()
    {
        foreach (var (a, b, shut) in new[] { ("waking_pod", "glass_bridge", true), ("waking_pod", "glass_bridge", false), ("glass_bridge", "fibre_arch", false), ("glass_bridge", "gyroscope", false), ("switchgear", "cabin", false), ("glass_bridge", "lab_windows", false), ("glass_bridge", "hangar", false), ("cabin", "airlock", false), ("glass_bridge", "grove", false), ("lab_windows", "hangar", false) })
        { Ark.ClosedWays.Clear(); if (shut) Ark.ClosedWays.Add(("S1", "bridge_s1")); Say_($"{a} to {b}{(shut ? ", S1 crossing shut" : "")}: {string.Join(" > ", Ark.Route(a, b))}"); }
        Ark.ClosedWays.Clear(); Say_($"{Ark.Gates.Length} doors: {string.Join(", ", Ark.Gates.Select(g => g.A + "|" + g.B))}"); Say_($"no door between: {string.Join(", ", Ark.Map.SelectMany(s => s.Next.Where(n => string.CompareOrdinal(s.Key, n) < 0 && Ark.I!.Gate(s.Key, n) == null).Select(n => s.Key + "|" + n)))}");
    }

    // ------------------------------------------------ walking through ten doors
    static double Pipes() => new[] { Performance.Monitor.PipelineCompilationsCanvas, Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface, Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization }.Sum(m => Performance.GetMonitor(m));
    static readonly Dictionary<string, string[]> Ways = new()
    {
        ["grove"] = ["J1", "mind_archive", "fibre_arch", "J2", "gyroscope", "switchgear", "magnetic_spine", "J3", "bridge_p3", "P3", "grove"],
        ["hangar"] = ["glass_bridge", "approach", "J1", "bridge_s1", "S1", "fabrication", "scrap_recovery", "S2", "crawler_bay", "hangar"],
        ["cabin"] = ["J1", "bridge_p1", "P1", "cabin_passage", "airlock", "lab_windows", "P2", "seed_vault", "grove"],
        ["stern"] = ["J3", "fuel_tanks", "S3", "heat_exchange", "hangar", "crawler_bay", "S2", "core_s2", "J2", "core_p2", "P2", "lab_windows"],
    };
    static List<Vector3> Along(string key, Vector3 from)
    {
        var s = Ark.Map.First(x => x.Key == key); var xf = Ark.I!.Places[key].GlobalTransform; var l = new List<Vector3>();
        if (key == "glass_bridge") l.AddRange([s.At + new Vector3(1.2f, 0, -7), s.At + new Vector3(0.9f, 0, -3), s.At + new Vector3(0, 0, -0.6f)]); else if (Ark.I.Places[key].Mark("path") is { } p && p.Props.TryGetValue("pts", out var pts)) foreach (var q in pts.EnumerateArray()) l.Add(xf * new Vector3((float)q[0].GetDouble(), 0, (float)q[1].GetDouble())); else if (s.Id == "node") l.Add(s.At); else { l.Add(xf * Vector3.Zero); l.Add(xf * new Vector3(0, 0, s.Length)); }
        if (l.Count > 1 && l[^1].DistanceTo(from) < l[0].DistanceTo(from)) l.Reverse(); return l;
    }
    /// <summary>One door dim, leading the way, shut by the story and half open; then every line of res://views.txt: "x,y,z,pitch,yaw,fov name", in the ship's own space.</summary>
    async Task Pics()
    {
        Noah.I.CanMove = false; var cam = new Camera3D { Near = 0.03f, Far = 120000 }; cam.CullMask &= ~(uint)NoahBody.Seen; AddChild(cam); cam.AddChild(new BodyLamp());          // the camera stands inside his head
        async Task Stand(Vector3 at, float pitch, float yaw, float fov) { cam.Position = at; cam.RotationDegrees = new Vector3(pitch, yaw, 0); cam.Fov = fov; cam.ResetPhysicsInterpolation(); cam.MakeCurrent(); var floor = Path(at); if (Noah.I.GlobalPosition.DistanceTo(floor) > 0.3f) Noah.I.Place(floor, yaw, 0); await Wait(1.5); }
        async Task Take(string name) { if (DisplayServer.GetName() != "headless") { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{name}.jpg"); } Say_($"{name}   he is in {Ark.I!.Here} at {Noah.I.GlobalPosition:0.00}, drawn: {string.Join(' ', Ark.I.Drawn)}"); }
        if (Shot.I.Arg("doorpics") != "0")
        {
            Ark.I!.Goal = ""; foreach (var d in Door.All) { d.Auto = false; d.Want = false; } await Stand(new Vector3(26, 1.62f, -0.9f), -4, 180, 62); await Take("door_dim");
            Ark.ClosedWays.Add(("S1", "bridge_s1")); Ark.I!.Goal = "glass_bridge"; await Wait(1.2); for (int i = 0; i < 4; i++) { await Take($"door_run_{i + 1}"); await Wait(0.3); }
            await Stand(new Vector3(26.9f, 1.62f, 0), -4, 90, 62); await Take("door_shut"); Ark.ClosedWays.Clear(); Ark.I!.Goal = "";
            await Stand(new Vector3(26, 1.62f, -0.9f), -4, 180, 62); var g = Ark.I!.Gate("S1", "fabrication")!; g.Want = true; while (g.Open < 0.45f) await Frame(); await Take("door_half"); while (g.Open < 1) await Frame(); await Wait(0.4); await Take("door_open"); g.Want = false; foreach (var d in Door.All) d.Auto = true;
        }
        if (Godot.FileAccess.FileExists("res://views.txt")) foreach (var line in Godot.FileAccess.GetFileAsString("res://views.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        { var p = line.Split(' '); var v = p[0].Split(',').Select(x => (float)Shot.F(x)).ToArray(); if (v.Length < 6 || p.Length < 2) continue; await Stand(new Vector3(v[0], v[1], v[2]), v[3], v[4], v[5]); await Take(p[1]); }
        cam.QueueFree(); Noah.I.Eye.MakeCurrent(); await Wait(0.5);
    }

    /// <summary>The nearest place he can stand: the camera may hang at a window, he may not.</summary>
    static Vector3 Path(Vector3 at)
    {
        Vector3 best = at with { Y = at.Y > 5 ? 5.22f : 0.02f }; if (at.Y > 5) return best; float bd = float.MaxValue;
        foreach (var s in Ark.Map) { if (Ark.I!.Places[s.Key].Model == null || s.Id is "crown") continue; var l = s.Id == "glass_bridge" ? new List<Vector3> { s.At + new Vector3(0.9f, 0, -1.5f), s.At + new Vector3(0.9f, 0, -9), s.At + new Vector3(1.6f, 0, -16) } : s.Id == "waking_pod" ? new List<Vector3> { s.At + new Vector3(0, 0, -2) } : Along(s.Key, at); foreach (var q in l) { float d = new Vector2(q.X - at.X, q.Z - at.Z).Length(); if (d < bd) { bd = d; best = q + new Vector3(0, 0.02f, 0); } } }
        return best;
    }
    /// <summary>What the last round of the garbage collector was about.</summary>
    static string Heap(double ms) { if (ms < 1) return ""; var i = GC.GetGCMemoryInfo(GCKind.Any); return $" (generation {i.Generation}{(i.Concurrent ? ", side by side" : "")}: heap {i.HeapSizeBytes / 1e6:0} MB, {i.PromotedBytes / 1e6:0.0} MB kept, {i.PinnedObjectsCount} pinned, {i.FinalizationPendingCount} to finish, pauses {string.Join(" + ", i.PauseDurations.ToArray().Select(p => $"{p.TotalMilliseconds:0.0}"))} ms)"; }
    async Task Walk()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); var n = Noah.I; var way = Ways[Shot.I.Arg("way", "grove")].ToList();
        for (int round = 0; round < int.Parse(Shot.I.Arg("rounds", "2")); round++)
        {
            bool hurry = Shot.I.Arg("pace") != "walk"; if (round == 1) way.Reverse(); var start = (way[0] == "glass_bridge" ? Along(way[0], Vector3.Zero)[^1] : Ark.Map.First(x => x.Key == way[0]).At) + new Vector3(0, 0.02f, 0); if (round == 0) { n.Place(start, 180); await Wait(2.5); }
            var pts = new List<Vector3>(); var at = n.GlobalPosition; foreach (var k in way) { var seg = Along(k, at); if (k == way[^1]) seg = seg.Take(Math.Max(1, seg.Count / 6)).ToList(); if (round == 1 && k == way[0]) { int near = 0; for (int i = 1; i < seg.Count; i++) if (seg[i].DistanceTo(at) < seg[near].DistanceTo(at)) near = i; seg = seg.Skip(near + 1).ToList(); } pts.AddRange(seg); if (pts.Count > 0) at = pts[^1]; }
            var gates = way.Skip(1).Select((k, i) => Ark.I!.Gate(way[i], k)).OfType<Door>().ToList(); var worst = new Dictionary<Door, double>(); var open = new Dictionary<Door, float>(); var all = new List<double>(); var slows = new List<(double, string)>(); var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true); double pipe0 = Pipes(); var had = new List<string>(); double slow = 0; string slowAt = ""; float stood = 0, since = 0; var last = n.GlobalPosition; ulong t0 = Time.GetTicksUsec(), begun = t0; int i0 = 0; var side = gates.ToDictionary(g => g, g => Mathf.Sign(g.ToLocal(n.GlobalPosition).Z));
            // is somebody else using the card just now, then this would measure him: stand and wait for a quiet second, "--patience 60" seconds at most
            if (Shot.I.Arg("patience") is { Length: > 0 } pa) { ulong w0 = Time.GetTicksUsec(); double calm = 0, seen = 0; while (calm < 1 && (Time.GetTicksUsec() - w0) / 1e6 < Shot.F(pa)) { await Frame(); seen = RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp); calm = seen > 0 && seen < 16.5 ? calm + GetProcessDeltaTime() : 0; } Say_($"waited {(Time.GetTicksUsec() - w0) / 1e6:0.0} s for a quiet card, {(calm < 1 ? "in vain, " : "")}a frame costs it {seen:0.0} ms here"); t0 = begun = Time.GetTicksUsec(); }
            n.CanMove = true; n.DriveHurry = hurry; foreach (var g in gates) worst[g] = 0;
            // where a long frame goes: scripts (from the first _Process to the drawing), drawing, and the rest (physics, input, the wait for the card), and the pauses of the garbage collector
            ulong tp = t0, td = t0, te = t0, tq = t0; void P0() { tq = tp; tp = Time.GetTicksUsec(); } void P1() => td = Time.GetTicksUsec(); void P2() => te = Time.GetTicksUsec(); GetTree().ProcessFrame += P0; RenderingServer.FramePreDraw += P1; RenderingServer.FramePostDraw += P2; var litter = Shot.I.Arg("litter") != "" ? new Litter() : null; double gc = GC.GetTotalPauseDuration().TotalMilliseconds, gcAll = gc, gcMost = 0; int g2 = GC.CollectionCount(2), gcs = GC.CollectionCount(0); long eaten = GC.GetTotalAllocatedBytes(); double finish = 0;
            while (i0 < pts.Count)
            {
                await Frame(); ulong t = Time.GetTicksUsec(); double ms = (t - t0) / 1000.0; t0 = t; all.Add(ms); var pipes = Pipes(); if (ms > 20) slows.Add((ms, $"{ms,6:0.0} ms in {Ark.I!.Here} at {n.GlobalPosition:0.0}: engine set-up {RenderingServer.GetFrameSetupTimeCpu():0.0}, drawing cpu {RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp):0.0}, card {RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp):0.0}, revealing {Ark.I.Took:0.0}, pipelines made {pipes - pipe0}, scripts {(td - (double)tq) / 1000:0.0}, drawing {(te - (double)td) / 1000:0.0}, physics and waiting {(tp - (double)te) / 1000:0.0}, collector {GC.GetTotalPauseDuration().TotalMilliseconds - gc:0.0}{Heap(GC.GetTotalPauseDuration().TotalMilliseconds - gc)}, just drawn: {string.Join(' ', Ark.I.Drawn.Except(had))}")); { double q = GC.GetTotalPauseDuration().TotalMilliseconds - gc; if (q > 0.5) { gcMost = Math.Max(gcMost, q); finish = Math.Max(finish, GC.GetGCMemoryInfo(GCKind.Any).FinalizationPendingCount); } gc += q; } g2 = GC.CollectionCount(2); pipe0 = pipes; had = Ark.I!.Drawn.ToList(); if (ms > slow) { slow = ms; slowAt = $"{Ark.I!.Here} at {n.GlobalPosition:0.0}"; }
                var v = pts[i0] - n.GlobalPosition; v.Y = 0; var ahead = i0 + 1 < pts.Count ? (pts[i0 + 1] - pts[i0]) with { Y = 0 } : v; if (v.Length() < 0.36f || v.Length() < 1.2f && v.Dot(ahead) < 0) { i0++; continue; } float d = (float)GetProcessDeltaTime(); n.Look = new Vector2(Mathf.LerpAngle(n.Look.X, Mathf.Atan2(-v.X, -v.Z), 1 - Mathf.Exp(-d * 14)), -0.05f); n.Drive = new Vector2(0, -1);
                since += d; if (since > 0.5f) { if (n.GlobalPosition.DistanceTo(last) < 0.15f) stood += since; since = 0; last = n.GlobalPosition; } if (stood > 4) { Say_($"PROBLEM: he is stuck in {Ark.I!.Here} at {n.GlobalPosition:0.00}"); break; }
                foreach (var g in gates) { var p = g.ToLocal(n.GlobalPosition); if (Mathf.Abs(p.Z) < 4.5f && Mathf.Abs(p.X) < 3 && Mathf.Abs(p.Y) < 2) worst[g] = Math.Max(worst[g], ms); int s = Mathf.Sign(p.Z); if (s != side[g] && s != 0 && Mathf.Abs(p.X) < 1.5f) { side[g] = s; open[g] = g.Open; } }
            }
            GetTree().ProcessFrame -= P0; RenderingServer.FramePreDraw -= P1; RenderingServer.FramePostDraw -= P2; n.Drive = null; n.DriveHurry = false; all.Sort(); double sum = all.Sum();
            Say_($"{(hurry ? "hurrying" : "walking")} {way[0]} to {way[^1]}: {(Time.GetTicksUsec() - begun) / 1e6:0} s, {all.Count} frames, {all.Count / (sum / 1000):0} a second, middle {all[all.Count / 2]:0.0} ms, slowest in a hundred {all[(int)(all.Count * 0.99)]:0.0} ms, longest {slow:0.0} ms in {slowAt}, stood still {stood:0.0} s");
            Say_($"   garbage: {(GC.GetTotalAllocatedBytes() - eaten) / 1e6 / (sum / 1000):0.0} MB a second, collected {GC.CollectionCount(0) - gcs} times, {gc - gcAll:0} ms in all, longest pause {gcMost:0.0} ms, at most {finish:0} things to finish at once");
            if (litter != null) { litter.Dispose(); Say_($"   things of the engine that wait to be swept up, by kind: " + string.Join(", ", Things().OrderByDescending(x => x.Value).Take(16).Select(x => $"{x.Key} {x.Value}"))); Say_($"   what it was, in KB a hundred frames: " + string.Join(", ", litter.Of.OrderByDescending(x => x.Value).Take(24).Select(x => $"{x.Key.Replace("System.", "")} {x.Value / 1024.0 / all.Count * 100:0}"))); }
            foreach (var (_, w) in slows.OrderByDescending(x => x.Item1).Take(14)) Say_("   " + w);
            foreach (var g in gates) Say_($"   door {g.Way.A} | {g.Way.B}: longest frame near it {worst[g]:0.0} ms, open {open.GetValueOrDefault(g, -1):0.00} as he went through{(open.GetValueOrDefault(g, -1) < 0.98f ? "   PROBLEM" : "")}");
        }
    }

    /// <summary>Every engine object that C# holds or has let go of since the last round of the collector, counted by kind.</summary>
    static Dictionary<string, int> Things()
    {
        var n = new Dictionary<string, int>(); if (typeof(GodotObject).Assembly.GetType("Godot.DisposablesTracker") is not { } t) return n;
        foreach (var f in t.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)) if (f.GetValue(null) is System.Collections.IDictionary d) foreach (var k in d.Keys) { var a = new object?[] { null }; if (k.GetType().GetMethod("TryGetTarget")?.Invoke(k, a) is true && a[0] is { } o) { var name = o.GetType().Name; n[name] = n.GetValueOrDefault(name) + 1; } else n["gone"] = n.GetValueOrDefault("gone") + 1; }
        return n;
    }
    /// <summary>"--litter 1": which kinds of things the scripts make and throw away. The runtime tells at every hundred kilobytes what it was just making, so this is a sample.</summary>
    sealed class Litter : System.Diagnostics.Tracing.EventListener
    {
        public readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> Of = new();
        protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource s) { if (s.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(s, System.Diagnostics.Tracing.EventLevel.Verbose, (System.Diagnostics.Tracing.EventKeywords)1); }
        protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs e)
        {
            if (e.EventName?.StartsWith("GCAllocationTick") != true || e.PayloadNames is not { } n || e.Payload is not { } p) return; int t = n.IndexOf("TypeName"), a = n.IndexOf("AllocationAmount64"); if (t < 0 || a < 0) return;
            long size = Convert.ToInt64(p[a]); Of.AddOrUpdate(p[t]?.ToString() ?? "?", size, (_, was) => was + size);
        }
    }

    /// <summary>Each script that runs in every frame is called fifty times on the spot. What it leaves for the garbage collector is counted, and so are the engine's own things that it makes.</summary>
    async Task Waste()
    {
        foreach (var k in Shot.I.Arg("where", "hangar,J1,glass_bridge").Split(','))
        {
            var s = Ark.Map.First(x => x.Key == k); var at = s.Id == "node" ? s.At : k == "glass_bridge" ? s.At + new Vector3(0.9f, 0, -9) : Along(k, s.At) is { Count: > 0 } l ? l[l.Count / 2] : s.At; Noah.I.Place(at with { Y = 0.02f }, 180, -3); await Wait(1.5); var sum = new Dictionary<string, (long Bytes, double Us, int N)>(); var own = typeof(ShellTest).Assembly; const int Times = 50;
            void Try(Node n)
            {
                if (n != this && n.GetType().Assembly == own && n.CanProcess() && IsInstanceValid(n)) foreach (var (what, on) in new[] { ("_Process", n.IsProcessing()), ("_PhysicsProcess", n.IsPhysicsProcessing() && n is not Noah) })
                {
                    if (!on || n.GetType().GetMethod(what)?.DeclaringType?.Assembly != own) continue; bool frame = what == "_Process"; if (frame) n._Process(1 / 60.0); else n._PhysicsProcess(1 / 60.0);
                    long a = GC.GetAllocatedBytesForCurrentThread(), t = System.Diagnostics.Stopwatch.GetTimestamp(); for (int i = 0; i < Times; i++) if (frame) n._Process(1 / 60.0); else n._PhysicsProcess(1 / 60.0);
                    double us = (System.Diagnostics.Stopwatch.GetTimestamp() - t) * 1e6 / System.Diagnostics.Stopwatch.Frequency / Times; long b = (GC.GetAllocatedBytesForCurrentThread() - a) / Times; var name = n.GetType().Name + (frame ? "" : " (physics)"); var had = sum.GetValueOrDefault(name); sum[name] = (had.Bytes + b, had.Us + us, had.N + 1);
                }
                foreach (var c in n.GetChildren()) Try(c);
            }
            Try(GetTree().Root); Say_($"{k}: {sum.Values.Sum(x => x.Bytes)} bytes a frame, {sum.Values.Sum(x => x.Us) / 1000:0.00} ms");
            Say_("   garbage: " + string.Join(", ", sum.Where(x => x.Value.Bytes > 0).OrderByDescending(x => x.Value.Bytes).Take(24).Select(x => $"{x.Key} {x.Value.Bytes}{(x.Value.N > 1 ? $" in {x.Value.N}" : "")}"))); Say_("   time in microseconds: " + string.Join(", ", sum.OrderByDescending(x => x.Value.Us).Take(16).Select(x => $"{x.Key} {x.Value.Us:0}{(x.Value.N > 1 ? $" in {x.Value.N}" : "")}")));
        }
    }

    // ------------------------------------------------ holes
    const int Px = 160; static readonly Vector3[] Faces = { new(0, 0, 0), new(0, 90, 0), new(0, 180, 0), new(0, -90, 0), new(90, 0, 0), new(-90, 0, 0) };
    static readonly string[] Inner = { "glass_fibres", "mv_glass_lift", "mv_pod_glass", "hull_glass" };
    async Task Leaks(bool doors)
    {
        // nothing outside but one flat colour, and windows painted blue
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(1, 0, 1), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0, 0.3f, 0), AmbientLightEnergy = 0.4f, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Linear };
        foreach (var c in ArkScene.I!.GetChildren()) if (c is SpaceView or Exterior or CrawlerLife) { ((Node3D)c).Visible = false; ((Node)c).ProcessMode = ProcessModeEnum.Disabled; }
        var blue = new StandardMaterial3D { AlbedoColor = new Color(0, 0.1f, 1), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; int panes = 0;
        void Paint(Node q) { if (q is MeshInstance3D m && m.Mesh != null && !Inner.Any(x => m.Name.ToString().StartsWith(x))) for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) if ((m.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "").StartsWith("glass")) { m.SetSurfaceOverrideMaterial(i, blue); panes++; } foreach (var c in q.GetChildren()) Paint(c); }
        foreach (var m in Ark.I!.Places.Values) Paint(m); Say_($"{panes} panes painted"); foreach (var d in Door.All) { d.Auto = false; d.Want = false; }
        var views = new List<(SubViewport V, Camera3D C)>(); foreach (var f in Faces) { var v = new SubViewport { Size = new Vector2I(Px, Px), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, OwnWorld3D = false, World3D = GetWorld3D(), Msaa3D = Viewport.Msaa.Disabled, PositionalShadowAtlasSize = 0 }; AddChild(v); var c = new Camera3D { Fov = 90, Near = 0.03f, Far = 600, Environment = env, RotationDegrees = f }; v.AddChild(c); c.MakeCurrent(); views.Add((v, c)); }
        GetViewport().Disable3D = true; Noah.I.CanMove = false; int stands = 0, leaking = 0; double share = 0; var worst = new List<(double s, string where, string pic)>(); var only = Shot.I.Arg("where").Split(',', StringSplitOptions.RemoveEmptyEntries);
        async Task<double> Look(Vector3 at, string name)
        {
            foreach (var (_, c) in views) c.GlobalPosition = at; for (int i = 0; i < 3; i++) await Frame(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); double w = 0; double big = 0; Image? bad = null;
            foreach (var (v, _) in views)
            {
                var img = v.GetTexture().GetImage(); img.Convert(Image.Format.Rgb8); var px = img.GetData(); double sum = 0;
                for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++) { int k = (y * Px + x) * 3; if (px[k] < 245 || px[k + 1] > 12 || px[k + 2] < 245) continue; double a = (x + 0.5) / Px * 2 - 1, b = (y + 0.5) / Px * 2 - 1; sum += 1 / Math.Pow(1 + a * a + b * b, 1.5); }   // a pixel's part of the whole view
                w += sum; if (sum > big) { big = sum; bad = img; }
            }
            w *= 4.0 / (Px * Px) / (4 * Math.PI); stands++; share += w; if (w > 0) { leaking++; string f = $"leak_{name}".Replace('|', '_'); if (bad != null && w > 0.0002) { worst.Add((w, $"{name} at {at:0.00}", f)); if (worst.Count(q => q.where.StartsWith(name.Split(' ')[0])) <= 2) bad.SavePng(ProjectSettings.GlobalizePath($"res://captures/{f}.png")); } } return w;
        }
        foreach (var s in Ark.Map)
        {
            if (only.Length > 0 && !only.Contains(s.Key) || Ark.I.Places[s.Key].Model == null) continue; var pts = new List<Vector3>(); var m = Ark.I.Places[s.Key]; int n0 = stands, l0 = leaking; double w0 = share, top = 0;
            if (doors) { foreach (var g in Ark.Gates.Where(g => g.A == s.Key)) if (Ark.I.Gate(g.A, g.B) is { } d) { Noah.I.Place(g.At * new Vector3(0, 0.02f, -0.8f), 0); for (int i = 0; i < 6; i++) await Frame(); d.Want = true; while (d.Open < 1) await Frame(); foreach (float z in new[] { -1.4f, -0.5f, 0f, 0.5f, 1.4f }) top = Math.Max(top, await Look(g.At * new Vector3(0, NoahBody.EyeHeight, z), $"{g.A}|{g.B}")); d.Want = false; while (d.Open > 0) await Frame(); } if (stands == n0) continue; }
            else
            {
                if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var q)) { float run = 1; Vector3? was = null; foreach (var a in q.EnumerateArray()) { var v = m.GlobalTransform * new Vector3((float)a[0].GetDouble(), 0, (float)a[1].GetDouble()); run += was is { } wv ? v.DistanceTo(wv) : 0; was = v; if (run >= 1) { run = 0; pts.Add(v); } } }
                else if (s.Id == "node") { pts.Add(s.At); foreach (var g in Ark.Gates.Where(g => g.A == s.Key || g.B == s.Key)) pts.Add(s.At.Lerp(g.At.Origin, 0.75f)); } else if (s.Id == "glass_bridge") for (float z = -0.7f; z > -26; z -= 3) pts.Add(s.At + new Vector3(0, 0, z)); else if (s.Id == "cabin") { foreach (var a in new[] { new Vector2(-2.6f, 7), new(-3.8f, 6.6f), new(-5.2f, 6.4f), new(-6.2f, 7) }) pts.Add(m.GlobalTransform * new Vector3(a.X, 0, a.Y)); } else if (s.Id == "waking_pod") for (float z = -0.5f; z > -3.6f; z -= 1) pts.Add(s.At + new Vector3(0, 0, z)); else if (s.Id == "crown") { pts.Add(s.At + new Vector3(0.35f, 0, 0)); pts.Add(s.At + new Vector3(0, 0, 1.4f)); } else for (float z = 0.5f; z < s.Length; z++) pts.Add(m.GlobalTransform * new Vector3(0, 0, z));
                pts.RemoveAll(v => Ark.Gates.Any(g => { var q = g.At.AffineInverse() * v; return Mathf.Abs(q.Z) < 0.45f && Mathf.Abs(q.X) < 1.2f && Mathf.Abs(q.Y) < 2; }));          // nobody stands in a shut door
                foreach (var v in pts) { Noah.I.Place(v + new Vector3(0, 0.02f, 0), 0); top = Math.Max(top, await Look(v + new Vector3(0, NoahBody.EyeHeight, 0), $"{s.Key} {pts.IndexOf(v)}")); }
            }
            Say_($"{s.Key,-16} stands {stands - n0,3}  leaking {leaking - l0,3}  open space {(share - w0) / Math.Max(1, stands - n0) * 100,7:0.000}%  worst {top * 100,6:0.00}%");
        }
        Say_($"{"ALL",-16} stands {stands,3}  leaking {leaking,3}  open space {share / Math.Max(1, stands) * 100,7:0.000}%"); foreach (var (w, where, pic) in worst.OrderByDescending(x => x.s).Take(12)) Say_($"   {w * 100:0.00}%  {where}  {pic}.png");
    }
}

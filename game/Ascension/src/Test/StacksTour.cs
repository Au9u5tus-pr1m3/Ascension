using Godot;

namespace Ascension;

/// <summary>
/// A walk through the hollows in the real ship, doors and all: -- --gpu --scene scenes/test_stacktour.tscn --stage Cruise --views tour [--do pic+walk_p+walk_s+room_p+room_s+edge_stacks_p+edge_core_p2+speed+wells]
/// walk_x goes from the core crossing through the Stacks to the hull crossing and checks the floor under him all the way, sits on the bench, and looks at him from the side on the stairs.
/// room_x sits down in the viewing room and puts his eye to the telescope. edge_place runs him at the rails. roam_place lets him wander at random for --secs (240) seconds; edge_ and roam_ need no picture (--headless --fixed-fps 60). speed measures every stop of the hollows with the real lights on. wells looks out of every round window. Notes go to captures/tour.log. No key pressed by whoever uses the PC reaches it.
/// </summary>
public partial class StacksTour : Node3D
{
    readonly System.Text.StringBuilder _b = new(); Camera3D _side = null!;
    void Note(string s) { _b.AppendLine(s); Shot.I.Log(s); try { File.WriteAllText(ProjectSettings.GlobalizePath("res://captures/tour.log"), _b.ToString()); } catch { } }
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { var t = Time.GetTicksMsec(); while ((Time.GetTicksMsec() - t) / 1000.0 < s) await Frame(); }
    static readonly bool Blind = DisplayServer.GetName() == "headless";
    async Task Grab(string name) { if (Blind) return; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{name}.jpg"); }

    public override void _Ready() { foreach (var a in InputMap.GetActions()) InputMap.ActionEraseEvents(a); AddChild(_side = new Camera3D { Fov = 50, Near = 0.05f, Far = 60000 }); AddChild(Keep.Load<PackedScene>("res://scenes/ark.tscn").Instantiate()); _ = Go(); }
    async Task Go()
    {
        try
        {
            while (Ark.I is not { Here: not "" }) await Frame(); await Wait(4); Say.I.Clear(); Noah.I.CanUse = true;
            foreach (var what in Shot.I.Arg("do", "walk_p+walk_s+room_p+room_s").Split('+')) switch (what) { case "walk_p": await Walk(true); break; case "walk_s": await Walk(false); break; case "room_p": await Room(true); break; case "room_s": await Room(false); break; case "pic": await Picture(); break; case "speed": await Speed(); break; case "wells": await Wells(); break; case "cabin": await Cabin(); break; default: if (what.StartsWith("edge_")) await Edges(what[5..]); else if (what.StartsWith("roam_")) await Roam(what[5..]); break; }
        }
        catch (Exception e) { Note($"PROBLEM: {e}"); }
        Note("TOUR DONE"); Shot.I.SaveLog("res://captures/views.png"); GetTree().Quit();
    }

    /// <summary>Praj's own picture of this place, with Noah in it: on the stairs, looking up along the bridge.</summary>
    async Task Picture()
    {
        var n = Noah.I; n.Place(new Vector3(-12.72f, -1.35f, 19.55f), 210, -2); n.CanMove = true; await Wait(3); Hud.I.Visible = false; if (MiniMap.I is { } map) map.Off = true; n.Body.Whole = true; n.Drive = new Vector2(0, -1); double t = 0; int k = 0;
        while (k < 5) { await Frame(); t += GetProcessDeltaTime(); if (t < 0.34 + k * 0.13) continue; var f = n.GlobalPosition; _side.Fov = 40; _side.GlobalPosition = f + new Vector3(-1.56f, 1.18f, -2.70f); _side.RotationDegrees = new Vector3(-1, 199, 0); _side.MakeCurrent(); await Frame(); await Grab($"tp_pic{k}"); k++; }
        n.Drive = null; _side.Fov = 50; await Wait(0.6); _side.GlobalPosition = new Vector3(-16.2f, -1.35f, 13.4f); _side.LookAt(n.GlobalPosition + new Vector3(1.2f, 1.6f, 1)); await Wait(0.3); await Grab("tp_pic5"); n.Body.Whole = false; n.Eye.MakeCurrent(); Hud.I.Visible = true; if (MiniMap.I is { } m2) m2.Off = false; Note($"picture taken, body {(NoahBody.Real ? "shown" : "not shown yet")}");
    }

    /// <summary>From the side, two and a half metres off, with his head on.</summary>
    async Task From(Vector3 off, string name)
    {
        var n = Noah.I; bool was = n.Body.Whole; n.Body.Whole = true; for (int i = 0; i < 3; i++) { var at = n.GlobalPosition; _side.GlobalPosition = at + off; _side.LookAt(at + new Vector3(0, 0.75f, 0)); _side.MakeCurrent(); await Frame(); } await Grab(name); n.Body.Whole = was; n.Eye.MakeCurrent();
    }

    async Task Walk(bool port)
    {
        string walk = port ? "stacks_p" : "stacks_s", core = port ? "core_p2" : "core_s2", hull = port ? "bridge_p1" : "bridge_s1", tag = port ? "tp" : "ts"; float sx = port ? -1 : 1; var n = Noah.I; var m = Ark.I!.Places[walk]; var xf = m.GlobalTransform;
        var p = m.Mark("path")!; var pts = p.Props["pts"].EnumerateArray().Select(q => new Vector2((float)q[0].GetDouble(), (float)q[1].GetDouble())).ToArray(); var ys = p.Props["ys"].EnumerateArray().Select(q => (float)q.GetDouble()).ToArray();
        var way = pts.Select((q, i) => xf * new Vector3(q.X, ys[i], q.Y)).ToList(); if (port) way.Reverse();          // from amidships forward, on either side
        var all = new List<Vector3> { new(sx * 5, 0, 48), new(sx * 9, 0, 48), new(sx * 12.8f, 0, 48) }; all.AddRange(way); all.AddRange(new Vector3[] { new(sx * 13, 0, 0.3f), new(sx * 17, 0, 0), new(sx * 21, 0, 0), new(sx * 25.6f, 0, 0) });
        n.Place(new Vector3(sx * 3.4f, 0.02f, 48), port ? 90 : -90); await Wait(2.5); Note($"--- {walk}: {all.Count} points"); n.CanMove = true; n.DriveHurry = false;
        int at = 0, falls = 0, shots = 0; float worst = 0; double still = 0, t = 0; bool sat = false; string here = ""; var land = m.At("use_bench").Origin; var seen = new HashSet<string>(); double ms = 0; int fr = 0; var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true);
        while (at < all.Count)
        {
            await Frame(); double d = GetProcessDeltaTime(); t += d; ms += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp); fr++; if (Ark.I.Here != here) { Note($"{t,6:0.0}s in {Ark.I.Here,-10} at {n.GlobalPosition:0.0}  (card {ms / Math.Max(1, fr):0.0} ms in {here})"); here = Ark.I.Here; ms = 0; fr = 0; }
            var v = all[at] - n.GlobalPosition; v.Y = 0; var next = at + 1 < all.Count ? (all[at + 1] - all[at]) with { Y = 0 } : v; if (v.Length() < 0.30f || v.Length() < 1.0f && v.Dot(next) < 0) { at++; still = 0; continue; }
            n.Look = new Vector2(Mathf.LerpAngle(n.Look.X, Mathf.Atan2(-v.X, -v.Z), 1 - Mathf.Exp(-(float)d * 6)), -0.10f); n.Drive = new Vector2(0, -1);
            // the floor he should be on, from the line of the walk
            var l = xf.AffineInverse() * n.GlobalPosition; if (l.Z > 0.3f && l.Z < 43.7f && Mathf.Abs(l.X) < 5) { float want = Floor(pts, ys, new Vector2(l.X, l.Z)), off = l.Y - want; if (Mathf.Abs(off) > Mathf.Abs(worst)) worst = off; if (Mathf.Abs(off) > 0.30f && falls++ < 4) Note($"PROBLEM: {off:0.00} m off the floor at {l:0.00}"); }
            if (n.GlobalPosition.Y < -6) { Note($"PROBLEM: he fell at {all[at]:0.0}"); break; }
            var vel = n.Velocity with { Y = 0 }; still = vel.Length() < 0.25f ? still + d : 0; if (still > 3.5) { Note($"PROBLEM: stuck at {n.GlobalPosition:0.00}, local {l:0.00}, on the way to {all[at]:0.0}"); break; }
            // pictures on the way
            async Task Once(string k, bool when, Func<Task> f) { if (when && seen.Add(k)) { shots++; await f(); } }
            float z = l.Z, side = port ? 1 : -1; await Once("cross", Mathf.Abs(n.GlobalPosition.X) > 11.6f && at < 4, () => Grab(tag + "_cross")); await Once("bridge", z is > 30 and < 31, () => Grab(tag + "_bridge")); await Once("late", z is > 21.8f and < 22.6f, () => Grab(tag + "_head"));
            await Once("up_eye", z is > 16.6f and < 17.2f, () => Grab(tag + "_steps")); await Once("up", z is > 17.4f and < 18.2f, () => From(xf.Basis * new Vector3(-1.9f, 0.5f, 1.7f), tag + "_side")); await Once("low", z is > 3.2f and < 4.2f, () => From(xf.Basis * new Vector3(2.4f, 0.4f, 0.5f), tag + "_side2")); await Once("first", z is > 1.9f and < 2.6f, () => Grab(tag + "_down"));
            if (!sat && new Vector2(n.GlobalPosition.X - land.X, n.GlobalPosition.Z - land.Z).Length() < 1.9f && Mathf.Abs(n.GlobalPosition.Y - land.Y) < 0.3f) { sat = true; n.Drive = Vector2.Zero; await Sit((m as StackWalk)!.Seat, tag); }
        }
        n.Drive = null; Note($"{walk}: {t:0.0} s, furthest from the floor {worst:0.00} m, {falls} frames far off, ended at {n.GlobalPosition:0.0} in {Ark.I.Here}");
    }
    static float Floor(Vector2[] p, float[] y, Vector2 at) { float best = 1e9f, h = 0; for (int i = 1; i < p.Length; i++) { var d = p[i] - p[i - 1]; float k = Mathf.Clamp((at - p[i - 1]).Dot(d) / Mathf.Max(1e-6f, d.LengthSquared()), 0, 1), r = at.DistanceTo(p[i - 1] + d * k); if (r < best) { best = r; h = Mathf.Lerp(y[i - 1], y[i], k); } } return h; }

    /// <summary>Every round window of the outer junctions, from where one stands to look out: straight, and from one side.</summary>
    async Task Wells()
    {
        var n = Noah.I; n.CanMove = false; Hud.I.Visible = false; if (MiniMap.I is { } map) map.Off = true;
        foreach (var (key, name, at, yaw) in new[] { ("P1", "w_p1w", new Vector3(-0.75f, 0, 0.05f), 90f), ("P1", "w_p1w2", new Vector3(-1.2f, 0, 0.55f), 62f), ("P1", "w_p1n", new Vector3(0, 0, -0.75f), 0f), ("P3", "w_p3w", new Vector3(-0.75f, 0, 0), 90f), ("P3", "w_p3w2", new Vector3(-1.2f, 0, -0.55f), 118f), ("P3", "w_p3s", new Vector3(0, 0, 0.75f), 180f), ("S1", "w_s1e", new Vector3(0.75f, 0, 0), -90f), ("S1", "w_s1e2", new Vector3(1.2f, 0, 0.55f), -62f), ("S3", "w_s3e", new Vector3(0.75f, 0, 0), -90f), ("S3", "w_s3s", new Vector3(0, 0, 0.75f), 180f) })
        {
            var s = Ark.Map.First(x => x.Key == key); n.Place(s.At + at + new Vector3(0, 0.03f, 0), yaw, -9); await Wait(1.7); await Grab(name); Note($"{name}: {Ark.I!.Here}, wells drawn: {string.Join(' ', Stacks.I?.GetChildren().OfType<Node3D>().Where(x => x.Visible).Select(x => x.Name.ToString()) ?? [])}");
        }
        Hud.I.Visible = true; if (MiniMap.I is { } m2) m2.Off = false; n.CanMove = true;
    }

    /// <summary>His room, only to see that what moves in there is lit like everything round it (the hollows once shared a drawing layer with it).</summary>
    async Task Cabin()
    {
        var n = Noah.I; var o = Ark.Map.First(x => x.Key == "cabin").At; n.Place(o + new Vector3(-4.30f, 0.03f, 7.15f), 111, -14); await Wait(4); await Grab("cb_chair"); n.Place(o + new Vector3(-2.60f, 0.03f, 6.4f), 104, -6); await Wait(2.5); await Grab("cb_room"); Note($"cabin: {Ark.I!.Here}, Sun leaves out {~SpaceView.I!.Sun.LightCullMask & 0xFFFFF:X}");
    }

    /// <summary>Real time from one picture to the next with nothing holding it back, everything lit, turning right round at several places in each stop of the hollows.</summary>
    async Task Speed()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); int cap = Engine.MaxFps; Engine.MaxFps = 0; var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true); var n = Noah.I; n.CanMove = false; Hud.I.Visible = true;
        Note($"--- speed at {GetWindow().Size}, {Gfx.Quality}, scale {GetViewport().Scaling3DScale:0.00}, on {RenderingServer.GetVideoAdapterName()}"); var slow = new List<(double Ms, string What)>();
        foreach (var key in Shot.I.Arg("where", "core_p2,core_s2,stacks_p,stacks_s,bridge_p1,bridge_s1,bridge_p3,gallery_p,gallery_s,P1,P3,S1,S3").Split(','))
        {
            var s = Ark.Map.First(x => x.Key == key); var m = Ark.I!.Places[key]; var pts = new List<Vector3>();
            if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var v)) { var l = v.EnumerateArray().Select(q => new Vector2((float)q[0].GetDouble(), (float)q[1].GetDouble())).ToArray(); var ys = p.Props.TryGetValue("ys", out var h) ? h.EnumerateArray().Select(q => (float)q.GetDouble()).ToArray() : new float[l.Length]; foreach (var q in key.StartsWith("stacks") ? new[] { 0.03f, 0.32f, 0.52f, 0.94f } : key.StartsWith("gallery") ? [0.9f] : new[] { 0.12f, 0.5f }) { int i = Mathf.Clamp((int)(q * l.Length), 0, l.Length - 1); pts.Add(m.GlobalTransform * new Vector3(l[i].X, ys[i] + 0.03f, l[i].Y)); } }
            else if (s.Id == "node") pts.Add(s.At + new Vector3(0, 0.03f, 0)); else { pts.Add(m.GlobalTransform * new Vector3(0, 0.03f, s.Length * 0.12f)); pts.Add(m.GlobalTransform * new Vector3(0, 0.03f, s.Length * 0.5f)); }
            double sum = 0, worst = 0, card = 0, cpu = 0; int k = 0; string where = "";
            foreach (var at in pts)
            {
                n.Place(at, 0, -4); await Wait(1.3);
                for (int yaw = 0; yaw < 360; yaw += 45)
                {
                    n.Look = new Vector2(Mathf.DegToRad(yaw), -0.07f); await Wait(0.12); ulong t0 = Time.GetTicksUsec(); double g = 0, c = 0; const int N = 24; for (int i = 0; i < N; i++) { await Frame(); g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp) / N; c += (RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp) + RenderingServer.GetFrameSetupTimeCpu()) / N; }
                    double ms = (Time.GetTicksUsec() - t0) / 1000.0 / N; sum += ms; k++; if (ms > worst) { worst = ms; card = g; cpu = c; where = $"{at:0.0} yaw {yaw}, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draws, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000}k triangles"; }
                }
            }
            Note($"{key,-10} {1000 * k / sum,5:0} a second on average, {1000 / worst,5:0} at worst ({worst:0.0} ms: card {card:0.0}, drawing on the processor {cpu:0.0}) at {where}");
        }
        Engine.MaxFps = cap; n.CanMove = true;
    }

    /// <summary>He runs at the rails from everywhere along the way, in four directions, and must not get over, under or through them.</summary>
    async Task Edges(string key)
    {
        var n = Noah.I; var m = Ark.I!.Places[key]; var xf = m.GlobalTransform; if (m.Mark("path") is not { } p) { Note($"PROBLEM: {key} has no path"); return; } var pts = p.Props["pts"].EnumerateArray().Select(q => new Vector2((float)q[0].GetDouble(), (float)q[1].GetDouble())).ToArray(); var ys = p.Props.TryGetValue("ys", out var h) ? h.EnumerateArray().Select(q => (float)q.GetDouble()).ToArray() : new float[pts.Length];
        n.Place(xf * new Vector3(pts[0].X, ys[0] + 0.03f, pts[0].Y), 0); await Wait(2); n.CanMove = true; n.DriveHurry = true; float run = 9, lowest = 0, widest = 0; int tries = 0, bad = 0;
        for (int i = 0; i < pts.Length; i++)
        {
            if (i > 0) run += pts[i].DistanceTo(pts[i - 1]); if (run < 1.9f && i < pts.Length - 1) continue; run = 0;
            for (int k = 0; k < 4; k++)
            {
                n.Place(xf * new Vector3(pts[i].X, ys[i] + 0.03f, pts[i].Y), 45 + k * 90); n.Drive = new Vector2(0, -1); double t = 0; while (t < 0.75) { await Frame(); t += GetProcessDeltaTime(); } tries++; var l = xf.AffineInverse() * n.GlobalPosition;
                float near = pts.Select((q, j) => j == 0 ? q.DistanceTo(new Vector2(l.X, l.Z)) : Off(pts[j - 1], q, new Vector2(l.X, l.Z))).Min(), fall = l.Y - Floor(pts, ys, new Vector2(l.X, l.Z)); widest = Mathf.Max(widest, near); lowest = Mathf.Min(lowest, fall); if (fall < -0.45f || n.Airborne) { bad++; Note($"PROBLEM: from {pts[i]:0.0} towards {45 + k * 90} he is at {l:0.00}, {fall:0.00} m off the floor"); }
            }
        }
        n.Drive = null; n.DriveHurry = false; Note($"edges of {key}: {tries} runs at the rails, {bad} got through; lowest {lowest:0.00} m, widest {widest:0.0} m from the line");
    }
    /// <summary>Wanders about one stop at random, as somebody does who tries everything: he must never fall, hang fast or come out through a wall. Needs no picture (--headless --fixed-fps 60).</summary>
    async Task Roam(string key)
    {
        double secs = double.Parse(Shot.I.Arg("secs", "240"), System.Globalization.CultureInfo.InvariantCulture); var n = Noah.I; var m = Ark.I!.Places[key]; var xf = m.GlobalTransform; var inv = xf.AffineInverse(); if (m.Mark("path") is not { } p) { Note($"PROBLEM: {key} has no path"); return; }
        var pts = p.Props["pts"].EnumerateArray().Select(q => new Vector2((float)q[0].GetDouble(), (float)q[1].GetDouble())).ToArray(); var ys = p.Props.TryGetValue("ys", out var h) ? h.EnumerateArray().Select(q => (float)q.GetDouble()).ToArray() : new float[pts.Length]; var rng = new Random(7);
        void Back() { int i = rng.Next(pts.Length); n.Place(xf * new Vector3(pts[i].X, ys[i] + 0.03f, pts[i].Y), rng.Next(360)); }
        Back(); await Wait(1); n.CanMove = true; double t = 0, leg = 0, held = 0; int legs = 0, fell = 0, hung = 0, away = 0; var cells = new HashSet<(int, int)>(); var spot = n.GlobalPosition; float lowest = 0, highest = 0;
        while (t < secs)
        {
            await Frame(); double d = GetProcessDeltaTime(); t += d; leg -= d; var l = inv * n.GlobalPosition;
            if (leg <= 0) { legs++; leg = 0.3 + rng.NextDouble() * 2.2; n.Look = new Vector2((float)(rng.NextDouble() * Math.Tau), -0.1f); n.Drive = new Vector2((float)(rng.NextDouble() - 0.5) * 1.4f, -1); n.DriveHurry = rng.NextDouble() < 0.6; }
            if (Ark.I.Here != key) { away++; Back(); held = 0; spot = n.GlobalPosition; continue; }
            cells.Add((Mathf.FloorToInt(l.X * 2), Mathf.FloorToInt(l.Z * 2))); float off = l.Y - Floor(pts, ys, new Vector2(l.X, l.Z)); lowest = Mathf.Min(lowest, off); highest = Mathf.Max(highest, off);
            if (off < -0.6f || l.Y < ys.Min() - 0.6f) { if (fell++ < 6) Note($"PROBLEM: {key}: fell at {l:0.00}, {off:0.00} m off the floor"); Back(); held = 0; spot = n.GlobalPosition; continue; }
            if (n.GlobalPosition.DistanceTo(spot) > 0.12f) { spot = n.GlobalPosition; held = 0; } else if ((held += d) > 8) { if (hung++ < 6) Note($"PROBLEM: {key}: cannot get away from {l:0.00}"); Back(); held = 0; spot = n.GlobalPosition; }
        }
        n.Drive = null; n.DriveHurry = false; Note($"roamed {key}: {t:0} s, {legs} legs, over {cells.Count * 0.25f:0} square metres, out by a door {away} times; fell {fell}, hung {hung}; {lowest:0.00} to {highest:0.00} m from the line of the floor");
    }
    static float Off(Vector2 a, Vector2 b, Vector2 at) { var d = b - a; float k = Mathf.Clamp((at - a).Dot(d) / Mathf.Max(1e-6f, d.LengthSquared()), 0, 1); return at.DistanceTo(a + d * k); }

    async Task Sit(Bench b, string tag)
    {
        var n = Noah.I; await Wait(0.4); b.Sit(); await Wait(2.6); Note($"seat: {(b.Active ? "sits" : "PROBLEM: does not sit")}, body {n.Body.Stance} settled {n.Body.Settled}"); await Grab(tag + "_seat");
        var at = n.Body.Head.Origin; n.Body.Whole = true; var side = b.ViewAt.Basis.X; _side.GlobalPosition = b.ViewAt.Origin + side * 1.5f + b.ViewAt.Basis.Z * -0.9f + Vector3.Up * 0.1f; _side.LookAt(b.ViewAt.Origin + Vector3.Down * 0.45f); _side.MakeCurrent(); await Wait(0.2); await Grab(tag + "_seat2"); n.Body.Whole = false; n.Eye.MakeCurrent();
        b.Close(); await Wait(2.0); Note($"up again: {(n.HasControl ? "yes" : "PROBLEM: no control")}, stands at {n.GlobalPosition:0.00}");
    }

    async Task Room(bool port)
    {
        string k = port ? "gallery_p" : "gallery_s", tag = port ? "rp" : "rs"; var n = Noah.I; float sx = port ? -1 : 1; n.Place(new Vector3(sx * 26, 0.02f, 48), port ? 90 : -90); await Wait(2.0); n.CanMove = true; Note($"--- {k}"); double t = 0; bool pic = false;
        while (Mathf.Abs(n.GlobalPosition.X) < 31.9f && t < 14) { await Frame(); t += GetProcessDeltaTime(); n.Look = new Vector2(port ? Mathf.Pi / 2 : -Mathf.Pi / 2, -0.03f); n.Drive = new Vector2(0, -1); if (!pic && Mathf.Abs(n.GlobalPosition.X) > 28.9f) { pic = true; await Grab(tag + "_in"); } } n.Drive = Vector2.Zero;
        Note($"walked in in {t:0.0} s, in {Ark.I!.Here} at {n.GlobalPosition:0.00}"); if (Ark.I.Places[k] is not Gallery g) { Note("PROBLEM: no viewing room"); return; } await Wait(0.8); Note($"offers: {n.Aimed?.Label ?? "nothing"}"); await Grab(tag + "_room"); await Sit(g.Seat, tag);
        n.Place(g.At("use_scope").Origin + new Vector3(0, 0.02f, 0), (port ? 90 : -90)); await Wait(0.8); Note($"at the telescope offers: {n.Aimed?.Label ?? "nothing"}"); await Grab(tag + "_by"); g.Telescope.Look(); await Wait(0.95); await Grab(tag + "_eye0"); await Wait(1.6); Note($"eye to it: {g.Telescope.Inside}"); await Grab(tag + "_eye1");
        if (SpaceView.I is { } v)
        {
            var looks = port ? new[] { ("gate", v.GateDirection, 12f), ("sun", v.StarDirection, 6f), ("ship", Ship("warden"), 9f), ("ship2", Ship("harvester"), 9f) } : new[] { ("world", (v.WorldDirection + Vector3.Up * 0.62f).Normalized(), 9f), ("limb", new Vector3(0.92f, 0.02f, -0.35f).Normalized(), 5f) };
            foreach (var (name, dir, near) in looks) { if (dir == Vector3.Zero) continue; g.Telescope.Point(dir, near); await Wait(2.6); Note($"  {name}: sees '{g.Telescope.Seen}' ({g.Telescope.About}), {(-n.Eye.GlobalBasis.Z).AngleTo(dir) * 57.3f:0.0} degrees off"); await Grab($"{tag}_{name}"); }
        }
        g.Telescope.Leave(); await Wait(2.4); Note($"stepped back: {(n.HasControl ? "yes" : "PROBLEM: no control")}"); await Grab(tag + "_after");
    }
    static Vector3 Ship(string id) { if (Fleet.I is not { } f) return Vector3.Zero; foreach (var c in f.GetChildren()) if (c is Node3D n && n.GetNodeOrNull(id) != null) return (n.GlobalPosition - Noah.I.Eye.GlobalPosition).Normalized(); return Vector3.Zero; }
}

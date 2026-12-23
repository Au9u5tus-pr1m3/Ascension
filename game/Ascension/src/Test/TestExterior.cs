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
        if (Shot.I.Args.ContainsKey("game")) { _ = InGame(); return; }
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); _cam = new Camera3D { Near = 0.05f, Far = 120000 }; AddChild(_cam); _cam.MakeCurrent();
        _v = new SpaceView(); AddChild(_v); _v.SetMode(Shot.I.Arg("space", "neptune") == "cruise" ? SpaceView.Mode.Cruise : SpaceView.Mode.Neptune);
        _x = new Exterior { Auto = false }; AddChild(_x); if (Shot.I.Args.ContainsKey("ship")) { AddChild(ArkModule.Create("glass_bridge")); var g = GetChild(GetChildCount() - 1) as Node3D; if (g != null) g.Position = new Vector3(0, 0, -8); }
        if (Shot.I.Arg("set") == "craft") { _x.QueueFree(); _ = Craft(); return; }
        if (Shot.I.Args.ContainsKey("tour")) _ = Tour(); else Aim(Views[0]);
    }
    void Aim((string Name, Vector3 At, Vector3 To, float Fov, bool Out, float Thrust, float Brake) v) { _cam.LookAtFromPosition(v.At, v.To, Vector3.Up); _cam.Fov = v.Fov; _cam.ResetPhysicsInterpolation(); _x.ShowFor(v.Out); _x.Thrust = v.Thrust; _x.Brake = v.Brake; _x.Snap(); if (_v != null) { _v.Thrust = v.Thrust * 0.3f; _v.Brake = v.Brake * 0.3f; } }
    /// <summary>The whole ship as the player has it: -- --scene scenes/test_exterior.tscn --game 1 --stage Cruise. Stands Noah in several places and saves captures/game_*.jpg with frame times.</summary>
    async Task InGame()
    {
        var ark = new ArkScene(); AddChild(ark); if (Exterior.I == null) ark.AddChild(new Exterior { Name = "Exterior" }); await Wait(4);
        var stops = new (string, Vector3, float, float)[] { ("bridge_port", new(0.9f, 0, -20), 62, 3), ("bridge_star", new(-0.9f, 0, -24), -70, 2), ("cross_s1", new(9, 0, 0), 196, 2), ("bay", new(26, 0, 51), 180, -12), ("bay_back", new(26, 0, 62.5f), 2, -12), ("archive", new(0, 0, 5), 180, -10), ("fibre", new(0, 0, 27), 180, -10), ("fab", new(26, 0, 5), 180, -12), ("scrap", new(26, 0, 27), 180, -12), ("vault", new(-26, 0, 52), 180, -10), ("hangar", new(26, 0, 68), 180, -10), ("spine", new(0, 0, 80), 180, -10) };
        if (Shot.I.Args.ContainsKey("walk")) stops = []; else if (Shot.I.Arg("pick") is { Length: > 0 } pk) stops = stops.Where(s => pk.Split(',').Contains(s.Item1)).ToArray();
        foreach (var (name, at, yaw, pitch) in stops)
        {
            Noah.I.Place(at + new Vector3(0, 0.05f, 0), yaw, pitch); await Wait(Shot.F(Shot.I.Arg("stay", "3.5"))); ulong t0 = Time.GetTicksUsec(); for (int i = 0; i < 60; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Shot.I.Log($"{name}: {(Time.GetTicksUsec() - t0) / 60000.0:0.00} ms a frame at {Ark.I?.Here}, crawlers {CrawlerLife.I?.Awake} awake cost {CrawlerLife.I?.Cost:0.000} ms"); Shot.I.Grab($"res://captures/game_{name}.jpg");
        }
        if (Shot.I.Args.ContainsKey("walk"))
        {
            // walk the starboard side and the spine at Noah's own pace, and note how near the robots let him come
            foreach (var (from, to) in new[] { (new Vector3(26, 0.05f, 3), 62f), (new Vector3(0, 0.05f, 3), 46f) })
            {
                Noah.I.Place(from, 180, -14); await Wait(1.2); double t = 0, stuck = 0; float least = 9, z0 = from.Z; int bumps = 0, seen = 0; bool touching = false; var met = new HashSet<Crawler>(); int k = 0; double next = 4, inside = 0; float tight = 9; var pairs = new HashSet<(int, int)>();
                while (Noah.I.GlobalPosition.Z < to && t < 60)
                {
                    float d = (float)GetProcessDeltaTime(); t += d; var p = Noah.I.GlobalPosition; var m = Ark.I!.Places[Ark.I.Here]; float want = 0; if (m.Mark("path") is { } pm && pm.Props.TryGetValue("pts", out var v)) { var l = m.GlobalTransform.AffineInverse() * p; var ahead = v.EnumerateArray().Select(q => new Vector3((float)q[0].GetDouble(), 0, (float)q[1].GetDouble())).FirstOrDefault(q => q.Z > l.Z + 0.9f, new Vector3(0, 0, l.Z + 2)); var w = m.GlobalTransform * ahead - p; want = Mathf.Atan2(-w.X, -w.Z); } else want = Mathf.Pi;
                    Noah.I.Look = new Vector2(Mathf.LerpAngle(Noah.I.Look.X, want, 1 - Mathf.Exp(-d * 4)), Mathf.DegToRad(-14)); Noah.I.Drive = new Vector2(0, -1); if (p.Z - z0 < 0.002f) stuck += d; z0 = p.Z;
                    bool touch = false; foreach (var c in CrawlerLife.I!.All) { if (c.Detail > 0 || c.Upward.Y < 0.7f) continue; var q = c.Standing - p; if (Mathf.Abs(q.Y) > 0.5f) continue; q.Y = 0; float g = q.Length(); if (g < 3) met.Add(c); least = Mathf.Min(least, g); if (g < 0.42f) { touch = true; if (!touching) GD.Print($"bump: robot {c.GetIndex()} {c.Now} arrived {c.Arrived} hold {c.Hold} at {c.Spot} aside {c.Aside} standing {c.Standing} facing {c.Facing}, Noah at {p} heading {Noah.I.Look.X:0.00} in {Ark.I.Here}"); } } if (touch && !touching) bumps++; touching = touch; seen = Math.Max(seen, CrawlerLife.I.Awake);
                    var all = CrawlerLife.I.All; for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++) if (all[i].Detail < 2 && all[j].Detail < 2 && all[i].Upward.Dot(all[j].Upward) > 0.6f) { float g = all[i].Standing.DistanceTo(all[j].Standing); tight = Mathf.Min(tight, g); if (g < 0.36f) { if (pairs.Add((i, j))) foreach (var c in new[] { all[i], all[j] }) GD.Print($"tight {t:0.0}: robot {c.GetIndex()} {c.Now} arrived {c.Arrived} hold {c.Hold} detail {c.Detail} at {c.Spot} aside {c.Aside} standing {c.Standing} facing {c.Facing} up {c.Upward}"); inside += d; } }
                    if (t > next && DisplayServer.GetName() != "headless") { next = t + 4; Shot.I.Grab($"res://captures/walk_{(from.X > 5 ? "s" : "c")}{k++}.jpg"); }
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                Noah.I.Drive = null; GD.Print($"now at {Noah.I.GlobalPosition} in {Ark.I!.Here}"); Shot.I.Log($"walk from {from}: {t:0} s, met {met.Count} robots, nearest {least:0.00} m, walked into {bumps}, stood still {stuck:0.0} s, most awake {seen}, robots inside each other {pairs.Count} times for {inside:0.0} s (nearest {tight:0.00} m), cost {CrawlerLife.I!.Cost:0.000} ms");
            }
            Shot.I.SaveLog("res://captures/game.png"); GetTree().Quit(); return;
        }
        if (Outside.I is { } o) { o.Toggle(true); await Wait(3); Shot.I.Grab("res://captures/game_outside.jpg"); o.Toggle(false); await Wait(2); Shot.I.Grab("res://captures/game_back.jpg"); }
        Shot.I.SaveLog("res://captures/game.png"); GetTree().Quit();
    }

    /// <summary>The lander in each fit, and the other ships of the fleet.</summary>
    async Task Craft()
    {
        _v?.SetMode(SpaceView.Mode.Cruise); await Wait(0.6); if (GetWorld3D().Environment is { } env) env.VolumetricFogEnabled = false; var sun = new DirectionalLight3D { RotationDegrees = new(-38, 40, 0), LightEnergy = 1.4f, ShadowEnabled = true, LightColor = new("#fff0dc") }; AddChild(sun);
        if (Keep.Load<PackedScene>("res://assets/models/props/descender.glb")?.Instantiate() is Node3D d)
        {
            AddChild(d); Mats.Dress(d); int k = 0; foreach (var fit in new[] { "", "mv_fit_armour", "mv_fit_drill", "mv_fit_tanks" })
            {
                foreach (var f in new[] { "mv_fit_armour", "mv_fit_drill", "mv_fit_tanks" }) if (d.FindChild(f, true, false) is Node3D n) n.Visible = f == fit;
                _cam.LookAtFromPosition(k switch { 0 => new(-6.6f, 3.4f, -8.2f), 1 => new(7.8f, 2.8f, -7.0f), 2 => new(-5.6f, 0.9f, -8.6f), _ => new(7.4f, 4.2f, 8.6f) }, new Vector3(0, 1.4f, 0), Vector3.Up); _cam.Fov = 42; await Wait(0.7); Shot.I.Grab($"res://captures/ext_desc{k++}.jpg");
            }
            d.QueueFree();
        }
        foreach (var (id, r) in new[] { ("harvester", 72f), ("forge", 92f), ("cradle", 56f), ("seedrunner", 38f), ("lantern", 30f), ("warden", 42f), ("descender", 13f) }) { if (Exterior.Ship(id) is not { } s) continue; AddChild(s); _cam.LookAtFromPosition(new Vector3(-0.72f, 0.36f, -0.78f) * r, new Vector3(0, 0, id == "forge" ? -8 : 0), Vector3.Up); _cam.Fov = 46; await Wait(0.7); Shot.I.Grab($"res://captures/ext_{id}.jpg"); s.QueueFree(); await Wait(0.1); }
        Shot.I.SaveLog("res://captures/ext.png"); GetTree().Quit();
    }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    async Task Tour()
    {
        await Wait(1.2); var want = Shot.I.Arg("views", "").Split(',', StringSplitOptions.RemoveEmptyEntries); var only = Shot.I.Arg("pick", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (var v in Views) { if (only.Length > 0 && !only.Contains(v.Name)) continue; Aim(v); await Wait(0.8); ulong t0 = Time.GetTicksUsec(); for (int i = 0; i < 40; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Shot.I.Log($"{v.Name}: {(Time.GetTicksUsec() - t0) / 40000.0:0.00} ms a frame"); Shot.I.Grab($"res://captures/ext_{v.Name}.jpg"); }
        Shot.I.SaveLog("res://captures/ext.png"); GetTree().Quit();
    }
}

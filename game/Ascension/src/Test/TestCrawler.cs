using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the crawlers: one walks floor, wall and ceiling, one welds, one watches the camera, one sleeps, a carrier runs along the edge.
///   -- --gpu --scene scenes/test_crawler.tscn --tour 1        pictures to captures/crawl_*.jpg
///   -- --gpu --scene scenes/test_crawler.tscn --life mind_archive,gyroscope --only mind_archive,gyroscope   the crews in real stops
/// </summary>
public partial class TestCrawler : Node3D
{
    Camera3D _cam = null!; readonly List<Crawler> _c = new(); WeldFx _fx = null!; Carrier? _carry; float _t; int _loop; Track _way = null!, _edge = null!; double _cost; int _n;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); if (Shot.I.Arg("life") is { Length: > 0 } ids) { _ = Life(ids.Split(',')); return; }
        _cam = new Camera3D { Near = 0.03f, Far = 2000, Fov = 55 }; AddChild(_cam); _cam.MakeCurrent(); _cam.AddChild(new BodyLamp());
        Room(); _fx = new WeldFx(); AddChild(_fx);
        _way = new Track(); _way.Add(new(0.9f, 0, 1.0f), Vector3.Up); _way.To(new(0.2f, 0, -0.6f), Vector3.Up); _way.To(new(-0.9f, 0, -1.0f), Vector3.Up); _way.To(new(-1.6f, 1.2f, -1.1f), Vector3.Right); _way.To(new(-0.4f, 2.6f, -0.9f), Vector3.Down); _way.To(new(0.8f, 2.6f, -0.2f), Vector3.Down);
        Add(new(0.9f, 0, 1.0f), Vector3.Up, new(-0.4f, 0, -1)); _c[0].Walk(_way);
        Add(new(0.75f, 0, -0.75f), Vector3.Up, new(0.35f, 0, -1)); Add(new(-0.75f, 0, 0.75f), Vector3.Up, new(-0.1f, 0, 1)); Add(new(1.6f, 1.35f, 0.4f), Vector3.Left, new(0, 0.2f, 1));
        _c[2].Stance = 0.95f; _c[3].Sleep(); Weld();
        _edge = new Track(); _edge.Add(new(-1.35f, 0, 1.9f), Vector3.Up); _edge.To(new(-1.35f, 0, -1.4f), Vector3.Up); _carry = new Carrier(); AddChild(_carry); _carry.Go(_edge);
        View(0); if (Shot.I.Args.ContainsKey("tour")) _ = Tour();
    }
    void Add(Vector3 at, Vector3 up, Vector3 f) { var c = new Crawler { Auto = false, Fx = _fx }; AddChild(c); c.Place(at, up, f); _c.Add(c); }
    void Weld() { var c = _c[1]; var at = c.Spot + c.Facing * 0.30f; c.Work(Crawler.Mode.Weld, at, c.Upward, c.Facing.Cross(c.Upward), 9f); }

    void Room()
    {
        void Slab(Vector3 at, Vector3 size, string mat)
        {
            // the ship's surfaces read wear from vertex colour, so a plain box needs some: no wear, no corner shade
            var st = new SurfaceTool(); st.CreateFrom(new BoxMesh { Size = size }, 0); var a = st.CommitToArrays(); var c = new Color[((Vector3[])a[(int)Mesh.ArrayType.Vertex]).Length]; Array.Fill(c, new Color(1, 0, 0.4f)); a[(int)Mesh.ArrayType.Color] = c; var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
            AddChild(new MeshInstance3D { Mesh = mesh, Position = at, MaterialOverride = Mats.Get(mat) });
        }
        Slab(new(0, -0.05f, 0), new(3.4f, 0.1f, 5), "deck"); Slab(new(-1.65f, 1.3f, 0), new(0.1f, 2.7f, 5), "graphite"); Slab(new(1.65f, 1.3f, 0), new(0.1f, 2.7f, 5), "graphite"); Slab(new(0, 2.65f, 0), new(3.4f, 0.1f, 5), "graphite"); Slab(new(0, 1.3f, -2.5f), new(3.4f, 2.7f, 0.1f), "dark");
        void Lamp(Vector3 at, float yaw) { var l = new FloorLamp { Position = at, RotationDegrees = new(0, yaw, 0) }; AddChild(l); }
        Lamp(new(-1.58f, 0.17f, 0.2f), -90); Lamp(new(1.58f, 0.17f, -1.2f), 90); Lamp(new(1.58f, 0.17f, 1.3f), 90);
        AddChild(new SpotLight3D { Position = new(0.4f, 2.5f, 1.2f), RotationDegrees = new(-62, 20, 0), LightEnergy = 5, SpotRange = 5, SpotAngle = 48, LightColor = new("#ffe2c0"), ShadowEnabled = true, LightSize = 0.04f });
        AddChild(new ReflectionProbe { Position = new(0, 1.3f, 0), Size = new(3.6f, 3, 5.4f), Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new(0.5f, 0.38f, 0.27f), AmbientColorEnergy = 0.05f });
    }

    void View(int v)
    {
        var (a, b, f) = v switch { 0 => (new Vector3(0.9f, 1.5f, 2.6f), new Vector3(-0.35f, 0.9f, -0.7f), 62f), 1 => (new(-0.35f, 0.52f, 1.75f), new(-0.72f, 0.18f, 0.72f), 44f), 2 => (new(1.1f, 0.62f, -1.75f), new(0.80f, 0.12f, -0.9f), 46f), 3 => (new(0.2f, 1.35f, 0.9f), new(1.6f, 1.35f, 0.4f), 46f), 4 => (new(-1.0f, 0.42f, 0.0f), new(-1.35f, 0.05f, -0.5f), 46f), _ => (new(0.2f, 1.4f, 1.6f), new(-0.8f, 1.6f, -1.0f), 58f) };
        _cam.LookAtFromPosition(a, b, Vector3.Up); _cam.Fov = f;
    }

    bool _life;
    /// <summary>
    /// The crews at work in real stops, seen from where Noah could stand. For every stop of --life: --wide views along the path, --shots close looks,
    /// --turns robots followed round a corner or out of a port, a picture every --step seconds. captures/cr_STOP_*.jpg.
    /// </summary>
    async Task Life(string[] keys)
    {
        _life = true; _cam = new Camera3D { Near = 0.03f, Far = 2000, Fov = 62 }; AddChild(_cam); _cam.MakeCurrent(); _cam.AddChild(new BodyLamp()); int F(string k, string d) => (int)Shot.F(Shot.I.Arg(k, d)); var ark = new Ark { Name = "Ark" }; AddChild(ark); foreach (var m in ark.Places.Values) m.SetNear(false, false);
        var life = new CrawlerLife(); AddChild(life); await Wait(0.5); var used = new HashSet<Crawler>();
        foreach (var key in keys)
        {
            if (!ark.Places.TryGetValue(key, out var m)) continue; foreach (var (k, o) in ark.Places) { o.SetNear(k == key, k == key); if (k == key) o.Kindle(999); }
            var path = m.Mark("path") is { } pm && pm.Props.TryGetValue("pts", out var v) ? v.EnumerateArray().Select((q, i) => new Vector3((float)q[0].GetDouble(), pm.Props.TryGetValue("ys", out var ys) ? (float)ys[i].GetDouble() : 0, (float)q[1].GetDouble())).ToArray() : [new Vector3(0, 0, m.Length * 0.5f)]; Vector3 On(float t) { float f = t * (path.Length - 1); int i = Math.Min((int)f, Math.Max(0, path.Length - 2)); return path.Length < 2 ? path[0] : path[i].Lerp(path[i + 1], f - i); }
            void Stand(Vector3 p, Vector3 look, float fov) { _cam.LookAtFromPosition(m.GlobalTransform * (p + new Vector3(0, 1.66f, 0)), look, Vector3.Up); _cam.Fov = fov; _cam.ResetPhysicsInterpolation(); }
            Stand(On(0.1f), m.GlobalTransform * (On(0.6f) + Vector3.Up * 1.5f), 70); await Wait(Shot.F(Shot.I.Arg("warm", "4")));
            for (int i = 0; i < F("wide", "2"); i++) { float t = i % 2 == 0 ? 0.12f : 0.88f; Stand(On(t), m.GlobalTransform * (On(1 - t) + Vector3.Up * 1.45f), 74); await Wait(1.2); Shot.I.Grab($"res://captures/cr_{key}_wide{i}.jpg"); await Wait(0.2); }
            // close: whoever does something, seen from the path
            Vector3 Best(Vector3 at, Vector3 up, float near, float far) => path.Select((q, i) => q).SelectMany(q => new[] { q }).Where(q => { float d = (m.GlobalTransform * (q + Vector3.Up * 1.66f)).DistanceTo(at); return d > near && d < far; }).DefaultIfEmpty(path.MinBy(q => (m.GlobalTransform * q).DistanceTo(at))).MaxBy(q => (m.GlobalTransform * (q + Vector3.Up * 1.66f) - at).Normalized().Dot(up));
            for (int i = 0; i < F("shots", "3"); i++)
            {
                var c = life.All.Where(x => !used.Contains(x) && x.Detail < 2).OrderByDescending(x => (x.Working ? 1.5f : 0) + (x.Speed > 0.1f ? 1 : 0) + (x.Upward.Y < 0.7f ? 1 : 0) - path.Min(q => (m.GlobalTransform * (q + Vector3.Up * 1.6f)).DistanceTo(x.Spot)) * 0.8f).FirstOrDefault(); if (c == null) break; used.Add(c);
                Stand(Best(c.Spot, c.Upward, 0.9f, 1.9f), c.Spot + c.Upward * 0.14f, 48); await Wait(0.7); Stand(Best(c.Spot, c.Upward, 0.9f, 1.9f), c.Spot + c.Upward * 0.14f, 48); await Wait(0.06); Shot.I.Grab($"res://captures/cr_{key}_close{i}.jpg"); Shot.I.Log($"close {key} {i}: {life.Tell(c)} {c.Now} up {c.Upward}"); await Wait(0.2);
            }
            // round a corner, or out of a port
            for (int i = 0; i < F("turns", "1"); i++)
            {
                Crawler? c = null; Vector3 look = default, up = default; for (int k = 0; k < 900 && c == null; k++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); foreach (var x in life.All) if (!used.Contains(x) && x.On is { } w && x.Along < 0.25f && !x.Backwards && (w.Show > 1.1f || i % 2 == 1 && w.Ev.Length > 6 && x.Hurry < 1)) { c = x; look = m.GlobalTransform * w.Near[w.Near.Length / 2]; up = m.GlobalBasis * w.At(w.Length / 2).U; break; } } if (c == null) break; used.Add(c);
                Stand(Best(look, up, 1.3f, 2.6f), look, 56); int n = 0; for (var w = c.On; c.On == w && n < F("frames", "9"); n++) { await Wait(0.05); Shot.I.Grab($"res://captures/cr_{key}_turn{i}_{n}.jpg"); await Wait(Shot.F(Shot.I.Arg("step", "0.8"))); } Shot.I.Log($"turn {key} {i}: {n} pictures, {life.Tell(c)}");
            }
            Shot.I.Log($"{key}: {life.Awake} robots, {life.Cost:0.000} ms");
        }
        Shot.I.SaveLog("res://captures/life.png"); GetTree().Quit();
    }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    async Task Tour()
    {
        await Wait(1.0); for (int i = 0; i < 12; i++) { Shot.I.Grab($"res://captures/crawl_walk{i:00}.jpg"); await Wait(1.25); if (i == 5) Weld(); }
        View(5); for (int i = 0; i < 5; i++) { Shot.I.Grab($"res://captures/crawl_roof{i:00}.jpg"); await Wait(1.3); }
        View(1); await Wait(0.8); Shot.I.Grab("res://captures/crawl_look.jpg"); View(2); Weld(); await Wait(2.6); Shot.I.Grab("res://captures/crawl_weld.jpg"); await Wait(3); Shot.I.Grab("res://captures/crawl_weld2.jpg"); View(3); await Wait(0.6); Shot.I.Grab("res://captures/crawl_sleep.jpg"); _carry?.Go(_edge); View(4); await Wait(3.7); Shot.I.Grab("res://captures/crawl_carry.jpg");
        Shot.I.Log($"crawler cost {_cost / Math.Max(1, _n):0.000} ms for {_c.Count}"); Shot.I.SaveLog("res://captures/crawl.png"); GetTree().Quit();
    }

    public override void _Process(double delta)
    {
        if (_life) return; float d = (float)delta; _t += d; ulong t0 = Time.GetTicksUsec(); foreach (var c in _c) { c.Watch = _cam.GlobalPosition; c.Tick(d); } _cost += (Time.GetTicksUsec() - t0) / 1000.0; _n++;
        _carry?.Tick(d); if (_c[0].Arrived && _t > 3) { _t = 0; var back = new Track(); if (_loop++ % 2 == 0) { back.Add(_c[0].Spot, _c[0].Upward); back.To(new(-0.4f, 2.6f, -0.9f), Vector3.Down); back.To(new(-1.6f, 1.2f, -1.1f), Vector3.Right); back.To(new(-0.9f, 0, -1.0f), Vector3.Up); back.To(new(0.9f, 0, 1.0f), Vector3.Up); _c[0].Walk(back); } else _c[0].Walk(_way); }
    }
}

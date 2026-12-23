using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>The low runner that carries trays of written glass along the edge of the path.</summary>
public partial class Carrier : Node3D
{
    public float Pace = 0.62f; public bool Hold; public int Detail; public Vector3? Watch; public string Room = "";
    public bool Arrived => _track == null && _handle <= 0;
    Node3D? _body, _tray, _eye; MeshInstance3D? _slab; readonly List<Node3D> _wheels = new(); Vector3 _trayHome, _bodyHome; Track? _track; float _s, _v, _roll, _handle, _t, _level = 1, _pitch, _look; Vector3 _at, _up = Vector3.Up, _fwd = Vector3.Forward; bool _dead; int _skip; float _owed;
    const float HandleTime = 3.4f;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; const string path = "res://assets/models/props/carrier.glb";
        if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } p) { _dead = true; return; }
        var m = p.Instantiate<Node3D>(); AddChild(m); FineMats.Dress(m, 2.4f, 0.45f, 0.70f); FineMats.Dust(2.4f, 0.45f, 0.70f, 0.22f);
        _body = m.FindChild("mv_body", true, false) as Node3D; _tray = m.FindChild("mv_tray", true, false) as Node3D; _eye = m.FindChild("mv_eye", true, false) as Node3D; _slab = m.FindChild("glow_slab", true, false) as MeshInstance3D;
        for (int i = 1; i <= 4; i++) if (m.FindChild($"mv_wheel{i}", true, false) is Node3D w) _wheels.Add(w);
        if (_tray != null) _trayHome = _tray.Position; if (_body != null) _bodyHome = _body.Position; else _dead = true; _t = GD.Randf() * 20;
    }
    public Vector3 Spot => _at; public Vector3 Facing => _fwd;
    public void Go(Track t) { if (t.Count < 2) return; _track = t; _s = 0; _v = 0; t.Smooth(0, 0.1f, out _at, out _up, out _fwd); _fwd = _fwd.Normalized(); }
    /// <summary>Lift the tray to be read, hold it, set it down.</summary>
    public void Handle() { _handle = HandleTime; if (Detail == 0 && Hearing.Of(Room) > 0.5f) Sfx.I?.At("tray_slide", this, -25, 1, 5); }

    public void Tick(float dt)
    {
        if (_dead) return; dt = Mathf.Min(dt, 0.1f); if (Detail == 1) { _owed += dt; if (++_skip % 3 != 0) return; dt = _owed; _owed = 0; }
        _t += dt; float before = _v;
        if (_track != null)
        {
            float left = _track.Length - _s, want = Hold ? 0 : Mathf.Min(Pace, Mathf.Sqrt(2 * 0.7f * Mathf.Max(0, left)) + 0.01f); _v = Mathf.MoveToward(_v, want, dt * (Hold ? 2.2f : 0.8f)); _s += _v * dt; _track.Smooth(_s, 0.1f, out _at, out _up, out var d); if (d.LengthSquared() > 1e-5f) _fwd = d.Normalized();
            if (left < 0.01f) { _track = null; _v = 0; }
        }
        if (_handle > 0) { _handle -= dt; if (_handle <= 0 && Detail == 0 && Hearing.Of(Room) > 0.5f) Sfx.I?.At("tray_slide", this, -27, 1.1f, 5); }
        if (Detail >= 2) return;
        var x = _fwd.Cross(_up).Normalized(); GlobalTransform = new Transform3D(new Basis(x, _up, x.Cross(_up)), _at); _roll += _v * dt / 0.026f; foreach (var w in _wheels) w.Basis = new Basis(Vector3.Right, -_roll);
        _pitch = Mathf.Lerp(_pitch, Mathf.Clamp((_v - before) / Mathf.Max(dt, 1e-3f) * 0.03f, -0.05f, 0.05f), 1 - Mathf.Exp(-dt * 8)); _body!.Transform = new Transform3D(new Basis(Vector3.Right, _pitch), _bodyHome + new Vector3(0, Mathf.Sin(_t * 31) * 0.0005f * _v / 0.6f, 0));
        float up = _handle > 0 ? Mathf.SmoothStep(0, 0.5f, HandleTime - _handle) * Mathf.SmoothStep(0, 0.5f, _handle) : 0; if (_tray != null) _tray.Position = _trayHome + new Vector3(0, 0.055f * up, 0);
        float glow = up > 0.5f ? 1.6f + 0.8f * Mathf.Sin(_t * 23) * Mathf.Sin(_t * 7.3f) : 0.55f; if (Mathf.Abs(glow - _level) > 0.03f) { _level = Mathf.Lerp(_level, glow, 1 - Mathf.Exp(-dt * 12)); _slab?.SetInstanceShaderParameter("level", _level); }
        float yaw = 0.4f * Mathf.Sin(_t * 0.7f) * Mathf.Sin(_t * 1.9f); if (Watch is { } e && e.DistanceTo(_at) < 3) { var q = GlobalTransform.AffineInverse() * e; yaw = Mathf.Clamp(Mathf.Atan2(-q.X, -q.Z), -0.7f, 0.7f); }
        _look = Mathf.Lerp(_look, yaw, 1 - Mathf.Exp(-dt * 8)); if (_eye != null) _eye.Basis = new Basis(Vector3.Up, _look);
    }
}

/// <summary>
/// The working day of every crawler. Reads way_*, perch_* and weld_* markers from each stop, joins them into one map,
/// and gives each robot small jobs with a start and an end. Add one to the scene after the Ark: AddChild(new CrawlerLife()).
/// </summary>
public partial class CrawlerLife : Node3D
{
    public static CrawlerLife? I { get; private set; }
    public int Robots = 38, Carriers = 6;
    /// <summary>Average cost over the last sixty frames, in milliseconds.</summary>
    public double Cost { get; private set; }
    /// <summary>Robots drawn and moving now.</summary>
    public int Awake { get; private set; }
    public IReadOnlyList<Crawler> All => _crew.ConvertAll(w => w.Body);

    enum Kind { Floor, Wall, Ceiling }
    sealed class Stop { public int Id; public string Place = "", Name = ""; public Vector3 At, Up, Out; public Kind Kind; public readonly List<int> Next = new(); public bool Hull; }
    sealed class Spot { public string Place = ""; public Vector3 At, Normal, Stand, Face; public bool Weld, Perch; public int Stop; public object? Taken; public float Again; }
    sealed class Worker { public Crawler Body = null!; public int At, Phase, Tick; public string Home = ""; public Spot? Spot; public float Wait, Held, Sleepy, Owed; public bool Fresh; public int Past = -1; public float Seen; public Vector3 Side; public Crawler.Mode Do; }
    sealed class Runner { public Carrier Body = null!; public Track A = null!, B = null!; public string Place = ""; public bool Back, Reading; public float Wait, Owed; public int Tick; }

    readonly List<Stop> _stops = new(); readonly List<Spot> _spots = new(); readonly List<Worker> _crew = new(); readonly List<Runner> _runners = new(); readonly Dictionary<string, List<int>> _by = new(); readonly Random _r = new(95);
    Dictionary<string, ArkModule> _places = new(); WeldFx _fx = null!; double _sum; int _frames; float _beat; JsonDocument? _fit;
    static readonly HashSet<string> Quiet = new() { "glass_bridge", "crown", "cabin", "approach", "waking_pod", "grove" };

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _fx = new WeldFx(); AddChild(_fx);
        if (Ark.I != null) CallDeferred(nameof(FromArk));
    }
    void FromArk() { if (Ark.I != null) Begin(Ark.I.Places); }

    /// <summary>Read the markers of these stops and put the robots to work.</summary>
    public void Begin(Dictionary<string, ArkModule> places)
    {
        _places = places; const string fit = "res://assets/models/props/crawler_ways.json"; if (Godot.FileAccess.FileExists(fit)) _fit = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(fit));
        foreach (var (key, m) in places) Read(key, m);
        Join(); Spots(); Hire(); GD.Print($"[crawlers] {_stops.Count} way points, {_spots.Count} work spots, {_crew.Count} crawlers, {_runners.Count} carriers");
    }

    // ------------------------------------------------ the map
    static Vector2[] PathOf(ArkModule m)
    {
        if (m.Mark("path") is not { } p || !p.Props.TryGetValue("pts", out var v) || v.ValueKind != JsonValueKind.Array) return [];
        return v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Array && x.GetArrayLength() >= 2).Select(x => new Vector2((float)x[0].GetDouble(), (float)x[1].GetDouble())).ToArray();
    }
    static Vector3 Nearest(Vector2[] path, Vector3 local) { if (path.Length == 0) return new Vector3(0, 0, local.Z); var b = path.MinBy(q => new Vector2(q.X - local.X, q.Y - local.Z).LengthSquared()); return new Vector3(b.X, 0, b.Y); }

    Stop Put(string key, string name, ArkModule m, Vector3 local, Kind k, Vector3 up, Vector3 outward, bool hull = false)
    {
        var g = m.GlobalTransform; var s = new Stop { Id = _stops.Count, Place = key, Name = name, At = g * local, Up = (g.Basis * up).Normalized(), Out = (g.Basis * outward).Normalized(), Kind = k, Hull = hull }; _stops.Add(s);
        if (!_by.TryGetValue(key, out var l)) _by[key] = l = new(); l.Add(s.Id); return s;
    }
    void Link(int a, int b) { if (a == b) return; if (!_stops[a].Next.Contains(b)) _stops[a].Next.Add(b); if (!_stops[b].Next.Contains(a)) _stops[b].Next.Add(a); }

    void Read(string key, ArkModule m)
    {
        var path = PathOf(m); if (_fit != null && _fit.RootElement.TryGetProperty(m.Id, out var known)) { Measured(key, m, path, known); return; }
        var made = new Dictionary<string, Stop>();
        foreach (var w in m.Markers.Values.Where(x => x.Name.StartsWith("way_")))
        {
            var k = w.S("kind", "floor") switch { "wall" => Kind.Wall, "ceiling" => Kind.Ceiling, _ => Kind.Floor }; var side = Side(m, path, w.At.Origin);
            // a marker turned on purpose says which way is up; otherwise its kind does
            var y = w.At.Basis.Y; var up = k switch { Kind.Floor => Vector3.Up, Kind.Ceiling => Vector3.Down, _ => Mathf.Abs(y.Y) < 0.5f ? y : -side }; made[w.Name] = Put(key, w.Name, m, w.At.Origin, k, up, side, w.Name.Contains("hull"));
        }
        foreach (var w in m.Markers.Values.Where(x => made.ContainsKey(x.Name))) foreach (var n in w.L("next")) if (made.TryGetValue(n, out var o)) Link(made[w.Name].Id, o.Id);
        if (made.Values.Count(s => !s.Hull) >= 4 || Quiet.Contains(m.Id)) return;
        // no way points: two lanes, one each side of the middle of the path
        if (path.Length >= 3)
            foreach (int sd in new[] { -1, 1 })
            {
                Stop? last = null; float run = 9;
                for (int i = 0; i < path.Length; i++)
                {
                    var p = path[i]; if (i > 0) run += p.DistanceTo(path[i - 1]); if (run < 1.25f && i < path.Length - 1) continue; run = 0;
                    var d = (path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]).Normalized(); var x = new Vector3(d.Y, 0, -d.X) * sd; var s = Put(key, $"lane{(sd < 0 ? "p" : "s")}_{i}", m, new Vector3(p.X, 0, p.Y) + x * 0.40f, Kind.Floor, Vector3.Up, x); if (last != null) Link(last.Id, s.Id); last = s;
                }
            }
        else if (m.Id == "node")
        {
            var ring = new[] { new Vector3(-0.5f, 0, -1.6f), new(0.5f, 0, -1.6f), new(1.6f, 0, -0.5f), new(1.6f, 0, 0.5f), new(0.5f, 0, 1.6f), new(-0.5f, 0, 1.6f), new(-1.6f, 0, 0.5f), new(-1.6f, 0, -0.5f) }; var s = ring.Select((p, i) => Put(key, $"ring{i}", m, p, Kind.Floor, Vector3.Up, p.Normalized())).ToArray();
            for (int i = 0; i < 8; i++) { Link(s[i].Id, s[(i + 1) % 8].Id); if (i % 2 == 1) Link(s[i].Id, s[(i + 3) % 8].Id); }
        }
    }
    static Vector3 Side(ArkModule m, Vector2[] path, Vector3 at)
    {
        var mid = Nearest(path, at); var side = new Vector3(at.X - mid.X, 0, at.Z - mid.Z); if (path.Length < 3 && m.Id is "waking_pod" or "cabin") side = new Vector3(at.X, 0, at.Z + 2.8f);
        return side.LengthSquared() < 1e-4f ? Vector3.Right : side.Normalized();
    }
    /// <summary>A stop whose surfaces have been measured (art/ext_crawl_fit.py): "@name" is a place and its up, "a>b" a stretch between two.</summary>
    void Measured(string key, ArkModule m, Vector2[] path, JsonElement known)
    {
        var made = new Dictionary<string, Stop>();
        foreach (var e in known.EnumerateObject())
        {
            if (!e.Name.StartsWith('@')) continue; float F(int k) => (float)e.Value[k].GetDouble(); var at = new Vector3(F(0), F(1), F(2)); var up = new Vector3(F(3), F(4), F(5)); var n = e.Name[1..];
            made[n] = Put(key, n, m, at, up.Y > 0.7f ? Kind.Floor : up.Y < -0.7f ? Kind.Ceiling : Kind.Wall, up, Side(m, path, at), n.Contains("hull"));
        }
        foreach (var e in known.EnumerateObject()) { int i = e.Name.IndexOf('>'); if (i > 0 && made.TryGetValue(e.Name[..i], out var a) && made.TryGetValue(e.Name[(i + 1)..], out var b)) Link(a.Id, b.Id); }
    }

    /// <summary>Neighbouring stops of the ship meet at their ends: join the nearest way points across the gap.</summary>
    void Join()
    {
        foreach (var slot in Ark.Map) foreach (var n in slot.Next)
        {
            if (!_by.TryGetValue(slot.Key, out var a) || !_by.TryGetValue(n, out var b)) continue;
            foreach (var i in a)
            {
                if (_stops[i].Hull) continue; int best = -1; float bd = 2.1f;
                foreach (var j in b) { if (_stops[j].Hull) continue; float d = _stops[i].At.DistanceTo(_stops[j].At) + (_stops[i].Kind == _stops[j].Kind ? 0 : 0.7f); if (d < bd) { bd = d; best = j; } }
                if (best >= 0) Link(i, best);
            }
        }
    }

    void Spots()
    {
        foreach (var (key, m) in _places)
        {
            if (!_by.TryGetValue(key, out var ids)) continue; int welds = 0; var loose = _fit != null && _fit.RootElement.TryGetProperty(m.Id, out var known) && known.TryGetProperty("loose", out var lo) ? lo.EnumerateArray().Select(x => x.GetString()).ToHashSet() : null;
            foreach (var w in m.Markers.Values.Where(x => (x.Name.StartsWith("weld_") || x.Name.StartsWith("perch_")) && loose?.Contains(x.Name) != true))
            {
                var at = m.GlobalTransform * w.At.Origin; bool perch = w.Name.StartsWith("perch_"); var near = ids.Select(i => _stops[i]).MinBy(s => s.At.DistanceTo(at)); if (near == null || near.At.DistanceTo(at) > 2.4f) continue;
                float h = (at - near.At).Dot(near.Up); var z = (m.GlobalTransform.Basis * w.At.Basis.Z).Normalized(); var back = near.At - at + near.Up * h;
                var n = Mathf.Abs(h) < 0.14f || perch ? near.Up : z.Dot(near.At - at) > 0.05f || back.LengthSquared() < 0.01f ? z : back.Normalized();
                AddSpot(key, near, at, n, !perch, perch); if (perch) { var q = _spots[^1]; var y = (m.GlobalTransform.Basis * w.At.Basis.Y).Normalized(); q.Normal = y; q.Stand = at; q.Face = -z; } else welds++;
            }
            // more to do: joints low on the walls beside the lanes, and seams on the plates between way points
            foreach (var id in ids)
            {
                var s = _stops[id]; if (s.Hull && welds > 0 || s.Name.StartsWith("ring") || (s.Id * 7 + 3) % 5 > (welds > 2 ? 1 : 3)) continue;
                if (s.Kind == Kind.Floor && !s.Hull) AddSpot(key, s, s.At + s.Out * 0.385f + s.Up * 0.17f, -s.Out, s.Id % 3 == 0, false);
                else { var f = s.Next.Count > 0 ? _stops[s.Next[0]].At - s.At : Vector3.Zero; f -= s.Up * f.Dot(s.Up); if (f.LengthSquared() < 0.01f) continue; AddSpot(key, s, s.At + f.Normalized() * Mathf.Min(0.6f, f.Length() * 0.5f), s.Up, s.Id % 3 == 0, false); }
            }
        }
    }
    void AddSpot(string key, Stop s, Vector3 at, Vector3 n, bool weld, bool perch)
    {
        var flat = at - s.At; float h = flat.Dot(s.Up); flat -= s.Up * h; float d = flat.Length(); var f = d > 0.02f ? flat / d : s.Up.Cross(s.Out).Normalized();
        _spots.Add(new Spot { Place = key, At = at, Normal = n, Weld = weld, Perch = perch, Stop = s.Id, Stand = perch ? s.At + flat + s.Up * h : s.At + f * Mathf.Max(0, d - 0.31f), Face = f });
    }

    // ------------------------------------------------ the crew
    void Hire()
    {
        // every stop with work gets someone; long stops get more, the bay most of all
        var want = new List<string>(); foreach (var (k, ids) in _by) { if (_places[k].Id == "node" || _spots.All(s => s.Place != k)) continue; int n = _places[k].Id switch { "crawler_bay" => 4, "fabrication" or "scrap_recovery" or "mind_archive" or "fibre_arch" or "airlock" or "seed_vault" => 3, "hull_bridge" or "cabin_passage" or "grove" => 1, _ => 2 }; for (int i = 0; i < n; i++) want.Add(k); }
        want = want.OrderBy(_ => _r.Next()).ToList(); if (want.Count > 0)
        {
            var all = new List<string>(); while (all.Count < Robots && all.Count < want.Count * 2) all.AddRange(want); var seen = new Dictionary<string, int>();
            foreach (var k in all.Take(Robots))
            {
                var ids = _by[k]; int c = seen.GetValueOrDefault(k); seen[k] = c + 1; var hull = ids.Where(i => _stops[i].Hull).ToList(); var pool = hull.Count > 0 && c == 0 ? hull : ids.Where(i => !_stops[i].Hull).ToList(); if (pool.Count == 0) pool = ids; var s = _stops[pool[(c * 5 + _r.Next(pool.Count)) % pool.Count]];
                var b = new Crawler { Auto = false, Fx = _fx, Pace = 0.30f + (float)_r.NextDouble() * 0.12f, Stance = s.Kind == Kind.Floor && !s.Hull ? 0.70f : 0.86f, Detail = 2, Visible = false }; AddChild(b); b.Place(s.At, s.Up, s.Next.Count > 0 ? _stops[s.Next[0]].At - s.At : s.Out);
                _crew.Add(new Worker { Body = b, At = s.Id, Home = k, Wait = (float)_r.NextDouble() * 3f, Sleepy = (float)_r.NextDouble() });
            }
        }
        // the carriers keep to the outer edge of the path
        static int Rank(string id) => id switch { "mind_archive" => 0, "fibre_arch" => 1, "seed_vault" => 2, "fabrication" => 3, "lab_windows" => 4, "scrap_recovery" => 5, _ => 6 };
        foreach (var (key, m) in _places.Where(p => PathOf(p.Value).Length >= 6 && !Quiet.Contains(p.Value.Id) && p.Value.Length > 10).OrderBy(p => Rank(p.Value.Id)).Take(Carriers).ToList())
        {
            var path = PathOf(m); int sd = _r.Next(2) * 2 - 1; Track a = new(), z = new(); var pts = new List<Vector3>();
            for (int i = 1; i < path.Length - 1; i++) { var d = (path[i + 1] - path[i - 1]).Normalized(); pts.Add(m.GlobalTransform * (new Vector3(path[i].X, 0, path[i].Y) + new Vector3(d.Y, 0, -d.X) * sd * 0.63f)); }
            foreach (var p in pts) a.Add(p, Vector3.Up); pts.Reverse(); foreach (var p in pts) z.Add(p, Vector3.Up);
            var b = new Carrier { Detail = 2, Visible = false, Room = key }; AddChild(b); b.Go(a); _runners.Add(new Runner { Body = b, A = a, B = z, Place = key });
        }
    }

    // ------------------------------------------------ the crew keeps to the part of the ship Noah is in
    float _gather, _since = 99; string _was = ""; Vector3 _walk, _lastEyes; bool _had;
    static int Wanted(string id) => id switch { "crawler_bay" => 5, "fabrication" or "scrap_recovery" or "mind_archive" or "fibre_arch" or "magnetic_spine" or "seed_vault" or "airlock" => 4, "hull_bridge" or "core_bridge" or "cabin_passage" or "grove" or "reactor_shield" => 2, _ => 3 };

    /// <summary>Robots with nothing to do far away are found work in the stops ahead of Noah, before he gets there. Only ever moves one he cannot see, to a place he cannot see.</summary>
    void Gather(float dt, Vector3? eyes)
    {
        if (eyes is { } h) { var v = _had && dt > 0 ? (h - _lastEyes) / dt : Vector3.Zero; v.Y = 0; if (v.Length() > 6) v = Vector3.Zero; _walk = _walk.Lerp(v, 1 - Mathf.Exp(-dt * 6)); _lastEyes = h; _had = true; }
        if (Ark.I is not { } ark || ark.Here == "" || eyes is not { } e) return; _since += dt; if (ark.Here != _was) { _was = ark.Here; _since = 0; _gather = 0; }
        if ((_gather -= dt) > 0) return; _gather = 0.5f;
        var near = new Dictionary<string, int> { [ark.Here] = 0 }; var q = new Queue<string>(); q.Enqueue(ark.Here);
        while (q.TryDequeue(out var c)) { if (near[c] >= 3) continue; foreach (var n in Ark.Map.First(s => s.Key == c).Next) if (near.TryAdd(n, near[c] + 1)) q.Enqueue(n); }
        var count = new Dictionary<string, int>(); foreach (var w in _crew) { var k = _stops[w.At].Place; count[k] = count.GetValueOrDefault(k) + 1; }
        foreach (var (k, depth) in near.OrderBy(x => x.Value))
        {
            if (!_by.TryGetValue(k, out var ids) || !_places.TryGetValue(k, out var m) || count.GetValueOrDefault(k) >= Wanted(m.Id) || _spots.All(s => s.Place != k)) continue;
            // somebody idle and out of sight, from the far end of the ship first
            var w = _crew.Where(x => x.Body.Detail == 2 && !_stops[x.At].Hull && (!near.TryGetValue(_stops[x.At].Place, out var d) || count.GetValueOrDefault(_stops[x.At].Place) > Wanted(_places[_stops[x.At].Place].Id))).OrderByDescending(x => x.Body.Spot.DistanceTo(e)).FirstOrDefault(); if (w == null) return;
            var free = ids.Where(i => !_stops[i].Hull && (!m.Visible || _stops[i].At.DistanceTo(e) > 21f) && _crew.All(o => o == w || o.Body.Spot.DistanceTo(_stops[i].At) > 1.1f)).ToList(); if (free.Count == 0) continue;
            var s = _stops[free[_r.Next(free.Count)]]; count[_stops[w.At].Place]--; count[k] = count.GetValueOrDefault(k) + 1;
            if (w.Spot != null) { w.Spot.Taken = null; w.Spot = null; } w.Body.Stand(); w.At = s.Id; w.Home = k; w.Phase = 0; w.Wait = (float)_r.NextDouble() * 1.5f; w.Body.Stance = s.Kind == Kind.Floor ? 0.70f : 0.86f; w.Body.Place(s.At, s.Up, s.Next.Count > 0 ? _stops[s.Next[0]].At - s.At : s.Out);
        }
    }

    Vector3? Eyes() => Noah.I != null && IsInstanceValid(Noah.I) ? Noah.I.GlobalPosition + new Vector3(0, 1.62f, 0) : GetViewport()?.GetCamera3D()?.GlobalPosition;

    public override void _Process(double delta)
    {
        ulong t0 = Time.GetTicksUsec(); float dt = (float)delta; _beat += dt; var eyes = Eyes(); int awake = 0; Gather(dt, eyes);
        bool woke = false; Crawler? heard = null; float near = 3.4f;
        foreach (var w in _crew)
        {
            var b = w.Body; bool vis = !_places.TryGetValue(_stops[w.At].Place, out var m) || m.Visible; float d = eyes is { } e ? e.DistanceTo(b.Spot) : 0; int detail = !vis || d > 26 ? 2 : d > 9.5f ? 1 : 0;
            if (detail != b.Detail) { if (b.Detail == 2) { w.Fresh = woke = true; if (b.Working) { b.Stand(); if (w.Phase == 2 && w.Spot is { Perch: false }) { w.Phase = 1; w.Wait = 0; } } } b.Detail = detail; b.Visible = detail < 2; }
            b.Watch = d < 8 ? eyes : null; b.Room = _stops[w.At].Place;
            if (detail == 0 && d < near && Hearing.Of(b.Room) > 0.5f) { near = d; heard = b; }
        }
        Crawler.Heard = heard;
        // those that come into view are already standing clear of each other
        if (woke) foreach (var w in _crew) if (w.Fresh) { w.Fresh = false; Mind(w, 0, eyes); w.Body.StepAside(); w.Body.Settle(); }
        foreach (var w in _crew)
        {
            var b = w.Body;
            if (b.Detail == 2) { w.Owed += dt; if ((w.Tick++ + b.GetIndex()) % 12 != 0) continue; for (float q = w.Owed; q > 0; q -= 0.1f) b.Tick(Mathf.Min(q, 0.1f)); Live(w, w.Owed); w.Owed = 0; }
            else { awake++; Mind(w, dt, eyes); b.Tick(dt); Live(w, dt); }
        }
        foreach (var r in _runners) Run(r, dt, eyes);
        Awake = awake; _sum += (Time.GetTicksUsec() - t0) / 1000.0; if (++_frames >= 60) { Cost = _sum / _frames; _sum = 0; _frames = 0; }
    }

    void Run(Runner r, float dt, Vector3? eyes)
    {
        var b = r.Body; bool vis = !_places.TryGetValue(r.Place, out var m) || m.Visible; float d = eyes is { } e ? e.DistanceTo(b.Spot + Vector3.Up * 1.5f) : 9; int detail = !vis || d > 26 ? 2 : d > 9 ? 1 : 0; b.Detail = detail; b.Visible = detail < 2; b.Watch = d < 5 ? eyes : null; b.Hold = false;
        if (detail == 2) { r.Owed += dt; if (r.Tick++ % 12 != 0) return; for (float q = r.Owed; q > 0; q -= 0.1f) b.Tick(Mathf.Min(q, 0.1f)); dt = r.Owed; r.Owed = 0; }
        else
        {
            if (eyes is { } y) { var ahead = new Vector3(y.X, b.Spot.Y, y.Z) - b.Spot; b.Hold = ahead.Length() < 0.95f && ahead.Normalized().Dot(b.Facing) > 0.3f; }
            if (!b.Hold) foreach (var o in _crew) { var v = o.Body.Spot - b.Spot; if (v.LengthSquared() < 0.45f && v.Normalized().Dot(b.Facing) > 0.5f) { b.Hold = true; break; } }
            b.Tick(dt);
        }
        if (!b.Arrived) return;
        if (!r.Reading) { r.Reading = true; r.Wait = 0.8f + (float)_r.NextDouble() * 4; b.Handle(); return; }
        r.Wait -= dt; if (r.Wait > 0) return; r.Reading = false; r.Back = !r.Back; b.Go(r.Back ? r.B : r.A);
    }

    /// <summary>Two robots on one surface: the way b should move to let the other by, and how far apart they already are that way. The one that walks sets the line; if both walk, each keeps to its own right.</summary>
    (Vector3 Way, float Apart) Pass(Worker one, Worker two)
    {
        Crawler b = one.Body, o = two.Body; var r = b.Arrived != o.Arrived ? b.Arrived ? o : b : b.GetIndex() < o.GetIndex() ? b : o; var q = r == b ? o : b; var outward = _stops[r == b ? one.At : two.At].Out; bool both = !b.Arrived && !o.Arrived; var x = r.Arrived ? r.Spot - q.Spot : r.Facing.Cross(r.Upward); x -= r.Upward * x.Dot(r.Upward);
        if (x.LengthSquared() < 1e-4f) x = r.Facing.Cross(r.Upward); x = x.Normalized(); float lat = (r.Spot - q.Spot).Dot(x);
        // nearly in line with one that stands: go round it on the side of the path, not over the edge of the deck
        if (Mathf.Abs(lat) < (both ? 0.06f : 0.20f)) { if (!both && x.Dot(outward) > 0.2f) { x = -x; lat = -lat; } } else if (lat < 0) { x = -x; lat = -lat; }
        // once a side is chosen it is kept until they are past each other, also when the path turns
        var lead = r == b ? one : two; if (lead.Past == q.GetIndex() && _beat - lead.Seen < 0.5f && x.Dot(lead.Side) < -0.1f) { x = -x; lat = -lat; }
        lead.Past = q.GetIndex(); lead.Seen = _beat; lead.Side = x; return (r == b ? x : -x, lat);
    }

    /// <summary>Manners: let each other by, and make room for Noah.</summary>
    void Mind(Worker w, float dt, Vector3? eyes)
    {
        const float room = 0.62f; var b = w.Body; var s = _stops[w.At]; b.Hold = false; var aside = Vector3.Zero; bool wait = false; b.AsideSpeed = 0.42f;
        foreach (var o in _crew)
        {
            if (o == w || o.Body.Detail == 2) continue; var v = o.Body.Spot - b.Spot; float gap = v.Length(); if (gap > 1.3f || o.Body.Upward.Dot(b.Upward) < 0.6f) continue; var (way, apart) = Pass(w, o);
            // whoever is at work stays put, so the other makes all the room; otherwise half each
            float share = b.Working || b.Now == Crawler.Mode.Sleep ? 0 : o.Body.Working || o.Body.Now == Crawler.Mode.Sleep ? 1 : 0.5f; if (apart < room) aside += way * (room - apart) * share * (1 - Mathf.SmoothStep(0.72f, 1.3f, gap));
            // and nobody walks on until there is a way past
            if (b.Arrived || v.Dot(b.Facing) < 0.12f || gap > 0.95f) continue; var x = b.Facing.Cross(b.Upward).Normalized(); if (Mathf.Abs((o.Body.Standing - b.Standing).Dot(x)) < 0.50f && (o.Body.Arrived || o.Body.GetIndex() < b.GetIndex() || o.Body.Facing.Dot(b.Facing) > 0.5f)) wait = true;
        }
        if (wait) { w.Held += dt; if (w.Held < 3.2f) b.Hold = true; else if (w.Held > 6) w.Held = 0; } else w.Held = Mathf.Max(0, w.Held - dt * 0.5f);
        // a wall or a ledge has less room to spare than the deck
        aside = aside.LimitLength(b.Upward.Y > 0.7f && s.Kind == Kind.Floor ? 0.55f : 0.26f);
        // judged by where it stands now, not by where it is going: one leaving for the wall must clear his way too
        if (eyes is { } e && b.Upward.Y > 0.7f && Mathf.Abs(e.Y - 1.62f - b.Spot.Y) < 0.4f)
        {
            // clear the line he is walking along: at once when he is coming this way, politely when he only stands near
            var flat = b.Spot - e; flat.Y = 0; float near = flat.Length(), pace = _walk.Length(); var way = pace > 0.25f ? _walk / pace : near > 0.05f ? flat / near : s.Out; float ahead = flat.Dot(way), coming = pace > 0.25f && ahead > -0.5f ? 1 : 0, start = Mathf.Lerp(1.6f, 3.2f, coming), full = Mathf.Lerp(0.9f, 1.9f, coming);
            if (near < start)
            {
                var across = way.Cross(Vector3.Up).Normalized(); float lat = flat.Dot(across); var side = Mathf.Abs(lat) > 0.10f ? across * Mathf.Sign(lat) : across * (s.Out.Dot(across) >= 0 ? 1 : -1); float k = Mathf.Clamp((start - near) / (start - full), 0, 1);
                aside = (aside * (1 - k) + side * Mathf.Clamp(0.74f - Mathf.Abs(lat), 0, 0.52f) * k).LimitLength(0.55f); b.AsideSpeed = Mathf.Lerp(0.42f, 0.95f, coming * k); if (near < 1.25f && ahead > -0.2f) b.Hold = true;
            }
        }
        else if (eyes is { } e2 && !b.Arrived && e2.DistanceTo(b.Spot) < 1.0f) b.Hold = true;
        b.Aside = aside;
    }

    // ------------------------------------------------ jobs
    void Live(Worker w, float dt)
    {
        var b = w.Body; if (!b.Arrived || b.Working) return; w.Wait -= dt; if (w.Wait > 0) return;
        switch (w.Phase)
        {
            case 0: Choose(w); break;
            case 1:     // at the spot
                if (w.Spot is not { } s) { w.Phase = 0; break; }
                if (s.Perch) { b.Face(s.Face); b.Sleep(); w.Wait = 14 + (float)_r.NextDouble() * 30; w.Phase = 2; w.Sleepy = 0; break; }
                float secs = w.Do switch { Crawler.Mode.Weld => 7 + (float)_r.NextDouble() * 6, Crawler.Mode.Drill => 3.5f + (float)_r.NextDouble() * 2, _ => 4 + (float)_r.NextDouble() * 4 };
                var along = s.Normal.Cross(_stops[s.Stop].Up); if (along.LengthSquared() < 0.05f) along = b.Facing.Cross(b.Upward);
                b.Work(w.Do, s.At, s.Normal, along, secs); w.Wait = 0.8f + (float)_r.NextDouble() * 1.6f; w.Phase = 2; break;
            default:    // done: free the spot, think for a moment
                b.Stand(); if (w.Spot != null) { w.Spot.Taken = null; w.Spot.Again = _beat + 25; w.Spot = null; } w.Phase = 0; w.Wait = 0.3f + (float)_r.NextDouble() * 1.2f; break;
        }
    }

    void Choose(Worker w)
    {
        w.Sleepy += 0.09f; bool tired = w.Sleepy > 1 && _r.NextDouble() < 0.6, hull = _stops[w.At].Hull; var far = Reach(w.At, 14f); Spot? best = null; float score = -99;
        foreach (var s in _spots)
        {
            if (s.Taken != null || s.Again > _beat || !far.TryGetValue(s.Stop, out var way) || _stops[s.Stop].Hull != hull || _spots.Any(o => o.Taken != null && o.Stand.DistanceSquaredTo(s.Stand) < 0.8f)) continue;
            float v = (float)_r.NextDouble() * 2.2f - Mathf.Abs(way.Cost - 4f) * 0.14f + (s.Perch ? tired ? 4 : -5 : s.Weld ? 0.7f : 0) + (s.Place == w.Home ? 0.5f : 0); if (v > score) { score = v; best = s; }
        }
        if (best == null) { w.Wait = 1.5f + (float)_r.NextDouble() * 3; return; }
        best.Taken = w; w.Spot = best; w.Do = best.Weld ? _r.NextDouble() < 0.82 ? Crawler.Mode.Weld : Crawler.Mode.Drill : _r.NextDouble() < 0.72 ? Crawler.Mode.Inspect : Crawler.Mode.Drill;
        var ids = new List<int>(); for (int c = best.Stop; c != w.At; c = far[c].From) ids.Add(c); ids.Reverse(); var t = new Track(); t.Add(w.Body.Spot, w.Body.Upward); int prev = w.At;
        foreach (var id in ids) { Lay(t, _stops[prev], _stops[id]); prev = id; }
        // the last step is on the surface as measured, not as marked
        var up = t.EndNormal; var stand = best.Stand - up * (best.Stand - t.End).Dot(up) * (best.Perch ? 0 : 1); if (t.End.DistanceTo(stand) > 0.03f) t.To(stand, best.Perch ? best.Normal : up); if (!best.Perch) t.Add(stand + (best.Face - up * best.Face.Dot(up)) * 0.012f, up);
        w.At = best.Stop; w.Phase = 1; w.Wait = 0.35f; w.Body.Walk(t);
    }

    /// <summary>One stretch between two way points. Uses the measured surface when there is one.</summary>
    void Lay(Track t, Stop a, Stop b)
    {
        if (_fit != null && a.Place == b.Place && _places.TryGetValue(a.Place, out var m) && _fit.RootElement.TryGetProperty(m.Id, out var mod))
        {
            bool turn = false; if (!mod.TryGetProperty(a.Name + ">" + b.Name, out var line)) turn = mod.TryGetProperty(b.Name + ">" + a.Name, out line);
            if (line.ValueKind == JsonValueKind.Array)
            {
                int n = line.GetArrayLength(); var g = m.GlobalTransform;
                for (int i = 0; i < n; i++) { var q = line[turn ? n - 1 - i : i]; float F(int k) => (float)q[k].GetDouble(); t.Add(g * new Vector3(F(0), F(1), F(2)), g.Basis * new Vector3(F(3), F(4), F(5)), turn ? F(7) : F(6), turn ? F(6) : F(7)); }
                return;
            }
        }
        t.To(b.At, b.Up);
    }

    /// <summary>Everywhere a robot can walk to within some metres.</summary>
    Dictionary<int, (float Cost, int From)> Reach(int start, float limit)
    {
        var got = new Dictionary<int, (float Cost, int From)> { [start] = (0, start) }; var q = new PriorityQueue<int, float>(); q.Enqueue(start, 0);
        while (q.TryDequeue(out var c, out var cost))
        {
            if (cost > got[c].Cost + 1e-4f) continue;
            foreach (var n in _stops[c].Next) { float k = cost + _stops[c].At.DistanceTo(_stops[n].At) + 0.05f; if (k < limit && (!got.TryGetValue(n, out var o) || k < o.Cost)) { got[n] = (k, c); q.Enqueue(n, k); } }
        }
        return got;
    }
}

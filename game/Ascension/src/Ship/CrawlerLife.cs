using Godot;

namespace Ascension;

/// <summary>The low runner that carries trays of written glass along the edge of the path.</summary>
public partial class Carrier : Node3D
{
    public float Pace = 0.62f; public bool Hold; public int Detail; public Vector3? Watch; public string Room = "";
    public bool Arrived => _track == null && _handle <= 0;
    Node3D? _body, _tray, _eye; MeshInstance3D? _slab; readonly List<Node3D> _wheels = new(); Vector3 _trayHome, _bodyHome; Track? _track; float _s, _v, _roll, _handle, _t, _level = 1, _pitch, _look; Vector3 _at, _up = Vector3.Up, _fwd = Vector3.Forward; bool _dead; int _skip; float _owed; Sfx.Lead? _rolls;
    const float HandleTime = 3.4f;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; const string path = "res://assets/models/props/carrier.glb";
        if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } p) { _dead = true; return; }
        var m = p.Instantiate<Node3D>(); AddChild(m); FineMats.Dress(m, 2.4f, 0.45f, 0.70f); FineMats.Dust(2.4f, 0.45f, 0.70f, 0.22f); Casters.Swap(m, "props_carrier");
        _body = m.FindChild("mv_body", true, false) as Node3D; _tray = m.FindChild("mv_tray", true, false) as Node3D; _eye = m.FindChild("mv_eye", true, false) as Node3D; _slab = m.FindChild("glow_slab", true, false) as MeshInstance3D;
        for (int i = 1; i <= 4; i++) if (m.FindChild($"mv_wheel{i}", true, false) is Node3D w) _wheels.Add(w);
        if (_tray != null) _trayHome = _tray.Position; if (_body != null) _bodyHome = _body.Position; else _dead = true; _t = GD.Randf() * 20;
    }
    public Vector3 Spot => _at; public Vector3 Facing => _fwd;
    public void Go(Track t) { if (t.Count < 2) return; _track = t; _s = 0; _v = 0; t.Smooth(0, 0.1f, out _at, out _up, out _fwd); _fwd = _fwd.Normalized(); }
    /// <summary>Lift the tray to be read, hold it, set it down.</summary>
    public void Handle() { _handle = HandleTime; if (Detail == 0 && Hearing.Of(Room) > 0.5f) Sfx.I?.At("tray_slide", this, -33, 1, 5); }

    public void Tick(float dt)
    {
        if (_dead) return; dt = Mathf.Min(dt, 0.1f); if (Detail == 0 && _v > 0.01f && Sfx.I != null) (_rolls ??= Sfx.I.Led("cart_roll", this, -7, 6, 6, 5, Room)).Set(_v / 0.62f, 0.90f + 0.14f * _v / 0.62f); if (Detail == 1) { _owed += dt; if (++_skip % 3 != 0) return; dt = _owed; _owed = 0; }
        _t += dt; float before = _v;
        if (_track != null)
        {
            float left = _track.Length - _s, want = Hold ? 0 : Mathf.Min(Pace, Mathf.Sqrt(2 * 0.7f * Mathf.Max(0, left)) + 0.01f); _v = Mathf.MoveToward(_v, want, dt * (Hold ? 2.2f : 0.8f)); _s += _v * dt; _track.Smooth(_s, 0.1f, out _at, out _up, out var d); if (d.LengthSquared() > 1e-5f) _fwd = d.Normalized();
            if (left < 0.01f) { _track = null; _v = 0; }
        }
        if (_handle > 0) { _handle -= dt; if (_handle <= 0 && Detail == 0 && Hearing.Of(Room) > 0.5f) Sfx.I?.At("tray_slide", this, -34, 1.1f, 5); }
        if (Detail >= 2) return;
        var x = _fwd.Cross(_up).Normalized(); GlobalTransform = new Transform3D(new Basis(x, _up, x.Cross(_up)), _at); _roll += _v * dt / 0.026f; foreach (var w in _wheels) w.Basis = new Basis(Vector3.Right, -_roll);
        _pitch = Mathf.Lerp(_pitch, Mathf.Clamp((_v - before) / Mathf.Max(dt, 1e-3f) * 0.03f, -0.05f, 0.05f), 1 - Mathf.Exp(-dt * 8)); _body!.Transform = new Transform3D(new Basis(Vector3.Right, _pitch), _bodyHome + new Vector3(0, Mathf.Sin(_t * 31) * 0.0005f * _v / 0.6f, 0));
        float up = _handle > 0 ? Mathf.SmoothStep(0, 0.5f, HandleTime - _handle) * Mathf.SmoothStep(0, 0.5f, _handle) : 0; if (_tray != null) _tray.Position = _trayHome + new Vector3(0, 0.055f * up, 0);
        float glow = up > 0.5f ? 1.6f + 0.8f * Mathf.Sin(_t * 23) * Mathf.Sin(_t * 7.3f) : 0.55f; if (Mathf.Abs(glow - _level) > 0.03f) { _level = Mathf.Lerp(_level, glow, 1 - Mathf.Exp(-dt * 12)); _slab?.SetInstanceShaderParameter(Nm.Of("level"), _level); }
        float yaw = 0.4f * Mathf.Sin(_t * 0.7f) * Mathf.Sin(_t * 1.9f); if (Watch is { } e && e.DistanceTo(_at) < 3) { var q = GlobalTransform.AffineInverse() * e; yaw = Mathf.Clamp(Mathf.Atan2(-q.X, -q.Z), -0.7f, 0.7f); }
        _look = Mathf.Lerp(_look, yaw, 1 - Mathf.Exp(-dt * 8)); if (_eye != null) _eye.Basis = new Basis(Vector3.Up, _look);
    }
}

/// <summary>
/// The working day of every crawler. Each stop has its own crew that never leaves it: they come and go by small round ports in the walls, not by the doors.
/// They walk the ways of CrawlNet, floor to wall to ceiling, one to a stretch, and keep out of each other's reach and out of Noah's way.
/// Add one to the scene after the Ark: AddChild(new CrawlerLife()).
/// </summary>
public partial class CrawlerLife : Node3D
{
    public static CrawlerLife? I { get; private set; }
    /// <summary>The most robots there are at once. Only stops that are drawn have any.</summary>
    public int Robots = 38, Carriers = 6;
    /// <summary>Average cost over the last sixty frames, in milliseconds.</summary>
    public double Cost { get; private set; }
    /// <summary>Robots drawn and moving now.</summary>
    public int Awake { get; private set; }
    /// <summary>Every robot that is out and about in a stop that is drawn.</summary>
    public IReadOnlyList<Crawler> All => _all;

    enum Do { Think, Walk, Job, Look, Rest, Lie, Peek, Come, Leave }
    sealed class Hand
    {
        public Crawler Body = null!; public CrawlNet.Stand? At; public CrawlNet.Way? On, Next; public readonly List<CrawlNet.Way> Plan = new(); public CrawlNet.Place? Goal; public CrawlNet.Way? Claim; public Do Now; public float Wait, Held, Calm, Shy, Awake, Stare; public Hole? Port; public bool Home, Run; public int Trips;
        /// <summary>It stands and has nothing that keeps it there.</summary>
        public bool Idle => On == null && Now is Do.Think or Do.Rest;
    }
    sealed class Hole { public CrawlNet.Port Data = null!; public CrawlerPort Lid = null!; public Hand? For; public float Next, Rest = 30; public bool Works => Data.Exit != null; }
    sealed class Runner { public Carrier Body = null!; public Track A = null!, B = null!; public bool Back, Reading; public float Wait, Owed; public int Tick; }
    sealed class Crew { public string Key = ""; public ArkModule Stop = null!; public CrawlNet Net = null!; public Transform3D G, In; public readonly List<Hand> Hands = new(); public readonly List<Hole> Holes = new(); public Runner? Runner; public bool Up; public float Gone; public int Want; }

    readonly List<Crew> _crews = new(); readonly Stack<Crawler> _spare = new(); readonly List<Crawler> _all = new(); int _made; readonly Random _r = new(); WeldFx _fx = null!; double _sum; int _frames; float _clock;
    float Rnd(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _fx = new WeldFx(); AddChild(_fx); if (Ark.I != null) CallDeferred(nameof(FromArk)); }
    void FromArk() { if (Ark.I != null) Begin(Ark.I.Places); }

    /// <summary>Give every stop that has been measured its ports and a crew.</summary>
    public void Begin(Dictionary<string, ArkModule> places)
    {
        int carts = 0;
        foreach (var (key, m) in places)
        {
            if (CrawlNet.Of(m.Id) is not { } net) continue; var c = new Crew { Key = key, Stop = m, Net = net, G = m.GlobalTransform, In = m.GlobalTransform.AffineInverse() }; _crews.Add(c);
            foreach (var p in net.Ports) { var lid = new CrawlerPort { Name = $"port_{c.Holes.Count}", Transform = p.At, Room = key }; m.AddChild(lid); c.Holes.Add(new Hole { Data = p, Lid = lid, Next = Rnd(4, 24) }); }
            int n = net.Places.Length; c.Want = n < 3 ? 0 : Math.Clamp(Mathf.RoundToInt(n * 0.32f), 2, m.Id == "crawler_bay" ? 7 : 8);
            if (net.Lanes.Count > 0 && carts < Carriers)
            {
                var lane = net.Lanes[_r.Next(net.Lanes.Count)]; Track a = new(), b = new(); foreach (var q in lane) a.Add(c.G * q, c.G.Basis.Y); foreach (var q in lane.Reverse()) b.Add(c.G * q, c.G.Basis.Y); var cart = new Carrier { Detail = 2, Visible = false, Room = key }; AddChild(cart); cart.Go(a); c.Runner = new Runner { Body = cart, A = a, B = b }; carts++;
            }
        }
        GD.Print($"[crawlers] {_crews.Count} crews, {_crews.Sum(c => c.Net.Places.Length)} places, {_crews.Sum(c => c.Net.Ways.Count)} ways, {_crews.Sum(c => c.Holes.Count)} ports, {carts} carriers");
    }

    // ------------------------------------------------ a crew wakes when its stop is about to be seen, and lends its bodies to others when it is not
    Crawler? Lend()
    {
        if (_spare.Count == 0 && _made >= Robots && _crews.Where(x => !x.Up && x.Hands.Count > 0).MaxBy(x => x.Gone) is { } gone) Rest(gone); if (_spare.TryPop(out var had)) return had; if (_made >= Robots) return null; _made++; var b = new Crawler { Auto = false, Fx = _fx, Pace = Rnd(0.29f, 0.40f), Detail = 2, Visible = false }; AddChild(b); return b;
    }
    void Wake(Crew c)
    {
        c.Up = true; c.Gone = 0; if (c.Hands.Count > 0 || c.Want == 0) return; var free = c.Net.Places.Where(p => p.Heads.Any(h => h != null)).OrderBy(_ => _r.Next()).ToList(); var ports = c.Holes.Where(h => h.Works).ToList();
        foreach (var o in ports) { o.For = null; o.Lid.Want = 0; o.Next = Rnd(3, 22); }
        for (int i = 0; i < c.Want; i++)
        {
            if (Lend() is not { } b) break; var h = new Hand { Body = b, Shy = Rnd(0, 6), Awake = Rnd(20, 90) }; b.Room = c.Key; b.Haze(c.Stop.Id is "stack_walk" or "core_bridge"); b.Hurry = 1; b.Duck = b.Hold = false; b.Watch = null;
            // one of them at home in every other port, so that somebody comes out before long
            if (i < ports.Count && _r.NextDouble() < 0.7) { Tuck(c, h, ports[i]); c.Hands.Add(h); continue; }
            var p = free.FirstOrDefault(q => c.Hands.All(o => Off(o, q.At)) && ToNoah(c.G * q.At) > 1.6f); if (p == null) { _spare.Push(b); continue; } free.Remove(p); var s = p.Heads.Where(x => x != null).OrderBy(_ => _r.Next()).First()!; h.At = s; b.Take(s, c.G); c.Hands.Add(h);
            // nobody starts the day all at once: some are half way, some at work, some resting
            double k = _r.NextDouble(); if (k < 0.45 && p.Out.Where(w => w.From == s && !w.Turn && Free(c, h, w)).OrderBy(_ => _r.Next()).FirstOrDefault() is { } w0) { h.On = w0; h.At = w0.To; h.Goal = w0.To.Of; h.Now = Do.Walk; b.Go(w0, c.G, false, w0.Length * Rnd(0.15f, 0.8f)); } else if (k < 0.75 && s.Job) Toil(c, h); else { h.Now = Do.Rest; h.Wait = Rnd(0.5f, 5); }
        }
    }
    void Tuck(Crew c, Hand h, Hole o) { h.Now = Do.Lie; h.Port = o; h.At = null; h.On = h.Next = null; h.Goal = null; h.Plan.Clear(); h.Home = false; h.Body.Lie(o.Data.Exit!, c.G); h.Wait = Rnd(5, 30); }
    void Rest(Crew c) { foreach (var h in c.Hands) { h.Body.Stand(); h.Body.Visible = false; h.Body.Detail = 2; _spare.Push(h.Body); } c.Hands.Clear(); foreach (var o in c.Holes) { o.For = null; o.Lid.Close(); } }

    // ------------------------------------------------ Noah
    Vector3? _eyes; Vector3 _walk, _lastEyes, _look; bool _had; string _here = "";
    Vector3? Eyes() => Noah.I != null && IsInstanceValid(Noah.I) ? Noah.I.GlobalPosition + new Vector3(0, 1.62f, 0) : GetViewport()?.GetCamera3D()?.GlobalPosition;
    void Feel(float dt)
    {
        _eyes = Eyes(); if (_eyes is not { } e) return; var v = _had && dt > 0 ? (e - _lastEyes) / dt : Vector3.Zero; v.Y = 0; if (v.Length() > 6) v = Vector3.Zero; _walk = _walk.Lerp(v, 1 - Mathf.Exp(-dt * 7)); _lastEyes = e; _had = true; _here = Ark.I is not { } ark ? "" : ark.Here != "" ? ark.Here : ark.Locate(e);
        if (GetViewport()?.GetCamera3D() is { } cam) _look = -cam.GlobalBasis.Z;
    }
    /// <summary>How far a point is from his body, now or some seconds on if he keeps walking.</summary>
    float ToNoah(Vector3 p, float later = 0) { if (_eyes is not { } e) return 99; var q = e + _walk * later; p.Y = Mathf.Max(0, Mathf.Max(e.Y - 1.45f - p.Y, p.Y - e.Y - 0.1f)); return new Vector3(p.X - q.X, p.Y, p.Z - q.Z).Length(); }

    /// <summary>He works at something and this lies in the picture, close by: nobody stands between his hands and his eyes.</summary>
    bool InHisLight(Vector3 p) { if (Noah.I is not { AtStation: true } || GetViewport()?.GetCamera3D() is not { } cam) return false; var v = p - cam.GlobalPosition; float l = v.Length(); return l < 2.3f && v.Dot(_look) > 0.55f * l; }

    /// <summary>How far a point is from where he is and where the next few steps take him.</summary>
    float Before(Vector3 p)
    {
        if (_eyes is not { } e) return 99; float up = Mathf.Max(0, Mathf.Max(e.Y - 1.45f - p.Y, p.Y - e.Y - 0.1f)); var a = new Vector2(p.X - e.X, p.Z - e.Z); var v = new Vector2(_walk.X, _walk.Z) * 2.2f; float k = v.LengthSquared() < 0.01f ? 0 : Mathf.Clamp(a.Dot(v) / v.LengthSquared(), 0, 1); return new Vector2((a - v * k).Length(), up).Length();
    }

    // ------------------------------------------------ keeping apart
    const float Apart = 0.80f;
    /// <summary>The room a robot takes: where it stands, or what is left of its way and the next.</summary>
    static ReadOnlySpan<Vector3> Taken(Hand o)
    {
        // asked some hundred times a frame: always the same list, to be read at once and not kept
        int k = 0; void Put(Vector3 p) { if (k == _took.Length) Array.Resize(ref _took, k * 2); _took[k++] = p; }
        if (o.Claim != null) foreach (var p in o.Claim.Near) Put(p); if (o.On == null) { if (o.At != null) Put(o.At.Of.At); return _took.AsSpan(0, k); }
        var w = o.On; float a = o.Body.On == w ? o.Body.Along / Mathf.Max(w.Length, 1e-3f) : 0; int n = w.Near.Length; bool back = o.Body.On == w && o.Body.Backwards; int i0 = back ? 0 : Math.Max(0, (int)(a * (n - 1)) - 2), i1 = back ? Math.Min(n - 1, (int)(a * (n - 1)) + 3) : n - 1;
        for (int i = i0; i <= i1; i++) Put(w.Near[i]); if (o.Next != null) foreach (var p in o.Next.Near) Put(p); return _took.AsSpan(0, k);
    }
    static Vector3[] _took = new Vector3[128];
    static bool Off(Hand o, Vector3 at) { foreach (var v in Taken(o)) if (v.DistanceTo(at) <= Apart) return false; return true; }
    /// <summary>Can this way be walked now: nobody in reach of it, no lid in the way, and Noah not about to cross it?</summary>
    bool Free(Crew c, Hand h, CrawlNet.Way w)
    {
        if (Lidded(c, h, w)) return false; if (w.Turn) return true;
        foreach (var o in c.Hands) { if (o == h) continue; foreach (var p in Taken(o)) foreach (var q in w.Near) if (p.DistanceSquaredTo(q) < Apart * Apart && !(q == w.Near[0] && w.Near.Length > 2)) return false; }
        if (c.Runner is { } r) foreach (var q in w.Near) { var g = c.G * q; if (g.DistanceTo(r.Body.Spot) < 0.62f || g.DistanceTo(r.Body.Spot + r.Body.Facing * 0.6f) < 0.55f) return false; }
        if (c.Key != _here || w.Clear > 0.45f || _eyes is not { } e) return true; float time = w.Length / (h.Body.Pace * (h.Run ? 1.9f : 0.9f)) + 0.4f, sp = _walk.Length(), still = sp < 0.25f ? 0.85f : 1.0f;
        // over the floor he walks on only behind his back, or well ahead of him
        if (w.Clear < 0.3f && !h.Run) foreach (var q in w.Near) { var g = c.G * q; if (ToNoah(g) < 2.4f) return false; if (sp < 0.3f) continue; var v = new Vector3(g.X - e.X, 0, g.Z - e.Z); if (v.Dot(_walk) > 0.2f * sp * v.Length() && v.Length() < sp * time * 1.15f + 1) return false; }
        foreach (var q in w.Near) { var g = c.G * q; for (float t = 0; t <= time; t += 0.5f) if (ToNoah(g, t) < still) return false; }
        return true;
    }
    /// <summary>Nobody else in reach of this stretch of a way.</summary>
    static bool Clear(Crew c, Hand h, CrawlNet.Way w, int i0, int i1) { foreach (var o in c.Hands) if (o != h) foreach (var p in Taken(o)) for (int i = i0; i <= i1; i++) if (p.DistanceSquaredTo(w.Near[i]) < Apart * Apart) return false; return true; }
    /// <summary>A lid that stands open, or is on its way, keeps others off.</summary>
    static bool Lidded(Crew c, Hand h, CrawlNet.Way w) { foreach (var o in c.Holes) if ((!o.Lid.Shut || o.For != null) && (o.Lid.Up && o.Lid.Want >= 1 && (o.For == h || InSweep(o, h)) ? o.Data.OnOpen : o.Data.OnSweep).Contains(w)) return true; return false; }
    static bool Swept(Crew c, Hole o, Hand? but) { foreach (var x in c.Hands) if (x != but && InSweep(o, x)) return true; return false; }
    static bool InSweep(Hole o, Hand x) => x.On != null && (o.Data.OnSweep.Contains(x.On) || x.On == o.Data.Exit) || x.Next != null && o.Data.OnSweep.Contains(x.Next) || x.On == null && x.At != null && o.Data.StandSweep.Contains((x.At.Of.Id, x.At.Head));

    // ------------------------------------------------ every frame
    public override void _Process(double delta)
    {
        ulong t0 = Time.GetTicksUsec(); float dt = (float)delta; _clock += dt; Feel(dt); Crawler? heard = null; float near = 3.4f; _all.Clear();
        foreach (var c in _crews)
        {
            bool vis = c.Stop.Visible; if (vis && !c.Up) Wake(c); else if (!vis && c.Up) c.Up = false; if (!vis) { if (c.Hands.Count > 0 && (c.Gone += dt) > 20) Rest(c); if (c.Runner is { } q && q.Body.Visible) { q.Body.Visible = false; q.Body.Detail = 2; } if (c.Hands.Count == 0) continue; }
            foreach (var h in c.Hands)
            {
                var b = h.Body; float d = _eyes is { } e ? e.DistanceTo(b.Spot) : 0; int detail = !vis || d > 30 ? 2 : d > 11 ? 1 : 0; bool show = detail < 2 && !(h.Now == Do.Lie && (h.Port?.Lid.Open ?? 0) < 0.02f); if (b.Detail == 2 && detail < 2 && b.Working) { b.Stand(); h.Now = Do.Rest; h.Wait = 0.4f; } b.Detail = detail; b.Visible = show; b.Watch = d < 9 && c.Key == _here ? _eyes : null;
                if (show) { _all.Add(b); if (detail == 0 && d < near && Hearing.Of(c.Key) > 0.5f) { near = d; heard = b; } }
            }
            foreach (var h in c.Hands) { Live(c, h, dt); h.Body.Tick(dt); }
            foreach (var o in c.Holes) Work(c, o, dt); if (c.Runner is { } r && vis) Run(c, r, dt);
        }
        Crawler.Heard = heard; Awake = _all.Count; _sum += (Time.GetTicksUsec() - t0) / 1000.0; if (++_frames >= 60) { Cost = _sum / _frames; _sum = 0; _frames = 0; }
    }

    void Live(Crew c, Hand h, float dt)
    {
        var b = h.Body; h.Shy -= dt; h.Awake -= dt; b.Hold = false; float d = c.Key == _here ? ToNoah(b.Spot) : 99;
        if (h.On != null) { Walk(c, h, dt, d); return; }
        if (h.Now is Do.Lie or Do.Peek) return;                         // the port sees to these
        // he comes straight at it: away, or down flat until he is past
        bool light = c.Key == _here && InHisLight(b.Spot), close = light || d < 1.05f || d < 2.2f && _walk.Length() > 0.3f && ToNoah(b.Spot, 0.8f) < 0.75f; b.Duck = false; if (close && (light || h.At!.Of.Clear < 0.9f)) { if (!h.Run && Flee(c, h)) return; b.Duck = !b.Working; if (h.Now is Do.Think) return; }
        bool greet = h.Shy < 0 && d < 3.1f && _eyes is { } e0 && (_look.Dot((b.Spot - e0).Normalized()) > 0.4f || d < 1.8f);
        if (h.Now == Do.Job) { if (b.Working && !(greet && b.Now == Crawler.Mode.Inspect)) return; if (b.Working) b.Stand(); h.Now = Do.Think; h.Wait = Rnd(0.4f, 1.6f); }
        if (h.Plan.Count > 0) { Step(c, h, dt); return; } if (h.Home) { Enter(c, h, dt); return; }
        // somebody walks in: look up, turn to him, follow him with the eyes
        if (h.Now is Do.Think or Do.Rest && greet) { Notice(c, h, _eyes!.Value); return; }
        if (h.Now == Do.Look) { h.Stare += dt; if (h.Stare > 0.7f && h.Stare - dt <= 0.7f && _r.NextDouble() < 0.6) { b.Tap(); if (_r.NextDouble() < 0.5) b.Chirp(-20); } if (d > 3.8f) h.Wait = Mathf.Min(h.Wait, 0.4f); }
        if ((h.Wait -= dt) > 0) return; if (b.Now == Crawler.Mode.Sleep) b.Stand();
        if (h.Now == Do.Look) { h.Shy = Rnd(14, 34); h.Now = Do.Think; h.Wait = Rnd(0.1f, 0.6f); return; }
        Choose(c, h);
    }

    /// <summary>On its way. Joins the next stretch on without stopping; turns back or hurries when Noah comes.</summary>
    void Walk(Crew c, Hand h, float dt, float d)
    {
        var b = h.Body; b.Duck = false; if (h.Next != null && b.On == h.Next) { h.On = h.Next; h.At = h.On.To; h.Next = null; h.Run = h.Run && d < 2.6f; }
        if (b.Arrived) { h.On = null; if (h.Now == Do.Come) { h.At = b.Stood; h.Now = Do.Think; h.Wait = Rnd(0.1f, 0.5f); h.Shy = Mathf.Max(h.Shy, 2); h.Port = null; h.Trips = 0; return; } if (h.Now == Do.Leave) return; if (b.Stood is { } s) h.At = s; if (h.Plan.Count > 0 && !b.Backwards) { Step(c, h, dt); return; } h.Plan.Clear(); Arrive(c, h); return; }
        b.Hurry = h.Run ? 1.9f : 1; if (h.Now is Do.Come or Do.Leave) { b.Hurry = 0.72f; return; }
        if (d < 3.4f && h.On!.Clear < 0.45f && !h.On.Turn)
        {
            // caught where he wants to walk: off by the shorter way, on or back, as fast as its legs go
            var w = h.On; int n = w.Near.Length, at = Math.Clamp((int)Mathf.Round(b.Along / Mathf.Max(w.Length, 1e-3f) * (n - 1)), 0, n - 1), on = 0, back = 0; for (int i = 0; i < n; i++) if (Before(c.G * w.Near[i]) < 0.82f) { if (i >= at) on = i - at + 1; if (i <= at) back = Math.Max(back, at - i + 1); }
            if (on > 0 || back > 0) { b.Hurry = 2.6f; int go = b.Backwards ? back : on, other = b.Backwards ? on : back; if (other + 1 < go && h.Calm <= 0 && Clear(c, h, w, b.Backwards ? at : 0, b.Backwards ? n - 1 : at)) { b.TurnBack(); h.Next = null; h.Plan.Clear(); h.Calm = 1.2f; h.At = b.Backwards ? w.From : w.To; } }
        }
        h.Calm -= dt; if (h.Next == null && h.Plan.Count > 0 && !b.Backwards && b.Next == null && b.Left < 0.24f && !Gate(c, h) && Free(c, h, h.Plan[0])) { h.Next = h.Plan[0]; h.Plan.RemoveAt(0); b.Then(h.Next); }
    }
    /// <summary>Must it wait here for a lid to open?</summary>
    bool Gate(Crew c, Hand h) => h.Home && h.Port is { } o && !o.Lid.Up && (h.Plan.Count == 0 || o.Data.OnSweep.Contains(h.Plan[0]) || o.Data.StandSweep.Contains((h.Plan[0].To.Of.Id, h.Plan[0].To.Head)));

    void Step(Crew c, Hand h, float dt)
    {
        if (Gate(c, h)) { h.Port!.For = h; h.Port.Lid.Want = c.Hands.Any(o => o != h && InSweep(h.Port, o)) || InSweep(h.Port, h) ? 0 : 1; if ((h.Held += dt) > 14) GiveUp(h); return; }
        var w = h.Plan[0]; if (Free(c, h, w)) { h.Plan.RemoveAt(0); h.On = w; h.At = w.To; h.Now = h.Now == Do.Look ? Do.Look : Do.Walk; h.Held = 0; h.Body.Go(w, c.G); return; }
        // in the way of somebody who only rests: a nudge is enough
        if ((h.Held += dt) > 0.8f) foreach (var o in c.Hands) if (o != h && o.Idle && o.Plan.Count == 0 && o.At != null && w.Near.Any(q => q.DistanceTo(o.At.Of.At) < Apart)) o.Wait = Mathf.Min(o.Wait, 0.05f);
        if (h.Held > (h.Home ? 9 : 2.6f)) { GiveUp(h); h.Now = Do.Think; h.Wait = Rnd(0.2f, 1.2f); }
    }
    static void GiveUp(Hand h) { h.Plan.Clear(); h.Goal = null; h.Held = 0; if (h.Home) { h.Home = false; if (h.Port is { } o && o.For == h) { o.For = null; o.Lid.Want = 0; } h.Port = null; } }

    void Arrive(Crew c, Hand h)
    {
        h.Run = false; h.Body.Hurry = 1; h.Held = 0; if (h.Home) { h.Now = Do.Think; Enter(c, h, 0); return; } if (h.Now == Do.Look) { h.Wait = Rnd(2.2f, 5f); h.Stare = 0; return; }
        h.Trips++; if (h.At is { Job: true } && _r.NextDouble() < 0.8) { Toil(c, h); return; } h.Now = Do.Rest; h.Wait = Rnd(1.2f, 5f);
        if (h.Awake < 0 && h.At is { Low: > 0.07f } && c.Hands.All(o => o.Body.Now != Crawler.Mode.Sleep)) { h.Awake = Rnd(60, 160); h.Wait = Rnd(14, 30); h.Body.Sleep(); }
    }
    /// <summary>In front of its port, going home: in backwards, and the lid down.</summary>
    void Enter(Crew c, Hand h, float dt)
    {
        var o = h.Port!; if (h.At!.Of != o.Data.Front || h.At.Head != o.Data.Head) { GiveUp(h); return; } if (!o.Lid.Up) { o.For = h; o.Lid.Want = c.Hands.Any(x => x != h && InSweep(o, x)) || InSweep(o, h) ? 0 : 1; if ((h.Held += dt) > 12) { GiveUp(h); h.Wait = 0.5f; } return; }
        h.Now = Do.Leave; h.On = o.Data.Exit; h.Body.Go(o.Data.Exit!, c.G, true);
    }

    void Toil(Crew c, Hand h)
    {
        var s = h.At!; var b = h.Body; double k = _r.NextDouble(); int sparks = c.Hands.Count(o => o != h && o.Body.Now is Crawler.Mode.Weld or Crawler.Mode.Drill); var how = k < 0.36 && sparks < 2 ? Crawler.Mode.Weld : k < 0.46 && sparks < 2 ? Crawler.Mode.Drill : Crawler.Mode.Inspect;
        h.Now = Do.Job; b.Work(how, c.G * s.At, c.G.Basis * s.Normal, c.G.Basis * s.Along, how switch { Crawler.Mode.Weld => Rnd(6, 11), Crawler.Mode.Drill => Rnd(3, 5), _ => Rnd(3.5f, 8) });
    }

    /// <summary>Turn to him and look up.</summary>
    void Notice(Crew c, Hand h, Vector3 e)
    {
        h.Now = Do.Look; h.Wait = Rnd(2.2f, 5f); h.Stare = 0; h.Shy = 20; if (h.Body.Now == Crawler.Mode.Sleep) h.Body.Stand(); var s = h.At!; var to = c.In * e - s.Of.At; to = (to - s.Of.Up * to.Dot(s.Of.Up)).Normalized(); if (s.Fwd.Dot(to) > 0.6f) return;
        var got = c.Net.Reach(s, 1.4f, w => !w.Turn || Lidded(c, h, w)); var best = s; foreach (var x in got.Keys) if (x.Of == s.Of && x.Fwd.Dot(to) - got[x].Cost * 0.15f > best.Fwd.Dot(to) - (best == s ? 0 : got[best].Cost * 0.15f) + 0.05f) best = x; if (best != s) h.Plan.AddRange(CrawlNet.Trace(got, best));
    }
    /// <summary>Out of his way, at a run.</summary>
    bool Flee(Crew c, Hand h)
    {
        if (h.Body.Working && h.Body.Now != Crawler.Mode.Inspect) return false; h.Run = true; var got = c.Net.Reach(h.At!, 4.5f, w => !Free(c, h, w)); CrawlNet.Stand? best = null; float score = 0; foreach (var (s, v) in got) { if (v.By == null || s.Of == h.At!.Of || Busy(c, h, s.Of)) continue; var g = c.G * s.Of.At; if (InHisLight(g)) continue; float k = Mathf.Min(ToNoah(g), 3) + Mathf.Min(ToNoah(g, 1.5f), 3) - v.Cost * 0.5f + s.Of.Clear; if (Mathf.Min(ToNoah(g), ToNoah(g, 1.5f)) > 1.2f && k > score) { score = k; best = s; } }
        if (best == null) { h.Run = false; return false; } if (h.Home) GiveUp(h); h.Body.Stand(); h.Plan.Clear(); h.Plan.AddRange(CrawlNet.Trace(got, best)); h.Goal = best.Of; h.Now = Do.Walk; Step(c, h, 0); return true;
    }
    static bool Busy(Crew c, Hand h, CrawlNet.Place p) { foreach (var o in c.Hands) if (o != h && (o.Goal is { } g && g.At.DistanceSquaredTo(p.At) < Apart * Apart || o.At is { } a && a.Of.At.DistanceSquaredTo(p.At) < Apart * Apart)) return true; return false; }

    /// <summary>What to do next: some small job a few metres off, by a way worth watching, where he can see it.</summary>
    void Choose(Crew c, Hand h)
    {
        var from = h.At!; if (Homeward(c, h)) return; var got = c.Net.Reach(from, 15f, w => Lidded(c, h, w)); CrawlNet.Stand? best = null; float score = -99; bool here = c.Key == _here; var seen = new Dictionary<CrawlNet.Stand, float>(); float Show(CrawlNet.Stand s) { if (seen.TryGetValue(s, out var v)) return v; v = got[s].By is { } w ? Show(w.From) + w.Show : 0; return seen[s] = v; }
        foreach (var (s, v) in got)
        {
            if (v.By == null || s.Of == from.Of || Busy(c, h, s.Of)) continue; float near = here ? ToNoah(c.G * s.Of.At) : 5; if (near < 1.1f || here && InHisLight(c.G * s.Of.At)) continue;
            float k = Rnd(0, 2.4f) - Mathf.Abs(v.Cost - 4.2f) * 0.15f + (s.Job ? 1.1f : 0) + Mathf.Min(Show(s), 4) * (here ? 0.34f : 0.12f) + Mathf.Min(s.Of.Seen, 5) * 0.12f - (s.Of.Up.Y > 0.7f ? 0.5f : 0) + (here && near is > 1.6f and < 6.5f ? 0.7f : 0); if (k > score) { score = k; best = s; }
        }
        if (best == null) { h.Now = Do.Rest; h.Wait = Rnd(1, 3); return; } h.Goal = best.Of; h.Now = Do.Walk; h.Held = 0; h.Plan.Clear(); h.Plan.AddRange(CrawlNet.Trace(got, best)); Step(c, h, 0);
    }

    // ------------------------------------------------ the ports
    /// <summary>Now and then one goes home, when enough of them are about.</summary>
    bool Homeward(Crew c, Hand h)
    {
        if (h.Trips < 4 || _r.NextDouble() > 0.30 || c.Hands.Count(x => x.Now is not (Do.Lie or Do.Peek)) < Math.Max(2, c.Want - 2)) return false;
        foreach (var o in c.Holes)
        {
            if (!o.Works || o.Next > 0 || o.For != null || !o.Lid.Shut || c.Hands.Any(x => x.Port == o) || o.Data.Front!.Heads[o.Data.Head] is not { } door || Busy(c, h, o.Data.Front) || c.Key == _here && ToNoah(c.G * o.Data.Front.At) < 1.4f) continue;
            var got = c.Net.Reach(h.At!, 14f, w => o.Data.OnOpen.Contains(w)); if (!got.ContainsKey(door)) continue; var plan = CrawlNet.Trace(got, door); int gate = plan.FindIndex(w => o.Data.OnSweep.Contains(w) || o.Data.StandSweep.Contains((w.To.Of.Id, w.To.Head))); var wait = gate < 0 ? door : plan[gate].From; if (o.Data.StandSweep.Contains((wait.Of.Id, wait.Head))) continue;
            h.Trips = 0; h.Home = true; h.Port = o; h.Goal = o.Data.Front; h.Plan.Clear(); h.Plan.AddRange(plan); h.Now = Do.Think; h.Held = 0; if (plan.Count == 0) Enter(c, h, 0); else Step(c, h, 0); return true;
        }
        return false;
    }
    void Work(Crew c, Hole o, float dt)
    {
        o.Lid.Tick(dt); if (!o.Works) return; if (o.Lid.Shut) o.Next -= dt; else if (o.Lid.Open > 0.5f) o.Next = o.Rest; Hand? h = null; foreach (var x in c.Hands) if (x.Port == o && x.Now is Do.Lie or Do.Peek or Do.Come or Do.Leave) { h = x; break; } if (h == null) { if (o.For is { } f && (!f.Home || f.Port != o)) o.For = null; if (o.For == null && !o.Lid.Shut && !Swept(c, o, null)) o.Lid.Want = 0; return; }
        bool clear = !Swept(c, o, h), room = !Busy(c, h, o.Data.Front!); float near = c.Key == _here ? ToNoah(c.G * o.Data.Front!.At) : 9;
        switch (h.Now)
        {
            case Do.Lie:
                h.Wait -= dt; o.For = null; o.Lid.Want = 0; if (h.Wait > 0 || o.Next > 0 || !c.Up || !clear || !room || near < 1.5f || !Lane(c, h, o)) return; h.Now = Do.Peek; h.Wait = Rnd(0.9f, 2.6f); h.Claim = o.Data.Exit; o.For = h; o.Lid.Want = 0.17f; break;
            case Do.Peek:       // a crack first, and two eyes in it
                h.Wait -= dt; o.For = h; if (near < 1.2f) { h.Now = Do.Lie; h.Claim = null; h.Wait = Rnd(5, 12); o.For = null; o.Lid.Want = 0; return; } if (h.Wait > 0) return; if (o.Lid.Want < 1) { if (!clear || !Lane(c, h, o)) { h.Now = Do.Lie; h.Claim = null; h.Wait = Rnd(2, 5); return; } o.Lid.Want = 1; } if (!o.Lid.Up) return;
                h.Now = Do.Come; h.Claim = null; h.On = o.Data.Exit; h.At = o.Data.Exit!.To; h.Goal = h.At.Of; h.Body.Go(o.Data.Exit, c.G); break;
            case Do.Come: o.For = h; o.Rest = Rnd(18, 45); break;
            case Do.Leave:
                if (!h.Body.Lying) return; h.On = null; if (o.For == h) { o.For = null; o.Lid.Want = 0; h.Body.Hurry = 1; } h.Home = false; h.At = null; h.Goal = null; h.Now = Do.Lie; h.Wait = Rnd(15, 50); o.Rest = Rnd(20, 50); break;
        }
    }
    bool Lane(Crew c, Hand h, Hole o) { foreach (var x in c.Hands) if (x != h) foreach (var p in Taken(x)) foreach (var q in o.Data.Exit!.Near) if (p.DistanceSquaredTo(q) < Apart * Apart) return false; return true; }

    /// <summary>Which lids are not shut and why, for tests.</summary>
    public string Lids() => string.Join(" | ", _crews.SelectMany(c => c.Holes.Where(o => !o.Lid.Shut).Select(o => $"{c.Key}/{c.Holes.IndexOf(o)} open {o.Lid.Open:0.00} want {o.Lid.Want:0.0} for [{(o.For == null ? "" : Tell(o.For.Body))}] in its reach [{string.Join("; ", c.Hands.Where(x => InSweep(o, x)).Select(x => Tell(x.Body)))}]")));
    /// <summary>What a robot is doing, in one line, for tests.</summary>
    public string Tell(Crawler b) { foreach (var c in _crews) foreach (var h in c.Hands) if (h.Body == b) return $"{c.Key} {h.Now} at {h.At?.Of.Id}/{h.At?.Head} on {h.On?.From.Of.Id}>{h.On?.To.Of.Id} next {h.Next?.To.Of.Id} goal {h.Goal?.Id} plan {h.Plan.Count} home {h.Home} run {h.Run} back {b.Backwards} along {b.Along:0.00}/{h.On?.Length:0.00} wait {h.Wait:0.0} held {h.Held:0.0}"; return "?"; }

    // ------------------------------------------------ the carriers
    void Run(Crew c, Runner r, float dt)
    {
        var b = r.Body; float d = _eyes is { } e ? e.DistanceTo(b.Spot + Vector3.Up * 1.5f) : 9; int detail = d > 26 ? 2 : d > 9 ? 1 : 0; b.Detail = detail; b.Visible = detail < 2; b.Watch = d < 5 ? _eyes : null; b.Hold = false;
        if (_eyes is { } y) { var ahead = new Vector3(y.X, b.Spot.Y, y.Z) - b.Spot; b.Hold = ahead.Length() < 0.95f && ahead.Normalized().Dot(b.Facing) > 0.3f; }
        if (!b.Hold) foreach (var h in c.Hands) { if (h.On == null) continue; foreach (var p in Taken(h)) { var v = c.G * p - b.Spot; if (v.LengthSquared() < 0.8f && v.Dot(b.Facing) > -0.1f && (b.Spot + b.Facing * 0.45f).DistanceSquaredTo(c.G * p) < 0.36f) { b.Hold = true; break; } } if (b.Hold) break; }
        b.Tick(dt); if (!b.Arrived) return; if (!r.Reading) { r.Reading = true; r.Wait = Rnd(0.8f, 5); b.Handle(); return; } r.Wait -= dt; if (r.Wait > 0) return; r.Reading = false; r.Back = !r.Back; b.Go(r.Back ? r.B : r.A);
    }
}

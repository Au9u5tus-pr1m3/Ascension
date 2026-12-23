using Godot;

namespace Ascension;

/// <summary>A line laid over the surfaces of the ship: places, which way is up at each, and how far along.</summary>
public sealed class Track
{
    readonly List<Vector3> _p = new(), _n = new(); readonly List<float> _s = new(), _l = new(), _r = new(); readonly List<float[]?> _w = new();
    public float Length => _s.Count > 0 ? _s[^1] : 0;
    public int Count => _p.Count;
    /// <summary>How far along the line its i-th place is.</summary>
    public float Where(int i) => _s[i];
    /// <summary>Its surface was measured to both sides: then the feet stay on it when the walk is over.</summary>
    public bool Fine => _w.Count > 0 && _w[0] != null;
    public Vector3 End => _p.Count > 0 ? _p[^1] : Vector3.Zero;
    public Vector3 EndNormal => _n.Count > 0 ? _n[^1] : Vector3.Up;

    /// <summary>left and right are how much higher the surface is to each side, 0.3 m out.</summary>
    public void Add(Vector3 p, Vector3 n, float left = 0, float right = 0) => Add(p, n, left, right, null);
    /// <summary>across: how high the surface stands over the plane, from 0.36 m to port of the walker to 0.36 m to starboard at even steps, where it is too uneven for two numbers.</summary>
    public void Add(Vector3 p, Vector3 n, float[] across) => Add(p, n, 0, 0, across);
    void Add(Vector3 p, Vector3 n, float left, float right, float[]? across)
    {
        if (_p.Count > 0)
        {
            var d = p.DistanceTo(_p[^1]);
            if (d < 0.004f) { if (_n[^1].Dot(n) > 0.99f) return; d = 0.004f; }
            _s.Add(_s[^1] + d);
        }
        else _s.Add(0);
        _p.Add(p); _n.Add(n.Normalized()); _l.Add(left); _r.Add(right); _w.Add(across);
    }
    /// <summary>Walk on to a place that may be on another surface: goes by the corner where the two meet.</summary>
    public void To(Vector3 b, Vector3 nb)
    {
        if (_p.Count == 0) { Add(b, nb); return; }
        var a = _p[^1]; var na = _n[^1]; nb = nb.Normalized();
        if (na.Dot(nb) < 0.94f && na.Dot(nb) > -0.9f)
        {
            var ab = b - a; var d = ab - na * ab.Dot(na); float dn = d.Dot(nb);
            if (Mathf.Abs(dn) > 1e-4f) { float k = ab.Dot(nb) / dn; if (k is > 0.02f and < 1.6f) { var c = a + d * k; Add(c, na); Add(c, nb); } }
        }
        Add(b, nb);
    }
    int Seg(float s) { int i = _s.BinarySearch(s); if (i < 0) i = ~i - 1; return Mathf.Clamp(i, 0, Math.Max(0, _s.Count - 2)); }
    public void Raw(float s, out Vector3 p, out Vector3 n, out Vector3 dir)
    {
        if (_p.Count == 1) { p = _p[0]; n = _n[0]; dir = Vector3.Forward; return; }
        int i = Seg(s); float t = (s - _s[i]) / Mathf.Max(1e-5f, _s[i + 1] - _s[i]);
        dir = (_p[i + 1] - _p[i]).Normalized(); p = _p[i] + (_p[i + 1] - _p[i]) * t; n = _n[i].Lerp(_n[i + 1], Mathf.Clamp(t, 0, 1)); n = n.LengthSquared() > 1e-6f ? n.Normalized() : _n[i];
    }
    /// <summary>Height of the surface beside the line, x metres to starboard of the walker.</summary>
    public float Lift(float s, float x) { if (_p.Count < 2) return 0; int i = Seg(s); float t = Mathf.Clamp((s - _s[i]) / Mathf.Max(1e-5f, _s[i + 1] - _s[i]), 0, 1); if (_w[i] is { } w0 && _w[i + 1] is { } w1) return Mathf.Lerp(Over(w0, x), Over(w1, x), t); var a = x < 0 ? _l : _r; return Mathf.Lerp(a[i], a[i + 1], t) * Mathf.Clamp(Mathf.Abs(x) / 0.3f, 0, 1.2f); }
    static float Over(float[] w, float x) { float q = Mathf.Clamp((x / 0.36f + 1) * 0.5f * (w.Length - 1), 0, w.Length - 1.001f); int k = (int)q; return Mathf.Lerp(w[k], w[k + 1], q - k); }
    static readonly (float D, float W)[] Taps = { (-1f, 1f), (-0.5f, 2f), (0f, 3f), (0.5f, 2f), (1f, 1f) };
    /// <summary>The line with its corners rounded, for the body.</summary>
    public void Smooth(float s, float r, out Vector3 p, out Vector3 n, out Vector3 dir)
    {
        p = Vector3.Zero; n = Vector3.Zero; dir = Vector3.Zero;
        foreach (var (d, w) in Taps) { Raw(Mathf.Clamp(s + d * r, 0, Length), out var a, out var b, out var c); p += a * w; n += b * w; dir += c * w; }
        p /= 9f; n = n.LengthSquared() > 1e-5f ? n.Normalized() : Vector3.Up;
    }
}

/// <summary>
/// A six-legged service robot. Its feet stay planted while its body moves; three step while three hold.
/// Works on floors, walls and ceilings: +Y is away from whatever it stands on, -Z is forward.
/// In the stops of the ship it follows ways that were measured beforehand (CrawlNet: Take, Go, Then), so that no part of it ever touches anything.
/// Where nothing has been measured it walks along a Track and finds its own feet. CrawlerLife gives it jobs.
/// </summary>
public partial class Crawler : Node3D
{
    // leg lengths in metres, from art/prop_crawler.py
    const float Coxa = 0.058f, Femur = 0.172f, Tibia = 0.226f, Ride = 0.205f, Arm1 = 0.130f, Arm2 = 0.112f;
    public enum Mode { Stand, Walk, Weld, Drill, Inspect, Sleep }

    public Mode Now { get; private set; } = Mode.Stand;
    /// <summary>Walking pace in metres a second.</summary>
    public float Pace = 0.34f;
    /// <summary>0 full motion, 1 every third frame, 2 only the journey is kept.</summary>
    public int Detail;
    /// <summary>Leg spread: 1 open, 0.7 for narrow places.</summary>
    public float Stance = 0.86f;
    /// <summary>Where Noah's eyes are, or null when he is not about.</summary>
    public Vector3? Watch;
    /// <summary>A sideways step to let someone past, in world space.</summary>
    public Vector3 Aside;
    /// <summary>How quickly it takes that sidestep, in metres a second.</summary>
    public float AsideSpeed = 0.42f;
    /// <summary>Where it stands now, sidestep included.</summary>
    public Vector3 Standing => _at + _off;
    public bool Arrived => _track == null && _way == null;
    public float Left => _way != null ? _rev ? _q : _way.Length - _q : _track == null ? 0 : _end - _s;
    public float Speed => _v;
    public bool Hold;
    /// <summary>Let it run by itself, without a CrawlerLife.</summary>
    public bool Auto = true;
    /// <summary>The one robot whose feet can be heard: the nearest that shares a room with Noah. CrawlerLife picks it. All the others are only seen.</summary>
    public static Crawler? Heard;
    /// <summary>The stop it is in, so that nothing of it is heard through a wall.</summary>
    public string Room = "";
    /// <summary>Welding, drilling and scanning effects, shared by all.</summary>
    public WeldFx? Fx;

    sealed class Leg
    {
        public Node3D A = null!, B = null!, C = null!; public Vector3 Hip, Home; public Basis Turn; public Vector3 At, Norm = Vector3.Up, From; public float T = 1, Time = 0.2f, Lift = 0.04f; public bool Up; public int Set;
    }
    readonly Leg[] _legs = new Leg[6]; Node3D? _body, _eye, _t1, _t2; MeshInstance3D? _glowEye; Vector3 _tool; Transform3D _t2Home;
    Track? _track, _rest; float _restS, _end, _slide, _s, _v, _clock, _bob, _bobV, _crouch; Vector3 _fwd = Vector3.Forward, _up = Vector3.Up, _at, _off, _lean, _leanV, _sway, _tilt; Quaternion _tiltQ = Quaternion.Identity;
    float _eyeYaw, _eyePitch, _wantYaw, _wantPitch, _nextLook, _nextTwitch = 3, _blink, _nextBlink = 2, _level = 1, _job, _jobTime, _nextChirp, _lastStep; int _lastSet = 1; bool _placed, _dead; Vector3 _work, _workN, _along; Vector3? _reach, _turnTo; float _reachT; int _skip; float _owed, _lift1; int _tapLeg = -1; float _tapT;
    readonly RandomNumberGenerator _r = new();

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _r.Randomize(); _clock = _r.RandfRange(0, 60); _nextChirp = _r.RandfRange(3, 14);
        const string path = "res://assets/models/props/crawler.glb";
        if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } scene) { GD.Print("[crawler] no model yet"); _dead = true; return; }
        var m = scene.Instantiate<Node3D>(); AddChild(m); FineMats.Dress(m, 1.8f, 0.45f, 0.70f); foreach (var n in m.FindChildren("*", "MeshInstance3D", true, false)) if (n is MeshInstance3D g && !g.Name.ToString().StartsWith("glow_")) _skin.Add(g); FineMats.Dust(1.8f, 0.45f, 0.70f, 0.22f); FineMats.Nicks(1.8f, 0.45f, 0.70f, 0.05f); Casters.Swap(m, "props_crawler");
        _body = m.FindChild("mv_body", true, false) as Node3D; _eye = m.FindChild("mv_eye", true, false) as Node3D; _t1 = m.FindChild("mv_tool_1", true, false) as Node3D; _t2 = m.FindChild("mv_tool_2", true, false) as Node3D; _glowEye = m.FindChild("glow_eye", true, false) as MeshInstance3D;
        if (_body == null) { _dead = true; return; }
        if (_t1 != null) _tool = _t1.Position; if (_t2 != null) _t2Home = _t2.Transform;
        for (int i = 0; i < 6; i++)
        {
            var l = new Leg { A = (Node3D)m.FindChild($"mv_leg{i + 1}_a", true, false), B = (Node3D)m.FindChild($"mv_leg{i + 1}_b", true, false), C = (Node3D)m.FindChild($"mv_leg{i + 1}_c", true, false), Set = i % 2 == 0 ? 0 : 1 };
            l.Hip = l.A.Position; l.Turn = l.A.Basis; var dir = l.Turn * Vector3.Forward; l.Home = new Vector3(l.Hip.X, 0, l.Hip.Z) + dir * (Coxa + 0.195f); _legs[i] = l;
        }
        if (!_placed) Place(GlobalPosition, GlobalBasis.Y.Normalized(), -GlobalBasis.Z.Normalized());
    }

    readonly List<MeshInstance3D> _skin = new(); bool _hazed;
    /// <summary>Stand in the haze and the dusk of the Stacks, or in the air of a room.</summary>
    public void Haze(bool on) { if (_hazed == on) return; _hazed = on; foreach (var m in _skin) m.SetInstanceShaderParameter(Nm.Of("hall"), on ? 1f : 0f); }
    /// <summary>Put the robot somewhere, feet down.</summary>
    public void Place(Vector3 at, Vector3 up, Vector3 forward)
    {
        _placed = true; _net = false; _way = _then = _lair = null; _stand = null; _at = at; _up = up.Normalized(); _fwd = Flat(forward, _up); _track = _rest = null; _v = 0; _off = Vector3.Zero; if (_dead || _legs[0] == null) return;
        Root(); foreach (var l in _legs) { l.At = Goal(l, 0, out l.Norm); l.Up = false; l.T = 1; } Solve();
    }
    /// <summary>Stand on a measured line, this far along it, with every foot on what is really there.</summary>
    public void StandOn(Track t, float s) { t.Raw(s, out var p, out var n, out var d); Place(p, n, d); _rest = t; _restS = s; Settle(); }
    /// <summary>Set the feet down where the robot is now, after a time out of sight.</summary>
    public void Settle() { if (_dead || _legs[0] == null) return; Root(); foreach (var l in _legs) { l.At = Goal(l, 0, out l.Norm); l.Up = false; l.T = 1; } Solve(); }
    /// <summary>Take the sidestep at once. For a robot nobody has seen yet.</summary>
    public void StepAside() => _off = Aside - _up * Aside.Dot(_up);
    /// <summary>Turn one direction towards another. Safe when they are the same or opposite.</summary>
    static Vector3 Lean(Vector3 a, Vector3 b, float t) { var v = a.Lerp(b, t); if (v.LengthSquared() < 0.02f) v += (Mathf.Abs(a.Y) < 0.9f ? Vector3.Up : Vector3.Right) * 0.2f; return v.Normalized(); }
    static Vector3 Flat(Vector3 f, Vector3 up) { f -= up * f.Dot(up); if (f.LengthSquared() < 1e-5f) { f = Mathf.Abs(up.Y) < 0.9f ? Vector3.Up : Vector3.Forward; f -= up * f.Dot(up); } return f.Normalized(); }

    // ------------------------------------------------ orders
    public Vector3 Spot => _at; public Vector3 Upward => _up; public Vector3 Facing => _fwd;
    /// <summary>Where its six feet are, and which of them stand (for tests).</summary>
    public IEnumerable<(Vector3 At, bool Down)> Feet => _legs.Where(l => l != null).Select(l => (l.At, !l.Up));
    /// <summary>Walk along a line, or only the piece between these two distances along it.</summary>
    public void Walk(Track t, float from = 0, float to = -1) { if (t.Count < 2 || t.Length < 0.02f) { _track = null; return; } _track = t; _s = from; _end = to < 0 ? t.Length : to; Now = Mode.Walk; _reach = null; _turnTo = null; Fx?.Stop(this); }
    public void Stand() { Fx?.Stop(this); Now = Mode.Stand; _reach = null; }
    /// <summary>Turn on the spot to look this way.</summary>
    public void Face(Vector3 way) => _turnTo = way.LengthSquared() > 1e-6f ? way.Normalized() : null;
    /// <summary>Lower the body, fold the legs in and dim the eyes.</summary>
    public void Sleep() { Fx?.Stop(this); Now = Mode.Sleep; _reach = null; }
    /// <summary>Work on a point on the surface: weld a seam, drill, or sweep a scan over it.</summary>
    public void Work(Mode how, Vector3 at, Vector3 normal, Vector3 along, float seconds)
    {
        Now = how; _work = at; _workN = normal.Normalized(); _along = Flat(along, _workN); _job = 0; _jobTime = seconds; _track = null;
        if (Detail < 2) Fx?.Start(this, how, at, _workN, _along, seconds);
    }
    /// <summary>Keep working, but at this point now: for a seam that is being drawn by hand.</summary>
    public void Follow(Vector3 at, Vector3 along) { _work = at; _along = Flat(along, _workN); _job = Mathf.Min(_job, _jobTime * 0.5f); }
    public bool Working => Now is Mode.Weld or Mode.Drill or Mode.Inspect;
    public void Chirp(float db = -20) { if (Detail < 1 && _body != null && Sfx.I != null && Hearing.Of(Room) > 0.5f) Sfx.I.At("crawl_chirp", _body, Mathf.Min(db - 10, -26), _r.RandfRange(0.86f, 1.02f), 5f); _blink = 0.09f; }

    // ------------------------------------------------ every frame
    public override void _Process(double delta) { if (Auto) Tick((float)delta); }

    public void Tick(float dt)
    {
        if (_dead || !_placed) return;
        dt = Mathf.Min(dt, 0.1f); if (_net) { Measured(dt); return; }
        if (Detail >= 2) { Travel(dt); if (Working) { _job += dt; if (_job >= _jobTime) Stand(); } return; }
        if (Detail == 1) { _owed += dt; if (++_skip % 3 != 0) return; dt = _owed; _owed = 0; }
        _clock += dt; Travel(dt); Root(); Step(dt); Body(dt); Eyes(dt); Jobs(dt); Solve();
    }

    /// <summary>Move along the track: ease off for corners and the end, turn towards the way ahead.</summary>
    void Travel(float dt)
    {
        float want = 0; var up = _up; var fwd = _fwd;
        if (_track != null)
        {
            _track.Smooth(_s, 0.16f, out var p, out var n, out var d); up = n; if (d.LengthSquared() > 1e-5f) fwd = Flat(d, n);
            float face = Mathf.Clamp((_fwd.Dot(fwd) - 0.35f) / 0.55f, 0, 1), left = _end - _s; want = Hold ? 0 : Mathf.Min(Pace * face, Mathf.Sqrt(2 * 0.55f * Mathf.Max(left, 0)) + 0.01f);
            _v = Mathf.MoveToward(_v, want, dt * (want > _v ? 0.55f : 1.1f)); _s += _v * dt; _track.Smooth(_s, 0.16f, out p, out n, out d); _at = p; up = n;
            if (left < 0.012f) { _track.Raw(_end, out _at, out up, out _); _rest = _track.Fine ? _track : null; _restS = _end; _track = null; if (Now == Mode.Walk) Now = Mode.Stand; }
        }
        else { _v = Mathf.MoveToward(_v, 0, dt * 1.2f); if (_turnTo is { } w) { fwd = Flat(w, _up); if (_fwd.Dot(fwd) > 0.9995f) _turnTo = null; } }
        _up = Lean(_up, up, 1 - Mathf.Exp(-dt * 14));
        var f0 = Flat(_fwd, _up); fwd = Flat(fwd, _up); float a = f0.SignedAngleTo(fwd, _up), most = dt * 1.9f; if (Mathf.Abs(a) > 1e-4f) { float k = Mathf.Clamp(a * (1 - Mathf.Exp(-dt * 6)), -most, most); f0 = f0 * Mathf.Cos(k) + _up.Cross(f0) * Mathf.Sin(k); } _fwd = Flat(f0, _up);
        var was = _off; _off = _off.MoveToward(Aside - _up * Aside.Dot(_up), dt * AsideSpeed); _slide = dt > 0 ? (_off - was).Length() / dt : 0;
    }

    void Root() => GlobalTransform = new Transform3D(new Basis(_fwd.Cross(_up).Normalized(), _up, -_fwd), _at + _off);

    /// <summary>Where a foot wants to be, a little ahead of now.</summary>
    Vector3 Goal(Leg l, float ahead, out Vector3 n)
    {
        float k = Now == Mode.Sleep ? 0.66f : Stance; var h = new Vector3(l.Home.X * k, 0, l.Home.Z * Mathf.Lerp(1f, k, 0.4f)); var right = _fwd.Cross(_up); var at = _at + _off + right * h.X + _fwd * (-h.Z + ahead); n = _up;
        var on = _track ?? _rest; if (on == null) return at;
        float s = (_track != null ? _s : _restS) - h.Z + ahead; on.Raw(s, out var p, out var m, out var d); n = m; if (_track == null && d.Dot(_fwd) < 0.96f) { n = _up; return at; }      // it has turned on the spot: then the line says nothing
        if (m.Dot(_up) < 0.985f) { var side = d.Cross(m).Normalized(); at = p + side * h.X + _off + m * on.Lift(s, h.X); }
        else at -= m * ((at - p - _off).Dot(m) - on.Lift(s, h.X));
        return at;
    }

    void Step(float dt)
    {
        float q = Mathf.Clamp(Mathf.Max(_v, _slide) / 0.5f, 0, 1), time = Mathf.Lerp(0.30f, 0.17f, q), reach = Mathf.Lerp(0.030f, 0.075f, q); int busy = 0; bool landed = false; float e0 = 0, e1 = 0;
        foreach (var l in _legs)
        {
            if (l.Up)
            {
                l.T += dt / l.Time; float t = Mathf.Min(l.T, 1), k = t * t * (3 - 2 * t); var to = Goal(l, _v * (l.Time * (1 - t) + time * 0.95f), out var n);
                l.At = l.From.Lerp(to, k) + _up.Lerp(n, k).Normalized() * (l.Lift * Mathf.Sin(Mathf.Pi * Mathf.Pow(t, 0.85f))); l.Norm = n;
                if (l.T >= 1) { l.At = to; l.Up = false; landed = true; } else busy |= 1 << l.Set;
            }
        }
        foreach (var l in _legs) { if (l.Up || _tapLeg >= 0 && _legs[_tapLeg] == l) continue; float e = l.At.DistanceTo(Goal(l, 0, out _)); if (l.Set == 0) e0 = Mathf.Max(e0, e); else e1 = Mathf.Max(e1, e); }
        if (landed) { _bobV -= 0.05f + 0.05f * q; if (_clock - _lastStep > 0.07f && Detail == 0) { _lastStep = _clock; if (Heard == this && Sfx.I != null && _body != null) Sfx.I.At("crawl_step", _body, -29, _r.RandfRange(0.92f, 1.1f), 4f); } }
        if (busy != 0) return;
        int set = e0 > e1 + 0.004f ? 0 : e1 > e0 + 0.004f ? 1 : 1 - _lastSet; float worst = Mathf.Max(e0, e1); bool walking = _v > 0.03f || _turnTo != null || _off.DistanceTo(Aside) > 0.02f;
        if (walking && worst > reach * 0.6f) set = 1 - _lastSet;
        if (worst < (walking ? reach : 0.022f)) return;
        _lastSet = set; foreach (var l in _legs) if (l.Set == set) { l.From = l.At; l.T = 0; l.Time = time * _r.RandfRange(0.94f, 1.06f); l.Lift = Mathf.Lerp(0.030f, 0.046f, q) + (_track != null && l.Norm.Dot(_up) < 0.98f ? 0.05f : 0); l.Up = true; }
    }

    /// <summary>The body rides on the feet: sways to the three that hold, tips with the ground and with changes of pace.</summary>
    void Body(float dt)
    {
        Vector3 mid = Vector3.Zero, home = Vector3.Zero; float front = 0, back = 0, port = 0, star = 0; int down = 0; var inv = GlobalTransform.AffineInverse();
        foreach (var l in _legs)
        {
            var p = inv * l.At; if (l.Home.Z < -0.05f) front += p.Y; else if (l.Home.Z > 0.05f) back += p.Y; if (l.Home.X < 0) port += p.Y; else star += p.Y;
            if (!l.Up) { mid += p; home += new Vector3(l.Home.X * Stance, 0, l.Home.Z); down++; }
        }
        if (down > 0) { mid /= down; home /= down; }
        var sway = down is > 0 and < 6 ? new Vector3(home.X * 0.16f, 0, 0) + (mid - home) * 0.25f : (mid - home) * 0.3f; sway.Y = 0; sway = sway.LimitLength(0.03f);
        float low = Now switch { Mode.Sleep => -0.105f, Mode.Weld => -0.030f, Mode.Drill => -0.045f, Mode.Inspect => -0.012f, _ => 0 }; if (Watch is { } w && w.DistanceTo(_at) < 1.7f && _track == null && Now == Mode.Stand) low -= 0.035f;
        _crouch = Mathf.Lerp(_crouch, low, 1 - Mathf.Exp(-dt * 3.2f)); float y = (front + back + port + star) / 12f;
        float breathe = Mathf.Sin(_clock * 1.1f) * 0.0022f, work = Working ? Mathf.Sin(_clock * 5.3f) * 0.0014f : 0;
        for (float left = dt; left > 1e-5f; left -= 0.02f) { float h = Mathf.Min(left, 0.02f); _bobV += (-_bob * 210f - _bobV * 17f) * h; _bob += _bobV * h; } // small steps, or a slow frame throws the body off its legs
        if (!float.IsFinite(_bob) || !float.IsFinite(_bobV)) _bob = _bobV = 0;
        _sway = _sway.Lerp(sway, 1 - Mathf.Exp(-dt * 9));
        var lean = new Vector3(Mathf.Atan2((front - back) / 2f, 0.47f) * 0.8f - _lean.X, 0, Mathf.Atan2((star - port) / 3f, 0.6f) * 0.7f);
        float gaze = Now == Mode.Stand && Watch is { } wn && wn.DistanceTo(_at) < 3.2f ? 0.16f : Now == Mode.Weld ? -0.07f : 0; lean.X += gaze + (_v > 0.02f ? -0.03f * _v / 0.4f : 0);
        _tilt = _tilt.Lerp(lean, 1 - Mathf.Exp(-dt * 6)); var b = Basis.FromEuler(new Vector3(_tilt.X + Mathf.Sin(_clock * 0.9f) * 0.006f, Mathf.Sin(_clock * 0.53f) * 0.012f * (_v < 0.02f ? 1 : 0), _tilt.Z + _sway.X * 1.1f));
        _body!.Transform = new Transform3D(b, new Vector3(_sway.X, Ride + _crouch + y + _bob + breathe + work, _sway.Z));
    }

    void Eyes(float dt)
    {
        _nextLook -= dt; _nextBlink -= dt; _blink -= dt; if (_nextBlink < 0) { _blink = 0.08f; _nextBlink = _r.RandfRange(1.5f, 7f); }
        Vector3? look = Working ? (_reach ?? _work) : Watch is { } w && w.DistanceTo(_at) < 3.4f && Now != Mode.Sleep ? w : null;
        if (look is { } p && _body != null) { var q = _body.GlobalTransform.AffineInverse() * p - _eye!.Position; _wantYaw = Mathf.Atan2(-q.X, -q.Z); _wantPitch = Mathf.Atan2(q.Y, new Vector2(q.X, q.Z).Length()); if (Mathf.Abs(_wantYaw) > 1.9f) _wantYaw = 0; }
        else if (_nextLook < 0) { _nextLook = _r.RandfRange(0.5f, 2.6f); bool ahead = _v > 0.05f; _wantYaw = _r.RandfRange(-1, 1) * (ahead ? 0.30f : 0.75f); _wantPitch = _r.RandfRange(-0.35f, ahead ? 0.05f : 0.35f); if (Now == Mode.Sleep) { _wantYaw = 0; _wantPitch = -0.45f; } }
        float k = 1 - Mathf.Exp(-dt * 16); _eyeYaw = Mathf.Lerp(_eyeYaw, Mathf.Clamp(_wantYaw, -0.8f, 0.8f), k); _eyePitch = Mathf.Lerp(_eyePitch, Mathf.Clamp(_wantPitch, -0.6f, 0.55f), k);
        if (_eye != null) _eye.Basis = Basis.FromEuler(new Vector3(_eyePitch, _eyeYaw, 0));
        float lv = Now == Mode.Sleep ? 0.10f + 0.05f * Mathf.Sin(_clock * 0.8f) : _blink > 0 ? 0.02f : 0.9f; if (Mathf.Abs(lv - _level) > 0.02f) { _level = Mathf.Lerp(_level, lv, _blink > 0 ? 1 : 1 - Mathf.Exp(-dt * 8)); _glowEye?.SetInstanceShaderParameter(Nm.Of("level"), _level); }
        _nextChirp -= dt; if (_nextChirp < 0) { _nextChirp = _r.RandfRange(50, 160); if (Now != Mode.Sleep && Heard == this) Chirp(-18); }
    }

    void Jobs(float dt)
    {
        if (Working)
        {
            _job += dt; float t = Mathf.Clamp(_job / _jobTime, 0, 1), run = Mathf.Clamp((t - 0.10f) / 0.80f, 0, 1);
            switch (Now)
            {
                case Mode.Weld: _reach = _work + _along * (run - 0.5f) * 0.11f + _workN * (0.010f + 0.004f * Mathf.Sin(_clock * 21)) + _workN.Cross(_along) * 0.004f * Mathf.Sin(_clock * 13); break;
                case Mode.Drill: _reach = _work + _workN * Mathf.Lerp(0.03f, 0.004f, Mathf.Clamp(run * 3, 0, 1)) + new Vector3(_r.Randf() - 0.5f, _r.Randf() - 0.5f, _r.Randf() - 0.5f) * 0.0016f; break;
                default: _reach = _work + _workN * 0.05f + _along * 0.10f * Mathf.Sin(_job * 0.9f); break;
            }
            Fx?.Run(this, run, _t2 != null ? _t2.GlobalTransform * new Vector3(0, 0, -Arm2) : _work, t);
            if (_job >= _jobTime) Stand();
        }
        if (_net) return;
        // small habits while it waits
        _nextTwitch -= dt;
        if (_nextTwitch < 0 && _track == null && Now == Mode.Stand && _tapLeg < 0) { _nextTwitch = _r.RandfRange(2.5f, 9f); _tapLeg = _r.Randf() < 0.5f ? 0 : 3; _tapT = 0; _legs[_tapLeg].From = _legs[_tapLeg].At; if (Heard == this && _body != null) Sfx.I?.At("crawl_servo", _body, -30, _r.RandfRange(0.9f, 1.15f), 3.5f); }
        if (_tapLeg >= 0)
        {
            var l = _legs[_tapLeg]; _tapT += dt; var g = Goal(l, 0, out var n); float t = _tapT / 0.9f, u = Mathf.Sin(Mathf.Clamp(t, 0, 1) * Mathf.Pi), tap = Mathf.Abs(Mathf.Sin(t * Mathf.Pi * 3)) * 0.018f;
            if (t >= 1 || _track != null || l.Up) { if (!l.Up) { l.At = g; } _tapLeg = -1; } else l.At = l.From.Lerp(g, Mathf.Clamp(t * 1.2f, 0, 1)) + n * (u * 0.03f + tap) + _fwd * u * 0.02f;
        }
    }

    // ------------------------------------------------ on a measured way: the body and every foot are where the numbers say
    CrawlNet.Way? _way, _then, _lair; CrawlNet.Stand? _stand; Transform3D _g = Transform3D.Identity; float _q, _sit, _pitch, _yaw, _roll; bool _net, _rev, _inAir; readonly Vector3[] _foot = new Vector3[6];
    /// <summary>How many times its usual pace it goes: for making room.</summary>
    public float Hurry = 1;
    /// <summary>Sit as low as there is room for: to let him past, or to rest.</summary>
    public bool Duck;
    /// <summary>The way it is on, how far along it is, and whether it goes backwards.</summary>
    public CrawlNet.Way? On => _way; public CrawlNet.Way? Next => _then; public float Along => _q; public bool Backwards => _rev; public CrawlNet.Stand? Stood => _way == null ? _stand : null;

    /// <summary>Stand at a measured place. stop: where the stop is in the ship.</summary>
    public void Take(CrawlNet.Stand s, Transform3D stop) { _placed = _net = true; _g = stop; _stand = s; _way = _then = _lair = null; _track = null; _v = 0; _off = Vector3.Zero; Now = Mode.Stand; _reach = null; _sit = _pitch = _yaw = _roll = 0; if (!_dead && _legs[0] != null) { Carry(0); Solve(); } }
    /// <summary>Walk a measured way, or back along it.</summary>
    public void Go(CrawlNet.Way w, Transform3D stop, bool back = false, float at = -1) { if (!_net) _v = 0; _placed = _net = true; _g = stop; _way = w; _then = _lair = null; _rev = back; _q = at >= 0 ? at : back ? w.Length : 0; _track = null; Fx?.Stop(this); Now = Mode.Walk; _reach = null; if (at >= 0 && !_dead && _legs[0] != null) { Carry(0); Solve(); } }
    /// <summary>Lie folded up in a burrow, where this way out begins.</summary>
    public void Lie(CrawlNet.Way exit, Transform3D stop) { _placed = _net = true; _g = stop; _lair = exit; _way = _then = null; _stand = null; _track = null; _v = _q = _sit = _pitch = _yaw = _roll = 0; Now = Mode.Stand; _reach = null; if (!_dead && _legs[0] != null) { Carry(0); Solve(); } }
    public bool Lying => _lair != null && _way == null;
    /// <summary>What to walk after this, without stopping in between.</summary>
    public void Then(CrawlNet.Way w) => _then = w;
    /// <summary>Change its mind: walk the way back that it came.</summary>
    public void TurnBack() { _rev = !_rev; _then = null; _v *= 0.3f; }

    void Measured(float dt)
    {
        if (Detail >= 2) { Along_(dt); if (Working) { _job += dt; if (_job >= _jobTime) Stand(); } return; }
        if (Detail == 1) { _owed += dt; if (++_skip % 3 != 0) return; dt = _owed; _owed = 0; }
        _clock += dt; Along_(dt); Carry(dt); Eyes(dt); if (Working) Jobs(dt); else Fidget(dt); Solve();
    }
    /// <summary>Go on along the way. The steps come at an even beat, so it slows by itself where the ground turns and the steps are short.</summary>
    void Along_(float dt)
    {
        if (_way is not { } w) { _v = 0; return; }
        // first up on its feet, straight, and the tool put away
        if (Detail >= 2) _sit = _pitch = _yaw = _roll = _reachT = 0; else if (_v <= 0 && (_sit > 0.003f || Mathf.Abs(_yaw) + Mathf.Abs(_pitch) + Mathf.Abs(_roll) > 0.012f || _reachT > 0.05f || _tapLeg >= 0)) return;
        float left = _rev ? _q : w.Length - _q; int j = w.Stride(_rev ? _q - 1e-4f : _q + 1e-4f); float e0 = w.Ev[j], e1 = w.Ev[j + 1], want = Pace * Hurry * (w.Turn ? 0.78f : Mathf.Clamp((e1 - e0) / 0.14f, 0.38f, 1.05f)); if (_then == null) want = Mathf.Min(want, Mathf.Sqrt(1.1f * left) + 0.02f);
        if (Hold)       // only where all six feet stand
        {
            if (Mathf.Min(Mathf.Abs(_q - e0), Mathf.Abs(e1 - _q)) < 0.003f) { _v = 0; return; } float stop = _rev ? _q - e0 : e1 - _q; want = Mathf.Min(want, Mathf.Sqrt(2.2f * stop) + 0.012f); _v = Mathf.MoveToward(_v, want, dt * 3); _q += Mathf.Min(_v * dt, stop) * (_rev ? -1 : 1);
        }
        else { _v = Mathf.MoveToward(_v, want, dt * (want > _v ? 0.55f + 0.5f * (Hurry - 1) : 1.3f)); _q += _rev ? -_v * dt : _v * dt; }
        float u = (Mathf.Clamp(_q, e0, e1) - e0) / Mathf.Max(e1 - e0, 1e-6f); bool air = u is > CrawlNet.Go and < CrawlNet.Down; if (_inAir && !air) Landed(); _inAir = air; left = _rev ? _q : w.Length - _q; if (left > 0.0004f) return;
        _stand = _rev ? w.From : w.To; if (_then is { } n) { _way = n; _then = null; _rev = false; _q = Mathf.Clamp(-left, 0, n.Length); return; }
        _way = null; _v = 0; if (Now == Mode.Walk) Now = Mode.Stand; if (_rev && w.Low != null) { _lair = w; _stand = null; }
    }
    void Landed() { _bobV -= 0.035f + 0.05f * Mathf.Clamp(_v / 0.5f, 0, 1); if (_clock - _lastStep < 0.07f || Detail > 0) return; _lastStep = _clock; if (Heard == this && Sfx.I != null && _body != null) Sfx.I.At("crawl_step", _body, -29, _r.RandfRange(0.92f, 1.1f), 4f); }

    /// <summary>Put body and feet where they are now. What is added to it (breath, sway, a look round) never needs more room than was found when it was measured.</summary>
    void Carry(float dt)
    {
        CrawlNet.Pose b; int moving = -1; if ((_way ?? _lair) is { } w) { float q = _way == null ? 0 : _q; b = w.At(q); w.Feet(q, b, _foot, out moving, out _); } else if (_stand is { } s) { b = s.Pose; for (int i = 0; i < 6; i++) _foot[i] = s.Feet[i].Middle; } else return;
        _up = (_g.Basis * b.U).Normalized(); _fwd = Flat(_g.Basis * b.F, _up); _at = _g * b.P - _up * Ride; Root(); for (int i = 0; i < 6; i++) _legs[i].At = _g * _foot[i]; if (_tapLeg >= 0) _legs[_tapLeg].At += _up * _tapLift; if (_body == null) return;
        for (float left = dt; left > 1e-5f; left -= 0.02f) { float h = Mathf.Min(left, 0.02f); _bobV += (-_bob * 210f - _bobV * 17f) * h; _bob += _bobV * h; } if (!float.IsFinite(_bob) || !float.IsFinite(_bobV)) _bob = _bobV = 0;
        float k = 1 - Mathf.Exp(-dt * 5), y, p = 0, t = 0, r = 0, x = 0;
        if (_way != null)
        {
            float room = Mathf.Clamp((_way.Air - 0.001f) / 0.0087f, 0, 1); x = moving == 0 ? 0.003f * room : moving == 1 ? -0.003f * room : 0; r = -x * 1.6f; p = 0.005f * room * Mathf.Sin(_clock * 1.3f); y = Mathf.Clamp(_bob, -0.003f, 0.002f) * room; _sit = Mathf.Lerp(_sit, 0, 1 - Mathf.Exp(-dt * 7)); y -= _sit; if (_v <= 0 && _tapLeg < 0) p = r = 0;
        }
        else
        {
            // still: it breathes, looks round with its whole body, sits down to work or to sleep
            float low = _stand?.Low ?? 0, loose = (_stand?.Loose ?? 0) * 0.8f, want = Now switch { Mode.Sleep => low, Mode.Weld or Mode.Drill or Mode.Inspect => Mathf.Min(0.03f, low), _ => Duck ? low : 0 }; _sit = Mathf.Lerp(_sit, want, 1 - Mathf.Exp(-dt * (Duck ? 7 : 3))); loose *= 1 - 0.8f * Mathf.Clamp(_sit / 0.04f, 0, 1);
            if (Now == Mode.Stand && Watch is { } e && e.DistanceTo(_at) < 3.6f) { var q = GlobalTransform.AffineInverse() * e; t = Mathf.Clamp(Mathf.Atan2(-q.X, -q.Z), -1, 1); p = Mathf.Clamp(Mathf.Atan2(q.Y - 0.2f, new Vector2(q.X, q.Z).Length()), -1, 1); }
            else if (Now == Mode.Stand) { t = Mathf.Clamp(_wantYaw * 1.2f, -1, 1); p = Mathf.Clamp(_wantPitch * 1.5f, -0.8f, 0.8f); r = 0.3f * Mathf.Sin(_clock * 0.37f); }
            float sum = Mathf.Abs(t) + Mathf.Abs(p) + Mathf.Abs(r); if (sum > 1) { t /= sum; p /= sum; r /= sum; } t *= 0.09f * loose; p *= 0.09f * loose; r *= 0.09f * loose; y = Mathf.Sin(_clock * 1.1f) * (0.0008f + 0.0014f * loose) - _sit; if (Working) y += Mathf.Sin(_clock * 5.3f) * 0.001f;
        }
        if (_way != null) k = 1 - Mathf.Exp(-dt * 12); _pitch = Mathf.Lerp(_pitch, p, k); _yaw = Mathf.Lerp(_yaw, t, k); _roll = Mathf.Lerp(_roll, r, k); _sway.X = Mathf.Lerp(_sway.X, x, 1 - Mathf.Exp(-dt * 9)); _body.Transform = new Transform3D(Basis.FromEuler(new Vector3(_pitch, _yaw, _roll)), new Vector3(_sway.X, Ride + y, 0));
    }
    float _tapLift;
    /// <summary>Small habits while it waits: it lifts a foot and taps, where there is room to.</summary>
    void Fidget(float dt)
    {
        _reach = null; if (_tapLeg >= 0) { _tapT += dt; float t = _tapT / 0.9f; if (t >= 1 || _way != null) { _tapLeg = -1; _tapLift = 0; } else _tapLift = Mathf.Sin(t * Mathf.Pi) * 0.024f + Mathf.Abs(Mathf.Sin(t * Mathf.Pi * 3)) * 0.018f * Mathf.Sin(t * Mathf.Pi); return; }
        if (_way != null || Now != Mode.Stand || _stand is not { } s || (_nextTwitch -= dt) > 0) return; _nextTwitch = _r.RandfRange(3f, 11f); Tap();
    }
    /// <summary>Lift a foot and tap with it: to a companion, to Noah, or for no reason.</summary>
    public void Tap() { if (_tapLeg >= 0 || _stand is not { } s || s.Taps == 0 || _way != null) return; int i = _r.RandiRange(0, 5); for (int k = 0; k < 6 && (s.Taps >> i & 1) == 0; k++) i = (i + 1) % 6; _tapLeg = i; _tapT = 0; if (Heard == this && _body != null) Sfx.I?.At("crawl_servo", _body, -30, _r.RandfRange(0.9f, 1.15f), 3.5f); }

    // ------------------------------------------------ legs and arm
    static float Bend(float a, float b, float c) => Mathf.Acos(Mathf.Clamp((a * a + b * b - c * c) / (2 * a * b), -1, 1));

    void Solve()
    {
        if (_body == null) return;
        var g = GlobalTransform * _body.Transform; var inv = g.AffineInverse(); float shin = _net ? Tibia - 0.014f : Tibia;       // measured ways give the middle of the round foot, tracks the spot under it
        foreach (var l in _legs)
        {
            var q = l.Turn.Transposed() * (inv * l.At - l.Hip); float yaw = Mathf.Clamp(Mathf.Atan2(-q.X, -q.Z), -1.05f, 1.05f), r = Mathf.Max(-0.045f, new Vector2(q.X, q.Z).Length() - Coxa), y = q.Y, d = Mathf.Clamp(Mathf.Sqrt(r * r + y * y), shin - Femur + 0.012f, Femur + shin - 0.003f);
            float a = Mathf.Atan2(y, r) + Bend(Femur, d, shin), c = -(Mathf.Pi - Bend(Femur, shin, d));
            l.A.Transform = new Transform3D(l.Turn * new Basis(Vector3.Up, yaw), l.Hip); l.B.Transform = new Transform3D(new Basis(Vector3.Right, a), new Vector3(0, 0, -Coxa)); l.C.Transform = new Transform3D(new Basis(Vector3.Right, c), new Vector3(0, 0, -Femur));
        }
        if (_t1 == null || _t2 == null) return;
        _reachT = Mathf.MoveToward(_reachT, _reach == null ? 0 : 1, 0.045f); float k = _reachT * _reachT * (3 - 2 * _reachT), y0 = 0, p0 = -0.35f, e0 = 2.10f;
        if (_reach is { } at) { var q = inv * at - _tool; float r = new Vector2(q.X, q.Z).Length(), d = Mathf.Clamp(Mathf.Sqrt(r * r + q.Y * q.Y), 0.05f, Arm1 + Arm2 - 0.003f); y0 = Mathf.Clamp(Mathf.Atan2(-q.X, -q.Z), -1.3f, 1.3f); p0 = Mathf.Atan2(q.Y, r) + Bend(Arm1, d, Arm2); e0 = -(Mathf.Pi - Bend(Arm1, Arm2, d)); _last = (y0, p0, e0); }
        var o = _last; _t1.Transform = new Transform3D(new Basis(Vector3.Up, o.Item1 * k) * new Basis(Vector3.Right, Mathf.Lerp(-0.35f, o.Item2, k)), _tool); _t2.Transform = new Transform3D(new Basis(Vector3.Right, Mathf.Lerp(2.10f, o.Item3, k)), _t2Home.Origin);
    }
    (float, float, float) _last = (0, -0.35f, 2.1f);
}

/// <summary>Arcs, sparks, seams and scan lines for the crawlers. A few of each are made once and lent out.</summary>
public partial class WeldFx : Node3D
{
    sealed class Kit
    {
        public Crawler? By; public Crawler.Mode How; public OmniLight3D Light = null!; public MeshInstance3D Arc = null!, Scan = null!; public GpuParticles3D Sparks = null!; public ShaderMaterial ArcMat = null!, ScanMat = null!; public AudioStreamPlayer3D? Sound; public Seam? Seam; public float Flick;
    }
    sealed class Seam { public MeshInstance3D Quad = null!; public ShaderMaterial Mat = null!; public float Age; public bool Hot; }
    readonly List<Kit> _kits = new(); readonly List<Seam> _seams = new(); readonly Random _r = new();
    /// <summary>How many robots can work with light and sparks at once.</summary>
    public int Most = 5;
    /// <summary>For work outside: no weight that pulls the sparks down, no haze that the light could hang in, and no shadows, which nobody would see from so far.</summary>
    public bool Vacuum;
    float _t; Shader? _seamShader;

    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; for (int i = 0; i < Most; i++) _kits.Add(Make()); }

    Kit Make()
    {
        var k = new Kit { ArcMat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ship/weld_arc.gdshader") }, ScanMat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ship/weld_scan.gdshader") } };
        k.Light = new OmniLight3D { LightColor = new Color("#a9ccff"), OmniRange = 4.2f, OmniAttenuation = 1.15f, LightEnergy = 0, LightSize = 0.01f, ShadowEnabled = true, ShadowBias = 0.02f, ShadowNormalBias = 0.6f, LightVolumetricFogEnergy = Vacuum ? 0 : 1.6f, Visible = false }; if (Vacuum) { k.Light.ShadowEnabled = false; k.Light.OmniRange = 5.5f; } AddChild(k.Light);
        k.Arc = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * 0.62f }, MaterialOverride = k.ArcMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; AddChild(k.Arc);
        k.Scan = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(0.34f, 0.44f) }, MaterialOverride = k.ScanMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; AddChild(k.Scan);
        var pm = new ParticleProcessMaterial { Direction = Vector3.Up, Spread = 58, InitialVelocityMin = 0.7f, InitialVelocityMax = 3.4f, Gravity = Vacuum ? Vector3.Zero : new Vector3(0, -9.0f, 0), DampingMin = 0.2f, DampingMax = 1.2f, ScaleMin = 0.5f, ScaleMax = 1.5f, LifetimeRandomness = 0.6f, ParticleFlagAlignY = true };
        k.Sparks = new GpuParticles3D { Amount = 64, Lifetime = 0.75, Emitting = false, ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = new Vector2(0.0042f, 0.075f), Material = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ship/weld_spark.gdshader") } }, VisibilityAabb = new Aabb(new Vector3(-2.5f, -3, -2.5f), new Vector3(5, 5, 5)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TransformAlign = GpuParticles3D.TransformAlignEnum.YToVelocity }; AddChild(k.Sparks);
        return k;
    }

    static Basis Face(Vector3 n, Vector3 x) { x = (x - n * x.Dot(n)).Normalized(); return new Basis(x, n.Cross(x), n); }

    public void Start(Crawler c, Crawler.Mode how, Vector3 at, Vector3 n, Vector3 along, float seconds)
    {
        Stop(c); var k = _kits.FirstOrDefault(x => x.By == null); if (k == null) return; k.By = c; k.How = how; k.Light.GlobalPosition = at + n * 0.05f;
        if (how == Crawler.Mode.Weld)
        {
            _seamShader ??= Keep.Load<Shader>("res://shaders/ship/weld_seam.gdshader"); var m = new ShaderMaterial { Shader = _seamShader }; m.SetShaderParameter(Nm.Of("seed"), (float)_r.NextDouble() * 10); m.SetShaderParameter(Nm.Of("head"), 0f);
            var mesh = new QuadMesh { Size = new Vector2(0.12f, 0.030f) }; var q = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(q); q.GlobalTransform = new Transform3D(Face(n, along), at + n * 0.004f); k.Seam = new Seam { Quad = q, Mat = m, Hot = true }; _seams.Add(k.Seam);
            while (_seams.Count > 14) { _seams[0].Quad.QueueFree(); _seams.RemoveAt(0); }
        }
        if (how == Crawler.Mode.Inspect) { k.Scan.GlobalTransform = new Transform3D(Face(n, along), at + n * 0.012f); k.Scan.Visible = true; }
    }

    /// <summary>Called by the robot each frame while it works. run is 0 to 1 while the tool is on.</summary>
    public void Run(Crawler c, float run, Vector3 tip, float t)
    {
        var k = _kits.FirstOrDefault(x => x.By == c); if (k == null) return; bool on = run is > 0 and < 1;
        if (k.How == Crawler.Mode.Weld)
        {
            // short circuits: the arc stutters, catches, dips
            float n = (float)_r.NextDouble(); k.Flick = n < 0.10f ? 0.08f : Mathf.Lerp(k.Flick, 0.65f + n * 0.7f, 0.6f); float p = on ? k.Flick : 0;
            if (on && !k.Arc.Visible && Hearing.Of(c.Room) > 0.5f) { Sfx.I?.At("weld_start", k.Light, -30, 1, 6); k.Sound = Sfx.I?.Loop("weld_loop", k.Light, -32, 6); }
            if (!on && k.Arc.Visible) { if (k.Sound != null) Sfx.I?.At("weld_stop", k.Light, -32, 1, 6); k.Sound?.QueueFree(); k.Sound = null; }
            k.Light.Visible = k.Arc.Visible = on; k.Light.LightEnergy = 1.7f * p; k.Light.GlobalPosition = k.Light.GlobalPosition.Lerp(tip + c.Upward * 0.05f, 0.5f); k.Arc.GlobalPosition = tip; k.ArcMat.SetShaderParameter(Nm.Of("power"), p); k.ArcMat.SetShaderParameter(Nm.Of("seed"), (float)_r.NextDouble() * 6.28f);
            k.Sparks.GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, c.Upward.Dot(Vector3.Up) < -0.99f ? Vector3.Right : c.Upward)), tip); k.Sparks.Emitting = on; k.Seam?.Mat.SetShaderParameter(Nm.Of("head"), run);
        }
        else if (k.How == Crawler.Mode.Drill)
        {
            if (on && k.Sound == null) { k.Sound = Hearing.Of(c.Room) > 0.5f ? Sfx.I?.At("drill", k.Light, -32, (float)(0.95 + _r.NextDouble() * 0.1), 5) : null; if (k.Sound != null) k.Sound.Finished += () => k.Sound = null; k.Light.GlobalPosition = tip; }
            k.Sparks.GlobalPosition = tip; k.Sparks.Emitting = on && _r.NextDouble() < 0.7;
        }
        else { k.Scan.Visible = true; k.ScanMat.SetShaderParameter(Nm.Of("at"), 0.5f + 0.46f * Mathf.Sin(_t * 1.5f)); k.ScanMat.SetShaderParameter(Nm.Of("power"), Mathf.Clamp(Mathf.Min(t, 1 - t) * 12, 0, 1)); }
    }

    public void Stop(Crawler c)
    {
        var k = _kits.FirstOrDefault(x => x.By == c); if (k == null) return;
        if (k.Arc.Visible && k.Sound != null) Sfx.I?.At("weld_stop", k.Light, -32, 1, 6);
        if (k.Sound != null && IsInstanceValid(k.Sound)) k.Sound.QueueFree(); k.Sound = null; k.Light.Visible = k.Arc.Visible = k.Scan.Visible = false; k.Sparks.Emitting = false; if (k.Seam != null) k.Seam.Hot = false; k.Seam = null; k.By = null;
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        for (int i = _seams.Count - 1; i >= 0; i--)
        {
            var s = _seams[i]; if (s.Hot) continue; s.Age += d; if (s.Age < 12) s.Mat.SetShaderParameter(Nm.Of("cool"), s.Age);
            if (s.Age > 70) { s.Mat.SetShaderParameter(Nm.Of("fade"), Mathf.Clamp(1 - (s.Age - 70) / 6, 0, 1)); if (s.Age > 76) { s.Quad.QueueFree(); _seams.RemoveAt(i); } }
        }
    }
}

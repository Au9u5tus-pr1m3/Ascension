using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>
/// Something alive on long legs, seen only as a shape. Small ones run through a place and are gone; the great ones wade far out where the haze is.
/// The legs are real: each foot stays where it was put until the next step.
/// </summary>
public partial class LandStrider : Node3D
{
    sealed class Leg { public MeshInstance3D A = null!, B = null!; public Vector3 Hip, Home, Foot, From, To; public float T = 1, Turn; public int Set; }
    LandWorld _w = null!; readonly List<Leg> _legs = new(); Node3D _body = null!; ShaderMaterial _m = null!; float _high = 2, _speed = 14, _t, _life = 1e9f, _stepTime = 0.16f, _stride = 1.6f, _seen, _wander; Vector3 _at, _way = Vector3.Forward; int _set; float _setT; bool _great; Vector3[] _road = Array.Empty<Vector3>(); int _leg;
    public Vector3 Where => _at; /// <summary>One of its feet has just come down.</summary>
    public bool Fell_; /// <summary>How near one may come before it goes to mist, when it is not the usual.</summary>
    public float Near_ = -1;

    /// <summary>A hunter crosses this place after so many seconds, coming from beyond his sight and running on.</summary>
    public static LandStrider Charge(LandWorld w, Vector3 prey, Vector3 at, float after)
    {
        var g = new RandomNumberGenerator(); g.Randomize(); var way = (prey - at) with { Y = 0 }; way = way.LengthSquared() < 0.5f ? new Vector3(g.Randfn(), 0, g.Randfn()).Normalized() : way.Normalized().Rotated(Vector3.Up, g.RandfRange(-0.9f, 0.9f)); float v = 17; return new LandStrider { _w = w, _high = g.RandfRange(2.0f, 2.7f), _speed = v, _way = way, _at = at - way * v * after, _life = after + 4.2f, _stepTime = 0.13f, _stride = 2.6f };
    }
    /// <summary>A great one, walking a road of its own for as long as he is here.</summary>
    public static LandStrider Great(LandWorld w, float high, float speed, params Vector3[] road) => new() { _w = w, _great = true, _high = high, _speed = speed, _road = road, _at = road[0], _way = (road[1] - road[0]).Normalized(), _stepTime = 2.1f, _stride = high * 0.55f };

    /// <summary>A small one that runs round and round where it lives.</summary>
    public static LandStrider Round(LandWorld w, Vector3 at, float r) { var g = new RandomNumberGenerator(); g.Randomize(); float a0 = g.Randf() * 6.28f; var road = Enumerable.Range(0, 7).Select(i => at + new Vector3(Mathf.Cos(a0 + i * 0.9f), 0, Mathf.Sin(a0 + i * 0.9f)) * r * g.RandfRange(0.6f, 1.2f)).ToArray(); return new LandStrider { _w = w, _high = g.RandfRange(1.6f, 2.3f), _speed = g.RandfRange(6, 9), _road = road, _at = road[0], _way = (road[1] - road[0]).Normalized(), _stepTime = 0.17f, _stride = 2.0f }; }
    public override void _Ready()
    {
        TopLevel = true; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _m = _w.Look.Make("beast"); _m.SetShaderParameter(Nm.Of("near_out"), Near_ > 0 ? Near_ : _great ? 40f : 7f); _body = new Node3D(); AddChild(_body); _body.AddChild(new MeshInstance3D { Mesh = Hull(_great), MaterialOverride = _m, Scale = Vector3.One * _high * (_great ? 0.62f : 1.05f) }); int n = _great ? 6 : 6; float hw = _great ? 0.16f : 0.20f, thick = _great ? 0.030f : 0.042f;
        for (int i = 0; i < n; i++)
        {
            float s = i % 2 == 0 ? -1 : 1; int row = i / 2; float z = (row - 1) * (_great ? 0.30f : 0.34f); var l = new Leg { Hip = new Vector3(s * hw, _great ? -0.02f : 0, z) * _high, Home = new Vector3(s * (_great ? 0.42f : 0.72f), 0, z * (_great ? 1.7f : 2.0f)) * _high, Set = (i + row) % 2, Turn = s };
            l.A = Bar(thick * 1.25f, thick * 0.8f); l.B = Bar(thick * 0.8f, thick * 0.22f); AddChild(l.A); AddChild(l.B); l.Foot = l.From = l.To = Ground(_at + Turned(l.Home)); _legs.Add(l);
        }
        MeshInstance3D Bar(float a, float b) => new() { Mesh = new CylinderMesh { TopRadius = b * _high, BottomRadius = a * _high, Height = 1, RadialSegments = 7, Rings = 1 }, MaterialOverride = _m };
    }
    Vector3 Turned(Vector3 v) => new Basis(Vector3.Up, Mathf.Atan2(-_way.X, -_way.Z)) * v;
    Vector3 Ground(Vector3 p) => new(p.X, _w.Land.Height(p.X, p.Z), p.Z);

    /// <summary>The body: a long keel with a ridge of blades along the back and strands under it.</summary>
    static readonly Dictionary<bool, ArrayMesh> _hull = new();
    static ArrayMesh Hull(bool great)
    {
        if (_hull.TryGetValue(great, out var had)) return had; var v = new List<Vector3>(); var ix = new List<int>(); const int A = 14, B = 26; var g = new RandomNumberGenerator { Seed = great ? 5u : 9u };
        for (int j = 0; j <= B; j++) { float t = j / (float)B, z = Mathf.Lerp(-0.62f, great ? 0.62f : 0.95f, t), fat = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Pi * Mathf.Pow(t, great ? 0.9f : 0.62f))), 0.75f), w = (great ? 0.30f : 0.17f) * fat + 0.004f, h = (great ? 0.115f : 0.11f) * fat + 0.004f, lift = great ? 0.05f * Mathf.Cos((t - 0.5f) * 3) : 0.10f * t * t - 0.05f * Mathf.Sin(t * 3); for (int i = 0; i < A; i++) { float a = i * Mathf.Tau / A, c = Mathf.Cos(a), s = Mathf.Sin(a); v.Add(new Vector3(c * w, s * h * (s > 0 ? 1.25f : 0.62f) + lift, z)); } }
        for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int a = j * A + i, b = j * A + (i + 1) % A; ix.AddRange(new[] { a, b, a + A, b, b + A, a + A }); }
        void Blade(Vector3 p, Vector3 up, Vector3 along, float tall, float wide) { int k = v.Count; for (int i = 0; i <= 5; i++) { float t = i / 5f, w = wide * (1 - t) * (0.6f + 0.6f * t); var c = p + up * tall * t + along * tall * 0.45f * t * t; v.Add(c - along * w); v.Add(c + along * w); if (i > 0) { int q = k + i * 2; ix.AddRange(new[] { q - 2, q - 1, q, q - 1, q + 1, q }); } } }
        int blades = great ? 9 : 11; for (int i = 0; i < blades; i++) { float t = (i + 0.7f) / (blades + 0.4f), z = Mathf.Lerp(-0.5f, great ? 0.5f : 0.8f, t); Blade(new Vector3(0, great ? 0.10f : 0.06f, z), new Vector3(g.RandfRange(-0.12f, 0.12f), 1, 0).Normalized(), new Vector3(0, 0, 1), (great ? 0.26f : 0.17f) * Mathf.Sin(Mathf.Pi * (0.15f + 0.7f * t)) * g.RandfRange(0.7f, 1.2f), 0.045f); }
        for (int i = 0; i < (great ? 30 : 10); i++) { float z = g.RandfRange(-0.45f, 0.45f), x = g.RandfRange(-0.22f, 0.22f) * (great ? 1 : 0.5f); Blade(new Vector3(x, great ? -0.02f : -0.03f, z), new Vector3(g.RandfRange(-0.1f, 0.1f), -1, g.RandfRange(-0.1f, 0.2f)).Normalized(), new Vector3(0.7f, 0, 0.7f), (great ? 0.55f : 0.16f) * g.RandfRange(0.4f, 1.1f), 0.008f); }
        // the head: a wedge that looks down
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); foreach (var p in v) st.AddVertex(p); foreach (var i in ix) st.AddIndex(i); st.GenerateNormals(); return _hull[great] = st.Commit();
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.05f); _t += d; if (_road.Length > 1) { var to = (_road[(_leg + 1) % _road.Length] - _at) with { Y = 0 }; if (to.Length() < _high) _leg = (_leg + 1) % _road.Length; _way = _way.Slerp(to.Normalized(), 1 - Mathf.Exp(-d * (_great ? 0.12f : 2.2f))).Normalized(); }
        _at += _way * _speed * d; _seen = Mathf.MoveToward(_seen, _t > _life - 0.6f ? 0 : 1, d * (_great ? 0.5f : 2.2f)); _m.SetShaderParameter(Nm.Of("seen"), _seen); if (_t > _life) { Visible = false; SetProcess(false); return; }
        // the sets of legs take turns
        _setT += d; bool still = _legs.All(l => l.T >= 1); if (still || _setT > _stepTime * 1.15f) { float worst = 0; foreach (var l in _legs) if (l.Set == _set) worst = Mathf.Max(worst, Flat(l.Foot - (_at + Turned(l.Home)))); if (worst > _stride * 0.35f) { foreach (var l in _legs) if (l.Set == _set) { l.From = l.Foot; l.To = Ground(_at + Turned(l.Home) + _way * (_stride * 0.5f + _speed * _stepTime)); l.T = 0; } _set = 1 - _set; _setT = 0; } }
        float low = 0; foreach (var l in _legs) { if (l.T < 1) { l.T = Mathf.Min(1, l.T + d / _stepTime); float k = l.T * l.T * (3 - 2 * l.T); l.Foot = l.From.Lerp(l.To, k) + new Vector3(0, Mathf.Sin(l.T * Mathf.Pi) * _high * (_great ? 0.20f : 0.30f), 0); if (l.T >= 1) { if (_great) Fell_ = true; else if (_road.Length == 0) Sfx.I.Play("land_beast_step", -22); } } low += l.T >= 1 ? l.Foot.Y : l.To.Y; }
        float y = low / _legs.Count + _high * (_great ? 0.98f : 0.72f) + Mathf.Sin(_t * (_great ? 0.9f : 15)) * _high * 0.02f; _at.Y = Mathf.Lerp(_at.Y == 0 ? y : _at.Y, y, 1 - Mathf.Exp(-d * (_great ? 0.8f : 9))); var b = Basis.LookingAt(_way, Vector3.Up); _body.GlobalTransform = new Transform3D(b * Basis.FromEuler(new Vector3(0.05f * Mathf.Sin(_t * (_great ? 0.45f : 15)), 0, 0.04f * Mathf.Sin(_t * (_great ? 0.6f : 7.5f)))), _at);
        foreach (var l in _legs)
        {
            var hip = _body.GlobalTransform * l.Hip; var v = l.Foot - hip; float len = v.Length(), a = _high * (_great ? 0.60f : 0.72f), c = _high * (_great ? 0.66f : 0.82f), dd = Mathf.Min(len, (a + c) * 0.998f); float x = (a * a - c * c + dd * dd) / (2 * dd), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); var dir = v / Mathf.Max(len, 0.001f); var outw = (Turned(new Vector3(l.Turn, 0, 0)) + Vector3.Up * (_great ? 0.8f : 1.5f)).Normalized(); outw = (outw - dir * outw.Dot(dir)).Normalized(); var knee = hip + dir * x + outw * h; Lay(l.A, hip, knee); Lay(l.B, knee, l.Foot);
        }
    }
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static void Lay(MeshInstance3D m, Vector3 a, Vector3 b) { var y = b - a; float l = y.Length(); y /= Mathf.Max(l, 0.001f); var x = (Mathf.Abs(y.Y) > 0.98f ? Vector3.Right : Vector3.Up).Cross(y).Normalized(); m.GlobalTransform = new Transform3D(new Basis(x, y * l, x.Cross(y)), (a + b) / 2); }
}

/// <summary>Wings far off: a loose flock that keeps together, turns, and never comes near.</summary>
public partial class LandFlock : Node3D
{
    MultiMesh _mm = null!; Vector3[] _p = [], _v = []; float[] _ph = []; Vector3 _home; float _t; ShaderMaterial _m = null!; public int Count = 34; public float Round = 90, High = 60;
    public static LandFlock Make(LandWorld w, Vector3 home, int n, float round) { var f = new LandFlock { Count = n, _home = home, Round = round, High = home.Y }; f._m = w.Look.Make("wing"); return f; }
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; var g = new RandomNumberGenerator { Seed = (ulong)(_home.X * 7 + _home.Z * 13 + 99999) }; _p = new Vector3[Count]; _v = new Vector3[Count]; _ph = new float[Count]; for (int i = 0; i < Count; i++) { _p[i] = _home + new Vector3(g.Randfn(), g.Randfn() * 0.3f, g.Randfn()) * Round * 0.3f; _v[i] = new Vector3(g.Randfn(), 0, g.Randfn()).Normalized() * 11; _ph[i] = g.Randf() * 6.28f; }
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); void T(float x0, float z0, float x1, float z1, float x2, float z2) { foreach (var (x, z) in new[] { (x0, z0), (x1, z1), (x2, z2) }) { st.SetUV(new Vector2(Mathf.Abs(x), 0)); st.AddVertex(new Vector3(x, 0, z)); } } foreach (float s in new[] { -1f, 1f }) { T(0, -0.10f, s * 0.5f, -0.16f, 0, 0.16f); T(s * 0.5f, -0.16f, s * 1.15f, 0.10f, s * 0.42f, 0.06f); T(s * 0.5f, -0.16f, s * 0.42f, 0.06f, 0, 0.16f); } T(-0.05f, -0.42f, 0.05f, -0.42f, 0, 0.62f);
        _mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = st.Commit(), InstanceCount = Count }; AddChild(new MultiMeshInstance3D { Multimesh = _mm, MaterialOverride = _m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(_home - Vector3.One * Round * 3, Vector3.One * Round * 6) }); for (int i = 0; i < Count; i++) _mm.SetInstanceCustomData(i, new Color(_ph[i], 0, 0));
    }
    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.05f); _t += d; var mid = Vector3.Zero; var way = Vector3.Zero; for (int i = 0; i < Count; i++) { mid += _p[i]; way += _v[i]; } mid /= Count; way /= Count; var aim = _home + new Vector3(Mathf.Sin(_t * 0.05f) * Round, Mathf.Sin(_t * 0.09f) * Round * 0.16f, Mathf.Sin(_t * 0.071f + 1) * Round);
        for (int i = 0; i < Count; i++) { var a = (mid - _p[i]) * 0.05f + (way - _v[i]) * 0.5f + (aim - _p[i]) * 0.045f; int k = (i * 7 + (int)(_t * 9)) % Count; for (int q = 0; q < 6; q++) { int j = (k + q * 5) % Count; if (j == i) continue; var e = _p[i] - _p[j]; float l = e.LengthSquared(); if (l < 30) a += e / Mathf.Max(l, 0.5f) * 9; } _v[i] += a * d; _v[i].Y *= 1 - 0.6f * d; float s = _v[i].Length(); _v[i] *= Mathf.Clamp(s, 8, 14) / Mathf.Max(s, 0.01f); _p[i] += _v[i] * d; var f = _v[i].Normalized(); var side = f.Cross(Vector3.Up).Normalized(); var up = (side.Cross(f) + side * Mathf.Clamp(a.Dot(side) * 0.05f, -0.8f, 0.8f)).Normalized(); side = f.Cross(up).Normalized(); _mm.SetInstanceTransform(i, new Transform3D(new Basis(side, up, -f), _p[i])); }
    }
}

using Godot;
using static Ascension.PKit;

namespace Ascension;

/// <summary>A street of deep concrete fronts in the rain: a crowd, a line of shields, a car on fire.</summary>
internal sealed partial class StreetSet : FilmSet
{
    readonly List<(OmniLight3D l, MeshInstance3D card, bool red, float ph)> _beacons = new(); OmniLight3D _fire = null!, _fire2 = null!; Node3D _runners = null!, _runners2 = null!, _mass = null!, _speaker = null!, _line = null!; public ShaderMaterial Rain = null!; readonly Node3D[] _all = new Node3D[5]; SpotLight3D _heli = null!;
    public const float LineZ = -6f; public static readonly Vector3 Car = new(4.3f, 0, 1.2f);
    public override void Build()
    {
        Env = PKit.Env(L(0.30f, 0.40f, 0.62f), 0.07f, 1.1f); Haze(Env, 0.014f, 46, L(0.72f, 0.80f, 0.95f), 0.35f); Mist(Env, L(0.13f, 0.085f, 0.09f), 0.32f, 0.010f, 1f); Env.SsrEnabled = true; Env.SsrMaxSteps = 56; Env.SsrDepthTolerance = 0.6f;
        Look = new(V(0.86f, 0.96f, 1.16f), V(1f, 0.99f, 1.0f), V(1.06f, 1.0f, 0.92f), 1.02f, 1.34f, 1f, 0.070f, 0.65f, 0.55f, 0f, 0.42f, 0.0022f);
        Ground(Shade("wet_road", ("puddles", 0.62f), ("lanes", 1f), ("glossy", 0.045f)), 60, 170, V(0, 0, 0)); foreach (int s in new[] { -1, 1 }) for (int i = -12; i < 13; i++) Put(this, new BoxMesh { Size = V(3.6f, 0.18f, 5.96f) }, At(V(s * 9.9f, 0.09f, i * 6f)), Shade2);
        var f = new[] { new List<Transform3D>(), new(), new() }; foreach (int s in new[] { -1, 1 }) { float z = -62; int b = 0; while (z < 66) { int w = R.RandiRange(3, 6), h = R.RandiRange(6, 13), k = (b + (s > 0 ? 1 : 0)) % 3; float back = Rf(0, 1.8f); for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) f[k].Add(new Transform3D(new Basis(Vector3.Up, -s * Mathf.Pi / 2), V(s * (12.2f + back), 0.2f + y * 3.4f, z + 1.8f + x * 3.6f))); z += w * 3.6f + (b % 3 == 2 ? 5.5f : 0.3f); b++; } }
        var c = Shade("concrete", ("base", L(0.075f, 0.075f, 0.080f)), ("wet", 0.75f)); for (int k = 0; k < 3; k++) { var m = Part("facades", "fac_" + (char)('a' + k)); var mi = Many(this, m, f[k], _ => new Color(R.Randf(), 0.20f, 0, 0)); for (int i = 0; i < m.GetSurfaceCount(); i++) if (m.SurfaceGetMaterial(i) == Mat("concrete")) m.SurfaceSetMaterial(i, c); }
        var lp = new List<Transform3D>(); for (int i = -2; i <= 2; i++) foreach (int s in new[] { -1, 1 }) lp.Add(At(V(s * 8.4f, 0.18f, i * 24 + 9 + s * 5), s > 0 ? 180 : 0)); Many(this, Part("lamp_post"), lp); Many(this, Part("lamp_post", "lamp"), lp, null, null, false); foreach (var t in lp) if (Mathf.Abs(t.Origin.Z) < 42) Spot(this, t * V(1.75f, 8.5f, 0), t * V(1.9f, 0, 0), L(1f, 0.62f, 0.30f), 4, 15, 56, false, 1.2f);
        // fire
        Put(this, "car", "main", At(Car, 62)); var fl = Shade("flame", ("height", 2.5f), ("width", 1.25f), ("spread", 1.25f), ("energy", 1.35f)); Cards(this, 34, Car + V(0, 0.75f, 0), fl, new Aabb(V(-5, -1, -5), V(10, 9, 10)), i => new Color(i / 34f, Rf(0, 1), 0, Rf(0.6f, 1.25f))); var f2 = Shade("flame", ("height", 1.7f), ("width", 1.0f), ("spread", 1.6f), ("energy", 1.3f)); Cards(this, 20, V(-4.6f, 0.2f, 4.2f), f2, new Aabb(V(-5, -1, -5), V(10, 9, 10)), i => new Color(i / 20f, Rf(0, 1), 0, Rf(0.6f, 1.1f)));
        for (int i = 0; i < 7; i++) Put(this, "barrier", "main", At(V(-4.6f + Rf(-1.4f, 1.4f), Rf(0.05f, 0.5f), 4.2f + Rf(-1, 1)), Rf(0, 360), Rf(-50, 50), Rf(-30, 30)));
        foreach (var (p, sz, n) in new[] { (Car + V(0, 1.4f, 0), 1f, 70), (V(-4.6f, 0.9f, 4.2f), 0.7f, 44) }) { var s = Shade("puffs", ("rise", V(1.2f, 19 * sz, -0.8f)), ("drift", V(5f, 0, -7f)), ("spread0", 0.6f), ("spread1", 3.2f), ("size0", 0.75f * sz), ("size1", 5.2f * sz), ("speed", 0.085f), ("curl", 0.9f), ("lit", L(0.10f, 0.095f, 0.105f)), ("dark", L(0.008f, 0.008f, 0.010f)), ("light_dir", V(0.2f, 0.5f, -1)), ("under", V(0.55f, 0.13f, 0.02f)), ("under_reach", 0.10f), ("opacity", 0.62f), ("soft", 1f)); Cards(this, n, p, s, new Aabb(V(-15, -3, -20), V(40, 40, 40)), i => new Color(i / (float)n, Rf(0, 1), 0, Rf(0.8f, 1.25f))); }
        _fire = Omni(this, Car + V(0, 2.2f, 0.3f), L(1f, 0.40f, 0.10f), 7, 24, true, 1.2f); _fire2 = Omni(this, V(-4.6f, 1.5f, 4.2f), L(1f, 0.38f, 0.09f), 4, 15, false, 1.2f);
        var em = Shade("motes", ("box", V(16, 9, 18)), ("flow", V(0.5f, 1.5f, -0.6f)), ("wander", 0.5f), ("size", 0.016f), ("tint", L(1f, 0.36f, 0.07f)), ("energy", 5f), ("flicker", 0.6f), ("streak", 1.4f), ("fade_low", 0.7f)); Cards(this, 520, V(0, 4.4f, 0), em, new Aabb(V(-12, -8, -12), V(24, 20, 24)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), Rf(0.4f, 1.5f)));
        // weather
        Rain = Shade("rain", ("box", V(20, 10, 20)), ("speed", 10f), ("energy", 0.34f), ("fire_x", 4.3f)); Cards(this, 5200, V(0, 5, 0), Rain, new Aabb(V(-90, -10, -90), V(180, 40, 180)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), R.Randf())); var sp = Shade("splash", ("energy", 0.55f), ("tint", L(0.55f, 0.68f, 1f))); var st = new Transform3D[900]; for (int i = 0; i < st.Length; i++) st[i] = At(V(Rf(-8, 8), 0.01f, Rf(-15, 22))); Many(this, new QuadMesh { Size = Vector2.One }, st, _ => new Color(R.Randf(), R.Randf(), 0, 0), sp, false, 1);
        // the line
        _line = new Node3D(); AddChild(_line); var cop = new List<Transform3D>(); var sh = new List<Transform3D>(); for (int r = 0; r < 3; r++) for (int i = -12; i <= 12; i++) { var p = V(i * 0.60f + (r % 2) * 0.3f + Rf(-0.05f, 0.05f), 0, LineZ - r * 0.95f + Rf(-0.09f, 0.09f)); float yaw = Rf(-6, 6); cop.Add(At(p, yaw)); if (r < 2) { var b = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); sh.Add(new Transform3D(b * Basis.FromEuler(V(Rf(-0.10f, 0.0f), Rf(-0.1f, 0.1f), Rf(-0.03f, 0.03f))), p + b * V(0.10f, 1.06f + Rf(-0.03f, 0.03f) + r * 0.22f, 0.54f))); } }
        Crowd2(_line, "p_riot", cop, _ => ("shield", 0.22f), ("cloth", L(0.012f, 0.014f, 0.020f)), ("legs", L(0.010f, 0.011f, 0.015f)), ("hard", L(0.018f, 0.021f, 0.028f)), ("tint_vary", 0.1f), ("wet", 1f)); Many(_line, Part("shield"), sh);
        foreach (var (x, z, y) in new[] { (-4.6f, -13f, 196f), (1.2f, -15f, 172f), (5.4f, -12.5f, 160f), (-1.6f, -24f, 180f) }) { Put(this, "car", "main", At(V(x, 0, z), y)); foreach (int s in new[] { -1, 1 }) { bool red = s > 0; var p = V(x + s * 0.42f, 1.60f, z + 0.1f); var col = red ? L(1f, 0.05f, 0.03f) : L(0.08f, 0.22f, 1f); _beacons.Add((Omni(this, p + V(0, 0.4f, 0.4f), col, 5, 17, false, 1.2f), Shine(this, p, 1.5f, col, 3.2f, 34, 0.5f), red, Rf(0, 1))); } }
        var kb = Spot(this, V(-3.5f, 5.5f, -22), V(0.5f, 1.2f, 4), L(0.52f, 0.68f, 1f), 10, 48, 30, true, 1.0f); kb.LightAngularDistance = 0; Spot(this, V(5.5f, 6.5f, -26), V(-2, 1, 6), L(0.45f, 0.62f, 1f), 7, 50, 26, false, 0.9f);
        // the crowd
        string[] who = { "p_hood", "p_coat", "p_fem", "p_puff" }; var P = new (string, Variant)[] { ("cloth", L(0.035f, 0.035f, 0.042f)), ("tint_vary", 0.9f), ("wet", 0.9f) }; string[] acts = { "pump", "pump_b", "shout", "shout", "push", "wait_b", "pump" };
        _mass = new Node3D(); AddChild(_mass); _mass.Name = "mass"; for (int k = 0; k < 4; k++) { var l = new List<Transform3D>(); for (int i = 0; i < 46; i++) { float z = -1.6f + 15f * Mathf.Pow(R.Randf(), 1.15f), x = Rf(-7.4f, 7.4f); if (V(x, 0, z).DistanceTo(Car) < 3.0f || V(x, 0, z).DistanceTo(V(-4.6f, 0, 4.2f)) < 2.2f || (z > 4.4f && Mathf.Abs(x + 1.2f) < 1.9f && z < 11)) continue; l.Add(At(V(x, 0, z), 180 + Rf(-25, 25))); } Crowd2(_mass, who[k], l, _ => (acts[R.RandiRange(0, 6)], Rf(0.7f, 1.5f)), P); }
        _runners = new Node3D(); AddChild(_runners); for (int k = 0; k < 4; k++) { var l = new List<Transform3D>(); for (int i = 0; i < 12; i++) l.Add(At(V(Rf(-6.8f, 6.8f), 0, 4 + Rf(0, 15)), Rf(-14, 14))); Crowd2(_runners, who[k], l, i => (i % 5 == 0 ? "run_b" : "run", 1.45f), P); }
        _runners2 = new Node3D(); AddChild(_runners2); for (int k = 0; k < 4; k++) { var l = new List<Transform3D>(); for (int i = 0; i < 9; i++) l.Add(At(V(-8 - Rf(0, 13), 0, 7.0f + Rf(0, 5.2f)), 90 + Rf(-12, 12))); Crowd2(_runners2, who[k], l, i => (i % 6 == 0 ? "run_b" : "run", 1.5f), P); }
        _speaker = new Node3D { Position = V(-0.9f, 1.02f, 6.2f) }; AddChild(_speaker); Crowd2(_speaker, "p_hood", new[] { At(V(0, 0, 0), 196) }, _ => ("horn", 0.55f), P); { var b = At(Vector3.Zero, 196); Put(_speaker, "megaphone", "main", b * At(People.Get("p_hood").Where("horn", "hand_R") + V(0.02f, 0.17f, 0.10f), 0, -9, 0, 1.2f)); } for (int i = 0; i < 3; i++) Put(_speaker, "barrier", "main", At(V(Rf(-0.3f, 0.3f), -0.62f + i * 0.2f, Rf(-0.2f, 0.2f)), i * 55, 88));
        _heli = Spot(this, V(-6, 34, 14), V(0, 0, -1), L(0.86f, 0.93f, 1f), 0, 60, 11, true, 1.6f, 0, 0.5f); _all[0] = _mass; _all[1] = _runners; _all[2] = _runners2; _all[3] = _speaker; _all[4] = _line;
        var bk = new List<Transform3D>[6]; for (int i = 0; i < 6; i++) bk[i] = new(); for (int i = 0; i < 26; i++) bk[i % 6].Add(At(V(Rf(-90, 90), -2, -88 - Rf(0, 120)), R.RandiRange(0, 3) * 90, 0, 0, Rf(0.5f, 0.9f))); var city = Shade("tower", ("energy", 2.2f), ("lit", 0.22f)); for (int i = 0; i < 6; i++) { var mi = Many(this, Part("towers", $"tw_{i}"), bk[i], null, city, false); }
    }
    static Material? _s2; static Material Shade2 => _s2 ??= Shade("wet_road", ("puddles", 0.35f), ("lanes", 0f), ("slabs", 1.2f), ("glossy", 0.09f));
    public override void _ExitTree() { _s2 = null; }
    void Crowd2(Node3D p, string who, IReadOnlyList<Transform3D> at, Func<int, (string clip, float speed)> act, params (string, Variant)[] q) { if (at.Count == 0) return; var (f, m) = Who(who, q); var ph = new float[at.Count]; for (int i = 0; i < ph.Length; i++) ph[i] = R.Randf(); Many(p, f.Mesh, at, i => { var a = act(i); return People.Custom(a.clip, ph[i], a.speed * (0.9f + 0.2f * ph[(i + 1) % ph.Length])); }, m, true, 3f); }
    public override void Tick(double t)
    {
        foreach (var (l, c, red, ph) in _beacons) { float a = (float)((t * 1.55 + ph + (red ? 0.5 : 0)) % 1.0); float e = Mathf.Exp(-Mathf.Pow((a - 0.25f) * 9, 2)) + 0.75f * Mathf.Exp(-Mathf.Pow((a - 0.42f) * 11, 2)); l.LightEnergy = 6.5f * e; c.SetInstanceShaderParameter("level", 0.05f + e); }
        float n = 0.80f + 0.20f * Mathf.Sin((float)t * 13.1f) * Mathf.Sin((float)t * 7.7f) + 0.12f * Mathf.Sin((float)t * 23.3f); _fire.LightEnergy = 7.5f * n; _fire.Position = Car + V(0.18f * Mathf.Sin((float)t * 9), 2.1f + 0.15f * Mathf.Sin((float)t * 11), 0.3f); _fire2.LightEnergy = 4 * (1.7f - n * 0.75f);
    }
    /// <summary>Who is on the street for this shot, and how far the runners have come.</summary>
    public void Cast(bool mass, bool run, bool run2, bool speaker, bool line, float gone = 0) { _mass.Visible = mass; _runners.Visible = run; _runners2.Visible = run2; _speaker.Visible = speaker; _line.Visible = line; _runners.Position = V(0, 0, 5.4f * gone); _runners2.Position = V(5.6f * gone, 0, 0); }
    /// <summary>A searchlight from above, for the view straight down.</summary>
    public void Search(float e, Vector3 at) { _heli.LightEnergy = e; _heli.Visible = e > 0.01f; if (e > 0.01f) { var p = V(-6, 34, 14); _heli.Transform = new Transform3D(Basis.LookingAt((at - p).Normalized(), Vector3.Up), p); } }
    public void Surge(float k) => _mass.Position = V(0, 0, -3.4f * k);
}

/// <summary>The linking centre: a cliff of wet concrete, one door of white light, and everybody waiting.</summary>
internal sealed partial class QueueSet : FilmSet
{
    public override void Build()
    {
        Env = PKit.Env(L(0.36f, 0.48f, 0.68f), 0.26f, 1.1f); Haze(Env, 0.0065f, 90, L(0.78f, 0.86f, 0.98f), 0.4f, 0.03f); Mist(Env, L(0.16f, 0.21f, 0.28f), 0.85f, 0.0058f, 0.9f); Env.SsrEnabled = true; Env.SsrMaxSteps = 56; Env.SsrDepthTolerance = 1f;
        Look = new(V(0.86f, 0.98f, 1.13f), V(0.96f, 1f, 1.05f), V(1.03f, 1.0f, 0.95f), 0.86f, 1.32f, 1f, 0.058f, 0.50f, 0.50f, 0f, 0.35f, 0.0018f);
        Sky(("low", L(0.34f, 0.40f, 0.48f)), ("mid", L(0.13f, 0.19f, 0.29f)), ("top", L(0.030f, 0.045f, 0.085f)), ("sun_energy", 0f), ("glow", 0f), ("clouds", 0.9f), ("energy", 0.80f)); var c = Shade("concrete", ("base", L(0.15f, 0.15f, 0.155f)), ("wet", 0.7f), ("board", 0.42f), ("runs", 1f)); var m = Part("monolith"); for (int i = 0; i < m.GetSurfaceCount(); i++) if (m.SurfaceGetMaterial(i) == Mat("concrete")) m.SurfaceSetMaterial(i, c); Put(this, m, Transform3D.Identity); Put(this, "monolith", "door", Transform3D.Identity, null, false);
        Ground(Shade("wet_road", ("puddles", 0.60f), ("lanes", 0f), ("slabs", 2.4f), ("glossy", 0.05f)), 260, 200, V(0, 0, 60));
        Spot(this, V(0, 7.5f, -1.8f), V(0, 0.2f, 13f), L(0.88f, 0.95f, 1f), 15, 46, 46, true, 1.0f, 0, 0.8f); Omni(this, V(0, 4, 1.5f), L(0.85f, 0.93f, 1f), 3, 16, false, 0.4f); foreach (float x in new[] { -42f, -33f, -24f, -15f, 15f, 24f, 33f, 42f }) Spot(this, V(x + (x < 0 ? 2.4f : -2.4f), 0.3f, 7.2f), V(x + (x < 0 ? 0.6f : -0.6f), 22, -3.6f), L(0.62f, 0.76f, 1f), 5.5f, 36, 24, false, 1.1f);
        // the queue: out of the light, along the wall, round the corner of the square and away
        var path = new Curve3D(); foreach (var p in new[] { V(0, 0, 3.4f), V(0.2f, 0, 9f), V(2.5f, 0, 13f), V(9f, 0, 14.4f), V(24f, 0, 14.2f), V(38f, 0, 15.5f), V(43f, 0, 20f), V(38f, 0, 25f), V(18f, 0, 26.2f), V(-6f, 0, 26.5f), V(-26f, 0, 28f), V(-33f, 0, 33.5f), V(-27f, 0, 39f), V(-4f, 0, 40.5f), V(26f, 0, 41f), V(70f, 0, 43f) }) path.AddPoint(p, V(-1.6f, 0, 0), V(1.6f, 0, 0));
        path.SetPointIn(0, V(0, 0, 0)); path.SetPointOut(0, V(0, 0, 2)); path.SetPointIn(1, V(0, 0, -2)); path.SetPointOut(1, V(0.5f, 0, 1.6f)); string[] who = { "p_coat", "p_puff", "p_fem", "p_hood" }; string[] idle = { "wait_a", "wait_b", "wait_c", "wait_a" }; var l = new[] { new List<Transform3D>(), new(), new(), new() }; var u = new List<Transform3D>(); var um = new[] { new List<Transform3D>(), new(), new(), new() };
        float len = path.GetBakedLength(); for (float s = 0.4f; s < len; s += 0.62f + Rf(0, 0.22f)) for (int j = 0; j < 2; j++) { if (j == 1 && R.Randf() < 0.45f) continue; var p = path.SampleBaked(s) + V(Rf(-0.12f, 0.12f), 0, j * 0.62f + Rf(-0.1f, 0.1f)); var q = path.SampleBaked(Mathf.Max(0, s - 0.5f)); var d = (q - path.SampleBaked(s)); if (d.LengthSquared() < 1e-5f) d = V(0, 0, -1); float yaw = Mathf.RadToDeg(Mathf.Atan2(d.X, d.Z)) + Rf(-16, 16); int k = R.RandiRange(0, 3); var t = At(p, yaw, 0, 0, Rf(0.94f, 1.05f)); if (R.Randf() < 0.42f && s > 4) { um[k].Add(t); var b = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); u.Add(new Transform3D(b * Basis.FromEuler(V(Rf(-0.12f, 0.12f), 0, Rf(-0.12f, 0.12f))), p + b * V(-0.13f, 1.90f + Rf(-0.03f, 0.06f), 0.33f))); } else l[k].Add(t); }
        var P = new (string, Variant)[] { ("cloth", L(0.040f, 0.042f, 0.050f)), ("tint_vary", 0.7f), ("wet", 0.8f) }; for (int k = 0; k < 4; k++) { Crowd(who[k], l[k], i => (idle[i % 4], 0.16f), P); Crowd(who[k], um[k], _ => ("umb", 0.15f), P); } Many(this, Part("umbrella"), u);
        var lp = new List<Transform3D>(); foreach (var (x, z) in new[] { (-40f, 21f), (-20f, 21f), (20f, 20.5f), (40f, 21f), (-30f, 46f), (0f, 47f), (30f, 47f) }) lp.Add(At(V(x, 0, z), 90)); Many(this, Part("lamp_post"), lp); Many(this, Part("lamp_post", "lamp"), lp, null, null, false); foreach (var t in lp) Spot(this, t * V(1.75f, 8.5f, 0), t * V(1.9f, 0, 0), L(1f, 0.64f, 0.32f), 6, 16, 58, false, 1.4f);
        var rn = Shade("rain", ("box", V(26, 13, 26)), ("speed", 10f), ("energy", 0.22f), ("len", 0.42f)); Cards(this, 5200, V(0, 6, 20), rn, new Aabb(V(-120, -20, -120), V(240, 60, 240)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), R.Randf()));
        var sm = Shade("puffs", ("rise", V(2, 5, 0)), ("drift", V(14, 0, 3)), ("spread0", 2f), ("spread1", 10f), ("size0", 2.5f), ("size1", 9f), ("speed", 0.03f), ("curl", 1.5f), ("lit", L(0.45f, 0.52f, 0.62f)), ("dark", L(0.06f, 0.08f, 0.11f)), ("opacity", 0.10f), ("soft", 3f)); for (int i = 0; i < 4; i++) Cards(this, 22, V(-36 + i * 24, 0.5f, 9), sm, new Aabb(V(-30, -5, -30), V(80, 40, 60)), _ => new Color(R.Randf(), R.Randf(), 0, Rf(0.7f, 1.3f)));
        var bk = new List<Transform3D>[6]; for (int i = 0; i < 6; i++) bk[i] = new(); for (int i = 0; i < 44; i++) { float x = Rf(-230, 230); bk[i % 6].Add(At(V(x, -3, -70 - Rf(0, 170)), R.RandiRange(0, 3) * 90, 0, 0, Rf(0.7f, 1.25f))); } var city = Shade("tower", ("energy", 2.0f), ("lit", 0.24f)); for (int i = 0; i < 6; i++) Many(this, Part("towers", $"tw_{i}"), bk[i], null, city, false);
    }
}

/// <summary>The machine halls: an aisle to the vanishing point, a wall of fans, an open rack.</summary>
internal sealed partial class HallSet : FilmSet
{
    ShaderMaterial _strip = null!, _led = null!; readonly List<(SpotLight3D l, float z)> _lights = new(); Node3D _fans = null!, _walker = null!; readonly List<Node3D> _blades = new(); SpotLight3D _torch = null!; const float X = 1.42f; public static readonly Vector3 FanAt = new(0, 60, 0);
    public override void Build()
    {
        Env = PKit.Env(L(0.55f, 0.66f, 0.85f), 0.020f, 1.10f); Haze(Env, 0.026f, 44, L(0.80f, 0.88f, 1f), 0.35f); Mist(Env, L(0.055f, 0.075f, 0.105f), 0.5f, 0.012f, 1f); Env.SsrEnabled = true; Env.SsrMaxSteps = 64; Env.SsrDepthTolerance = 0.3f;
        Look = new(V(0.86f, 0.97f, 1.12f), V(0.97f, 1.0f, 1.04f), V(1.04f, 1.0f, 0.94f), 0.88f, 1.32f, 1f, 0.048f, 0.45f, 0.50f, 0f, 0f, 0.0016f);
        Ground(Shade("floor_tiles", ("gloss", 0.11f)), 12, 150, V(0, 0, -62)); Put(this, new PlaneMesh { Size = new Vector2(12, 150), FlipFaces = true }, At(V(0, 4.3f, -62)), Plain2(0.012f));
        var cl = new List<Transform3D>(); var op = new List<Transform3D>(); for (int i = 0; i < 210; i++) foreach (int s in new[] { -1, 1 }) { float z = 8 - i * 0.607f; var t = At(V(s * X, 0, z), -s * 90); (i > 4 && (i * 7 + s * 3) % 11 == 0 ? op : cl).Add(t); } _led = (ShaderMaterial)Mat("led"); Many(this, Part("rack", "closed"), cl); Many(this, Part("rack", "open"), op);
        var tr = new List<Transform3D>(); var pp = new List<Transform3D>(); for (int i = 0; i < 54; i++) { tr.Add(At(V(-0.62f, 2.82f, 7 - i * 2.4f))); tr.Add(At(V(0.66f, 2.98f, 7 - i * 2.4f))); if (i < 27) pp.Add(At(V(0.0f, 3.62f, 6 - i * 4.8f))); } Many(this, Part("tray"), tr); Many(this, Part("pipes"), pp);
        _strip = Shade("flat_glow", ("tint", L(0.80f, 0.90f, 1f)), ("energy", 9f)); var st = new List<Transform3D>(); for (int i = 0; i < 30; i++) { float z = 5.4f - i * 4.4f; st.Add(At(V(0.02f, 3.18f, z))); if (i < 13) _lights.Add((Spot(this, V(0.02f, 3.14f, z), V(0.02f, 0, z - 0.02f), L(0.76f, 0.87f, 1f), 8, 7.5f, 62, i < 5, 1.7f, 0, 0.8f), z)); } Many(this, new BoxMesh { Size = V(0.11f, 0.035f, 1.9f) }, st, null, _strip, false); Many(this, new BoxMesh { Size = V(0.19f, 0.05f, 2.0f) }, st.Select(t => t.Translated(V(0, 0.045f, 0))).ToList(), null, Mats.Get("dark"));
        _walker = new Node3D(); AddChild(_walker); { var (f, m) = Who("p_coat", ("cloth", L(0.030f, 0.032f, 0.038f)), ("tint_vary", 0f)); var mi = Many(_walker, f.Mesh, new[] { At(Vector3.Zero, 180) }, _ => People.Custom("walk_torch", 0.2f, 0.88f), m, true, 2); } _torch = Spot(_walker, V(0.24f, 1.12f, -0.42f), V(0.02f, 0.15f, -5f), L(1f, 0.86f, 0.66f), 12, 20, 17, true, 2.4f);
        // fans
        _fans = new Node3D { Position = FanAt }; AddChild(_fans); for (int y = -1; y <= 1; y++) for (int x = -2; x <= 2; x++) { var p = V(x * 1.9f, y * 1.86f, 0); Put(_fans, "fan", "main", At(p)); Put(_fans, "fan", "grill", At(p)); var b = Put(_fans, "fan", "blades", At(p)); _blades.Add(b); } Put(_fans, new PlaneMesh { Size = new Vector2(30, 12) }, At(V(0, 0, -7.5f), 0, 90), Plain2(0.03f)); for (int i = 0; i < 4; i++) Spot(_fans, V(-3.6f + i * 2.4f, 1.6f - i * 0.55f, -5.4f), V(-1.6f + i * 1.3f, -0.4f, 5f), i % 2 == 0 ? L(0.74f, 0.87f, 1f) : L(1f, 0.72f, 0.42f), 7, 17, 26, i < 3, 1.5f, 0, 0.6f); Spot(_fans, V(2.6f, 2.8f, 3.4f), V(0, 0, 0), L(0.6f, 0.75f, 1f), 1.6f, 9, 40, false, 0.1f); for (int i = 0; i < 3; i++) Put(_fans, "cables", $"droop_{i}", At(V(-0.3f + i * 0.5f, 1.9f + 0.1f * i, 1.15f + i * 0.3f), 8 - i * 9), null);
    }
    static StandardMaterial3D Plain2(float v) => new() { AlbedoColor = new Color(v, v, v * 1.05f).LinearToSrgb(), Roughness = 0.8f };
    public override void Tick(double t) { for (int i = 0; i < _blades.Count; i++) _blades[i].Rotation = V(0, 0, -(float)(t * (5.2 + (i * 7 % 5) * 0.35)) - i); }
    /// <summary>Bank by bank the lights come on, from the far end towards us. wave is the z the light has reached.</summary>
    public void Lit(float wave, bool fans = false, float walker = 99, float dim = 1) { _strip.SetShaderParameter("power", dim); _strip.SetShaderParameter("die_z", wave); _led.SetShaderParameter("die_z", wave + 9f); _led.SetShaderParameter("power", 1f); foreach (var (l, z) in _lights) { float e = SS(3, 0, z - wave) * dim; l.LightEnergy = 8 * e; l.Visible = e > 0.01f; } _fans.Visible = fans; _walker.Visible = walker < 90; _walker.Position = V(0.05f, 0, walker); }
}

/// <summary>A shaft between towers of racks, hung with cable like a forest.</summary>
internal sealed partial class CanyonSet : FilmSet
{
    public override void Build()
    {
        Env = PKit.Env(L(0.5f, 0.62f, 0.85f), 0.022f, 1.15f); Haze(Env, 0.011f, 60, L(0.80f, 0.88f, 1f), 0.45f); Mist(Env, L(0.05f, 0.07f, 0.10f), 0.6f, 0.012f, 1f);
        Look = new(V(0.86f, 0.97f, 1.12f), V(0.98f, 1.0f, 1.03f), V(1.05f, 1.0f, 0.93f), 0.90f, 1.32f, 1f, 0.050f, 0.5f, 0.52f, 0f, 0f, 0.0018f);
        var b = new List<Transform3D>(); var ledges = new List<Transform3D>(); for (int y = -5; y < 6; y++) for (int z = 0; z < 7; z++) foreach (int s in new[] { -1, 1 }) { b.Add(At(V(s * (3.4f + (y & 1) * 0.12f), y * 3.1f, 6 - z * 12.2f))); ledges.Add(At(V(s * 2.72f, y * 3.1f - 0.12f, 6 - z * 12.2f))); } Many(this, Part("bank"), b); Many(this, new BoxMesh { Size = V(1.9f, 0.10f, 12.1f) }, ledges, null, Mats.Get("deck_rib")); var rl = new List<Transform3D>(); foreach (var l in ledges) for (int i = -2; i < 3; i++) rl.Add(At(l.Origin + V(l.Origin.X > 0 ? -0.90f : 0.90f, 0.10f, i * 2.3f), 90)); Many(this, Part("barrier"), rl);
        for (int k = 0; k < 4; k++) { var l = new List<Transform3D>(); for (int i = 0; i < 26; i++) l.Add(new Transform3D(Basis.FromEuler(V(Rf(-0.12f, 0.12f), Rf(-0.35f, 0.35f), Rf(-0.10f, 0.10f))).Scaled(V(1.12f, Rf(0.8f, 1.8f), 1.1f)), V(Rf(-0.4f, 0.4f), Rf(-13, 17), 5 - Rf(0, 50)))); Many(this, Part("cables", $"droop_{k}"), l); } for (int k = 0; k < 2; k++) { var l = new List<Transform3D>(); for (int i = 0; i < 15; i++) l.Add(At(V(Rf(-2.0f, 2.0f), Rf(4, 19), 2 - Rf(0, 44)), Rf(0, 360), 0, 0, Rf(0.8f, 1.6f))); Many(this, Part("cables", $"hang_{k}"), l); }
        for (int i = 0; i < 6; i++) Spot(this, V(Rf(-1.2f, 1.2f), 19, 2 - i * 8.5f), V(Rf(-0.6f, 0.6f), -14, 1 - i * 8.5f), i % 3 == 1 ? L(1f, 0.74f, 0.46f) : L(0.74f, 0.86f, 1f), 46, 44, 13, i < 3, 3.0f, 0, 0.7f); Spot(this, V(0, -15, -20), V(0, 8, -12), L(1f, 0.52f, 0.22f), 9, 34, 40, false, 1.0f);
        Put(this, new BoxMesh { Size = V(5.2f, 0.12f, 1.3f) }, At(V(0, -0.1f, -15)), Mats.Get("deck_rib")); foreach (float z in new[] { -14.4f, -15.6f }) foreach (int s in new[] { -1, 1 }) Put(this, "barrier", "main", At(V(s * 1.1f, 0, z))); var (f, m) = Who("p_coat", ("cloth", L(0.03f, 0.03f, 0.035f)), ("tint_vary", 0f)); Many(this, f.Mesh, new[] { At(V(0.25f, -0.03f, -15), 172) }, _ => People.Custom("wait_c", 0, 0.12f), m, true, 2);
        var d = Shade("motes", ("box", V(6, 16, 26)), ("flow", V(0.05f, -0.06f, 0.03f)), ("wander", 0.2f), ("size", 0.007f), ("tint", L(0.75f, 0.86f, 1f)), ("energy", 2.2f), ("flicker", 0.4f)); Cards(this, 500, V(0, 0, -9), d, new Aabb(V(-10, -20, -30), V(20, 40, 60)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), Rf(0.4f, 1.5f)));
    }
}

/// <summary>Halls without an end.</summary>
internal sealed partial class EndlessSet : FilmSet
{
    ShaderMaterial _strip = null!, _led = null!; readonly List<(SpotLight3D l, float z)> _s = new(); Material _bank = null!;
    public override void Build()
    {
        Env = PKit.Env(L(0.45f, 0.58f, 0.82f), 0.05f, 1.12f); Haze(Env, 0.0028f, 220, L(0.78f, 0.87f, 1f), 0.3f); Mist(Env, L(0.050f, 0.072f, 0.105f), 0.7f, 0.0042f, 1f); Env.SsrEnabled = true; Env.SsrDepthTolerance = 1;
        Look = new(V(0.84f, 0.97f, 1.14f), V(0.97f, 1.0f, 1.04f), V(1.04f, 1.0f, 0.95f), 0.88f, 1.34f, 1f, 0.050f, 0.5f, 0.50f, 0f, 0f, 0.0016f);
        Ground(Shade("floor_tiles", ("gloss", 0.13f), ("tile", 0.6f)), 700, 900, V(0, 0, -380)); var b = new List<Transform3D>(); for (int x = -34; x < 35; x++) for (int z = 0; z < 52; z++) { if (Mathf.Abs(x) > 6 + z * 1.0f) continue; b.Add(At(V(x * 3.1f + 1.55f, 0, 14 - z * 12.6f))); }
        _led = Shade("led", ("energy", 7f)); var m = (ArrayMesh)Part("bank").Duplicate(); for (int i = 0; i < m.GetSurfaceCount(); i++) if (m.SurfaceGetMaterial(i) == Mat("led")) m.SurfaceSetMaterial(i, _led); Many(this, m, b);
        _strip = Shade("flat_glow", ("tint", L(0.80f, 0.90f, 1f)), ("energy", 3.2f), ("die_soft", 10f)); var s = new List<Transform3D>(); var c = new List<Transform3D>(); for (int x = -34; x < 36; x++) for (int z = 0; z < 104; z++) { if (Mathf.Abs(x) > 6 + z * 0.55f || (x == 0 && z < 6)) continue; s.Add(At(V(x * 3.1f, 6.2f, 17 - z * 6.3f))); if (z % 4 == 0 && x % 3 == 0) c.Add(At(V(x * 3.1f + 1.55f, 0, 14 - z * 6.3f))); } Many(this, new BoxMesh { Size = V(0.14f, 0.05f, 4.0f) }, s, null, _strip, false);
        Many(this, new CylinderMesh { TopRadius = 0.32f, BottomRadius = 0.38f, Height = 26, RadialSegments = 20 }, c.Select(t => t.Translated(V(0, 13, 0))).ToList(), null, Shade("concrete", ("base", L(0.09f, 0.09f, 0.095f))));
        Put(this, new PlaneMesh { Size = new Vector2(900, 1400), FlipFaces = true }, At(V(0, 26, -560)), Shade("concrete", ("base", L(0.05f, 0.05f, 0.055f)), ("board", 3f)), false); for (int z = 0; z < 9; z++) for (int x = -1; x <= 1; x++) { var p = V(x * 9.3f, 6.0f, 9 - z * 13f); _s.Add((Spot(this, p, p + V(0, -6, 0.01f), L(0.76f, 0.87f, 1f), 9, 13, 66, false, 1.0f, 0, 0.7f), p.Z)); }
        for (int i = 0; i < 5; i++) Spot(this, V(-26 + i * 13, 34, -60 - i * 26), V(-22 + i * 12, 0, -50 - i * 26), L(0.7f, 0.84f, 1f), 26, 60, 9, false, 2.0f);
    }
    /// <summary>Everything further away than z has gone out.</summary>
    public void Die(float z) { foreach (var m in new[] { _strip, _led }) { m.SetShaderParameter("die_z", z); m.SetShaderParameter("die_soft", -14f); } foreach (var (l, lz) in _s) { float e = SS(-5, 3, lz - z); l.LightEnergy = 9 * e; l.Visible = e > 0.01f; } }
}

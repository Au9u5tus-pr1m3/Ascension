using static Ascension.Core.Land.Relief;

namespace Ascension.Core.Land;

/// <summary>One thing that stands on the ground: which model, which take of it, where, how it is turned and how big. Turn is about Y; TiltX and TiltZ lean it with the slope.</summary>
public readonly record struct Stand(string What, int Take, float X, float Y, float Z, float Yaw, float TiltX, float TiltZ, float Size, float Wide = 1);

/// <summary>Decides what stands where on a site: rocks, and everything alive that is taller than the hair of the ground. The same seed gives the same places.</summary>
public sealed class LandDress
{
    readonly Relief _r; readonly Rng _g; readonly LandNoise _n; readonly byte[] _way = new byte[CN * CN]; public readonly List<Stand> All = new();
    /// <summary>Way the wind mostly comes from and goes to, flat, length one.</summary>
    public float WindX, WindZ = -1;
    public LandDress(Relief r, ulong seed) { _r = r; _g = new Rng(Rng.Mix(seed, "dress")); _n = new LandNoise(seed * 7 + 3); foreach (var t in r.Paths) Keep(t, t.Name == "causeway" ? 2.2f : 2.0f); if (r.Stream != null) Keep(r.Stream, 1.6f); }
    void Keep(Trail t, float wide) { int w = (int)MathF.Ceiling(wide); for (int s = 0; s < t.Count; s++) for (int b = -w; b <= w; b++) for (int a = -w; a <= w; a++) { if (a * a + b * b > wide * wide) continue; int i = (int)(t.X[s] + Wing) + a, j = (int)(t.Z[s] + Wing) + b; if (i >= 0 && j >= 0 && i < CN && j < CN) _way[j * CN + i] = 1; } }
    /// <summary>Nothing big may stand within this many metres of a path or of the lander.</summary>
    public bool Free(float x, float z, float round)
    {
        if (x * x + z * z < (11 + round) * (11 + round)) return false; int w = (int)MathF.Ceiling(round), i0 = (int)(x + Wing), j0 = (int)(z + Wing); for (int b = -w; b <= w; b++) for (int a = -w; a <= w; a++) { int i = i0 + a, j = j0 + b; if (i < 0 || j < 0 || i >= CN || j >= CN) return false; if (_way[j * CN + i] != 0 && a * a + b * b <= round * round + 0.5f) return false; } return true;
    }
    float R(double a, double b) => (float)_g.Range(a, b);
    float Slope(float x, float z, out float gx, out float gz) { (gx, gz) = _r.Grade(x, z, 1.2f); return MathF.Sqrt(gx * gx + gz * gz); }
    /// <summary>Set a thing down. lean 0 stands upright, 1 lies with the slope. sink is the share of its size below ground.</summary>
    void Put(string what, int take, float x, float z, float yaw, float size, float lean = 0, float sink = 0, float wide = 1) { var (gx, gz) = _r.Grade(x, z, Math.Max(0.6f, size * 0.5f)); All.Add(new(what, take, x, _r.Near(x, z) - sink * size, z, yaw, lean * MathF.Atan(gz), -lean * MathF.Atan(gx), size, wide)); }
    float WindYaw => MathF.Atan2(-WindX, -WindZ);

    /// <summary>The living coast.</summary>
    public void Coast()
    {
        float sea = _r.Sea; bool Out(float x, float z) => Math.Abs(x) > Wing - 14 || Math.Abs(z) > Wing - 14;
        // sails along the ridge, broadside to the wind, the tallest where the ridge is highest
        if (_r.Paths.Find(p => p.Name == "ridge") is { } rg)
        {
            for (int i = 0; i < 74; i++) { float s = R(44, rg.Length + 14), t = Math.Min(s, rg.Length); var (px, _, pz) = rg.At(t); var (qx, _, qz) = rg.At(Math.Max(0, t - 3)); float dx = px - qx, dz = pz - qz, l = Math.Max(0.01f, MathF.Sqrt(dx * dx + dz * dz)); dx /= l; dz /= l; float off = R(3.2, 17) * (_g.Chance(0.5) ? 1 : -1), x = px + dz * off + dx * (s - t), z = pz - dx * off + dz * (s - t); if (Out(x, z) || !Free(x, z, 1.4f) || Slope(x, z, out _, out _) > 0.95f || _r.Near(x, z) < sea + 5) continue; float big = Mix(4.5f, 14.5f, MathF.Pow((float)_g.Unit(), 1.5f)) * (0.75f + 0.4f * Ease(60, 130, s)); if (Crowd("sail", x, z, big * 0.42f)) continue; Put("sail", _g.Int(0, 3), x, z, WindYaw + R(-0.28, 0.28), big, 0.15f, 0.012f); }
        }
        // a few that found their way elsewhere
        for (int i = 0; i < 900 && Count("sail") < 78; i++) { float x = R(-440, 440), z = R(-440, 330); float h = _r.Near(x, z), s = Slope(x, z, out _, out _); if (h < sea + 12 || s > 0.7f || !Free(x, z, 2) || _n.At(x / 60, z / 60) < 0.28f) continue; float big = R(3.5, 9); if (Crowd("sail", x, z, big)) continue; Put("sail", _g.Int(0, 3), x, z, WindYaw + R(-0.3, 0.3), big, 0.15f, 0.012f); }
        // a garden by the ramp: the first living things he sees close to
        if (_r.Paths.Count > 0) { float m = _r.Paths[0].X[_r.Paths[0].Count - 1] < 0 ? 1 : -1; void G(string w, int t, float rr, float f, float size, float turn = 0, float lean = 0.3f) => Put(w, t, -rr * m, f, w.StartsWith("sail") ? WindYaw + turn : turn, size, lean, 0.02f); G("sail", 1, -12.2f, 21, 4.4f, 0.2f); G("sail_small", 0, -8.6f, 17.5f, 1.7f, -0.3f); G("sail_small", 1, -15.5f, 25, 2.4f, 0.1f); G("sail_small", 0, 12.8f, 18, 1.5f, 0.2f); G("shelf", 0, 11.4f, 16.2f, 0.95f, 1); G("shelf", 1, 13.6f, 15.4f, 0.6f, 2); G("shelf", 2, -6.9f, 20.6f, 0.75f, 4); for (int i = 0; i < 9; i++) G("frond", i % 3, -11.0f + R(-2.6, 2.6), 16.5f + R(-2, 3), R(1.0, 2.0), R(0, 6.28)); for (int i = 0; i < 7; i++) G("frond", i % 3, 16.5f + R(-2.4, 2.4), 20f + R(-2.4, 2.4), R(1.2, 2.5), R(0, 6.28)); G("shells", 0, 9.8f, 17.8f, 1.2f, 0.4f, 1); G("shells", 1, -8.2f, 14.6f, 1.0f, 2.4f, 1); }
        // small sails wherever there is stone to hold and wind to eat
        Scatter(1500, 240, (x, z) => { float h = _r.Near(x, z) - sea, s = Slope(x, z, out _, out _), k = _r.Covered(3, x, z); return h > 1.6f && s < 1.1f && (k > 0.25f || h < 9) ? 0.35f + 0.65f * Ease(0.0f, 0.4f, _n.At(x / 17, z / 17)) : 0; }, (x, z) => { if (Free(x, z, 0.4f) && !Crowd("sail_small", x, z, 0.9f)) Put("sail_small", _g.Int(0, 2), x, z, WindYaw + R(-0.4, 0.4), R(0.7, 2.6), 0.4f, 0.02f); }, 330);
        // fronds stand in company where the ground is wet and living
        for (int c = 0; c < 420; c++) { float x = R(-420, 420), z = R(-430, 130); if (Place(x, z) < 0.26f) continue; int k = _g.Int(3, 13); float big = R(0.9, 2.7); for (int i = 0; i < k; i++) { float a = R(0, 6.28), d = MathF.Sqrt((float)_g.Unit()) * (1.2f + k * 0.32f), u = x + MathF.Cos(a) * d, v = z + MathF.Sin(a) * d; if (!Free(u, v, 0.3f) || Place(u, v) < 0.2f) continue; Put("frond", _g.Int(0, 3), u, v, R(0, 6.28), big * R(0.6, 1.2), 0.25f, 0.02f); } }
        float Place(float x, float z) { float h = _r.Near(x, z) - sea; if (h < 2.2f || Slope(x, z, out _, out _) > 0.75f || _r.Pool(x, z) != null) return 0; return Clamp01(_r.Covered(0, x, z) * 0.7f + _r.Covered(1, x, z) * 0.7f + 0.5f * _n.At(x / 34, z / 34) - 0.15f); }
        // shelves and shells keep to the rocks near water
        Scatter(1600, 190, (x, z) => { float h = _r.Near(x, z) - sea; return h > 1.2f && h < 26 && Slope(x, z, out _, out _) < 0.9f ? Clamp01(_r.Covered(1, x, z) * 0.6f + _r.Covered(3, x, z) * 0.6f + 0.4f * _n.At(x / 21 + 5, z / 21)) : 0; }, (x, z) => { if (Free(x, z, 0.4f) && !Crowd("shelf", x, z, 0.8f)) Put("shelf", _g.Int(0, 3), x, z, R(0, 6.28), R(0.4, 1.35), 0.4f, 0.03f); }, 260);
        Scatter(2600, 170, (x, z) => { float h = _r.Near(x, z) - sea; return h > 0.3f && h < 15 && _r.Pool(x, z) == null && Slope(x, z, out _, out _) < 0.8f ? Clamp01(0.25f + _r.Covered(1, x, z) * 0.75f - _r.Covered(2, x, z) * 0.3f) : 0; }, (x, z) => { if (!Crowd("shells", x, z, 0.8f)) Put("shells", _g.Int(0, 2), x, z, R(0, 6.28), R(0.7, 1.7), 1f, 0.02f); }, 230);
        Rocks(sea); Walls(sea);
    }

    /// <summary>The ice moon: plates pushed up on end, blocks fallen from the ridges, a field of teeth that all lean to the star, and a ring of singing crystals.</summary>
    public void Ice()
    {
        Mark? M(string w) => _r.Marks.Find(m => m.What == w); float sun = MathF.Atan2(_r.SunX, _r.SunZ);
        // teeth: blades of old snow that the star has cut, all of them edge-on to it
        if (M("teeth") is { } te) for (int i = 0; i < 1500 && Count("tooth") < 230; i++) { float a = R(0, 6.28), d = 34 * MathF.Sqrt((float)_g.Unit()), x = te.X + MathF.Cos(a) * d, z = te.Z + MathF.Sin(a) * d, big = Mix(0.7f, 4.6f, MathF.Pow((float)_g.Unit(), 1.8f)) * Ease(36, 12, d) + 0.5f; if (!Free(x, z, 0.5f + 0.12f * big) || Crowd("tooth", x, z, 0.75f + 0.34f * big) || Slope(x, z, out _, out _) > 0.8f) continue; All.Add(new("tooth", _g.Int(0, 4), x, _r.Near(x, z) - 0.06f * big, z, sun + R(-0.16, 0.16), 0.10f * _r.SunZ + R(-0.05, 0.05), -0.10f * _r.SunX + R(-0.05, 0.05), big)); }
        // the choir stands in a broken ring, the tallest at the back
        if (M("choir") is { } ch) { for (int i = 0; i < 15; i++) { float a = i * 0.419f + R(-0.1, 0.1), back = 0.5f - 0.5f * MathF.Cos(a), d = R(5.4, 7.6) + 1.6f * back, x = ch.X + MathF.Sin(a) * d, z = ch.Z + MathF.Cos(a) * d, big = Mix(1.7f, 7.4f, back) * R(0.8, 1.15); if (!Free(x, z, 0.6f + 0.16f * big)) continue; float lean = R(0.05, 0.20); All.Add(new("choir", _g.Int(0, 3), x, _r.Near(x, z) - 0.07f * big, z, R(0, 6.28), lean * MathF.Cos(a), -lean * MathF.Sin(a), big)); } for (int i = 0; i < 26; i++) { float a = R(0, 6.28), d = R(4.4, 12), x = ch.X + MathF.Sin(a) * d, z = ch.Z + MathF.Cos(a) * d; if (Free(x, z, 0.4f) && !Crowd("choir", x, z, 1.3f)) All.Add(new("choir", _g.Int(0, 3), x, _r.Near(x, z) - 0.05f, z, R(0, 6.28), R(-0.2, 0.2), R(-0.2, 0.2), R(0.5, 1.6))); } }
        // plates standing on edge where the ground was squeezed: along the rift, by the raised plate, and here and there
        void Plate(float x, float z, float size, float up, float yaw) { if (!Free(x, z, size * 0.72f) || Crowd("plate", x, z, size * 0.8f)) return; All.Add(new("plate", _g.Int(0, 3), x, _r.Near(x, z) + size * (0.36f * MathF.Sin(up) - 0.10f), z, yaw, up * MathF.Cos(yaw), -up * MathF.Sin(yaw), size)); }
        for (int i = 0; i < 1400 && Count("plate") < 40; i++) { float x = R(-300, 300), z = R(-240, 300), n = _n.At(x / 90 + 7, z / 90), s = Slope(x, z, out float gx, out float gz); bool edge = Fallen_(x, z) > 0.35f; if (!edge && n < 0.32f || s > 0.6f || x * x + z * z < 22 * 22 || Dist("window", x, z) < 27 || Dist("vent", x, z) < 24) continue; Plate(x, z, R(1.8, edge ? 5.6 : 4.2), R(0.25, 1.15), R(0, 6.28)); }
        // a few by the ramp, so the first thing he sees close to is what this place is made of
        { float m = _r.Paths.Count > 0 && _r.Paths[0].X[_r.Paths[0].Count - 1] < 0 ? 1 : -1; void G(string w, int t, float rr, float f, float size, float up, float yaw, float sink = 0.1f) { float x = -rr * m; All.Add(new(w, t, x, _r.Near(x, f) + (w == "plate" ? size * (0.36f * MathF.Sin(up) - 0.10f) : -sink * size), f, yaw, up * MathF.Cos(yaw), -up * MathF.Sin(yaw), size)); } G("plate", 0, -12.5f, 19, 2.7f, 0.85f, 0.7f); G("plate", 2, -14.6f, 21.6f, 1.9f, 1.1f, 1.1f); G("berg", 1, 12.6f, 17.4f, 0.95f, 0.1f, 2f, 0.3f); G("chunk", 0, 10.8f, 15.6f, 0.36f, 0.2f, 1f, 0.3f); G("chunk", 2, 14.4f, 19.8f, 0.6f, -0.1f, 4f, 0.3f); G("chunk", 1, -9.8f, 16.4f, 0.42f, 0.1f, 3f, 0.3f); G("tooth", 1, -16.4f, 18.4f, 1.5f, 0, sun, 0.05f); G("tooth", 2, -17.8f, 20.2f, 2.2f, 0, sun + 0.1f, 0.05f); }
        // what the vent has thrown out lies in a ring about it, and under every ridge lies what has come off it
        Scatter(12000, 210, (x, z) => Clamp01(Fallen_(x, z) + 0.10f * Ease(0.15f, 0.5f, _n.At(x / 44, z / 44)) + 0.5f * Ease(34, 16, Dist("vent", x, z)) * Ease(9, 12, Dist("vent", x, z))), (x, z) => { float big = Mix(0.8f, 3.8f, MathF.Pow((float)_g.Unit(), 2.4f)); if (Dist("window", x, z) > 26 && Dist("choir", x, z) > 14 && Free(x, z, big * 1.05f) && x * x + z * z > 26 * 26 && !Crowd("berg", x, z, big * 1.15f)) Put("berg", _g.Int(0, 5), x, z, R(0, 6.28), big, 0.5f, R(0.12, 0.40)); }, 440);
        Scatter(30000, 2700, (x, z) => Dist("window", x, z) < 23 ? 0 : Clamp01(Fallen_(x, z) * 0.9f + _r.Covered(3, x, z) * 0.30f + 0.03f + 0.26f * Ease(0.2f, 0.55f, _n.At(x / 23 + 9, z / 23)) + 0.6f * Ease(38, 14, Dist("vent", x, z)) * Ease(8, 10, Dist("vent", x, z))), (x, z) => { float big = Mix(0.16f, 0.9f, MathF.Pow((float)_g.Unit(), 2.0f)); if (Free(x, z, big > 0.4f ? big * 0.9f : 0) && (big < 0.45f || x * x + z * z > 22 * 22)) Put("chunk", _g.Int(0, 4), x, z, R(0, 6.28), big, 0.8f, R(0.10, 0.38)); }, 470);
        // flowers of frost wherever the breath settles
        Scatter(9000, 900, (x, z) => { float d = Dist("vent", x, z); return Dist("window", x, z) < 22 || _r.Pool(x, z) != null || Slope(x, z, out _, out _) > 0.5f ? 0 : Clamp01(0.75f * Ease(84, 24, d) * Ease(9, 13, d) + 0.35f * Ease(27, 23, Dist("window", x, z)) + 0.5f * Ease(0.5f, 0.9f, _r.Covered(2, x, z)) * Ease(0.2f, 0.5f, _n.At(x / 15 + 3, z / 15))); }, (x, z) => { if (!Crowd("flower", x, z, 0.55f)) Put("flower", _g.Int(0, 3), x, z, R(0, 6.28), R(0.35, 1.25), 0.8f, 0.01f); }, 330);
    }
    float Dist(string mark, float x, float z) { if (_r.Marks.Find(m => m.What == mark) is not { } m) return 1e4f; return MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)); }
    /// <summary>How likely it is that something has come down from above to lie here.</summary>
    float Fallen_(float x, float z) { float s = Slope(x, z, out float gx, out float gz); if (s > 1.25f) return 0; float l = Math.Max(s, 0.02f), best = 0; for (int k = 1; k <= 3; k++) { float d = k * 3.2f; if (Slope(x + gx / l * d, z + gz / l * d, out _, out _) > 0.80f) best = Math.Max(best, 1.05f - k * 0.22f); } return best; }

    void Rocks(float sea)
    {
        // fallen rock lies below steep ground, big pieces first
        float Fallen(float x, float z) { float s = Slope(x, z, out float gx, out float gz); if (s > 1.25f) return 0; float l = Math.Max(s, 0.02f), best = 0; for (int k = 1; k <= 3; k++) { float d = k * 7f; if (Slope(x + gx / l * d, z + gz / l * d, out _, out _) > 0.95f) best = Math.Max(best, 1.05f - k * 0.22f); } return best; }
        Scatter(9000, 260, (x, z) => { float h = _r.Near(x, z) - sea; if (h < -3.5f) return 0; return Clamp01(Fallen(x, z) + 0.10f * Ease(0.15f, 0.5f, _n.At(x / 44, z / 44)) + 0.25f * (1 - Ease(1.5f, 4, Math.Abs(h - 0.4f)))); }, (x, z) => { float big = Mix(0.9f, 4.4f, MathF.Pow((float)_g.Unit(), 2.6f)); if (Free(x, z, big * 1.05f) && x * x + z * z > 30 * 30 && !Crowd("big", x, z, big * 1.2f)) Put("big", _g.Int(0, 6), x, z, R(0, 6.28), big, 0.5f, R(0.18, 0.42), 1); }, 470);
        Scatter(26000, 3300, (x, z) => { float h = _r.Near(x, z) - sea; if (h < -2.2f || _r.Pool(x, z) != null) return 0; return Clamp01(Fallen(x, z) * 0.9f + _r.Covered(3, x, z) * 0.22f + 0.05f + 0.30f * Ease(0.2f, 0.55f, _n.At(x / 23 + 9, z / 23)) * (0.4f + _r.Covered(2, x, z)) + 0.30f * (1 - Ease(1.0f, 2.6f, Math.Abs(h - 0.2f)))); }, (x, z) => { float big = Mix(0.18f, 0.95f, MathF.Pow((float)_g.Unit(), 2.0f)); if (Free(x, z, big > 0.4f ? big * 0.9f : 0) && (big < 0.45f || x * x + z * z > 24 * 24)) Put("mid", _g.Int(0, 4), x, z, R(0, 6.28), big, 0.8f, R(0.15, 0.40), 1); }, 480);
        // columns of old lava along the causeway, round the arch and at the headland's foot
        if (_r.Paths.Find(p => p.Name == "causeway") is { } cw) for (int i = 0; i < 26; i++) { float s = R(14, cw.Length); var (px, _, pz) = cw.At(s); float a = R(0, 6.28), d = R(6.8, 14), x = px + MathF.Cos(a) * d, z = pz + MathF.Sin(a) * d; if (!Free(x, z, 4.6f) || Crowd("columns", x, z, 5.5f)) continue; All.Add(new("columns", _g.Int(0, 2), x, sea - R(0.4, 1.6), z, R(0, 6.28), R(-0.03, 0.03), R(-0.03, 0.03), R(0.75, 1.05))); }
        for (int i = 0; i < 700 && Count("columns") < 30; i++) { float x = R(-330, 330), z = R(60, 330), h = _r.Near(x, z) - sea; if (h < -2.5f || h > 2.0f || Fallen(x, z) < 0.5f || Crowd("columns", x, z, 8)) continue; All.Add(new("columns", _g.Int(0, 3), x, _r.Near(x, z) - 0.6f, z, R(0, 6.28), 0, 0, R(0.8, 1.25))); }
    }
    /// <summary>Lengths of real cliff set into the steepest ground, so walls have ledges and overhangs.</summary>
    void Walls(float sea)
    {
        for (int i = 0; i < 9000 && Count("wall") < 64; i++) { float x = R(-430, 430), z = R(-430, 430), s = Slope(x, z, out float gx, out float gz), h = _r.Near(x, z) - sea; if (s < 1.25f || h < -2 || h > 52) continue; float l = MathF.Sqrt(gx * gx + gz * gz), dx = -gx / l, dz = -gz / l; if (!Free(x + dx * 5, z + dz * 5, 6) || !Free(x, z, 7) || Crowd("wall", x, z, 11)) continue; float size = R(0.55, 0.95); All.Add(new("wall", _g.Int(0, 3), x + dx * 0.5f, _r.Near(x, z) - 8.5f * size, z + dz * 0.5f, MathF.Atan2(dx, dz) + R(-0.12, 0.12), 0, 0, size)); }
    }

    int Count(string what) { int n = 0; foreach (var s in All) if (s.What == what) n++; return n; }
    readonly Dictionary<(string, int, int), List<(float x, float z)>> _near = new(); int _seen;
    bool Crowd(string what, float x, float z, float apart) { const float C = 16; for (; _seen < All.Count; _seen++) { var s = All[_seen]; var k = (s.What, (int)MathF.Floor(s.X / C), (int)MathF.Floor(s.Z / C)); if (!_near.TryGetValue(k, out var l)) _near[k] = l = new(); l.Add((s.X, s.Z)); } int r = (int)MathF.Ceiling(apart / C), i = (int)MathF.Floor(x / C), j = (int)MathF.Floor(z / C); for (int b = -r; b <= r; b++) for (int a = -r; a <= r; a++) if (_near.TryGetValue((what, i + a, j + b), out var l)) foreach (var (u, v) in l) if ((u - x) * (u - x) + (v - z) * (v - z) < apart * apart) return true; return false; }
    void Scatter(int tries, int most, Func<float, float, float> chance, Action<float, float> put, float wide) { int n0 = All.Count; for (int i = 0; i < tries && All.Count - n0 < most; i++) { float u = MathF.Pow((float)_g.Unit(), 0.75f) * wide, a = R(0, 6.2832), x = MathF.Cos(a) * u, z = MathF.Sin(a) * u; if (Math.Abs(x) > Wing - 8 || Math.Abs(z) > Wing - 8) continue; if (_g.Unit() < chance(x, z)) put(x, z); } }
}

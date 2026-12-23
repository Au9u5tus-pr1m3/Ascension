using Ascension.Core.Survey;
using static Ascension.Core.Land.Relief;

namespace Ascension.Core.Land;

/// <summary>What makes one stretch of the ember world unlike another.</summary>
public sealed class EmberShape { /* metres across one tongue of glass, and how far it stands above the next */ public float Lobe = 27, Thick = 1; /* how wide the river of rock runs */ public float River = 1; public float Ash = 0.5f, Clinker = 1, Chimneys = 1, Shards = 1, Hills = 1; }

/// <summary>
/// The ember world where night begins: black glass that froze as it ran, a river of rock still running through it, ash, and the star for ever half set behind it all. From the ramp: a mountain on fire left of the star, before it the river and the one place where it can be crossed,
/// chimneys that smoke on the left beyond it, tall blades of glass on the right, a roofed tunnel the rock has left behind, and the edge of the day.
/// The same terms as on the coast: f metres out from the ramp, r metres to the right.
/// </summary>
public static class EmberWorld
{
    public const float Lake = -15;
    public static Relief Make(ulong seed, EmberShape c)
    {
        var R = new Relief { Sea = Lake, Tide = 0.1f, Fire = true }; var n = new LandNoise(seed * 5 + 23); var n2 = new LandNoise(seed * 41 + 9); var rnd = new Rng(Rng.Mix(seed, "ember")); float side = rnd.Chance(0.5) ? 1 : -1; if (seed == 7) side = 1; float J(double a) => (float)rnd.Range(-a, a); (float X, float Z) P(float r, float f) => (-r * side, f);
        // the star has been setting here for as long as there has been a here
        float az = 0.30f + J(0.10); R.SunX = -MathF.Sin(az) * side; R.SunZ = MathF.Cos(az); R.SunUp = 0.045f;
        (float X, float Z)[] river = { (-540, 352), (-420, 300), (-300, 236), (-206, 178), (-128, 118 + J(4)), (-62, 84), (-14, 73), (30, 79), (82, 68), (134, 82), (206, 60), (300, 92), (430, 40), (545, 58) }; (float r, float f)[] cone = { (-70, 142), (-58, 153), (-84, 151), (-73, 162), (-52, 138), (-92, 137) }; float[] tall = { 7.6f, 4.8f, 5.6f, 3.6f, 2.9f, 3.9f }; var glass = (r: 104f + J(4), f: 20f + J(4)); var tube = (r: -116f, f: 16f); var garden = (r: 34f, f: -128f); var edge = (r: -26f, f: 246f); var fire = (r: -430f + J(40), f: 1300f + J(50), h: 560f, w: 520f);

        float Base(float x, float z, float fine)
        {
            float r = -x * side, f = z, d0 = MathF.Sqrt(r * r + f * f), open = Ease(12, 60, d0), far = Ease(620, 2600, d0), h = (3.4f * n.Fbm(r / 190, f / 190, 3) + 1.1f * n.Fbm(r / 52 + 7, f / 52, 3)) * open;
            // tongues of glass, one over another, each swollen in the middle and steep at its rim
            if (fine < 4)
            {
                float wr = r + 7 * n.At(r / 31, f / 31) + 2.2f * n.At(r / 9, f / 9 + 9), wf = f * 0.72f + 7 * n.At(r / 31 + 31, f / 31) + 2.2f * n.At(r / 9 + 17, f / 9); var k = n.Cells(wr / c.Lobe, wf / c.Lobe, 0.95f); float e = k.Edge * c.Lobe, up = (0.3f + 1.7f * n.Unit(k.I, k.J, 3)) * c.Thick; h += open * up * (1 - MathF.Exp(-e / 1.5f)) - open * 0.5f * MathF.Exp(-e * e / 0.16f);
                var q = n.Cells(wr / 8.5f + 40, wf / 8.5f, 0.95f); float qe = q.Edge * 8.5f, on = n.Unit(q.I, q.J, 5); h += open * (0.10f + 0.45f * on * on) * c.Thick * (1 - MathF.Exp(-qe / 0.55f)); if (on > 0.7f) h -= open * (0.2f + 1.3f * (on - 0.7f)) * MathF.Exp(-qe * qe / 0.03f);
                h += open * c.Clinker * 0.42f * Ease(0.12f, 0.5f, n.At(r / 43 + 3, f / 43)) * (n.Ridge(r / 5.2f, f / 5.2f, 3) - 0.35f); h += open * 0.10f * n.Fbm(r / 2.7f, f / 2.7f, 2);
            }
            // out in front the ground goes down to the lake, behind it rises to old mountains
            float lake = f - 430 - 60 * n2.At(r / 340, 3) - 26 * n2.At(r / 90, 8) + 0.10f * MathF.Abs(r); h -= 24 * Ease(-150, 210, lake) + 26 * Ease(300, 2200, lake); if (lake > 200) { float isle = n2.Fbm(r / 520 + 4, f / 520, 4); h += 60 * Ease(0.30f, 0.60f, isle) * Ease(200, 700, lake); }
            float back = Ease(300, 1500, -f - 60 + 0.35f * MathF.Abs(r)); if (back > 0) h += back * c.Hills * (340 * n2.Worn(r / 820 + 2, f / 820 + 1, fine > 4 ? 6 : 8, 1.1f) * (0.4f + 0.8f * n2.Ridge(r / 1500 + 5, f / 1500 + 2, 4)) + 40 * n2.Fbm(r / 160, f / 160, 4)); h += far * 14 * n2.Fbm(r / 700, f / 700, 4);
            // two shields that built themselves, far off to either side
            foreach (var (vr, vf, vh, vw) in new[] { (-3300f, 2300f, 980f, 1900f), (4100f, 900f, 720f, 1700f), (-900f, -4300f, 1300f, 2100f) }) { float dv = MathF.Sqrt((r - vr) * (r - vr) + (f - vf) * (f - vf)) / vw; if (dv < 1.7f) h += vh * 1.05f * Math.Max(0, MathF.Exp(-1.9f * dv) - 0.045f) * (1 + 0.18f * n2.Ridge(r / 420, f / 420, 4)) - vh * 0.13f * MathF.Exp(-dv * dv / 0.006f); }
            // and one that still burns, standing in the lake left of the star: the first thing he sees
            { float dr = r - fire.r, df = f - fire.f, dv = MathF.Sqrt(dr * dr + df * df) / fire.w; if (dv < 1.7f) { float q = MathF.Sqrt(dv * dv + 0.0016f) + 0.055f * n2.Fbm(r / 150 + 3, f / 150, 4) * Ease(0.02f, 0.3f, dv), rib = 1 + 0.10f * (n2.Ridge(r / 210 + 2, f / 210, 4) - 0.5f) * Ease(0.05f, 0.3f, dv); h = Math.Max(h, -48 + fire.h * MathF.Pow(Math.Max(0, 1 - q / 1.45f), 1.55f) * rib - 80 * Ease(0.095f, 0.035f, dv)); } }
            return h;
        }
        R.Fill(Base);
        // the river of rock: levees it has built for itself, and between them the surface it runs at
        (float X, float Z)[] rv = river.Select(p => P(p.X, p.Z)).ToArray(); R.River = rv; var level = new float[64]; for (int i = 0; i < 64; i++) { var (px, pz) = On(rv, i / 63f); float s = 0; int m = 0; for (int a = -6; a <= 6; a++) for (int b = -6; b <= 6; b++) { s += R.Near(px + a * 2, pz + b * 2); m++; } level[i] = s / m; } for (int k = 0; k < 90; k++) { var o = (float[])level.Clone(); for (int i = 1; i < 63; i++) o[i] = (level[i - 1] + 2 * level[i] + level[i + 1]) / 4; level = o; } for (int i = 1; i < 64; i++) level[i] = Math.Min(level[i], level[i - 1] - 0.015f);
        Rows(M, j => { float z = j * Cell - Wing; for (int i = 0; i < M; i++)
            {
                float x = i * Cell - Wing, q = LivingCoast.ToLine(rv, x + 5 * n.At(x / 24, z / 24) + 1.2f * n.At(x / 6, z / 6), z + 5 * n.At(x / 24 + 9, z / 24) + 1.2f * n.At(x / 6 + 5, z / 6), out float a), w = c.River * (4.5f + 1.9f * n.At(a * 17, 2) + 0.7f * n.At(x / 9, z / 9)); if (q > w + 16) continue; float t = a * 63; int k = Math.Clamp((int)t, 0, 62); float L = Mix(level[k], level[k + 1], t - k) - 0.55f; int o = j * M + i;
                float bank = L + 0.75f + 0.35f * n.At(x / 5, z / 5), h = R.H[o]; h = Mix(h, Math.Max(bank, Mix(bank, h, 0.35f)), Ease(w + 16, w + 3, q)); h = Mix(h, L - 1.1f, Ease(w + 0.9f, w - 0.7f, q)); R.H[o] = h; if (q < w + 0.5f && h < L + 0.03f) R.Water[o] = L;
            } });
        { var w2 = (float[])R.Water.Clone(); for (int k = 0; k < 2; k++) { var src = (float[])w2.Clone(); Rows(M, j => { if (j < 2 || j > M - 3) return; for (int i = 2; i < M - 2; i++) { int o = j * M + i; if (src[o] > -900) continue; float best = -1000; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) best = Math.Max(best, src[o + b * M + a]); if (best > -900 && R.H[o] > best - 0.02f) w2[o] = best; } }); } Array.Copy(w2, R.Water, w2.Length); }
        // chimneys: spat out by what is below, one crust at a time
        for (int k = 0; k < cone.Length; k++) { var (cx, cz) = P(cone[k].r, cone[k].f); float hi = tall[k] * c.Chimneys, w = 1.5f + 0.42f * hi, y0 = R.Near(cx, cz); int s = (int)(w * 4 / Cell), ci = (int)((cx + Wing) / Cell), cj = (int)((cz + Wing) / Cell); for (int j = Math.Max(1, cj - s); j <= Math.Min(M - 2, cj + s); j++) for (int i = Math.Max(1, ci - s); i <= Math.Min(M - 2, ci + s); i++) { float x = i * Cell - Wing, z = j * Cell - Wing, d = MathF.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) + 0.55f * n.At(x / 1.9f, z / 1.9f + k), v = d / w; if (v > 3.4f) continue; R.H[j * M + i] += hi * MathF.Exp(-1.35f * v * v * v / (0.35f + v * v)) * (1 + 0.10f * n.At(x / 1.2f, z / 1.2f)) - (hi * 0.42f) * Ease(0.46f, 0.18f, v); } R.Marks.Add(new Mark("chimney", cx, y0 + hi * 0.80f, cz, 0, hi, k)); }

        void Flat() { float y = 0; int m = 0; for (int a = -5; a <= 5; a++) for (int b = -5; b <= 5; b++) { y += R.Near(a, b); m++; } R.Level(0, 0, 10.5f, 30, y / m); } Flat(); var G = P(glass.r, glass.f); R.Level(G.X, G.Z, 15, 38, R.Near(G.X, G.Z)); var T = P(tube.r, tube.f); R.Level(T.X, T.Z, 13, 32); var GA = P(garden.r, garden.f); R.Level(GA.X, GA.Z, 15, 42, R.Near(GA.X, GA.Z) - 1.4f); var E = P(edge.r, edge.f); { float y0 = R.Near(E.X, E.Z); for (int j = 0; j < M; j++) for (int i = 0; i < M; i++) { float x = i * Cell - Wing, z = j * Cell - Wing, dx = x - E.X, dz = z - E.Z; if (dx * dx + dz * dz > 80 * 80) continue; float d = MathF.Sqrt(dx * dx * 0.42f + dz * dz * 1.9f) + 5 * n.At(x / 17, z / 17) + 2.2f * n.At(x / 6, z / 6), k = Ease(38, 4, d); R.H[j * M + i] += k * (8.5f + 2.6f * n.Ridge(x / 13, z / 13, 3) * Ease(3, 12, d)); } float top = -99; for (int a = -16; a <= 16; a++) for (int b = -16; b <= 16; b++) top = Math.Max(top, R.Near(E.X + a * 0.7f, E.Z + b * 0.7f)); R.Level(E.X, E.Z, 3.8f, 15, top + 0.3f); }
        void Way(string name, float steep, params (float r, float f)[] p) { var t = Trail.Through(name, name == "crossing" ? 2.7f : 1.6f, name == "crossing" ? 1.7f : 5.0f, p.Select(q => P(q.r, q.f)).ToArray()); if (name == "crossing") { float y0 = R.Near(t.X[0], t.Z[0]), y1 = R.Near(t.X[^1], t.Z[^1]), low = 1e9f; for (int i = 0; i < t.Count; i++) if (R.Pool(t.X[i], t.Z[i]) is { } w) low = Math.Min(low, w); R.Lay(t, steep, (s, _) => { float u = s / t.Length; return Mix(Mix(y0, y1, u), low + 0.42f, Ease(0.02f, 0.40f, u) * Ease(0.98f, 0.60f, u)); }); } else R.Lay(t, steep); R.Paths.Add(t); }
        Way("river", 0.30f, (0, 5), (3, 26), (6, 40), (6.5f, 53)); Way("crossing", 0.26f, (6.5f, 53), (7, 66), (6.5f, 79), (4, 92), (2, 99)); Way("chimneys", 0.34f, (2, 99), (-16, 112), (-38, 124), (-54, 128)); Way("edge", 0.36f, (2, 99), (10, 126), (4, 160), (-10, 200), (-23, 238)); Way("glass", 0.34f, (4, 8), (32, 12), (62, 22), (88, 22)); Way("tube", 0.34f, (-3, 7), (-30, 8), (-64, 18), (-96, 18)); Way("garden", 0.34f, (0, -8), (4, -40), (16, -78), (28, -112));
        // where the way crosses it, the river has a lid: thick enough, and one can see through the cracks what it is a lid on
        Rows(M, j => { for (int i = 0; i < M; i++) { int o = j * M + i; if (R.Water[o] > -900 && R.H[o] > R.Water[o] + 0.02f) { bool rim = false; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int q = Math.Clamp(j + b, 0, M - 1) * M + Math.Clamp(i + a, 0, M - 1); if (R.H[q] < R.Water[o]) rim = true; } if (!rim) R.Water[o] = -1000; } } });
        Cover(R, n, side, rv, c); void Mk(string what, float r, float f, float yaw = 0, float size = 1, int s = 0, float dy = 0) => R.Marks.Add(new Mark(what, -r * side, R.Near(-r * side, f) + dy, f, yaw, size, s)); void Place(string id, string name, float r, float f, float round, string more) => R.Marks.Add(new Mark($"place:{id}|{name}|{more}", -r * side, R.Near(-r * side, f), f, 0, round));
        { var (mx, mz) = P(fire.r, fire.f); R.Marks.Add(new Mark("fire", mx, -48 + fire.h * 0.80f, mz, 0, fire.w)); } Mk("glass", glass.r, glass.f); Mk("den", tube.r, tube.f, -1.35f * side, 1, 0, -0.4f); Mk("garden", garden.r, garden.f); Mk("edge", edge.r, edge.f);
        Place("chimneys", "The chimneys", -56, 129, 10, "|Film+Spore+Thread"); Place("glass", "The standing glass", glass.r - 9, glass.f, 12, "|Crystal+Film+Seed"); Place("tube", "The empty tunnel", tube.r + 5, tube.f, 7, "shelter|Film+Thread+Lantern"); Place("garden", "The waiting garden", garden.r, garden.f, 13, "|Seed+Spore+Shell"); Place("edge", "The edge of the day", edge.r, edge.f, 7, "|Crystal+Seed+Film"); Place("crossing", "The crossing", 6, 57, 7, "|Thread+Film+Seed");
        return R;
    }
    static (float X, float Z) On((float X, float Z)[] p, float along) { float len = 0; for (int i = 0; i < p.Length - 1; i++) len += MathF.Sqrt((p[i + 1].X - p[i].X) * (p[i + 1].X - p[i].X) + (p[i + 1].Z - p[i].Z) * (p[i + 1].Z - p[i].Z)); float want = along * len; for (int i = 0; i < p.Length - 1; i++) { float l = MathF.Sqrt((p[i + 1].X - p[i].X) * (p[i + 1].X - p[i].X) + (p[i + 1].Z - p[i].Z) * (p[i + 1].Z - p[i].Z)); if (want <= l || i == p.Length - 2) { float t = Clamp01(want / l); return (p[i].X + (p[i + 1].X - p[i].X) * t, p[i].Z + (p[i + 1].Z - p[i].Z) * t); } want -= l; } return p[^1]; }

    /// <summary>What lies on it: life where the light never comes, smooth glass, ash, and clinker.</summary>
    static void Cover(Relief R, LandNoise n, float side, (float X, float Z)[] river, EmberShape c)
    {
        var st = R.Steep(3); float L = MathF.Sqrt(R.SunX * R.SunX + R.SunZ * R.SunZ), sx = R.SunX / L, sz = R.SunZ / L; Rows(CN, j => { for (int i = 0; i < CN; i++)
            {
                float x = i - Wing + 0.5f, z = j - Wing + 0.5f, h = R.Near(x, z), s = st[(j * 2 + 1) * M + i * 2 + 1], hollow = 0; for (int a = 0; a < 6; a++) { float q = a * 1.047f; hollow += R.Near(x + 2.6f * MathF.Cos(q), z + 2.6f * MathF.Sin(q)) - h; } hollow /= 6; float patch = n.Fbm(x / 33, z / 33, 4) * 0.5f + 0.5f, fine = n.Fbm(x / 6, z / 6, 3) * 0.5f + 0.5f, hot = LivingCoast.ToLine(river, x, z, out _);
                float ash = Ease(0.66f - 0.42f * c.Ash, 0.92f - 0.42f * c.Ash, patch + 0.22f * (fine - 0.5f) + 0.55f * Clamp01(hollow * 1.5f)) * (1 - Ease(0.42f, 0.8f, s)) * Ease(5, 20, hot), clinker = c.Clinker * Ease(0.12f, 0.5f, n.At((-x * side) / 43 + 3, z / 43)) * (1 - 0.5f * ash); foreach (var m in R.Marks) if (m.What == "chimney") { float d = MathF.Sqrt((x - m.X) * (x - m.X) + (z - m.Z) * (z - m.Z)); clinker = Math.Max(clinker, 0.9f * Ease(9, 3, d)); ash = Math.Max(ash, 0.6f * Ease(24, 9, d) * Ease(3, 7, d)); }
                // life keeps to what the star never touches: the side of every rise that is turned away from it
                float up = R.Near(x + sx * 5, z + sz * 5) - h, shade = Ease(0.30f, 1.15f, up + 0.8f * hollow), life = shade * Ease(0.38f, 0.60f, patch + 0.3f * (fine - 0.5f)) * Ease(8, 22, hot); float glass = Clamp01(1 - ash - 0.8f * clinker) * Ease(0.30f, 0.55f, n.Fbm(x / 51 + 9, z / 51, 3) * 0.5f + 0.5f);
                int k = (j * CN + i) * 4; R.Cover[k] = (byte)(255 * Clamp01(life)); R.Cover[k + 1] = (byte)(255 * Clamp01(glass)); R.Cover[k + 2] = (byte)(255 * Clamp01(ash)); R.Cover[k + 3] = (byte)(255 * Clamp01(clinker));
            } });
        foreach (var t in R.Paths) if (t.Name != "crossing") for (int s = 0; s < t.Count; s++) for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int i = (int)(t.X[s] + Wing) + a, j = (int)(t.Z[s] + Wing) + b; if (i < 0 || j < 0 || i >= CN || j >= CN) continue; int k = (j * CN + i) * 4; float w = 1 - MathF.Sqrt(a * a + b * b) / 2.8f; if (w <= 0) continue; R.Cover[k + 2] = (byte)Math.Max(R.Cover[k + 2], 200 * w); R.Cover[k + 3] = (byte)(R.Cover[k + 3] * (1 - w)); }
    }
}

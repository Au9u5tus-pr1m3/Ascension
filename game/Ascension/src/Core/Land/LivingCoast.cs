using static Ascension.Core.Land.Relief;

namespace Ascension.Core.Land;

/// <summary>What sort of coast it is. One set for each kind of ground the survey can find on the living world.</summary>
public sealed class CoastShape
{
    /// <summary>Height of the shelf the lander stands on, and of the headland.</summary>
    public float Shelf = 15, Head = 56, Ridge = 30;
    /// <summary>How far the shore lies from the ramp, and how wide the beach is.</summary>
    public float Shore = 118, Beach = 34;
    /// <summary>0 no pools, 1 a staircase of them.</summary>
    public float Pools = 1;
    /// <summary>How far the ground lifts under the lander, for the view.</summary>
    public float Rise = 4.2f; public float Hills = 360, Moor = 9, Reef = 1, Rough = 1; public float Sea = 0, Tide = 1.5f;
}

/// <summary>
/// The living world: a warm coast. From the ramp the land goes down in pools to a black beach and the sea, with a ridge of sails to the left,
/// a great arch standing in the surf, a headland to the right, and the moor and the hills behind.
/// Worked out in the walker's own terms: f metres out from the ramp towards the sea, r metres to the right.
/// </summary>
public static class LivingCoast
{
    static readonly float[] Sr = { -700, -520, -380, -270, -190, -140, -108, -70, -30, 10, 50, 86, 112, 140, 176, 214, 250, 310, 400, 520, 700 };
    static readonly float[] Sf = { 130, 40, 60, 190, 262, 236, 208, 142, 118, 112, 116, 124, 150, 232, 296, 292, 232, 128, 70, 120, 210 };

    static float Line(float[] x, float[] y, float v) { if (v <= x[0]) return y[0]; if (v >= x[^1]) return y[^1]; int i = Array.BinarySearch(x, v); if (i < 0) i = ~i - 1; i = Math.Clamp(i, 0, x.Length - 2); float t = (v - x[i]) / (x[i + 1] - x[i]), p0 = y[Math.Max(i - 1, 0)], p1 = y[i], p2 = y[i + 1], p3 = y[Math.Min(i + 2, y.Length - 1)]; float m1 = (p2 - p0) * 0.5f, m2 = (p3 - p1) * 0.5f, t2 = t * t, t3 = t2 * t; return (2 * t3 - 3 * t2 + 1) * p1 + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2 + (t3 - t2) * m2; }
    internal static float ToLine((float X, float Z)[] p, float x, float z, out float along) { float best = 1e9f; along = 0; float len = 0; for (int i = 0; i < p.Length - 1; i++) { float ax = p[i].X, az = p[i].Z, ux = p[i + 1].X - ax, uz = p[i + 1].Z - az, l = MathF.Sqrt(ux * ux + uz * uz), q = Clamp01(((x - ax) * ux + (z - az) * uz) / (l * l)), dx = x - ax - ux * q, dz = z - az - uz * q, d = dx * dx + dz * dz; if (d < best) { best = d; along = len + q * l; } len += l; } along /= len; return MathF.Sqrt(best); }

    public static Relief Make(ulong seed, CoastShape c)
    {
        var R = new Relief { Sea = c.Sea, Tide = c.Tide }; var n = new LandNoise(seed); var n2 = new LandNoise(seed * 31 + 7); var rnd = new Rng(Rng.Mix(seed, "coast")); float side = rnd.Chance(0.5) ? 1 : -1; if (seed == 7) side = 1;
        float J(double a) => (float)rnd.Range(-a, a);
        // the star stands low over the water, a little to the left of the way out
        float az = -0.30f + J(0.10), up = 0.235f + J(0.03); R.SunX = -MathF.Sin(az) * side; R.SunZ = MathF.Cos(az); R.SunUp = up;
        (float X, float Z)[] ridge = { (-46, -12), (-70 + J(4), 30), (-94 + J(5), 82), (-108 + J(6), 134), (-122 + J(6), 186) }; float headR = 178 + J(8), headF = 150 + J(8), headTurn = -0.12f + J(0.08);
        (float X, float Z)[] brook = { (70, -470), (52, -380), (66, -300), (30, -222), (4, -168), (-22, -120), (-36, -74), (-30, -36), (-38, -4), (-31, 24), (-29, 34) };

        float Base(float x, float z, float fine)
        {
            float r = -x * side, f = z, w1 = n.At(r / 110, f / 110) * 20 + n.At(r / 37 + 9, f / 37) * 6, w2 = n.At(r / 110 + 40, f / 110 + 3) * 20 + n.At(r / 37 + 60, f / 37 + 8) * 6; float open = Ease(0, 60, MathF.Sqrt(r * r + f * f)); w1 *= open; w2 *= open;
            float pr = r + w1, pf = f + w2, big = Math.Max(Math.Abs(r), 0);
            // the shore: drawn by hand near the ramp, wandering for miles beyond
            float s = Line(Sr, Sf, pr) + (c.Shore - 118), far = Ease(420, 900, big); if (far > 0) { float wander = 150 + 520 * n2.Fbm(r / 2100 + 3.7f, 0.5f, 3) + 130 * n2.At(r / 420, 7.3f); if (r < 0) wander += 1500 * Ease(900, 4200, -r); else wander -= 700 * Ease(700, 3000, r); s = Mix(s, wander, far); }
            float d = (s - pf) * (1 - 0.25f * far);                                                       // metres inland, about
            float beach = Mix(c.Beach, 9, Ease(90, 150, Math.Abs(pr - 20))), shelf = c.Shelf + 1.4f * n.At(r / 60, f / 60 + 20) * open, h;
            if (d >= 0)
            {
                h = Mix(d * 0.05f, shelf, Ease(beach * 0.62f, beach * 0.62f + Mix(80, 44, Ease(80, 150, Math.Abs(pr - 10))), d + 5 * n.At(r / 18, f / 18)));
                // farther along, the coast stands up in cliffs
                if (far > 0) { float tall = Ease(0.44f, 0.60f, n2.Fbm(r / 760 + 21, f / 1500 + 3.3f, 3) * 0.5f + 0.5f), edge = Ease(2, 30, d + 9 * n.At(r / 60, f / 60)); h = Mix(h, Math.Max(h, 34 + 74 * (n2.Fbm(r / 900 + 5, f / 900 + 9.1f, 3) * 0.5f + 0.5f) + 0.03f * Math.Min(d, 900)), far * tall * edge); }
                float inland = Ease(110, 420, d); h += inland * c.Moor * (0.8f + 1.3f * n.Fbm(r / 70, f / 70, 3)) * open;
                float hill = Ease(210, 1300, d); if (hill > 0) { float k = n2.Worn(r / 900 + 2.2f, f / 900 + 1.1f, fine > 4 ? 6 : 8, 1.1f), k2 = n2.Ridge(r / 1500 + 5, f / 1500 + 2, 4); h += hill * (c.Hills * k * (0.35f + 0.9f * k2) + 240 * Ease(1500, 5200, d) * k2); }
            }
            else
            {
                float deep = -d; h = -deep * 0.050f - 0.2f; h = Mix(h, -13 - 9 * n2.Fbm(r / 260, f / 260, 3), Ease(60, 340, deep)); h -= 40 * Ease(500, 3000, deep);
                float reef = (n.Fbm(r / 38 + 3, f / 38, 4) * 0.5f + 0.5f) * Ease(4, 40, deep) * (1 - Ease(180, 420, deep)); h = Mix(h, -0.9f - 0.5f * n.At(r / 9, f / 9), Ease(0.52f, 0.70f, reef) * 0.85f * c.Reef);
                float isle = n2.Fbm(r / 640 + 11, f / 640 + 5, 4) * 0.5f + 0.5f, lift = Ease(0.66f, 0.84f, isle) * Ease(420, 1000, deep); if (lift > 0) h = Mix(h, 16 + 120 * n2.Worn(r / 240, f / 240, 6), lift);
            }
            // the ridge of sails
            { float q = ToLine(ridge, pr, pf, out float a), top = Mix(c.Shelf + 3, c.Shelf + c.Ridge * 0.62f, Ease(0, 0.35f, a)); top = Mix(top, c.Shelf + c.Ridge * 0.42f, Ease(0.62f, 1, a)); float wide = 30 - 9 * a, inner = pr > -90 ? 0.86f : 1.15f; float k = 1 - Ease(5, wide * inner, q); if (k > 0) h = Max(h, h + (top - h) * k + 1.6f * n.At(r / 14, f / 14) * k, 2.5f); }
            // the headland: a block with walls
            { float cs = MathF.Cos(headTurn), sn = MathF.Sin(headTurn), u = (pr - headR) * cs + (pf - headF) * sn, v = -(pr - headR) * sn + (pf - headF) * cs; float e = (1 - MathF.Sqrt(u * u / (72 * 72) + v * v / (148 * 148))) * 72 + 5 * n.At(r / 26, f / 26) + 2.2f * n.At(r / 9, f / 9); float top = c.Head + 15 * n.Fbm(r / 64, f / 64, 4) - 24 * Ease(10, -150, v) + 9 * Ease(40, 130, v) - 0.10f * u; top = Mix(top, top - 13, Ease(0.05f, 0.2f, n.At(r / 40 + 3, f / 70))); float k = Ease(-3, 13, e); if (k > 0) h = Mix(h, Math.Max(h, top + 0.10f * Math.Min(e, 60)), k); }
            // rock breaks the surface in lumps and ledges
            if (fine < 4) { float steepish = Ease(0.1f, 0.6f, Math.Abs(d) < 60 ? 0.7f : 0.35f); h += (n.Fbm(r / 21, f / 21, 4) * 1.5f + (n.Ridge(r / 9, f / 9, 3) - 0.45f) * 0.8f) * c.Rough * steepish * open * Ease(-3, 4, h + 2); }
            return h;
        }
        R.Fill(Base);

        // the shelf where the lander stands
        const float y0Reach = 11.5f; float y0 = 0; { int k = 0; for (int a = -6; a <= 6; a++) for (int b = -6; b <= 6; b++) { y0 += R.Near(a, b); k++; } y0 = y0 / k + c.Rise; }
        void Flat() => Rows(M, j => { float z = j * Cell - Wing; if (Math.Abs(z) > 40) return; for (int i = 0; i < M; i++) { float x = i * Cell - Wing; float d = MathF.Sqrt(x * x + z * z); if (d < 38) R.H[j * M + i] = Mix(R.H[j * M + i], y0 + 0.05f * n.Fbm(x / 3, z / 3, 3), 1 - Ease(y0Reach, 38, d)); } }); Flat();

        // rock lies in beds: steep ground breaks into steps of uneven height
        { var st = R.Steep(4); Rows(M, j => { float z = j * Cell - Wing; for (int i = 0; i < M; i++) { int o = j * M + i; float k = Ease(0.62f, 1.25f, st[o]); if (k <= 0) continue; float x = i * Cell - Wing, h = R.H[o] + 1.6f * n.At(x / 34, z / 34 + 50) + 0.35f * n.At(x / 5, z / 5), bed = 3.1f, q = h / bed, fl = MathF.Floor(q), t = q - fl, lift = n.Unit((int)fl, 3) * 0.5f + 0.25f; t = t < lift ? 0.25f * t / lift : 0.25f + 0.75f * Ease(lift, Math.Min(1, lift + 0.34f), t); R.H[o] += ((fl + t) * bed - h) * k * 0.85f; } }); }

        // rain, but not on the shelf
        var flow = R.Wear(170_000, Rng.Mix(seed, "rain"), (x, z) => Ease(14, 40, MathF.Sqrt(x * x + z * z)) * Ease(-4, 3, R.Near(x, z)));

        // ways to walk
        (float X, float Z) P(float r, float f) => (-r * side, f);
        var toBeach = Trail.Through("beach", 1.7f, 6.5f, P(0, 5), P(6, 22), P(22, 42), P(33, 64), P(27, 86), P(31, 106), P(37, 122)); R.Lay(toBeach, 0.36f); R.Paths.Add(toBeach);
        var arch = P(74 + J(3), 240 + J(4)); var causeway = Trail.Through("causeway", 3.4f, 17f, P(37, 122), P(43, 146), P(56, 172), P(60, 198), P(70, 222), arch); R.Lay(causeway, 0.2f, (s, h) => Mix(1.35f, 0.40f, Ease(0, 34, s)) + 0.50f * n.At(s / 9, 3) + 0.22f * n.At(s / 2.6f, 9), 0.94f); R.Paths.Add(causeway);
        var toRidge = Trail.Through("ridge", 1.5f, 6f, P(-5, 6), P(-22, 14), P(-46, 12), P(-64, 28), P(-84, 58), P(-97, 92), P(-106, 132), P(-116, 170)); R.Lay(toRidge, 0.42f); R.Paths.Add(toRidge);
        var toHead = Trail.Through("headland", 1.5f, 6f, P(8, -3), P(40, -10), P(78, -6), P(104, 6), P(122, 34), P(140, 62), P(158, 104), P(170, 150), P(180, 206), P(186, 246)); R.Lay(toHead, 0.46f); R.Paths.Add(toHead);
        var toMoor = Trail.Through("moor", 1.5f, 6f, P(0, -8), P(-8, -44), P(14, -92), P(22, -150), P(10, -196), P(6, -222)); R.Lay(toMoor, 0.34f); R.Paths.Add(toMoor);
        // the hollow where old shells lie, and level ground for the rock with a room in it
        var bones = P(2, -226); R.Level(bones.X, bones.Z, 20, 46, R.Near(bones.X, bones.Z) - 3.2f); var den = P(-88, -112); R.Level(den.X, den.Z, 27, 48); var toDen = Trail.Through("den", 1.5f, 6f, P(-7, -40), P(-26, -62), P(-48, -84), P(-66, -96), P(-84, -109)); R.Lay(toDen, 0.34f); R.Paths.Add(toDen);

        // the brook
        { var b = Trail.Through("brook", 1.5f, 5.5f, brook.Select(p => P(p.X, p.Z)).ToArray()); R.Lay(b, 0.5f, null, 1, true); for (int i = b.Count - 2; i >= 0; i--) b.Y[i] = Math.Max(b.Y[i], b.Y[i + 1] + 0.012f); var want = b.Y.ToArray(); R.Lay(b, 9f, (s, h) => { var q = b.At(s); return q.Y - 0.75f; }, 1); for (int i = 0; i < b.Count; i++) b.Y[i] = want[i] - 0.75f + 0.28f; R.Stream = b; }
        Flat();

        // the staircase of pools
        if (c.Pools > 0) Pools(R, n, P, side);

        // small roughness that feet can feel
        { var st = R.Steep(2); Rows(M, j => { float z = j * Cell - Wing; for (int i = 0; i < M; i++) { int o = j * M + i; float x = i * Cell - Wing, k = 0.35f + 1.2f * Ease(0.35f, 1.1f, st[o]); if (R.Water[o] > -900) k = 0.1f; k *= Ease(7, 16, MathF.Sqrt(x * x + z * z)) * 0.9f + 0.1f; R.H[o] += (n.Fbm(x / 2.6f, z / 2.6f, 3) * 0.17f + (n.Ridge(x / 4.3f, z / 4.3f, 2) - 0.5f) * 0.16f) * k; } }); }
        Cover(R, n, flow, causeway, P); Places(R, arch, headR, headF, P, rnd, side, bones, den); return R;
    }

    static void Pools(Relief R, LandNoise n, Func<float, float, (float X, float Z)> P, float side)
    {
        // Every basin is a rounded dish. Where two overlap the higher one lies on top, so all lips bulge downhill, one over the other like scales. Here and there a lip has worn down to a way up.
        const float W = 8.6f, D = 5.6f, Step = 0.56f; float Fall(float r, float f) => Mix(13.4f, 0.9f, MathF.Pow(Clamp01((f - 30) / 72), 0.92f)) + 1.0f * n.At(r / 15, f / 15 + 77);
        (float X, float Y, float R) At(int i, int j) => ((i + 0.5f + 0.5f * (j & 1) + (n.Unit(i, j, 21) - 0.5f) * 0.7f) * W, (j + 0.5f + (n.Unit(i, j, 22) - 0.5f) * 0.6f) * D, 0.66f + 0.30f * n.Unit(i, j, 27)); float Level(int i, int j) { var c = At(i, j); return MathF.Round(Fall(c.X, c.Y) / Step) * Step + 0.10f * n.Unit(i, j, 23); }
        Rows(M, jz => {
            float z = jz * Cell - Wing; if (z < 12 || z > 128) return; for (int ix = 0; ix < M; ix++)
            {
                float x = ix * Cell - Wing, r = -x * side, f = z; if (r < -78 || r > 26) continue; float wr = r + 0.9f * n.At(r / 6, f / 6) + 0.38f * n.At(r / 1.9f, f / 1.9f + 5), wf = f + 0.8f * n.At(r / 6 + 31, f / 6) + 0.38f * n.At(r / 1.9f + 13, f / 1.9f);
                float edge = Math.Min(Math.Min(wr + 58 - 12 * Ease(60, 30, f), 8 - 10 * Ease(40, 95, f) * 0.6f - wr), Math.Min(wf - 27 - 5 * Ease(-20, -50, r), 109 - 8 * Ease(-10, 10, r) - wf)) + 6.5f * n.At(r / 13 + 3, f / 13) + 2.5f * n.At(r / 5, f / 5 + 9), inside = Ease(-4, 4, edge); if (inside <= 0) continue;
                int cj = (int)MathF.Floor(wf / D), ci = (int)MathF.Floor(wr / W - 0.25f), bi = 0, bj = 0; float L = -1e9f, own = 0, spare = 1e9f; bool any = false; int si = 0, sj = 0;
                for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int i = ci + a, j = cj + b; var c = At(i, j); float u = (wr - c.X) / W, v = (wf - c.Y) / D, q = MathF.Sqrt(u * u + v * v) - c.R; if (q < 0) { float l = Level(i, j); if (l > L) { L = l; bi = i; bj = j; own = -q; any = true; } } else if (q < spare) { spare = q; si = i; sj = j; } } if (!any) { bi = si; bj = sj; L = Level(bi, bj); own = 0; }
                float deep = n.Unit(bi, bj, 24) < 0.14f ? 0.02f : 0.22f + 0.62f * n.Unit(bi, bj, 25), e = own * 0.5f * (W + D), wall = -1e9f, rim = 0.17f * MathF.Exp(-e * e / 0.14f), foot = 9;
                for (int b = -3; b <= 3; b++) for (int a = -3; a <= 3; a++)
                    {
                        int i = ci + a, j = cj + b; if (i == bi && j == bj) continue; float Lk = Level(i, j); if (Lk < L + 0.05f) continue; var c = At(i, j); float u = (wr - c.X) / W, v = (wf - c.Y) / D, q = MathF.Sqrt(u * u + v * v), away = (q - c.R) * MathF.Sqrt((wr - c.X) * (wr - c.X) + (wf - c.Y) * (wf - c.Y)) / MathF.Max(0.05f, q); if (away is > 4.5f or < 0) continue; foot = Math.Min(foot, away);
                        float dh = Lk - L, turn = MathF.Atan2(u, v) - (n.Unit(i, j, 28) - 0.5f) * 3.4f, worn = n.Unit(i, j, 29) < 0.62f ? Ease(0.62f, 0.34f, MathF.Abs(turn)) : 0, steep = Clamp01(away / (0.36f + 0.30f * dh)), easy = Clamp01(away / (1.1f + 1.7f * dh)); wall = Math.Max(wall, Mix(Mix(Lk + 0.15f, L - 0.35f, MathF.Pow(steep, 1.8f)), Mix(Lk + 0.04f, L - 0.35f, easy * easy * (3 - 2 * easy)), worn));
                    }
                float h = L - deep * Ease(0.25f, 1.8f, Math.Min(e, foot)) - 0.02f + rim + 0.03f * n.At(r / 0.9f, f / 0.9f); if (wall > h) h = wall; int o = jz * M + ix; float was = R.H[o]; R.H[o] = Mix(was, h, inside); if (inside > 0.80f && deep > 0.1f && R.H[o] < L + 0.02f) R.Water[o] = L + 0.055f; if (inside > 0.35f) { int q = Math.Min(jz / 2, CN - 1) * CN + Math.Min(ix / 2, CN - 1); R.Crust[q] = (byte)Math.Max(R.Crust[q], 255 * Ease(0.35f, 0.9f, inside)); }
            }
        });
        // water reaches a little way under each rim, so no gap shows
        var w2 = (float[])R.Water.Clone(); Rows(M, j => { if (j < 2 || j > M - 3) return; for (int i = 2; i < M - 2; i++) { int o = j * M + i; if (R.Water[o] > -900) continue; float best = -1000; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) best = Math.Max(best, R.Water[o + b * M + a]); if (best > -900 && R.H[o] > best - 0.02f) w2[o] = best; } }); Array.Copy(w2, R.Water, w2.Length);
    }

    static void Cover(Relief R, LandNoise n, float[] flow, Trail causeway, Func<float, float, (float X, float Z)> P)
    {
        var st = R.Steep(3); const int W = N / 2 + 1; var wet = new float[CN * CN];
        Rows(CN, j => { for (int i = 0; i < CN; i++) { float best = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int q = Math.Clamp(i + a, 0, CN - 1), k = Math.Clamp(j + b, 0, CN - 1); best = Math.Max(best, flow[k * W + q]); } wet[j * CN + i] = Ease(14, 160, best) * 0.75f; } });
        if (R.Stream is { } br) for (int s = 0; s < br.Count; s++) for (int b = -7; b <= 7; b++) for (int a = -7; a <= 7; a++) { int i = (int)(br.X[s] + Wing) + a, j = (int)(br.Z[s] + Wing) + b; if (i < 0 || j < 0 || i >= CN || j >= CN) continue; float d = MathF.Sqrt(a * a + b * b); wet[j * CN + i] = Math.Max(wet[j * CN + i], 1 - Ease(1.6f, 7, d)); }
        Rows(CN, j => {
            for (int i = 0; i < CN; i++)
            {
                float x = i - Wing + 0.5f, z = j - Wing + 0.5f; int o = (j * 2 + 1) * M + i * 2 + 1; float h = R.H[o], s = st[o], m = wet[j * CN + i]; if (R.Water[o] > -900) m = 1; float above = h - R.Sea; bool sea = R.Sea > -900;
                float low = sea ? 1 - Ease(R.Tide * 0.5f, R.Tide + 1.1f, above) : 0, patch = n.Fbm(x / 26, z / 26, 4) * 0.5f + 0.5f, fine = n.Fbm(x / 5, z / 5, 3) * 0.5f + 0.5f;
                float rock = Ease(0.50f, 0.95f, s + 0.35f * (fine - 0.5f)), sand = sea ? (1 - Ease(2.0f, 4.2f, above + 1.2f * (patch - 0.5f))) * (1 - Ease(0.22f, 0.45f, s)) : 0;
                float life = Ease(0.40f, 0.62f, patch + 0.30f * m + 0.14f * (fine - 0.5f) - 0.10f * Ease(20, 70, above)) * (1 - Ease(0.75f, 1.5f, s)) * (sea ? Ease(R.Tide * 0.4f, R.Tide + 1.3f, above) : 1); life = Math.Max(life, 0.9f * Ease(0.25f, 0.8f, m) * (1 - Ease(1.0f, 1.8f, s)) * (sea ? Ease(0.2f, 1.4f, above) : 1)); if (sea && above < 0) life = Math.Max(life, 0.55f * Ease(0.5f, 0.75f, patch) * Ease(-9, -2, above));
                if (R.Crust[j * CN + i] is > 0 and var cr) { float u = cr / 255f; life *= 1 - 0.75f * u; m = Math.Max(m, u); rock = Mix(rock, 1, u); sand = Mix(sand, 1, u); }
                int k = (j * CN + i) * 4; R.Cover[k] = (byte)(255 * Clamp01(life)); R.Cover[k + 1] = (byte)(255 * Clamp01(Math.Max(m, low))); R.Cover[k + 2] = (byte)(255 * Clamp01(sand)); R.Cover[k + 3] = (byte)(255 * Clamp01(rock));
            }
        });
        // worn along the ways, where things have always gone
        foreach (var t in R.Paths) if (t.Name != "causeway") for (int s = 0; s < t.Count; s++) for (int b = -3; b <= 3; b++) for (int a = -3; a <= 3; a++) { int i = (int)(t.X[s] + Wing) + a, j = (int)(t.Z[s] + Wing) + b; if (i < 0 || j < 0 || i >= CN || j >= CN) continue; float d = MathF.Sqrt(a * a + b * b) + 0.8f * n.At(t.X[s] / 4 + a, t.Z[s] / 4 + b), w = 1 - Ease(0.8f, 2.6f, d); int k = (j * CN + i) * 4; R.Cover[k] = (byte)Math.Min(R.Cover[k], 255 * (1 - 0.72f * w)); }
    }

    static void Places(Relief R, (float X, float Z) arch, float headR, float headF, Func<float, float, (float X, float Z)> P, Rng rnd, float side, (float X, float Z) bones, (float X, float Z) den)
    {
        float To((float X, float Z) a, float x, float z) => MathF.Atan2(x - a.X, z - a.Z); void Put(string what, float r, float f, float yaw = 0, float size = 1, int seed = 0, float lift = 0) { var (x, z) = P(r, f); R.Marks.Add(new Mark(what, x, R.Near(x, z) + lift, z, yaw, size, seed)); }
        R.Marks.Add(new Mark("arch", arch.X, -2.2f, arch.Z, To(arch, 0, 10) + 0.30f * side, 1, 0)); Put("pools", -26, 66); Put("sails", -98, 96); Put("lookout", headR + 6, headF + 92); R.Marks.Add(new Mark("den", den.X, R.Near(den.X, den.Z) - 0.6f, den.Z, To(den, 0, 0) + 0.15f * side));
        // old shells: one on the beach where it can be seen from the ramp, the rest where they were left inland
        { var (x, z) = P(62, 108); R.Marks.Add(new Mark("shell", x, R.Near(x, z) + 0.55f, z, To((x, z), 0, 0) + 0.9f * side, 1.5f)); } R.Marks.Add(new Mark("bones", bones.X, R.Near(bones.X, bones.Z), bones.Z));
        for (int i = 0; i < 9; i++) { float a = i * 2.4f + (float)rnd.Range(-0.3, 0.3), d = 5 + 2.0f * i * (float)rnd.Range(0.7, 1.1), x = bones.X + MathF.Cos(a) * d, z = bones.Z + MathF.Sin(a) * d, s = (float)rnd.Range(0.55, 1.75); R.Marks.Add(new Mark("shell", x, R.Near(x, z) + 0.45f * s, z, (float)rnd.Range(0, 6.28), s)); }
        void Stack(float r, float f, float yaw, float s, int k) { var (x, z) = P(r, f); R.Marks.Add(new Mark("stack", x, -1.5f, z, yaw, s, k)); } Stack(150, 386, 0.7f, 1.0f, 1); Stack(196, 452, 2.3f, 1.3f, 2); Stack(118, 330, 4.1f, 0.8f, 3); Stack(-34, 520, 3.5f, 1.05f, 2); Stack(-300, 640, 0.4f, 1.7f, 1); Stack(-336, 690, 1.9f, 1.25f, 3); Stack(330, 780, 5.1f, 2.1f, 1);
    }
}

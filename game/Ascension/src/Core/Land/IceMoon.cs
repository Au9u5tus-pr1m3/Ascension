using Ascension.Core.Survey;
using static Ascension.Core.Land.Relief;

namespace Ascension.Core.Land;

/// <summary>What makes one stretch of ice unlike another.</summary>
public sealed class IceShape { /* metres across a plate */ public float Plate = 62; /* how far the cracks stand open */ public float Gap = 1; public float Ridges = 1, Chaos = 1, Breath = 1; /* how much frost lies on it */ public float Frost = 0.5f; public float Rough = 1; /* warm pools round the vent */ public int Pools = 3; public float Rift = 1; }

/// <summary>
/// The ice moon: a plain of blue ice, broken into plates by the pull of the world that hangs over it. From the ramp: the vent that breathes, with the living world hanging beside it, and before them a clear window down into the sea under the ice,
/// a plate that has been pushed up on end to the right, and a field of ice teeth. Behind the lander a rift with one bridge, and past it a hollow where the ice sings.
/// The same terms as on the coast: f metres out from the ramp, r metres to the right.
/// </summary>
public static class IceMoon
{
    public static Relief Make(ulong seed, IceShape c)
    {
        var R = new Relief(); var n = new LandNoise(seed * 3 + 11); var n2 = new LandNoise(seed * 57 + 5); var rnd = new Rng(Rng.Mix(seed, "ice")); float side = rnd.Chance(0.5) ? 1 : -1; if (seed == 7) side = 1; float J(double a) => (float)rnd.Range(-a, a); (float X, float Z) P(float r, float f) => (-r * side, f);
        // the star comes from the right and a little behind, low; the great world hangs straight ahead, over the window
        float az = 1.86f + J(0.12); R.SunX = -MathF.Sin(az) * side; R.SunZ = MathF.Cos(az); R.SunUp = 0.215f + J(0.03); float ga = 0.105f + J(0.03); R.GlobeX = -MathF.Sin(ga) * side; R.GlobeZ = MathF.Cos(ga); R.GlobeUp = 0.47f + J(0.03); R.GlobeWide = 0.262f;
        // long double ridges, each a line across the whole moon
        var lines = new List<(float r, float f, float turn, float high, float wide, float bend, int id)> { (-150, 60, 1.18f + J(0.08), 5.2f, 6.5f, 1, 1), (150, 210, -0.62f + J(0.08), 6.4f, 7.5f, 1, 2), (40, -250, 0.22f + J(0.1), 7.5f, 8.5f, 1, 3), (330, -60, 1.35f + J(0.1), 6.0f, 7, 1, 4) }; for (int i = 0; i < 16; i++) { float lr, lf, lt; do { lr = (float)rnd.Range(-5200, 5200); lf = (float)rnd.Range(-5200, 5200); lt = (float)rnd.Range(0, Math.PI); } while (MathF.Abs(lr * MathF.Sin(lt) - lf * MathF.Cos(lt)) < 820); lines.Add((lr, lf, lt, (float)rnd.Range(11, 34), (float)rnd.Range(24, 56), 1, 10 + i)); }
        (float X, float Z)[] rift = { (-330, -20), (-210, -58), (-120, -48), (-44, -76), (30, -66), (112, -92), (214, -70), (340, -118) }; var vent = (r: -36f + J(4), f: 182f + J(5)); var win = (r: 10f, f: 104f); var floe = (r: 98f + J(3), f: 112f + J(3)); var teeth = (r: -124f, f: 58f); var choir = (r: 2f, f: -178f);

        float Base(float x, float z, float fine)
        {
            float r = -x * side, f = z, d0 = MathF.Sqrt(r * r + f * f), open = Ease(14, 70, d0), h = (2.6f * n.Fbm(r / 170, f / 170, 3) + 0.8f * n.Fbm(r / 41 + 7, f / 41, 3)) * open;
            float far = Ease(700, 2600, d0);
            // plates, each lifted and tilted its own way, with open cracks or little ridges between
            float wr = r + 11 * n.At(r / 74, f / 74) + 3.4f * n.At(r / 21, f / 21 + 9), wf = f + 11 * n.At(r / 74 + 31, f / 74) + 3.4f * n.At(r / 21 + 17, f / 21); var k = n.Cells(wr / c.Plate, wf / c.Plate, 0.92f); float e = k.Edge * c.Plate, lift = (n.Unit(k.I, k.J, 3) - 0.5f) * 3.6f + (wr / c.Plate - k.X) * c.Plate * (n.Unit(k.I, k.J, 4) - 0.5f) * 0.085f + (wf / c.Plate - k.Y) * c.Plate * (n.Unit(k.I, k.J, 5) - 0.5f) * 0.085f; h += lift * open * Ease(0, 2.6f, e + 0.4f);
            // the breaks fade before the edge of the ground that is made finely: past it they are only painted
            float rim = Ease(506, 424, Math.Max(MathF.Abs(r), MathF.Abs(f))); if (fine < 4 && rim > 0)
            {
                open *= rim; int a = Math.Min(k.I, k.NI) * 13 + Math.Max(k.I, k.NI), b = Math.Min(k.J, k.NJ) * 11 + Math.Max(k.J, k.NJ); float kind = n.Unit(a, b, 6), much = n.Unit(a, b, 7), along = n.Fbm(r / 33 + 3, f / 33, 2) * 0.5f + 0.5f;
                if (kind < 0.42f) { float w = (0.5f + 2.1f * much * Ease(0.25f, 0.7f, along)) * c.Gap, deep = (2.2f + 6.5f * much) * Ease(0.2f, 0.6f, along); h -= deep * (1 - Ease(w * 0.35f, w, e)) * open; h += 0.35f * MathF.Exp(-(e - w - 0.5f) * (e - w - 0.5f) / 0.5f) * open; }
                else if (kind < 0.74f) { float high = (0.9f + 2.0f * much) * (0.5f + along) * c.Ridges; h += (high * MathF.Exp(-(e - 3.0f) * (e - 3.0f) / 4.4f) - 0.55f * high * MathF.Exp(-e * e / 2.2f)) * open; }
                // smaller breaks inside each plate
                var q = n.Cells(wr / 14.5f + 40, wf / 14.5f, 0.95f); float qe = q.Edge * 14.5f, on = n.Unit(Math.Min(q.I, q.NI) * 7 + Math.Max(q.I, q.NI), Math.Min(q.J, q.NJ) * 5 + Math.Max(q.J, q.NJ), 8); h += (n.Unit(q.I, q.J, 9) - 0.5f) * 0.5f * open * Ease(0, 1, qe); if (on < 0.5f) h -= (0.25f + 0.9f * on) * (1 - Ease(0.08f, 0.55f, qe)) * open;
                h += c.Rough * open * (0.30f * n.Fbm(r / 7.5f, f / 7.5f, 3) + 0.42f * (n.Ridge(r / 19, f / 19, 3) - 0.45f));
            }
            // the long ridges
            foreach (var l in lines) { bool near = l.id < 10; if (near && fine > 4 && d0 > 1400) continue; float cs = MathF.Cos(l.turn), sn = MathF.Sin(l.turn), u = (r - l.r) * cs + (f - l.f) * sn, v = -(r - l.r) * sn + (f - l.f) * cs; v += 0.9f * l.wide * n2.At(u / (l.wide * 9) + l.id * 7, l.id) + 5 * l.wide * n2.At(u / (l.wide * 60), l.id * 3); float w = Math.Max(l.wide, fine > 4 ? 13 : 0), av = MathF.Abs(v); if (av > w * 4) continue; float rag = 0.62f + 0.6f * (n.Fbm(r / (w * 2.6f) + l.id, f / (w * 2.6f), 3) * 0.5f + 0.5f), g = near ? Ease(26, 74, d0) * c.Ridges : 1; h += g * l.high * rag * (MathF.Exp(-(av - w) * (av - w) / (0.40f * w * w)) - 0.42f * MathF.Exp(-v * v / (0.30f * w * w))); }
            // broken country far out, and a long wall on one side of the sky
            if (far > 0) { float m = Ease(0.10f, 0.42f, n2.Fbm(r / 1700 + 4, f / 1700 + 2, 3)); if (m > 0) { var b = n2.Cells(r / 210, f / 210, 0.95f); h += far * m * c.Chaos * (150 * n2.Unit(b.I, b.J, 3) * Ease(0, 0.16f, b.Edge) + 70 * n2.Worn(r / 260, f / 260, 5) + (r / 210 - b.X) * 210 * (n2.Unit(b.I, b.J, 4) - 0.5f) * 0.5f); } float wall = f - 3600 + 700 * n2.At(r / 2600, 3) + 90 * n2.At(r / 330, 8) + 0.35f * r; h += Ease(-40, 210, wall) * (300 + 130 * n2.Fbm(r / 800, f / 1100, 3) - 0.03f * Math.Min(wall, 3000)); h += far * 26 * n2.Fbm(r / 900, f / 900, 4); }
            // the vent stands on what it has thrown out
            { float dv = MathF.Sqrt((r - vent.r) * (r - vent.r) + (f - vent.f) * (f - vent.f)) + 2.2f * n.At(r / 9, f / 9); h += c.Breath * (7.5f * MathF.Exp(-dv * dv / 700) + 1.6f * MathF.Exp(-(dv - 9) * (dv - 9) / 9)) - 7.5f * (1 - Ease(3.2f, 8.2f, dv)); }
            return h;
        }
        R.Fill(Base);
        // the rift
        Rows(M, j => { float z = j * Cell - Wing; for (int i = 0; i < M; i++) { float x = i * Cell - Wing, r = -x * side; float q = LivingCoast.ToLine(rift, r + 5 * n.At(r / 26, z / 26) + 1.6f * n.At(r / 7, z / 7), z + 5 * n.At(r / 26 + 9, z / 26) + 1.6f * n.At(r / 7 + 5, z / 7), out float a), w = c.Rift * (5.2f + 3.4f * n.At(a * 13, 2) + 1.5f * n.At(r / 11, z / 11)) * Ease(0, 0.05f, a) * Ease(1, 0.95f, a); if (w < 0.6f || q > w + 9) continue; float wallS = Ease(w, w - 2.6f, q), ledge = 3.2f * MathF.Round((22 * wallS + 1.5f * n.At(r / 8, z / 8)) / 3.2f); R.H[j * M + i] -= Mix(22 * wallS, ledge, 0.55f * Ease(0.05f, 0.3f, wallS) * Ease(1, 0.8f, wallS)); R.H[j * M + i] += 0.7f * MathF.Exp(-(q - w - 1.4f) * (q - w - 1.4f) / 2); } });

        // level ground: the lander, the window, the raised plate, the hollow
        void Flat() { float y = 0; int m = 0; for (int a = -5; a <= 5; a++) for (int b = -5; b <= 5; b++) { y += R.Near(a, b); m++; } R.Level(0, 0, 10.5f, 30, y / m); } Flat(); var W = P(win.r, win.f); float wy = R.Near(W.X, W.Z) - 1.1f; R.Level(W.X, W.Z, 21, 34, wy); var FL = P(floe.r, floe.f); R.Level(FL.X, FL.Z, 20, 40, R.Near(FL.X, FL.Z) + 0.4f); var CH = P(choir.r, choir.f); R.Level(CH.X, CH.Z, 13, 34, R.Near(CH.X, CH.Z) - 6.5f); var TE = P(teeth.r, teeth.f); R.Level(TE.X, TE.Z, 16, 44, R.Near(TE.X, TE.Z) - 1.6f, 0.8f);

        // ways to walk
        void Way(string name, float steep, params (float r, float f)[] p) { var t = Trail.Through(name, name == "bridge" ? 2.3f : 1.6f, name == "bridge" ? 2.6f : 5.5f, p.Select(q => P(q.r, q.f)).ToArray()); if (name == "bridge") { float y0 = R.Near(t.X[0], t.Z[0]), y1 = R.Near(t.X[^1], t.Z[^1]); R.Lay(t, steep, (s, _) => Mix(y0, y1, s / t.Length) - 0.5f * MathF.Sin(MathF.PI * s / t.Length)); } else R.Lay(t, steep); R.Paths.Add(t); }
        Way("window", 0.34f, (0, 5), (4, 26), (12, 48), (14, 70), (11, 86)); Way("breath", 0.36f, (12, 48), (-9, 72), (-17, 98), (-24, 126), (-28, 152), (vent.r + 5, vent.f - 14)); Way("floe", 0.34f, (6, 28), (36, 44), (64, 70), (84, 92), (92, 102)); Way("teeth", 0.36f, (-3, 7), (-30, 14), (-62, 26), (-92, 44), (-108, 52)); Way("rift", 0.30f, (0, -8), (-7, -28), (-6, -44)); Way("bridge", 0.16f, (-6, -44), (-6.5f, -58), (-7.5f, -72), (-9, -86), (-11, -98)); Way("far side", 0.36f, (-11, -98), (-2, -120), (9, -143), (4, -164));
        // warm brine stands in small pools round the vent, where the breath keeps it from freezing
        (float a, float d, float w)[] warm = { (2.55f, 25, 3.4f), (-2.35f, 21, 2.7f), (1.35f, 19, 2.2f), (0.35f, 24, 3.0f), (3.3f, 37, 3.8f), (-1.2f, 26, 2.6f) }; for (int i = 0; i < Math.Min(c.Pools, warm.Length); i++) Dish(R, n, P(vent.r + warm[i].d * MathF.Sin(warm[i].a), vent.f + warm[i].d * MathF.Cos(warm[i].a)), warm[i].w);
        // the bridge is of ice, not of ground: only the way over it is filled in, thin
        Cover(R, n, side, vent, win, c); float V(float r, float f) => R.Near(-r * side, f); void Mk(string what, float r, float f, float yaw = 0, float size = 1, int s = 0, float dy = 0) => R.Marks.Add(new Mark(what, -r * side, V(r, f) + dy, f, yaw, size, s)); void Place(string id, string name, float r, float f, float round, string more) => R.Marks.Add(new Mark($"place:{id}|{name}|{more}", -r * side, V(r, f), f, 0, round));
        Mk("vent", vent.r, vent.f, 0, 1, 0, 1); Mk("window", win.r, win.f, 0, 21); Mk("floe", floe.r, floe.f, (0.5f + J(0.1)) * side, 1); Mk("choir", choir.r, choir.f, 0, 1); Mk("teeth", teeth.r, teeth.f, MathF.Atan2(R.SunX, R.SunZ), 1);
        Place("breath", "The breath", vent.r + 7, vent.f - 24, 13, "|Lantern+Film+Thread"); Place("window", "The window", win.r - 4, win.f - 15, 14, "|Swimmer+Film+Lantern"); Place("floe", "The raised plate", floe.r - 3, floe.f - 5, 9, "shelter|Lantern+Crystal+Thread"); Place("teeth", "The field of teeth", teeth.r + 14, teeth.f - 4, 11, "|Crystal+Seed+Spore"); Place("choir", "The singing hollow", choir.r, choir.f + 6, 10, "|Crystal+Thread+Shell"); Place("rift", "The rift", -9, -50, 8, "|Film+Thread+Seed");
        return R;
    }

    /// <summary>A round pool with a frozen lip: its level is a little under the lowest ground round it.</summary>
    static void Dish(Relief R, LandNoise n, (float X, float Z) at, float wide)
    {
        foreach (var t in R.Paths) for (int s = 0; s < t.Count; s++) if ((t.X[s] - at.X) * (t.X[s] - at.X) + (t.Z[s] - at.Z) * (t.Z[s] - at.Z) < (wide + 2.6f) * (wide + 2.6f)) return; float low = 1e9f, sum = 0; for (int a = 0; a < 20; a++) { float h = R.Near(at.X + wide * 1.5f * MathF.Cos(a * 0.314f), at.Z + wide * 1.5f * MathF.Sin(a * 0.314f)); low = Math.Min(low, h); sum += h; } float L = Mix(low, sum / 20, 0.35f) - 0.10f; int c = (int)(wide * 2.4f / Cell) + 2, ci = (int)((at.X + Wing) / Cell), cj = (int)((at.Z + Wing) / Cell);
        for (int j = cj - c; j <= cj + c; j++) for (int i = ci - c; i <= ci + c; i++) { if (i < 1 || j < 1 || i >= M - 1 || j >= M - 1) continue; float x = i * Cell - Wing, z = j * Cell - Wing, d = MathF.Sqrt((x - at.X) * (x - at.X) + (z - at.Z) * (z - at.Z)) / wide + 0.16f * n.At(x / 2.7f, z / 2.7f), inside = Ease(2.0f, 1.12f, d); if (inside <= 0) continue; int o = j * M + i; float h = L + 0.10f * MathF.Exp(-(d - 1.10f) * (d - 1.10f) / 0.012f) + 0.05f - 1.25f * Ease(1.04f, 0.30f, d); R.H[o] = Mix(R.H[o], h, inside); if (d < 1.12f && R.H[o] < L + 0.03f) R.Water[o] = L; }
        // the surface reaches a little under the lip, so no gap shows
        for (int k = 0; k < 2; k++) { var add = new List<int>(); for (int j = cj - c; j <= cj + c; j++) for (int i = ci - c; i <= ci + c; i++) { if (i < 2 || j < 2 || i >= M - 2 || j >= M - 2) continue; int o = j * M + i; if (R.Water[o] < -900 && (R.Water[o - 1] > -900 || R.Water[o + 1] > -900 || R.Water[o - M] > -900 || R.Water[o + M] > -900) && R.H[o] > L - 0.01f) add.Add(o); } foreach (var o in add) R.Water[o] = L; }
    }

    /// <summary>What lies on the ice: life where it is warm, clear ice, frost, and broken ice.</summary>
    static void Cover(Relief R, LandNoise n, float side, (float r, float f) vent, (float r, float f) win, IceShape c)
    {
        var pools = new List<(float x, float z)>(); for (int j = 0; j < M; j += 6) for (int i = 0; i < M; i += 6) if (R.Water[j * M + i] > -900) { float x = i * Cell - Wing, z = j * Cell - Wing; if (!pools.Any(q => (q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < 9)) pools.Add((x, z)); } var st = R.Steep(3); Rows(CN, j => { for (int i = 0; i < CN; i++)
            {
                float x = i - Wing + 0.5f, z = j - Wing + 0.5f, r = -x * side, h = R.Near(x, z), s = st[(j * 2 + 1) * M + i * 2 + 1], hollow = 0; for (int a = 0; a < 6; a++) { float q = a * 1.047f; hollow += R.Near(x + 3.2f * MathF.Cos(q), z + 3.2f * MathF.Sin(q)) - h; } hollow /= 6; float patch = n.Fbm(x / 31, z / 31, 4) * 0.5f + 0.5f, fine = n.Fbm(x / 6, z / 6, 3) * 0.5f + 0.5f, dv = MathF.Sqrt((r - vent.r) * (r - vent.r) + (z - vent.f) * (z - vent.f)), dw = MathF.Sqrt((r - win.r) * (r - win.r) + (z - win.f) * (z - win.f));
                float frost = Ease(0.62f - 0.4f * c.Frost, 0.86f - 0.3f * c.Frost, patch + 0.25f * (fine - 0.5f) + 0.5f * Clamp01(hollow * 1.4f)) * (1 - Ease(0.45f, 0.9f, s)); frost = Math.Max(frost, Ease(64, 22, dv) * 0.9f * (1 - Ease(0.7f, 1.1f, s))); float clear = Ease(0.44f, 0.60f, n.Fbm(x / 47 + 9, z / 47, 3) * 0.5f + 0.5f) * (1 - Ease(0.18f, 0.5f, s)); float rubble = Ease(0.30f, 0.75f, s + 0.35f * (fine - 0.5f)) * Ease(0.45f, 0.62f, n.Fbm(x / 23 + 4, z / 23 + 4, 3) * 0.5f + 0.5f);
                float warm = Ease(78, 24, dv + 14 * (fine - 0.5f)), life = warm * Ease(0.16f, 0.60f, hollow + 0.30f * (patch - 0.5f)) * Ease(6, 11, dv); life = Math.Max(life, 0.80f * Ease(2.6f, 0.4f, MathF.Abs(dw - 22.2f) + 3.4f * (fine - 0.35f))); if (hollow > 0.45f) life = Math.Max(life, 0.42f * Ease(0.60f, 0.78f, patch));
                foreach (var (qx, qz) in pools) { float q = MathF.Sqrt((x - qx) * (x - qx) + (z - qz) * (z - qz)); if (q < 9) life = Math.Max(life, Ease(6.4f, 3.2f, q + 3.4f * (fine - 0.5f))); }
                if (dw < 23) { float w = 1 - Ease(19.5f, 22.5f, dw + 1.2f * (fine - 0.5f)); frost *= 1 - w; rubble *= 1 - w; life *= 1 - w; clear = Math.Max(clear, w); }
                int k = (j * CN + i) * 4; R.Cover[k] = (byte)(255 * Clamp01(life)); R.Cover[k + 1] = (byte)(255 * Clamp01(clear)); R.Cover[k + 2] = (byte)(255 * Clamp01(frost)); R.Cover[k + 3] = (byte)(255 * Clamp01(rubble));
            } });
        foreach (var t in R.Paths) for (int s = 0; s < t.Count; s++) for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int i = (int)(t.X[s] + Wing) + a, j = (int)(t.Z[s] + Wing) + b; if (i < 0 || j < 0 || i >= CN || j >= CN) continue; int k = (j * CN + i) * 4; float w = 1 - MathF.Sqrt(a * a + b * b) / 2.8f; if (w <= 0) continue; R.Cover[k + 2] = (byte)Math.Max(R.Cover[k + 2], 190 * w); R.Cover[k + 3] = (byte)(R.Cover[k + 3] * (1 - w)); }
    }
}

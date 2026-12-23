namespace Ascension.Core.Land;

/// <summary>A way through the ground, or a stream: places in metres, a height at each, and how wide it is.</summary>
public sealed class Trail
{
    public string Name = ""; public readonly List<float> X = new(), Z = new(), Y = new(), S = new(); public float Wide = 1.6f, Soft = 5f;
    public int Count => X.Count; public float Length => S.Count > 0 ? S[^1] : 0;
    /// <summary>A smooth line through a few points, one sample a metre.</summary>
    public static Trail Through(string name, float wide, float soft, params (float X, float Z)[] p)
    {
        var t = new Trail { Name = name, Wide = wide, Soft = soft };
        for (int i = 0; i < p.Length - 1; i++)
        {
            var a = p[Math.Max(i - 1, 0)]; var b = p[i]; var c = p[i + 1]; var d = p[Math.Min(i + 2, p.Length - 1)]; int n = Math.Max(2, (int)MathF.Ceiling(MathF.Sqrt((c.X - b.X) * (c.X - b.X) + (c.Z - b.Z) * (c.Z - b.Z))));
            for (int k = 0; k < n; k++) { float u = k / (float)n; t.Add(Cr(a.X, b.X, c.X, d.X, u), Cr(a.Z, b.Z, c.Z, d.Z, u)); }
        }
        t.Add(p[^1].X, p[^1].Z); return t;
    }
    static float Cr(float a, float b, float c, float d, float t) => 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    void Add(float x, float z) { S.Add(X.Count == 0 ? 0 : S[^1] + MathF.Sqrt((x - X[^1]) * (x - X[^1]) + (z - Z[^1]) * (z - Z[^1]))); X.Add(x); Z.Add(z); Y.Add(0); }
    /// <summary>The place this far along it.</summary>
    public (float X, float Y, float Z) At(float s) { if (Count == 0) return default; int i = S.BinarySearch(s); if (i < 0) i = ~i - 1; i = Math.Clamp(i, 0, Math.Max(0, Count - 2)); if (Count == 1) return (X[0], Y[0], Z[0]); float t = Math.Clamp((s - S[i]) / Math.Max(1e-4f, S[i + 1] - S[i]), 0, 1); return (X[i] + (X[i + 1] - X[i]) * t, Y[i] + (Y[i + 1] - Y[i]) * t, Z[i] + (Z[i + 1] - Z[i]) * t); }
}

/// <summary>Something that stands in the land and draws the eye, or a thing placed with care: what, where, how it is turned and how big.</summary>
public sealed record Mark(string What, float X, float Y, float Z, float Yaw = 0, float Size = 1, int Seed = 0);

/// <summary>
/// The ground of one landing site. The middle kilometre is known to half a metre; beyond it a coarser map runs to the horizon.
/// Metres, Y up. The lander stands at the origin with its nose to -Z and its ramp to +Z.
/// </summary>
public sealed class Relief
{
    public const int N = 2048, M = N + 1, FN = 1024, FM = FN + 1, CN = 1024; public const float Cell = 0.5f, Wing = N * Cell / 2, FCell = 16f, FWing = FN * FCell / 2, CCell = 1f;
    /// <summary>Where the near map hands over to the far one, in metres from the middle.</summary>
    public const float EdgeIn = 470, EdgeOut = 508;
    public readonly float[] H = new float[M * M], F = new float[FM * FM];
    /// <summary>What lies on the ground, one square metre a cell: life, wet, sand, bare rock (0 to 255 each).</summary>
    public readonly byte[] Cover = new byte[CN * CN * 4];
    /// <summary>Still water: height of its surface, or below -900 where there is none. Same cells as Cover, but at the half-metre of H.</summary>
    public readonly float[] Water = new float[M * M];
    /// <summary>What stands in the hollows is not water but running rock; and the line the river of it takes, when there is one.</summary>
    public bool Fire; public (float X, float Z)[] River = Array.Empty<(float, float)>();
    /// <summary>Where stone has settled out of warm water: the pale rims of the pools. One square metre a cell.</summary>
    public readonly byte[] Crust = new byte[CN * CN];
    public readonly List<Trail> Paths = new(); public Trail? Stream; public readonly List<Mark> Marks = new();
    /// <summary>Middle height of the sea, or -1000 where there is none; and how far the tide moves it either way.</summary>
    public float Sea = -1000, Tide;
    /// <summary>Way to the star, flattened to the ground, and its height in radians.</summary>
    public float SunX, SunZ = 1, SunUp = 0.24f;
    /// <summary>A great world hanging in the sky: way to it, its height and half its width in radians. No width, no world.</summary>
    public float GlobeX, GlobeZ = 1, GlobeUp, GlobeWide;

    public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    public static float Ease(float a, float b, float x) { x = Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    public static float Mix(float a, float b, float t) => a + (b - a) * t;
    /// <summary>The larger of two, with a rounded join k metres wide.</summary>
    public static float Max(float a, float b, float k) { float h = Clamp01(0.5f + 0.5f * (a - b) / k); return b + (a - b) * h + k * h * (1 - h); }
    public static float Min(float a, float b, float k) => -Max(-a, -b, k);

    static float Tap(float[] m, int w, float cell, float half, float x, float z)
    {
        float u = Math.Clamp((x + half) / cell, 0, w - 1.001f), v = Math.Clamp((z + half) / cell, 0, w - 1.001f); int i = (int)u, j = (int)v; float a = u - i, b = v - j; int o = j * w + i;
        return (m[o] * (1 - a) + m[o + 1] * a) * (1 - b) + (m[o + w] * (1 - a) + m[o + w + 1] * a) * b;
    }
    public float Near(float x, float z) => Tap(H, M, Cell, Wing, x, z);
    public float Far(float x, float z) => Tap(F, FM, FCell, FWing, x, z);
    /// <summary>Height of the ground anywhere, as it is drawn.</summary>
    public float Height(float x, float z) { float e = Ease(EdgeIn, EdgeOut, Math.Max(Math.Abs(x), Math.Abs(z))); return e <= 0 ? Near(x, z) : e >= 1 ? Far(x, z) : Mix(Near(x, z), Far(x, z), e); }
    /// <summary>Slope of the ground, metres up for each metre along, east and south.</summary>
    public (float X, float Z) Grade(float x, float z, float reach = 0.75f) => ((Height(x + reach, z) - Height(x - reach, z)) / (2 * reach), (Height(x, z + reach) - Height(x, z - reach)) / (2 * reach));
    public float Covered(int layer, float x, float z) { int i = Math.Clamp((int)((x + Wing) / CCell), 0, CN - 1), j = Math.Clamp((int)((z + Wing) / CCell), 0, CN - 1); return Cover[(j * CN + i) * 4 + layer] / 255f; }
    /// <summary>Surface of still water here, or null.</summary>
    public float? Pool(float x, float z) { int i = (int)((x + Wing) / Cell + 0.5f), j = (int)((z + Wing) / Cell + 0.5f); if (i < 0 || j < 0 || i >= M || j >= M) return null; float w = Water[j * M + i]; return w > -900 ? w : null; }

    // ------------------------------------------------ making
    public static void Rows(int n, Action<int> f) => Parallel.For(0, n, f);
    /// <summary>Fill both maps from one description. The last number handed over is the size of the smallest thing worth drawing.</summary>
    public void Fill(Func<float, float, float, float> height)
    {
        Rows(M, j => { float z = j * Cell - Wing; for (int i = 0; i < M; i++) H[j * M + i] = height(i * Cell - Wing, z, Cell); });
        Rows(FM, j => { float z = j * FCell - FWing; for (int i = 0; i < FM; i++) F[j * FM + i] = height(i * FCell - FWing, z, FCell); });
        Array.Fill(Water, -1000f);
    }

    /// <summary>
    /// Rain. Drops run down the near map, take soil from the steep places and leave it on the flat. guard (0 to 1) says how much each square metre may change.
    /// Returns how much water passed over each square metre.
    /// </summary>
    public float[] Wear(int drops, ulong seed, Func<float, float, float> guard, float bite = 0.30f, float drop = 0.28f, float carry = 5f, float inertia = 0.08f, int life = 56)
    {
        const int W = N / 2 + 1; const float C = Cell * 2; var e = new float[W * W]; var was = new float[W * W]; var flow = new float[W * W]; var g = new float[W * W];
        Rows(W, j => { for (int i = 0; i < W; i++) { was[j * W + i] = e[j * W + i] = H[j * 2 * M + i * 2]; g[j * W + i] = Clamp01(guard(i * C - Wing, j * C - Wing)); } });
        var r = new Rng(seed); const int R = 2; var brush = new List<(int dx, int dz, float w)>(); float bw = 0; for (int b = -R; b <= R; b++) for (int a = -R; a <= R; a++) { float w = Math.Max(0, R + 0.5f - MathF.Sqrt(a * a + b * b)); if (w > 0) { brush.Add((a, b, w)); bw += w; } }
        for (int n = 0; n < drops; n++)
        {
            float x = (float)r.Range(R + 1, W - R - 3), z = (float)r.Range(R + 1, W - R - 3), dx = 0, dz = 0, v = 1, water = 1, load = 0;
            for (int s = 0; s < life; s++)
            {
                int i = (int)x, j = (int)z, o = j * W + i; float a = x - i, b = z - j, h00 = e[o], h10 = e[o + 1], h01 = e[o + W], h11 = e[o + W + 1];
                float gx = (h10 - h00) * (1 - b) + (h11 - h01) * b, gz = (h01 - h00) * (1 - a) + (h11 - h10) * a, h = h00 * (1 - a) * (1 - b) + h10 * a * (1 - b) + h01 * (1 - a) * b + h11 * a * b;
                dx = dx * inertia - gx * (1 - inertia); dz = dz * inertia - gz * (1 - inertia); float l = MathF.Sqrt(dx * dx + dz * dz); if (l < 1e-5f) break; dx /= l; dz /= l; float nx = x + dx, nz = z + dz; if (nx < R + 1 || nz < R + 1 || nx > W - R - 3 || nz > W - R - 3) break;
                int ni = (int)nx, nj = (int)nz, no = nj * W + ni; float na = nx - ni, nb = nz - nj, nh = e[no] * (1 - na) * (1 - nb) + e[no + 1] * na * (1 - nb) + e[no + W] * (1 - na) * nb + e[no + W + 1] * na * nb, dh = nh - h; flow[o] += water;
                if (Sea > -900 && nh < Sea - 0.5f) break;
                float can = Math.Max(-dh, 0.012f) * v * water * carry;
                if (load > can || dh > 0) { float put = dh > 0 ? Math.Min(dh, load) : (load - can) * drop; load -= put; put *= g[o]; e[o] += put * (1 - a) * (1 - b); e[o + 1] += put * a * (1 - b); e[o + W] += put * (1 - a) * b; e[o + W + 1] += put * a * b; }
                else { float take = Math.Min((can - load) * bite, -dh) * g[o]; foreach (var (p, q, w) in brush) e[o + q * W + p] -= take * w / bw; load += take; }
                v = MathF.Sqrt(Math.Max(0, v * v - dh * 3f)); water *= 0.985f; x = nx; z = nz;
            }
        }
        // lay the change back over the finer map, smoothly
        Rows(M, j => { for (int i = 0; i < M; i++) { int a = Math.Min(i / 2, W - 2), b = Math.Min(j / 2, W - 2), o = b * W + a; float u = i * 0.5f - a, w = j * 0.5f - b; float D(int k) => e[k] - was[k]; H[j * M + i] += (D(o) * (1 - u) + D(o + 1) * u) * (1 - w) + (D(o + W) * (1 - u) + D(o + W + 1) * u) * w; } });
        return flow;
    }

    /// <summary>Bend the ground to a way that can be walked: heights along it are smoothed, no steeper than the limit, and the land runs down to meet it.</summary>
    public void Lay(Trail t, float steepest, Func<float, float, float>? rise = null, float pull = 1f, bool keep = false)
    {
        int n = t.Count; var y = new float[n]; for (int i = 0; i < n; i++) y[i] = rise != null ? rise(t.S[i], Near(t.X[i], t.Z[i])) : Near(t.X[i], t.Z[i]);
        for (int k = 0; k < 60; k++) { var o = (float[])y.Clone(); for (int i = 1; i < n - 1; i++) o[i] = (y[i - 1] + 2 * y[i] + y[i + 1]) / 4; y = o; }
        for (int k = 0; k < 40; k++) for (int i = 1; i < n; i++) { float d = t.S[i] - t.S[i - 1], most = steepest * d, e = y[i] - y[i - 1]; if (Math.Abs(e) > most) { float f = (Math.Abs(e) - most) * 0.5f * Math.Sign(e); y[i - 1] += f; y[i] -= f; } }
        for (int i = 0; i < n; i++) t.Y[i] = y[i]; if (keep) return;
        float reach = t.Wide + t.Soft; var near = new Dictionary<int, (float d, float y)>();
        for (int s = 0; s < n - 1; s++)
        {
            float ax = t.X[s], az = t.Z[s], ux = t.X[s + 1] - ax, uz = t.Z[s + 1] - az, ll = Math.Max(1e-6f, ux * ux + uz * uz);
            int i0 = Math.Max(0, (int)((Math.Min(ax, ax + ux) - reach + Wing) / Cell)), i1 = Math.Min(N, (int)((Math.Max(ax, ax + ux) + reach + Wing) / Cell) + 1), j0 = Math.Max(0, (int)((Math.Min(az, az + uz) - reach + Wing) / Cell)), j1 = Math.Min(N, (int)((Math.Max(az, az + uz) + reach + Wing) / Cell) + 1);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float px = i * Cell - Wing - ax, pz = j * Cell - Wing - az, q = Clamp01((px * ux + pz * uz) / ll), dx = px - ux * q, dz = pz - uz * q, d = dx * dx + dz * dz; if (d > reach * reach) continue; int k = j * M + i; if (!near.TryGetValue(k, out var had) || d < had.d) near[k] = (d, y[s] + (y[s + 1] - y[s]) * q); }
        }
        foreach (var (k, v) in near) { float w = 1 - Ease(t.Wide * 0.55f, reach, MathF.Sqrt(v.d)); H[k] = Mix(H[k], v.y, w * pull); }
    }

    /// <summary>Level a round piece of ground, and let the land run down or up to it.</summary>
    public void Level(float x, float z, float flat, float soft, float? to = null, float pull = 1)
    {
        float y = 0; int n = 0; if (to is { } t) y = t; else { for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) { y += Near(x + a * flat / 5, z + b * flat / 5); n++; } y /= n; } int i0 = Math.Max(0, (int)((x - soft + Wing) / Cell)), i1 = Math.Min(N, (int)((x + soft + Wing) / Cell) + 1), j0 = Math.Max(0, (int)((z - soft + Wing) / Cell)), j1 = Math.Min(N, (int)((z + soft + Wing) / Cell) + 1);
        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float dx = i * Cell - Wing - x, dz = j * Cell - Wing - z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < soft) H[j * M + i] = Mix(H[j * M + i], y, (1 - Ease(flat, soft, d)) * pull); }
    }

    /// <summary>Slopes of the near ground: metres of fall for each metre along.</summary>
    public float[] Steep(int step = 2)
    {
        var s = new float[M * M]; Rows(M, j => { for (int i = 0; i < M; i++) { int a = Math.Max(i - step, 0), b = Math.Min(i + step, N), c = Math.Max(j - step, 0), d = Math.Min(j + step, N); float x = (H[j * M + b] - H[j * M + a]) / ((b - a) * Cell), z = (H[d * M + i] - H[c * M + i]) / ((d - c) * Cell); s[j * M + i] = MathF.Sqrt(x * x + z * z); } }); return s;
    }

    /// <summary>How high the land stands towards the star, seen from every place: the star shows where it is higher than this. In radians, for each square metre (near) and each far cell.</summary>
    public (float[] near, float[] far) Skyline()
    {
        var far = new float[FM * FM]; float L = MathF.Sqrt(SunX * SunX + SunZ * SunZ), sx = SunX / L, sz = SunZ / L;
        Rows(FM, j => { for (int i = 0; i < FM; i++) { float x = i * FCell - FWing, z = j * FCell - FWing, y = F[j * FM + i], best = -1; for (float d = FCell; d < 5200; d *= 1.09f) { float t = (Far(x + sx * d, z + sz * d) - y - d * d / 23_600_000f) / d; if (t > best) best = t; if (best > 1.2f) break; } far[j * FM + i] = MathF.Atan(best); } });
        const int W = CN; var near = new float[W * W]; Rows(W, j => { for (int i = 0; i < W; i++) { float x = i * CCell - Wing + 0.5f, z = j * CCell - Wing + 0.5f, y = Near(x, z) + 0.12f, best = -1; for (float d = 1.2f; d < 5200; d = d * 1.07f + 0.3f) { float t = (Height(x + sx * d, z + sz * d) - y) / d; if (t > best) best = t; if (best > 1.2f) break; } near[j * W + i] = MathF.Atan(best); } });
        return (near, far);
    }

    /// <summary>How much of the open sky each square metre sees, 0 to 1.</summary>
    public float[] Openness()
    {
        const int W = CN; var o = new float[W * W]; const int A = 12; var dx = new float[A]; var dz = new float[A]; for (int k = 0; k < A; k++) { double a = (k + 0.5) * Math.PI * 2 / A; dx[k] = (float)Math.Cos(a); dz[k] = (float)Math.Sin(a); }
        Rows(W, j => { for (int i = 0; i < W; i++) { float x = i * CCell - Wing + 0.5f, z = j * CCell - Wing + 0.5f, y = Near(x, z) + 0.2f, s = 0; for (int k = 0; k < A; k++) { float best = 0; for (float d = 1.5f; d < 90; d *= 1.45f) { float t = (Height(x + dx[k] * d, z + dz[k] * d) - y) / d; if (t > best) best = t; } s += 1 / (1 + best * best); } o[j * W + i] = s / A; } }); return o;
    }
}

using Ascension.Core.Land;

namespace Ascension.Core.Survey;

/// <summary>
/// A place as the table shows it: a round piece of the very ground he would walk on, small enough to stand on the table. The craft stands in the middle, at 0, 0.
/// The finds are where they really are and the dangers lie round them. Distances are metres on the ground.
/// </summary>
public sealed class GroundPlan
{
    public const int N = 193;
    public sealed class Spot { public Find Find = new(); public float X, Z, Dug; public bool Seen; }
    /// <summary>One danger and how it stands at this moment. Heat is how hard it strikes now, Warn how near the next blow is, both 0 to 1.</summary>
    public sealed class Peril { public Hazard Kind; public float X, Z, Round, VX, VZ, Swell, Every, Clock, Heat, Warn, Look, Rest; public bool Known; }
    public int Site; public WorldKind World; public string Terrain = ""; public float R = 220, Sea = -1000, Tide, Low, High; public float[] Y { get; private set; } = new float[N * N]; public float[] Pool { get; private set; } = new float[N * N]; public byte[] Skin { get; private set; } = new byte[N * N * 4];
    /// <summary>How much of each square is small pools, 0 to 1. They are smaller than the squares of this map, so the table paints them as many little basins.</summary>
    public float[] Basins { get; private set; } = new float[N * N];
    public readonly List<Spot> Spots = new(); public readonly List<Peril> Perils = new(); float[] _cost = new float[N * N];
    /// <summary>The same ground once more, with what stands there today: for the crawler after the scout. At once, because only the ground itself takes time to make.</summary>
    public GroundPlan Again(SiteState s)
    {
        var p = new GroundPlan { Site = Site, World = World, Terrain = Terrain, R = R, Sea = Sea, Tide = Tide, Low = Low, High = High, Y = Y, Pool = Pool, Basins = Basins, Skin = Skin, _cost = _cost }; var g = new Rng(Rng.Mix(s.Seed == 0 ? (ulong)s.Id : s.Seed, "again")); foreach (var f in s.Finds) if (Spots.FirstOrDefault(q => q.Find.Id == f.Id) is { } q) p.Spots.Add(new Spot { Find = f, X = q.X, Z = q.Z, Seen = f.Marked }); foreach (var f in s.Finds) if (p.Spots.All(q => q.Find.Id != f.Id)) p.Stand(f, g); p.Place(s); return p;
    }

    public void Ready() => Ways();
    /// <summary>What each step over the ground costs: steep is slow, too steep and too wet is hardly possible.</summary>
    void Ways() { Each((i, x, z) => { float s = Slope(x, z), c = 1 + 2.4f * s * s; if (s > 1.1f) c = 45; float water = Math.Max(Pool[i], Sea > -900 ? Sea + Tide * 0.2f : -1000) - Y[i]; if (water > 0.4f) c = Math.Max(c, water > 1.6f ? 60 : 8); _cost[i] = c; }); }
    /// <summary>A way from one place to another that a crawler can take, the last corner exactly there.</summary>
    public List<(float X, float Z)> Find(float x0, float z0, float x1, float z1)
    {
        int At(float x, float z) => Math.Clamp((int)MathF.Round((z / R + 1) * 0.5f * (N - 1)), 1, N - 2) * N + Math.Clamp((int)MathF.Round((x / R + 1) * 0.5f * (N - 1)), 1, N - 2); int a = At(x0, z0), b = At(x1, z1), bi = b % N, bj = b / N; var best = new float[N * N]; Array.Fill(best, float.MaxValue); var from = new int[N * N]; Array.Fill(from, -1); var q = new PriorityQueue<int, float>(); best[a] = 0; q.Enqueue(a, 0); float e = R * 2 / (N - 1);
        while (q.TryDequeue(out int k, out _)) { if (k == b) break; int i = k % N, j = k / N; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) { if (u == 0 && v == 0) continue; int p = i + u, w = j + v; if (p < 1 || w < 1 || p >= N - 1 || w >= N - 1) continue; int m = w * N + p; float g = best[k] + (u != 0 && v != 0 ? 1.4142f : 1) * (_cost[k] + _cost[m]) * 0.5f; if (g >= best[m]) continue; best[m] = g; from[m] = k; q.Enqueue(m, g + MathF.Sqrt((p - bi) * (p - bi) + (w - bj) * (w - bj))); } }
        var l = new List<(float X, float Z)>(); for (int k = b; k >= 0 && k != a; k = from[k]) l.Add(((k % N / (N - 1f) * 2 - 1) * R, (k / N / (N - 1f) * 2 - 1) * R)); l.Reverse(); if (l.Count > 0) l.RemoveAt(l.Count - 1); for (int pass = 0; pass < 3; pass++) for (int i = 1; i < l.Count - 1; i++) l[i] = ((l[i - 1].X + 2 * l[i].X + l[i + 1].X) / 4, (l[i - 1].Z + 2 * l[i].Z + l[i + 1].Z) / 4); l.Add((x1, z1)); return l;
    }

    /// <summary>
    /// Make it from a site. Takes a second or two, and touches nothing but what it returns: meant for another thread, with a copy of the site.
    /// On the living world this is the ground of src/Core/Land itself. The other two worlds have no ground of their own yet, so theirs is made here, in the same spirit.
    /// </summary>
    public static GroundPlan Make(SiteState s, SurveyData sd, LandData ld)
    {
        var o = new LandingOrder { Site = s, How = How.OnFoot }; var p = new GroundPlan { Site = s.Id, World = o.World, Terrain = s.Terrain }; var g = new Rng(Rng.Mix(o.GroundSeed, "plan"));
        if (o.World == WorldKind.Living)
        {
            var r = Ground.Make(o.GroundSeed, o.World, s.Terrain); p.Sea = r.Sea; p.Tide = r.Tide; var (finds, _) = LandFinds.Place(r, o, ld, sd); foreach (var f in finds) if (!f.Extra) p.Spots.Add(new Spot { Find = f.Find, X = f.X, Z = f.Z, Seen = f.Find.Marked });
            float far = p.Spots.Count > 0 ? p.Spots.Max(q => MathF.Sqrt(q.X * q.X + q.Z * q.Z)) : 190; p.R = Math.Clamp(far * 1.16f + 12, 150, 380); p.Each((i, x, z) => { p.Y[i] = r.Near(x, z); p.Pool[i] = r.Pool(x, z) ?? -1000; for (int c = 0; c < 4; c++) p.Skin[i * 4 + c] = (byte)(255 * Relief.Clamp01(r.Covered(c, x, z))); int wet = 0; float e = p.R * 2 / (N - 1); for (int b = 0; b < 4; b++) for (int a = 0; a < 4; a++) if (r.Pool(x + (a - 1.5f) * 0.40f * e, z + (b - 1.5f) * 0.40f * e) != null) wet++; p.Basins[i] = wet / 16f; }); p.Settle(); Soften(p.Basins);
        }
        else { p.R = 230; p.Sculpt(o.GroundSeed); }
        p.Shores(); p.Low = 1e9f; p.High = -1e9f; p.Each((i, x, z) => { if (x * x + z * z <= p.R * p.R) { p.Low = Math.Min(p.Low, p.Y[i]); p.High = Math.Max(p.High, p.Y[i]); } }); foreach (var f in s.Finds.OrderBy(f => f.Value)) if (p.Spots.All(q => q.Find.Id != f.Id)) p.Stand(f, g); p.Place(s); p.Ways(); return p;
    }
    /// <summary>Single stones and heads of reef are smaller than this map can draw, and would stand there as squares: each height becomes the middle one of the nine round it.</summary>
    void Settle() { var was = (float[])Y.Clone(); Span<float> v = stackalloc float[9]; for (int j = 1; j < N - 1; j++) for (int i = 1; i < N - 1; i++) { int c = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) v[c++] = was[(j + b) * N + i + a]; v.Sort(); Y[j * N + i] = v[4]; } }
    static void Soften(float[] m) { var was = (float[])m.Clone(); for (int j = 1; j < N - 1; j++) for (int i = 1; i < N - 1; i++) { int k = j * N + i; m[k] = (was[k] * 2 + was[k - 1] + was[k + 1] + was[k - N] + was[k + N]) / 6; } }
    /// <summary>The level of a pool is carried one step past its edge, so that its shore is drawn where water and ground meet and not along the squares of the map.</summary>
    void Shores() { var was = (float[])Pool.Clone(); for (int j = 1; j < N - 1; j++) for (int i = 1; i < N - 1; i++) { int k = j * N + i; if (was[k] > -900) continue; float best = -1000; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { float v = was[(j + b) * N + i + a]; if (v > -900 && v <= Y[k] + 0.01f) best = Math.Max(best, v); } Pool[k] = best; } }
    void Each(Action<int, float, float> f) { for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) f(j * N + i, (i / (N - 1f) * 2 - 1) * R, (j / (N - 1f) * 2 - 1) * R); }

    /// <summary>A spot for a find that has none: the better it is, the farther off, on ground where something can stand.</summary>
    void Stand(Find f, Rng g)
    {
        float bx = 0, bz = 0, best = 1e9f; for (int t = 0; t < 90; t++)
        {
            double w = g.Range(0, Math.PI * 2); float d = R * (float)Math.Clamp(0.30 + 0.52 * f.Value + g.Range(-0.12, 0.12), 0.26, 0.86), x = (float)Math.Cos(w) * d, z = (float)Math.Sin(w) * d, bad = Math.Max(0, Slope(x, z) - 0.35f) * 3; bool wet = Math.Max(Tap(Pool, x, z), Sea) > Height(x, z) + 0.2f; if (wet != (f.Form == Form.Swimmer)) bad += f.Form == Form.Swimmer ? 0.6f : 3;
            foreach (var q in Spots) bad += Math.Max(0, 0.26f - Dist(q.X, q.Z, x, z) / R) * 8; if (bad < best) { best = bad; bx = x; bz = z; } if (best < 0.02f) break;
        }
        Spots.Add(new Spot { Find = f, X = bx, Z = bz, Seen = f.Marked });
    }

    /// <summary>Ice and ember ground. Skin holds, for ice: open cracks, rust along the seams, snow, bare rock ice; for ember: what glows, sulphur, ash, bare rock.</summary>
    void Sculpt(ulong seed)
    {
        var n = new LandNoise(seed); var g = new Rng(Rng.Mix(seed, "sculpt")); float turn = (float)g.Range(0, 6.28), ca = MathF.Cos(turn), sa = MathF.Sin(turn); var hills = Enumerable.Range(0, 9).Select(_ => { double w = g.Range(0, 6.28), d = R * g.Range(0.30, 0.95); return (X: (float)(Math.Cos(w) * d), Z: (float)(Math.Sin(w) * d), S: (float)g.Range(0.7, 1.5)); }).ToArray(); bool ice = World == WorldKind.Ice; float E(float a, float b, float v) => Relief.Ease(a, b, v);
        Each((i, x, z) =>
        {
            float open = E(16, 52, MathF.Sqrt(x * x + z * z)), wx = 14 * n.Fbm(x / 60, z / 60, 3), wz = 14 * n.Fbm(x / 60 + 31, z / 60 + 7, 3), h = 9 * n.Fbm(x / 170 + 3, z / 170, 4), a = 0, b = 0, c, d, pool = -1000, fine = n.Fbm(x / 9, z / 9, 3), u = x * ca + z * sa, v = z * ca - x * sa; void Holes(float tall, float wide, float deep) { foreach (var q in hills) { float e = Dist(q.X, q.Z, x + wx * 0.4f, z + wz * 0.4f) / (wide * q.S); h += tall * q.S * MathF.Exp(-e * e) - deep * q.S * MathF.Exp(-e * e * 7); a = Math.Max(a, MathF.Exp(-e * e * 12)); b = Math.Max(b, MathF.Exp(-e * e * 1.6f)); } }
            if (ice)
            {
                var cell = n.Cells((x + wx) / 62, (z + wz) / 62); float seam = 1 - E(0.015f, 0.10f, cell.Edge), plate = (n.Unit(cell.I, cell.J, 3) - 0.5f) * 9 * E(0.02f, 0.14f, cell.Edge); b = seam * (0.5f + 0.5f * n.At(x / 23, z / 23)) * 1.3f; h += plate;
                switch (Terrain)
                {
                    case "pressure_ridge": h += seam * (9 + 11 * (n.At(x / 40, z / 40) * 0.5f + 0.5f)); break;
                    case "blue_crevasse": { float q = MathF.Abs(MathF.Sin((u + 26 * n.Fbm(x / 130, z / 130, 3)) / 27)); a = (1 - E(0.05f, 0.30f, q)) * E(-0.35f, 0.05f, n.At(v / 90 + 5, u / 200)); h -= 26 * a; break; }
                    case "brine_pool": { float q = n.Fbm(x / 74 + 9, z / 74, 3); h -= 7 * E(0.05f, 0.42f, q); if (q > 0.16f) pool = -2.6f; b = Math.Max(b, E(-0.05f, 0.2f, q) * 0.8f); h += seam * 3; break; }
                    case "plume_field": Holes(13, 24, 12); h -= seam * 3; break;
                    case "polar_shadow": h += 40 * n.Worn(x / 210 + 2, z / 210, 6) * E(0.2f, 0.9f, MathF.Sqrt(x * x + z * z) / R) - seam * 2; break;
                    default: h += (n.Unit(cell.I, cell.J, 5) - 0.5f) * 0.34f * (x - (cell.X * 62 - wx)) + (n.Unit(cell.I, cell.J, 6) - 0.5f) * 0.34f * (z - (cell.Y * 62 - wz)) - seam * 9; a = seam; break;
                }
                h = h * open + 0.35f * fine; c = Relief.Clamp01(0.75f + 0.5f * fine - 0.6f * a); d = Relief.Clamp01(Math.Abs(h) / 40);
            }
            else
            {
                float vein = 1 - E(0.02f, 0.11f, MathF.Abs(n.Fbm(x / 88 + 4, z / 88 + 9, 3))); c = 0.6f + 0.5f * fine; switch (Terrain)
                {
                    case "salt_pan": { var q = n.Cells((x + wx * 0.3f) / 21, (z + wz * 0.3f) / 21); h = h * 0.25f + 1.5f * (1 - E(0.02f, 0.10f, q.Edge)) + 30 * E(0.62f, 1.05f, MathF.Sqrt(x * x + z * z) / R + 0.18f * n.At(x / 70, z / 70)); c = 1.1f; b = 0.15f; break; }
                    case "ash_plain": h += 9 * n.Ridge(u / 74, v / 230, 3) + 3 * n.Ridge(u / 26, v / 90 + 6, 2); c = 0.95f; break;
                    case "lava_tube": { float q = MathF.Abs(v + 58 * n.Fbm(u / 150, 2.3f, 3)) / 22; float t = 1 - E(0.45f, 1.0f, q); float roof = E(-0.10f, 0.22f, n.At(u / 34, 8.8f)); h += 5 * MathF.Exp(-q * q * 0.35f) - 17 * t * roof; a = t * roof * (1 - E(0.1f, 0.55f, q)); break; }
                    case "acid_shore": { float q = (u + 40 * n.Fbm(x / 120, z / 120, 4)) / R; h += 16 * E(-0.1f, 0.9f, q) - 9 * E(0.05f, -0.5f, q); if (q < 0.02f) pool = -2.2f; b = 1 - E(0.02f, 0.20f, MathF.Abs(q)); break; }
                    case "twilight_ridge": { float q = (v + 44 * n.Fbm(u / 130, 5.1f, 4)) / 52 - 0.9f; h += 44 * MathF.Exp(-q * q) * (0.62f + 0.5f * n.Ridge(x / 90, z / 90, 4)); a = vein * E(0.5f, 1.6f, MathF.Abs(q)) * 0.9f; break; }
                    case "vent_field": Holes(15, 21, 15); a = Math.Max(a, vein * 0.7f); b *= 0.9f; break;
                    default: { float t = (h + 16 * n.Fbm(x / 95 + 20, z / 95, 4)) / 5.5f, k = MathF.Floor(t); h = (k + E(0.55f, 0.95f, t - k)) * 5.5f; c = 0.35f; b = 0.25f * vein; break; }
                }
                if (Terrain is "ash_plain" or "glass_desert") a = vein * 0.6f; h = h * open + 0.4f * fine; h -= 2.2f * a * open; a *= open; d = Relief.Clamp01(1 - c);
            }
            Y[i] = h; Pool[i] = pool > h - 0.02f && pool > -900 ? pool : -1000; Skin[i * 4] = (byte)(255 * Relief.Clamp01(a)); Skin[i * 4 + 1] = (byte)(255 * Relief.Clamp01(b)); Skin[i * 4 + 2] = (byte)(255 * Relief.Clamp01(c)); Skin[i * 4 + 3] = (byte)(255 * Relief.Clamp01(d));
        });
    }

    /// <summary>The dangers of the site, each lying where it guards something.</summary>
    void Place(SiteState s)
    {
        var g = new Rng(Rng.Mix(s.Seed == 0 ? (ulong)s.Id * 7919UL + 1 : s.Seed, "perils")); int n = 0; foreach (var h in s.Hazards)
        {
            var q = new Peril { Kind = h.Kind, Known = s.Met.Contains(h.Kind), Swell = (float)s.Swells.GetValueOrDefault(h.Kind, 0.5), Every = (float)g.Range(9.5, 13.5), Clock = (float)g.Range(0, 8) };
            q.Round = R * h.Kind switch { Hazard.Storm => 0.24f, Hazard.Animals => 0.19f, Hazard.Cold => 0.20f, Hazard.Dust => 0.22f, Hazard.Toxins => 0.16f, Hazard.Vents => 0.15f, Hazard.ThinIce => 0.15f, Hazard.Quakes => 0.18f, _ => 0.17f };
            float x = 0, z = 0; for (int t = 0; t < 40; t++)
            {
                var a = Spots.Count > 0 ? Spots[(n + g.Int(0, Spots.Count)) % Spots.Count] : null; float k = (float)g.Range(0.62, 1.02); if (a != null) { x = a.X * k + (float)g.Range(-0.5, 0.5) * q.Round; z = a.Z * k + (float)g.Range(-0.5, 0.5) * q.Round; } else { double w = g.Range(0, Math.PI * 2); x = (float)Math.Cos(w) * R * 0.55f; z = (float)Math.Sin(w) * R * 0.55f; }
                float d = MathF.Sqrt(x * x + z * z); if (d < q.Round + R * 0.09f || d > R * 0.86f) continue; if (Perils.All(v => Dist(v.X, v.Z, x, z) > (v.Round + q.Round) * 0.75f)) break;
            }
            q.X = x; q.Z = z; if (h.Kind == Hazard.Storm) { double w = g.Range(0, Math.PI * 2); q.VX = (float)Math.Cos(w) * R * 0.030f; q.VZ = (float)Math.Sin(w) * R * 0.030f; } Perils.Add(q); n++;
        }
    }

    public static float Dist(float a, float b, float c, float d) => MathF.Sqrt((a - c) * (a - c) + (b - d) * (b - d));
    float Tap(float[] m, float x, float z) { float u = Math.Clamp((x / R + 1) * 0.5f * (N - 1), 0, N - 1.001f), v = Math.Clamp((z / R + 1) * 0.5f * (N - 1), 0, N - 1.001f); int i = (int)u, j = (int)v; float a = u - i, b = v - j; int o = j * N + i; return (m[o] * (1 - a) + m[o + 1] * a) * (1 - b) + (m[o + N] * (1 - a) + m[o + N + 1] * a) * b; }
    public float Height(float x, float z) => Tap(Y, x, z);
    public float Slope(float x, float z) { float e = R * 2 / (N - 1), a = (Height(x + e, z) - Height(x - e, z)) / (2 * e), b = (Height(x, z + e) - Height(x, z - e)) / (2 * e); return MathF.Sqrt(a * a + b * b); }
    public void Keep(ref float x, ref float z, float most) { float d = MathF.Sqrt(x * x + z * z); if (d > R * most) { x *= R * most / d; z *= R * most / d; } }

    /// <summary>The dangers move and swell on their own.</summary>
    public void Stir(float dt, float x, float z, bool hunted)
    {
        foreach (var q in Perils)
        {
            q.Clock += dt; q.Rest = Math.Max(0, q.Rest - dt); float at = q.Clock % q.Every, warn = 2.4f, blow = 1.8f + 1.4f * q.Swell; switch (q.Kind)
            {
                case Hazard.Storm: q.X += q.VX * dt; q.Z += q.VZ * dt; if (q.X * q.X + q.Z * q.Z > R * R * 0.80f && q.X * q.VX + q.Z * q.VZ > 0) { float c = MathF.Cos(2.5f), t = MathF.Sin(2.5f); (q.VX, q.VZ) = (q.VX * c - q.VZ * t, q.VX * t + q.VZ * c); } q.Heat = 0.55f + 0.45f * q.Swell; q.Warn = 0; break;
                case Hazard.Animals:
                    float d = Dist(q.X, q.Z, x, z), v = R * (0.045f + 0.016f * q.Swell); if (hunted && q.Rest <= 0 && d < q.Round * 1.5f && d > 0.1f) { q.X += (x - q.X) / d * v * dt; q.Z += (z - q.Z) / d * v * dt; q.Warn = 1; } else { q.Warn = 0; q.X += MathF.Cos(q.Clock * 0.31f) * v * 0.35f * dt; q.Z += MathF.Sin(q.Clock * 0.23f + 1) * v * 0.35f * dt; } Keep(ref q.X, ref q.Z, 0.88f); q.Heat = q.Rest > 0 ? 0 : 0.6f + 0.4f * q.Swell; break;
                case Hazard.Toxins: case Hazard.Cold: case Hazard.Dust: case Hazard.ThinIce: q.Heat = 0.45f + 0.55f * q.Swell; q.Warn = 0; break;
                default: q.Warn = at > q.Every - warn ? (at - q.Every + warn) / warn : 0; q.Heat = at < blow ? (0.6f + 0.4f * q.Swell) * MathF.Min(1, MathF.Min(at * 4, (blow - at) * 3)) : 0; break;      // vents, quakes and the tide come and go
            }
        }
    }
    /// <summary>How high the water stands now: it comes and goes with the tide, if tides are a danger here.</summary>
    public float SeaNow => Sea < -900 ? Sea : Sea + (Perils.FirstOrDefault(p => p.Kind == Hazard.Tide) is { } t ? Tide * (0.35f + 1.9f * Math.Max(t.Heat, t.Warn * t.Warn * 0.8f)) : 0);
}

/// <summary>The scout: a light flown over the place by hand. Whatever it rests on for a moment is found and marked; dangers show themselves when it crosses them. It can stay up for three quarters of a minute.</summary>
public sealed class ScoutRun
{
    public const float Air = 42; readonly GroundPlan _p; readonly Dictionary<GroundPlan.Spot, float> _look = new(); public float Left { get; private set; } = Air; public float X, Z, VX, VZ; public bool Over { get; private set; }
    /// <summary>How near the light is to something it has not found yet, 0 to 1. And how hard the air shakes it.</summary>
    public float Near { get; private set; } public float Shake { get; private set; }
    public readonly List<int> Marked = new(); public readonly List<Hazard> Met = new(); public readonly Queue<(string What, int Id)> Notes = new(); float _t;
    public float Beam => _p.R * 0.100f;
    public ScoutRun(GroundPlan p) { _p = p; Z = p.R * 0.12f; }
    /// <summary>How long the light has rested on a thing, 0 to 1.</summary>
    public float Looked(GroundPlan.Spot s) => s.Seen ? 1 : _look.GetValueOrDefault(s);
    public bool All => _p.Spots.All(s => s.Seen) && _p.Perils.All(q => q.Known);

    public void Step(float dt, float tx, float tz)
    {
        if (Over) return; _t += dt; Left -= dt; _p.Stir(dt, X, Z, false); _p.Keep(ref tx, ref tz, 0.94f); float most = _p.R * 0.46f, ax = (tx - X) * 7f - VX * 4.6f, az = (tz - Z) * 7f - VZ * 4.6f, a = MathF.Sqrt(ax * ax + az * az), hard = _p.R * 1.7f; if (a > hard) { ax *= hard / a; az *= hard / a; }
        VX += ax * dt; VZ += az * dt; float v = MathF.Sqrt(VX * VX + VZ * VZ); if (v > most) { VX *= most / v; VZ *= most / v; } X += VX * dt; Z += VZ * dt; _p.Keep(ref X, ref Z, 0.94f);
        Near = 0; foreach (var s in _p.Spots)
        {
            if (s.Seen) continue; float d = GroundPlan.Dist(s.X, s.Z, X, Z), k = d < Beam ? 1 : Math.Clamp(1 - (d - Beam) / (Beam * 1.6f), 0, 1); Near = Math.Max(Near, k); float l = _look.GetValueOrDefault(s); if (d < Beam) { l += dt / (s.Find.Deep ? 1.15f : 0.75f); if (l >= 1) { s.Seen = true; Marked.Add(s.Find.Id); Notes.Enqueue(("find", s.Find.Id)); } } else l = Math.Max(0, l - dt * 0.6f); _look[s] = l;
        }
        float shake = 0; foreach (var q in _p.Perils)
        {
            float d = GroundPlan.Dist(q.X, q.Z, X, Z); bool on = d < q.Round * 0.8f + Beam * 0.35f; if (!q.Known) { q.Look = on ? q.Look + dt / 0.55f : Math.Max(0, q.Look - dt * 0.5f); if (q.Look >= 1) { q.Known = true; if (!Met.Contains(q.Kind)) Met.Add(q.Kind); Notes.Enqueue(("danger", (int)q.Kind)); } }
            if (on && q.Heat > 0.2f && q.Kind is Hazard.Storm or Hazard.Vents or Hazard.Dust) shake = Math.Max(shake, q.Heat);
        }
        Shake += (shake - Shake) * Math.Min(1, dt * 6); if (Shake > 0.05f) { Left -= dt * 0.7f * Shake; VX += MathF.Sin(_t * 23) * Shake * _p.R * 1.1f * dt; VZ += MathF.Cos(_t * 19) * Shake * _p.R * 1.1f * dt; } if (Left <= 0 || All) Over = true;
    }
    public LandingResult Result(bool gaveUp) => new() { How = How.Drone, Marked = Marked.ToList(), Met = Met.ToList(), GaveUp = gaveUp && Marked.Count + Met.Count == 0, Minutes = _t / 60 };
}

/// <summary>
/// The crew's crawler, led by hand. It goes where he points while he holds on, and stands still when he lets go; standing beside a find, it takes it.
/// The dangers come and go, so waiting is often the way. It has to be back at the craft before its charge runs out.
/// </summary>
public sealed class CrawlRun
{
    public const float Charge = 75; readonly GroundPlan _p; public float Left { get; private set; } = Charge; public float X, Z, Yaw; public float Harm { get; private set; } public float Dig { get; private set; } public GroundPlan.Spot? At { get; private set; } public bool Over { get; private set; } public bool Wrecked { get; private set; } public bool Home { get; private set; }
    public readonly List<GroundPlan.Spot> Taken = new(); public readonly List<Hazard> Met = new(); public readonly Queue<(string What, int Id)> Notes = new(); public readonly List<(float X, float Z)> Route = new(); public int Cases; int _leg; float _t, _stuck, _ice, _in, _said, _bump; public bool Moving { get; private set; }
    /// <summary>How far the ice under it has cracked, 0 to 1.</summary>
    public float Cracks => Math.Clamp(_ice / 2.7f, 0, 1);
    /// <summary>How hard it is being hit now, 0 to 1.</summary>
    public float Hit { get; private set; } public float Shake { get; private set; }
    public CrawlRun(GroundPlan p, int cases) { _p = p; Cases = Math.Max(1, cases); Z = p.R * 0.045f; }
    public float Lamp => _p.R * (Within(Hazard.Dust) ? 0.10f : 0.19f);
    public float Pace => _p.R * 0.098f;
    bool Within(Hazard h) => _p.Perils.Any(q => q.Kind == h && GroundPlan.Dist(q.X, q.Z, X, Z) < q.Round);
    public bool AtCraft => X * X + Z * Z < _p.R * _p.R * 0.0045f;

    /// <summary>Point it somewhere. The way there goes round what it cannot climb.</summary>
    public void Go(float x, float z)
    {
        _p.Keep(ref x, ref z, 0.93f); if (Route.Count > 0 && GroundPlan.Dist(Route[^1].X, Route[^1].Z, x, z) < _p.R * 0.012f) return; Route.Clear(); Route.AddRange(_p.Find(X, Z, x, z)); _leg = 0;
    }
    /// <summary>What is left of the way.</summary>
    public IEnumerable<(float X, float Z)> Ahead => Route.Skip(_leg);

    public void Step(float dt, bool hold)
    {
        if (Over) return; _t += dt; Left -= dt * (Within(Hazard.Cold) ? 2.3f : 1); _p.Stir(dt, X, Z, true); _stuck = Math.Max(0, _stuck - dt); _bump = Math.Max(0, _bump - dt); foreach (var s in _p.Spots) if (!s.Seen && GroundPlan.Dist(s.X, s.Z, X, Z) < Lamp) { s.Seen = true; Notes.Enqueue(("find", s.Find.Id)); }
        float hit = 0, slow = 1; Shake = 0; bool ice = false; foreach (var q in _p.Perils)
        {
            float d = GroundPlan.Dist(q.X, q.Z, X, Z); bool on = q.Kind switch { Hazard.Tide => _p.Height(X, Z) < _p.SeaNow - 0.5f, Hazard.Quakes => true, Hazard.Animals => d < _p.R * 0.030f, _ => d < q.Round }; if (!q.Known && (d < q.Round * 1.1f || on && q.Kind != Hazard.Quakes || q.Kind == Hazard.Quakes && q.Warn > 0.3f)) { q.Known = true; Notes.Enqueue(("danger", (int)q.Kind)); } if (q.Known && !Met.Contains(q.Kind)) Met.Add(q.Kind); if (q.Kind == Hazard.Quakes) Shake = Math.Max(Shake, Math.Max(q.Heat, q.Warn * 0.25f)); if (!on) continue;
            switch (q.Kind)
            {
                case Hazard.Quakes: if (q.Heat > 0.15f && Moving) hit = Math.Max(hit, 0.20f * q.Heat); break;
                case Hazard.Animals: if (q.Rest <= 0) { q.Rest = 9; Harm += 0.12f + 0.09f * q.Swell; _bump = 0.5f; Notes.Enqueue(("bitten", 0)); float a = MathF.Atan2(q.Z - Z, q.X - X); q.X += MathF.Cos(a) * _p.R * 0.12f; q.Z += MathF.Sin(a) * _p.R * 0.12f; } break;
                case Hazard.ThinIce: ice = true; break;
                case Hazard.Toxins: hit = Math.Max(hit, 0.046f * (0.6f + q.Heat)); break;
                case Hazard.Storm: hit = Math.Max(hit, 0.075f * q.Heat); slow = Math.Min(slow, 0.55f); break;
                case Hazard.Cold: break; case Hazard.Dust: slow = Math.Min(slow, 0.65f); break;
                case Hazard.Tide: hit = Math.Max(hit, 0.09f); slow = Math.Min(slow, 0.45f); break;
                default: hit = Math.Max(hit, 0.24f * q.Heat); break;
            }
        }
        // thin ice carries what keeps moving, and nothing that stands still
        _ice = ice ? _ice + dt * (Moving ? 0.35f : 1) : Math.Max(0, _ice - dt * 2); if (_ice > 2.7f) { _ice = 0; _stuck = 1.6f; Harm += 0.24f; _bump = 0.6f; Notes.Enqueue(("ice", 0)); } Harm += hit * dt; Hit = Math.Max(Math.Min(1, hit * 5), Math.Min(1, _bump * 2)); _in = hit > 0.03f ? _in + dt : 0; if (_in > 0.35f && _t - _said > 6) { _said = _t; Notes.Enqueue(("hurt", 0)); }
        // walking
        Moving = hold && _stuck <= 0 && _leg < Route.Count; if (Moving)
        {
            float step = Pace * slow * dt; while (step > 0 && _leg < Route.Count) { var (gx, gz) = Route[_leg]; float d = GroundPlan.Dist(gx, gz, X, Z); if (d < 1e-3f) { _leg++; continue; } float grade = _p.Slope(X, Z), v = step / (1 + 1.3f * grade); if (_p.Height(X, Z) < _p.SeaNow - 0.3f) v *= 0.6f; float turn = MathF.Atan2(gx - X, gz - Z) - Yaw; turn = MathF.IEEERemainder(turn, MathF.Tau); Yaw += turn * Math.Min(1, dt * 7); if (v >= d) { X = gx; Z = gz; _leg++; step -= d * (1 + 1.3f * grade); } else { X += (gx - X) / d * v; Z += (gz - Z) / d * v; step = 0; } }
            Dig = 0; At = null;
        }
        else if (_stuck <= 0)
        {
            var s = _p.Spots.Where(q => !Taken.Contains(q)).OrderBy(q => GroundPlan.Dist(q.X, q.Z, X, Z)).FirstOrDefault(q => GroundPlan.Dist(q.X, q.Z, X, Z) < _p.R * 0.042f); At = s; Dig = s?.Dug ?? 0; if (s != null && Taken.Count < Cases) { Dig = s.Dug += dt / (s.Find.Deep ? 3.4f : 2.0f); if (Dig >= 1) { Dig = 0; At = null; Taken.Add(s); Notes.Enqueue(("took", s.Find.Id)); if (Taken.Count >= Cases) Notes.Enqueue(("full", 0)); } }
            if (AtCraft && _t > 4 && (Taken.Count > 0 || Left < 12)) { Home = Over = true; }
        }
        if (Harm >= 1) { Harm = 1; Wrecked = Over = true; } else if (Left <= 0) { Over = true; if (!AtCraft) { Harm = Math.Max(Harm, 0.55f); Notes.Enqueue(("short", 0)); } else Home = true; }
    }
    public LandingResult Result(bool calledOff)
    {
        var got = Taken.Select(s => s.Find.Id).ToList(); return new() { How = How.Crawler, Taken = Wrecked ? new() : got, Lost = Wrecked ? got : new(), Marked = _p.Spots.Where(s => s.Seen && !Taken.Contains(s)).Select(s => s.Find.Id).ToList(), Met = Met.ToList(), Harm = Harm, GaveUp = calledOff && got.Count == 0, Minutes = _t / 60,
            News = Wrecked ? "The crawler is gone, and what it carried went with it." : Over && !Home && Left <= 0 ? got.Count == 0 ? "It ran down on the way home. The crew walked out and carried it back." : $"It ran down on the way home. The crew walked out for it, and for {(got.Count == 1 ? "what" : "the " + got.Count + " things")} it had." : "" };
    }
}

/// <summary>Plays both without a picture: for tests, and to see that what a person can do here is worth about what the rules count on.</summary>
public static class GroundPilot
{
    public static LandingResult Scout(GroundPlan p, ulong seed, float skill = 0.7f)
    {
        var g = new Rng(seed); var run = new ScoutRun(p); float a = (float)g.Range(0, 6.28), r = 0.22f, tx = 0, tz = 0, hold = 0; const float dt = 1 / 30f; while (!run.Over)
        {
            // round and round, wider each time, and stopping where the light says that something is near
            hold -= dt; if (hold <= 0) { if (run.Near > 0.35f && g.Chance(skill)) { var s = p.Spots.Where(q => !q.Seen).OrderBy(q => GroundPlan.Dist(q.X, q.Z, run.X, run.Z)).First(); tx = s.X + (float)g.Range(-0.05, 0.05) * p.R; tz = s.Z + (float)g.Range(-0.05, 0.05) * p.R; hold = 0.9f; } else { a += 0.062f / Math.Max(0.12f, r); r += 0.0022f / Math.Max(0.12f, r); if (r > 0.88f) r = 0.24f; tx = MathF.Cos(a) * r * p.R; tz = MathF.Sin(a) * r * p.R; hold = 0.16f; } } run.Step(dt, tx, tz);
        }
        return run.Result(false);
    }
    public static LandingResult Crawl(GroundPlan p, int cases, ulong seed, float skill = 0.7f) => Crawl(p, cases, seed, skill, out _);
    public static LandingResult Crawl(GroundPlan p, int cases, ulong seed, float skill, out CrawlRun run)
    {
        var g = new Rng(seed); run = new CrawlRun(p, cases); const float dt = 1 / 30f; GroundPlan.Spot? goal = null; float look = 0; bool wait = false; float waited = 0; while (!run.Over)
        {
            float home = GroundPlan.Dist(run.X, run.Z, 0, 0) * 1.5f / run.Pace; var r = run; if (run.Taken.Count >= run.Cases || run.Left < home + 5 + (1 - skill) * -3) goal = null; else if (goal == null || run.Taken.Contains(goal)) goal = p.Spots.Where(s => !r.Taken.Contains(s) && (s.Seen || GroundPlan.Dist(s.X, s.Z, 0, 0) < p.R * 0.62f)).OrderBy(s => GroundPlan.Dist(s.X, s.Z, r.X, r.Z) - (float)s.Find.Value * p.R * 0.25f).FirstOrDefault();
            float tx = goal?.X ?? 0, tz = goal?.Z ?? 0; look -= dt; if (look <= 0) { look = 0.25f; run.Go(tx, tz); // a careful hand stops short of what is about to strike
                wait = false; var ahead = run.Ahead.Take(4).DefaultIfEmpty((tx, tz)).Last(); foreach (var q in p.Perils) if (q.Known && g.Chance(0.35 + 0.6 * skill)) { float d = GroundPlan.Dist(ahead.Item1, ahead.Item2, q.X, q.Z), now = GroundPlan.Dist(run.X, run.Z, q.X, q.Z); if (q.Kind is Hazard.Vents && d < q.Round && now >= q.Round && (q.Warn > 0 || q.Heat > 0.1f) || q.Kind == Hazard.Quakes && (q.Heat > 0.1f || q.Warn > 0.7f) || q.Kind == Hazard.Tide && p.Height(ahead.Item1, ahead.Item2) < p.Sea + p.Tide * 1.4f && (q.Warn > 0.2f || q.Heat > 0.1f) && p.Height(run.X, run.Z) > p.SeaNow + 0.3f) wait = true; } }
            waited = wait ? waited + dt : 0; bool there = GroundPlan.Dist(run.X, run.Z, tx, tz) < p.R * 0.02f; run.Step(dt, !there && !wait);
        }
        return run.Result(false);
    }
}

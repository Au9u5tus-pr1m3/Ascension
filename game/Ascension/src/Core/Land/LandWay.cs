using static Ascension.Core.Land.Relief;

namespace Ascension.Core.Land;

/// <summary>Finds ways over the ground that a walker can take: round deep water, off the steepest slopes, along the worn paths where it can.</summary>
public sealed class LandWay
{
    public const int G = 256; const float C = 4; readonly float[] _cost = new float[G * G], _y = new float[G * G]; readonly Relief _r; readonly float _dry;
    /// <summary>sea is the level that must stay below his knees; steepest is the slope he can climb.</summary>
    public LandWay(Relief r, float sea, float steepest = 1.05f, IEnumerable<Stand>? stands = null)
    {
        _r = r; _dry = sea; var way = new bool[G * G]; foreach (var t in r.Paths) for (int i = 0; i < t.Count; i++) { int k = At(t.X[i], t.Z[i]); if (k >= 0) way[k] = true; }
        Rows(G, j => { for (int i = 0; i < G; i++) { float x = i * C - Wing + C / 2, z = j * C - Wing + C / 2, y = r.Near(x, z), s = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { var (gx, gz) = r.Grade(x + a * 1.4f, z + b * 1.4f, 0.8f); s = Math.Max(s, MathF.Sqrt(gx * gx + gz * gz)); } int k = j * G + i; _y[k] = y; float c = 1 + 2.2f * s * s; if (r.Fire && !way[k]) for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if (r.Pool(x + a * 1.6f, z + b * 1.6f) != null) c = 900; if (s > steepest && !way[k]) c = 60; if (r.Sea > -900) { float d = sea - y; if (d > 0.35f) c += 25 * d; } if (r.Pool(x, z) is { } w && w - y > 0.4f) c += r.Fire && !way[k] ? 900 : 4; if (way[k]) c *= 0.7f; _cost[k] = c; } });
        // the lander itself: round it, never through it
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { float x = i * C + C / 2, z = j * C + C / 2; if (Math.Abs(x) < 5 && z > -7 && z < 5) { int k = At(x, z); if (k >= 0) _cost[k] += 14; } }
        if (stands != null) foreach (var s in stands) { float wide = Wide(s); if (wide < 0.7f) continue; int n = (int)MathF.Ceiling(wide / C); for (int b = -n; b <= n; b++) for (int a = -n; a <= n; a++) { int k = At(s.X + a * C, s.Z + b * C); if (k < 0) continue; float x = k % G * C - Wing + C / 2, z = k / G * C - Wing + C / 2, d = MathF.Sqrt((x - s.X) * (x - s.X) + (z - s.Z) * (z - s.Z)); if (d < wide + 1.4f) _cost[k] += (way[k] ? 2 : 9) * Math.Clamp((wide + 1.4f - d) / 2, 0.2f, 1.5f); } }
    }
    /// <summary>How far from its middle something that stands there keeps him off, in metres.</summary>
    public static float Wide(in Stand s) => s.What switch { "big" => 1.3f, "wall" => 4.5f, "columns" => 2.2f, "sail" => 0.22f, "mid" => 1.0f, "berg" => 1.3f, "plate" => 1.0f, "chunk" => 1.0f, "tooth" => 0.34f, "choir" => 0.32f, "shard" => 0.30f, _ => 0 } * s.Size;
    static int At(float x, float z) { int i = (int)((x + Wing) / C), j = (int)((z + Wing) / C); return i < 0 || j < 0 || i >= G || j >= G ? -1 : j * G + i; }
    /// <summary>Corners of a way from one place to another, the last one exactly there. Empty when there is none.</summary>
    public List<(float X, float Z)> Find(float x0, float z0, float x1, float z1)
    {
        int a = At(x0, z0), b = At(x1, z1); var o = new List<(float, float)>(); if (a < 0 || b < 0) return o; var best = new float[G * G]; Array.Fill(best, float.MaxValue); var from = new int[G * G]; Array.Fill(from, -1); var q = new PriorityQueue<int, float>(); best[a] = 0; q.Enqueue(a, 0); int bi = b % G, bj = b / G; bool ok = a == b;
        while (q.TryDequeue(out int k, out _)) { if (k == b) { ok = true; break; } int i = k % G, j = k / G; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) { if (u == 0 && v == 0) continue; int p = i + u, w = j + v; if (p < 1 || w < 1 || p >= G - 1 || w >= G - 1) continue; int n = w * G + p; float g = best[k] + (u != 0 && v != 0 ? 1.4142f : 1) * (_cost[k] + _cost[n]) * 0.5f; if (g >= best[n]) continue; best[n] = g; from[n] = k; float h = MathF.Sqrt((p - bi) * (p - bi) + (w - bj) * (w - bj)) * 0.7f; q.Enqueue(n, g + h); } }
        if (!ok) return o; var l = new List<int>(); for (int k = b; k >= 0; k = from[k]) l.Add(k); l.Reverse(); for (int i = 1; i < l.Count - 1; i++) o.Add((l[i] % G * C - Wing + C / 2, l[i] / G * C - Wing + C / 2));
        // take the corners off
        for (int pass = 0; pass < 3; pass++) for (int i = 1; i < o.Count - 1; i++) o[i] = ((o[i - 1].Item1 + 2 * o[i].Item1 + o[i + 1].Item1) / 4, (o[i - 1].Item2 + 2 * o[i].Item2 + o[i + 1].Item2) / 4); o.Add((x1, z1)); return o;
    }
}

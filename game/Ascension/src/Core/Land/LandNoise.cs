using System.Runtime.CompilerServices;

namespace Ascension.Core.Land;

/// <summary>Seeded noise for making ground. The same seed gives the same ground on every machine.</summary>
public readonly struct LandNoise
{
    readonly uint _s;
    public LandNoise(ulong seed) { _s = (uint)(seed ^ (seed >> 32)) * 2654435761u + 0x9E3779B9u; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)] static uint Mix(uint h) { h ^= h >> 15; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; return h ^ (h >> 16); }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] uint Hash(int x, int y) => Mix((uint)x * 0x9E3779B1u ^ (uint)y * 0x85EBCA77u ^ _s);
    /// <summary>A steady random number, 0 to 1, for a whole-numbered place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public float Unit(int x, int y, int k = 0) => (Mix((uint)x * 0x9E3779B1u ^ (uint)y * 0x85EBCA77u ^ _s ^ (uint)k * 0x27D4EB2Fu) & 0xFFFFFF) * (1f / 0xFFFFFF);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static int Floor(float v) { int i = (int)v; return v < i ? i - 1 : i; }

    static readonly float[] Gx = MakeG(true), Gy = MakeG(false);
    static float[] MakeG(bool x) { var g = new float[64]; for (int i = 0; i < 64; i++) { double a = (i + 0.37) * Math.PI / 32; g[i] = (float)(x ? Math.Cos(a) : Math.Sin(a)); } return g; }

    /// <summary>Smooth noise, about -1 to 1, one bump per unit.</summary>
    public float At(float x, float y)
    {
        int i = Floor(x), j = Floor(y); float u = x - i, v = y - j; uint a = Hash(i, j) & 63, b = Hash(i + 1, j) & 63, c = Hash(i, j + 1) & 63, d = Hash(i + 1, j + 1) & 63;
        float n00 = Gx[a] * u + Gy[a] * v, n10 = Gx[b] * (u - 1) + Gy[b] * v, n01 = Gx[c] * u + Gy[c] * (v - 1), n11 = Gx[d] * (u - 1) + Gy[d] * (v - 1);
        float p = u * u * u * (u * (u * 6 - 15) + 10), q = v * v * v * (v * (v * 6 - 15) + 10); float s = n00 + (n10 - n00) * p, t = n01 + (n11 - n01) * p; return (s + (t - s) * q) * 1.5f;
    }

    /// <summary>The same noise with its slope.</summary>
    public float Slope(float x, float y, out float dx, out float dy)
    {
        int i = Floor(x), j = Floor(y); float u = x - i, v = y - j; uint a = Hash(i, j) & 63, b = Hash(i + 1, j) & 63, c = Hash(i, j + 1) & 63, d = Hash(i + 1, j + 1) & 63;
        float n00 = Gx[a] * u + Gy[a] * v, n10 = Gx[b] * (u - 1) + Gy[b] * v, n01 = Gx[c] * u + Gy[c] * (v - 1), n11 = Gx[d] * (u - 1) + Gy[d] * (v - 1);
        float p = u * u * u * (u * (u * 6 - 15) + 10), q = v * v * v * (v * (v * 6 - 15) + 10), dp = 30 * u * u * (u * (u - 2) + 1), dq = 30 * v * v * (v * (v - 2) + 1);
        float s = n00 + (n10 - n00) * p, t = n01 + (n11 - n01) * p;
        float sx = Gx[a] + (Gx[b] - Gx[a]) * p + (n10 - n00) * dp, tx = Gx[c] + (Gx[d] - Gx[c]) * p + (n11 - n01) * dp, sy = Gy[a] + (Gy[b] - Gy[a]) * p, ty = Gy[c] + (Gy[d] - Gy[c]) * p;
        dx = (sx + (tx - sx) * q) * 1.5f; dy = (sy + (ty - sy) * q + (t - s) * dq) * 1.5f; return (s + (t - s) * q) * 1.5f;
    }

    /// <summary>Several layers of noise, each finer and fainter than the last.</summary>
    public float Fbm(float x, float y, int octaves, float gain = 0.5f, float lac = 2.03f)
    {
        float s = 0, a = 1, w = 0; for (int o = 0; o < octaves; o++) { s += a * At(x, y); w += a; a *= gain; float t = x * 0.8f - y * 0.6f; y = (x * 0.6f + y * 0.8f) * lac + 17.3f; x = t * lac + 5.1f; } return s / w;
    }
    /// <summary>Sharp crests and smooth hollows, 0 to 1.</summary>
    public float Ridge(float x, float y, int octaves, float gain = 0.5f, float lac = 2.07f)
    {
        float s = 0, a = 1, w = 0, prev = 1; for (int o = 0; o < octaves; o++) { float n = 1 - Math.Abs(At(x, y)); n *= n; s += a * n * prev; w += a; prev = Math.Clamp(n * 1.3f, 0, 1); a *= gain; float t = x * 0.8f - y * 0.6f; y = (x * 0.6f + y * 0.8f) * lac + 11.7f; x = t * lac + 3.9f; } return s / w;
    }
    /// <summary>Hills worn by water: fine detail keeps off the steep parts. About 0 to 1.</summary>
    public float Worn(float x, float y, int octaves, float wear = 1f)
    {
        float s = 0, a = 1, w = 0, dx = 0, dy = 0; for (int o = 0; o < octaves; o++) { float n = Slope(x, y, out var u, out var v); dx += u * a; dy += v * a; s += a * (n * 0.5f + 0.5f) / (1 + wear * (dx * dx + dy * dy)); w += a; a *= 0.5f; float t = x * 0.8f - y * 0.6f; y = (x * 0.6f + y * 0.8f) * 2.02f + 7.7f; x = t * 2.02f + 13.9f; } return s / w;
    }

    /// <summary>Cells: distance to the nearest point and to the edge between it and its neighbour, and who both are.</summary>
    public struct Cell { public float D, Edge; public int I, J, NI, NJ; public float X, Y, NX, NY; }
    public Cell Cells(float x, float y, float jitter = 0.9f)
    {
        int i = Floor(x), j = Floor(y); var c = new Cell { D = 9, Edge = 9 };
        for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { float px = i + a + 0.5f + (Unit(i + a, j + b, 1) - 0.5f) * jitter, py = j + b + 0.5f + (Unit(i + a, j + b, 2) - 0.5f) * jitter, d = (px - x) * (px - x) + (py - y) * (py - y); if (d < c.D) { c.D = d; c.I = i + a; c.J = j + b; c.X = px; c.Y = py; } }
        for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++)
            {
                int qi = c.I + a, qj = c.J + b; if (a == 0 && b == 0) continue; float px = qi + 0.5f + (Unit(qi, qj, 1) - 0.5f) * jitter, py = qj + 0.5f + (Unit(qi, qj, 2) - 0.5f) * jitter, ex = px - c.X, ey = py - c.Y, l = MathF.Sqrt(ex * ex + ey * ey);
                float e = ((c.X + px) * 0.5f - x) * ex / l + ((c.Y + py) * 0.5f - y) * ey / l; if (e < c.Edge) { c.Edge = e; c.NI = qi; c.NJ = qj; c.NX = px; c.NY = py; }
            }
        c.D = MathF.Sqrt(c.D); return c;
    }
}

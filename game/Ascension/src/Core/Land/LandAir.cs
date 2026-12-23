namespace Ascension.Core.Land;

/// <summary>What a world's air is made of, and the light that falls into it.</summary>
public sealed class AirMix
{
    /// <summary>Colour and strength of the star above the air. A white surface square to it is lit to this level.</summary>
    public float[] Star = { 2.9f, 2.45f, 2.02f };
    /// <summary>Scattering by the gas itself at ground level, per metre; and the height over which it thins by e.</summary>
    public float[] Gas = { 6.1e-6f, 14.0e-6f, 33.5e-6f }; public float GasHeight = 7000;
    /// <summary>Haze: how much, how it takes colour, how far it reaches up, and how strongly it throws light forwards.</summary>
    public float Haze = 1.1e-5f, HazeHeight = 1150, Forward = 0.79f; public float[] HazeTint = { 1f, 0.97f, 0.92f };
    /// <summary>A thin high layer that swallows orange, which keeps the top of the sky clean.</summary>
    public float[] Layer = { 0.65e-6f, 1.88e-6f, 0.085e-6f }; public float LayerAt = 21000, LayerWide = 13000;
    public float Radius = 11_800_000, Top = 62_000; public float[] Ground = { 0.10f, 0.09f, 0.08f };
}

/// <summary>
/// The colour of the sky, worked out from the air: light scattered once, and an even share for the light scattered many times.
/// The result is a small picture: across, the angle from the star (fine near it); up, the height above the horizon (fine near it).
/// </summary>
public sealed class LandAir
{
    public const int W = 160, H = 160; readonly AirMix _m; readonly float[] _thru = new float[TH * TM * 3], _many = new float[MH * MM * 3]; const int TH = 48, TM = 192, MH = 24, MM = 48;
    public LandAir(AirMix m) { _m = m; Thru(); Many(); }

    static double PhaseGas(double c) => 3 / (16 * Math.PI) * (1 + c * c);
    double PhaseHaze(double c) { double g = _m.Forward, k = 1 + g * g - 2 * g * c, a = (1 - g * g) / (4 * Math.PI * k * Math.Sqrt(k)); const double b = 0.30; double k2 = 1 + b * b + 2 * b * c; return 0.86 * a + 0.14 * (1 - b * b) / (4 * Math.PI * k2 * Math.Sqrt(k2)); }

    /// <summary>What is in the air at this height: scattering by gas, by haze, and all that takes light away.</summary>
    void At(double h, Span<double> gas, out double haze, Span<double> lost)
    {
        double a = Math.Exp(-h / _m.GasHeight), b = Math.Exp(-h / _m.HazeHeight), o = Math.Max(0, 1 - Math.Abs(h - _m.LayerAt) / _m.LayerWide); haze = _m.Haze * b; for (int i = 0; i < 3; i++) { gas[i] = _m.Gas[i] * a; lost[i] = gas[i] + haze * 1.10 + _m.Layer[i] * o; }
    }
    /// <summary>Distance along a ray to the ground (hit) or out of the air.</summary>
    double Way(double r, double mu, out bool hit) { double R = _m.Radius, T = R + _m.Top, d = r * r * (mu * mu - 1) + R * R; if (mu < 0 && d >= 0) { double t = -r * mu - Math.Sqrt(d); if (t >= 0) { hit = true; return t; } } hit = false; return -r * mu + Math.Sqrt(Math.Max(0, r * r * (mu * mu - 1) + T * T)); }

    static double MuOf(double u) { u = u * 2 - 1; return Math.Sign(u) * u * u; } static double UOf(double mu) => 0.5 + 0.5 * Math.Sign(mu) * Math.Sqrt(Math.Abs(mu));
    void Thru() => Parallel.For(0, TH, j =>
    {
        Span<double> gas = stackalloc double[3], lost = stackalloc double[3], sum = stackalloc double[3]; double h = _m.Top * Math.Pow(j / (TH - 1.0), 2);
        for (int i = 0; i < TM; i++)
        {
            double mu = MuOf(i / (TM - 1.0)), r = _m.Radius + h + 1, L = Way(r, mu, out bool hit); sum.Clear(); const int N = 48; double was = 0; for (int k = 0; k < N; k++) { double t1 = L * Math.Pow((k + 1.0) / N, 1.7), dt = t1 - was, t = (was + t1) / 2; was = t1; double y = Math.Sqrt(r * r + t * t + 2 * r * mu * t) - _m.Radius; At(Math.Max(0, y), gas, out _, lost); for (int c = 0; c < 3; c++) sum[c] += lost[c] * dt; }
            for (int c = 0; c < 3; c++) _thru[(j * TM + i) * 3 + c] = hit ? 0 : (float)Math.Exp(-sum[c]);
        }
    });
    /// <summary>Share of the star's light that reaches a place this high, for a star this far up (cosine from straight up).</summary>
    void Light(double h, double mu, Span<double> o)
    {
        double v = Math.Sqrt(Math.Clamp(h / _m.Top, 0, 1)) * (TH - 1), u = Math.Clamp(UOf(mu), 0, 1) * (TM - 1); int j = Math.Min((int)v, TH - 2), i = Math.Min((int)u, TM - 2); double a = u - i, b = v - j; int k = (j * TM + i) * 3; for (int c = 0; c < 3; c++) o[c] = (_thru[k + c] * (1 - a) + _thru[k + 3 + c] * a) * (1 - b) + (_thru[k + TM * 3 + c] * (1 - a) + _thru[k + TM * 3 + 3 + c] * a) * b;
    }

    void Many() => Parallel.For(0, MH, j =>
    {
        Span<double> gas = stackalloc double[3], lost = stackalloc double[3], sun = stackalloc double[3], T = stackalloc double[3], L2 = stackalloc double[3], F = stackalloc double[3]; double h = _m.Top * Math.Pow(j / (MH - 1.0), 2) + 5;
        for (int i = 0; i < MM; i++)
        {
            double ms = MuOf(i / (MM - 1.0)), r = _m.Radius + h; L2.Clear(); F.Clear(); double sx = Math.Sqrt(Math.Max(0, 1 - ms * ms)); const int A = 8, B = 8;
            for (int a = 0; a < A; a++) for (int b = 0; b < B; b++)
                {
                    double mu = 1 - 2 * (a + 0.5) / A, ph = 2 * Math.PI * (b + 0.5) / B, s = Math.Sqrt(1 - mu * mu), dx = s * Math.Cos(ph), L = Way(r, mu, out bool hit); T[0] = T[1] = T[2] = 1; const int N = 18; double dt = L / N;
                    for (int k = 0; k < N; k++)
                    {
                        double t = (k + 0.5) * dt, px = dx * t, py = r + mu * t, pz = s * Math.Sin(ph) * t, rr = Math.Sqrt(px * px + py * py + pz * pz), y = Math.Max(0, rr - _m.Radius), m2 = (px * sx + py * ms) / rr; At(y, gas, out double hz, lost); Light(y, m2, sun);
                        for (int c = 0; c < 3; c++) { double sc = gas[c] + hz * _m.HazeTint[c], st = Math.Exp(-lost[c] * dt), k2 = T[c] * (1 - st) / Math.Max(1e-12, lost[c]); L2[c] += k2 * sc * sun[c] / (4 * Math.PI); F[c] += k2 * sc; T[c] *= st; }
                    }
                    if (hit) { double px = dx * L, py = r + mu * L, pz = s * Math.Sin(ph) * L, m2 = (px * sx + py * ms) / _m.Radius; if (m2 > 0) { Light(0, m2, sun); for (int c = 0; c < 3; c++) L2[c] += T[c] * sun[c] * m2 * _m.Ground[c] / Math.PI; } }
                }
            for (int c = 0; c < 3; c++) { double l = L2[c] / (A * B), f = F[c] / (A * B); _many[(j * MM + i) * 3 + c] = (float)(l / Math.Max(0.05, 1 - f)); }
        }
    });
    void Shared(double h, double mu, Span<double> o)
    {
        double v = Math.Sqrt(Math.Clamp(h / _m.Top, 0, 1)) * (MH - 1), u = Math.Clamp(UOf(mu), 0, 1) * (MM - 1); int j = Math.Min((int)v, MH - 2), i = Math.Min((int)u, MM - 2); double a = u - i, b = v - j; int k = (j * MM + i) * 3; for (int c = 0; c < 3; c++) o[c] = (_many[k + c] * (1 - a) + _many[k + 3 + c] * a) * (1 - b) + (_many[k + MM * 3 + c] * (1 - a) + _many[k + MM * 3 + 3 + c] * a) * b;
    }

    /// <summary>Colour of the star as it is seen from the ground, this high above the horizon (radians).</summary>
    public float[] Star(float up, float height = 20) { Span<double> t = stackalloc double[3]; Light(height, Math.Sin(up), t); return new[] { (float)(_m.Star[0] * t[0]), (float)(_m.Star[1] * t[1]), (float)(_m.Star[2] * t[2]) }; }

    /// <summary>The whole sky for a star this high, seen from this height: W by H, three numbers each.</summary>
    public float[] Sky(float up, float height = 20)
    {
        var o = new float[W * H * 3]; double sy = Math.Sin(up), sz = Math.Cos(up), r0 = _m.Radius + Math.Max(2, height);
        Parallel.For(0, H, j =>
        {
            Span<double> gas = stackalloc double[3], lost = stackalloc double[3], sun = stackalloc double[3], T = stackalloc double[3], S = stackalloc double[3], many = stackalloc double[3]; double el = ElOf(j / (H - 1.0));
            for (int i = 0; i < W; i++)
            {
                double az = AzOf(i / (W - 1.0)), dy = Math.Sin(el), dh = Math.Cos(el), dz = dh * Math.Cos(az), dx = dh * Math.Sin(az), c0 = dy * sy + dz * sz, pg = PhaseGas(c0), pz = PhaseHaze(c0), L = Way(r0, dy, out bool hit); T[0] = T[1] = T[2] = 1; S.Clear(); const int N = 44; double was = 0; L = Math.Min(L, 1.4e6);
                for (int k = 0; k < N; k++)
                {
                    double t1 = L * Math.Pow((k + 1.0) / N, 2.0), dt = t1 - was, t = (was + t1) / 2; was = t1; double px = dx * t, py = r0 + dy * t, qz = dz * t, rr = Math.Sqrt(px * px + py * py + qz * qz), y = Math.Max(0, rr - _m.Radius), ms = (py * sy + qz * sz) / rr; At(y, gas, out double hz, lost); Light(y, ms, sun); Shared(y, ms, many);
                    for (int c = 0; c < 3; c++) { double a = gas[c], b = hz * _m.HazeTint[c], st = Math.Exp(-lost[c] * dt), k2 = T[c] * (1 - st) / Math.Max(1e-12, lost[c]); S[c] += k2 * ((a * pg + b * pz) * sun[c] + (a + b) * many[c]); T[c] *= st; }
                }
                if (hit) { Light(0, sy, sun); for (int c = 0; c < 3; c++) S[c] += T[c] * sun[c] * Math.Max(sy, 0) * _m.Ground[c] / Math.PI; }
                int q = (j * W + i) * 3; for (int c = 0; c < 3; c++) o[q + c] = (float)(S[c] * _m.Star[c] * Math.PI);
            }
        }); return o;
    }
    static double ElOf(double v) { v = v * 2 - 1; return Math.Sign(v) * v * v * Math.PI / 2; } static double AzOf(double u) => u * u * Math.PI;

    /// <summary>Colour of the sky in one direction: height above the horizon and angle round from the star, in radians.</summary>
    public static float[] Look(float[] sky, float el, float az)
    {
        double v = (0.5 + 0.5 * Math.Sign(el) * Math.Sqrt(Math.Abs(el) / (Math.PI / 2))) * (H - 1), u = Math.Sqrt(Math.Abs(az) / Math.PI) * (W - 1); int j = Math.Clamp((int)v, 0, H - 2), i = Math.Clamp((int)u, 0, W - 2); double a = Math.Clamp(u - i, 0, 1), b = Math.Clamp(v - j, 0, 1); var o = new float[3]; int k = (j * W + i) * 3; for (int c = 0; c < 3; c++) o[c] = (float)((sky[k + c] * (1 - a) + sky[k + 3 + c] * a) * (1 - b) + (sky[k + W * 3 + c] * (1 - a) + sky[k + W * 3 + 3 + c] * a) * b); return o;
    }
}

using Godot;

namespace Ascension;

/// <summary>The two live shots of the film: the Earth at both ends. Everything between them is on the reel (PReel.cs). Praj, 25 Dec 2026: both stay exactly as they are.</summary>
internal static class ProShotList
{
    static float SS(double a, double b, double x) { float p = (float)Math.Clamp((x - a) / (b - a), 0, 1); return p * p * (3 - 2 * p); }
    public static List<Prologue.ProShot3> Make(ProFilm film)
    {
        var earth = new ProEarthSet(); var l = new List<Prologue.ProShot3>(); void S(double a, double b, ProFilmSet s, Action<ProFrame, float, double> d) => l.Add(new(a, b, s, d));
        void Orbit(ProFrame f) { f.Pos = Vector3.Zero; f.At = new Vector3(0, 0, -1); f.Blur = f.Shake = f.Barrel = 0; f.Breathe = 1 / 1.004f; f.Shutter = 0.000f; f.Focus = 100; }
        S(Prologue.Black, ProReel.Pieces[0].In, earth, (f, p, t) => { Orbit(f); earth.At((float)(t - Prologue.Black), false); f.Fade = SS(0.8, 2.6, t); });
        S(Prologue.Dry, Prologue.End, earth, (f, p, t) =>
        {
            Orbit(f); earth.At((float)(t - Prologue.Dry), true);
            foreach (var (at, len, k) in new[] { (130.65, 0.118, 0.37f), (131.28, 0.197, 0.66f), (131.80, 0.196, 0.86f), (132.045, 0.315, 1f) }) if (t >= at && t < at + len) f.Damage = Mathf.Max(f.Damage, k * (1 - SS(0.25, 1.0, (t - at) / len)));
            f.Loss = SS(132.02, 132.38, t);
        });
        return l;
    }
}

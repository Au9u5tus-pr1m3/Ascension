namespace Ascension.Core.Survey;

/// <summary>
/// Looking: which places a ring round the globe would cross, what is known of them once it has, which of the five the Grove needs could live there,
/// and where the storms are and will be.
/// </summary>
public sealed partial class SurveyRules
{
    const double Deg = Math.PI / 180;
    /// <summary>A place on a world as a direction from its middle: y to the north pole, z to longitude 0, x to 90 east.</summary>
    public static (double X, double Y, double Z) Vec(double lat, double lon) => (Math.Cos(lat * Deg) * Math.Sin(lon * Deg), Math.Sin(lat * Deg), Math.Cos(lat * Deg) * Math.Cos(lon * Deg));

    // ------------------------------------------------------------------ passes

    /// <summary>Half the width of the band one pass covers, in degrees.</summary>
    public double BandHalf => C.BandHalf + C.BandGyro * _g.Jobs.Of(Job.Gyroscope);
    static bool InBand(PassState p, SiteState s) => InBand(p.X, p.Y, p.Z, p.Half, s);
    public static bool InBand(double x, double y, double z, double half, SiteState s) { var v = Vec(s.Lat, s.Lon); return Math.Abs(v.X * x + v.Y * y + v.Z * z) <= Math.Sin(half * Deg); }

    /// <summary>How many ways this place has been looked at, however well.</summary>
    public int LayersOf(SiteState s) { int n = 0; foreach (Scan x in Enum.GetValues<Scan>()) if (SightOf(s, x) != Sight.Unknown) n++; return n; }
    /// <summary>One layer leaves a trace. Where two agree there is somewhere to land.</summary>
    public Found StageOf(SiteState s) => s.Visits > 0 || s.Scouted || LayersOf(s) >= 2 ? Found.Landing : LayersOf(s) == 1 ? Found.Trace : Found.Hidden;
    /// <summary>Known places a ring would cross that this way of looking has something to add to.</summary>
    public IEnumerable<SiteState> WouldLearn(Scan scan, double x, double y, double z) => Here.Sites.Where(s => StageOf(s) != Found.Hidden && s.Finds.Count > 0 && SightOf(s, scan) != Sight.Clear && InBand(x, y, z, BandHalf, s));

    /// <summary>The ring that would learn the most, for whoever plays by the numbers. Every place counts, seen or not, so it is a little cleverer than a person.</summary>
    public (double X, double Y, double Z) BestPole(Scan scan)
    {
        var l = Here.Sites; if (l.Count < 2) return (0, 1, 0); (double, double, double) best = (0, 1, 0); double top = -1;
        for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
        {
            var a = Vec(l[i].Lat, l[i].Lon); var b = Vec(l[j].Lat, l[j].Lon); double x = a.Y * b.Z - a.Z * b.Y, y = a.Z * b.X - a.X * b.Z, z = a.X * b.Y - a.Y * b.X, n = Math.Sqrt(x * x + y * y + z * z); if (n < 0.02) continue; x /= n; y /= n; z /= n;
            double score = 0; foreach (var s in l) if (InBand(x, y, z, BandHalf, s)) score += s.Finds.Count == 0 ? 0 : SightOf(s, scan) switch { Sight.Unknown => LayersOf(s) switch { 0 => 0.8, 1 => 1.4, _ => 0.7 }, Sight.Blurred => 0.4, _ => 0 };
            if (score > top) { top = score; best = (x, y, z); }
        }
        return best;
    }
    /// <summary>True when another pass this way would clear something up.</summary>
    public bool WorthRepeating(Scan scan) => Here.Sites.Any(s => s.Blurred.Contains(scan));
    /// <summary>A pass along the most useful ring.</summary>
    public Act StartScan(Scan scan) { var (x, y, z) = BestPole(scan); return StartPass(scan, x, y, z); }

    // ------------------------------------------------------------------ the five

    /// <summary>Kinds of life that this sort of ground suits.</summary>
    IEnumerable<KindDef> Suited(int world, string terrain) { var t = Data.Terrain(terrain); var l = Data.Kinds.Where(k => k.World == world && t.Forms.Contains(k.Form)).ToList(); return l.Count > 0 ? l : Data.Kinds.Where(k => k.World == world); }

    /// <summary>
    /// Could this place fill one of the five? Worked out from what is known and nothing else. The ground says what could live there; the air says whether anything
    /// breathes, and whether it lives by water or light; heat and echo speak for warmth and depth; the night side names it.
    /// </summary>
    public Could CouldFill(SiteState s, Want w)
    {
        if (StageOf(s) == Found.Hidden) return Could.No; bool truly = Data.Truths[s.Truth].Alive; var real = Data.Kind(s.Kind); bool dead = true; var alive = Suited(s.World, s.Terrain).Select(k => (k.Id, k.Want)).ToList();
        if (s.TruthKnown || SightOf(s, Scan.Night) == Sight.Clear || LifeSign(s) != null) { if (truly) dead = false; else alive.Clear(); }
        if (truly && real != null) foreach (Scan scan in Enum.GetValues<Scan>())
        {
            if (SightOf(s, scan) != Sight.Clear) continue; var shows = Data.Scans[scan].Shows; bool here = shows.Contains(real.Want);
            if (scan == Scan.Night) alive.RemoveAll(k => k.Id != real.Id); else { alive.RemoveAll(k => shows.Contains(k.Want) != here); if (here) dead = false; }
        }
        if (truly && real != null && s.Visits > 0 && s.TruthKnown) alive.RemoveAll(k => k.Id != real.Id);
        if (alive.All(k => k.Want != w)) return Could.No; return !dead && alive.All(k => k.Want == w) ? Could.Sure : Could.Maybe;
    }
    /// <summary>The living thing that fills one of the five, the strongest there is, or null.</summary>
    public LifePiece? Filled(Want w) => S.Cradles.SelectMany(c => c.Pieces).Where(p => Data.Kind(p.Kind)?.Want == w).OrderByDescending(p => p.Vigour).FirstOrDefault();
    public int FilledCount => Enum.GetValues<Want>().Count(w => Filled(w) != null);
    /// <summary>Worlds where something lives that would fill this one.</summary>
    public IEnumerable<int> WorldsFor(Want w) => Data.Kinds.Where(k => k.Want == w).Select(k => k.World).Distinct();
    /// <summary>What a sample could fill, by its shape and where it was found.</summary>
    public IEnumerable<Want> SampleWants(SampleState s) { int world = Site(s.Site)?.World ?? S.World; return Data.Kinds.Where(k => k.World == world && k.Form == s.Form).Select(k => k.Want).Distinct(); }

    // ------------------------------------------------------------------ weather

    /// <summary>Where a storm is on a day. They all travel east at the same steady pace.</summary>
    public (double Lat, double Lon, double Reach) StormAt(int world, int i, double day) { var s = Data.Storms[world][i]; double lon = s.Lon + C.StormSpeed * (day - S.ArrivalDay); lon -= 360 * Math.Floor((lon + 180) / 360); return (s.Lat, lon, s.Reach); }
    /// <summary>0 with no storm near, 1 under the middle of one.</summary>
    public double StormOver(SiteState s, double day)
    {
        if (s.World >= Data.Storms.Count) return 0; double top = 0;
        for (int i = 0; i < Data.Storms[s.World].Count; i++) { var (la, lo, re) = StormAt(s.World, i, day); if (Math.Abs(la - s.Lat) > re * 1.15) continue; double d = SiteMaker.Apart(s.Lat, s.Lon, la, lo) / re, k = Clamp((1.12 - d) / 0.42, 0, 1); top = Math.Max(top, k * k * (3 - 2 * k)); }
        return top;
    }
    double WorstStorm(SiteState s, double from, double to) { double top = 0; int n = Math.Max(2, (int)Math.Ceiling((to - from) / 4)); for (int i = 0; i <= n; i++) top = Math.Max(top, StormOver(s, from + (to - from) * i / n)); return top; }
    /// <summary>The first day between two on which a storm is over a place, or -1.</summary>
    public double StormComes(SiteState s, double from, double to) { for (double d = from; d <= to; d += 1) if (StormOver(s, d) > 0.3) return d; return -1; }
    /// <summary>Days until no storm stands over it.</summary>
    public double StormGoes(SiteState s, double from) { for (double d = from; d < from + 90; d += 1) if (StormOver(s, d) < 0.1) return d - from; return 90; }
}

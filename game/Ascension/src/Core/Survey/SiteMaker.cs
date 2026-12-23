namespace Ascension.Core.Survey;

/// <summary>Places the landing sites on a world from its seed: where, on what ground, what lives there and what could go wrong (PLN-08).</summary>
public static class SiteMaker
{
    /// <summary>All sites lie within this many degrees of the middle of the facing side, so they can be seen from the glass.</summary>
    public const double Reach = 48;
    /// <summary>Degrees between neighbouring sites, so their rings never overlap. The places themselves come from art/survey_sites.py.</summary>
    public const double Gap = 9.5;

    public static List<SiteState> Make(ulong seed, WorldDef world, SurveyData d, Func<int> id)
    {
        var r = new Rng(Rng.Mix(seed * 31UL ^ world.Seed, "sites")); int n = d.SiteCounts[world.Index];
        var places = Choose(d.Spots[world.Index], n, r);
        var kinds = d.Kinds.Where(k => k.World == world.Index).ToList(); var used = kinds.ToDictionary(k => k.Id, _ => 0);
        int bare = n >= 5 ? 2 : 1; var sites = new List<SiteState>();
        // The barest ground takes the dead sites last, so the first scans have something to separate.
        var dead = new HashSet<int>(); while (dead.Count < bare) dead.Add(r.Int(0, n));
        for (int i = 0; i < n; i++)
        {
            var (spot, ground) = places[i]; var t = d.Terrain(ground); bool alive = !dead.Contains(i);
            var s = new SiteState { Id = id(), World = world.Index, Terrain = t.Id, Lat = Math.Round(spot.Lat + r.Range(-0.6, 0.6), 1), Lon = Math.Round(spot.Lon + r.Range(-0.6, 0.6), 1) }; s.Seed = Rng.Mix(seed * 131UL + (ulong)s.Id, t.Id);
            var truths = d.Truths.Where(x => x.Value.Alive == alive && (x.Value.Brings == null || world.Index < 2)).ToList();
            s.Truth = Weighted(truths.Select(x => (x.Key, x.Value.Weight)), r); var truth = d.Truths[s.Truth];
            var fits = kinds.Where(k => t.Forms.Contains(k.Form)).ToList(); if (fits.Count == 0) fits = kinds;
            int least = fits.Min(k => used[k.Id]); var kind = r.Pick(fits.Where(k => used[k.Id] == least).ToList()); if (alive) used[kind.Id]++;
            s.Kind = kind.Id;
            AddHazards(s, t, truth, d, r);
            int finds = r.Int(truth.Finds[0], truth.Finds[1] + 1); bool met = false; if (alive) finds++;
            for (int f = 0; f < finds; f++)
            {
                double u = r.Unit(); var nature = u < truth.Mix[0] ? Nature.Useful : u < truth.Mix[0] + truth.Mix[1] ? Nature.Inert : Nature.Danger;
                if (alive && f == 2 && !met) nature = Nature.Useful;
                s.Finds.Add(MakeFind(s, t, kind, nature, f, !met, d, r)); s.Finds[^1].Id = s.Id * 100 + f; if (nature == Nature.Useful) met = true;
            }
            sites.Add(s);
        }
        return sites;
    }

    /// <summary>One find. Later finds are worth more and more often lie deep.</summary>
    public static Find MakeFind(SiteState s, TerrainDef t, KindDef main, Nature nature, int order, bool first, SurveyData d, Rng r, Form? form = null)
    {
        var kinds = d.Kinds.Where(k => k.World == s.World).ToList(); KindDef? kind = null;
        if (nature == Nature.Useful)
        {
            kind = form is { } want ? kinds.FirstOrDefault(k => k.Form == want) : null;
            kind ??= first || r.Chance(0.82) ? main : r.Pick(kinds.Where(k => t.Forms.Contains(k.Form)).DefaultIfEmpty(main).ToList());
        }
        var shape = kind?.Form ?? form ?? r.Pick(t.Forms); var fd = d.Forms[shape]; var g = d.Glimpses[shape];
        var said = nature switch { Nature.Danger when r.Chance(0.5) && g.Danger.Count > 0 => r.Pick(g.Danger), Nature.Inert when r.Chance(0.45) && g.Inert.Count > 0 => r.Pick(g.Inert), _ => r.Pick(g.Plain) };
        return new Find
        {
            Form = shape, Nature = nature, Kind = kind?.Id ?? "", Value = Math.Clamp(0.34 + 0.11 * order + r.Range(-0.12, 0.16), 0.15, 1), Deep = order >= 1 && r.Chance(0.12 + 0.07 * order),
            Tell = Weighted(fd.Tells.Select(x => (x.Key, x.Value)), r), Glimpse = said, Look = r.Next()
        };
    }

    static void AddHazards(SiteState s, TerrainDef t, TruthDef truth, SurveyData d, Rng r)
    {
        var picked = new List<Hazard>(); if (truth.Brings is { } b) picked.Add(b);
        // only a place on a storm's way has storms to fear
        bool stormy = s.World < d.Storms.Count && d.Storms[s.World].Any(x => Math.Abs(x.Lat - s.Lat) < x.Reach);
        foreach (var (h, w) in t.Hazards.OrderByDescending(x => x.Value * r.Range(0.7, 1.3))) if ((h != Hazard.Storm || stormy) && !picked.Contains(h) && picked.Count < 4 && (picked.Count < 2 || r.Chance(w * 0.62))) picked.Add(h);
        foreach (var h in picked) { var hd = d.Hazards[h]; s.Hazards.Add(new HazardState { Kind = h, Strength = r.Range(0.65, 1.35), Period = hd.Period is { } p ? r.Range(p[0], p[1]) : 0, Offset = r.Unit() }); }
    }

    /// <summary>Pick places well apart, with as many kinds of ground as possible.</summary>
    static List<(SpotDef, string)> Choose(List<SpotDef> all, int n, Rng r)
    {
        var picked = new List<(SpotDef spot, string ground)>(); var pool = new List<SpotDef>(all); Shuffle(pool, r);
        for (int pass = 0; pass < 2; pass++)
            foreach (var p in pool)
            {
                if (picked.Count >= n) return picked;
                if (picked.Any(x => x.spot == p || Apart(x.spot.Lat, x.spot.Lon, p.Lat, p.Lon) < Gap)) continue;
                var fresh = p.Grounds.Where(g => picked.All(x => x.ground != g)).ToList(); if (fresh.Count == 0 && pass == 0) continue;
                picked.Add((p, r.Pick(fresh.Count > 0 ? fresh : p.Grounds)));
            }
        return picked;
    }

    /// <summary>Degrees between two points on a world.</summary>
    public static double Apart(double lat1, double lon1, double lat2, double lon2)
    {
        double k = Math.PI / 180, c = Math.Sin(lat1 * k) * Math.Sin(lat2 * k) + Math.Cos(lat1 * k) * Math.Cos(lat2 * k) * Math.Cos((lon1 - lon2) * k); return Math.Acos(Math.Clamp(c, -1, 1)) / k;
    }
    static T Weighted<T>(IEnumerable<(T item, double w)> items, Rng r) { var l = items.ToList(); double u = r.Unit() * l.Sum(x => x.w); foreach (var (i, w) in l) { u -= w; if (u <= 0) return i; } return l[^1].item; }
    static void Shuffle<T>(List<T> l, Rng r) { for (int i = l.Count - 1; i > 0; i--) { int j = r.Int(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }
}

namespace Ascension.Core.Survey;

/// <summary>
/// Plays the survey sensibly by itself: scans first, reads the odds the way a player would, tests what it can and goes home in good order.
/// Used by the rule tests and by the automatic playthrough. It only looks at what a player could know.
/// </summary>
public sealed class SurveyPilot(ulong seed)
{
    /// <summary>The most risk it will accept, how often it misreads a test, how many passes it makes, how many worlds it visits and how many teams it has down.</summary>
    public double Risk = 0.21, Misread; public int Layers = 4, Worlds = 3, Down = 4;
    /// <summary>Told what was done and roughly how many seconds it would have taken a person.</summary>
    public Action<string, double>? Did;
    readonly Rng _r = new(seed * 77 + 5); int _moves;

    /// <summary>Do one thing. False when there is nothing to do but wait.</summary>
    public bool Act(SurveyRules r)
    {
        var s = r.S; if (s.Finished) return false; bool Done(string what, double seconds) { Did?.Invoke(what, seconds); return true; }
        if (r.Waiting.FirstOrDefault() is { } t) { if (t.Phase == TeamPhase.Deciding) { r.Choose(t.Id, Pick(r, t)); return Done("event", 13); } r.Answer(t.Id, Call(r, t)); return Done("call", 8); }
        if (s.Runs.FirstOrDefault(x => x.Event != "") is { } run) { r.ChooseFleet(run.Who, r.Data.Event(run.Event)!.Choices.FindIndex(c => c.Safe)); return Done("event", 12); }
        if (s.Samples.Count > 0) { Bench(r, s.Samples[0]); return Done("bench", 27); }
        if (s.WarnedLate && !s.Leaving) { r.Leave(); return true; }
        if (s.Leaving) return false;
        if (r.Run("harvester") == null && r.Fuel < 78 && r.DaysLeft > 170 && r.SendHarvester().Ok) return Done("ship", 5);
        if (r.Run("forge") == null && r.Materials < 34 && r.DaysLeft > 200 && r.SendForge().Ok) return Done("ship", 5);
        if (s.Craft.FirstOrDefault(c => c.Status == CraftStatus.Damaged) is { } hurt && r.DaysLeft > 160 && r.Repair(hurt.Id).Ok) return Done("ship", 4);
        if (!r.Busy && s.World < 3)
            foreach (var scan in new[] { Scan.Atmosphere, Scan.Night, Scan.Heat, Scan.Radio }.Take(Layers))
                if (!r.Here.Scans.Contains(scan) && r.CanAfford(r.ScanCost(scan).fuel + 2) && r.StartScan(scan).Ok) return Done("scan", 9);
        if (s.HeadingFor < 0 && s.Scanning == null && s.Teams.Count < Down && r.DaysLeft > 165 && s.World < 3)
        {
            (SiteState site, CraftState craft, double score)? best = null;
            foreach (var site in r.Here.Sites) foreach (var c in r.Ready)
            {
                if (!r.CanLaunch(site.Id, c.Id).Ok || !r.CanAfford(r.Data.Fits[c.Fit].Fuel + 1)) continue; var o = r.LookBefore(site, c.Fit); double mid = (o.Lo + o.Hi) / 2; if (mid > Risk) continue;
                double life = r.LifeSign(site) is { } l ? l * 0.35 : 0.5, fresh = r.Glow(site) is { } g ? g == "" ? -0.8 : r.Holding(g) == null ? 0.6 : -0.2 : 0.1, score = life + fresh - mid * 4 - site.Visits * 0.4 + _r.Range(0, 0.1); if (best == null || score > best.Value.score) best = (site, c, score);
            }
            if (best is { } b && b.score > -0.15 && r.Launch(b.site.Id, b.craft.Id).Ok) return Done("land", 14);
        }
        if (!r.Busy && s.Teams.Count == 0 && _moves < Worlds - 1 && r.DaysLeft > 330) { int next = s.World == 0 ? 1 : 2; if (next != s.World && r.CanAfford(r.Passage(s.World, next)!.Fuel + 5)) { _moves++; if (r.GoTo(next).Ok) return Done("go", 12); } }
        if (s.Teams.Count == 0 && s.Runs.Count == 0 && !r.Busy && r.DaysLeft < 160) { r.Leave(); return true; }
        return false;
    }

    Order Call(SurveyRules r, TeamState t)
    {
        var o = r.LookNow(t); double mid = (o.Lo + o.Hi) / 2, find = (o.FindLo + o.FindHi) / 2; var site = r.Site(t.Site)!; if (site.Finds.Count == 0 || r.CasesLeft(t) == 0 || t.Hurt || r.DaysLeft < 70) return Order.PullOut; if (mid < Risk && find > 0.24) return Order.Push;
        return t.Holds < 2 && find > 0.3 && site.Hazards.Any(h => r.Knows(site, h.Kind) && h.Period > 0 && SurveyRules.DaysToEbb(h, r.Today) is > 8 and < 40) ? Order.Hold : Order.PullOut;
    }
    int Pick(SurveyRules r, TeamState t)
    {
        var e = r.Data.Event(t.Event)!; int best = 0; double top = -9;
        for (int i = 0; i < e.Choices.Count; i++) { var c = e.Choices[i]; double gain = c.Out.Where(x => r.Holds(x.If, t)).Take(1).Sum(x => x.Fx.Sum(f => f.StartsWith("useful") ? 1.0 : f == "find" ? 0.7 : f.StartsWith("know") ? 0.2 : f.StartsWith("flag") ? 0.25 : f == "home" ? -0.8 : 0) * x.P), v = gain - r.ChoiceRisk(c, t) * 3.2 + _r.Range(0, 0.15); if (v > top) { top = v; best = i; } }
        return best;
    }
    void Bench(SurveyRules r, SampleState s)
    {
        var form = r.Data.Forms[s.Form]; var seen = new List<Reading>(); if (r.HasDark) { r.Test(s.Id, LabTest.Dark, out var d); seen.Add(Eye(d)); }
        foreach (var t in new[] { LabTest.Warm, LabTest.Light, LabTest.Press }.Where(t => !form.Opaque.Contains(t) || r.ClearLab).OrderByDescending(t => form.Tells.TryGetValue(t, out var w) ? w : 0))
        { if (r.Sample(s.Id) == null || r.NerveLeft(s) == 0 || seen.Contains(Reading.Wrong) || seen.Count(x => x == Reading.Still) > 1) break; r.Test(s.Id, t, out var got); seen.Add(Eye(got)); }
        if (r.Sample(s.Id) == null) return; var to = seen.Contains(Reading.Wrong) ? Place.Furnace : seen.Contains(Reading.Alive) ? r.Slots(0) >= r.Slots(1) ? Place.CradleA : Place.CradleB : Place.Archive; if (!r.Judge(s.Id, to).Ok) r.Judge(s.Id, Place.Archive);
    }
    Reading Eye(Reading x) => _r.Chance(Misread) ? x == Reading.Alive ? Reading.Still : Reading.Alive : x;
}

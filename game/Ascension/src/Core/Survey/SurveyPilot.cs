namespace Ascension.Core.Survey;

/// <summary>
/// Plays the survey sensibly by itself: looks where it pays, reads the odds the way a player would, sends craft where something still wanted could live,
/// tests what comes back and goes home in good order. Used by the rule tests and by the automatic playthrough. Apart from swinging the ring, it only uses what a player could know.
/// </summary>
public sealed class SurveyPilot(ulong seed)
{
    /// <summary>The most risk it will accept, how often it misreads a test, how many worlds it visits and how many teams it has down.</summary>
    public double Risk = 0.21, Misread; public int Worlds = 3, Down = 4;
    /// <summary>How many passes it flies over one world, and how well it aims them, 0 to 1.</summary>
    public int Passes = 7; public double Aim = 0.85;
    /// <summary>How readily it takes a thing into its own hands (the drone, guiding, going down), and how good it is at it.</summary>
    public double Hands = 0.35, Skill = 0.65;
    /// <summary>Told what was done and roughly how many seconds it would have taken a person.</summary>
    public Action<string, double>? Did;
    readonly Rng _r = new(seed * 77 + 5); int _moves; bool _down; readonly int[] _landed = new int[4];

    /// <summary>Do one thing. False when there is nothing to do but wait.</summary>
    public bool Act(SurveyRules r)
    {
        var s = r.S; if (s.Finished) return false; bool Done(string what, double seconds) { Did?.Invoke(what, seconds); return true; }
        if (r.Waiting.FirstOrDefault() is { } t)
        {
            if (t.Phase == TeamPhase.Deciding) { r.Choose(t.Id, Pick(r, t)); return Done("event", 16); } var order = Call(r, t);
            if (order == Order.Push && _r.Chance(Hands) && r.BeginGuide(t.Id).Ok) { r.EndGuide(t.Id, r.StandIn(t.Site, How.Crawler, Skill)); return Done("guide", 150); } r.Answer(t.Id, order); return Done("call", 10);
        }
        if (s.Runs.FirstOrDefault(x => x.Event != "") is { } run) { r.ChooseFleet(run.Who, r.Data.Event(run.Event)!.Choices.FindIndex(c => c.Safe)); return Done("event", 14); }
        if (s.Samples.Count > 0) { Bench(r, s.Samples[0]); return Done("bench", 32); }
        if (s.WarnedLate && !s.Leaving) { r.Leave(); return true; }
        if (s.Leaving) return false;
        if (r.Run("harvester") == null && r.Fuel < 60 && r.DaysLeft > 140 && s.Landings > 0 && r.SendHarvester().Ok) return Done("ship", 6);
        if (s.Craft.FirstOrDefault(c => c.Status == CraftStatus.Damaged) is { } hurt && r.DaysLeft > 120 && r.Repair(hurt.Id).Ok) return true;
        bool land = s.World < 3; var lack = Enum.GetValues<Want>().Where(w => r.Filled(w) == null).ToList();
        // where to go after this, what that needs, and whether it is time: when nothing more is wanted here, or enough has been tried and there is another world to see
        var here = lack.Where(w => r.WorldsFor(w).Contains(s.World)).ToList(); int next = _moves >= Worlds - 1 ? -1 : lack.SelectMany(r.WorldsFor).Where(w => w != s.World && r.S.Worlds[w].Passes.Count == 0).GroupBy(w => w).OrderByDescending(g => g.Count() - r.Passage(s.World, g.Key)!.Fuel * 0.25).Select(g => g.Key).DefaultIfEmpty(-1).First();
        double onward = next < 0 ? 0 : r.Passage(s.World, next)!.Fuel + 9.5; bool move = next >= 0 && r.DaysLeft > 230 && (here.Count == 0 || _landed[s.World] >= 3 || _landed[s.World] >= 2 && !r.CanAfford(onward + 7)); if (move) land = false;
        double Worth(SiteState x) => x.Finds.Count == 0 || r.TeamAt(x.Id) != null ? -9 : lack.Count == 0 ? -1 : lack.Max(w => r.CouldFill(x, w) switch { Could.Sure => 1.0, Could.Maybe => 0.45, _ => -0.6 }) - 0.35 * x.Visits;
        var open = r.Here.Sites.Where(x => r.StageOf(x) == Found.Landing).ToList();
        // look again until there is somewhere worth going for every craft that stands ready
        if (land && !r.Busy && r.Here.Passes.Count < Passes && open.Count(x => Worth(x) > 0.2) < Math.Max(1, Math.Min(Down - s.Teams.Count, r.Ready.Count())) && r.DaysLeft > 130 && r.CanAfford(7.5 + (_landed[s.World] > 0 ? onward : 0)))
        {
            Scan pick = Scan.Atmosphere; double top = -1; foreach (var c in Enum.GetValues<Scan>()) { var (x, y, z) = r.BestPole(c); double g = r.Here.Sites.Where(q => SurveyRules.InBand(x, y, z, r.BandHalf, q)).Sum(q => r.SightOf(q, c) != Sight.Unknown ? 0 : r.LayersOf(q) == 1 ? 1.5 : 1) / r.ScanCost(c).fuel * (c is Scan.Atmosphere or Scan.Night ? 1.25 : 1); if (g > top) { top = g; pick = c; } }
            var (px, py, pz) = r.BestPole(pick); if (!_r.Chance(Aim)) { px += _r.Range(-0.35, 0.35); py += _r.Range(-0.35, 0.35); pz += _r.Range(-0.35, 0.35); }
            if (top > 0.4 && r.StartPass(pick, px, py, pz).Ok) return Done("scan", 17);
        }
        if (land && s.HeadingFor < 0 && s.Teams.Count < Down && r.DaysLeft > 130)
        {
            (SiteState site, CraftState craft, double score, double mid)? best = null;
            foreach (var site in open) foreach (var c in r.Ready)
            {
                if (!r.CanLaunch(site.Id, c.Id).Ok || !r.CanAfford(r.Data.Fits[c.Fit].Fuel + (_landed[s.World] > 0 ? onward : 0))) continue; var o = r.LookBefore(site, c.Fit); double mid = (o.Lo + o.Hi) / 2; if (mid > Risk * (site.Scouted ? 1 : 1.35)) continue;
                double score = Worth(site) - mid * 3.2 + (o.FindLo + o.FindHi) * 0.3 + _r.Range(0, 0.1); if (best == null || score > best.Value.score) best = (site, c, score, mid);
            }
            if (best is { } b && b.score > -0.35)
            {
                if (!b.site.Scouted && (b.mid > Risk || _r.Chance(Hands * 0.6)) && r.CanAfford(r.Data.Fits[b.craft.Fit].Fuel + 1) && r.BeginScout(b.site.Id).Ok) { r.EndScout(b.site.Id, r.StandIn(b.site.Id, How.Drone, Skill)); return Done("scout", 110); }
                if (b.mid <= Risk)
                {
                    if (!_down && s.Landings > 1 && _r.Chance(Hands * 0.3) && r.BeginGoDown(b.site.Id, b.craft.Id).Ok) { _down = true; _landed[s.World]++; r.EndGoDown(b.site.Id, b.craft.Id, r.StandIn(b.site.Id, How.OnFoot, Skill)); return Done("down", 720); }
                    if (r.Launch(b.site.Id, b.craft.Id).Ok) { _landed[s.World]++; return Done("land", 24); }
                }
            }
        }
        if (!r.Busy && s.Teams.Count == 0 && next >= 0 && (move || !r.CanAfford(onward + 6) || !open.Any(x => Worth(x) > -0.35)) && r.CanAfford(r.Passage(s.World, next)!.Fuel + 6)) { _moves++; if (r.GoTo(next).Ok) return Done("go", 14); }
        bool able = r.Ready.Any() && r.CanAfford(6) && r.DaysLeft > 130; if (s.Teams.Count == 0 && !r.Busy && (!able || lack.Count == 0 || r.DaysLeft < 130) && s.Runs.Count == 0) { r.Leave(); return true; }
        return false;
    }

    Order Call(SurveyRules r, TeamState t)
    {
        var o = r.LookNow(t); double mid = (o.Lo + o.Hi) / 2, find = (o.FindLo + o.FindHi) / 2; var site = r.Site(t.Site)!; if (site.Finds.Count == 0 || r.CasesLeft(t) == 0 || t.Hurt || r.DaysLeft < 60) return Order.PullOut; if (mid < Risk && find > 0.24) return Order.Push;
        return t.Holds < 2 && find > 0.3 && site.Hazards.Any(h => r.Knows(site, h.Kind) && (h.Period > 0 || h.Kind == Hazard.Storm) && r.DaysToEbb(site, h, r.Today) is > 5 and < 34) ? Order.Hold : Order.PullOut;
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

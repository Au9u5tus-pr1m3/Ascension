namespace Ascension.Core.Survey;

/// <summary>What he does with his own hands while the teams work: the scout drone, guiding a team, going down himself. The ground belongs to src/Land; this is what it costs and what comes of it.</summary>
public sealed partial class SurveyRules
{
    /// <summary>How bad each danger is there today, for whoever builds the ground.</summary>
    public void Prepare(SiteState s) { s.Swells.Clear(); foreach (var h in s.Hazards) s.Swells[h.Kind] = Math.Round(Swell(s, h, _now), 3); }

    void Learn(SiteState s, LandingResult r) { foreach (var h in r.Met) if (s.Hazards.Any(x => x.Kind == h) && !s.Met.Contains(h)) s.Met.Add(h); foreach (var f in s.Finds) if (r.Marked.Contains(f.Id)) f.Marked = true; }
    /// <summary>What was seen and marked is reached first.</summary>
    static void MarkedFirst(SiteState s) { var l = s.Finds.OrderByDescending(f => f.Marked).ToList(); s.Finds.Clear(); s.Finds.AddRange(l); }

    // ---- the scout drone: over a place before anyone lands there
    public Act CanScout(int siteId)
    {
        if (Free() is { Ok: false } no) return no; if (S.HeadingFor >= 0) return Act.No("Not while we are under way."); if (Site(siteId) is not { } s || s.World != S.World) return Act.No("That site is on another world.");
        if (StageOf(s) == Found.Hidden) return Act.No("Nobody has seen anything there."); if (s.Scouted) return Act.No("The scout has been over it."); if (s.Finds.Count == 0) return Act.No("There is nothing more here."); return CanAfford(C.ScoutFuel) ? Act.Yes : Act.No("There is no fuel to spare for it.");
    }
    public Act BeginScout(int siteId) { if (CanScout(siteId) is { Ok: false } no) return no; if (Burn(C.ScoutFuel) is { Ok: false } b) return b; Prepare(Site(siteId)!); return Act.Yes; }
    public void EndScout(int siteId, LandingResult r)
    {
        if (Site(siteId) is not { } s) return; Learn(s, r); if (!r.GaveUp || r.Met.Count + r.Marked.Count > 0) { s.Scouted = true; S.Knowledge += 1 + 0.5 * r.Marked.Count; } MarkedFirst(s);
        Tell("scouted", r.News, 0, siteId); Spend(C.ScoutDays);
    }

    // ---- guiding a team that has called in: their next round, through the eyes of their crawler
    public Act CanGuide(int teamId)
    {
        if (S.Finished || S.Leaving) return Act.No("The fleet is packing up."); if (Team(teamId) is not { Phase: TeamPhase.Calling } t) return Act.No("They haven't called in yet."); if (t.World != S.World) return Act.No("They are too far away for that.");
        if (Site(t.Site)!.Finds.Count == 0) return Act.No("There is nothing more here."); return CasesLeft(t) == 0 ? Act.No("Every case is full.") : Act.Yes;
    }
    public Act BeginGuide(int teamId) { if (CanGuide(teamId) is { Ok: false } no) return no; Prepare(Site(Team(teamId)!.Site)!); return Act.Yes; }
    public void EndGuide(int teamId, LandingResult r)
    {
        if (Team(teamId) is not { } t) return; var s = Site(t.Site)!; Learn(s, r); Quiet(t); int got = 0;
        foreach (var id in r.Lost) s.Finds.RemoveAll(f => f.Id == id);
        foreach (var id in r.Taken) if (CasesLeft(t) > 0 && s.Finds.FirstOrDefault(f => f.Id == id) is { } f) { s.Finds.Remove(f); t.Finds.Add(f); got++; }
        MarkedFirst(s); if (!r.GaveUp || got > 0) { t.Rounds++; s.TruthKnown = true; S.Knowledge += 2; }
        t.News = r.News != "" ? r.News : got switch { 0 => "They came back with nothing in the cases.", 1 => $"They have a {Data.Forms[t.Finds[^1].Form].Name}, and it was you who found it.", _ => $"{got} cases filled. The crew would like you to do that more often." };
        if (r.Fell || r.Harm >= 0.5) { t.Hurt = true; t.BadNews = true; if (r.News == "") t.News = "The crawler is a wreck, and the craft lost a leg getting it back. " + t.News; }
        Tell("guided", got.ToString(), t.Id, t.Site); Spend(C.GuideDays); if (Team(teamId) is { Phase: TeamPhase.Calling } still) { still.From = _now; if (_now >= still.MustLift - 0.01) { Tell("stay", "Supplies are out. They are lifting.", t.Id, t.Site); Climb(still); } }
    }

    // ---- going down himself: one craft, his own two hands, and no crew
    public Act CanGoDown(int siteId, int craftId) => S.World == 3 ? Act.No("There is nothing to stand on.") : CanLaunch(siteId, craftId);
    public Act BeginGoDown(int siteId, int craftId) { if (CanGoDown(siteId, craftId) is { Ok: false } no) return no; var c = CraftOf(craftId)!; if (Burn(Data.Fits[c.Fit].Fuel) is { Ok: false } b) return b; c.Status = CraftStatus.Out; S.Landings++; Prepare(Site(siteId)!); return Act.Yes; }
    public void EndGoDown(int siteId, int craftId, LandingResult r)
    {
        var s = Site(siteId)!; var c = CraftOf(craftId)!; Learn(s, r); s.Visits++; s.TruthKnown = true; S.Knowledge += r.GaveUp ? 1 : 4; int kept = 0;
        foreach (var id in r.Lost) s.Finds.RemoveAll(f => f.Id == id);
        foreach (var id in r.Taken) if (s.Finds.FirstOrDefault(f => f.Id == id) is { } f) { s.Finds.Remove(f); if (Shelve(f, siteId)) kept++; }
        MarkedFirst(s); c.From = _now; if (r.Harm >= 0.5) { c.Status = CraftStatus.Damaged; c.Until = 0; } else { c.Status = CraftStatus.Turnaround; c.Until = _now + C.Turnaround; }
        Tell("back", kept.ToString(), 0, siteId); Spend(C.DownDays);
    }

    /// <summary>The hangar has fitted the craft afresh, as he asked, and mended whatever was there to be mended.</summary>
    public void Refit() { for (int i = 0; i < Math.Min(S.Craft.Count, _g.Jobs.Craft.Count); i++) { var c = S.Craft[i]; if (c.Status is CraftStatus.Out or CraftStatus.Lost) continue; c.Fit = _g.Jobs.Craft[i]; if (c.Status is CraftStatus.Damaged or CraftStatus.Repairing) { c.Status = CraftStatus.Ready; c.Until = 0; } } }

    /// <summary>What a decent attempt would bring back: for tests, for a survey that plays itself, and for any world whose ground has not been built. skill 0 to 1.</summary>
    public LandingResult StandIn(int siteId, How how, double skill = 0.65)
    {
        var s = Site(siteId)!; var r = Roll("hands"); var o = new LandingResult { How = how, Minutes = how == How.OnFoot ? 14 : 2.4, Met = s.Hazards.Select(h => h.Kind).ToList() }; double danger = s.Hazards.Sum(h => Data.Hazards[h.Kind].Base * h.Strength * (0.4 + 1.6 * Swell(s, h, _now))) * 1.6;
        switch (how)
        {
            case How.Drone: o.Marked = s.Finds.Where(f => r.Chance(0.45 + 0.4 * skill)).Select(f => f.Id).Take(4).ToList(); if (r.Chance(danger * 0.4)) o.Harm = 0.6; break;
            case How.Crawler: foreach (var f in s.Finds.OrderByDescending(f => f.Marked)) { if (o.Taken.Count >= 2) break; if (r.Chance((f.Marked ? 0.30 : 0.12) + 0.55 * skill)) o.Taken.Add(f.Id); } if (r.Chance(danger * (0.75 - 0.5 * skill))) o.Harm = r.Range(0.4, 0.9); break;
            default: foreach (var f in s.Finds) if (o.Taken.Count < 6 && r.Chance(0.35 + 0.5 * skill)) o.Taken.Add(f.Id); if (r.Chance(danger * (0.8 - 0.5 * skill))) { o.Fell = true; o.Lost = o.Taken.ToList(); o.Taken.Clear(); } break;
        }
        return o;
    }
}

namespace Ascension.Core.Survey;

/// <summary>The answer to an order. <c>Ask</c> means: refused once, and a second order will have a different result.</summary>
public readonly record struct Act(bool Ok, string Why = "", bool Ask = false)
{
    public static Act Yes => new(true);
    public static Act No(string why) => new(false, why);
}

/// <summary>Something the player should hear about. Kinds are listed in <see cref="SurveyRules"/>.</summary>
public sealed record Note(string Kind, string Text, int Team = 0, int Site = 0);

/// <summary>One line of the reasoning beside a number (UI-12).</summary>
public readonly record struct Why(string Text, double Lo, double Hi, Hazard? Hazard = null, Scan? Missing = null);

/// <summary>What the player can be told about one more round. The true risk always lies between Lo and Hi.</summary>
public sealed class Odds
{
    public double Lo, Hi, FindLo, FindHi, LiftLo, LiftHi;
    /// <summary>The real figure. For the rules and the tests, never for the screen.</summary>
    internal double Real, RealLift;
    public List<Why> Risks = new();
    public string FindWhy = "", LiftWhy = "";
}

/// <summary>How much is known about one layer at one site.</summary>
public enum Sight { Unknown, Blurred, Clear }

/// <summary>What came of sending a sample somewhere.</summary>
public sealed record Verdict(bool Ok, Nature Was, Place Where, string Text, LifePiece? Piece = null, bool Sealed = false);

/// <summary>
/// The survey beyond Gate 4, as pure rules: scans, landings, reports, events, the lab, the fleet's
/// errands, fuel and the closing gate. Everything random is seeded, so the same orders give the same survey.
/// Notes raised: scan, arrived, launch, landed, call, event, result, hurt, lost, lifted, stay, home, wilt, early, late,
/// recall, fuel, fuelno, fuelturn, fleetcall, fleethome, craft, sealed, scouted, guided, back, done.
/// </summary>
public sealed partial class SurveyRules
{
    readonly GameState _g;
    public SurveyData Data { get; }
    public SurveyConfig C => Data.Config;
    public SurveyState S => _g.Survey!;
    /// <summary>Notes waiting for the screen. The director empties this.</summary>
    public Queue<Note> Notes { get; } = new();
    double _now;
    /// <summary>The pass that finished most recently.</summary>
    public Scan LastScan { get; private set; }
    /// <summary>The day the rules have been brought up to.</summary>
    public double Today => _now;

    public SurveyRules(GameState g, SurveyData data) { _g = g; Data = data; if (g.Survey == null || g.Survey.Worlds.Count == 0) Begin(); _now = g.Clock.Days; Home_(); }
    /// <summary>The game was closed while he stood on a world himself. He wakes aboard, so the craft he took hangs in her cradle again; what he had not carried up stays where it was.</summary>
    void Home_() { foreach (var c in S.Craft) if (c.Status == CraftStatus.Out && S.Teams.All(t => t.Craft != c.Id)) { c.Status = CraftStatus.Ready; c.Until = 0; } }

    void Tell(string kind, string text, int team = 0, int site = 0) => Notes.Enqueue(new Note(kind, text, team, site));
    Rng Roll(string tag) => new(Rng.Mix(S.Seed * 7919UL + S.Rolls++ * 104729UL + 17UL, tag));
    static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;

    // ------------------------------------------------------------------ the start

    void Begin()
    {
        var s = new SurveyState { Seed = _g.Seed, ArrivalDay = _g.Clock.Days, WindowDays = Math.Max(1, Gate4.DaysLeft(_g.Clock)) };
        _g.Survey = s;
        foreach (var w in Gate4System.Worlds)
        {
            var ws = new WorldState { Index = w.Index }; s.Worlds.Add(ws);
            if (w.Index < Data.SiteCounts.Length && Data.SiteCounts[w.Index] > 0) ws.Sites = SiteMaker.Make(_g.Seed, w, Data, () => s.NextId++);
        }
        var fits = _g.Jobs.Done(Job.Hangar) && _g.Jobs.Craft.Count > 0 ? _g.Jobs.Craft : new List<CraftFit> { CraftFit.Standard, CraftFit.Armoured, CraftFit.DeepSampler, CraftFit.LongStay };
        if (!_g.Jobs.Done(Job.Hangar)) _g.Jobs.Craft = fits.ToList();      // the hangar starts from what they carry now
        foreach (var f in fits.Take(C.MaxCraft)) s.Craft.Add(new CraftState { Id = s.NextId++, Fit = f, Status = CraftStatus.Ready });
        s.Cradles.Add(new CradleState()); s.Cradles.Add(new CradleState());
    }

    // ------------------------------------------------------------------ looking things up

    public double DaysLeft => Math.Max(0, Gate4.DaysLeft(_g.Clock));
    public double WindowShare => Clamp(DaysLeft / S.WindowDays, 0, 1);
    public double Fuel => _g.Stores.Fuel;
    public double Materials => _g.Stores.Materials;
    /// <summary>Fuel that can be spent and still leave enough to go home.</summary>
    public double SpareFuel => _g.Stores.Fuel - Stores.ReturnFuel;
    public bool Busy => S.BusyUntil > _now && (S.Scanning != null || S.HeadingFor >= 0);
    public WorldState Here => S.Worlds[S.World];
    public SiteState? Site(int id) { foreach (var w in S.Worlds) foreach (var s in w.Sites) if (s.Id == id) return s; return null; }
    public TeamState? Team(int id) => S.Teams.FirstOrDefault(t => t.Id == id);
    public TeamState? TeamAt(int site) => S.Teams.FirstOrDefault(t => t.Site == site);
    public CraftState? CraftOf(int id) => S.Craft.FirstOrDefault(c => c.Id == id);
    public IEnumerable<CraftState> Ready => S.Craft.Where(c => c.Status == CraftStatus.Ready);
    public string SiteName(int id) => Site(id) is { } s ? Data.Terrain(s.Terrain).Name : "";
    public int KindsHome => S.Cradles.Sum(c => c.Pieces.Count);
    /// <summary>Teams and ships waiting for an answer, longest first.</summary>
    public IEnumerable<TeamState> Waiting => S.Teams.Where(t => t.Phase is TeamPhase.Calling or TeamPhase.Deciding).OrderBy(t => t.From);
    public bool Seen(int world, Scan scan) => S.Worlds[world].Scans.Contains(scan);

    /// <summary>What is known of a layer at a site. Never "nothing there" when nobody has looked (SUR-04).</summary>
    public Sight SightOf(SiteState site, Scan scan) => site.Clear.Contains(scan) ? Sight.Clear : site.Blurred.Contains(scan) ? Sight.Blurred : Sight.Unknown;
    public Sight SightOf(SiteState site, Hazard h) => h == Hazard.Storm || site.Met.Contains(h) ? Sight.Clear : SightOf(site, Data.Hazards[h].Scan);      // a storm can be seen from here by anybody
    public bool Knows(SiteState site, Hazard h) => site.Hazards.Any(x => x.Kind == h) && SightOf(site, h) == Sight.Clear;

    /// <summary>Signs of life from the air scan: 0 none, 1 faint, 2 clear, 3 strong. Null when unknown.</summary>
    public int? LifeSign(SiteState s) => SightOf(s, Scan.Atmosphere) != Sight.Clear ? null : s.Finds.Count(f => f.Nature != Nature.Inert) switch { 0 => 0, 1 => 1, 2 or 3 => 2, _ => 3 };
    /// <summary>How much there is to find, from the heat scan. Null when unknown.</summary>
    public int? Amount(SiteState s) => SightOf(s, Scan.Heat) != Sight.Clear ? null : s.Finds.Count;
    /// <summary>How many of the finds lie deep, from the radio pass. Null when unknown.</summary>
    public int? DeepCount(SiteState s) => SightOf(s, Scan.Radio) != Sight.Clear ? null : s.Finds.Count(f => f.Deep);
    /// <summary>What kind of life glows there, from the night side. Null when unknown, empty when nothing glows.</summary>
    public string? Glow(SiteState s) => SightOf(s, Scan.Night) != Sight.Clear ? null : Data.Truths[s.Truth].Alive ? s.Kind : "";

    /// <summary>0 at a hazard's ebb, 1 at its height. Hazards that never change return 0.5. A storm is as bad as it is near.</summary>
    public double Swell(SiteState site, HazardState h, double day) => h.Kind == Hazard.Storm ? StormOver(site, day) : h.Period <= 0 ? 0.5 : 0.5 + 0.5 * Math.Sin(Math.Tau * (day / h.Period + h.Offset));
    /// <summary>The same for a whole round: a tide is judged by the middle of it, a storm by the worst it does while they are there.</summary>
    double SwellRound(SiteState site, HazardState h, double mid, double days) => h.Kind == Hazard.Storm ? WorstStorm(site, mid - days / 2, mid + days / 2) : Swell(site, h, mid);
    static bool Rising(HazardState h, double day) => h.Period > 0 && Math.Cos(Math.Tau * (day / h.Period + h.Offset)) > 0;
    /// <summary>Days until a changing hazard is next at its ebb.</summary>
    public double DaysToEbb(SiteState site, HazardState h, double day)
    {
        if (h.Kind == Hazard.Storm) { for (double t = 0; t < 120; t += 2) if (StormOver(site, day + t) < 0.05) return t; return 120; }
        if (h.Period <= 0) return 0; double at = day / h.Period + h.Offset, f = at - Math.Floor(at); double to = 0.75 - f; if (to < 0) to += 1; return to * h.Period;
    }

    /// <summary>What to say about a hazard, over the days from one to the other.</summary>
    string Phrase(SiteState site, HazardState h, double from, double to)
    {
        var d = Data.Hazards[h.Kind];
        if (h.Kind == Hazard.Storm) { if (StormOver(site, from) > 0.3) return d.Rise; double when = StormComes(site, from, to); return when < 0 ? d.Calm : $"storm in {Math.Max(1, when - _now):0} days"; }
        double day = (from + to) / 2; if (h.Period <= 0) return d.Steady; return Swell(site, h, day) < 0.2 ? d.Calm : Rising(h, day) ? d.Rise : d.Fall;
    }

    const double TopStrength = 1.35;
    double Rate(HazardDef d, double strength, double swell, CraftFit fit, int rounds, bool hurt) =>
        d.Base * strength * swell * (1 + (C.RoundGrowth + d.Growth) * rounds) * (d.Fit.TryGetValue(fit, out var f) ? f : 1) * (hurt ? C.HurtFactor : 1);
    double Rate(SiteState site, HazardState h, CraftFit fit, double day, double days, int rounds, bool hurt)
    {
        var d = Data.Hazards[h.Kind]; double k = h.Kind != Hazard.Storm && h.Period <= 0 ? 1 : d.Ebb + (d.Peak - d.Ebb) * SwellRound(site, h, day, days);
        return Math.Min(0.9, Rate(d, h.Strength, k, fit, rounds, hurt) * (site.Scouted ? C.ScoutHelps : 1));
    }

    /// <summary>Hazards a place like this could have. What has not been scanned for is judged by these.</summary>
    IEnumerable<Hazard> Plausible(SiteState s)
    {
        var t = Data.Terrain(s.Terrain); foreach (var h in t.Hazards.Keys) yield return h;
        if (t.World < 2 && !t.Hazards.ContainsKey(Hazard.Animals)) yield return Hazard.Animals;
    }

    /// <summary>The odds for one round at a site, with the reasons.</summary>
    public Odds Look(SiteState site, CraftFit fit, double midRound, int rounds = 0, bool hurt = false, double shift = 0, double? liftDay = null)
    {
        var o = new Odds(); double lo = 1, hi = 1, real = 1, llo = 1, lhi = 1, lreal = 1; double span = RoundDays(fit), ld = liftDay ?? midRound; string lw = "clear air above"; double lwTop = 0;
        foreach (var h in site.Hazards)
        {
            var d = Data.Hazards[h.Kind]; double r = Rate(site, h, fit, midRound, span, rounds, hurt), l = d.Lift > 0 ? Rate(site, h, fit, ld, 2, rounds, hurt) * d.Lift : 0;
            switch (SightOf(site, h.Kind))
            {
                case Sight.Clear:
                    r *= C.KnownHelps; l *= C.KnownHelps; lo *= 1 - r; hi *= 1 - r; real *= 1 - r; llo *= 1 - l; lhi *= 1 - l; lreal *= 1 - l;
                    o.Risks.Add(new Why(Phrase(site, h, midRound - span / 2, midRound + span / 2), r, r, h.Kind)); if (l > lwTop) { lwTop = l; lw = Phrase(site, h, ld, ld + 1); } break;
                case Sight.Blurred:
                    lo *= 1 - r * 0.6; hi *= 1 - Math.Min(0.9, r * 1.5); real *= 1 - r; llo *= 1 - l * 0.6; lhi *= 1 - Math.Min(0.9, l * 1.5); lreal *= 1 - l;
                    o.Risks.Add(new Why(Data.Scans[d.Scan].Blur, r * 0.6, Math.Min(0.9, r * 1.5), null, d.Scan)); if (l > lwTop) { lwTop = l; lw = Data.Scans[d.Scan].Blur; } break;
                default: real *= 1 - r; lreal *= 1 - l; break;
            }
        }
        foreach (Scan scan in Enum.GetValues<Scan>())
        {
            if (SightOf(site, scan) != Sight.Unknown) continue;
            double top = 1, ltop = 1; bool any = false;
            foreach (var k in Plausible(site)) { var d = Data.Hazards[k]; if (k == Hazard.Storm || d.Scan != scan || site.Met.Contains(k)) continue; any = true; double r = Rate(d, TopStrength, d.Period == null ? 1 : d.Peak, fit, rounds, hurt); top *= 1 - Math.Min(0.9, r); ltop *= 1 - Math.Min(0.9, r * d.Lift); }
            if (!any) continue;
            hi *= top; lhi *= ltop; o.Risks.Add(new Why(Data.Scans[scan].Never, 0, 1 - top, null, scan)); if (1 - ltop > lwTop) { lwTop = 1 - ltop; lw = Data.Scans[scan].Never; }
        }
        double Mix(double keep) => Clamp(1 - keep + shift, 0.005, 0.95);
        o.Lo = Mix(lo); o.Hi = Mix(hi); o.Real = Mix(real); o.LiftLo = Clamp(1 - llo, 0, 0.9); o.LiftHi = Clamp(1 - lhi, 0, 0.9); o.RealLift = Clamp(1 - lreal, 0, 0.9); o.LiftWhy = lw;
        if (Math.Abs(shift) > 0.004) o.Risks.Add(new Why(shift > 0 ? "earlier choices" : "good groundwork", shift, shift));
        if (hurt) o.Risks.Add(new Why("craft already damaged", 0, 0));
        o.Risks.Sort((a, b) => b.Hi.CompareTo(a.Hi));

        var fd = Data.Fits[fit]; double bas = Math.Min(0.95, C.FindBase * fd.Find + (site.Finds.Count > 0 && site.Finds[0].Marked ? C.ScoutFinds : 0));
        if (site.Finds.Count == 0) { o.FindLo = o.FindHi = 0; o.FindWhy = "nothing more here"; }
        else if (fit == CraftFit.DeepSampler) { o.FindLo = o.FindHi = bas; o.FindWhy = "the long arm reaches it"; }
        else if (SightOf(site, Scan.Radio) == Sight.Clear || rounds > 1 || site.Finds[0].Marked) { bool deep = site.Finds[0].Deep; o.FindLo = o.FindHi = deep ? bas * C.DeepWithout : bas; o.FindWhy = deep ? "it lies deep" : "within easy reach"; }
        else { o.FindLo = bas * C.DeepWithout; o.FindHi = bas; o.FindWhy = "depth not known"; }
        return o;
    }

    /// <summary>The odds for landing a craft here now and working one round.</summary>
    public Odds LookBefore(SiteState site, CraftFit fit) => Look(site, fit, _now + C.Descend + RoundDays(fit) / 2);
    /// <summary>The odds for a team's next round, and for lifting off now.</summary>
    public Odds LookNow(TeamState t)
    {
        var o = Look(Site(t.Site)!, CraftOf(t.Craft)!.Fit, _now + RoundDays(CraftOf(t.Craft)!.Fit) / 2, t.Rounds, t.Hurt, t.RiskShift, _now + 1);
        if (CasesLeft(t) == 0 && o.FindHi > 0) { o.FindLo = o.FindHi = 0; o.FindWhy = "every case is full"; }
        return o;
    }
    public double RoundDays(CraftFit fit) => C.Round * Data.Fits[fit].Pace;
    /// <summary>Sample cases a team has left.</summary>
    public int CasesLeft(TeamState t) => Math.Max(0, Data.Fits[CraftOf(t.Craft)!.Fit].Cases - t.Finds.Count);

    // ------------------------------------------------------------------ fuel (SUR-33)

    /// <summary>Pay for something, or refuse if it would leave too little to go home. Asked twice, the fleet turns for home.</summary>
    Act Burn(double fuel)
    {
        if (_g.Stores.Fuel - fuel >= Stores.ReturnFuel - 1e-9)
        {
            _g.Stores.Fuel -= fuel; S.FuelRefused = false; FuelCheck(); return Act.Yes;
        }
        if (!S.FuelRefused) { S.FuelRefused = true; Tell("fuelno", "That would leave too little to go home."); return new Act(false, "Too little left to go home. Ask again and the fleet turns back.", true); }
        S.FuelRefused = false; Tell("fuelturn", "The fleet is turning for home while it still can."); Leave(); return Act.No("The fleet is going home.");
    }
    void FuelCheck()
    {
        if (!S.WarnedFuel && _g.Stores.Fuel < Stores.ReturnFuel + C.FuelMargin) { S.WarnedFuel = true; Tell("fuel", "Fuel is close to what the journey home needs."); }
        if (_g.Stores.Fuel > Stores.ReturnFuel + C.FuelMargin + 6) S.WarnedFuel = false;
    }
    public bool CanAfford(double fuel) => _g.Stores.Fuel - fuel >= Stores.ReturnFuel - 1e-9;

    // ------------------------------------------------------------------ scans and passages

    public (double days, double fuel) ScanCost(Scan scan)
    {
        var d = Data.Scans[scan]; double k = _g.Jobs.Power == PowerRoute.Sensors ? C.SensorSaving : 1; return (d.Days * k, d.Fuel * k);
    }
    /// <summary>0 to 1: how much of a layer comes back sharp.</summary>
    public double Sharpness(bool again) => Clamp(C.SharpBase + C.SharpGyro * _g.Jobs.Of(Job.Gyroscope) + (_g.Jobs.Power == PowerRoute.Sensors ? C.SharpSensors : 0) + (again ? C.SharpAgain : 0), 0, 1);
    Act Free()
    {
        if (S.Finished) return Act.No("The survey is over.");
        if (S.Leaving) return Act.No("The fleet is packing up.");
        return Act.Yes;
    }

    /// <summary>Swing a ring over the globe and let it go: the ship flies along it and looks down one way (SUR-01). x, y, z is the pole of the ring.</summary>
    public Act StartPass(Scan scan, double x, double y, double z)
    {
        if (Free() is { Ok: false } no) return no;
        if (Busy) return Act.No(S.Scanning != null ? "One pass at a time." : "Not while we are under way.");
        var (days, fuel) = ScanCost(scan); if (Burn(fuel) is { Ok: false } b) return b;
        double n = Math.Max(1e-9, Math.Sqrt(x * x + y * y + z * z)); S.Scanning = scan; S.Pass = new PassState { Scan = scan, X = x / n, Y = y / n, Z = z / n, Half = BandHalf, Day = _now }; S.BusyFrom = _now; S.BusyUntil = _now + days; return Act.Yes;
    }

    void EndScan()
    {
        var scan = S.Scanning!.Value; var pass = S.Pass ?? new PassState { Scan = scan, Y = 1, Half = 90 }; int clear = 0, blurred = 0, fresh = 0, landing = 0;
        if (!Here.Scans.Contains(scan)) Here.Scans.Add(scan); Here.Passes.Add(pass);
        foreach (var s in Here.Sites)
        {
            if (!InBand(pass, s)) continue; if (s.Clear.Contains(scan)) { clear++; continue; }
            var was = StageOf(s); bool again = s.Blurred.Remove(scan); double u = new Rng(Rng.Mix(S.Seed + (ulong)s.Id * 31UL, scan.ToString())).Unit();
            if (u < Sharpness(again)) { s.Clear.Add(scan); clear++; } else { s.Blurred.Add(scan); blurred++; }
            if (was == Found.Hidden) fresh++; if (was != Found.Landing && StageOf(s) == Found.Landing) landing++;
            if (s.Clear.Contains(Scan.Night) && s.Clear.Contains(Scan.Atmosphere) && s.Clear.Contains(Scan.Heat)) s.TruthKnown = true;
        }
        S.Knowledge += 1 + 0.4 * (clear + blurred); S.Scanning = null; S.Pass = null;
        LastScan = scan; Tell("scan", landing > 0 ? "landing" : fresh > 0 ? "trace" : clear + blurred == 0 ? "nothing" : blurred > clear ? "blurred" : "clear");
    }

    public PassageDef? Passage(int from, int to) => Data.Passages.FirstOrDefault(p => (p.A == from && p.B == to) || (p.A == to && p.B == from));
    public Act GoTo(int world)
    {
        if (Free() is { Ok: false } no) return no;
        if (Busy) return Act.No("Not until this is finished.");
        if (world == S.World || Passage(S.World, world) is not { } p) return Act.No("We are already here.");
        if (Burn(p.Fuel) is { Ok: false } b) return b;
        S.HeadingFor = world; S.BusyFrom = _now; S.BusyUntil = _now + p.Days; return Act.Yes;
    }

    // ------------------------------------------------------------------ landings

    public Act CanLaunch(int siteId, int craftId)
    {
        if (Free() is { Ok: false } no) return no;
        if (S.HeadingFor >= 0) return Act.No("Not while we are under way.");
        if (Site(siteId) is not { } site || site.World != S.World) return Act.No("That site is on another world.");
        if (TeamAt(siteId) != null) return Act.No("A team is already there.");
        if (StageOf(site) != Found.Landing) return Act.No("One more layer, and we will know where to put her down.");
        if (site.Finds.Count == 0) return Act.No("There is nothing more here.");
        if (S.Teams.Count >= C.MaxTeams) return Act.No("Four teams are as many as we can listen to.");
        if (CraftOf(craftId) is not { Status: CraftStatus.Ready }) return Act.No("That craft isn't ready.");
        return Act.Yes;
    }

    public Act Launch(int siteId, int craftId)
    {
        if (CanLaunch(siteId, craftId) is { Ok: false } no) return no;
        var craft = CraftOf(craftId)!; var site = Site(siteId)!; var odds = LookBefore(site, craft.Fit);
        if (Burn(Data.Fits[craft.Fit].Fuel) is { Ok: false } b) return b;
        craft.Status = CraftStatus.Out; S.Landings++;
        var t = new TeamState { Id = S.NextId++, Craft = craftId, Site = siteId, World = site.World, Phase = TeamPhase.Descending, From = _now, Due = _now + C.Descend, Shown = Remember(site, odds) };
        S.Teams.Add(t); Tell("launch", "", t.Id, siteId); return Act.Yes;
    }

    Shown Remember(SiteState s, Odds o) => new()
    {
        Lo = o.Lo, Hi = o.Hi, Named = s.Hazards.Where(h => SightOf(s, h.Kind) == Sight.Clear).Select(h => h.Kind).ToList(),
        Missing = Enum.GetValues<Scan>().Where(x => SightOf(s, x) != Sight.Clear).ToList()
    };

    /// <summary>Give a team that has called in its next order (SUR-12).</summary>
    public Act Answer(int teamId, Order order)
    {
        if (S.Finished) return Act.No("The survey is over.");
        if (Team(teamId) is not { } t) return Act.No("That team is gone.");
        if (t.Phase != TeamPhase.Calling) return Act.No("They haven't called in yet.");
        switch (order)
        {
            case Order.Push:
                if (S.Leaving) return Act.No("The fleet is packing up.");
                if (Site(t.Site)!.Finds.Count == 0) return Act.No("There is nothing more here.");
                if (CasesLeft(t) == 0) return Act.No("Every case is full.");
                t.Shown = Remember(Site(t.Site)!, LookNow(t)); Work(t); return Act.Yes;
            case Order.Hold:
                t.Phase = TeamPhase.Holding; t.From = _now; t.Due = Math.Min(_now + C.Hold, Math.Max(_now + 0.5, t.MustLift)); t.Holds++; Quiet(t); return Act.Yes;
            default: Climb(t); return Act.Yes;
        }
    }

    void Quiet(TeamState t) { t.News = ""; t.BadNews = false; }
    void Work(TeamState t) { t.Phase = TeamPhase.Working; t.From = _now; t.Due = _now + RoundDays(CraftOf(t.Craft)!.Fit); Quiet(t); }
    void Call(TeamState t) { t.Phase = TeamPhase.Calling; t.From = _now; t.Due = double.MaxValue; Tell("call", t.News, t.Id, t.Site); }

    void Climb(TeamState t)
    {
        var o = LookNow(t); t.Shown = Remember(Site(t.Site)!, o); t.Shown.Lo = o.LiftLo; t.Shown.Hi = o.LiftHi;
        t.Phase = TeamPhase.Climbing; t.From = _now; t.Due = _now + C.Climb + (t.World == S.World && S.HeadingFor < 0 ? 0 : C.AwayClimb); t.Event = "";
        Tell("lifted", "", t.Id, t.Site);
        if (S.Recalled) return;
        if (Roll("lift").Unit() < o.RealLift) Accident(t, Blame(t, true, o), "", 0.35);
    }

    /// <summary>Which hazard did it, weighed by how much each was adding to the risk.</summary>
    Hazard Blame(TeamState t, bool lift, Odds o)
    {
        var site = Site(t.Site)!; var fit = CraftOf(t.Craft)!.Fit; double mid = t.Phase == TeamPhase.Working ? t.From + RoundDays(fit) / 2 : _now;
        var w = site.Hazards.Select(h => (h.Kind, W: Rate(site, h, fit, mid, RoundDays(fit), t.Rounds, t.Hurt) * (SightOf(site, h.Kind) == Sight.Clear ? C.KnownHelps : 1) * (lift ? Data.Hazards[h.Kind].Lift : 1))).Where(x => x.W > 0).ToList();
        if (w.Count == 0) return site.Hazards.Count > 0 ? site.Hazards[0].Kind : Hazard.Storm;
        double r = Roll("blame").Unit() * w.Sum(x => x.W); foreach (var x in w) { r -= x.W; if (r <= 0) return x.Kind; }
        return w[^1].Kind;
    }

    /// <summary>Something went wrong. The craft is damaged, or it is lost.</summary>
    void Accident(TeamState t, Hazard h, string choice, double lossScale = 1)
    {
        var d = Data.Hazards[h]; var site = Site(t.Site)!; double share = (t.Hurt ? C.HurtLoss : d.Lost) * lossScale;
        if (Roll("loss").Unit() < share) { Lose(t, h, choice); return; }
        t.Hurt = true; t.News = d.Hurt; t.BadNews = true; if (!site.Met.Contains(h)) site.Met.Add(h);
        if (t.Finds.Count > 0 && Roll("spill").Chance(0.3)) { t.Finds.RemoveAt(t.Finds.Count - 1); t.News += " One case is broken."; }
        Tell("hurt", t.News, t.Id, t.Site);
    }

    void Lose(TeamState t, Hazard h, string choice)
    {
        var d = Data.Hazards[h]; var site = Site(t.Site)!; var sh = t.Shown ?? new Shown();
        bool named = sh.Named.Contains(h) || choice != ""; Scan? skipped = !named && sh.Missing.Contains(d.Scan) ? d.Scan : null;
        CraftOf(t.Craft)!.Status = CraftStatus.Lost; S.Teams.Remove(t); if (!site.Met.Contains(h)) site.Met.Add(h);
        S.Losses.Add(new LossRecord { Craft = t.Craft, Site = t.Site, Day = _now, Cause = h, WasShown = named, Skipped = skipped, RiskLo = sh.Lo, RiskHi = sh.Hi, Choice = choice, Text = d.Gone });
        Tell("lost", d.Gone, t.Id, t.Site);
    }

    void EndRound(TeamState t)
    {
        var site = Site(t.Site)!; var fit = CraftOf(t.Craft)!.Fit; Quiet(t);
        var o = Look(site, fit, t.From + RoundDays(fit) / 2, t.Rounds, t.Hurt, t.RiskShift);
        if (Roll("risk").Unit() < o.Real) { Accident(t, Blame(t, false, o), ""); if (!S.Teams.Contains(t)) return; t.Rounds++; }
        else
        {
            var next = site.Finds.Count > 0 && CasesLeft(t) > 0 ? site.Finds[0] : null; t.Rounds++;
            double chance = next == null ? 0 : Math.Min(0.95, C.FindBase * Data.Fits[fit].Find + (next.Marked ? C.ScoutFinds : 0)) * (next.Deep && fit != CraftFit.DeepSampler ? C.DeepWithout : 1);
            if (next != null && Roll("find").Unit() < chance) { site.Finds.RemoveAt(0); t.Finds.Add(next); t.News = $"They have a {Data.Forms[next.Form].Name}."; }
            else t.News = next == null ? "They have been over all of it." : next.Deep && fit != CraftFit.DeepSampler ? "It lies deeper than they can reach." : "Nothing in the cases this time.";
            if (t.Rounds >= 2 && !site.TruthKnown) { site.TruthKnown = true; S.Knowledge += 2; t.News = Data.Truths[site.Truth].Learnt; }
        }
        if (_now >= t.MustLift - 0.01) { Tell("stay", "Supplies are out. They are lifting.", t.Id, t.Site); Climb(t); return; }
        if (!S.Leaving && MaybeEvent(t)) return;
        Call(t);
    }

    void Land(TeamState t)
    {
        var fit = Data.Fits[CraftOf(t.Craft)!.Fit]; t.Landed = _now; t.MustLift = _now + fit.Stay; Site(t.Site)!.Visits++;
        Tell("landed", "", t.Id, t.Site); if (S.Leaving) Climb(t); else Work(t);
    }

    void Home(TeamState t)
    {
        S.Teams.Remove(t); var craft = CraftOf(t.Craft)!; craft.From = _now; int kept = 0;
        if (t.Hurt) { craft.Status = CraftStatus.Damaged; craft.Until = 0; } else { craft.Status = CraftStatus.Turnaround; craft.Until = _now + C.Turnaround; }
        foreach (var f in t.Finds) if (Shelve(f, t.Site)) kept++;
        Tell("home", kept.ToString(), t.Id, t.Site);
    }
    /// <summary>Put a find on the lab's shelf. False when both Cradles are sealed and it can only be written down.</summary>
    bool Shelve(Find f, int site)
    {
        int cradle = Emptier(); if (cradle < 0) { S.Knowledge += 1 + 2 * f.Value; return false; } double wilts = Data.Forms[f.Form].Wilts;
        S.Samples.Add(new SampleState { Id = S.NextId++, Form = f.Form, Nature = f.Nature, Kind = f.Kind, Value = f.Value, Tell = f.Tell, Site = site, Cradle = cradle, Arrived = _now, Wilts = wilts > 0 ? _now + wilts : 0, Look = f.Look }); return true;
    }
    int Emptier()
    {
        int Load(int i) => S.Cradles[i].Pieces.Count + S.Samples.Count(s => s.Cradle == i);
        bool a = !S.Cradles[0].Sealed, b = !S.Cradles[1].Sealed; if (!a && !b) return -1; if (!a) return 1; if (!b) return 0; return Load(0) <= Load(1) ? 0 : 1;
    }

    // ------------------------------------------------------------------ the fleet's errands (SUR-22)

    public FleetRun? Run(string who) => S.Runs.FirstOrDefault(r => r.Who == who);
    public double HarvestTime => S.World == 3 ? C.HarvestNear : C.HarvestDays;
    public Act SendHarvester() => Send("harvester", HarvestTime, C.HarvestCost);
    public Act SendForge() => Send("forge", C.ForgeDays, C.ForgeCost);
    Act Send(string who, double days, double fuel)
    {
        if (Free() is { Ok: false } no) return no;
        if (Run(who) != null) return Act.No("She is already out.");
        if (who == "harvester" && S.Harvests >= C.HarvestRuns) return Act.No("Her scoops are worn through. That was all she had in her.");
        // A Harvester is the way out of low fuel, so it may dip into the margin, though never below the journey home.
        if (!CanAfford(fuel)) { if (who != "harvester" || _g.Stores.Fuel < Stores.ReturnFuel) return Burn(fuel); fuel = 0; }
        _g.Stores.Fuel -= fuel; FuelCheck();
        var r = Roll(who); double call = r.Chance(0.6) ? _now + days * r.Range(0.35, 0.65) : 0;
        S.Runs.Add(new FleetRun { Who = who, From = _now, Due = _now + days, CallDay = call }); if (who == "harvester") S.Harvests++; return Act.Yes;
    }
    void FleetCall(FleetRun r)
    {
        r.CallDay = 0; var pool = Data.Events.Where(e => e.Who == r.Who && !S.EventsSeen.Contains(e.Id)).ToList(); if (pool.Count == 0) return;
        var e = Roll("fleet").Pick(pool); S.EventsSeen.Add(e.Id); r.Event = e.Id; r.CalledAt = _now; Tell("fleetcall", e.Text);
    }
    void FleetHome(FleetRun r)
    {
        S.Runs.Remove(r);
        if (r.Who == "harvester") { _g.Stores.Fuel = Math.Min(100, _g.Stores.Fuel + C.HarvestFuel * r.Load); FuelCheck(); } else _g.Stores.Materials = Math.Min(100, _g.Stores.Materials + C.ForgeMaterials * r.Load);
        Tell("fleethome", r.Who);
    }
    /// <summary>Answer a Harvester or Forge that has called in.</summary>
    public Act ChooseFleet(string who, int choice)
    {
        if (Run(who) is not { Event: not "" } r || Data.Event(r.Event) is not { } e || choice < 0 || choice >= e.Choices.Count) return Act.No("Nobody is calling.");
        double left = Math.Max(1, r.Due - r.CalledAt); var o = Resolve(e.Choices[choice], null); r.Event = ""; r.News = o.Text; double days = 0;
        foreach (var fx in o.Fx) { var (k, v) = Split(fx); if (k == "load") r.Load *= Num(v); else if (k == "days") days += Num(v); else Common(k, v); }
        r.Due = _now + left + days; return Act.Yes;
    }

    public Act Repair(int craftId)
    {
        if (Free() is { Ok: false } no) return no;
        if (CraftOf(craftId) is not { Status: CraftStatus.Damaged } c) return Act.No("She doesn't need it.");
        if (_g.Stores.Materials < C.RepairMaterials) return Act.No("Not enough materials. Send the Forge.");
        _g.Stores.Materials -= C.RepairMaterials; c.Status = CraftStatus.Repairing; c.From = _now; c.Until = _now + C.RepairDays; return Act.Yes;
    }
    /// <summary>Fit out one more of the bare craft in the hangar.</summary>
    public Act Build(CraftFit fit)
    {
        if (Free() is { Ok: false } no) return no;
        if (S.Craft.Count(c => c.Status != CraftStatus.Lost) >= C.MaxCraft) return Act.No("The hangar has no more room.");
        if (_g.Stores.Materials < C.BuildMaterials) return Act.No("Not enough materials. Send the Forge.");
        _g.Stores.Materials -= C.BuildMaterials; S.Built++;
        S.Craft.Add(new CraftState { Id = S.NextId++, Fit = fit, Status = CraftStatus.Building, From = _now, Until = _now + C.BuildDays }); return Act.Yes;
    }

    // ------------------------------------------------------------------ going home

    /// <summary>Pack up. Teams come home with what they have, then the survey is over (RUN-03).</summary>
    public Act Leave()
    {
        if (S.Finished) return Act.No("The survey is over.");
        if (S.Leaving) return Act.Yes;
        S.Leaving = true; S.Scanning = null; S.Pass = null; S.HeadingFor = -1; S.BusyUntil = _now;
        foreach (var t in S.Teams.ToArray()) if (t.Phase is not (TeamPhase.Climbing or TeamPhase.Descending)) Climb(t);
        if (S.Teams.Count == 0) Finish();
        return Act.Yes;
    }
    /// <summary>Change your mind before the last team is aboard.</summary>
    public Act Stay() { if (!S.Leaving || S.Finished || S.Recalled) return Act.No("It is too late for that."); S.Leaving = false; return Act.Yes; }

    /// <summary>The gate is closing. Everyone comes home; what is still on the ground stays there (GAT-12).</summary>
    void Recall()
    {
        S.Recalled = true; S.Leaving = true; int left = 0;
        foreach (var t in S.Teams.ToArray())
        {
            if (t.Phase != TeamPhase.Climbing) { left += t.Finds.Count; t.Finds.Clear(); }
            Home(t);
        }
        Tell("recall", left > 0 ? "Some of the finds had to stay behind." : ""); Finish();
    }

    void Finish()
    {
        if (S.Finished) return;
        foreach (var r in S.Runs) { double done = Clamp((_now - r.From) / Math.Max(1, r.Due - r.From), 0, 1) * 0.6 * r.Load; if (r.Who == "harvester") _g.Stores.Fuel = Math.Min(100, _g.Stores.Fuel + C.HarvestFuel * done); else _g.Stores.Materials = Math.Min(100, _g.Stores.Materials + C.ForgeMaterials * done); }
        S.Runs.Clear(); S.Finished = true; S.FinishedDay = _now; S.Scanning = null; S.Pass = null; S.HeadingFor = -1; Tell("done", "");
    }

    /// <summary>What is coming home. Can be asked for at any time; the lab may still add to it on the way back.</summary>
    public SurveyResult Result() => new()
    {
        Life = S.Cradles.SelectMany(c => c.Pieces).OrderByDescending(p => p.Vigour).ToList(), Knowledge = Math.Round(S.Knowledge + S.Samples.Sum(s => 1 + 2 * s.Value), 1),
        CraftLost = S.Losses.Count, CradlesSealed = S.Cradles.Count(c => c.Sealed), Landings = S.Landings, ScansMade = S.Worlds.Sum(w => w.Passes.Count), Filled = Enum.GetValues<Want>().Where(w => Filled(w) != null).ToList(),
        DaysUsed = (S.Finished ? S.FinishedDay : _now) - S.ArrivalDay, Recalled = S.Recalled, Untested = S.Samples.Count
    };

    // ------------------------------------------------------------------ time

    /// <summary>Bring the survey up to the clock. Things happen in the order they fall due, however far time has jumped.</summary>
    public void Tick()
    {
        double clock = _g.Clock.Days;
        for (int guard = 0; guard < 2000 && !S.Finished; guard++)
        {
            double at = double.MaxValue; Action? act = null;
            void Consider(double day, Action a) { if (day < at) { at = day; act = a; } }
            double end = S.ArrivalDay + S.WindowDays;
            if (S.BusyUntil > 0 && S.Scanning != null) Consider(S.BusyUntil, EndScan);
            else if (S.HeadingFor >= 0) Consider(S.BusyUntil, () => { S.World = S.HeadingFor; S.HeadingFor = -1; Tell("arrived", ""); });
            foreach (var t in S.Teams)
                switch (t.Phase)
                {
                    case TeamPhase.Descending: Consider(t.Due, () => Land(t)); break;
                    case TeamPhase.Working: Consider(t.Due, () => EndRound(t)); break;
                    case TeamPhase.Holding: Consider(t.Due, () => EndHold(t)); break;
                    case TeamPhase.Calling: Consider(Math.Max(t.MustLift, t.From), () => { Tell("stay", "Supplies are out. They are lifting.", t.Id, t.Site); Climb(t); }); break;
                    case TeamPhase.Deciding: Consider(t.From + C.AnswerDays, () => Unanswered(t)); break;
                    case TeamPhase.Climbing: Consider(t.Due, () => Home(t)); break;
                }
            foreach (var c in S.Craft) if (c.Status is CraftStatus.Repairing or CraftStatus.Building or CraftStatus.Turnaround) Consider(c.Until, () => { bool say = c.Status != CraftStatus.Turnaround; c.Status = CraftStatus.Ready; if (say) Tell("craft", ""); });
            foreach (var r in S.Runs)
                if (r.Event != "") Consider(r.CalledAt + C.AnswerDays, () => ChooseFleet(r.Who, SafeChoice(Data.Event(r.Event)!)));
                else if (r.CallDay > 0) Consider(r.CallDay, () => FleetCall(r));
                else Consider(r.Due, () => FleetHome(r));
            foreach (var x in S.Samples) if (x.Wilts > 0 && x.Nature != Nature.Inert) Consider(x.Wilts, () => { x.Nature = Nature.Inert; x.Spoiled = true; x.Wilts = 0; Tell("wilt", "", 0, x.Site); });
            if (!S.WarnedEarly) Consider(end - S.WindowDays * C.WarnAt[0], () => { S.WarnedEarly = true; Tell("early", ""); });
            if (!S.WarnedLate) Consider(end - S.WindowDays * C.WarnAt[1], () => { S.WarnedLate = true; Tell("late", ""); });
            Consider(end, Recall);
            if (act == null || at > clock) break;
            _now = Math.Max(_now, at); act();
            if (S.Leaving && !S.Finished && S.Teams.Count == 0) Finish();
        }
        _now = Math.Max(_now, clock);
    }

    void EndHold(TeamState t)
    {
        var site = Site(t.Site)!; var unseen = site.Hazards.FirstOrDefault(h => SightOf(site, h.Kind) != Sight.Clear);
        if (t.News == "")
        {
            if (unseen != null) { site.Met.Add(unseen.Kind); t.News = $"From here they can see it for themselves: {Data.Hazards[unseen.Kind].Name}."; }
            else t.News = "They have rested, and watched the weather.";
        }
        if (_now >= t.MustLift - 0.01) { Tell("stay", "Supplies are out. They are lifting.", t.Id, t.Site); Climb(t); return; }
        Call(t);
    }

    /// <summary>The next thing that will happen, for the time line: day and what.</summary>
    public IEnumerable<(double day, string what, int id)> Ahead()
    {
        if (Busy) yield return (S.BusyUntil, S.Scanning != null ? "scan" : "arrive", 0);
        foreach (var t in S.Teams) if (t.Due < 1e9 && t.Phase is not (TeamPhase.Calling or TeamPhase.Deciding)) yield return (t.Due, t.Phase == TeamPhase.Climbing ? "home" : "team", t.Id);
        foreach (var r in S.Runs) if (r.Event == "") yield return (r.Due, r.Who, 0);
        foreach (var c in S.Craft) if (c.Status is CraftStatus.Repairing or CraftStatus.Building or CraftStatus.Turnaround) yield return (c.Until, "craft", c.Id);
    }
}

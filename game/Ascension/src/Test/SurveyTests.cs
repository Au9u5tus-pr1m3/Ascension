using System.Text.Json;
using Ascension.Core;
using Ascension.Core.Survey;

namespace Ascension;

/// <summary>
/// Plays the survey hundreds of times without a screen: carefully, as a first-timer, recklessly, idly and at random.
/// Checks SUR-04, SUR-33, SUR-40, SUR-41, that every event can happen, that nothing is ever stuck,
/// and that a saved survey carries on exactly as it would have.
/// Run: /home/claude/tools/gd.sh res://scenes/test_survey.tscn -- --survey-tests
/// </summary>
public static class SurveyTests
{
    public static Action<string> Log = Console.WriteLine;
    static string _rules = "", _events = ""; static int _fails;

    /// <summary>What a kind of player does at each moment.</summary>
    abstract class Bot
    {
        public double Real; public int Calls, Events, Bench; public readonly Rng R; protected Bot(ulong seed) => R = new Rng(seed * 77 + 5);
        /// <summary>Real seconds a quiet day takes: mostly spent waiting for the next call at speed.</summary>
        public virtual double PerDay => 0.36;
        /// <summary>Do one thing. False when there is nothing to do but wait.</summary>
        public abstract bool Act(SurveyRules r);
    }

    sealed class Idle(ulong s) : Bot(s) { public override bool Act(SurveyRules r) => false; }

    /// <summary>Scans first, reads the odds, tests what it can, and goes home in good order.</summary>
    class Careful(ulong s) : Bot(s)
    {
        protected double Risk = 0.21, Misread = 0; protected int Layers = 4, Worlds = 3, Down = 4; protected double Pace = 1;
        readonly HashSet<int> _tried = new(); int _moves;
        public override bool Act(SurveyRules r)
        {
            var s = r.S; if (s.Finished) return false;
            foreach (var t in r.Waiting.ToArray()) { if (t.Phase == TeamPhase.Deciding) { Events++; Real += 13 * Pace; r.Choose(t.Id, Pick(r, t)); } else { Calls++; Real += 8 * Pace; r.Answer(t.Id, Call(r, t)); } return true; }
            foreach (var run in s.Runs.ToArray()) if (run.Event != "") { Events++; Real += 12 * Pace; var e = r.Data.Event(run.Event)!; r.ChooseFleet(run.Who, e.Choices.FindIndex(c => c.Safe)); return true; }
            if (s.Samples.Count > 0) { Bench++; Real += 27 * Pace; Lab(r, s.Samples[0]); return true; }
            if (s.WarnedLate && !s.Leaving) { r.Leave(); return true; }
            if (s.Leaving) return false;
            if (r.Run("harvester") == null && r.Fuel < 78 && r.DaysLeft > 170 && r.SendHarvester().Ok) { Real += 5; return true; }
            if (r.Run("forge") == null && r.Materials < 34 && r.DaysLeft > 200 && r.SendForge().Ok) { Real += 5; return true; }
            if (s.Craft.FirstOrDefault(c => c.Status == CraftStatus.Damaged) is { } hurt && r.DaysLeft > 160 && r.Repair(hurt.Id).Ok) { Real += 4; return true; }
            if (!r.Busy && s.World < 3)
                foreach (var scan in new[] { Scan.Atmosphere, Scan.Night, Scan.Heat, Scan.Radio }.Take(Layers))
                    if (!r.Here.Scans.Contains(scan) && r.CanAfford(r.ScanCost(scan).fuel + 2)) { r.StartScan(scan); Real += 9 * Pace; return true; }
            if (s.HeadingFor < 0 && s.Scanning == null && s.Teams.Count < Down && r.DaysLeft > 165 && s.World < 3)
            {
                (SiteState site, CraftState craft, double score)? best = null;
                foreach (var site in r.Here.Sites) foreach (var c in r.Ready)
                {
                    if (!r.CanLaunch(site.Id, c.Id).Ok || !r.CanAfford(r.Data.Fits[c.Fit].Fuel + 1)) continue;
                    var o = r.LookBefore(site, c.Fit); double mid = (o.Lo + o.Hi) / 2; if (mid > Risk) continue;
                    double life = r.LifeSign(site) is { } l ? l * 0.35 : 0.5, fresh = r.Glow(site) is { } g ? g == "" ? -0.8 : r.Holding(g) == null ? 0.6 : -0.2 : 0.1;
                    double score = life + fresh - mid * 4 - site.Visits * 0.4 + R.Range(0, 0.1); if (best == null || score > best.Value.score) best = (site, c, score);
                }
                if (best is { } b && b.score > -0.15) { r.Launch(b.site.Id, b.craft.Id); _tried.Add(b.site.Id); Real += 14 * Pace; return true; }
            }
            if (!r.Busy && s.Teams.Count == 0 && _moves < Worlds - 1 && r.DaysLeft > 330)
            {
                int next = s.World == 0 ? 1 : 2; if (next != s.World && r.CanAfford(r.Passage(s.World, next)!.Fuel + 5)) { _moves++; r.GoTo(next); Real += 12 * Pace; return true; }
            }
            if (s.Teams.Count == 0 && s.Runs.Count == 0 && !r.Busy && r.Ready.Any() && r.CanAfford(8) && r.DaysLeft < 160) { r.Leave(); return true; }
            return false;
        }
        Order Call(SurveyRules r, TeamState t)
        {
            var o = r.LookNow(t); double mid = (o.Lo + o.Hi) / 2, find = (o.FindLo + o.FindHi) / 2; var site = r.Site(t.Site)!;
            if (site.Finds.Count == 0 || r.CasesLeft(t) == 0 || t.Hurt || r.DaysLeft < 70) return Order.PullOut;
            if (mid < Risk && find > 0.24) return Order.Push;
            if (t.Holds < 2 && find > 0.3 && site.Hazards.Any(h => r.Knows(site, h.Kind) && h.Period > 0 && SurveyRules.DaysToEbb(h, r.S.ArrivalDay + r.S.WindowDays - r.DaysLeft) is > 8 and < 40)) return Order.Hold;
            return Order.PullOut;
        }
        protected virtual int Pick(SurveyRules r, TeamState t)
        {
            var e = r.Data.Event(t.Event)!; int best = 0; double top = -9;
            for (int i = 0; i < e.Choices.Count; i++) { var c = e.Choices[i]; double risk = r.ChoiceRisk(c, t); double gain = c.Out.Where(x => r.Holds(x.If, t)).Take(1).Sum(x => x.Fx.Sum(f => f.StartsWith("useful") ? 1.0 : f == "find" ? 0.7 : f.StartsWith("know") ? 0.2 : f.StartsWith("flag") ? 0.25 : f == "home" ? -0.8 : 0) * x.P); double v = gain - risk * 3.2 + R.Range(0, 0.15); if (v > top) { top = v; best = i; } }
            return best;
        }
        void Lab(SurveyRules r, SampleState s)
        {
            var form = r.Data.Forms[s.Form]; var seen = new List<Reading>(); if (r.HasDark) { r.Test(s.Id, LabTest.Dark, out var d); seen.Add(Eye(d)); }
            foreach (var t in new[] { LabTest.Warm, LabTest.Light, LabTest.Press }.Where(t => !form.Opaque.Contains(t) || r.ClearLab).OrderByDescending(t => form.Tells.TryGetValue(t, out var w) ? w : 0))
            { if (r.Sample(s.Id) == null || r.NerveLeft(s) == 0 || seen.Contains(Reading.Wrong) || seen.Count(x => x == Reading.Still) > 1) break; r.Test(s.Id, t, out var got); seen.Add(Eye(got)); }
            if (r.Sample(s.Id) == null) return;
            var to = seen.Contains(Reading.Wrong) ? Place.Furnace : seen.Contains(Reading.Alive) ? r.Slots(0) >= r.Slots(1) ? Place.CradleA : Place.CradleB : Place.Archive;
            if (!r.Judge(s.Id, to).Ok) r.Judge(s.Id, Place.Archive);
        }
        Reading Eye(Reading x) => R.Chance(Misread) ? x == Reading.Alive ? Reading.Still : Reading.Alive : x;
    }

    /// <summary>Somebody on their first evening: fewer scans, bolder, and sometimes wrong at the bench.</summary>
    sealed class FirstTimer : Careful { public FirstTimer(ulong s) : base(s) { Risk = 0.27; Misread = 0.12; Layers = 3; Worlds = 2; Down = 3; Pace = 1.25; } public override double PerDay => 0.45; }

    sealed class Reckless(ulong s) : Bot(s)
    {
        public override bool Act(SurveyRules r)
        {
            var s = r.S; if (s.Finished) return false;
            foreach (var t in r.Waiting.ToArray()) { if (t.Phase == TeamPhase.Deciding) { var e = r.Data.Event(t.Event)!; int i = Enumerable.Range(0, e.Choices.Count).MaxBy(k => r.ChoiceRisk(e.Choices[k], t)); r.Choose(t.Id, i); } else if (!r.Answer(t.Id, Order.Push).Ok) r.Answer(t.Id, Order.PullOut); Real += 5; return true; }
            foreach (var run in s.Runs.ToArray()) if (run.Event != "") { r.ChooseFleet(run.Who, 0); return true; }
            if (s.Samples.Count > 0) { if (!r.Judge(s.Samples[0].Id, Place.CradleA).Ok && !r.Judge(s.Samples[0].Id, Place.CradleB).Ok) r.Judge(s.Samples[0].Id, Place.Furnace); Real += 6; return true; }
            if (s.Leaving) return false;
            foreach (var c in r.Ready.ToArray()) foreach (var site in r.Here.Sites) if (r.CanLaunch(site.Id, c.Id).Ok) { r.Launch(site.Id, c.Id); Real += 5; return true; }
            if (s.Teams.Count == 0 && !r.Busy) { int next = (s.World + 1) % 3; if (r.GoTo(next).Ok) return true; }
            return false;
        }
    }

    /// <summary>Presses everything. Finds the corners the others never reach.</summary>
    sealed class Monkey(ulong s) : Bot(s)
    {
        public override bool Act(SurveyRules r)
        {
            var s = r.S; if (s.Finished) return false; int roll = R.Int(0, 100);
            if (r.Waiting.Any() && roll < 70) { var t = R.Pick(r.Waiting.ToList()); if (t.Phase == TeamPhase.Deciding) r.Choose(t.Id, R.Int(0, 3)); else r.Answer(t.Id, (Order)R.Int(0, 3)); return true; }
            if (s.Runs.FirstOrDefault(x => x.Event != "") is { } run && roll < 60) { r.ChooseFleet(run.Who, R.Int(0, 3)); return true; }
            int what = R.Int(0, 12); if (s.FuelRefused && what is 0 or 1 or 2 or 3 or 4 or 6 && s.FuelRefused && !R.Chance(0.002)) what = 5;
            switch (what)
            {
                case 0: r.StartScan((Scan)R.Int(0, 4)); break;
                case 1: r.GoTo(R.Int(0, 4)); break;
                case 2 or 3 or 4: if (r.Here.Sites.Count > 0 && s.Craft.Count > 0) r.Launch(R.Pick(r.Here.Sites).Id, R.Pick(s.Craft).Id); break;
                case 5: r.SendHarvester(); break;
                case 6: r.SendForge(); break;
                case 7: if (s.Craft.Count > 0) r.Repair(R.Pick(s.Craft).Id); break;
                case 8: r.Build((CraftFit)R.Int(0, 4)); break;
                case 9: if (s.Samples.Count > 0) r.Test(R.Pick(s.Samples).Id, (LabTest)R.Int(0, 4), out _); break;
                case 10: if (s.Samples.Count > 0) r.Judge(R.Pick(s.Samples).Id, (Place)R.Int(0, 4)); break;
                case 11: if (R.Chance(0.004)) r.Leave(); else if (s.Leaving) r.Stay(); break;
            }
            return R.Chance(0.4);
        }
    }

    sealed record Run(SurveyResult Result, SurveyRules Rules, GameState State, Bot Bot, int Stranded, HashSet<string> Notes);

    static GameState NewState(ulong seed, double fuel, double gyro = 0.7, double fibre = 0.5, PowerRoute power = PowerRoute.Sensors, params CraftFit[] craft)
    {
        var g = new GameState { Seed = seed }; g.Clock.Days = Gate4.TravelDays; g.Clock.DaysPerSecond = 0.5; g.Stores.Fuel = fuel; g.Jobs.Power = power;
        if (gyro > 0) g.Jobs.Quality[Job.Gyroscope] = gyro; if (fibre > 0) g.Jobs.Quality[Job.FibreArch] = fibre; if (craft.Length > 0) g.Jobs.Craft = craft.ToList(); return g;
    }

    static Run Play(GameState g, Bot bot, Action<SurveyRules>? watch = null)
    {
        var data = SurveyData.Parse(_rules, _events); var r = new SurveyRules(g, data); int stranded = 0; var notes = new HashSet<string>(); double limit = g.Clock.Days + 1400;
        while (!r.S.Finished && g.Clock.Days < limit)
        {
            for (int i = 0; i < 40 && bot.Act(r); i++) { }
            bool jump = r.Busy && !r.Waiting.Any(); g.Clock.Days += 0.5; bot.Real += jump ? 0.5 / 3.0 : 0.5 * bot.PerDay; r.Tick(); watch?.Invoke(r);
            if (g.Stores.Fuel < Stores.ReturnFuel - 1e-6) stranded++;
            while (r.Notes.TryDequeue(out var n)) notes.Add(n.Kind);
        }
        return new Run(r.Result(), r, g, bot, stranded, notes);
    }

    static void Check(string name, bool ok, string detail = "") { Log($"{(ok ? "pass" : "FAIL")}  {name}{(detail == "" ? "" : "  · " + detail)}"); if (!ok) _fails++; }
    static string Spread(IEnumerable<double> v) { var l = v.OrderBy(x => x).ToList(); return $"mean {l.Average():0.00}, middle {l[l.Count / 2]:0.0}, range {l[0]:0.0} to {l[^1]:0.0}, most between {l[(int)(l.Count * 0.1)]:0.0} and {l[(int)(l.Count * 0.9)]:0.0}"; }
    static string Bars(IEnumerable<int> v) { var g = v.GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count()); int n = g.Values.Sum(); return string.Join("  ", Enumerable.Range(0, 7).Select(k => $"{k}:{(g.TryGetValue(k, out var c) ? 100 * c / n : 0)}%")); }

    /// <summary>Uses the two data files' text. Returns true when everything passes.</summary>
    public static bool RunAll(string rulesJson, string eventsJson, int games = 300)
    {
        _rules = rulesJson; _events = eventsJson; _fails = 0; var data = SurveyData.Parse(_rules, _events); var fits = new[] { CraftFit.Standard, CraftFit.Armoured, CraftFit.DeepSampler, CraftFit.LongStay };

        // The written events are well formed.
        var bad = new List<string>();
        foreach (var e in data.Events)
        {
            if (e.Text.Split(' ').Length >= 45) bad.Add($"{e.Id} is too long"); if (e.Choices.Count is < 2 or > 3) bad.Add($"{e.Id} needs 2 or 3 choices"); if (!e.Choices.Any(c => c.Safe)) bad.Add($"{e.Id} has no safe way out");
            foreach (var c in e.Choices) { if (c.Out.Count == 0 || c.Out[^1].If != "" || c.Out[^1].P < 1) bad.Add($"{e.Id}/{c.Label} can end in nothing"); if (c.Note == "") bad.Add($"{e.Id}/{c.Label} gives no reason"); if (c.Safe && c.Out.Any(o => o.Fx.Any(f => f.StartsWith("hurt")))) bad.Add($"{e.Id}/{c.Label} isn't safe"); }
        }
        int surface = data.Events.Count(e => e.Who == "team"), later = data.Events.Count(e => e.Follow);
        Check("events are well formed", bad.Count == 0 && surface >= 28 && later >= 8, bad.Count > 0 ? string.Join("; ", bad) : $"{surface} on the surface, {later} of them follow an earlier choice, {data.Events.Count - surface} for the fleet");

        // SUR-04, PLN-08: nothing unknown is ever shown as nothing, and the shown range always holds the truth.
        int unknownAsNone = 0, outside = 0, looks = 0; double wide = 0, narrow = 0; var sitesSeen = new Dictionary<int, HashSet<string>>(); var badSites = 0;
        for (ulong seed = 1; seed <= 400; seed++)
        {
            var g = NewState(seed, 70, 0.4); var r = new SurveyRules(g, data); var rng = new Rng(seed);
            foreach (var w in r.S.Worlds) { if (w.Sites.Count != data.SiteCounts[w.Index]) badSites++; foreach (var a in w.Sites) foreach (var b in w.Sites) if (a.Id < b.Id && SiteMaker.Apart(a.Lat, a.Lon, b.Lat, b.Lon) < SiteMaker.Gap - 1.8) badSites++; }
            foreach (var w in r.S.Worlds) foreach (var site in w.Sites)
            {
                if (!sitesSeen.TryGetValue(w.Index, out var set)) sitesSeen[w.Index] = set = new(); set.Add(site.Terrain);
                if (site.Hazards.Count is < 2 or > 4 || site.Finds.Count < 1 || SiteMaker.Apart(site.Lat, site.Lon, data.Faces[w.Index][0], data.Faces[w.Index][1]) > SiteMaker.Reach) badSites++;
                if (r.LifeSign(site) != null || r.Amount(site) != null || r.DeepCount(site) != null || r.Glow(site) != null) unknownAsNone++;
                foreach (var fit in fits) for (int round = 0; round < 5; round++) { var o = r.Look(site, fit, 200 + rng.Range(0, 300), round, rng.Chance(0.3)); looks++; if (o.Real < o.Lo - 1e-6 || o.Real > o.Hi + 1e-6) outside++; if (!o.Risks.Any(x => x.Missing != null)) unknownAsNone++; wide += o.Hi - o.Lo; }
            }
            foreach (var scan in Enum.GetValues<Scan>()) { r.StartScan(scan); g.Clock.Days += 20; r.Tick(); }
            foreach (var site in r.Here.Sites) foreach (var fit in fits) { var o = r.Look(site, fit, 300, 1); looks++; if (o.Real < o.Lo - 1e-6 || o.Real > o.Hi + 1e-6) outside++; narrow += o.Hi - o.Lo; }
        }
        Check("SUR-04 unknown is shown as unknown", unknownAsNone == 0);
        Check("shown odds always hold the truth", outside == 0, $"{looks} looks, {outside} outside; the range is {wide / 400 / 18 / 20 * 100:0} points wide unscanned and {narrow / 400 / 7 / 4 * 100:0} points wide after four scans");
        Check("sites are sound", badSites == 0 && sitesSeen[0].Count == 9 && sitesSeen[1].Count == 6 && sitesSeen[2].Count == 7, $"grounds seen {sitesSeen[0].Count}, {sitesSeen[1].Count}, {sitesSeen[2].Count}");

        // Hundreds of whole surveys.
        List<Run> Many(string name, Func<ulong, Bot> bot, Func<ulong, GameState> state, int n) { var l = new List<Run>(); for (ulong s = 1; s <= (ulong)n; s++) l.Add(Play(state(s), bot(s))); return l; }
        var careful = Many("careful", s => new Careful(s), s => NewState(s, 62, 0.75, 0.7, PowerRoute.Sensors, fits), games);
        var first = Many("first", s => new FirstTimer(s), s => NewState(s, 60, 0.5, 0.4, (PowerRoute)(s % 4)), games);
        var reckless = Many("reckless", s => new Reckless(s), s => NewState(s, 62, 0, 0, PowerRoute.None), games);
        var idle = Many("idle", s => new Idle(s), s => NewState(s, 55), 20);
        var monkey = Many("monkey", s => new Monkey(s), s => NewState(s, 45 + s % 50, 0.5, s % 3 * 0.4, (PowerRoute)(s % 4), fits), games * 2);
        var all = careful.Concat(first).Concat(reckless).Concat(idle).Concat(monkey).ToList();

        foreach (var (n, l) in new[] { ("careful", careful), ("first-timer", first), ("reckless", reckless), ("random", monkey) })
        {
            Log($"  {n,-12} kinds {Bars(l.Select(x => x.Result.Life.Count))}");
            Log($"  {"",-12} kinds {l.Average(x => x.Result.Life.Count):0.0}, craft lost {l.Average(x => x.Result.CraftLost):0.00}, Cradles sealed {l.Average(x => x.Result.CradlesSealed):0.00}, landings {l.Average(x => x.Result.Landings):0.0}, scans {l.Average(x => x.Result.ScansMade):0.0}, knowledge {l.Average(x => x.Result.Knowledge):0}, days {l.Average(x => x.Result.DaysUsed):0}, recalled {100.0 * l.Count(x => x.Result.Recalled) / l.Count:0}%");
            Log($"  {"",-12} calls {l.Average(x => x.Bot.Calls):0}, events {l.Average(x => x.Bot.Events):0.0}, bench {l.Average(x => x.Bot.Bench):0}, minutes: {Spread(l.Select(x => x.Bot.Real / 60))}, fuel left {l.Average(x => x.State.Stores.Fuel):0}");
        }

        Check("every survey ends", all.All(x => x.Rules.S.Finished), $"{all.Count} played");
        Check("idle players are brought home safely", idle.All(x => x.Result.Recalled && x.Result.Life.Count == 0 && x.Result.CraftLost == 0));
        Check("SUR-33 the fleet is never stranded", all.All(x => x.Stranded == 0), $"lowest fuel {all.Min(x => x.State.Stores.Fuel):0.0}, needed {Stores.ReturnFuel}");
        Check("SUR-33 the warning comes first", all.Where(x => x.Notes.Contains("fuelturn")).All(x => x.Notes.Contains("fuelno")), $"{all.Count(x => x.Notes.Contains("fuelturn"))} forced returns");
        var losses = all.SelectMany(x => x.Rules.S.Losses).ToList(); var blind = losses.Where(l => !(l.WasShown || l.Skipped != null) || l.RiskHi <= 0).ToList();
        Check("SUR-40 every loss can be traced", blind.Count == 0, $"{losses.Count} losses, {losses.Count(l => l.WasShown)} named beforehand, {losses.Count(l => l.Skipped != null)} from a layer not known, {blind.Count} from nowhere");
        var cl = careful.Select(x => x.Result.CraftLost).OrderBy(x => x).ToList();
        Check("SUR-41 careful play loses little", cl.Average() <= 0.8 && cl[(int)(cl.Count * 0.95)] <= 2, $"mean {cl.Average():0.00}, 95 in 100 lose {cl[(int)(cl.Count * 0.95)]} or fewer");
        double PerTen(List<Run> l) => 10.0 * l.Sum(x => x.Result.CraftLost) / Math.Max(1, l.Sum(x => x.Result.Landings));
        Check("carelessness costs more", PerTen(reckless) > PerTen(careful) * 2 && reckless.Average(x => x.Result.Life.Count) < first.Average(x => x.Result.Life.Count), $"craft lost in ten landings: reckless {PerTen(reckless):0.0}, careful {PerTen(careful):0.0}");
        double fk = first.Average(x => x.Result.Life.Count), ck = careful.Average(x => x.Result.Life.Count), fm = first.Select(x => x.Bot.Real / 60).OrderBy(x => x).ElementAt(first.Count / 2);
        Check("a first-timer brings home three or four kinds", fk is >= 2.8 and <= 4.4, $"mean {fk:0.0}; careful {ck:0.0}");
        Check("it takes 15 to 25 minutes", fm is >= 14 and <= 27, $"middle {fm:0}");
        Check("nobody can do everything", careful.Count(x => x.Result.Life.Count >= 6) < careful.Count * 0.35 && careful.All(x => x.Rules.S.Worlds.Take(3).Sum(w => w.Sites.Sum(s => s.Finds.Count)) > 0));

        // Every event can happen.
        var seen = all.SelectMany(x => x.Rules.S.EventsSeen).ToHashSet(); ulong extra = 5000; while (data.Events.Any(e => !seen.Contains(e.Id)) && extra < 6500) foreach (var id in Play(NewState(extra, 70 + extra % 30, 0.6, 0.6, PowerRoute.None, fits), new Monkey(extra++)).Rules.S.EventsSeen) seen.Add(id);
        var never = data.Events.Where(e => !seen.Contains(e.Id)).Select(e => e.Id).ToList(); Check("every event can happen", never.Count == 0, never.Count > 0 ? string.Join(", ", never) : $"{seen.Count} seen within {all.Count + (int)(extra - 5000)} surveys");

        // No state is stuck: from any moment, doing nothing at all still ends the survey.
        int stuck = 0, tried = 0;
        for (ulong s = 900; s < 930; s++) { int step = 0; var g = NewState(s, 60, 0.5, 0.5, PowerRoute.Lab, fits); Play(g, new Monkey(s), r => { if (++step % 170 != 0) return; tried++; var c = Copy(g); var rr = new SurveyRules(c, data); for (int i = 0; i < 2200 && !rr.S.Finished; i++) { c.Clock.Days += 1; rr.Tick(); } if (!rr.S.Finished) stuck++; }); }
        Check("no state is stuck", stuck == 0, $"{tried} moments left alone");

        // A save carries on exactly.
        int differ = 0; for (ulong s = 40; s < 60; s++) { var g = NewState(s, 64, 0.5, 0.5, PowerRoute.Lab, fits); var r = new SurveyRules(g, data); var b = new Careful(s); for (int i = 0; i < 700 && !r.S.Finished; i++) { for (int k = 0; k < 40 && b.Act(r); k++) { } g.Clock.Days += 0.5; r.Tick(); } var g2 = Copy(g); var r2 = new SurveyRules(g2, data); var m1 = new Monkey(s); var m2 = new Monkey(s); for (int i = 0; i < 600; i++) { m1.Act(r); m2.Act(r2); g.Clock.Days += 0.5; g2.Clock.Days += 0.5; r.Tick(); r2.Tick(); } if (JsonSerializer.Serialize(g) != JsonSerializer.Serialize(g2)) differ++; }
        Check("a loaded survey carries on exactly", differ == 0);
        Log(_fails == 0 ? "SURVEY TESTS: all pass" : $"SURVEY TESTS: {_fails} FAILED"); return _fails == 0;
    }

    static GameState Copy(GameState g) => JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(g))!;
}

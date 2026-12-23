using Ascension.Core.Survey;

namespace Ascension.Core.Land;

/// <summary>Plays a whole visit without a picture, for balance: walks the ways, reads and takes, hands things over, and turns back when it thinks fit.</summary>
public sealed class LandPilot
{
    /// <summary>How careful it is: 0 stays to the end, 1 turns back at the first warning. And how often it bothers to read before it takes.</summary>
    public double Care = 0.6, Reads = 0.8; readonly Rng _r; public double Walked;
    public LandPilot(ulong seed) => _r = new Rng(seed);

    public LandTale Play(LandRun run, Relief land, List<FindSpot> finds, List<LandPlace> places)
    {
        var way = new LandWay(land, land.Sea > -900 ? land.Sea + land.Tide * 0.25f : -1000); List<(float X, float Z)> route = new(); int leg = 0; (float, float) aim = (1e9f, 0); Strike? dodge = null; float x = 0, z = 6; var left = finds.Where(f => !f.Extra || _r.Chance(0.8)).ToList(); double dt = 0.1; bool home = false; FindSpot? goal = null; double busy = 0; string doing = "";
        while (run.End == null)
        {
            double turn = run.W.Warn + (1 - Care) * (0.98 - run.W.Warn), back = Math.Sqrt(x * x + z * z) * 1.45 / (run.Data.Walk.Hurry * run.Pace * 0.86); if (!home && (run.Danger > turn || run.Left + run.W.Grace * 0.3 < back * (1 + 0.7 * Care) || run.Body < 0.18 + 0.22 * Care)) home = true;
            bool den = places.Any(p => p.Shelter && Dist(p.X, p.Z, x, z) < 13); var s = new LandSense { X = x, Z = z, Y = land.Near(x, z), Aboard = x * x + z * z < 6 * 6, Sheltered = den, Loud = 0.4f, Speed = 3 }; if (land.Sea > -900) { float sea = land.Sea + land.Tide * run.Tide; s.Wade = Math.Max(0, sea - s.Y); }
            run.Step(dt, s); while (run.Notes.TryDequeue(out var nt)) if (nt.What.StartsWith("warn_") && _r.Chance(0.5 + 0.35 * Care)) dodge = run.Strikes.FirstOrDefault(q => q.Id == nt.Id); if (dodge != null) { double dd = Dist(dodge.X, dodge.Z, x, z); if (dodge.Landed && dodge.Lasts <= 0 || run.Time > dodge.At + dodge.Lasts || dd > dodge.Radius + 1) dodge = null; else { double v = run.Data.Walk.Hurry * run.Pace * dt; dd = Math.Max(dd, 0.1); x += (float)((x - dodge.X) / dd * v); z += (float)((z - dodge.Z) / dd * v); Walked += v; continue; } } if (run.End != null) break; if (busy > 0) { busy -= dt; if (busy <= 0 && goal != null) { if (doing == "read") { run.Learn(goal.Find); if (goal.Find.Deep) { run.Reward(goal.Find); left.Remove(goal); goal = null; } else if (goal.Find.Nature == Nature.Danger && _r.Chance(0.5)) { left.Remove(goal); goal = null; } else { busy = run.Data.Take.Seconds + 1; doing = "take"; } } else { if (run.Full) { if (_r.Chance(0.7)) run.Hand(); else run.Drop(); } run.Take(goal.Find, goal.Extra); left.Remove(goal); goal = null; } } continue; }
            if (home) { if (s.Aboard) { run.Leave(); break; } Go(0, 5); continue; }
            if (goal == null) { goal = left.OrderBy(f => Dist(f.X, f.Z, x, z) * (f.Extra ? 1.25 : 1) + _r.Range(0, 40)).FirstOrDefault(); if (goal == null) { home = true; continue; } }
            if (Dist(goal.X, goal.Z, x, z) < 1.6) { bool read = !run.Known(goal.Find) && (goal.Find.Deep || _r.Chance(Reads)); doing = read ? "read" : "take"; busy = read ? run.Data.Scan.Seconds + 1.5 : run.Data.Take.Seconds + 1; } else Go(goal.X, goal.Z);
        }
        return run.Tale(finds.Where(f => left.Contains(f)).Select(f => f.Find));
        void Go(float tx, float tz)
        {
            if (aim != (tx, tz)) { aim = (tx, tz); route = way.Find(x, z, tx, tz); leg = 0; if (route.Count == 0) route.Add((tx, tz)); } double v = run.Data.Walk.Hurry * run.Pace * 0.86 * dt; while (v > 0 && leg < route.Count) { double d = Dist(route[leg].X, route[leg].Z, x, z); if (d < 0.01) { leg++; continue; } double k = Math.Min(d, v); x += (float)((route[leg].X - x) / d * k); z += (float)((route[leg].Z - z) / d * k); v -= k; Walked += k; if (k >= d - 1e-6) leg++; }
        }
    }
    static double Dist(float a, float b, float c, float d) => Math.Sqrt((a - c) * (a - c) + (b - d) * (b - d));
}

/// <summary>Many landings played by many hands, and what came of them: how often he gets home, with what, and after how long.</summary>
public static class LandTests
{
    public static string Run(LandData d, SurveyData sd, int sites = 12, int each = 12, Func<ulong, WorldKind, Relief>? make = null)
    {
        var b = new System.Text.StringBuilder(); int bad = 0; void Fail(string s) { bad++; if (bad < 20) b.AppendLine("FAIL " + s); }
        foreach (int world in new[] { 0, 1, 2 })
        {
            var kind = world switch { 1 => WorldKind.Ice, 2 => WorldKind.Ember, _ => WorldKind.Living }; var land = new Dictionary<int, Relief>();
            foreach (var (name, care, reads) in new[] { ("careful", 0.9, 0.95), ("ordinary", 0.55, 0.75), ("greedy", 0.05, 0.4) })
            {
                int n = 0, fell = 0, near = 0; double got = 0, sent = 0, lost = 0, mins = 0, know = 0, walked = 0, body = 0;
                for (int s = 0; s < sites; s++)
                {
                    int nid = 1; var all = SiteMaker.Make((ulong)(100 + s / 4), Gate4System.Worlds[world], sd, () => nid++); var site = all[s % all.Count]; var o = new LandingOrder { Site = site, Day = s * 11 }; int key = s % 3; if (!land.TryGetValue(key, out var r)) land[key] = r = (make ?? Ground.Make)((ulong)(7 + key), kind); var (finds, places) = LandFinds.Place(r, o, d, sd);
                    if (finds.Count(f => !f.Extra) < Math.Min(site.Finds.Count, 3)) Fail($"{kind} site {s}: only {finds.Count(f => !f.Extra)} of {site.Finds.Count} finds could be placed"); foreach (var f in finds) if (f.Find.Form != Form.Swimmer && r.Pool(f.X, f.Z) is { } w && w > f.Y + 0.3f) Fail($"{kind} site {s}: a {f.Find.Form} under water");
                    for (int e = 0; e < each; e++)
                    {
                        var run = new LandRun(d, o); var p = new LandPilot((ulong)(s * 1000 + e * 7 + 1)) { Care = care, Reads = reads }; var res = p.Play(run, r, finds.Select(f => new FindSpot { Find = f.Find, Extra = f.Extra, X = f.X, Y = f.Y, Z = f.Z, Id = f.Id }).ToList(), places); n++; if (res.Fell) fell++; else if (run.Body < 0.35) near++; got += res.Brought.Count; sent += res.SentUp.Count; lost += res.Lost.Count; mins += res.Seconds / 60; know += res.Knowledge; walked += p.Walked; body += run.Body;
                        if (res.Brought.Count > d.Carriers) Fail("more carried than he has carriers"); if (res.Fell && res.Brought.Count > 0) Fail("he fell and still brought something"); if (!double.IsFinite(res.Knowledge)) Fail("knowledge is not a number");
                    }
                }
                b.AppendLine($"{kind,-7} {name,-9} fell {100.0 * fell / n,3:0}%  close {100.0 * near / n,3:0}%  brought {got / n:0.0}  sent up {sent / n:0.0}  lost {lost / n:0.0}  {mins / n,4:0.0} min  walked {walked / n:0} m  knowledge {know / n:0.0}  body {body / n:0.00}");
            }
        }
        b.AppendLine(bad == 0 ? "ALL WELL" : $"{bad} FAILURES"); return b.ToString();
    }
}

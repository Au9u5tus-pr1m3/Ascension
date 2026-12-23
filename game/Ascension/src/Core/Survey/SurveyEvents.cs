using System.Globalization;

namespace Ascension.Core.Survey;

/// <summary>Surface events: which can happen, what each choice risks, and what comes of it (SUR-23).</summary>
public sealed partial class SurveyRules
{
    /// <summary>Is this condition true? Every condition used by a choice is something the player can know.</summary>
    public bool Holds(string cond, TeamState? t)
    {
        if (cond == "") return true;
        foreach (var part in cond.Split('&'))
        {
            var p = part.Trim(); bool not = p.StartsWith('!'); if (not) p = p[1..];
            if (One(p, t) == not) return false;
        }
        return true;
    }

    bool One(string p, TeamState? t)
    {
        int gt = p.IndexOf('>');
        if (gt > 0) { double n = Num(p[(gt + 1)..]); return p[..gt] switch { "rounds" => t?.Rounds > n, "finds" => t?.Finds.Count > n, "holds" => t?.Holds > n, _ => false }; }
        var (k, v) = Split(p); var site = t == null ? null : Site(t.Site);
        return k switch
        {
            "scan" => site != null && SightOf(site, Enum.Parse<Scan>(v)) == Sight.Clear,
            "giant" => Seen(3, Enum.Parse<Scan>(v)),
            "fit" => t != null && CraftOf(t.Craft)?.Fit == Enum.Parse<CraftFit>(v),
            "flag" => t != null && t.Flags.Contains(v),
            "hazard" => site != null && site.Hazards.Any(h => h.Kind == Enum.Parse<Hazard>(v)),
            "known" => site != null && Knows(site, Enum.Parse<Hazard>(v)),
            "truth" => site != null && site.Truth == Enum.Parse<Truth>(v),
            "hurt" => t != null && t.Hurt,
            _ => throw new InvalidDataException($"Unknown condition '{p}'")
        };
    }

    static (string, string) Split(string s) { int i = s.IndexOf(':'); return i < 0 ? (s, "") : (s[..i], s[(i + 1)..]); }
    static double Num(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    bool Fits(EventDef e, TeamState t, SiteState s) =>
        e.Who == "team" && !S.EventsSeen.Contains(e.Id) && (e.Worlds == null || e.Worlds.Contains(s.World)) && (e.Terrains == null || e.Terrains.Contains(s.Terrain))
        && (e.Hazard == null || s.Hazards.Any(h => h.Kind == e.Hazard)) && Holds(e.Needs, t);

    /// <summary>Events that could happen to this team now.</summary>
    public List<EventDef> Possible(TeamState t) { var s = Site(t.Site)!; return Data.Events.Where(e => Fits(e, t, s)).ToList(); }

    bool MaybeEvent(TeamState t)
    {
        var pool = Possible(t); var later = pool.Where(e => e.Follow).ToList(); EventDef? e = null;
        if (later.Count > 0 && Roll("later").Chance(0.85)) e = Roll("which").Pick(later);
        else { var fresh = pool.Where(x => !x.Follow).ToList(); if (fresh.Count > 0 && !t.EventLast && Roll("event").Chance(C.EventChance)) e = Roll("which").Pick(fresh); }
        if (e == null) { t.EventLast = false; return false; }
        StartEvent(t, e); return true;
    }

    internal void StartEvent(TeamState t, EventDef e)
    {
        S.EventsSeen.Add(e.Id); t.Event = e.Id; t.EventLast = true; t.Phase = TeamPhase.Deciding; t.From = _now; t.Due = _now + C.AnswerDays; Tell("event", e.Text, t.Id, t.Site);
    }

    /// <summary>The chance that a choice ends badly, worked out from what the player knows (UI-12).</summary>
    public double ChoiceRisk(ChoiceDef c, TeamState? t)
    {
        double left = 1, bad = 0;
        foreach (var o in c.Out) { if (!Holds(o.If, t)) continue; double p = left * o.P; if (o.Fx.Any(f => f.StartsWith("hurt") || (f.StartsWith("load:") && Num(f[5..]) < 0.5))) bad += p; left -= p; if (left <= 1e-6) break; }
        return bad;
    }
    /// <summary>True when what would help this choice is in place.</summary>
    public bool Helped(ChoiceDef c, TeamState? t) => c.Helps != "" && c.Out.Count > 0 && c.Out[0].If != "" && Holds(c.Out[0].If, t);

    OutcomeDef Resolve(ChoiceDef c, TeamState? t)
    {
        var r = Roll("choice"); foreach (var o in c.Out) if (Holds(o.If, t) && (o.P >= 1 || r.Unit() < o.P)) return o;
        return c.Out[^1];
    }
    static int SafeChoice(EventDef e) { int i = e.Choices.FindIndex(c => c.Safe); return i < 0 ? e.Choices.Count - 1 : i; }

    void Unanswered(TeamState t) { var e = Data.Event(t.Event); if (e == null) { Call(t); return; } int i = SafeChoice(e); Choose(t.Id, i); if (Team(t.Id) is { } still && still.News != "") still.News = "No word from you, so they took the careful way. " + still.News; }

    /// <summary>Answer a team's event.</summary>
    public Act Choose(int teamId, int choice)
    {
        if (Team(teamId) is not { Phase: TeamPhase.Deciding } t || Data.Event(t.Event) is not { } e) return Act.No("They aren't asking anything.");
        if (choice < 0 || choice >= e.Choices.Count) return Act.No("There is no such choice.");
        var c = e.Choices[choice]; double risk = ChoiceRisk(c, t); var o = Resolve(c, t);
        t.Shown = Remember(Site(t.Site)!, new Odds { Lo = risk, Hi = risk }); t.Shown.Choice = c.Label; t.Event = ""; Quiet(t); t.News = o.Text;
        double days = 0; bool home = false; var site = Site(t.Site)!; var ground = Data.Terrain(site.Terrain); var main = Data.Kind(site.Kind)!;
        foreach (var fx in o.Fx)
        {
            var (k, v) = Split(fx); Form? form = k is "useful" or "danger" or "inert" && v != "" ? Enum.Parse<Form>(v) : null;
            // With every case full, something new pushes out the oldest thing aboard.
            void Pack(Find f) { if (CasesLeft(t) == 0 && t.Finds.Count > 0) t.Finds.RemoveAt(0); t.Finds.Add(f); }
            Find Made(Find f) { f.Id = S.NextId++ * 100 + 99; return f; }
            void Add(Nature n) => Pack(Made(SiteMaker.MakeFind(site, ground, main, n, t.Rounds + 1, false, Data, Roll("made"), form)));
            switch (k)
            {
                case "find": if (site.Finds.Count > 0) { Pack(site.Finds[0]); site.Finds.RemoveAt(0); } else Add(Nature.Inert); break;
                case "useful": Add(Nature.Useful); break;
                case "danger": Add(Nature.Danger); break;
                case "inert": Add(Nature.Inert); break;
                case "lose": for (int i = (int)Num(v); i > 0 && t.Finds.Count > 0; i--) t.Finds.RemoveAt(t.Finds.Count - 1); break;
                case "risk": t.RiskShift = Clamp(t.RiskShift + Num(v), -0.06, 0.14); break;
                case "flag": t.Flags.Add(v); break;
                case "days": days += Num(v); break;
                case "home": home = true; break;
                case "rich": for (int i = 0; i < (int)Num(v); i++) site.Finds.Insert(0, Made(SiteMaker.MakeFind(site, ground, main, Roll("rich").Chance(0.6) ? Nature.Useful : Nature.Inert, 3, false, Data, Roll("made")))); break;
                case "reveal":
                    var hid = site.Hazards.Where(h => SightOf(site, h.Kind) != Sight.Clear && (v == "" || h.Kind == Enum.Parse<Hazard>(v))).Select(h => h.Kind).ToList(); if (hid.Count > 0) site.Met.Add(hid[0]); break;
                case "stir":
                    var hz = Enum.Parse<Hazard>(v); if (site.Hazards.FirstOrDefault(h => h.Kind == hz) is { } st) st.Strength = Math.Min(1.35, st.Strength + 0.35); else if (site.Hazards.Count < 5) site.Hazards.Add(new HazardState { Kind = hz, Strength = 0.8, Period = Data.Hazards[hz].Period is { } p ? (p[0] + p[1]) / 2 : 0, Offset = Roll("stir").Unit() });
                    if (!site.Met.Contains(hz)) site.Met.Add(hz); break;
                case "calm": if (site.Hazards.FirstOrDefault(h => h.Kind == Enum.Parse<Hazard>(v)) is { } cm) cm.Strength *= 0.4; break;
                case "hurt":
                    var said = t.News; Accident(t, Enum.Parse<Hazard>(v), c.Label, t.Hurt ? 0.7 : 0.4); if (!S.Teams.Contains(t)) { Notes.Enqueue(new Note("result", said, t.Id, t.Site)); return Act.Yes; }
                    t.News = said; t.BadNews = true; break;
                default: Common(k, v); break;
            }
        }
        if (home || S.Leaving) { var said = t.News; Notes.Enqueue(new Note("result", said, t.Id, t.Site)); Climb(t); return Act.Yes; }
        if (days > 0) { t.Phase = TeamPhase.Holding; t.From = _now; t.Due = Math.Min(_now + days, Math.Max(_now + 0.5, t.MustLift)); } else { t.Phase = TeamPhase.Calling; t.From = _now; t.Due = double.MaxValue; }
        Notes.Enqueue(new Note("result", t.News, t.Id, t.Site)); return Act.Yes;
    }

    void Common(string k, string v)
    {
        switch (k)
        {
            case "fuel": double want = Num(v); _g.Stores.Fuel = want < 0 ? Math.Max(Math.Min(_g.Stores.Fuel, Stores.ReturnFuel), _g.Stores.Fuel + want) : Math.Min(100, _g.Stores.Fuel + want); FuelCheck(); break;
            case "mat": _g.Stores.Materials = Clamp(_g.Stores.Materials + Num(v), 0, 100); break;
            case "know": S.Knowledge += Num(v); break;
            default: throw new InvalidDataException($"Unknown effect '{k}'");
        }
    }
}

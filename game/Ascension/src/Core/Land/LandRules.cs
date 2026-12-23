using System.Text.Json;
using System.Text.Json.Serialization;
using Ascension.Core.Survey;

namespace Ascension.Core.Land;

public sealed class BodyNumbers { public float[] Stages { get; set; } = { 0.75f, 0.5f, 0.25f }; public float[] Pace { get; set; } = { 1, 0.94f, 0.82f, 0.66f }; public float[] Strain { get; set; } = { 0, 0.35f, 0.68f, 1 }; public float HealLander { get; set; } = 0.05f; public float Lava { get; set; } = 0.24f; public float HealShelter { get; set; } = 0.01f; public float ShelterTop { get; set; } = 0.7f; public float WaderDepth { get; set; } = 0.55f; public float DeepDepth { get; set; } = 1.15f; public float DeepHarm { get; set; } = 0.02f; }
public sealed class WalkNumbers { public float Speed { get; set; } = 2; public float Hurry { get; set; } = 4.3f; public float Limit { get; set; } = 455; }
public sealed class JetNumbers { /* metres a second each second, over and above the pull of the ground */ public float Push { get; set; } = 7.4f; public float Forward { get; set; } = 4; public float Seconds { get; set; } = 0.62f; public float Rest { get; set; } = 3.2f; public float Wait { get; set; } = 0.5f; }
public sealed class ScanNumbers { public float Seconds { get; set; } = 1.35f; public float Reach { get; set; } = 14; public float Pulse { get; set; } = 75; public float PulseEvery { get; set; } = 3.2f; }
public sealed class TakeNumbers { public float Seconds { get; set; } = 1.7f; public float Reach { get; set; } = 1.9f; public float Sting { get; set; } = 0.14f; }
public sealed class CrewNumbers { public int Count { get; set; } = 3; public float Walk { get; set; } = 0.95f; public float Hand { get; set; } = 2.2f; public float AskFirst { get; set; } = 130; public float AskEvery { get; set; } = 170; public int AskMost { get; set; } = 3; public float AskWait { get; set; } = 120; }
public sealed class WorldNumbers { public float Minutes { get; set; } = 14; public float Turn { get; set; } = 0.34f; public float Warn { get; set; } = 0.56f; public float Worse { get; set; } = 0.76f; public float Last { get; set; } = 0.92f; public float Grace { get; set; } = 75; public float Ambient { get; set; } = 0.0016f; public float Gravity { get; set; } = 11.6f; }
public sealed class HazardNumbers { public float From { get; set; } public float[] Every { get; set; } = { 0, 0 }; public float[] Near { get; set; } = { 0, 0 }; public float Warning { get; set; } public float Radius { get; set; } public float Harm { get; set; } public float Ambient { get; set; } public string Strike { get; set; } = ""; public bool Shelter { get; set; } public bool Drawn { get; set; } public float Lasts { get; set; } }
public sealed class CrawlerNumbers { public float Seconds { get; set; } = 165; public float Speed { get; set; } = 1.35f; public float Drill { get; set; } = 5.5f; public float Charge { get; set; } = 1; }
public sealed class DroneNumbers { public float Seconds { get; set; } = 120; public float Speed { get; set; } = 15; public float Mark { get; set; } = 0.8f; public float Reach { get; set; } = 70; }

/// <summary>Every number the ground plays by, from data/land.json.</summary>
public sealed class LandData
{
    public BodyNumbers Body { get; set; } = new(); public WalkNumbers Walk { get; set; } = new(); public JetNumbers Jets { get; set; } = new(); public ScanNumbers Scan { get; set; } = new(); public TakeNumbers Take { get; set; } = new(); public CrewNumbers Crew { get; set; } = new(); public CrawlerNumbers Crawler { get; set; } = new(); public DroneNumbers Drone { get; set; } = new();
    public int Carriers { get; set; } = 6; public int[] Extras { get; set; } = { 6, 9 }; public Dictionary<WorldKind, WorldNumbers> Worlds { get; set; } = new(); public Dictionary<Hazard, HazardNumbers> Hazards { get; set; } = new();
    static readonly JsonSerializerOptions O = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, Converters = { new JsonStringEnumConverter() } };
    public static LandData Parse(string json) => JsonSerializer.Deserialize<LandData>(json, O) ?? throw new InvalidDataException("land.json is empty");
}

/// <summary>What the ground needs to be told about him, each step.</summary>
public struct LandSense { public float X, Y, Z, Speed; public bool Sheltered, Aboard; /* water over his feet */ public float Wade; /* he is making light or noise: scanner, jets, running */ public float Loud; }

/// <summary>Something about to hit one place: it is announced, then it lands. Everything that can hurt him in one blow works like this.</summary>
public sealed class Strike { public int Id; public Hazard Hazard; public string Look = ""; public float X, Z, Radius, Harm, At, Lasts; public double Born; public bool Landed, Over; }

/// <summary>How bad it has become. The weather only ever gets worse while he is down.</summary>
public enum LandStage { Calm, Turning, Warning, Worse, Last, Over }

/// <summary>One thing for the picture, the sound or Atlas to act on.</summary>
public readonly record struct LandNote(string What, int Id = 0, float X = 0, float Z = 0, string Text = "");

/// <summary>
/// The rules of a visit on foot: how the danger grows, what it does to his body, what he may carry. Knows nothing of pictures or keys, so whole
/// landings can be played by a script in a moment. Same seed, same steps, same landing.
/// </summary>
public sealed class LandRun
{
    public readonly LandData Data; public readonly LandingOrder Order; public readonly WorldNumbers W; readonly Rng _r; readonly Dictionary<Hazard, double> _next = new(); int _id;
    public double Time { get; private set; } public float Body { get; private set; } = 1; public LandStage Stage { get; private set; } public LandEnd? End { get; private set; }
    public readonly List<(Find Find, bool Extra)> Carried = new(), Safe = new(); public readonly List<Strike> Strikes = new(); public readonly Queue<LandNote> Notes = new(); public readonly HashSet<Hazard> Met = new(); public double Knowledge; public readonly List<string> Read = new(); readonly HashSet<Find> _known = new();
    /// <summary>0 to 1: how far it has gone. At 1 the lander has to leave.</summary>
    public float Danger => (float)Math.Min(1, Time / _long); readonly double _long; /// <summary>Seconds from the first step to the moment the lander has to leave.</summary>
    public double Long => _long; public double Left => Math.Max(0, _long - Time);
    /// <summary>What the sky and the sea do, all 0 to 1 unless said.</summary>
    public float Storm, Wind = 0.3f, Rain, Dark, Murk, Chill; /* -1 to 1 */ public float Tide = -0.35f; public float Jet { get; private set; } = 1; float _jetWait; double _hurtSaid = -99; int _bodyStage;

    /// <summary>seconds: how long it lasts from beginning to end, when it is not a walk but a look through a machine's eyes.</summary>
    public LandRun(LandData d, LandingOrder o, double? seconds = null)
    {
        Data = d; Order = o; W = d.Worlds.TryGetValue(o.World, out var w) ? w : new(); _r = new Rng(Rng.Mix(o.GroundSeed, "run")); double hard = o.Site.Hazards.Count == 0 ? 1 : o.Site.Hazards.Average(h => h.Strength * Swell(h)); _long = W.Minutes * 60 * Math.Clamp(1.32 - 0.32 * hard, 0.82, 1.22) * (o.Fit == CraftFit.LongStay ? 1.18 : 1); if (seconds is { } sec) _long = sec;
        foreach (var h in o.Site.Hazards) if (d.Hazards.TryGetValue(h.Kind, out var n) && n.Every[0] > 0) _next[h.Kind] = -1;
    }
    /// <summary>How strong a hazard is today, 0.6 to 1.4: the survey says, or else its own slow swell does.</summary>
    double Swell(HazardState h) => Order.Site.Swells.TryGetValue(h.Kind, out var w) ? 0.6 + 0.8 * w : h.Period <= 0 ? 1 : 1 + 0.4 * Math.Sin(Math.PI * 2 * (Order.Day / h.Period + h.Offset));
    public HazardState? Of(Hazard h) => Order.Site.Hazards.FirstOrDefault(x => x.Kind == h);
    float Power(Hazard h) => Of(h) is { } s ? (float)(s.Strength * Swell(s)) : 0;
    static float Ease(float a, float b, float x) => Relief.Ease(a, b, x);
    void Tell(string what, int id = 0, float x = 0, float z = 0, string text = "") => Notes.Enqueue(new(what, id, x, z, text));

    /// <summary>One step of the world. dt in seconds, at most a tenth.</summary>
    public void Step(double dt, in LandSense s)
    {
        if (End != null) return; Time += dt; float d = Danger, t = (float)dt; Weather(d, t); Stages(d); Blows(dt, d, s); Harm(t, d, s); Jets(t);
        if (Time > _long + W.Grace) Finish(s.Aboard ? LandEnd.Home : LandEnd.Fell); else if (Body <= 0) Finish(LandEnd.Fell);
    }

    /// <summary>For review: begin this far on, as a share of the whole.</summary>
    public void Skip(float share) => Time = share * _long;

    void Weather(float d, float t)
    {
        float st = Power(Hazard.Storm), td = Power(Hazard.Tide), du = Power(Hazard.Dust), co = Power(Hazard.Cold), an = Power(Hazard.Animals); bool sky = Order.World != WorldKind.Ice; float last = Ease(W.Turn, W.Last, d);
        Storm = sky ? last * (st > 0 ? Math.Min(1, 0.72f + 0.28f * st) : 0.45f) : 0; Rain = Order.World == WorldKind.Living ? Ease(W.Warn - 0.04f, W.Worse, d) * (st > 0 ? 1 : 0.35f) : 0; Wind = sky ? 0.28f + 0.95f * last * (st > 0 ? 1 : 0.6f) : 0.06f; Dark = Math.Max(Storm * 0.75f, an > 0 ? 0.55f * last : 0); Murk = Math.Max(du > 0 ? 0.25f + 0.75f * last * Math.Min(1.2f, du) : 0, 0.45f * Rain); Chill = co > 0 ? 0.25f + 0.75f * last : Order.World == WorldKind.Ice ? 0.2f + 0.4f * last : 0;
        Tide = -0.45f + (td > 0 ? 1.45f : 0.75f) * Ease(0.05f, 0.95f, d) + 0.03f * MathF.Sin((float)Time * 0.05f);
    }

    void Stages(float d)
    {
        var want = d >= 1 ? LandStage.Over : d >= W.Last ? LandStage.Last : d >= W.Worse ? LandStage.Worse : d >= W.Warn ? LandStage.Warning : d >= W.Turn ? LandStage.Turning : LandStage.Calm; if (want <= Stage) return; Stage = want; Tell("stage", (int)want);
    }

    void Blows(double dt, float d, in LandSense s)
    {
        foreach (var h in Order.Site.Hazards)
        {
            if (!Data.Hazards.TryGetValue(h.Kind, out var n) || n.Every[0] <= 0 || d < n.From) continue; float grown = Relief.Clamp01((d - n.From) / Math.Max(0.05f, 1 - n.From)), every = Relief.Mix(n.Every[0], n.Every[1], grown) / Math.Max(0.5f, Power(h.Kind));
            if (n.Drawn) every *= Relief.Mix(1.7f, 0.55f, Relief.Clamp01(s.Loud)); double next = _next[h.Kind]; if (next < 0) { _next[h.Kind] = Time + every * _r.Range(0.35, 0.9); continue; } if (Time < next) continue; _next[h.Kind] = Time + every * _r.Range(0.7, 1.3); if (s.Aboard || s.Sheltered && n.Shelter) continue;
            double a = _r.Range(0, Math.PI * 2), away = n.Near[0] + (n.Near[1] - n.Near[0]) * Math.Pow(_r.Unit(), Relief.Mix(0.6f, 1.5f, grown)); var k = new Strike { Id = ++_id, Hazard = h.Kind, Look = n.Strike, X = s.X + (float)(Math.Cos(a) * away), Z = s.Z + (float)(Math.Sin(a) * away), Radius = n.Radius, Harm = n.Harm * (0.75f + 0.25f * (float)h.Strength), At = (float)(Time + n.Warning), Lasts = n.Lasts, Born = Time }; Strikes.Add(k); Tell("warn_" + n.Strike, k.Id, k.X, k.Z); if (Met.Add(h.Kind)) Tell("met", (int)h.Kind);
        }
        for (int i = Strikes.Count - 1; i >= 0; i--)
        {
            var k = Strikes[i]; float dx = s.X - k.X, dz = s.Z - k.Z, away = MathF.Sqrt(dx * dx + dz * dz); bool safe = s.Aboard || s.Sheltered && Data.Hazards[k.Hazard].Shelter;
            if (!k.Landed && Time >= k.At) { k.Landed = true; Tell("hit_" + k.Look, k.Id, k.X, k.Z); if (k.Lasts <= 0 && !safe && away < k.Radius) Wound(k.Harm * Relief.Mix(1, 0.45f, away / k.Radius), k.Hazard); }
            if (k.Landed && k.Lasts > 0 && Time < k.At + k.Lasts && !safe && away < k.Radius) Wound(k.Harm * (float)dt * 0.55f, k.Hazard, true);
            if (Time > k.At + k.Lasts + 4) { Strikes.RemoveAt(i); }
        }
    }

    void Harm(float t, float d, in LandSense s)
    {
        if (s.Aboard) { Body = Math.Min(1, Body + Data.Body.HealLander * t); BodyStage(); return; }
        float open = 0; if (!s.Sheltered) { float worst = 0; foreach (var h in Order.Site.Hazards) if (Data.Hazards.TryGetValue(h.Kind, out var n)) worst += n.Ambient * Power(h.Kind) * Ease(Math.Max(n.From, 0.02f), 1, d); worst = Math.Max(worst, 0.35f * Ease(W.Warn, 1, d)); open = W.Ambient * worst * (1 + 5.5f * Ease(W.Worse, 1, d)) + (d >= 1 ? 0.012f : 0); }
        if (s.Wade > Data.Body.DeepDepth) open += Data.Body.DeepHarm * (1 + s.Wade - Data.Body.DeepDepth); if (open > 0) Body -= open * t; else if (s.Sheltered && Body < Data.Body.ShelterTop) Body = Math.Min(Data.Body.ShelterTop, Body + Data.Body.HealShelter * t); BodyStage();
    }
    void Wound(float harm, Hazard by, bool slow = false) { Body -= harm; if (!slow || Time - _hurtSaid > 3) { _hurtSaid = Time; Tell("hurt", (int)by, harm); } BodyStage(); }
    /// <summary>He came down hard: metres a second as he touched.</summary>
    public void Drop_(float speed) { if (speed < 11) return; Body -= Math.Min(0.5f, (speed - 11) * 0.045f); Tell("landed", 0, speed); BodyStage(); }
    /// <summary>He has stepped into running rock.</summary>
    public void Scald(float harm) { Body -= harm; BodyStage(); }
    /// <summary>A harm that came from what he did, not from the sky.</summary>
    public void Sting(float share = 1) { Body -= Data.Take.Sting * share; Tell("sting"); BodyStage(); }
    void BodyStage() { int k = 0; foreach (var v in Data.Body.Stages) if (Body < v) k++; if (k > _bodyStage) Tell("body", k); else if (k < _bodyStage) Tell("mend", k); _bodyStage = k; }
    /// <summary>How fast he can go, how hot his seams run, and how badly his sight breaks up, for the body he has left.</summary>
    public float Pace => Between(Data.Body.Pace); public float Strain => Between(Data.Body.Strain); public float Sight => Ease(0.42f, 0.04f, Body);
    float Between(float[] v) { var s = Data.Body.Stages; if (Body >= s[0]) return Relief.Mix(v[1], v[0], Relief.Clamp01((Body - s[0]) / (1 - s[0]) * 2)); if (Body >= s[1]) return Relief.Mix(v[2], v[1], (Body - s[1]) / (s[0] - s[1])); if (Body >= s[2]) return Relief.Mix(v[3], v[2], (Body - s[2]) / (s[1] - s[2])); return v[3]; }

    // ------------------------------------------------ jets
    /// <summary>Burn the jets for this long. False when they are empty.</summary>
    public bool Burn(float t) { if (Jet <= 0) return false; Jet = Math.Max(0, Jet - t / Data.Jets.Seconds); _jetWait = Data.Jets.Wait; if (Jet <= 0) Tell("jet_empty"); return true; }
    void Jets(float t) { if ((_jetWait -= t) <= 0) Jet = Math.Min(1, Jet + t / Data.Jets.Rest); }

    // ------------------------------------------------ reading, taking, carrying
    public bool Known(Find f) => _known.Contains(f);
    /// <summary>He has read a thing with the scanner. Worth a little knowledge the first time.</summary>
    public void Learn(Find f) { if (_known.Add(f)) { Knowledge += 0.35 + 0.5 * f.Value; Tell("read"); } }
    public bool LearnPlace(string id, double worth) { if (Read.Contains(id)) return false; Read.Add(id); Knowledge += worth; Tell("place", 0, 0, 0, id); return true; }
    public bool Full => Carried.Count >= Data.Carriers;
    /// <summary>Put a find into a carrier. An unread dangerous one stings.</summary>
    public bool Take(Find f, bool extra) { if (Full) { Tell("full"); return false; } Carried.Add((f, extra)); if (f.Nature == Nature.Danger && !Known(f)) Sting(); Tell("took", Carried.Count); if (Full) Tell("full_now"); return true; }
    /// <summary>Put down the one worth least, to make room. Returns it.</summary>
    public (Find Find, bool Extra)? Drop() { if (Carried.Count == 0) return null; int i = 0; for (int k = 1; k < Carried.Count; k++) if (Worth(Carried[k].Find) < Worth(Carried[i].Find)) i = k; var o = Carried[i]; Carried.RemoveAt(i); Tell("dropped"); return o; }
    /// <summary>What he believes a thing is worth: he only knows what he has read.</summary>
    public double Worth(Find f) => !Known(f) ? 0.4 : f.Nature switch { Nature.Useful => 0.5 + f.Value, Nature.Inert => 0.2 + 0.2 * f.Value, _ => 0.1 };
    /// <summary>Everything he carries goes to the team, who take it up. What they have is safe.</summary>
    public int Hand() { int n = Carried.Count; Safe.AddRange(Carried); Carried.Clear(); if (n > 0) Tell("handed", n); return n; }
    public void Reward(Find f) { Safe.Add((f, true)); Tell("reward"); }

    /// <summary>He goes back aboard and the lander lifts.</summary>
    public void Leave() => Finish(LandEnd.Home); public void CallOff() => Finish(LandEnd.CalledOff);
    void Finish(LandEnd e) { if (End != null) return; End = e; Tell("end", (int)e); }
    public LandTale Tale(IEnumerable<Find> standing)
    {
        var o = new LandTale { How = Order.How, End = End ?? LandEnd.CalledOff, Seconds = Time, Knowledge = Math.Round(Knowledge, 2), Read = Read.ToList(), Met = Met.ToList() }; var here = o.End == LandEnd.Fell ? o.Lost : o.Brought; foreach (var (f, x) in Carried) { here.Add(f); if (x) o.Extra.Add(f); } foreach (var (f, x) in Safe) { o.SentUp.Add(f); if (x) o.Extra.Add(f); } foreach (var f in standing) if (Known(f)) o.Marked.Add(f); return o;
    }
}

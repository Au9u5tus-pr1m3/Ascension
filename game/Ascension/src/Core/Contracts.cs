// Shared rules-side types. Lead edits only. No Godot types in this folder.
namespace Ascension.Core;

/// <summary>Where the player is in the first expedition. Stages only ever move forwards.</summary>
public enum Stage
{
    Prologue, Waking, FirstWalk, Listen, Plot, Launch, Cruise, Braking, AtGate, Crossing,
    Arrival, Survey, Recall, ReturnCrossing, Homeward, Home, Grove, Free
}

/// <summary>The six hands-on jobs done during the flight.</summary>
public enum Job { Switchgear, Gyroscope, FibreArch, HeatExchange, Hangar, Airlock }

/// <summary>Where the spare power goes, chosen at the switchgear.</summary>
public enum PowerRoute { None, Engines, Sensors, Lab }

/// <summary>What one landing craft carries, fitted in the hangar.</summary>
public enum CraftFit { Standard, Armoured, DeepSampler, LongStay }

/// <summary>In-world time. One clock drives everything (TIM-01).</summary>
public sealed class Clock
{
    /// <summary>Earth year at the Waking (GAT-09).</summary>
    public const double WakingYear = 202060.0;
    public const double DaysPerYear = 365.25;

    /// <summary>Days since the Waking.</summary>
    public double Days { get; set; }
    /// <summary>1, 4 or 16, or 0 while paused.</summary>
    public int Speed { get; set; } = 1;
    /// <summary>In-world days that pass in one real second at speed 1. Set by the stage.</summary>
    public double DaysPerSecond { get; set; }
    /// <summary>Extra multiplier used by sleep.</summary>
    public double Boost { get; set; } = 1.0;

    public double EarthYear => WakingYear + Days / DaysPerYear;
    /// <summary>The Sun's angle on its lap, in radians (TIM-06).</summary>
    public double SolAngle => 2.136 + (EarthYear - 2052.0) / 36_000_000.0;

    public void Advance(double realSeconds) => Days += realSeconds * DaysPerSecond * Speed * Boost;
}

/// <summary>What the ship has to spend and what it brings home (RUN-30).</summary>
public sealed class Stores
{
    /// <summary>0 to 100. The return burn needs <see cref="ReturnFuel"/>.</summary>
    public double Fuel { get; set; } = 100;
    public double Materials { get; set; } = 40;
    public double Knowledge { get; set; }
    public const double ReturnFuel = 22;
}

/// <summary>How each job went. Quality is 0 to 1; a job never done stays absent.</summary>
public sealed class JobResults
{
    public Dictionary<Job, double> Quality { get; set; } = new();
    public PowerRoute Power { get; set; } = PowerRoute.None;
    /// <summary>One entry per landing craft made ready.</summary>
    public List<CraftFit> Craft { get; set; } = new() { CraftFit.Standard, CraftFit.Standard, CraftFit.Standard, CraftFit.Standard };

    public bool Done(Job j) => Quality.ContainsKey(j);
    public double Of(Job j) => Quality.TryGetValue(j, out var q) ? q : 0;
}

/// <summary>Everything that is saved.</summary>
public sealed class GameState
{
    public int Version { get; set; } = 1;
    public ulong Seed { get; set; } = 95;
    public string FleetName { get; set; } = "";
    public Stage Stage { get; set; } = Stage.Prologue;
    public Clock Clock { get; set; } = new();
    public Stores Stores { get; set; } = new();
    public JobResults Jobs { get; set; } = new();
    /// <summary>0 to 1: how well Gate 4's light was read (LIS).</summary>
    public double ListenQuality { get; set; }
    /// <summary>Facts learned at the observatory, by id.</summary>
    public List<string> ListenFacts { get; set; } = new();
    /// <summary>0 to 1 along the flight to the gate, or back.</summary>
    public double FlightProgress { get; set; }
    /// <summary>Survey state. Owned by src/Core/Survey. Null until arrival.</summary>
    public Survey.SurveyState? Survey { get; set; }
    /// <summary>Line ids already heard, so nothing repeats before its set is used up.</summary>
    public HashSet<string> Heard { get; set; } = new();
    public HashSet<string> Flags { get; set; } = new();
    /// <summary>Real seconds with the game open (TIM-05).</summary>
    public double OpenSeconds { get; set; }
}

/// <summary>Figures for the gate used in this build (lore file, section 10).</summary>
public static class Gate4
{
    public const double YearsLeft = 3.0;
    public const double RangeAu = 245;
    public const double TravelDays = 136;
    public const double SideAngleDeg = 36;
    public const double ApproachAngleDeg = 55;
    public static double DaysLeft(Clock c) => YearsLeft * Clock.DaysPerYear - c.Days;
}

/// <summary>Small seeded random source so the same seed always gives the same game.</summary>
public sealed class Rng
{
    ulong _s;
    public Rng(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL; Next(); Next(); }
    public ulong Next() { _s ^= _s << 13; _s ^= _s >> 7; _s ^= _s << 17; return _s * 0x2545F4914F6CDD1DUL; }
    public double Unit() => (Next() >> 11) * (1.0 / (1UL << 53));
    public double Range(double a, double b) => a + (b - a) * Unit();
    public int Int(int minInclusive, int maxExclusive) => minInclusive + (int)(Next() % (ulong)(maxExclusive - minInclusive));
    public bool Chance(double p) => Unit() < p;
    public T Pick<T>(IReadOnlyList<T> list) => list[Int(0, list.Count)];
    public static ulong Mix(ulong seed, string tag) { foreach (var ch in tag) seed = (seed ^ ch) * 0x100000001B3UL; return seed; }
}

/// <summary>What sort of place a world is. The picture, the scans and the landing risks all follow from it (PLN-05).</summary>
public enum WorldKind { Living, Ice, Ember, Giant }

/// <summary>One world in the system beyond Gate 4.</summary>
public sealed record WorldDef(int Index, string Name, WorldKind Kind, double RadiusKm, double OrbitAu, double GravityG, double SurfaceC, string Air, ulong Seed);

/// <summary>
/// The system beyond Gate 4: the far-side twin of HD 40307, a real orange dwarf 42 light-years from Sol,
/// so the observatory can recognise it (LIS-21). The outer giant and the moon are not in the catalogue.
/// </summary>
public static class Gate4System
{
    public const string StarName = "HD 40307";
    public const string StarType = "K2.5 V";
    public const double StarTempK = 4956;
    public const double DistanceLy = 42;
    public static readonly WorldDef[] Worlds =
    {
        new(0, "HD 40307 g", WorldKind.Living, 11800, 0.60, 1.18, 14, "nitrogen, oxygen, water vapour", 4001),
        new(1, "HD 40307 g I", WorldKind.Ice, 2100, 0.60, 0.19, -128, "trace oxygen", 4002),
        new(2, "HD 40307 f", WorldKind.Ember, 9900, 0.25, 1.05, 161, "carbon dioxide, sulphur", 4003),
        new(3, "Outer giant", WorldKind.Giant, 61000, 4.10, 1.6, -140, "hydrogen, helium", 4004),
    };
}

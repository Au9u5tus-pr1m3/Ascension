namespace Ascension.Core.Survey;

/// <summary>The four passes the Ark can make over a world. Each sees its own layer and nothing else (SUR-01).</summary>
public enum Scan { Atmosphere, Heat, Radio, Night }

/// <summary>What the Grove needs before anything will grow in it: five kinds of life, each from a place that offers one of these.</summary>
public enum Want { Water, Light, Heat, Depth, Dark }

/// <summary>What is known about whether a place could fill one of the five.</summary>
public enum Could { No, Maybe, Sure }

/// <summary>How far a place has been found: not at all, a trace under one layer, or somewhere a craft can be put down.</summary>
public enum Found { Hidden, Trace, Landing }

/// <summary>What can go wrong on the ground.</summary>
public enum Hazard { Storm, Tide, ThinIce, Vents, Toxins, Quakes, Animals, Dust, Cold }

/// <summary>The shape a living thing takes. Decides how it looks and how it answers the lab's tests.</summary>
public enum Form { Spore, Film, Shell, Seed, Swimmer, Frond, Crystal, Thread, Lantern }

/// <summary>What a sample really is. Never shown; the lab's evidence points to it.</summary>
public enum Nature { Useful, Inert, Danger }

/// <summary>What a landing site really is. Learnt by scanning, or by being there.</summary>
public enum Truth { Rich, Nursery, Garden, Dormant, Hunting, Graveyard, Mimic, Empty }

public enum TeamPhase { Descending, Working, Calling, Deciding, Holding, Climbing }
public enum CraftStatus { Ready, Out, Damaged, Repairing, Building, Turnaround, Lost }
public enum Order { Push, Hold, PullOut }
public enum LabTest { Warm, Light, Press, Dark }
/// <summary>Where a sample can be sent from the lab bench.</summary>
public enum Place { CradleA, CradleB, Archive, Furnace }
/// <summary>What the eye sees when a test is run. Murky means this kind of thing doesn't answer this test.</summary>
public enum Reading { Alive, Still, Wrong, Murky }

/// <summary>Everything about the survey that is saved. Plain data; the rules live in <see cref="SurveyRules"/>.</summary>
public sealed class SurveyState
{
    public ulong Seed { get; set; }
    /// <summary>Random draws made so far, so a loaded game carries on exactly as it would have.</summary>
    public ulong Rolls { get; set; }
    public double ArrivalDay { get; set; }
    /// <summary>Days the gate had left when the fleet arrived.</summary>
    public double WindowDays { get; set; }
    /// <summary>The world the Ark is orbiting.</summary>
    public int World { get; set; }
    /// <summary>The Ark is on its way here, or -1.</summary>
    public int HeadingFor { get; set; } = -1;
    public Scan? Scanning { get; set; }
    /// <summary>The pass that is being flown now.</summary>
    public PassState? Pass { get; set; }
    /// <summary>The Ark's own job (a scan or a passage) began and ends on these days.</summary>
    public double BusyFrom { get; set; }
    public double BusyUntil { get; set; }
    public List<WorldState> Worlds { get; set; } = new();
    public List<CraftState> Craft { get; set; } = new();
    public List<TeamState> Teams { get; set; } = new();
    public List<SampleState> Samples { get; set; } = new();
    public List<CradleState> Cradles { get; set; } = new();
    public List<FleetRun> Runs { get; set; } = new();
    public List<LossRecord> Losses { get; set; } = new();
    public HashSet<string> EventsSeen { get; set; } = new();
    public double Knowledge { get; set; }
    public int NextId { get; set; } = 1;
    public int Landings { get; set; }
    public int Built { get; set; }
    /// <summary>How often the Harvester has gone out.</summary>
    public int Harvests { get; set; }
    public bool WarnedEarly { get; set; }
    public bool WarnedLate { get; set; }
    public bool WarnedFuel { get; set; }
    /// <summary>The player has been told once that an order would strand the fleet (SUR-33).</summary>
    public bool FuelRefused { get; set; }
    /// <summary>The fleet is packing up: every team is on its way back and nothing new can start.</summary>
    public bool Leaving { get; set; }
    public bool Recalled { get; set; }
    public bool Finished { get; set; }
    public double FinishedDay { get; set; }
}

public sealed class WorldState
{
    public int Index { get; set; }
    public List<Scan> Scans { get; set; } = new();
    /// <summary>Every pass flown over this world, oldest first: a band round it that was looked at in one way.</summary>
    public List<PassState> Passes { get; set; } = new();
    public List<SiteState> Sites { get; set; } = new();
}

/// <summary>One pass: a ring swung over the globe. The band lies along the great circle whose pole this is.</summary>
public sealed class PassState
{
    public Scan Scan { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    /// <summary>Half the width of the band, in degrees.</summary>
    public double Half { get; set; }
    public double Day { get; set; }
}

public sealed class SiteState
{
    public int Id { get; set; }
    public int World { get; set; }
    public string Terrain { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    /// <summary>One number for the ground itself: a landing builds the same place from it every time.</summary>
    public ulong Seed { get; set; }
    public Truth Truth { get; set; }
    public bool TruthKnown { get; set; }
    /// <summary>The kind of life most of the finds here belong to, or empty.</summary>
    public string Kind { get; set; } = "";
    public List<HazardState> Hazards { get; set; } = new();
    /// <summary>Finds still waiting, in the order a team would reach them.</summary>
    public List<Find> Finds { get; set; } = new();
    /// <summary>Layers read clearly here, and layers read but blurred.</summary>
    public List<Scan> Clear { get; set; } = new();
    public List<Scan> Blurred { get; set; } = new();
    /// <summary>Hazards learnt by being there.</summary>
    public List<Hazard> Met { get; set; } = new();
    public int Visits { get; set; }
    /// <summary>The scout drone has been over it.</summary>
    public bool Scouted { get; set; }
    /// <summary>How bad each danger is today, 0 at its ebb to 1 at its height. Filled in when somebody goes down.</summary>
    public Dictionary<Hazard, double> Swells { get; set; } = new();
}

public sealed class HazardState
{
    public Hazard Kind { get; set; }
    public double Strength { get; set; } = 1;
    /// <summary>Days for one full swell and ebb. 0 means it never changes.</summary>
    public double Period { get; set; }
    public double Offset { get; set; }
}

public sealed class Find
{
    public int Id { get; set; }
    /// <summary>Somebody has seen it and knows where it is.</summary>
    public bool Marked { get; set; }
    public Form Form { get; set; }
    public Nature Nature { get; set; }
    public string Kind { get; set; } = "";
    public double Value { get; set; }
    /// <summary>Lies deeper than an ordinary craft can reach well.</summary>
    public bool Deep { get; set; }
    /// <summary>If dangerous, the one test that shows it.</summary>
    public LabTest Tell { get; set; }
    public string Glimpse { get; set; } = "";
    public ulong Look { get; set; }
}

public sealed class CraftState
{
    public int Id { get; set; }
    public CraftFit Fit { get; set; }
    public CraftStatus Status { get; set; }
    public double From { get; set; }
    public double Until { get; set; }
}

public sealed class TeamState
{
    public int Id { get; set; }
    public int Craft { get; set; }
    public int Site { get; set; }
    public int World { get; set; }
    public TeamPhase Phase { get; set; }
    public double From { get; set; }
    public double Due { get; set; }
    /// <summary>Supplies run out on this day and the craft must lift.</summary>
    public double MustLift { get; set; }
    public double Landed { get; set; }
    public int Rounds { get; set; }
    public bool Hurt { get; set; }
    public List<Find> Finds { get; set; } = new();
    /// <summary>Extra risk or safety won by earlier choices, added to every round.</summary>
    public double RiskShift { get; set; }
    public HashSet<string> Flags { get; set; } = new();
    /// <summary>The event waiting for an answer, or empty.</summary>
    public string Event { get; set; } = "";
    /// <summary>What happened since the last call, in words.</summary>
    public string News { get; set; } = "";
    /// <summary>True when the news is bad.</summary>
    public bool BadNews { get; set; }
    /// <summary>What the player was shown when they gave the last order. Losses are traced to this (SUR-40).</summary>
    public Shown? Shown { get; set; }
    public bool EventLast { get; set; }
    public int Holds { get; set; }
}

public sealed class SampleState
{
    public int Id { get; set; }
    public Form Form { get; set; }
    public Nature Nature { get; set; }
    public string Kind { get; set; } = "";
    public double Value { get; set; }
    public LabTest Tell { get; set; }
    public int Site { get; set; }
    public int Cradle { get; set; }
    public double Arrived { get; set; }
    /// <summary>Day it dies if nobody tends to it. 0 means it keeps.</summary>
    public double Wilts { get; set; }
    public List<LabTest> Done { get; set; } = new();
    /// <summary>Killed at the bench by one test too many, too much heat or too much weight.</summary>
    public bool Spoiled { get; set; }
    public ulong Look { get; set; }
}

public sealed class CradleState
{
    public bool Sealed { get; set; }
    public string SealedBy { get; set; } = "";
    public List<LifePiece> Pieces { get; set; } = new();
}

/// <summary>One kind of life that has been cleared for the Grove.</summary>
public sealed class LifePiece
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public Form Form { get; set; }
    public int World { get; set; }
    /// <summary>What it will do in the Grove, in a sentence.</summary>
    public string Grows { get; set; } = "";
    /// <summary>0 to 1. Better and repeated samples grow stronger.</summary>
    public double Vigour { get; set; }
    public ulong Look { get; set; }
}

/// <summary>A Harvester at the giant or a Forge in the belt.</summary>
public sealed class FleetRun
{
    public string Who { get; set; } = "harvester";
    public double From { get; set; }
    public double Due { get; set; }
    /// <summary>The day it calls in with trouble, or 0.</summary>
    public double CallDay { get; set; }
    public string Event { get; set; } = "";
    public double Load { get; set; } = 1;
    public string News { get; set; } = "";
    public double CalledAt { get; set; }
}

/// <summary>The odds as they stood on the player's screen when an order was given.</summary>
public sealed class Shown
{
    public double Lo { get; set; }
    public double Hi { get; set; }
    public List<Hazard> Named { get; set; } = new();
    /// <summary>Layers that were not known at the time.</summary>
    public List<Scan> Missing { get; set; } = new();
    /// <summary>What was named as the risk when the order was an answer to an event.</summary>
    public string Choice { get; set; } = "";
}

/// <summary>Why a craft was lost, and what the player had been shown (SUR-40).</summary>
public sealed class LossRecord
{
    public int Craft { get; set; }
    public int Site { get; set; }
    public double Day { get; set; }
    public Hazard Cause { get; set; }
    public bool WasShown { get; set; }
    public Scan? Skipped { get; set; }
    public double RiskLo { get; set; }
    public double RiskHi { get; set; }
    public string Choice { get; set; } = "";
    public string Text { get; set; } = "";
}

/// <summary>What the survey amounted to. Decides what grows in the Grove (HOM-01, HOM-02).</summary>
public sealed class SurveyResult
{
    /// <summary>0 to 6 kinds of life, best first.</summary>
    public List<LifePiece> Life { get; set; } = new();
    public double Knowledge { get; set; }
    public int CraftLost { get; set; }
    public int CradlesSealed { get; set; }
    public int Landings { get; set; }
    public int ScansMade { get; set; }
    public double DaysUsed { get; set; }
    /// <summary>True when the gate forced the fleet home.</summary>
    public bool Recalled { get; set; }
    /// <summary>Samples nobody looked at. They go to the archive.</summary>
    public int Untested { get; set; }
    /// <summary>Which of the five the Grove needs are aboard.</summary>
    public List<Want> Filled { get; set; } = new();
}

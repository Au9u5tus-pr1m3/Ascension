using System;
using System.Collections.Generic;

namespace Ascension.Core;

/// <summary>The whole saved game. Plain data only; all rules live in the systems.</summary>
public sealed class GameState
{
    public int Version { get; set; } = SaveSystem.CurrentVersion;
    public int Seed { get; set; }
    /// <summary>Bumped on every load so the random stream differs between sessions but stays reproducible.</summary>
    public int RngEpoch { get; set; }
    public DateTime SavedUtc { get; set; }

    public FleetState Fleet { get; set; } = new();
    public Resources Resources { get; set; } = new();
    public ResearchState Research { get; set; } = new();
    public BrainState Brain { get; set; } = new();

    public List<Gate> Gates { get; set; } = new();
    public int NextGateNumber { get; set; } = 1;
    public List<MapRecord> MapRecords { get; set; } = new();
    public Dictionary<string, int> DestinationVisits { get; set; } = new();

    /// <summary>In-world months since the mission began (fractional).</summary>
    public double WorldMonth { get; set; }
    /// <summary>Scaled seconds with the game open. Gates the final Brain node.</summary>
    public double OpenTimeSeconds { get; set; }
    public double AmbientTimerSeconds { get; set; }

    public ExpeditionState? Expedition { get; set; }
    public List<RunRecord> RunHistory { get; set; } = new();

    public GameFlags Flags { get; set; } = new();
    public int LostFleetCount { get; set; }
    public AtlasMemory Atlas { get; set; } = new();
    /// <summary>The Archive Vault: dormant minds woken to speed up research. Missing in version 1 saves.</summary>
    public ThinkersState Thinkers { get; set; } = new();
}

public sealed class GameFlags
{
    public bool TutorialDone { get; set; }
    public bool FirstLandingDone { get; set; }
    public bool FirstLifeHome { get; set; }
    public bool FirstTypeIMet { get; set; }
    public bool GameWon { get; set; }
    /// <summary>Free-form flags for the UI (cutscenes seen, rooms visited...).</summary>
    public HashSet<string> Custom { get; set; } = new();
}

/// <summary>What Atlas remembers, and which lines he has already spoken.</summary>
public sealed class AtlasMemory
{
    public int RestoredCount { get; set; }
    /// <summary>After a restore, Atlas remembers nothing later than this in-world month.</summary>
    public double? RememberedUpToMonth { get; set; }
    /// <summary>True if the last lost fleet got its evacuation ship away (Atlas remembers that run up to the evacuation).</summary>
    public bool LastLossEvacuated { get; set; }
    public bool AwaitingRestoreAcknowledgement { get; set; }
    public Dictionary<string, List<int>> UsedLines { get; set; } = new();
}

public sealed class Resources
{
    public double Knowledge { get; set; }
    /// <summary>Lifetime knowledge won through diplomacy. Never spent; Mind and Brain nodes check it as a threshold.</summary>
    public double DiplomacyKnowledge { get; set; }
    public int LifeSamples { get; set; }
    /// <summary>Distinct named life pieces brought home.</summary>
    public List<string> LifePieces { get; set; } = new();
    public double Materials { get; set; }
    public double Fuel { get; set; }
}

public enum RunOutcome { Returned, ForcedRecall, FleetLostEvacuated, FleetLostDestroyed, FleetLostRecallRefused }
public enum TypeIOutcome { None, DiplomacySucceeded, War, TalksLostWentHome, TalksLostWar }
public enum FleetLossCause { TypeIIEvacuated, TypeIIIgnoredWarnings, RecallRefused }

/// <summary>One finished expedition.</summary>
public sealed class RunRecord
{
    public int Number { get; set; }
    public string GateId { get; set; } = "";
    public string WorldName { get; set; } = "";
    public bool IsTutorial { get; set; }
    public EncounterType? Encounter { get; set; }
    public TypeIOutcome TypeIOutcome { get; set; }
    public RunOutcome Outcome { get; set; }
    public double KnowledgeBanked { get; set; }
    public double DiplomacyKnowledgeBanked { get; set; }
    public int SamplesBanked { get; set; }
    public List<string> LifePiecesBanked { get; set; } = new();
    public double FinalThreat { get; set; }
    public double StartedMonth { get; set; }
    public double EndedMonth { get; set; }
}

public enum MapRecordKind { WorldSurveyed, GateClosed }

/// <summary>A permanent mark on the universe map.</summary>
public sealed class MapRecord
{
    public int Id { get; set; }
    public MapRecordKind Kind { get; set; }
    public string GateId { get; set; } = "";
    public string GateName { get; set; } = "";
    public string DestinationId { get; set; } = "";
    public World? World { get; set; }
    public double Month { get; set; }
    public EncounterType? Encounter { get; set; }
    public TypeIOutcome TypeIOutcome { get; set; }
    public List<string> LifePieces { get; set; } = new();
    public bool GateClosed { get; set; }
    public bool FleetLost { get; set; }
    /// <summary>Short display text, e.g. "No Ascendants. Gate closed."</summary>
    public string Note { get; set; } = "";
}

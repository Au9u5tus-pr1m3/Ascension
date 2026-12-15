using System.Collections.Generic;

namespace Ascension.Core;

/// <summary>Every tunable number and data table in one place. Not saved; supplied when a session is created.</summary>
public sealed class GameConfig
{
    // --- Encounter odds per run (normalised at roll time) ---
    public double OddsNoLife { get; set; } = 0.25;
    public double OddsNonIntelligentLife { get; set; } = 0.60;
    public double OddsTypeI { get; set; } = 0.12;
    public double OddsTypeII { get; set; } = 0.03;
    /// <summary>At threat 100 the Type I/II odds are multiplied by (1 + this).</summary>
    public double ThreatIntelligentOddsBonus { get; set; } = 1.0;

    // --- Run phases, real minutes ---
    public double CrossingMinutes { get; set; } = 2;
    public double ScoutingMinutes { get; set; } = 4;
    public double SurveyMinutes { get; set; } = 8;
    public double EncounterMinutes { get; set; } = 4;
    public double ReturnMinutes { get; set; } = 2;

    // --- Clock ---
    /// <summary>Real seconds (game open) per in-world month. Default: 1 minute = 1 month.</summary>
    public double RealSecondsPerWorldMonth { get; set; } = 60;
    /// <summary>Multiplies every real-second input (Tick and offline catch-up). 1 = normal play.</summary>
    public double DebugTimeScale { get; set; } = 1;

    // --- Gates ---
    public int ActiveGateCount { get; set; } = 3;
    public double GateEarlyWarningFraction { get; set; } = 0.25;
    public double GateUrgentWarningFraction { get; set; } = 0.05;
    public double TutorialGateReachedInMonths { get; set; } = 6;
    public double GateSpacingMinMonths { get; set; } = 120;
    public double GateSpacingMaxMonths { get; set; } = 240;
    /// <summary>A gate closes this many in-world months after the Solar System reaches it.</summary>
    public double GateOpenMonthsAfterReached { get; set; } = 90;

    // --- Threat (0-100) ---
    public double ThreatPerMinute { get; set; } = 2.5;
    public double PushDeeperThreat { get; set; } = 15;
    public double ExtendSurveyThreat { get; set; } = 12;
    public int MaxPushDeeper { get; set; } = 2;
    public int MaxExtendSurvey { get; set; } = 2;
    public double ExtendSurveyMinutes { get; set; } = 2;

    // --- Yields ---
    public double ScoutKnowledgePerMinute { get; set; } = 2;
    public double SurveyKnowledgePerMinute { get; set; } = 5;
    public double PushDeeperKnowledge { get; set; } = 15;
    public double ExtendSurveyKnowledge { get; set; } = 10;
    public double NoLifeKnowledge { get; set; } = 10;
    public double ObserveKnowledge { get; set; } = 6;
    public int MaxObservations { get; set; } = 5;
    public int MaxSamples { get; set; } = 3;
    public double ForgeMaterialsPerMinute { get; set; } = 1.0;
    public double HarvesterFuelPerMinute { get; set; } = 0.5;
    public double StartingMaterials { get; set; } = 100;
    public double StartingFuel { get; set; } = 100;
    /// <summary>Share of materials and fuel that survives a lost fleet.</summary>
    public double FleetLossSupplyKeptFraction { get; set; } = 0.5;

    // --- Type I ---
    public double DiplomacyKnowledge { get; set; } = 80;
    public int DiplomacySamples { get; set; } = 1;
    public double DiplomacyDurationMultiplier { get; set; } = 2.0;
    public double WarKnowledge { get; set; } = 10;
    public int WarSamples { get; set; } = 4;
    public double WarDurationMultiplier { get; set; } = 0.5;
    public double WarMaterialsCost { get; set; } = 40;
    public double WarFuelCost { get; set; } = 40;
    /// <summary>Below this threat, talks cannot be lost.</summary>
    public double TalksSafeThreat { get; set; } = 40;
    /// <summary>Chance per check of losing the talks at threat 100.</summary>
    public double TalksMaxLossChance { get; set; } = 0.5;
    public int TalksChecks { get; set; } = 3;

    // --- Type II ---
    public int TypeIIWarningCount { get; set; } = 3;
    public double TypeIIWarningIntervalSeconds { get; set; } = 45;
    public double TypeIIObserveKnowledge { get; set; } = 12;
    public int TypeIIMaxObservations { get; set; } = 4;

    // --- Archive Vault (waking dormant minds) ---
    public long ThinkersAwakeAtStart { get; set; } = 2_000_000;
    public long ThinkersPerBatch { get; set; } = 250_000;
    public double ThinkerBatchFuelCost { get; set; } = 30;
    /// <summary>Each batch costs this much more fuel than the one before.</summary>
    public double ThinkerBatchFuelCostStep { get; set; } = 10;
    /// <summary>Research speed bonus of the first batch (0.05 = 5% faster).</summary>
    public double ThinkerFirstBatchBonus { get; set; } = 0.05;
    /// <summary>Each later batch adds this fraction of the previous one's bonus.</summary>
    public double ThinkerBonusDecay { get; set; } = 0.85;
    /// <summary>The most waking can ever add to research speed.</summary>
    public double ThinkerBonusCap { get; set; } = 0.30;

    // --- Tutorial world ---
    public double TutorialMinTempK { get; set; } = 200;
    public double TutorialMaxTempK { get; set; } = 320;
    public double TutorialMinRadiusEarth { get; set; } = 0.7;
    public double TutorialMaxRadiusEarth { get; set; } = 1.8;

    // --- Brain ---
    public double BrainOpenTimeFloorHours { get; set; } = 35;

    // --- Atlas ---
    /// <summary>Chance that Atlas speaks on a non-story event.</summary>
    public double AtlasLineChance { get; set; } = 0.3;
    /// <summary>Every this many open real minutes Atlas may share a memory.</summary>
    public double AtlasAmbientIntervalMinutes { get; set; } = 10;
    public double AtlasAmbientChance { get; set; } = 0.25;

    // --- Data tables ---
    public List<ResearchNodeDef> ResearchNodes { get; set; } = ResearchCatalog.DefaultNodes();
    public List<BrainNodeDef> BrainNodes { get; set; } = BrainCatalog.DefaultNodes();
    public List<ShipClassDef> FleetClasses { get; set; } = FleetCatalog.DefaultClasses();
    public List<string> LifePiecePool { get; set; } = WorldGenerator.DefaultLifePieces();
}

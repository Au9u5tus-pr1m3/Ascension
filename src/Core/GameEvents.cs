using System.Collections.Generic;

namespace Ascension.Core;

/// <summary>Base type for everything the UI can react to. Raised through GameSession.EventRaised and queued for DrainEvents().</summary>
public abstract record GameEvent;

public sealed record ExpeditionStarted(string GateId, World World, bool IsTutorial) : GameEvent;
public sealed record PhaseChanged(ExpeditionPhase Phase, double DurationSeconds) : GameEvent;
public sealed record EncounterStarted(EncounterType Type, World World) : GameEvent;
public sealed record ChoiceRequired(ChoiceKind Kind, IReadOnlyList<PlayerOption> Options) : GameEvent;
public sealed record ThreatChanged(double Threat, string Cause) : GameEvent;
public sealed record TalksLost : GameEvent;
public sealed record DiplomacyWon(double KnowledgeGained) : GameEvent;
public sealed record WarWon(int SamplesGained) : GameEvent;
public sealed record TypeIIWarning(int Level, int Of) : GameEvent;
public sealed record EmergencyProtocolTriggered(string GateId) : GameEvent;
public sealed record ExpeditionReturned(RunRecord Run) : GameEvent;
public sealed record MapRecordAdded(MapRecord Record) : GameEvent;
public sealed record GateDiscovered(string GateId) : GameEvent;
public sealed record GateReached(string GateId) : GameEvent;
public sealed record GateWarning(string GateId, GateWarningLevel Level) : GameEvent;
public sealed record GateClosed(string GateId, GateCloseReason Reason) : GameEvent;
public sealed record ForcedRecall(string GateId) : GameEvent;
public sealed record ResearchStarted(string NodeId, string Name, double DurationSeconds) : GameEvent;
public sealed record ResearchCompleted(string NodeId, string Name) : GameEvent;
public sealed record BrainNodeCompleted(string NodeId, string Name, int Index) : GameEvent;
public sealed record FleetLost(FleetLossCause Cause, bool Evacuated) : GameEvent;
public sealed record FleetRestored(int LostFleetCount) : GameEvent;
public sealed record AtlasLine(AtlasEvent Event, string Text) : GameEvent;
public sealed record GameWon : GameEvent;
/// <summary>A batch of dormant minds was woken in the Archive Vault. Bonuses are fractions (0.05 = 5% faster research).</summary>
public sealed record ThinkersWoken(int Batch, double BonusGained, double TotalBonus, long AwakeCount) : GameEvent;

public enum ChoiceKind { DiplomacyOrWar, TalksLost, EmergencyProtocol, ForcedRecall }

/// <summary>Every action the player can take during an expedition. GameSession.AvailableOptions lists the ones valid right now.</summary>
public enum PlayerOption
{
    PushDeeper, ExtendSurvey, Observe, TakeSample, ReturnHome,
    Diplomacy, War, GoHomeWithWhatWeHave, GoToWar,
    EmergencyProtocol, AcceptRecall, RefuseRecall
}

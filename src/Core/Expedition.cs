using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Ascension.Core;

public enum ExpeditionPhase { Crossing, Scouting, Survey, Encounter, Return }
public enum EncounterType { NoLife, NonIntelligentLife, TypeI, TypeII }
public enum EncounterStage { None, Observing, AwaitingTypeIChoice, Diplomacy, War, AwaitingTalksLostChoice, TypeIIWarnings, Done }

/// <summary>What the fleet is carrying. It only counts once it is home (or evacuated).</summary>
public sealed class ExpeditionCargo
{
    public double Knowledge { get; set; }
    /// <summary>The part of Knowledge that was won through diplomacy (Mind-eligible).</summary>
    public double DiplomacyKnowledge { get; set; }
    public int Samples { get; set; }
    public List<string> LifePieces { get; set; } = new();
}

/// <summary>The run in progress. Null in GameState when the fleet is home.</summary>
public sealed class ExpeditionState
{
    public int RunNumber { get; set; }
    public string GateId { get; set; } = "";
    public string DestinationId { get; set; } = "";
    public World World { get; set; } = new();
    public bool IsTutorial { get; set; }
    public ExpeditionPhase Phase { get; set; }
    public double PhaseElapsedSeconds { get; set; }
    public double PhaseDurationSeconds { get; set; }
    /// <summary>0-100.</summary>
    public double Threat { get; set; }
    public EncounterType? Encounter { get; set; }
    public EncounterStage Stage { get; set; }
    public TypeIOutcome TypeIOutcome { get; set; }
    public int PushDeeperCount { get; set; }
    public int ExtendSurveyCount { get; set; }
    public int Observations { get; set; }
    public int SamplesTaken { get; set; }
    public int TalksChecksDone { get; set; }
    public int TypeIIWarningsIssued { get; set; }
    public double TypeIIIntervalSeconds { get; set; }
    public bool ForcedRecallPending { get; set; }
    public bool WasForcedRecall { get; set; }
    public ExpeditionCargo Cargo { get; set; } = new();
    public double StartedMonth { get; set; }

    /// <summary>0-1 progress through the current phase, for progress bars.</summary>
    [JsonIgnore]
    public double PhaseProgress => PhaseDurationSeconds <= 0 ? 1 : Math.Clamp(PhaseElapsedSeconds / PhaseDurationSeconds, 0, 1);
    [JsonIgnore]
    public double PhaseSecondsLeft => Math.Max(0, PhaseDurationSeconds - PhaseElapsedSeconds);
    [JsonIgnore]
    public bool OnFarSide => Phase is ExpeditionPhase.Scouting or ExpeditionPhase.Survey or ExpeditionPhase.Encounter;
}

/// <summary>Runs one expedition: phase timers, the threat meter, encounters and every player choice.</summary>
public sealed class ExpeditionEngine
{
    private const double Eps = 1e-9;
    private readonly GameState _s;
    private readonly GameConfig _c;
    private readonly Random _rng;
    private readonly DestinationCatalog _catalog;
    private readonly GateSchedule _gates;
    private readonly Action<GameEvent> _emit;

    public ExpeditionEngine(GameState state, GameConfig config, Random rng, DestinationCatalog catalog, GateSchedule gates, Action<GameEvent> emit)
    {
        _s = state; _c = config; _rng = rng; _catalog = catalog; _gates = gates; _emit = emit;
    }

    public ExpeditionState? Current => _s.Expedition;
    private Modifiers Mods => Modifiers.From(_s, _c);

    // ------------------------------------------------------------------ start

    public bool CanStart(string gateId, out string reason)
    {
        if (_s.Expedition is not null) { reason = "The fleet is already deployed."; return false; }
        if (_s.Fleet.IsLost) { reason = "The fleet was lost. Restore it first."; return false; }
        var gate = _gates.Find(gateId);
        if (gate is null) { reason = "Unknown gate."; return false; }
        if (gate.Closed) { reason = "That gate has closed."; return false; }
        reason = "";
        return true;
    }

    /// <summary>Launches the fleet through a gate. The very first run is the tutorial run.</summary>
    public bool Start(string gateId)
    {
        if (!CanStart(gateId, out _)) return false;
        var gate = _gates.Find(gateId)!;
        var dest = _catalog.Find(gate.DestinationId);
        _s.DestinationVisits.TryGetValue(dest.Id, out int visit);
        _s.DestinationVisits[dest.Id] = visit + 1;
        var world = WorldGenerator.Generate(dest, _s.Seed, visit, _c.LifePiecePool);
        var e = new ExpeditionState
        {
            RunNumber = _s.RunHistory.Count + 1,
            GateId = gate.Id,
            DestinationId = dest.Id,
            World = world,
            IsTutorial = !_s.Flags.TutorialDone,
            Phase = ExpeditionPhase.Crossing,
            PhaseDurationSeconds = _c.CrossingMinutes * 60 * Mods.CrossingTimeMultiplier,
            StartedMonth = _s.WorldMonth,
        };
        _s.Expedition = e;
        _s.Fleet.SetStatus(ShipStatus.Deployed);
        _emit(new ExpeditionStarted(gate.Id, world, e.IsTutorial));
        _emit(new PhaseChanged(e.Phase, e.PhaseDurationSeconds));
        return true;
    }

    // ------------------------------------------------------------------ time

    /// <summary>True while the run is paused on a decision only the player can make.</summary>
    public bool IsWaitingForChoice =>
        _s.Expedition is { } e && (e.ForcedRecallPending || e.Stage is EncounterStage.AwaitingTypeIChoice or EncounterStage.AwaitingTalksLostChoice);

    /// <summary>Moves the run forward by (already scaled) seconds. Stops early at any blocking choice.</summary>
    public void Advance(double seconds)
    {
        int guard = 0;
        while (seconds > Eps && guard++ < 100_000)
        {
            var e = _s.Expedition;
            if (e is null || IsWaitingForChoice) return;

            double limit = e.PhaseDurationSeconds - e.PhaseElapsedSeconds;
            double? mark = NextMark(e);
            if (mark is double m) limit = Math.Min(limit, m - e.PhaseElapsedSeconds);
            double step = Math.Min(seconds, Math.Max(0, limit));
            Accrue(e, step);
            e.PhaseElapsedSeconds += step;
            seconds -= step;

            if (mark is double m2 && e.PhaseElapsedSeconds >= m2 - Eps) { HandleMark(e); continue; }
            if (e.PhaseElapsedSeconds >= e.PhaseDurationSeconds - Eps) CompletePhase(e);
        }
    }

    /// <summary>Elapsed-time position of the next mid-phase event (a talks check or a Type II warning), if any.</summary>
    private double? NextMark(ExpeditionState e)
    {
        if (e.Stage == EncounterStage.Diplomacy && e.TalksChecksDone < _c.TalksChecks)
            return e.PhaseDurationSeconds * (e.TalksChecksDone + 1) / (_c.TalksChecks + 1);
        if (e.Stage == EncounterStage.TypeIIWarnings && e.TypeIIWarningsIssued < _c.TypeIIWarningCount)
            return e.TypeIIIntervalSeconds * e.TypeIIWarningsIssued;
        return null;
    }

    private void HandleMark(ExpeditionState e)
    {
        if (e.Stage == EncounterStage.Diplomacy)
        {
            e.TalksChecksDone++;
            double roll = _rng.NextDouble();
            if (roll < TalksLossChance(e)) LoseTalks(e);
        }
        else if (e.Stage == EncounterStage.TypeIIWarnings)
        {
            IssueTypeIIWarning(e);
        }
    }

    /// <summary>Chance per check that the talks collapse at the current threat.</summary>
    public double TalksLossChance(ExpeditionState e)
    {
        double span = Math.Max(1, 100 - _c.TalksSafeThreat);
        double over = Math.Clamp((e.Threat - _c.TalksSafeThreat) / span, 0, 1);
        return over * _c.TalksMaxLossChance * Mods.TalksLossMultiplier;
    }

    private void Accrue(ExpeditionState e, double step)
    {
        if (step <= 0) return;
        double minutes = step / 60;
        var mods = Mods;
        if (e.Phase == ExpeditionPhase.Scouting) e.Cargo.Knowledge += _c.ScoutKnowledgePerMinute * mods.KnowledgeMultiplier * minutes;
        if (e.Phase == ExpeditionPhase.Survey) e.Cargo.Knowledge += _c.SurveyKnowledgePerMinute * mods.KnowledgeMultiplier * minutes;
        if (!e.OnFarSide) return;
        e.Threat = Math.Clamp(e.Threat + _c.ThreatPerMinute * mods.ThreatRateMultiplier * minutes, 0, 100);
        // Forges and Harvesters work for as long as the fleet is on the far side.
        _s.Resources.Materials += _s.Fleet.CountOf(ShipClass.Forge) * _c.ForgeMaterialsPerMinute * mods.SupplyMultiplier * minutes;
        _s.Resources.Fuel += _s.Fleet.CountOf(ShipClass.Harvester) * _c.HarvesterFuelPerMinute * mods.SupplyMultiplier * minutes;
    }

    private void SetPhase(ExpeditionState e, ExpeditionPhase phase, double durationSeconds)
    {
        e.Phase = phase;
        e.PhaseElapsedSeconds = 0;
        e.PhaseDurationSeconds = Math.Max(0, durationSeconds);
        _emit(new PhaseChanged(phase, e.PhaseDurationSeconds));
    }

    private void CompletePhase(ExpeditionState e)
    {
        switch (e.Phase)
        {
            case ExpeditionPhase.Crossing: SetPhase(e, ExpeditionPhase.Scouting, _c.ScoutingMinutes * 60); break;
            case ExpeditionPhase.Scouting: SetPhase(e, ExpeditionPhase.Survey, _c.SurveyMinutes * 60); break;
            case ExpeditionPhase.Survey: BeginEncounter(e); break;
            case ExpeditionPhase.Encounter:
                switch (e.Stage)
                {
                    case EncounterStage.Diplomacy: WinDiplomacy(e); BeginReturn(e); break;
                    case EncounterStage.War: WinWar(e); BeginReturn(e); break;
                    case EncounterStage.TypeIIWarnings: LoseFleet(e, FleetLossCause.TypeIIIgnoredWarnings, evacuated: false); break;
                    default: BeginReturn(e); break;
                }
                break;
            case ExpeditionPhase.Return: CompleteReturn(e); break;
        }
    }

    // ------------------------------------------------------------------ encounters

    /// <summary>Odds for the next encounter at the given threat. The tutorial run is always non-intelligent life.</summary>
    public Dictionary<EncounterType, double> EncounterOdds(double threat, bool tutorial)
    {
        var odds = new Dictionary<EncounterType, double>
        {
            [EncounterType.NoLife] = 0, [EncounterType.NonIntelligentLife] = 0, [EncounterType.TypeI] = 0, [EncounterType.TypeII] = 0
        };
        if (tutorial) { odds[EncounterType.NonIntelligentLife] = 1; return odds; }
        double f = 1 + Math.Clamp(threat, 0, 100) / 100 * _c.ThreatIntelligentOddsBonus;
        double no = Math.Max(0, _c.OddsNoLife), life = Math.Max(0, _c.OddsNonIntelligentLife);
        double t1 = Math.Max(0, _c.OddsTypeI) * f, t2 = Math.Max(0, _c.OddsTypeII) * f;
        double total = no + life + t1 + t2;
        if (total <= 0) { odds[EncounterType.NonIntelligentLife] = 1; return odds; }
        odds[EncounterType.NoLife] = no / total;
        odds[EncounterType.NonIntelligentLife] = life / total;
        odds[EncounterType.TypeI] = t1 / total;
        odds[EncounterType.TypeII] = t2 / total;
        return odds;
    }

    private EncounterType RollEncounter(ExpeditionState e)
    {
        var odds = EncounterOdds(e.Threat, e.IsTutorial);
        double r = _rng.NextDouble();
        foreach (var type in new[] { EncounterType.TypeII, EncounterType.TypeI, EncounterType.NoLife })
        {
            if (r < odds[type]) return type;
            r -= odds[type];
        }
        return EncounterType.NonIntelligentLife;
    }

    private void BeginEncounter(ExpeditionState e)
    {
        var type = RollEncounter(e);
        e.Encounter = type;
        double duration = _c.EncounterMinutes * 60;
        switch (type)
        {
            case EncounterType.NoLife:
                e.Stage = EncounterStage.Observing;
                e.Cargo.Knowledge += _c.NoLifeKnowledge * Mods.KnowledgeMultiplier;
                break;
            case EncounterType.NonIntelligentLife:
                e.Stage = EncounterStage.Observing;
                break;
            case EncounterType.TypeI:
                e.Stage = EncounterStage.AwaitingTypeIChoice;
                break;
            case EncounterType.TypeII:
                e.Stage = EncounterStage.TypeIIWarnings;
                // High threat means the fleet has already been noticed: the ladder runs faster.
                e.TypeIIIntervalSeconds = _c.TypeIIWarningIntervalSeconds * Mods.WarningTimeMultiplier * (1 - e.Threat / 200);
                duration = e.TypeIIIntervalSeconds * Math.Max(1, _c.TypeIIWarningCount);
                break;
        }
        SetPhase(e, ExpeditionPhase.Encounter, duration);
        _emit(new EncounterStarted(type, e.World));
        if (type == EncounterType.TypeI) _emit(new ChoiceRequired(ChoiceKind.DiplomacyOrWar, AvailableOptions()));
        if (type == EncounterType.TypeII) IssueTypeIIWarning(e);
    }

    private void IssueTypeIIWarning(ExpeditionState e)
    {
        e.TypeIIWarningsIssued++;
        _emit(new TypeIIWarning(e.TypeIIWarningsIssued, _c.TypeIIWarningCount));
        if (e.TypeIIWarningsIssued >= _c.TypeIIWarningCount)
            _emit(new ChoiceRequired(ChoiceKind.EmergencyProtocol, new[] { PlayerOption.EmergencyProtocol }));
    }

    private void LoseTalks(ExpeditionState e)
    {
        e.Stage = EncounterStage.AwaitingTalksLostChoice;
        _emit(new TalksLost());
        _emit(new ChoiceRequired(ChoiceKind.TalksLost, AvailableOptions()));
    }

    private void WinDiplomacy(ExpeditionState e)
    {
        double gain = _c.DiplomacyKnowledge * Mods.KnowledgeMultiplier;
        e.Cargo.Knowledge += gain;
        e.Cargo.DiplomacyKnowledge += gain;
        e.Cargo.Samples += _c.DiplomacySamples;
        // A gift freely given: one named piece of their living world.
        var piece = e.World.LifePieces.FirstOrDefault(p => !e.Cargo.LifePieces.Contains(p));
        if (piece is not null) e.Cargo.LifePieces.Add(piece);
        e.TypeIOutcome = TypeIOutcome.DiplomacySucceeded;
        _emit(new DiplomacyWon(gain));
    }

    private void WinWar(ExpeditionState e)
    {
        // War brings samples quickly but no named life pieces and no diplomacy knowledge: nothing a Mind node can use.
        int samples = (int)Math.Round(_c.WarSamples * Mods.SampleMultiplier);
        e.Cargo.Knowledge += _c.WarKnowledge * Mods.KnowledgeMultiplier;
        e.Cargo.Samples += samples;
        _emit(new WarWon(samples));
    }

    // ------------------------------------------------------------------ player options

    public double WarMaterialsCost => _c.WarMaterialsCost * Mods.WarCostMultiplier;
    public double WarFuelCost => _c.WarFuelCost * Mods.WarCostMultiplier;
    public bool CanAffordWar => _s.Resources.Materials >= WarMaterialsCost && _s.Resources.Fuel >= WarFuelCost;

    /// <summary>How many samples this world allows in total (research and pushing deeper add slots).</summary>
    public int SampleSlots(ExpeditionState e) => (int)Math.Round(_c.MaxSamples * Mods.SampleMultiplier) + e.PushDeeperCount;

    /// <summary>Everything the player may do right now. Empty when the fleet is home or a timer is simply running.</summary>
    public IReadOnlyList<PlayerOption> AvailableOptions()
    {
        var list = new List<PlayerOption>();
        var e = _s.Expedition;
        if (e is null) return list;
        if (e.ForcedRecallPending) { list.Add(PlayerOption.AcceptRecall); list.Add(PlayerOption.RefuseRecall); return list; }
        switch (e.Phase)
        {
            case ExpeditionPhase.Scouting:
                if (e.PushDeeperCount < _c.MaxPushDeeper) list.Add(PlayerOption.PushDeeper);
                list.Add(PlayerOption.ReturnHome);
                break;
            case ExpeditionPhase.Survey:
                if (e.ExtendSurveyCount < _c.MaxExtendSurvey) list.Add(PlayerOption.ExtendSurvey);
                list.Add(PlayerOption.ReturnHome);
                break;
            case ExpeditionPhase.Encounter:
                switch (e.Stage)
                {
                    case EncounterStage.Observing:
                        if (e.Observations < _c.MaxObservations) list.Add(PlayerOption.Observe);
                        if (e.Encounter == EncounterType.NonIntelligentLife && e.SamplesTaken < SampleSlots(e)) list.Add(PlayerOption.TakeSample);
                        list.Add(PlayerOption.ReturnHome);
                        break;
                    case EncounterStage.AwaitingTypeIChoice:
                        list.Add(PlayerOption.Diplomacy);
                        if (CanAffordWar) list.Add(PlayerOption.War);
                        break;
                    case EncounterStage.AwaitingTalksLostChoice:
                        list.Add(PlayerOption.GoHomeWithWhatWeHave);
                        if (CanAffordWar) list.Add(PlayerOption.GoToWar);
                        break;
                    case EncounterStage.TypeIIWarnings:
                        if (e.Observations < _c.TypeIIMaxObservations) list.Add(PlayerOption.Observe);
                        list.Add(PlayerOption.EmergencyProtocol);
                        break;
                }
                break;
        }
        return list;
    }

    private bool Allowed(PlayerOption option, out ExpeditionState e)
    {
        e = _s.Expedition!;
        return _s.Expedition is not null && AvailableOptions().Contains(option);
    }

    /// <summary>Runs any option by enum value. Returns false if it is not available right now.</summary>
    public bool Choose(PlayerOption option) => option switch
    {
        PlayerOption.PushDeeper => PushDeeper(),
        PlayerOption.ExtendSurvey => ExtendSurvey(),
        PlayerOption.Observe => Observe(),
        PlayerOption.TakeSample => TakeSample(),
        PlayerOption.ReturnHome => ReturnHome(),
        PlayerOption.Diplomacy => ChooseDiplomacy(),
        PlayerOption.War => ChooseWar(),
        PlayerOption.GoHomeWithWhatWeHave => GoHomeWithWhatWeHave(),
        PlayerOption.GoToWar => GoToWar(),
        PlayerOption.EmergencyProtocol => TriggerEmergencyProtocol(),
        PlayerOption.AcceptRecall => AcceptRecall(),
        PlayerOption.RefuseRecall => RefuseRecall(),
        _ => false
    };

    private void AddThreat(ExpeditionState e, double amount, string cause)
    {
        e.Threat = Math.Clamp(e.Threat + amount, 0, 100);
        _emit(new ThreatChanged(e.Threat, cause));
    }

    /// <summary>Scouting: risk more for more. Extra knowledge and one extra sample slot; threat jumps.</summary>
    public bool PushDeeper()
    {
        if (!Allowed(PlayerOption.PushDeeper, out var e)) return false;
        e.PushDeeperCount++;
        e.Cargo.Knowledge += _c.PushDeeperKnowledge * Mods.KnowledgeMultiplier;
        AddThreat(e, _c.PushDeeperThreat, "Pushed deeper");
        return true;
    }

    /// <summary>Survey: stay longer. Adds survey time and bonus knowledge; threat jumps.</summary>
    public bool ExtendSurvey()
    {
        if (!Allowed(PlayerOption.ExtendSurvey, out var e)) return false;
        e.ExtendSurveyCount++;
        e.PhaseDurationSeconds += _c.ExtendSurveyMinutes * 60;
        e.Cargo.Knowledge += _c.ExtendSurveyKnowledge * Mods.KnowledgeMultiplier;
        AddThreat(e, _c.ExtendSurveyThreat, "Extended survey");
        return true;
    }

    /// <summary>Encounter: watch and learn. Free on quiet worlds; during a Type II ladder it is the "little more" the warnings allow.</summary>
    public bool Observe()
    {
        if (!Allowed(PlayerOption.Observe, out var e)) return false;
        e.Observations++;
        double baseGain = e.Stage == EncounterStage.TypeIIWarnings ? _c.TypeIIObserveKnowledge : _c.ObserveKnowledge;
        e.Cargo.Knowledge += baseGain * Mods.KnowledgeMultiplier;
        return true;
    }

    /// <summary>Non-intelligent life: take one sample. The first samples carry the world's named life pieces.</summary>
    public bool TakeSample()
    {
        if (!Allowed(PlayerOption.TakeSample, out var e)) return false;
        int index = e.SamplesTaken++;
        e.Cargo.Samples++;
        if (index < e.World.LifePieces.Count && !e.Cargo.LifePieces.Contains(e.World.LifePieces[index]))
            e.Cargo.LifePieces.Add(e.World.LifePieces[index]);
        return true;
    }

    /// <summary>Head home early from scouting, survey or a quiet encounter.</summary>
    public bool ReturnHome()
    {
        if (!Allowed(PlayerOption.ReturnHome, out var e)) return false;
        BeginReturn(e);
        return true;
    }

    /// <summary>Type I: talk. Slow, rich in knowledge, Mind-eligible; high threat can lose the talks.</summary>
    public bool ChooseDiplomacy()
    {
        if (!Allowed(PlayerOption.Diplomacy, out var e)) return false;
        e.Stage = EncounterStage.Diplomacy;
        e.TalksChecksDone = 0;
        SetPhase(e, ExpeditionPhase.Encounter, _c.EncounterMinutes * 60 * _c.DiplomacyDurationMultiplier * Mods.DiplomacyTimeMultiplier);
        return true;
    }

    /// <summary>Type I: take by force. Fast samples, little knowledge, costs materials and fuel, useless for Mind nodes.</summary>
    public bool ChooseWar()
    {
        if (!Allowed(PlayerOption.War, out var e)) return false;
        StartWar(e, TypeIOutcome.War);
        return true;
    }

    /// <summary>After lost talks: leave with what was gathered so far.</summary>
    public bool GoHomeWithWhatWeHave()
    {
        if (!Allowed(PlayerOption.GoHomeWithWhatWeHave, out var e)) return false;
        e.TypeIOutcome = TypeIOutcome.TalksLostWentHome;
        BeginReturn(e);
        return true;
    }

    /// <summary>After lost talks: fight instead.</summary>
    public bool GoToWar()
    {
        if (!Allowed(PlayerOption.GoToWar, out var e)) return false;
        StartWar(e, TypeIOutcome.TalksLostWar);
        return true;
    }

    private void StartWar(ExpeditionState e, TypeIOutcome outcome)
    {
        _s.Resources.Materials -= WarMaterialsCost;
        _s.Resources.Fuel -= WarFuelCost;
        e.TypeIOutcome = outcome;
        e.Stage = EncounterStage.War;
        SetPhase(e, ExpeditionPhase.Encounter, _c.EncounterMinutes * 60 * _c.WarDurationMultiplier);
    }

    /// <summary>Type II: the evacuation ship carries everything gathered so far home; the gate closes forever and the fleet is destroyed.</summary>
    public bool TriggerEmergencyProtocol()
    {
        if (!Allowed(PlayerOption.EmergencyProtocol, out var e)) return false;
        _emit(new EmergencyProtocolTriggered(e.GateId));
        LoseFleet(e, FleetLossCause.TypeIIEvacuated, evacuated: true);
        return true;
    }

    /// <summary>Forced recall: come home now with what the fleet has.</summary>
    public bool AcceptRecall()
    {
        if (!Allowed(PlayerOption.AcceptRecall, out var e)) return false;
        e.ForcedRecallPending = false;
        e.WasForcedRecall = true;
        BeginReturn(e);
        return true;
    }

    /// <summary>Forced recall refused: the gate closes with the fleet on the far side. The fleet is lost.</summary>
    public bool RefuseRecall()
    {
        if (!Allowed(PlayerOption.RefuseRecall, out var e)) return false;
        e.ForcedRecallPending = false;
        LoseFleet(e, FleetLossCause.RecallRefused, evacuated: false);
        return true;
    }

    // ------------------------------------------------------------------ endings

    private void BeginReturn(ExpeditionState e)
    {
        e.Stage = EncounterStage.Done;
        SetPhase(e, ExpeditionPhase.Return, _c.ReturnMinutes * 60 * Mods.CrossingTimeMultiplier);
    }

    private void Bank(ExpeditionState e, RunRecord run)
    {
        var r = _s.Resources;
        r.Knowledge += e.Cargo.Knowledge;
        r.DiplomacyKnowledge += e.Cargo.DiplomacyKnowledge;
        r.LifeSamples += e.Cargo.Samples;
        foreach (var p in e.Cargo.LifePieces)
            if (!r.LifePieces.Contains(p)) r.LifePieces.Add(p);
        run.KnowledgeBanked = e.Cargo.Knowledge;
        run.DiplomacyKnowledgeBanked = e.Cargo.DiplomacyKnowledge;
        run.SamplesBanked = e.Cargo.Samples;
        run.LifePiecesBanked = e.Cargo.LifePieces.ToList();
    }

    private RunRecord NewRun(ExpeditionState e, RunOutcome outcome) => new()
    {
        Number = e.RunNumber, GateId = e.GateId, WorldName = e.World.Name, IsTutorial = e.IsTutorial,
        Encounter = e.Encounter, TypeIOutcome = e.TypeIOutcome, Outcome = outcome,
        FinalThreat = e.Threat, StartedMonth = e.StartedMonth, EndedMonth = _s.WorldMonth,
    };

    private MapRecord NewMapRecord(ExpeditionState e, RunRecord run, bool fleetLost)
    {
        string note = e.Encounter switch
        {
            EncounterType.NoLife => "No life found.",
            EncounterType.NonIntelligentLife => "Life found. No minds.",
            EncounterType.TypeI => e.TypeIOutcome switch
            {
                TypeIOutcome.DiplomacySucceeded => "Type I civilization. Contact made in peace.",
                TypeIOutcome.War => "Type I civilization. Taken by war.",
                TypeIOutcome.TalksLostWentHome => "Type I civilization. Talks lost; the fleet withdrew.",
                TypeIOutcome.TalksLostWar => "Type I civilization. Talks lost; taken by war.",
                _ => "Type I civilization. Contact unfinished."
            },
            EncounterType.TypeII => "Type II civilization. No Ascendants. Gate closed.",
            _ => "Survey cut short."
        };
        if (fleetLost && e.Encounter != EncounterType.TypeII) note += " Fleet lost.";
        return new MapRecord
        {
            Id = _s.MapRecords.Count + 1,
            Kind = MapRecordKind.WorldSurveyed,
            GateId = e.GateId,
            GateName = _gates.Find(e.GateId)?.Name ?? "",
            DestinationId = e.DestinationId,
            World = e.World,
            Month = _s.WorldMonth,
            Encounter = e.Encounter,
            TypeIOutcome = e.TypeIOutcome,
            LifePieces = run.LifePiecesBanked.ToList(),
            FleetLost = fleetLost,
            Note = note,
        };
    }

    private void CompleteReturn(ExpeditionState e)
    {
        var run = NewRun(e, e.WasForcedRecall ? RunOutcome.ForcedRecall : RunOutcome.Returned);
        Bank(e, run);
        var record = NewMapRecord(e, run, fleetLost: false);
        _s.RunHistory.Add(run);
        _s.MapRecords.Add(record);
        _s.Expedition = null;
        _s.Fleet.SetStatus(ShipStatus.Ready);
        _s.Flags.TutorialDone = true;
        _emit(new ExpeditionReturned(run));
        _emit(new MapRecordAdded(record));
    }

    private void LoseFleet(ExpeditionState e, FleetLossCause cause, bool evacuated)
    {
        var run = NewRun(e, cause switch
        {
            FleetLossCause.TypeIIEvacuated => RunOutcome.FleetLostEvacuated,
            FleetLossCause.RecallRefused => RunOutcome.FleetLostRecallRefused,
            _ => RunOutcome.FleetLostDestroyed
        });
        // Only the evacuation ship brings this run's cargo home. Without it, only what was already home is kept.
        if (evacuated) Bank(e, run);
        var record = NewMapRecord(e, run, fleetLost: true);
        _s.RunHistory.Add(run);
        _s.MapRecords.Add(record);
        _s.Expedition = null;

        _s.LostFleetCount++;
        _s.Fleet.SetStatus(ShipStatus.Lost);
        _s.Resources.Materials *= Math.Clamp(_c.FleetLossSupplyKeptFraction, 0, 1);
        _s.Resources.Fuel *= Math.Clamp(_c.FleetLossSupplyKeptFraction, 0, 1);
        _s.Flags.TutorialDone = true;

        // Atlas is restored from the evacuation record, or from the one made before departure if there was none.
        _s.Atlas.LastLossEvacuated = evacuated;
        _s.Atlas.RememberedUpToMonth = evacuated ? _s.WorldMonth : e.StartedMonth;
        _s.Atlas.AwaitingRestoreAcknowledgement = true;

        _emit(new FleetLost(cause, evacuated));
        _emit(new MapRecordAdded(record));

        var gate = _gates.Find(e.GateId);
        if (gate is not null)
            _gates.Close(gate, cause switch
            {
                FleetLossCause.TypeIIEvacuated => GateCloseReason.EmergencyProtocol,
                FleetLossCause.TypeIIIgnoredWarnings => GateCloseReason.SealedAfterFleetLoss,
                _ => GateCloseReason.WindowEnded
            });
    }
}

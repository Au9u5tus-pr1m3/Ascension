using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Xunit;
using static Ascension.Core.Tests.TestKit;

namespace Ascension.Core.Tests;

public class ExpeditionTests
{
    [Theory]
    [InlineData(EncounterType.TypeII)]
    [InlineData(EncounterType.TypeI)]
    [InlineData(EncounterType.NoLife)]
    public void Tutorial_run_always_meets_non_intelligent_life(EncounterType wouldOtherwiseBe)
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            var s = GameSession.NewGame("First", seed, Only(wouldOtherwiseBe));
            Assert.False(s.IsTutorialDone);
            var events = RunToEncounter(s);
            Assert.True(s.Expedition!.IsTutorial);
            Assert.Contains(events, e => e is ExpeditionStarted { IsTutorial: true });
            Assert.Equal(EncounterType.NonIntelligentLife, s.Expedition.Encounter);
            Assert.True(s.TakeSample());
            RunUntil(s, () => s.Expedition is null);
            Assert.True(s.IsTutorialDone);
            Assert.True(s.Resources.LifeSamples > 0);

            // Normal odds from run two.
            RunToEncounter(s);
            Assert.False(s.Expedition!.IsTutorial);
            Assert.Equal(wouldOtherwiseBe, s.Expedition.Encounter);
        }
    }

    [Fact]
    public void Phases_run_in_order_with_the_configured_lengths()
    {
        var s = GameSession.NewGame("Phases", 2);
        s.StartExpedition(FirstGate(s));
        Assert.True(s.Fleet.Ships.All(g => g.Status == ShipStatus.Deployed));
        Assert.False(s.StartExpedition(s.Gates[1].Id));
        var events = RunUntil(s, () => s.Expedition is null, step: 1);
        var phases = events.OfType<PhaseChanged>().ToList();
        Assert.Equal(new[] { ExpeditionPhase.Crossing, ExpeditionPhase.Scouting, ExpeditionPhase.Survey, ExpeditionPhase.Encounter, ExpeditionPhase.Return },
            phases.Select(p => p.Phase));
        Assert.Equal(new double[] { 120, 240, 480, 240, 120 }, phases.Select(p => p.DurationSeconds));
        Assert.Equal(20 * 60, s.State.OpenTimeSeconds, 0);
        Assert.Contains(events, e => e is AtlasLine { Event: AtlasEvent.FirstLanding });
        Assert.True(s.Fleet.IsReady);
        // Forges and Harvesters worked for the 16 minutes on the far side.
        Assert.Equal(100 + 2 * 1.0 * 16, s.Resources.Materials, 3);
        Assert.Equal(100 + 4 * 0.5 * 16, s.Resources.Fuel, 3);
    }

    [Fact]
    public void A_big_tick_carries_over_phase_boundaries()
    {
        var s = PastTutorial(Only(EncounterType.NoLife));
        s.StartExpedition(FirstGate(s));
        s.Tick(20 * 60);
        Assert.Null(s.Expedition);
        Assert.Single(s.RunHistory);
    }

    [Fact]
    public void Risky_choices_raise_threat_and_yield()
    {
        var safe = PastTutorial(Only(EncounterType.NoLife));
        var bold = PastTutorial(Only(EncounterType.NoLife));
        foreach (var s in new[] { safe, bold }) s.StartExpedition(FirstGate(s));

        RunUntil(bold, () => bold.Expedition!.Phase == ExpeditionPhase.Scouting);
        Assert.True(bold.PushDeeper());
        Assert.True(bold.PushDeeper());
        Assert.False(bold.PushDeeper()); // limited
        RunUntil(bold, () => bold.Expedition!.Phase == ExpeditionPhase.Survey);
        Assert.True(bold.ExtendSurvey());
        Assert.Contains(bold.DrainEvents(), e => e is ThreatChanged);
        RunUntil(bold, () => bold.Expedition!.Phase == ExpeditionPhase.Encounter);
        RunUntil(safe, () => safe.Expedition!.Phase == ExpeditionPhase.Encounter);

        Assert.True(bold.Expedition!.Threat > safe.Expedition!.Threat + 40);
        Assert.True(bold.Expedition.Cargo.Knowledge > safe.Expedition.Cargo.Knowledge + 40);
        Assert.InRange(safe.Expedition.Threat, 29, 31); // 12 minutes at 2.5 per minute
    }

    [Fact]
    public void High_threat_raises_the_odds_of_intelligent_encounters()
    {
        var s = GameSession.NewGame("Odds", 1);
        var calm = s.Expeditions.EncounterOdds(0, tutorial: false);
        var hot = s.Expeditions.EncounterOdds(100, tutorial: false);
        Assert.Equal(0.25, calm[EncounterType.NoLife], 6);
        Assert.Equal(0.60, calm[EncounterType.NonIntelligentLife], 6);
        Assert.Equal(0.12, calm[EncounterType.TypeI], 6);
        Assert.Equal(0.03, calm[EncounterType.TypeII], 6);
        Assert.True(hot[EncounterType.TypeI] > calm[EncounterType.TypeI]);
        Assert.True(hot[EncounterType.TypeII] > calm[EncounterType.TypeII]);
        Assert.Equal(1, hot.Values.Sum(), 6);
        Assert.Equal(1, s.Expeditions.EncounterOdds(100, tutorial: true)[EncounterType.NonIntelligentLife]);
    }

    [Fact]
    public void Encounter_odds_match_the_config_over_many_runs()
    {
        // A window that never ends, so 600 runs can use the same gate.
        var config = new GameConfig { ThreatPerMinute = 0, GateOpenMonthsAfterReached = 1e7 };
        var s = PastTutorial(config, seed: 5);
        var counts = new Dictionary<EncounterType, int>();
        for (int i = 0; i < 600; i++)
        {
            s.StartExpedition(FirstGate(s));
            s.Tick(14 * 60);
            var type = s.Expedition!.Encounter!.Value;
            counts[type] = counts.GetValueOrDefault(type) + 1;
            if (type == EncounterType.TypeII) s.TriggerEmergencyProtocol();
            else if (type == EncounterType.TypeI) { s.ChooseDiplomacy(); s.Tick(3600); }
            else s.Tick(3600);
            s.RestoreFleet();
            Assert.Null(s.Expedition);
        }
        Assert.InRange(counts[EncounterType.NoLife] / 600.0, 0.19, 0.31);
        Assert.InRange(counts[EncounterType.NonIntelligentLife] / 600.0, 0.53, 0.67);
        Assert.InRange(counts[EncounterType.TypeI] / 600.0, 0.07, 0.17);
        Assert.InRange(counts.GetValueOrDefault(EncounterType.TypeII) / 600.0, 0.005, 0.07);
    }

    [Fact]
    public void No_life_loop_brings_home_knowledge_only()
    {
        var s = PastTutorial(Only(EncounterType.NoLife));
        var events = RunToEncounter(s);
        Assert.Contains(events, e => e is EncounterStarted { Type: EncounterType.NoLife });
        Assert.DoesNotContain(PlayerOption.TakeSample, s.AvailableOptions);
        Assert.True(s.Observe());
        RunUntil(s, () => s.Expedition is null);

        Assert.True(s.Resources.Knowledge > 50);
        Assert.Equal(0, s.Resources.LifeSamples);
        Assert.Empty(s.Resources.LifePieces);
        var record = Assert.Single(s.MapRecords);
        Assert.Equal(EncounterType.NoLife, record.Encounter);
        Assert.Equal(MapRecordKind.WorldSurveyed, record.Kind);
        Assert.NotNull(record.World);
        Assert.Equal(RunOutcome.Returned, s.RunHistory[0].Outcome);
    }

    [Fact]
    public void Non_intelligent_life_loop_observe_and_sample_freely()
    {
        var s = PastTutorial(Only(EncounterType.NonIntelligentLife));
        RunToEncounter(s);
        var world = s.Expedition!.World;
        double threat = s.Expedition.Threat;
        int observed = 0, sampled = 0;
        while (s.Observe()) observed++;
        while (s.TakeSample()) sampled++;
        Assert.Equal(5, observed);
        Assert.Equal(3, sampled);
        Assert.Equal(threat, s.Expedition.Threat); // free: no threat cost
        Assert.True(s.ReturnHome());
        var events = RunUntil(s, () => s.Expedition is null);

        Assert.Equal(3, s.Resources.LifeSamples);
        Assert.Equal(world.LifePieces, s.Resources.LifePieces);
        Assert.Equal(0, s.Resources.DiplomacyKnowledge);
        var record = Assert.Single(s.MapRecords);
        Assert.Equal(world.LifePieces, record.LifePieces);
        Assert.Equal(world.Name, record.World!.Name);
        Assert.Contains(events, e => e is ExpeditionReturned);
        Assert.Contains(events, e => e is AtlasLine { Event: AtlasEvent.FirstLife });
    }

    [Fact]
    public void Type_I_diplomacy_gives_more_knowledge_takes_longer_and_is_mind_eligible()
    {
        var config = Only(EncounterType.TypeI);
        config.ThreatPerMinute = 0; // calm fleet: talks cannot be lost
        var s = PastTutorial(config);
        var events = RunToEncounter(s);
        Assert.Contains(events, e => e is ChoiceRequired { Kind: ChoiceKind.DiplomacyOrWar });
        Assert.Equal(new[] { PlayerOption.Diplomacy, PlayerOption.War }, s.AvailableOptions);
        Assert.True(s.IsWaitingForChoice);
        double before = s.Expedition!.Cargo.Knowledge;
        s.Tick(600); // the run waits for the decision
        Assert.Equal(EncounterStage.AwaitingTypeIChoice, s.Expedition.Stage);

        Assert.True(s.ChooseDiplomacy());
        Assert.Equal(480, s.Expedition.PhaseDurationSeconds); // twice the normal encounter
        events = RunUntil(s, () => s.Expedition is null);

        Assert.Contains(events, e => e is DiplomacyWon);
        Assert.Equal(80, s.Resources.DiplomacyKnowledge, 6);
        Assert.Equal(before + 80, s.Resources.Knowledge, 6);
        Assert.Single(s.Resources.LifePieces);
        Assert.Equal(TypeIOutcome.DiplomacySucceeded, s.MapRecords.Single().TypeIOutcome);
        Assert.Equal(100, s.Resources.Materials - 2 * 20, 3); // no war cost: only the 20 far-side minutes of Forge output
    }

    [Fact]
    public void Type_I_war_is_fast_costs_supplies_and_cannot_feed_mind_nodes()
    {
        var s = PastTutorial(Only(EncounterType.TypeI));
        RunToEncounter(s);
        double before = s.Expedition!.Cargo.Knowledge;
        double materials = s.Resources.Materials, fuel = s.Resources.Fuel;
        Assert.True(s.ChooseWar());
        Assert.Equal(materials - 40, s.Resources.Materials, 6);
        Assert.Equal(fuel - 40, s.Resources.Fuel, 6);
        Assert.Equal(120, s.Expedition.PhaseDurationSeconds); // half the normal encounter
        var events = new List<GameEvent>(s.DrainEvents());
        events.AddRange(RunUntil(s, () => s.Expedition is null));

        Assert.Contains(events, e => e is AtlasLine { Event: AtlasEvent.WarChosen });
        Assert.Contains(events, e => e is WarWon { SamplesGained: 4 });
        Assert.Equal(4, s.Resources.LifeSamples);
        Assert.Equal(before + 10, s.Resources.Knowledge, 6);
        Assert.Equal(0, s.Resources.DiplomacyKnowledge);
        Assert.Empty(s.Resources.LifePieces);
        Assert.Equal(TypeIOutcome.War, s.MapRecords.Single().TypeIOutcome);
        // Mind research stays locked: no life pieces and no diplomacy knowledge came from the war.
        s.Resources.Knowledge = 10_000;
        Assert.False(s.CanStartResearch("mind-1", out _));
    }

    [Fact]
    public void War_is_not_offered_when_the_fleet_cannot_pay_for_it()
    {
        var s = PastTutorial(Only(EncounterType.TypeI));
        RunToEncounter(s);
        s.Resources.Fuel = 0;
        Assert.Equal(new[] { PlayerOption.Diplomacy }, s.AvailableOptions);
        Assert.False(s.ChooseWar());
    }

    private static GameSession TalksLostSession()
    {
        var config = Only(EncounterType.TypeI);
        config.ThreatPerMinute = 20; // threat is pinned at 100 by the time talks begin
        config.TalksMaxLossChance = 1;
        var s = PastTutorial(config);
        RunToEncounter(s);
        Assert.Equal(100, s.Expedition!.Threat);
        Assert.True(s.ChooseDiplomacy());
        var events = RunUntil(s, () => s.IsWaitingForChoice);
        Assert.Contains(events, e => e is TalksLost);
        Assert.Contains(events, e => e is ChoiceRequired { Kind: ChoiceKind.TalksLost });
        Assert.Contains(events, e => e is AtlasLine { Event: AtlasEvent.TalksLost });
        Assert.Equal(new[] { PlayerOption.GoHomeWithWhatWeHave, PlayerOption.GoToWar }, s.AvailableOptions);
        return s;
    }

    [Fact]
    public void Talks_lost_then_go_home_with_what_we_have()
    {
        var s = TalksLostSession();
        double carried = s.Expedition!.Cargo.Knowledge;
        Assert.True(s.GoHomeWithWhatWeHave());
        Assert.Equal(ExpeditionPhase.Return, s.Expedition.Phase);
        RunUntil(s, () => s.Expedition is null);
        Assert.Equal(carried, s.Resources.Knowledge, 6);
        Assert.Equal(0, s.Resources.DiplomacyKnowledge);
        Assert.Equal(TypeIOutcome.TalksLostWentHome, s.MapRecords.Single().TypeIOutcome);
        Assert.True(s.Fleet.IsReady);
    }

    [Fact]
    public void Talks_lost_then_go_to_war()
    {
        var s = TalksLostSession();
        Assert.True(s.GoToWar());
        Assert.Equal(EncounterStage.War, s.Expedition!.Stage);
        var events = RunUntil(s, () => s.Expedition is null);
        Assert.Contains(events, e => e is WarWon);
        Assert.Equal(0, s.Resources.DiplomacyKnowledge);
        Assert.Equal(4, s.Resources.LifeSamples);
        Assert.Equal(TypeIOutcome.TalksLostWar, s.MapRecords.Single().TypeIOutcome);
    }

    [Fact]
    public void Low_threat_talks_are_never_lost()
    {
        var s = GameSession.NewGame("Calm", 1);
        var e = new ExpeditionState { Threat = 40 };
        Assert.Equal(0, s.Expeditions.TalksLossChance(e));
        e.Threat = 100;
        Assert.Equal(0.5, s.Expeditions.TalksLossChance(e), 6);
    }

    [Fact]
    public void Type_II_emergency_protocol_carries_knowledge_and_samples_home()
    {
        var s = PastTutorial(Only(EncounterType.TypeII));
        s.Resources.Knowledge = 500;
        s.Resources.LifeSamples = 7;
        s.Resources.LifePieces.Add("Nerve Net");
        Assert.True(s.StartResearch("science-1"));
        s.Tick(600, gameOpen: false);
        Assert.True(s.Research.IsCompleted("science-1"));
        double homeKnowledge = s.Resources.Knowledge;

        var gate = s.Gates[0];
        var events = RunToEncounter(s);
        Assert.Contains(events, e => e is EncounterStarted { Type: EncounterType.TypeII });
        Assert.Contains(events, e => e is TypeIIWarning { Level: 1, Of: 3 });
        Assert.Contains(PlayerOption.EmergencyProtocol, s.AvailableOptions);

        // The ladder gives time to gather a little more.
        Assert.True(s.Observe());
        events = RunUntil(s, () => s.Expedition!.TypeIIWarningsIssued == 3, step: 1);
        Assert.Contains(events, e => e is TypeIIWarning { Level: 2 });
        Assert.Contains(events, e => e is TypeIIWarning { Level: 3 });
        Assert.Contains(events, e => e is ChoiceRequired { Kind: ChoiceKind.EmergencyProtocol });
        Assert.Equal(3, events.Count(e => e is AtlasLine { Event: AtlasEvent.TypeIIWarning }) + 1);
        Assert.True(s.Observe());
        double carried = s.Expedition!.Cargo.Knowledge;
        double month = s.WorldMonth;

        Assert.True(s.TriggerEmergencyProtocol());
        events = s.DrainEvents().ToList();
        Assert.Contains(events, e => e is EmergencyProtocolTriggered);
        Assert.Contains(events, e => e is FleetLost { Cause: FleetLossCause.TypeIIEvacuated, Evacuated: true });
        Assert.Contains(events, e => e is GateClosed c && c.GateId == gate.Id && c.Reason == GateCloseReason.EmergencyProtocol);
        Assert.Contains(events, e => e is GateDiscovered);

        // Carried over: knowledge, samples, pieces, research.
        Assert.Equal(homeKnowledge + carried, s.Resources.Knowledge, 6);
        Assert.Equal(7, s.Resources.LifeSamples);
        Assert.Contains("Nerve Net", s.Resources.LifePieces);
        Assert.True(s.Research.IsCompleted("science-1"));
        // Lost: the fleet, the gate.
        Assert.Null(s.Expedition);
        Assert.Equal(1, s.State.LostFleetCount);
        Assert.True(s.Fleet.Ships.All(g => g.Status == ShipStatus.Lost));
        Assert.True(gate.Closed);
        Assert.Equal(3, s.Gates.Count);
        var record = s.MapRecords.Single(r => r.Kind == MapRecordKind.WorldSurveyed);
        Assert.Equal(EncounterType.TypeII, record.Encounter);
        Assert.Contains("No Ascendants", record.Note);
        Assert.True(record.GateClosed);
        Assert.Contains(s.MapRecords, r => r.Kind == MapRecordKind.GateClosed && r.GateId == gate.Id);
        // Atlas remembers only up to the evacuation.
        Assert.True(s.State.Atlas.LastLossEvacuated);
        Assert.Equal(month, s.State.Atlas.RememberedUpToMonth);

        // Restart with a new fleet.
        Assert.False(s.StartExpedition(s.Gates[0].Id));
        Assert.True(s.RestoreFleet());
        Assert.Contains(s.DrainEvents(), e => e is AtlasLine { Event: AtlasEvent.FleetLostRestored });
        Assert.Equal(1, s.State.Atlas.RestoredCount);
        Assert.True(s.Fleet.IsReady);
        Assert.True(s.StartExpedition(s.Gates[0].Id));
        Assert.False(s.Expedition!.IsTutorial);
    }

    [Fact]
    public void Type_II_ignoring_the_last_warning_destroys_the_fleet_and_keeps_only_what_was_home()
    {
        var s = PastTutorial(Only(EncounterType.TypeII));
        s.Resources.Knowledge = 123;
        var gate = s.Gates[0];
        RunToEncounter(s);
        Assert.True(s.Observe());
        Assert.True(s.Expedition!.Cargo.Knowledge > 0);
        var events = RunUntil(s, () => s.Expedition is null, step: 1);

        Assert.Equal(3, events.OfType<TypeIIWarning>().Count() + 1);
        Assert.Contains(events, e => e is FleetLost { Cause: FleetLossCause.TypeIIIgnoredWarnings, Evacuated: false });
        Assert.Equal(123, s.Resources.Knowledge);
        Assert.Equal(0, s.Resources.LifeSamples);
        Assert.Equal(1, s.State.LostFleetCount);
        Assert.True(gate.Closed);
        Assert.False(s.State.Atlas.LastLossEvacuated);
        Assert.True(s.RestoreFleet());
        Assert.Contains(s.DrainEvents(), e => e is AtlasLine { Event: AtlasEvent.FleetLostNoMemory });
    }
}

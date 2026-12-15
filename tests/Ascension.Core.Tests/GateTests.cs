using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Xunit;
using static Ascension.Core.Tests.TestKit;

namespace Ascension.Core.Tests;

public class GateTests
{
    [Fact]
    public void New_game_has_three_gates_and_the_first_is_the_tutorial_gate()
    {
        var s = GameSession.NewGame("Gates", 1);
        Assert.Equal(3, s.Gates.Count);
        Assert.True(s.Gates[0].IsTutorialGate);
        Assert.All(s.Gates, g => Assert.Equal(GateState.Ahead, s.GateStateOf(g)));
        Assert.Equal(3, s.Gates.Select(g => g.DestinationId).Distinct().Count());
        Assert.Equal(6, s.Gates[0].MonthsUntilReached(s.WorldMonth), 6);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(99)]
    public void There_are_always_three_open_gates_and_one_ahead(int seed)
    {
        var s = GameSession.NewGame("Gates", seed);
        var events = new List<GameEvent>();
        for (int minute = 0; minute < 4000; minute++)
        {
            s.Tick(60);
            Assert.Equal(3, s.Gates.Count);
            Assert.Contains(s.Gates, g => s.GateStateOf(g) == GateState.Ahead);
            events.AddRange(s.DrainEvents());
        }
        Assert.True(s.ClosedGates.Count >= 5);
        Assert.Equal(s.ClosedGates.Count, events.OfType<GateClosed>().Count());
        Assert.Equal(s.ClosedGates.Count, events.OfType<GateDiscovered>().Count());
        // Every closed gate is a permanent record on the map.
        foreach (var g in s.ClosedGates)
        {
            Assert.Equal(GateState.Closed, s.GateStateOf(g));
            Assert.Contains(s.MapRecords, r => r.Kind == MapRecordKind.GateClosed && r.GateId == g.Id);
            Assert.False(s.StartExpedition(g.Id));
        }
    }

    [Fact]
    public void Warnings_come_in_order_early_then_urgent_then_closed()
    {
        var s = GameSession.NewGame("Gates", 4);
        string id = FirstGate(s);
        var events = RunUntil(s, () => s.ClosedGates.Any(g => g.Id == id), step: 30)
            .Where(e => e is GateWarning w && w.GateId == id || e is GateClosed c && c.GateId == id || e is GateReached r && r.GateId == id).ToList();
        Assert.Equal(4, events.Count);
        Assert.IsType<GateReached>(events[0]);
        Assert.Equal(GateWarningLevel.Early, ((GateWarning)events[1]).Level);
        Assert.Equal(GateWarningLevel.Urgent, ((GateWarning)events[2]).Level);
        Assert.Equal(GateCloseReason.WindowEnded, ((GateClosed)events[3]).Reason);
    }

    [Fact]
    public void Warning_levels_follow_the_fraction_of_the_window_left()
    {
        var gate = new Gate { DiscoveredAtMonth = 0, ReachedAtMonth = 60, ClosesAtMonth = 100 };
        Assert.Equal(GateState.Ahead, gate.StateAt(10));
        Assert.Equal(GateState.Open, gate.StateAt(60));
        Assert.Equal(0.25, gate.WindowFractionLeft(75), 6);
        Assert.Equal(0.05, gate.WindowFractionLeft(95), 6);
        Assert.Equal(0, gate.WindowFractionLeft(120), 6);
    }

    [Fact]
    public void Tutorial_gate_cannot_close_during_the_tutorial_run()
    {
        var config = new GameConfig { TutorialGateReachedInMonths = 1, GateOpenMonthsAfterReached = 2 };
        var s = GameSession.NewGame("Tutorial", 8, config);
        var gate = s.Gates[0];
        Assert.True(s.StartExpedition(gate.Id));
        var events = RunUntil(s, () => s.Expedition is { Phase: ExpeditionPhase.Encounter });
        Assert.True(s.WorldMonth > gate.ClosesAtMonth);
        Assert.False(gate.Closed);
        Assert.DoesNotContain(events, e => e is ForcedRecall);

        events = RunUntil(s, () => s.Expedition is null);
        s.Tick(1);
        events.AddRange(s.DrainEvents());
        Assert.DoesNotContain(events, e => e is ForcedRecall);
        Assert.True(gate.Closed);
        Assert.Equal(3, s.Gates.Count);
    }

    [Fact]
    public void Forced_recall_accepted_brings_the_fleet_home_with_what_it_has()
    {
        var s = PastTutorial(Only(EncounterType.NonIntelligentLife));
        var gate = s.Gates[0];
        s.StartExpedition(gate.Id);
        RunUntil(s, () => s.Expedition!.Phase == ExpeditionPhase.Survey);
        gate.ClosesAtMonth = s.WorldMonth + 1; // the window is about to end with the fleet on the far side

        var events = RunUntil(s, () => s.Expedition!.ForcedRecallPending);
        Assert.Contains(events, e => e is ForcedRecall f && f.GateId == gate.Id);
        Assert.Contains(events, e => e is ChoiceRequired { Kind: ChoiceKind.ForcedRecall });
        Assert.Equal(new[] { PlayerOption.AcceptRecall, PlayerOption.RefuseRecall }, s.AvailableOptions);

        // Nothing moves until the player answers.
        double elapsed = s.Expedition!.PhaseElapsedSeconds;
        s.Tick(120);
        Assert.Equal(elapsed, s.Expedition.PhaseElapsedSeconds);
        Assert.False(gate.Closed);

        Assert.True(s.AcceptRecall());
        Assert.Equal(ExpeditionPhase.Return, s.Expedition.Phase);
        double carried = s.Expedition.Cargo.Knowledge;
        Assert.True(carried > 0);
        RunUntil(s, () => s.Expedition is null);
        s.Tick(1);

        Assert.Equal(RunOutcome.ForcedRecall, s.RunHistory[^1].Outcome);
        Assert.Equal(carried, s.Resources.Knowledge, 6);
        Assert.True(gate.Closed);
        Assert.True(s.Fleet.IsReady);
        Assert.Equal(0, s.State.LostFleetCount);
    }

    [Fact]
    public void Forced_recall_refused_loses_the_fleet()
    {
        var s = PastTutorial(Only(EncounterType.NonIntelligentLife));
        var gate = s.Gates[0];
        s.StartExpedition(gate.Id);
        RunUntil(s, () => s.Expedition!.Phase == ExpeditionPhase.Survey);
        gate.ClosesAtMonth = s.WorldMonth + 1;
        RunUntil(s, () => s.Expedition!.ForcedRecallPending);

        Assert.True(s.RefuseRecall());
        var events = s.DrainEvents();
        Assert.Contains(events, e => e is FleetLost { Cause: FleetLossCause.RecallRefused, Evacuated: false });
        Assert.Null(s.Expedition);
        Assert.True(s.Fleet.IsLost);
        Assert.Equal(1, s.State.LostFleetCount);
        Assert.Equal(0, s.Resources.Knowledge);
        Assert.True(gate.Closed);
        Assert.Equal(3, s.Gates.Count);
        Assert.Equal(RunOutcome.FleetLostRecallRefused, s.RunHistory[^1].Outcome);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Xunit;
using Xunit.Abstractions;
using static Ascension.Core.Tests.TestKit;

namespace Ascension.Core.Tests;

public class PlaythroughTests
{
    private readonly ITestOutputHelper _out;
    public PlaythroughTests(ITestOutputHelper output) { _out = output; }

    /// <summary>A simple careful player: talks first, takes every sample, researches everything, evacuates on the second warning.</summary>
    private static void PlayOneStep(GameSession s)
    {
        if (s.Fleet.IsLost) s.RestoreFleet();
        if (s.Expedition is null && s.Fleet.IsReady)
        {
            // Prefer the gate that closes soonest, so no destination is wasted.
            s.StartExpedition(s.Gates.OrderBy(g => g.ClosesAtMonth).First().Id);
        }

        var options = s.AvailableOptions;
        if (options.Contains(PlayerOption.AcceptRecall)) s.AcceptRecall();
        else if (options.Contains(PlayerOption.EmergencyProtocol))
        {
            if (options.Contains(PlayerOption.Observe)) s.Observe();
            if (s.Expedition!.TypeIIWarningsIssued >= 2) s.TriggerEmergencyProtocol();
        }
        else if (options.Contains(PlayerOption.Diplomacy)) s.ChooseDiplomacy();
        else if (options.Contains(PlayerOption.GoHomeWithWhatWeHave)) s.GoHomeWithWhatWeHave();
        else
        {
            if (options.Contains(PlayerOption.TakeSample)) s.TakeSample();
            if (options.Contains(PlayerOption.Observe)) s.Observe();
        }

        foreach (var track in Enum.GetValues<ResearchTrack>())
        {
            var next = s.Research.NextOn(track);
            if (next is not null) s.StartResearch(next.Id);
        }
        while (s.BuildNextBrainNode()) { }
    }

    [Theory]
    [InlineData(2026)]
    [InlineData(7)]
    public void Headless_playthrough_reaches_GameWon(int seed)
    {
        // DebugTimeScale 120: each quarter-second tick is 30 game seconds.
        var s = GameSession.NewGame("Headless", seed, new GameConfig { DebugTimeScale = 120 });
        var seen = new HashSet<Type>();
        s.EventRaised += e => seen.Add(e.GetType());

        int steps = 0;
        const int maxSteps = 200 * 120; // 200 game hours
        while (!s.IsGameWon && steps++ < maxSteps)
        {
            s.Tick(0.25);
            PlayOneStep(s);
            Assert.Equal(3, s.Gates.Count);
            Assert.Contains(s.Gates, g => s.GateStateOf(g) == GateState.Ahead);
        }

        _out.WriteLine($"seed {seed}: won={s.IsGameWon} open hours={s.OpenTimeHours:0.0} runs={s.RunHistory.Count} lost fleets={s.State.LostFleetCount} " +
                       $"closed gates={s.ClosedGates.Count} pieces={s.Resources.LifePieces.Count} diplomacy={s.Resources.DiplomacyKnowledge:0} " +
                       $"research={s.State.Research.Completed.Count} brain={s.Brain.CompletedCount} knowledge left={s.Resources.Knowledge:0}");
        foreach (var g in s.RunHistory.GroupBy(r => r.Encounter))
            _out.WriteLine($"  {g.Key}: {g.Count()}");

        Assert.True(s.IsGameWon, "missing: " + string.Join("; ", s.Brain.MissingForNext()));
        Assert.True(s.OpenTimeHours >= 35);
        Assert.Equal(10, s.Brain.CompletedCount);
        Assert.Equal(25, s.State.Research.Completed.Count);
        Assert.True(s.RunHistory[0].IsTutorial);
        Assert.Equal(EncounterType.NonIntelligentLife, s.RunHistory[0].Encounter);
        Assert.Contains(typeof(GameWon), seen);
        Assert.Contains(typeof(GateClosed), seen);
        Assert.Contains(typeof(GateDiscovered), seen);
        Assert.Contains(typeof(ResearchCompleted), seen);
        Assert.Contains(typeof(BrainNodeCompleted), seen);
        Assert.Contains(typeof(AtlasLine), seen);
        Assert.Contains(s.MapRecords, r => r.Kind == MapRecordKind.GateClosed);
        Assert.Equal(s.RunHistory.Count, s.MapRecords.Count(r => r.Kind == MapRecordKind.WorldSurveyed));

        // The finished game still saves and loads.
        var loaded = GameSession.Load(s.Save(T0), T0);
        Assert.True(loaded.IsGameWon);
    }
}

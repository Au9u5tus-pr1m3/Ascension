using System.Linq;
using Ascension.Core;
using Xunit;
using static Ascension.Core.Tests.TestKit;

namespace Ascension.Core.Tests;

public class ResearchBrainTests
{
    [Fact]
    public void Catalogue_has_five_tracks_of_five_and_ten_brain_nodes()
    {
        var c = new GameConfig();
        Assert.Equal(25, c.ResearchNodes.Count);
        Assert.Equal(25, c.ResearchNodes.Select(n => n.Id).Distinct().Count());
        foreach (var track in System.Enum.GetValues<ResearchTrack>())
            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, c.ResearchNodes.Where(n => n.Track == track).Select(n => n.Tier).OrderBy(t => t));
        Assert.All(c.ResearchNodes.Where(n => n.IsShipUpgrade), n => Assert.True(n.CostMaterials > 0 && n.CostFuel > 0 && n.CostKnowledge == 0));
        Assert.All(c.ResearchNodes.Where(n => !n.IsShipUpgrade), n => Assert.True(n.CostKnowledge > 0 && n.CostMaterials == 0));
        Assert.All(c.ResearchNodes.Where(n => n.Track == ResearchTrack.Mind), n => Assert.True(n.RequiredDiplomacyKnowledge > 0 || n.RequiredLifePieces > 0));

        Assert.Equal(new[] { "Memory Lattice", "Pattern Sense", "Language Core", "Attention", "Dream Engine", "Empathy Loop", "Self-Model", "Curiosity Drive", "Sleep Cycle", "Unified Awareness" },
            c.BrainNodes.Select(n => n.Name));
        Assert.True(c.BrainNodes.Count(n => n.RequiredDiplomacyKnowledge > 0) >= 3);
        Assert.All(c.BrainNodes, n => Assert.All(n.RequiredResearch, id => Assert.Contains(c.ResearchNodes, r => r.Id == id)));
        Assert.True(c.BrainNodes[^1].RequiresOpenTimeFloor);
        Assert.Equal(1, c.BrainNodes.Count(n => n.RequiresOpenTimeFloor));
        Assert.True(c.LifePiecePool.Distinct().Count() >= c.BrainNodes.Max(n => n.RequiredLifePieces));
    }

    [Fact]
    public void Research_timers_costs_and_one_at_a_time_per_track()
    {
        var s = GameSession.NewGame("Lab", 1);
        Assert.False(s.CanStartResearch("science-1", out string reason));
        Assert.Equal("Not enough knowledge.", reason);
        s.Resources.Knowledge = 200;
        s.Resources.LifeSamples = 5;

        Assert.False(s.StartResearch("science-2")); // order
        Assert.True(s.StartResearch("science-1"));
        Assert.Equal(170, s.Resources.Knowledge);
        Assert.Contains(s.DrainEvents(), e => e is ResearchStarted { NodeId: "science-1", DurationSeconds: 300 });
        Assert.False(s.StartResearch("science-1"));
        Assert.True(s.StartResearch("propulsion-1")); // another track runs alongside
        Assert.Equal(2, s.State.Research.Active.Count);

        s.Tick(299);
        Assert.False(s.Research.IsCompleted("science-1"));
        Assert.False(s.CanStartResearch("science-2", out reason));
        Assert.Equal("This track is busy.", reason);
        s.Tick(1);
        Assert.True(s.Research.IsCompleted("science-1"));
        Assert.Equal(2, s.DrainEvents().OfType<ResearchCompleted>().Count());

        Assert.True(s.StartResearch("science-2")); // 15 minutes, runs while the game is closed
        Assert.Equal(4, s.Resources.LifeSamples);
        s.Tick(15 * 60, gameOpen: false);
        Assert.True(s.Research.IsCompleted("science-2"));
        Assert.Equal(1.30, s.Modifiers.KnowledgeMultiplier, 6);
        Assert.Equal("science-3", s.Research.NextOn(ResearchTrack.Science)!.Id);
    }

    [Fact]
    public void Ship_upgrades_cost_materials_and_fuel()
    {
        var s = GameSession.NewGame("Hangar", 1);
        Assert.True(s.StartResearch("defence-1")); // Dust Shields: 40 + 40 from the starting 100
        Assert.Equal(60, s.Resources.Materials);
        Assert.Equal(60, s.Resources.Fuel);
        Assert.Equal(0, s.Resources.Knowledge);
    }

    [Fact]
    public void Mind_nodes_need_life_pieces_or_diplomacy_knowledge()
    {
        var s = GameSession.NewGame("Mind", 1);
        s.Resources.Knowledge = 100_000;
        s.Resources.LifeSamples = 100;
        Assert.False(s.CanStartResearch("mind-1", out string reason));
        Assert.Contains("life pieces", reason);
        s.Resources.LifePieces.AddRange(new[] { "Nerve Net", "Synapse", "Memory Trace" });
        Assert.True(s.StartResearch("mind-1"));
        s.Tick(3600, gameOpen: false);
        Assert.True(s.StartResearch("mind-2"));
        s.Tick(3600, gameOpen: false);
        Assert.False(s.CanStartResearch("mind-3", out reason));
        Assert.Contains("diplomacy", reason);
        s.Resources.DiplomacyKnowledge = 40;
        Assert.True(s.StartResearch("mind-3"));
    }

    [Fact]
    public void Research_effects_change_the_expedition()
    {
        var s = PastTutorial(Only(EncounterType.NoLife));
        s.State.Research.Completed.AddRange(new[] { "propulsion-1", "propulsion-2", "defence-1", "science-1" });
        s.StartExpedition(FirstGate(s));
        Assert.Equal(120 * 0.8, s.Expedition!.PhaseDurationSeconds, 6);
        RunUntil(s, () => s.Expedition!.Phase == ExpeditionPhase.Encounter, step: 1);
        Assert.Equal(12 * 2.5 * 0.9, s.Expedition!.Threat, 3);
        Assert.Equal((4 * 2 + 8 * 5 + 10) * 1.15, s.Expedition.Cargo.Knowledge, 3);
    }

    private static GameSession ReadyForBrain(GameConfig? config = null)
    {
        var s = GameSession.NewGame("Brain", 1, config);
        GiveEverything(s);
        s.State.Research.Completed.AddRange(s.Config.ResearchNodes.Select(n => n.Id));
        return s;
    }

    [Fact]
    public void Brain_nodes_need_their_research_pieces_and_diplomacy()
    {
        var s = GameSession.NewGame("Brain", 1);
        Assert.False(s.BuildNextBrainNode());
        Assert.Contains("Sharper Telescopes", string.Join("|", s.Brain.MissingForNext()));
        s.Resources.Knowledge = 10_000;
        s.Resources.LifeSamples = 100;
        s.State.Research.Completed.AddRange(s.Config.ResearchNodes.Select(n => n.Id));
        Assert.False(s.BuildNextBrainNode()); // no life pieces yet
        s.Resources.LifePieces.AddRange(new[] { "A", "B", "C" });
        Assert.True(s.BuildNextBrainNode()); // Memory Lattice
        Assert.True(s.BuildNextBrainNode()); // Pattern Sense
        Assert.Equal("Language Core", s.Brain.Next!.Name);
        Assert.False(s.CanBuildNextBrainNode(out string reason)); // needs diplomacy-derived knowledge
        Assert.Contains("diplomacy", reason);
        s.Resources.DiplomacyKnowledge = 40;
        Assert.True(s.BuildNextBrainNode());
        var events = s.DrainEvents();
        Assert.Equal(new[] { 1, 2, 3 }, events.OfType<BrainNodeCompleted>().Select(e => e.Index));
        Assert.Equal(3, events.Count(e => e is AtlasLine { Event: AtlasEvent.BrainMilestone }));
    }

    [Fact]
    public void Final_brain_node_needs_35_hours_of_open_time()
    {
        var s = ReadyForBrain(new GameConfig { DebugTimeScale = 3600 }); // one real second = one hour
        for (int i = 0; i < 9; i++) Assert.True(s.BuildNextBrainNode());
        Assert.Equal("Unified Awareness", s.Brain.Next!.Name);

        Assert.False(s.CanBuildNextBrainNode(out string reason));
        Assert.Contains("35 hours with the game open", reason);
        Assert.Single(s.Brain.MissingForNext());

        s.Tick(100, gameOpen: false); // closed time does not count
        Assert.False(s.BuildNextBrainNode());
        s.Tick(34.9, gameOpen: true);
        Assert.False(s.BuildNextBrainNode());
        Assert.Equal(0.1 * 3600, s.Brain.OpenTimeRemainingSeconds, 3);
        Assert.False(s.IsGameWon);
        s.DrainEvents();

        s.Tick(0.1, gameOpen: true);
        Assert.True(s.OpenTimeHours >= 35);
        Assert.True(s.BuildNextBrainNode());
        var events = s.DrainEvents();
        Assert.Contains(events, e => e is BrainNodeCompleted { Index: 10, Name: "Unified Awareness" });
        Assert.Contains(events, e => e is GameWon);
        Assert.Contains(events, e => e is AtlasLine { Event: AtlasEvent.GameWon });
        Assert.True(s.IsGameWon);
        Assert.True(s.Brain.IsComplete);
        Assert.False(s.BuildNextBrainNode());
    }
}

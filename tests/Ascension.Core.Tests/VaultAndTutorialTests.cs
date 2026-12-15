using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Ascension.Core;
using Xunit;
using static Ascension.Core.Tests.TestKit;

namespace Ascension.Core.Tests;

public class VaultAndTutorialTests
{
    // ------------------------------------------------------------------ Archive Vault

    [Fact]
    public void A_new_game_starts_with_two_million_awake_and_no_bonus()
    {
        var s = GameSession.NewGame("Vault", 1);
        Assert.Equal(0, s.Thinkers.BatchesWoken);
        Assert.Equal(2_000_000, s.Thinkers.AwakeCount);
        Assert.Equal(0, s.Thinkers.Bonus);
        Assert.Equal(1, s.Modifiers.ResearchTimeMultiplier, 9);
    }

    [Fact]
    public void Waking_a_batch_costs_fuel_once_and_speeds_up_research()
    {
        var s = GameSession.NewGame("Vault", 1);
        s.Resources.Fuel = 100;
        double cost = s.Thinkers.NextFuelCost;
        Assert.True(s.CanWakeThinkers(out _));
        Assert.True(s.WakeThinkers());
        Assert.Equal(100 - cost, s.Resources.Fuel, 6);
        Assert.Equal(1, s.Thinkers.BatchesWoken);
        Assert.Equal(0.05, s.Thinkers.Bonus, 9);
        Assert.True(s.Thinkers.AwakeCount > 2_000_000);
        Assert.Contains(s.DrainEvents(), e => e is ThinkersWoken { Batch: 1 });

        // Time passing costs nothing more.
        s.Tick(600);
        Assert.Equal(100 - cost, s.Resources.Fuel, 6);

        // New research is shorter by the bonus.
        s.Resources.Knowledge = 1000;
        Assert.True(s.StartResearch("science-1"));
        var active = s.Research.ActiveOn(ResearchTrack.Science)!;
        double plain = s.Research.Find("science-1")!.DurationMinutes * 60;
        Assert.Equal(plain / 1.05, active.TotalSeconds, 6);
    }

    [Fact]
    public void Wake_bonuses_diminish_and_stop_at_the_cap()
    {
        var c = new GameConfig();
        double previous = double.MaxValue;
        for (int i = 0; i < 6; i++)
        {
            double b = ThinkerSystem.BatchBonus(c, i);
            Assert.True(b < previous);
            previous = b;
        }

        var s = GameSession.NewGame("Vault", 1);
        s.Resources.Fuel = 1_000_000;
        int guard = 0;
        while (s.WakeThinkers() && guard++ < 1000) { }
        Assert.True(guard < 1000);
        Assert.Equal(c.ThinkerBonusCap, s.Thinkers.Bonus, 9);
        Assert.True(s.Thinkers.IsCapped);
        Assert.False(s.CanWakeThinkers(out string reason));
        Assert.False(string.IsNullOrEmpty(reason));
        double fuel = s.Resources.Fuel;
        Assert.False(s.WakeThinkers());
        Assert.Equal(fuel, s.Resources.Fuel);
    }

    [Fact]
    public void Waking_needs_enough_fuel()
    {
        var s = GameSession.NewGame("Vault", 1);
        s.Resources.Fuel = s.Thinkers.NextFuelCost - 1;
        Assert.False(s.CanWakeThinkers(out string reason));
        Assert.Contains("fuel", reason);
        Assert.False(s.WakeThinkers());
        Assert.Equal(0, s.Thinkers.BatchesWoken);
    }

    [Fact]
    public void Woken_batches_survive_save_and_load()
    {
        var s = GameSession.NewGame("Vault", 1);
        s.Resources.Fuel = 1000;
        s.WakeThinkers(); s.WakeThinkers();
        var loaded = GameSession.Load(s.Save(T0), T0);
        Assert.Equal(2, loaded.Thinkers.BatchesWoken);
        Assert.Equal(s.Thinkers.Bonus, loaded.Thinkers.Bonus, 9);
    }

    [Fact]
    public void A_version_1_save_without_the_vault_loads_with_nothing_woken()
    {
        var s = GameSession.NewGame("Old", 5);
        var root = JsonNode.Parse(s.Save(T0))!.AsObject();
        root.Remove("Thinkers");
        root["Version"] = 1;
        var loaded = GameSession.Load(root.ToJsonString(), T0);
        Assert.Equal(SaveSystem.CurrentVersion, loaded.State.Version);
        Assert.NotNull(loaded.State.Thinkers);
        Assert.Equal(0, loaded.Thinkers.BatchesWoken);
        Assert.Equal(1, loaded.Modifiers.ResearchTimeMultiplier, 9);
    }

    [Fact]
    public void A_save_with_a_null_vault_still_loads()
    {
        var s = GameSession.NewGame("Old", 5);
        var root = JsonNode.Parse(s.Save(T0))!.AsObject();
        root["Thinkers"] = null;
        var loaded = GameSession.Load(root.ToJsonString(), T0);
        Assert.Equal(0, loaded.Thinkers.BatchesWoken);
    }

    // ------------------------------------------------------------------ tutorial world

    private static string? FindData(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string path = Path.Combine(dir.FullName, "data", file);
            if (File.Exists(path)) return path;
            dir = dir.Parent;
        }
        return null;
    }

    [Fact]
    public void The_tutorial_gate_leads_to_a_plausibly_habitable_real_planet()
    {
        string? planets = FindData("exoplanets.json");
        var cat = DestinationCatalog.FromJson(planets is null ? null : File.ReadAllText(planets), null);
        var c = new GameConfig();
        Assert.Contains(cat.Planets, p => DestinationCatalog.HabitabilityMiss(p, c.TutorialMinTempK, c.TutorialMaxTempK, c.TutorialMinRadiusEarth, c.TutorialMaxRadiusEarth) == 0);

        foreach (int seed in new[] { 1, 2, 3, 42, 999 })
        {
            var s = GameSession.NewGame("Tutorial", seed, catalog: cat);
            var gate = s.State.Gates.Single(g => g.IsTutorialGate);
            var dest = cat.Find(gate.DestinationId);
            Assert.NotNull(dest.Planet);
            Assert.InRange(dest.Planet!.EquilibriumTempK!.Value, 200, 320);
            Assert.InRange(dest.Planet.RadiusEarth!.Value, 0.7, 1.8);

            // Same seed, same world.
            var again = GameSession.NewGame("Tutorial", seed, catalog: cat);
            Assert.Equal(gate.DestinationId, again.State.Gates.Single(g => g.IsTutorialGate).DestinationId);

            // The first run surveys that real planet.
            Assert.True(s.StartExpedition(gate.Id));
            Assert.True(s.Expedition!.IsTutorial);
            Assert.True(s.Expedition.World.IsRealPlanet);
            Assert.InRange(s.Expedition.World.EquilibriumTempK, 200, 320);
        }
    }

    [Fact]
    public void Without_a_habitable_planet_the_tutorial_takes_the_closest_one()
    {
        var hot = new PlanetRecord { Name = "Hot b", HostStar = "Hot", EquilibriumTempK = 1500, RadiusEarth = 11 };
        var near = new PlanetRecord { Name = "Near b", HostStar = "Near", EquilibriumTempK = 340, RadiusEarth = 1.9 };
        var cat = new DestinationCatalog(new[] { hot, near }, null);
        var pick = cat.PickHabitable(new Random(3), Array.Empty<string>());
        Assert.Equal("exo:Near b", pick.Id);
    }

    // ------------------------------------------------------------------ recall and wording

    [Fact]
    public void Refusing_a_recall_works_on_the_first_call_through_Choose()
    {
        var s = PastTutorial(Only(EncounterType.NonIntelligentLife));
        var gate = s.Gates[0];
        s.StartExpedition(gate.Id);
        RunUntil(s, () => s.Expedition!.Phase == ExpeditionPhase.Survey);
        gate.ClosesAtMonth = s.WorldMonth + 1;
        RunUntil(s, () => s.Expedition!.ForcedRecallPending);

        Assert.Contains(PlayerOption.RefuseRecall, s.AvailableOptions);
        Assert.True(s.Choose(PlayerOption.RefuseRecall));
        Assert.Null(s.Expedition);
        Assert.True(s.Fleet.IsLost);
    }

    [Fact]
    public void Atlas_never_says_the_forbidden_words()
    {
        foreach (var line in AtlasLines.All.Values.SelectMany(x => x))
        {
            Assert.DoesNotMatch(@"\bAIs?\b", line);
            Assert.DoesNotContain("wormhole", line, StringComparison.OrdinalIgnoreCase);
        }
    }
}

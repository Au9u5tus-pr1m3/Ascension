using System;
using System.IO;
using System.Linq;
using Ascension.Core;
using Xunit;
using static Ascension.Core.Tests.TestKit;

namespace Ascension.Core.Tests;

public class SaveAndClockTests
{
    [Fact]
    public void Save_round_trip_keeps_everything()
    {
        var s = GameSession.NewGame("Long Light", 42);
        s.Resources.Knowledge = 500;
        Assert.True(s.StartExpedition(FirstGate(s)));
        RunUntil(s, () => s.Expedition!.Phase == ExpeditionPhase.Survey);
        Assert.True(s.StartResearch("science-1"));
        s.SetFlag("grove-seen");

        string json = s.Save(T0);
        var loaded = SaveSystem.Load(json);
        string again = SaveSystem.Save(loaded, T0);

        Assert.Equal(json, again);
        Assert.Equal("Long Light", loaded.Fleet.Name);
        Assert.Equal(SaveSystem.CurrentVersion, loaded.Version);
        Assert.Equal(ExpeditionPhase.Survey, loaded.Expedition!.Phase);
        Assert.Equal(s.Expedition!.World.Name, loaded.Expedition.World.Name);
        Assert.Contains("grove-seen", loaded.Flags.Custom);
        Assert.Equal(3, loaded.Gates.Count);
        Assert.Single(loaded.Research.Active);
    }

    [Fact]
    public void Save_file_round_trip()
    {
        string path = Path.Combine(Path.GetTempPath(), "ascension-test-" + Guid.NewGuid().ToString("N"), "save.json");
        try
        {
            var s = GameSession.NewGame("Filed", 3);
            s.Tick(90);
            s.SaveToFile(path, T0);
            var loaded = GameSession.LoadFile(path, T0);
            Assert.Equal("Filed", loaded.Fleet.Name);
            Assert.Equal(1.5, loaded.WorldMonth, 6);
            Assert.Equal(T0, loaded.State.SavedUtc);
        }
        finally
        {
            if (Directory.Exists(Path.GetDirectoryName(path)!)) Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void A_loaded_game_can_keep_playing_the_same_expedition()
    {
        var s = GameSession.NewGame("Resume", 11);
        s.StartExpedition(FirstGate(s));
        RunUntil(s, () => s.Expedition!.Phase == ExpeditionPhase.Scouting);
        var loaded = GameSession.Load(s.Save(T0), T0);
        RunUntil(loaded, () => loaded.Expedition is null);
        Assert.Single(loaded.RunHistory);
        Assert.True(loaded.IsTutorialDone);
    }

    [Fact]
    public void Offline_catch_up_advances_research_only()
    {
        var s = GameSession.NewGame("Sleeper", 1);
        s.Resources.Knowledge = 100;
        Assert.True(s.StartResearch("science-1")); // 5 minutes
        string json = s.Save(T0);

        var part = GameSession.Load(json, T0.AddSeconds(200));
        Assert.Equal(200, part.OfflineSecondsApplied, 6);
        Assert.Equal(100, part.Research.ActiveOn(ResearchTrack.Science)!.RemainingSeconds, 6);
        Assert.Equal(0, part.State.OpenTimeSeconds);
        Assert.Equal(0, part.WorldMonth);

        var full = GameSession.Load(json, T0.AddHours(3));
        Assert.True(full.Research.IsCompleted("science-1"));
        Assert.Contains(full.DrainEvents(), e => e is ResearchCompleted { NodeId: "science-1" });
        Assert.Equal(0, full.State.OpenTimeSeconds);
    }

    [Fact]
    public void Clock_moved_backwards_advances_by_zero()
    {
        var s = GameSession.NewGame("Sleeper", 1);
        s.Resources.Knowledge = 100;
        s.StartResearch("science-1");
        var back = GameSession.Load(s.Save(T0), T0.AddDays(-2));
        Assert.Equal(0, back.OfflineSecondsApplied);
        Assert.Equal(300, back.Research.ActiveOn(ResearchTrack.Science)!.RemainingSeconds, 6);
        Assert.Equal(0, SaveSystem.OfflineSeconds(T0, T0.AddSeconds(-1)));
        Assert.Equal(60, SaveSystem.OfflineSeconds(T0, T0.AddMinutes(1)));
    }

    [Fact]
    public void Old_saves_run_through_the_migration_hook()
    {
        var s = GameSession.NewGame("Old", 5);
        var node = System.Text.Json.Nodes.JsonNode.Parse(s.Save(T0))!.AsObject();
        node.Remove("Version");
        var original = SaveSystem.Migrations[0];
        bool called = false;
        try
        {
            SaveSystem.Migrations[0] = root => { called = true; original(root); };
            var loaded = SaveSystem.Load(node.ToJsonString());
            Assert.True(called);
            Assert.Equal(SaveSystem.CurrentVersion, loaded.Version);
            Assert.Equal("Old", loaded.Fleet.Name);
        }
        finally { SaveSystem.Migrations[0] = original; }
        Assert.Throws<InvalidDataException>(() => SaveSystem.Load("not json"));
    }

    [Fact]
    public void Tick_open_advances_clocks_and_closed_advances_research_only()
    {
        var s = GameSession.NewGame("Clock", 9);
        s.Resources.Knowledge = 100;
        s.StartResearch("science-1");
        s.Tick(120, gameOpen: true);
        Assert.Equal(120, s.State.OpenTimeSeconds, 6);
        Assert.Equal(2, s.WorldMonth, 6); // 1 real minute = 1 in-world month
        Assert.Equal(180, s.Research.ActiveOn(ResearchTrack.Science)!.RemainingSeconds, 6);

        s.Tick(180, gameOpen: false);
        Assert.Equal(120, s.State.OpenTimeSeconds, 6);
        Assert.Equal(2, s.WorldMonth, 6);
        Assert.True(s.Research.IsCompleted("science-1"));
        Assert.Equal("Year 1, Month 3", s.WorldDateText);
    }

    [Fact]
    public void Debug_time_scale_multiplies_time()
    {
        var s = GameSession.NewGame("Fast", 9, new GameConfig { DebugTimeScale = 60 });
        s.Tick(1);
        Assert.Equal(60, s.State.OpenTimeSeconds, 6);
        Assert.Equal(1, s.WorldMonth, 6);
    }

    [Fact]
    public void Same_seed_and_same_actions_give_the_same_game()
    {
        string Play()
        {
            var s = GameSession.NewGame("Twin", 1234);
            for (int run = 0; run < 4; run++)
            {
                s.StartExpedition(FirstGate(s));
                while (s.Expedition is not null)
                {
                    s.Tick(10);
                    foreach (var o in new[] { PlayerOption.EmergencyProtocol, PlayerOption.Diplomacy, PlayerOption.GoHomeWithWhatWeHave, PlayerOption.TakeSample, PlayerOption.Observe })
                        if (s.AvailableOptions.Contains(o)) { s.Choose(o); break; }
                }
                s.RestoreFleet();
            }
            return s.Save(T0);
        }
        Assert.Equal(Play(), Play());
    }
}

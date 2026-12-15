using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;

namespace Ascension.Core.Tests;

internal static class TestKit
{
    public static readonly DateTime T0 = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Config where every non-tutorial run meets the given encounter type and Atlas stays quiet on routine events.</summary>
    public static GameConfig Only(EncounterType type) => new()
    {
        OddsNoLife = type == EncounterType.NoLife ? 1 : 0,
        OddsNonIntelligentLife = type == EncounterType.NonIntelligentLife ? 1 : 0,
        OddsTypeI = type == EncounterType.TypeI ? 1 : 0,
        OddsTypeII = type == EncounterType.TypeII ? 1 : 0,
    };

    /// <summary>A new game with the tutorial already behind it.</summary>
    public static GameSession PastTutorial(GameConfig config, int seed = 7)
    {
        var s = GameSession.NewGame("Test Fleet", seed, config);
        s.State.Flags.TutorialDone = true;
        return s;
    }

    public static string FirstGate(GameSession s) => s.Gates[0].Id;

    /// <summary>Ticks in small steps until the condition holds. Fails the test if it never does.</summary>
    public static List<GameEvent> RunUntil(GameSession s, Func<bool> done, double step = 5, double maxSeconds = 6 * 3600)
    {
        var events = new List<GameEvent>();
        double t = 0;
        while (!done())
        {
            if (t > maxSeconds) throw new Xunit.Sdk.XunitException("Condition not reached in time.");
            s.Tick(step);
            t += step;
            events.AddRange(s.DrainEvents());
        }
        events.AddRange(s.DrainEvents());
        return events;
    }

    public static List<GameEvent> RunToEncounter(GameSession s)
    {
        Xunit.Assert.True(s.StartExpedition(FirstGate(s)));
        return RunUntil(s, () => s.Expedition is null || s.Expedition.Phase == ExpeditionPhase.Encounter);
    }

    public static void GiveEverything(GameSession s)
    {
        s.Resources.Knowledge = 1_000_000;
        s.Resources.LifeSamples = 10_000;
        s.Resources.Materials = 1_000_000;
        s.Resources.Fuel = 1_000_000;
        s.Resources.DiplomacyKnowledge = 10_000;
        s.Resources.LifePieces = s.Config.LifePiecePool.ToList();
    }
}

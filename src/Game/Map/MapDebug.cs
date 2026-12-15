using System;
using System.Linq;
using Ascension.Core;
using Godot;

namespace Ascension.Game.Map;

/// <summary>
/// Test-only helpers, used only when the ASC_DEBUG_MAP environment variable is set (screenshot runs).
/// ASC_DEBUG_MAP=/path/shot.png   wait, save a screenshot, quit.
/// ASC_DEBUG_MAP_LEVEL=universe|galaxy|system|gate|intro   what to show.
/// ASC_DEBUG_MAP_SIM=1|fleet      replace the session with a throwaway one that has finished a few runs
///                                 ("fleet" also leaves an expedition in flight). Nothing is saved.
/// ASC_DEBUG_MAP_DELAY=seconds    wait before the screenshot (default 2).
/// </summary>
public static class MapDebug
{
    public static string? ShotPath
    {
        get
        {
            var p = OS.GetEnvironment("ASC_DEBUG_MAP");
            return string.IsNullOrWhiteSpace(p) ? null : p;
        }
    }

    public static string Mode => OS.GetEnvironment("ASC_DEBUG_MAP_LEVEL").ToLowerInvariant();

    public static double Delay =>
        double.TryParse(OS.GetEnvironment("ASC_DEBUG_MAP_DELAY"), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var d) && d > 0 ? d : 2.0;

    public static void Prepare()
    {
        if ((object?)G.Session == null) G.Boot();
        var sim = OS.GetEnvironment("ASC_DEBUG_MAP_SIM");
        if (string.IsNullOrEmpty(sim)) return;
        try
        {
            var s = GameSession.NewGame("First Light", 4242, new GameConfig { DebugTimeScale = 120 }, G.Session.Catalog);
            typeof(G).GetProperty(nameof(G.Session))!.SetValue(null, s);
            for (int run = 0; run < 4; run++)
            {
                if (s.Fleet.IsLost) s.RestoreFleet();
                var gate = s.Gates[run % s.Gates.Count];
                if (!s.StartExpedition(gate.Id)) continue;
                Play(s, 40000);
                s.DrainEvents();
            }
            if (sim == "closed")
                for (int i = 0; i < 260 && s.ClosedGates.Count < 2; i++) s.Tick(0.5);
            if (sim == "fleet")
            {
                if (s.Fleet.IsLost) s.RestoreFleet();
                s.StartExpedition(s.Gates[^1].Id);
                for (int i = 0; i < 6; i++) s.Tick(0.05);
            }
            GD.Print($"MapDebug: simulated session, {s.MapRecords.Count} records, {s.ClosedGates.Count} closed gates, month {s.WorldMonth:0.0}");
        }
        catch (Exception e)
        {
            GD.PushWarning("MapDebug: simulation failed: " + e.Message);
        }
    }

    private static void Play(GameSession s, int maxSteps)
    {
        int samples = 0;
        for (int i = 0; i < maxSteps && s.Expedition != null; i++)
        {
            s.Tick(0.05);
            var exp = s.Expedition;
            if (exp == null) break;
            var o = s.AvailableOptions;
            if (o.Contains(PlayerOption.AcceptRecall)) s.AcceptRecall();
            else if (o.Contains(PlayerOption.Diplomacy)) s.ChooseDiplomacy();
            else if (o.Contains(PlayerOption.GoHomeWithWhatWeHave)) s.GoHomeWithWhatWeHave();
            else if (o.Contains(PlayerOption.EmergencyProtocol)) s.TriggerEmergencyProtocol();
            else if (o.Contains(PlayerOption.TakeSample) && samples < 3) { if (s.TakeSample()) samples++; else samples = 3; }
            else if (exp.Phase == ExpeditionPhase.Encounter && o.Contains(PlayerOption.ReturnHome)) s.ReturnHome();
        }
    }
}

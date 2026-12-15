using System;

namespace Ascension.Core;

/// <summary>Turns real seconds into game time.</summary>
public sealed class Clock
{
    private readonly GameState _s;
    private readonly GameConfig _c;
    private readonly ResearchSystem _research;
    private readonly ExpeditionEngine _expedition;
    private readonly GateSchedule _gates;

    public Clock(GameState state, GameConfig config, ResearchSystem research, ExpeditionEngine expedition, GateSchedule gates)
    {
        _s = state; _c = config; _research = research; _expedition = expedition; _gates = gates;
    }

    /// <summary>
    /// Research always advances. With the game open, the open-time counter, the in-world date, the gates and the
    /// active expedition advance too. Returns the scaled seconds applied (realSeconds x DebugTimeScale).
    /// </summary>
    public double Tick(double realSeconds, bool gameOpen)
    {
        if (!(realSeconds > 0) || !double.IsFinite(realSeconds)) return 0;
        double t = realSeconds * Math.Max(0, _c.DebugTimeScale);
        if (t <= 0) return 0;
        _research.Advance(t);
        if (!gameOpen) return t;
        _s.OpenTimeSeconds += t;
        _s.WorldMonth += t / Math.Max(1e-6, _c.RealSecondsPerWorldMonth);
        _gates.Update();
        _expedition.Advance(t);
        _gates.Update();
        return t;
    }

    /// <summary>"Year 3, Month 7" of the mission.</summary>
    public static string FormatDate(double worldMonth)
    {
        int m = (int)Math.Floor(Math.Max(0, worldMonth));
        return $"Year {1 + m / 12}, Month {1 + m % 12}";
    }

    /// <summary>A countdown in the largest sensible unit: "12 days", "5 months", "3.5 years".</summary>
    public static string FormatCountdown(double months)
    {
        if (months <= 0) return "now";
        if (months < 1) return $"{Math.Max(1, (int)Math.Round(months * 30))} days";
        if (months < 24) return $"{(int)Math.Round(months)} months";
        return $"{months / 12:0.#} years";
    }
}

using System;

namespace Ascension.Core;

/// <summary>Saved progress of the Archive Vault: how many batches of dormant minds have been woken.</summary>
public sealed class ThinkersState
{
    public int BatchesWoken { get; set; }
}

/// <summary>
/// The Archive Vault. The minds of the Long Sleep are kept there; about two million are awake and working.
/// Each batch the player wakes costs fuel once and makes research a little faster, with diminishing returns.
/// </summary>
public sealed class ThinkerSystem
{
    private readonly GameState _s;
    private readonly GameConfig _c;
    private readonly Action<GameEvent> _emit;

    public ThinkerSystem(GameState state, GameConfig config, Action<GameEvent> emit) { _s = state; _c = config; _emit = emit; }

    public int BatchesWoken => _s.Thinkers.BatchesWoken;

    /// <summary>Minds awake right now: the starting count plus every woken batch.</summary>
    public long AwakeCount => AwakeFor(_c, BatchesWoken);

    public static long AwakeFor(GameConfig c, int batches) => c.ThinkersAwakeAtStart + (long)Math.Max(0, batches) * c.ThinkersPerBatch;

    /// <summary>The research speed bonus a given batch adds (0-based index), before the cap.</summary>
    public static double BatchBonus(GameConfig c, int index) => index < 0 ? 0 : c.ThinkerFirstBatchBonus * Math.Pow(c.ThinkerBonusDecay, index);

    /// <summary>Total research speed bonus (0.05 = 5% faster) after a number of batches, capped.</summary>
    public static double BonusFor(GameConfig c, int batches)
    {
        double total = 0;
        for (int i = 0; i < batches; i++) total += BatchBonus(c, i);
        return Math.Min(c.ThinkerBonusCap, total);
    }

    public double Bonus => BonusFor(_c, BatchesWoken);

    /// <summary>What the next batch would add, after the cap (0 once the cap is reached).</summary>
    public double NextBonus => BonusFor(_c, BatchesWoken + 1) - Bonus;

    public bool IsCapped => NextBonus <= 1e-9;

    /// <summary>Fuel cost of the next batch. Each batch costs a little more than the last.</summary>
    public double NextFuelCost => _c.ThinkerBatchFuelCost + BatchesWoken * _c.ThinkerBatchFuelCostStep;

    public bool CanWake(out string reason)
    {
        if (IsCapped) { reason = "The lab cannot use more minds than this. Research is as fast as waking can make it."; return false; }
        if (_s.Resources.Fuel < NextFuelCost) { reason = $"Needs {NextFuelCost:0} fuel to power the waking."; return false; }
        reason = "";
        return true;
    }

    /// <summary>Pays the fuel and wakes one batch. Returns false and changes nothing if not allowed.</summary>
    public bool Wake()
    {
        if (!CanWake(out _)) return false;
        double gained = NextBonus;
        _s.Resources.Fuel -= NextFuelCost;
        _s.Thinkers.BatchesWoken++;
        _emit(new ThinkersWoken(_s.Thinkers.BatchesWoken, gained, Bonus, AwakeCount));
        return true;
    }
}

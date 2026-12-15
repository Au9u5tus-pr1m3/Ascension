using System;
using System.Collections.Generic;
using System.Linq;

namespace Ascension.Core;

/// <summary>One Brain node. Nodes are built strictly in list order.</summary>
public sealed record BrainNodeDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public List<string> RequiredResearch { get; init; } = new();
    public int RequiredLifePieces { get; init; }
    public double RequiredDiplomacyKnowledge { get; init; }
    public double CostKnowledge { get; init; }
    public int CostSamples { get; init; }
    /// <summary>True for the final node: needs the open-time floor (35 hours by default).</summary>
    public bool RequiresOpenTimeFloor { get; init; }
}

public sealed class BrainState
{
    public List<string> Completed { get; set; } = new();
}

public static class BrainCatalog
{
    private static BrainNodeDef Node(string name, int pieces, double diplomacy, double knowledge, int samples, bool floor, params string[] research) => new()
    {
        Id = "brain-" + name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, RequiredLifePieces = pieces, RequiredDiplomacyKnowledge = diplomacy,
        CostKnowledge = knowledge, CostSamples = samples, RequiresOpenTimeFloor = floor,
        RequiredResearch = research.ToList(),
    };

    /// <summary>Ten placeholder nodes. Four need diplomacy-derived knowledge.</summary>
    public static List<BrainNodeDef> DefaultNodes() => new()
    {
        Node("Memory Lattice", 1, 0, 40, 1, false, "science-1"),
        Node("Pattern Sense", 2, 0, 60, 1, false, "science-2", "mind-1"),
        Node("Language Core", 3, 40, 80, 1, false, "contact-2", "mind-2"),
        Node("Attention", 4, 0, 100, 2, false, "defence-2", "propulsion-2"),
        Node("Dream Engine", 5, 0, 120, 2, false, "science-3", "mind-3"),
        Node("Empathy Loop", 6, 120, 140, 2, false, "contact-4"),
        Node("Self-Model", 7, 200, 160, 3, false, "science-4", "mind-4"),
        Node("Curiosity Drive", 8, 0, 180, 3, false, "propulsion-4", "defence-4"),
        Node("Sleep Cycle", 10, 0, 200, 3, false, "science-5", "propulsion-5", "defence-5"),
        Node("Unified Awareness", 12, 300, 300, 4, true, "mind-5", "contact-5"),
    };
}

/// <summary>The Brain: the win condition. Building is instant once every requirement is met.</summary>
public sealed class BrainSystem
{
    private readonly GameState _s;
    private readonly GameConfig _c;
    private readonly Action<GameEvent> _emit;

    public BrainSystem(GameState state, GameConfig config, Action<GameEvent> emit) { _s = state; _c = config; _emit = emit; }

    public IReadOnlyList<BrainNodeDef> Nodes => _c.BrainNodes;
    public int CompletedCount => _s.Brain.Completed.Count;
    public bool IsComplete => _c.BrainNodes.All(n => _s.Brain.Completed.Contains(n.Id));
    public BrainNodeDef? Next => _c.BrainNodes.FirstOrDefault(n => !_s.Brain.Completed.Contains(n.Id));
    public double OpenTimeFloorSeconds => _c.BrainOpenTimeFloorHours * 3600;
    /// <summary>Open-time seconds still missing before the final node may be built.</summary>
    public double OpenTimeRemainingSeconds => Math.Max(0, OpenTimeFloorSeconds - _s.OpenTimeSeconds);

    /// <summary>Every unmet requirement of the next node as display text. Empty = ready to build.</summary>
    public List<string> MissingForNext()
    {
        var missing = new List<string>();
        var n = Next;
        if (n is null) { missing.Add("The Brain is complete."); return missing; }
        var r = _s.Resources;
        foreach (var id in n.RequiredResearch.Where(id => !_s.Research.Completed.Contains(id)))
            missing.Add("Research: " + (_c.ResearchNodes.FirstOrDefault(x => x.Id == id)?.Name ?? id));
        if (r.LifePieces.Count < n.RequiredLifePieces) missing.Add($"{n.RequiredLifePieces} different life pieces (have {r.LifePieces.Count})");
        if (r.DiplomacyKnowledge < n.RequiredDiplomacyKnowledge) missing.Add($"{n.RequiredDiplomacyKnowledge:0} knowledge won through diplomacy (have {r.DiplomacyKnowledge:0})");
        if (r.Knowledge < n.CostKnowledge) missing.Add($"{n.CostKnowledge:0} knowledge");
        if (r.LifeSamples < n.CostSamples) missing.Add($"{n.CostSamples} life samples");
        if (n.RequiresOpenTimeFloor && _s.OpenTimeSeconds < OpenTimeFloorSeconds)
            missing.Add($"{_c.BrainOpenTimeFloorHours:0.#} hours with the game open ({OpenTimeRemainingSeconds / 3600:0.0} to go)");
        return missing;
    }

    public bool CanBuildNext(out string reason)
    {
        var missing = MissingForNext();
        reason = string.Join("; ", missing);
        return missing.Count == 0;
    }

    /// <summary>Builds the next node if possible. Raises BrainNodeCompleted, and GameWon after the last one.</summary>
    public bool BuildNext()
    {
        if (!CanBuildNext(out _)) return false;
        var n = Next!;
        _s.Resources.Knowledge -= n.CostKnowledge;
        _s.Resources.LifeSamples -= n.CostSamples;
        _s.Brain.Completed.Add(n.Id);
        _emit(new BrainNodeCompleted(n.Id, n.Name, _s.Brain.Completed.Count));
        if (IsComplete && !_s.Flags.GameWon)
        {
            _s.Flags.GameWon = true;
            _emit(new GameWon());
        }
        return true;
    }
}

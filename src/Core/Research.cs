using System;
using System.Collections.Generic;
using System.Linq;

namespace Ascension.Core;

public enum ResearchTrack { Science, Propulsion, Defence, Contact, Mind }

public enum ResearchEffect
{
    None,
    /// <summary>More knowledge from scouting, surveys, observation and diplomacy.</summary>
    KnowledgeYield,
    /// <summary>More sample slots per world and more samples from war.</summary>
    SampleYield,
    /// <summary>Shorter Crossing and Return phases.</summary>
    CrossingSpeed,
    /// <summary>More materials and fuel from Forges and Harvesters.</summary>
    SupplyYield,
    /// <summary>Threat rises more slowly.</summary>
    ThreatSlow,
    /// <summary>More time between Type II warnings.</summary>
    WarningTime,
    /// <summary>Talks are harder to lose.</summary>
    DiplomacyStrength,
    /// <summary>Talks finish sooner.</summary>
    DiplomacySpeed,
    /// <summary>War costs less material and fuel.</summary>
    WarEfficiency,
    /// <summary>All later research runs faster.</summary>
    ResearchSpeed,
}

/// <summary>One research node. Nodes in a track unlock in Tier order.</summary>
public sealed record ResearchNodeDef
{
    public string Id { get; init; } = "";
    public ResearchTrack Track { get; init; }
    public int Tier { get; init; }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    /// <summary>Ship upgrades are paid in materials and fuel instead of knowledge and samples.</summary>
    public bool IsShipUpgrade { get; init; }
    public double CostKnowledge { get; init; }
    public int CostSamples { get; init; }
    public double CostMaterials { get; init; }
    public double CostFuel { get; init; }
    public double DurationMinutes { get; init; }
    /// <summary>Lifetime diplomacy knowledge needed (Mind nodes).</summary>
    public double RequiredDiplomacyKnowledge { get; init; }
    /// <summary>Distinct life pieces needed (Mind nodes).</summary>
    public int RequiredLifePieces { get; init; }
    public ResearchEffect Effect { get; init; }
    public double Magnitude { get; init; }
}

public sealed class ActiveResearch
{
    public string NodeId { get; set; } = "";
    public ResearchTrack Track { get; set; }
    public double TotalSeconds { get; set; }
    public double RemainingSeconds { get; set; }
}

public sealed class ResearchState
{
    public List<string> Completed { get; set; } = new();
    /// <summary>At most one entry per track.</summary>
    public List<ActiveResearch> Active { get; set; } = new();
}

public static class ResearchCatalog
{
    private static readonly double[] TierMinutes = { 5, 15, 45, 120, 240 };
    private static readonly double[] TierKnowledge = { 30, 60, 120, 240, 400 };
    private static readonly int[] TierSamples = { 0, 1, 2, 3, 4 };
    private static readonly double[] TierSupplies = { 40, 80, 140, 220, 320 };

    private static ResearchNodeDef Node(ResearchTrack track, int tier, string name, string desc, ResearchEffect effect, double magnitude,
        bool ship = false, double diplomacy = 0, int pieces = 0)
    {
        int i = tier - 1;
        return new ResearchNodeDef
        {
            Id = $"{track.ToString().ToLowerInvariant()}-{tier}",
            Track = track, Tier = tier, Name = name, Description = desc,
            IsShipUpgrade = ship,
            CostKnowledge = ship ? 0 : TierKnowledge[i],
            CostSamples = ship ? 0 : TierSamples[i],
            CostMaterials = ship ? TierSupplies[i] : 0,
            CostFuel = ship ? TierSupplies[i] : 0,
            DurationMinutes = TierMinutes[i],
            RequiredDiplomacyKnowledge = diplomacy,
            RequiredLifePieces = pieces,
            Effect = effect, Magnitude = magnitude,
        };
    }

    public static List<ResearchNodeDef> DefaultNodes()
    {
        const ResearchTrack S = ResearchTrack.Science, P = ResearchTrack.Propulsion, D = ResearchTrack.Defence, C = ResearchTrack.Contact, M = ResearchTrack.Mind;
        return new List<ResearchNodeDef>
        {
            Node(S, 1, "Sharper Telescopes", "Lanterns resolve far worlds sooner. +15% knowledge.", ResearchEffect.KnowledgeYield, 0.15),
            Node(S, 2, "Polarisation Scanners", "Spot the twist that living chemistry leaves in light. +15% knowledge.", ResearchEffect.KnowledgeYield, 0.15),
            Node(S, 3, "Cradle Capacity", "Cradles study more samples at once. +35% samples.", ResearchEffect.SampleYield, 0.35),
            Node(S, 4, "Sample Preservation", "Fewer samples lost on the way home. +35% samples.", ResearchEffect.SampleYield, 0.35),
            Node(S, 5, "Descender Bays", "More landers per carrier. +25% knowledge.", ResearchEffect.KnowledgeYield, 0.25, ship: true),

            Node(P, 1, "Cleaner Fusion Exhaust", "Less fuel wasted per burn. Crossing and return 10% shorter.", ResearchEffect.CrossingSpeed, 0.10),
            Node(P, 2, "Higher Acceleration", "Reach cruise speed sooner. Crossing and return 10% shorter.", ResearchEffect.CrossingSpeed, 0.10, ship: true),
            Node(P, 3, "Forge and Harvester Yield", "Self-sufficient sooner on the far side. +50% materials and fuel.", ResearchEffect.SupplyYield, 0.50, ship: true),
            Node(P, 4, "Gate Traffic Control", "The fleet threads the gate in tighter order. Crossing and return 15% shorter.", ResearchEffect.CrossingSpeed, 0.15),
            Node(P, 5, "Cruise Tier 0.05c", "Antimatter-assisted fusion. Crossing and return 15% shorter.", ResearchEffect.CrossingSpeed, 0.15, ship: true),

            Node(D, 1, "Dust Shields", "Armour against the dark between stars. Threat rises 10% slower.", ResearchEffect.ThreatSlow, 0.10, ship: true),
            Node(D, 2, "Point-Defence Lasers", "Wardens burn away what the shields miss. Threat rises 10% slower.", ResearchEffect.ThreatSlow, 0.10, ship: true),
            Node(D, 3, "Stealth Signature", "Lower heat and radio noise. Threat rises 15% slower.", ResearchEffect.ThreatSlow, 0.15),
            Node(D, 4, "Memory Capture Rate", "Minds are saved closer to the last moment. +25% time between Type II warnings.", ResearchEffect.WarningTime, 0.25),
            Node(D, 5, "Faster Emergency Ship", "The evacuation ship leaves later and still gets home. +25% time between Type II warnings.", ResearchEffect.WarningTime, 0.25, ship: true),

            Node(C, 1, "Envoy Design", "A body and voice a stranger can trust. Talks 15% harder to lose.", ResearchEffect.DiplomacyStrength, 0.15),
            Node(C, 2, "Language Decoding", "Understand them sooner. Talks 25% faster.", ResearchEffect.DiplomacySpeed, 0.25),
            Node(C, 3, "Troop Descenders", "Landers built for occupation. War costs 30% less.", ResearchEffect.WarEfficiency, 0.30, ship: true),
            Node(C, 4, "Trust Building", "Patience, gifts and listening. Talks 20% harder to lose.", ResearchEffect.DiplomacyStrength, 0.20),
            Node(C, 5, "Cultural Exchange", "Trade stories, not only facts. Talks 20% harder to lose.", ResearchEffect.DiplomacyStrength, 0.20),

            Node(M, 1, "Neuron Maps", "How a living cell carries a thought. Research 5% faster.", ResearchEffect.ResearchSpeed, 0.05, pieces: 1),
            Node(M, 2, "Behaviour Models", "From reflex to habit to choice. Research 5% faster.", ResearchEffect.ResearchSpeed, 0.05, pieces: 3),
            Node(M, 3, "Shared Language", "What minds do when they meet. Research 5% faster.", ResearchEffect.ResearchSpeed, 0.05, diplomacy: 40),
            Node(M, 4, "Culture Theory", "How a people remembers. Research 5% faster.", ResearchEffect.ResearchSpeed, 0.05, diplomacy: 120),
            Node(M, 5, "Theory of Mind", "Knowing that another knows. Research 10% faster.", ResearchEffect.ResearchSpeed, 0.10, diplomacy: 200, pieces: 8),
        };
    }
}

/// <summary>Totals of every finished research effect, as ready-to-use multipliers.</summary>
public sealed class Modifiers
{
    private readonly Dictionary<ResearchEffect, double> _sum = new();

    public static Modifiers From(GameState state, GameConfig config)
    {
        var m = new Modifiers();
        foreach (var def in config.ResearchNodes)
            if (def.Effect != ResearchEffect.None && state.Research.Completed.Contains(def.Id))
                m._sum[def.Effect] = m.Total(def.Effect) + def.Magnitude;
        m.ThinkerBonus = ThinkerSystem.BonusFor(config, state.Thinkers?.BatchesWoken ?? 0);
        return m;
    }

    public double Total(ResearchEffect e) => _sum.TryGetValue(e, out var v) ? v : 0;
    private double Shrink(ResearchEffect e, double floor) => Math.Max(floor, 1 - Total(e));

    public double KnowledgeMultiplier => 1 + Total(ResearchEffect.KnowledgeYield);
    public double SampleMultiplier => 1 + Total(ResearchEffect.SampleYield);
    public double SupplyMultiplier => 1 + Total(ResearchEffect.SupplyYield);
    public double WarningTimeMultiplier => 1 + Total(ResearchEffect.WarningTime);
    public double CrossingTimeMultiplier => Shrink(ResearchEffect.CrossingSpeed, 0.25);
    public double ThreatRateMultiplier => Shrink(ResearchEffect.ThreatSlow, 0.25);
    public double TalksLossMultiplier => Shrink(ResearchEffect.DiplomacyStrength, 0.2);
    public double DiplomacyTimeMultiplier => Shrink(ResearchEffect.DiplomacySpeed, 0.25);
    public double WarCostMultiplier => Shrink(ResearchEffect.WarEfficiency, 0.25);
    /// <summary>Research speed bonus from minds woken in the Archive Vault (0.05 = 5% faster).</summary>
    public double ThinkerBonus { get; private set; }
    /// <summary>Mind research shortens durations directly; woken minds divide what is left by (1 + bonus).</summary>
    public double ResearchTimeMultiplier => Shrink(ResearchEffect.ResearchSpeed, 0.5) / (1 + ThinkerBonus);
}

/// <summary>Five tracks, one running node per track, real-time clocks that also run while the game is closed.</summary>
public sealed class ResearchSystem
{
    private readonly GameState _s;
    private readonly GameConfig _c;
    private readonly Action<GameEvent> _emit;

    public ResearchSystem(GameState state, GameConfig config, Action<GameEvent> emit) { _s = state; _c = config; _emit = emit; }

    public IReadOnlyList<ResearchNodeDef> Nodes => _c.ResearchNodes;
    public ResearchNodeDef? Find(string nodeId) => _c.ResearchNodes.FirstOrDefault(n => n.Id == nodeId);
    public IEnumerable<ResearchNodeDef> Track(ResearchTrack track) => _c.ResearchNodes.Where(n => n.Track == track).OrderBy(n => n.Tier);
    public bool IsCompleted(string nodeId) => _s.Research.Completed.Contains(nodeId);
    public ActiveResearch? ActiveOn(ResearchTrack track) => _s.Research.Active.FirstOrDefault(a => a.Track == track);
    /// <summary>The next unfinished node of a track, or null when the track is done.</summary>
    public ResearchNodeDef? NextOn(ResearchTrack track) => Track(track).FirstOrDefault(n => !IsCompleted(n.Id));

    /// <summary>Checks order, track availability, Mind requirements and costs. <paramref name="reason"/> is display text when false.</summary>
    public bool CanStart(string nodeId, out string reason)
    {
        var def = Find(nodeId);
        if (def is null) { reason = "Unknown research."; return false; }
        if (IsCompleted(nodeId)) { reason = "Already researched."; return false; }
        if (ActiveOn(def.Track) is not null) { reason = "This track is busy."; return false; }
        if (Track(def.Track).Any(n => n.Tier < def.Tier && !IsCompleted(n.Id))) { reason = "Earlier research in this track comes first."; return false; }
        var r = _s.Resources;
        if (r.DiplomacyKnowledge < def.RequiredDiplomacyKnowledge) { reason = $"Needs {def.RequiredDiplomacyKnowledge:0} knowledge won through diplomacy."; return false; }
        if (r.LifePieces.Count < def.RequiredLifePieces) { reason = $"Needs {def.RequiredLifePieces} different life pieces."; return false; }
        if (r.Knowledge < def.CostKnowledge) { reason = "Not enough knowledge."; return false; }
        if (r.LifeSamples < def.CostSamples) { reason = "Not enough life samples."; return false; }
        if (r.Materials < def.CostMaterials) { reason = "Not enough materials."; return false; }
        if (r.Fuel < def.CostFuel) { reason = "Not enough fuel."; return false; }
        reason = "";
        return true;
    }

    /// <summary>Pays the cost and starts the clock. Returns false (and changes nothing) if CanStart fails.</summary>
    public bool Start(string nodeId)
    {
        if (!CanStart(nodeId, out _)) return false;
        var def = Find(nodeId)!;
        var r = _s.Resources;
        r.Knowledge -= def.CostKnowledge;
        r.LifeSamples -= def.CostSamples;
        r.Materials -= def.CostMaterials;
        r.Fuel -= def.CostFuel;
        double seconds = def.DurationMinutes * 60 * Modifiers.From(_s, _c).ResearchTimeMultiplier;
        _s.Research.Active.Add(new ActiveResearch { NodeId = def.Id, Track = def.Track, TotalSeconds = seconds, RemainingSeconds = seconds });
        _emit(new ResearchStarted(def.Id, def.Name, seconds));
        return true;
    }

    /// <summary>Moves every running clock forward. Used by Tick (open or closed) and by offline catch-up.</summary>
    public void Advance(double seconds)
    {
        if (seconds <= 0) return;
        foreach (var a in _s.Research.Active.ToList())
        {
            a.RemainingSeconds -= seconds;
            if (a.RemainingSeconds > 1e-9) continue;
            _s.Research.Active.Remove(a);
            if (!_s.Research.Completed.Contains(a.NodeId)) _s.Research.Completed.Add(a.NodeId);
            _emit(new ResearchCompleted(a.NodeId, Find(a.NodeId)?.Name ?? a.NodeId));
        }
    }
}

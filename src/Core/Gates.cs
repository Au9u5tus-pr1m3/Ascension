using System;
using System.Collections.Generic;
using System.Linq;

namespace Ascension.Core;

public enum GateState { Ahead, Open, Closed }
public enum GateWarningLevel { None, Early, Urgent }
public enum GateCloseReason { WindowEnded, EmergencyProtocol, SealedAfterFleetLoss }

/// <summary>An Entropy Gate on the Sun's path. Crossable from discovery until it closes.</summary>
public sealed class Gate
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string DestinationId { get; set; } = "";
    public string DestinationName { get; set; } = "";
    public bool IsTutorialGate { get; set; }
    public double DiscoveredAtMonth { get; set; }
    /// <summary>In-world month when the Solar System arrives at the gate (the countdown shown to the player).</summary>
    public double ReachedAtMonth { get; set; }
    /// <summary>In-world month when the crossing window ends.</summary>
    public double ClosesAtMonth { get; set; }
    /// <summary>Years of time offset between the two sides, for the gate card.</summary>
    public double TimeOffsetYears { get; set; }
    public bool Closed { get; set; }
    public double? ClosedAtMonth { get; set; }
    public GateCloseReason? CloseReason { get; set; }
    public GateWarningLevel WarningLevel { get; set; }
    public bool ReachedAnnounced { get; set; }

    public GateState StateAt(double month) => Closed ? GateState.Closed : month >= ReachedAtMonth ? GateState.Open : GateState.Ahead;
    /// <summary>Months until the Solar System reaches the gate; 0 once reached.</summary>
    public double MonthsUntilReached(double month) => Math.Max(0, ReachedAtMonth - month);
    /// <summary>Share of the whole window (discovery to closing) still left, 0-1.</summary>
    public double WindowFractionLeft(double month)
    {
        if (Closed) return 0;
        double total = ClosesAtMonth - DiscoveredAtMonth;
        return total <= 0 ? 0 : Math.Clamp((ClosesAtMonth - month) / total, 0, 1);
    }
}

/// <summary>Keeps the gate list honest: warnings, closure, discovery, always-one-ahead and forced recall.</summary>
public sealed class GateSchedule
{
    private static readonly string[] Names =
    {
        "Aurelia", "Borealis", "Cassia", "Delphi", "Eos", "Fathom", "Halcyon", "Ione", "Juno", "Kestrel", "Lyra", "Meridian",
        "Nadir", "Orison", "Peregrine", "Quill", "Rhea", "Solace", "Tessera", "Umbra", "Vesper", "Wren", "Xanthe", "Yarrow", "Zenith"
    };

    private readonly GameState _s;
    private readonly GameConfig _c;
    private readonly Random _rng;
    private readonly DestinationCatalog _catalog;
    private readonly Action<GameEvent> _emit;

    public GateSchedule(GameState state, GameConfig config, Random rng, DestinationCatalog catalog, Action<GameEvent> emit)
    {
        _s = state; _c = config; _rng = rng; _catalog = catalog; _emit = emit;
    }

    public IEnumerable<Gate> ActiveGates => _s.Gates.Where(g => !g.Closed);
    public IEnumerable<Gate> ClosedGates => _s.Gates.Where(g => g.Closed);
    public Gate? Find(string gateId) => _s.Gates.FirstOrDefault(g => g.Id == gateId);
    public GateState StateOf(Gate gate) => gate.StateAt(_s.WorldMonth);
    public bool IsCrossable(Gate gate) => !gate.Closed;

    /// <summary>Creates the starting gates. The first is the tutorial gate, close ahead.</summary>
    public void Initialise()
    {
        if (_s.Gates.Count > 0) return;
        EnsureGates(silent: true);
    }

    /// <summary>Call after the in-world clock moves. Raises GateReached, GateWarning, ForcedRecall, GateClosed and GateDiscovered.</summary>
    public void Update()
    {
        double now = _s.WorldMonth;
        var exp = _s.Expedition;
        foreach (var gate in _s.Gates.Where(g => !g.Closed).ToList())
        {
            if (!gate.ReachedAnnounced && now >= gate.ReachedAtMonth)
            {
                gate.ReachedAnnounced = true;
                _emit(new GateReached(gate.Id));
            }

            double left = gate.WindowFractionLeft(now);
            var level = left <= _c.GateUrgentWarningFraction ? GateWarningLevel.Urgent
                      : left <= _c.GateEarlyWarningFraction ? GateWarningLevel.Early : GateWarningLevel.None;
            if (level > gate.WarningLevel)
            {
                gate.WarningLevel = level;
                _emit(new GateWarning(gate.Id, level));
            }

            if (now < gate.ClosesAtMonth) continue;

            if (exp is not null && exp.GateId == gate.Id)
            {
                // The tutorial gate never closes during the tutorial run; a fleet already heading home or
                // facing a Type II is left to finish; otherwise the window has ended and the fleet is recalled.
                if (exp.IsTutorial || exp.Phase == ExpeditionPhase.Return || exp.Stage == EncounterStage.TypeIIWarnings) continue;
                if (!exp.ForcedRecallPending)
                {
                    exp.ForcedRecallPending = true;
                    _emit(new ForcedRecall(gate.Id));
                    _emit(new ChoiceRequired(ChoiceKind.ForcedRecall, new[] { PlayerOption.AcceptRecall, PlayerOption.RefuseRecall }));
                }
                continue;
            }
            Close(gate, GateCloseReason.WindowEnded);
        }
        EnsureGates(silent: false);
    }

    /// <summary>Closes a gate for good, records it on the map and discovers a replacement.</summary>
    public void Close(Gate gate, GateCloseReason reason)
    {
        if (gate.Closed) return;
        gate.Closed = true;
        gate.ClosedAtMonth = _s.WorldMonth;
        gate.CloseReason = reason;
        gate.WarningLevel = GateWarningLevel.Urgent;
        foreach (var r in _s.MapRecords.Where(r => r.GateId == gate.Id)) r.GateClosed = true;
        var record = new MapRecord
        {
            Id = _s.MapRecords.Count + 1,
            Kind = MapRecordKind.GateClosed,
            GateId = gate.Id,
            GateName = gate.Name,
            DestinationId = gate.DestinationId,
            Month = _s.WorldMonth,
            GateClosed = true,
            Note = reason switch
            {
                GateCloseReason.EmergencyProtocol => "Closed by the emergency protocol.",
                GateCloseReason.SealedAfterFleetLoss => "Sealed from the home side after the fleet was lost.",
                _ => "The Solar System has passed this gate. Closed."
            }
        };
        _s.MapRecords.Add(record);
        _emit(new GateClosed(gate.Id, reason));
        _emit(new MapRecordAdded(record));
        EnsureGates(silent: false);
    }

    /// <summary>Tops the list up to ActiveGateCount open gates and guarantees at least one is still ahead.</summary>
    private void EnsureGates(bool silent)
    {
        int guard = 0;
        while (guard++ < 16)
        {
            var active = _s.Gates.Where(g => !g.Closed).ToList();
            bool needMore = active.Count < _c.ActiveGateCount;
            // Safety net: normally spacing guarantees this, but a long tutorial stall could otherwise break it.
            bool noneAhead = active.Count > 0 && !active.Any(g => g.StateAt(_s.WorldMonth) == GateState.Ahead);
            if (!needMore && !noneAhead) break;
            var gate = Discover();
            if (!silent) _emit(new GateDiscovered(gate.Id));
        }
    }

    private Gate Discover()
    {
        double now = _s.WorldMonth;
        bool first = _s.Gates.Count == 0;
        double reached;
        if (first)
        {
            reached = now + Math.Max(0.1, _c.TutorialGateReachedInMonths);
        }
        else
        {
            // Gates lie one after another along the Sun's path. Spacing is never shorter than the open
            // time after arrival, so the gate behind has always closed before the next one is reached.
            double lo = Math.Max(_c.GateSpacingMinMonths, _c.GateOpenMonthsAfterReached + 1);
            double hi = Math.Max(lo, _c.GateSpacingMaxMonths);
            double furthest = Math.Max(now, _s.Gates.Max(g => g.ReachedAtMonth));
            reached = furthest + lo + _rng.NextDouble() * (hi - lo);
        }

        int n = _s.NextGateNumber++;
        string name = Names[(n - 1) % Names.Length] + (n > Names.Length ? $" {1 + (n - 1) / Names.Length}" : "");
        var used = _s.Gates.Select(g => g.DestinationId).ToList();
        // The first gate leads to a real Milky Way planet that looks habitable, which suits the guided first run.
        var dest = first
            ? _catalog.PickHabitable(_rng, used, _c.TutorialMinTempK, _c.TutorialMaxTempK, _c.TutorialMinRadiusEarth, _c.TutorialMaxRadiusEarth)
            : _catalog.Pick(_rng, used);
        var gate = new Gate
        {
            Id = $"gate-{n}",
            Name = $"{name} Gate",
            DestinationId = dest.Id,
            DestinationName = dest.Name,
            IsTutorialGate = first,
            DiscoveredAtMonth = now,
            ReachedAtMonth = reached,
            ClosesAtMonth = reached + Math.Max(1, _c.GateOpenMonthsAfterReached),
            TimeOffsetYears = Math.Round(10 + _rng.NextDouble() * 990, 0),
        };
        _s.Gates.Add(gate);
        return gate;
    }
}

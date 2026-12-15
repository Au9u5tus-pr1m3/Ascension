using System;
using System.Collections.Generic;
using System.Linq;

namespace Ascension.Core;

/// <summary>The one object the UI talks to. Owns the state, the systems and the event queue.</summary>
public sealed class GameSession
{
    private readonly List<GameEvent> _queue = new();
    private readonly Random _rng;
    private readonly AtlasVoice _atlas;

    public GameConfig Config { get; }
    public GameState State { get; }
    public DestinationCatalog Catalog { get; }
    public GateSchedule GateSchedule { get; }
    public ExpeditionEngine Expeditions { get; }
    public ResearchSystem Research { get; }
    public BrainSystem Brain { get; }
    public ThinkerSystem Thinkers { get; }
    public Clock Clock { get; }

    /// <summary>Raised for every event as it happens. The same events are also queued for DrainEvents().</summary>
    public event Action<GameEvent>? EventRaised;

    /// <summary>Wraps an existing state. Most callers want NewGame or Load instead.</summary>
    public GameSession(GameState state, GameConfig? config = null, DestinationCatalog? catalog = null, Random? rng = null)
    {
        State = state;
        Config = config ?? new GameConfig();
        Catalog = catalog ?? DestinationCatalog.BuiltIn();
        _rng = rng ?? new Random(unchecked(state.Seed * 397 ^ state.RngEpoch * 7919));
        // Narration has its own stream so that Atlas speaking never changes what happens in the game.
        _atlas = new AtlasVoice(state.Atlas, new Random(unchecked(state.Seed + 104729 + state.RngEpoch)));
        GateSchedule = new GateSchedule(State, Config, _rng, Catalog, Emit);
        Expeditions = new ExpeditionEngine(State, Config, _rng, Catalog, GateSchedule, Emit);
        Research = new ResearchSystem(State, Config, Emit);
        Brain = new BrainSystem(State, Config, Emit);
        State.Thinkers ??= new ThinkersState();
        Thinkers = new ThinkerSystem(State, Config, Emit);
        Clock = new Clock(State, Config, Research, Expeditions, GateSchedule);
    }

    // ------------------------------------------------------------------ lifecycle

    /// <summary>Starts a fresh game: named fleet, starting supplies and the first three gates.</summary>
    public static GameSession NewGame(string fleetName, int seed, GameConfig? config = null, DestinationCatalog? catalog = null)
    {
        config ??= new GameConfig();
        var state = new GameState { Seed = seed };
        state.Fleet = FleetCatalog.Create(fleetName, config);
        state.Resources.Materials = config.StartingMaterials;
        state.Resources.Fuel = config.StartingFuel;
        var session = new GameSession(state, config, catalog);
        session.GateSchedule.Initialise();
        return session;
    }

    /// <summary>Loads a save and applies offline catch-up: research advances by the real time since the save (zero if the clock went backwards).</summary>
    public static GameSession Load(string json, DateTime nowUtc, GameConfig? config = null, DestinationCatalog? catalog = null)
    {
        var state = SaveSystem.Load(json);
        state.RngEpoch++;
        var session = new GameSession(state, config, catalog);
        session.GateSchedule.Initialise();
        session.OfflineSecondsApplied = SaveSystem.ApplyOfflineCatchUp(state, session.Config, session.Research, nowUtc);
        return session;
    }

    public static GameSession LoadFile(string path, DateTime nowUtc, GameConfig? config = null, DestinationCatalog? catalog = null) =>
        Load(System.IO.File.ReadAllText(path), nowUtc, config, catalog);

    /// <summary>Scaled seconds of research applied by the last Load.</summary>
    public double OfflineSecondsApplied { get; private set; }

    public string Save(DateTime nowUtc) => SaveSystem.Save(State, nowUtc);
    public void SaveToFile(string path, DateTime nowUtc) => SaveSystem.SaveToFile(State, path, nowUtc);

    /// <summary>
    /// Call every frame (gameOpen: true) with the real seconds since the last call. Call with gameOpen: false
    /// to advance research only. Returns the scaled seconds applied.
    /// </summary>
    public double Tick(double realSeconds, bool gameOpen = true)
    {
        double t = Clock.Tick(realSeconds, gameOpen);
        if (gameOpen && t > 0) AmbientAtlas(t);
        return t;
    }

    // ------------------------------------------------------------------ events

    /// <summary>Returns and clears every event raised since the last drain, in order.</summary>
    public IReadOnlyList<GameEvent> DrainEvents()
    {
        var copy = _queue.ToList();
        _queue.Clear();
        return copy;
    }

    private void Emit(GameEvent e)
    {
        _queue.Add(e);
        EventRaised?.Invoke(e);
        Narrate(e);
    }

    private void Say(AtlasEvent evt, string? text)
    {
        if (text is not null) Emit(new AtlasLine(evt, text));
    }

    /// <summary>Story beats always get a line; routine events only sometimes.</summary>
    private void Narrate(GameEvent e)
    {
        double rare = Config.AtlasLineChance;
        switch (e)
        {
            case PhaseChanged { Phase: ExpeditionPhase.Survey } when !State.Flags.FirstLandingDone:
                State.Flags.FirstLandingDone = true;
                Say(AtlasEvent.FirstLanding, _atlas.Next(AtlasEvent.FirstLanding));
                break;
            case EncounterStarted { Type: EncounterType.NoLife }:
                Say(AtlasEvent.NoLifeFound, _atlas.Maybe(AtlasEvent.NoLifeFound, rare));
                break;
            case EncounterStarted { Type: EncounterType.NonIntelligentLife }:
                Say(AtlasEvent.LifeFound, _atlas.Maybe(AtlasEvent.LifeFound, rare));
                break;
            case EncounterStarted { Type: EncounterType.TypeI }:
                State.Flags.FirstTypeIMet = true;
                Say(AtlasEvent.TypeIMet, _atlas.Next(AtlasEvent.TypeIMet));
                break;
            case TypeIIWarning w:
                Say(AtlasEvent.TypeIIWarning, _atlas.Ordered(AtlasEvent.TypeIIWarning, w.Level - 1));
                break;
            case TalksLost:
                Say(AtlasEvent.TalksLost, _atlas.Next(AtlasEvent.TalksLost));
                break;
            case DiplomacyWon:
                Say(AtlasEvent.DiplomacyWon, _atlas.Next(AtlasEvent.DiplomacyWon));
                break;
            case ExpeditionReturned r when r.Run.SamplesBanked > 0 && !State.Flags.FirstLifeHome:
                State.Flags.FirstLifeHome = true;
                Say(AtlasEvent.FirstLife, _atlas.Next(AtlasEvent.FirstLife));
                break;
            case GateWarning { Level: GateWarningLevel.Urgent }:
                Say(AtlasEvent.GateClosing, _atlas.Maybe(AtlasEvent.GateClosing, rare));
                break;
            case GateClosed:
                Say(AtlasEvent.GateClosed, _atlas.Maybe(AtlasEvent.GateClosed, rare));
                break;
            case GateDiscovered:
                Say(AtlasEvent.GateDiscovered, _atlas.Maybe(AtlasEvent.GateDiscovered, rare));
                break;
            case ForcedRecall:
                Say(AtlasEvent.ForcedRecall, _atlas.Next(AtlasEvent.ForcedRecall));
                break;
            case ResearchCompleted:
                Say(AtlasEvent.ResearchDone, _atlas.Maybe(AtlasEvent.ResearchDone, rare));
                break;
            case BrainNodeCompleted when !Brain.IsComplete:
                Say(AtlasEvent.BrainMilestone, _atlas.Next(AtlasEvent.BrainMilestone));
                break;
            case GameWon:
                Say(AtlasEvent.GameWon, _atlas.Next(AtlasEvent.GameWon));
                break;
        }
    }

    private void AmbientAtlas(double scaledSeconds)
    {
        double interval = Config.AtlasAmbientIntervalMinutes * 60;
        if (interval <= 0) return;
        State.AmbientTimerSeconds += scaledSeconds;
        if (State.AmbientTimerSeconds < interval) return;
        // One chance per tick, however long the tick was.
        State.AmbientTimerSeconds %= interval;
        Say(AtlasEvent.RandomHistory, _atlas.Maybe(AtlasEvent.RandomHistory, Config.AtlasAmbientChance));
    }

    /// <summary>
    /// Asks Atlas for a line (room intros, the wake-up scene...). With force: true a line always comes back;
    /// otherwise only sometimes. The line is also raised as an AtlasLine event.
    /// </summary>
    public string? RequestAtlasLine(AtlasEvent evt, bool force = true)
    {
        string? text = force ? _atlas.Next(evt) : _atlas.Maybe(evt, Config.AtlasLineChance);
        Say(evt, text);
        return text;
    }

    // ------------------------------------------------------------------ views

    public FleetState Fleet => State.Fleet;
    public Resources Resources => State.Resources;
    public ExpeditionState? Expedition => State.Expedition;
    /// <summary>The gates that are not closed (normally three), nearest first.</summary>
    public IReadOnlyList<Gate> Gates => State.Gates.Where(g => !g.Closed).OrderBy(g => g.ReachedAtMonth).ToList();
    public IReadOnlyList<Gate> ClosedGates => State.Gates.Where(g => g.Closed).ToList();
    public IReadOnlyList<MapRecord> MapRecords => State.MapRecords;
    public IReadOnlyList<RunRecord> RunHistory => State.RunHistory;
    public Modifiers Modifiers => Modifiers.From(State, Config);
    public double WorldMonth => State.WorldMonth;
    public string WorldDateText => Clock.FormatDate(State.WorldMonth);
    public double OpenTimeHours => State.OpenTimeSeconds / 3600;
    public bool IsGameWon => State.Flags.GameWon;
    public bool IsTutorialDone => State.Flags.TutorialDone;
    public GateState GateStateOf(Gate gate) => gate.StateAt(State.WorldMonth);

    // ------------------------------------------------------------------ fleet

    /// <summary>Renames the fleet. The Ark keeps its own name: Atlas.</summary>
    public void RenameFleet(string name)
    {
        if (!string.IsNullOrWhiteSpace(name)) State.Fleet.Name = name.Trim();
    }

    /// <summary>
    /// After a FleetLost event: Lumen commissions a new fleet and restores Atlas. Knowledge, samples, life pieces,
    /// research and the Brain are untouched. Returns false if the fleet is not lost.
    /// </summary>
    public bool RestoreFleet()
    {
        if (!State.Fleet.IsLost) return false;
        State.Fleet.SetStatus(ShipStatus.Ready);
        State.Atlas.RestoredCount++;
        State.Atlas.AwaitingRestoreAcknowledgement = false;
        Emit(new FleetRestored(State.LostFleetCount));
        var evt = State.Atlas.LastLossEvacuated ? AtlasEvent.FleetLostRestored : AtlasEvent.FleetLostNoMemory;
        Say(evt, _atlas.Next(evt));
        return true;
    }

    // ------------------------------------------------------------------ expedition

    public bool CanStartExpedition(string gateId, out string reason) => Expeditions.CanStart(gateId, out reason);
    public bool StartExpedition(string gateId) => Expeditions.Start(gateId);
    /// <summary>Everything the player may do in the expedition right now.</summary>
    public IReadOnlyList<PlayerOption> AvailableOptions => Expeditions.AvailableOptions();
    public bool IsWaitingForChoice => Expeditions.IsWaitingForChoice;
    public bool Choose(PlayerOption option) => option == PlayerOption.War ? ChooseWar() : option == PlayerOption.GoToWar ? GoToWar() : Expeditions.Choose(option);
    public bool PushDeeper() => Expeditions.PushDeeper();
    public bool ExtendSurvey() => Expeditions.ExtendSurvey();
    public bool Observe() => Expeditions.Observe();
    public bool TakeSample() => Expeditions.TakeSample();
    public bool ReturnHome() => Expeditions.ReturnHome();
    public bool ChooseDiplomacy() => Expeditions.ChooseDiplomacy();
    public bool ChooseWar() => WithWarLine(Expeditions.ChooseWar());
    public bool GoHomeWithWhatWeHave() => Expeditions.GoHomeWithWhatWeHave();
    public bool GoToWar() => WithWarLine(Expeditions.GoToWar());
    public bool TriggerEmergencyProtocol() => Expeditions.TriggerEmergencyProtocol();
    public bool AcceptRecall() => Expeditions.AcceptRecall();
    public bool RefuseRecall() => Expeditions.RefuseRecall();

    private bool WithWarLine(bool started)
    {
        if (started) Say(AtlasEvent.WarChosen, _atlas.Next(AtlasEvent.WarChosen));
        return started;
    }

    // ------------------------------------------------------------------ research and Brain

    public bool CanStartResearch(string nodeId, out string reason) => Research.CanStart(nodeId, out reason);
    public bool StartResearch(string nodeId) => Research.Start(nodeId);
    public bool CanBuildNextBrainNode(out string reason) => Brain.CanBuildNext(out reason);
    public bool BuildNextBrainNode() => Brain.BuildNext();

    // ------------------------------------------------------------------ Archive Vault

    /// <summary>Can another batch of dormant minds be woken? <paramref name="reason"/> is display text when false.</summary>
    public bool CanWakeThinkers(out string reason) => Thinkers.CanWake(out reason);
    /// <summary>Pays fuel once and wakes a batch: research gets a little faster (diminishing, capped).</summary>
    public bool WakeThinkers() => Thinkers.Wake();

    // ------------------------------------------------------------------ flags

    public bool HasFlag(string flag) => State.Flags.Custom.Contains(flag);
    public void SetFlag(string flag, bool on = true)
    {
        if (on) State.Flags.Custom.Add(flag); else State.Flags.Custom.Remove(flag);
    }
}

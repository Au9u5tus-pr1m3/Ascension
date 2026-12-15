# Ascension.Core API

Pure C# game logic (namespace `Ascension.Core`, no Godot types). The UI talks to one object, `GameSession`, and reacts to `GameEvent` records.

Tests: `dotnet test tests/Ascension.Core.Tests` (68 tests, including a headless playthrough to `GameWon`).

## Rules of thumb for UI code

- Call `session.Tick(delta)` every frame. That is the only thing that moves time.
- Read state from `session.State` (or the shortcut properties). Never write to it, except through session methods.
- React to events either by subscribing to `session.EventRaised` or by calling `session.DrainEvents()` once per frame. Both carry the same events; pick one.
- During an expedition, `session.AvailableOptions` is the full list of buttons to show right now.
- Every action method returns `bool`: `false` means "not allowed right now" and nothing changed.
- All times in state are seconds; in-world time is months (`1 real minute open = 1 month`).

## A full loop

```csharp
using Ascension.Core;

// Data is optional: pass the text of data/exoplanets.json and data/galaxies.json, or nulls for the built-in list.
var catalog = DestinationCatalog.FromJson(exoplanetsJsonText, galaxiesJsonText);
var session = File.Exists(path)
    ? GameSession.LoadFile(path, DateTime.UtcNow, catalog: catalog)   // offline research catch-up happens here
    : GameSession.NewGame("Dawn Chorus", seed: 12345, catalog: catalog);

session.EventRaised += e =>
{
    switch (e)
    {
        case AtlasLine line:        ShowSubtitle(line.Text); break;
        case PhaseChanged p:        ShowPhase(p.Phase, p.DurationSeconds); break;
        case EncounterStarted enc:  ShowEncounter(enc.Type, enc.World); break;
        case ChoiceRequired c:      ShowChoice(c.Kind, c.Options); break;   // the run waits for the player
        case TypeIIWarning w:       ShowWarning(w.Level, w.Of); break;
        case ForcedRecall:          ShowRecallDialog(); break;
        case FleetLost lost:        PlayFleetLostScene(lost.Evacuated); break; // then call session.RestoreFleet()
        case GateWarning gw:        FlashGate(gw.GateId, gw.Level); break;
        case GameWon:               PlayEnding(); break;
    }
};

session.RequestAtlasLine(AtlasEvent.Wake);            // opening scene
session.StartExpedition(session.Gates[0].Id);         // first run = tutorial run

// every frame:
session.Tick(delta);                                  // gameOpen defaults to true
var exp = session.Expedition;                         // null when the fleet is home
if (exp != null) DrawBridge(exp.Phase, exp.PhaseProgress, exp.Threat, session.AvailableOptions);

// button handlers:
session.Choose(PlayerOption.TakeSample);              // or session.TakeSample()
session.StartResearch("science-1");
session.BuildNextBrainNode();

// on quit / every minute:
session.SaveToFile(path, DateTime.UtcNow);
```

## GameSession

| Member | What it does |
|---|---|
| `static GameSession NewGame(string fleetName, int seed, GameConfig? config = null, DestinationCatalog? catalog = null)` | Fresh game: named fleet, starting supplies, three gates (first is the tutorial gate). |
| `static GameSession Load(string json, DateTime nowUtc, GameConfig? config = null, DestinationCatalog? catalog = null)` | Loads a save and applies offline catch-up (research only; zero if the clock went backwards). Events from catch-up wait in `DrainEvents()`. |
| `static GameSession LoadFile(string path, DateTime nowUtc, ...)` | Same, from a file. |
| `string Save(DateTime nowUtc)` / `void SaveToFile(string path, DateTime nowUtc)` | Serialises the state (stamps time and version). File writes go through a temp file. |
| `double Tick(double realSeconds, bool gameOpen = true)` | Advances everything. `gameOpen: false` advances research only. Returns scaled seconds applied. |
| `event Action<GameEvent>? EventRaised` | Fires for each event as it happens. |
| `IReadOnlyList<GameEvent> DrainEvents()` | Returns and clears the queued events. |
| `double OfflineSecondsApplied` | Research seconds added by the last `Load`. |
| **Views** | |
| `GameState State`, `GameConfig Config`, `DestinationCatalog Catalog` | The raw objects. |
| `FleetState Fleet`, `Resources Resources`, `ExpeditionState? Expedition` | Shortcuts into `State`. |
| `IReadOnlyList<Gate> Gates` | The gates that are not closed (normally 3), nearest first. |
| `IReadOnlyList<Gate> ClosedGates`, `IReadOnlyList<MapRecord> MapRecords`, `IReadOnlyList<RunRecord> RunHistory` | Permanent records. |
| `GateState GateStateOf(Gate gate)` | `Ahead`, `Open` (reached) or `Closed`. |
| `Modifiers Modifiers` | Current research multipliers. |
| `double WorldMonth`, `string WorldDateText`, `double OpenTimeHours` | Clocks. |
| `bool IsGameWon`, `bool IsTutorialDone` | Flags. |
| `GateSchedule GateSchedule`, `ExpeditionEngine Expeditions`, `ResearchSystem Research`, `BrainSystem Brain`, `Clock Clock` | The systems, for richer queries (see below). |
| **Fleet** | |
| `void RenameFleet(string name)` | Renames the fleet (blank is ignored). The Ark is always Atlas. |
| `bool RestoreFleet()` | After `FleetLost`: new fleet, Atlas restored. Needed before the next launch. |
| **Expedition** | |
| `bool CanStartExpedition(string gateId, out string reason)` / `bool StartExpedition(string gateId)` | Launch through a gate that is not closed. |
| `IReadOnlyList<PlayerOption> AvailableOptions` | What the player may do now. |
| `bool IsWaitingForChoice` | True while timers are paused on a decision. |
| `bool Choose(PlayerOption option)` | Runs any option by enum value. |
| `PushDeeper()`, `ExtendSurvey()`, `Observe()`, `TakeSample()`, `ReturnHome()`, `ChooseDiplomacy()`, `ChooseWar()`, `GoHomeWithWhatWeHave()`, `GoToWar()`, `TriggerEmergencyProtocol()`, `AcceptRecall()`, `RefuseRecall()` | One method per option; all return `bool`. |
| **Research and Brain** | |
| `bool CanStartResearch(string nodeId, out string reason)` / `bool StartResearch(string nodeId)` | Pays the cost and starts the clock. |
| `bool CanBuildNextBrainNode(out string reason)` / `bool BuildNextBrainNode()` | Builds the next Brain node; the last one raises `GameWon`. |
| **Archive Vault** | |
| `bool CanWakeThinkers(out string reason)` / `bool WakeThinkers()` | Wakes a batch of dormant minds: pays fuel once, raises `ThinkersWoken`, makes research started afterwards faster (diminishing, capped). |
| **Atlas and flags** | |
| `string? RequestAtlasLine(AtlasEvent evt, bool force = true)` | For room intros and cutscenes. Also raised as an `AtlasLine` event. |
| `bool HasFlag(string flag)` / `void SetFlag(string flag, bool on = true)` | Free-form saved UI flags ("grove-seen"...). |

## Expedition flow and options

Phases: `Crossing` (2 min) → `Scouting` (4) → `Survey` (8) → `Encounter` (4) → `Return` (2). Threat (0-100) rises 2.5 per minute on the far side.

| When | Options | Effect |
|---|---|---|
| Scouting | `PushDeeper` (max 2), `ReturnHome` | +15 knowledge, +1 sample slot, +15 threat |
| Survey | `ExtendSurvey` (max 2), `ReturnHome` | +2 min survey, +10 knowledge, +12 threat |
| Encounter: no life | `Observe` (max 5), `ReturnHome` | +6 knowledge each |
| Encounter: non-intelligent life | `Observe`, `TakeSample` (3 slots + bonuses), `ReturnHome` | Free. The first samples carry the world's named life pieces |
| Encounter: Type I (waits) | `Diplomacy`, `War` (if affordable) | Diplomacy: 8 min, +80 knowledge that also counts as diplomacy knowledge, +1 sample, +1 life piece. War: 2 min, costs 40 materials + 40 fuel, +4 samples, +10 knowledge, no life pieces |
| Talks lost (waits) | `GoHomeWithWhatWeHave`, `GoToWar` (if affordable) | Talks are checked 3 times; above threat 40 each check can fail (up to 50% at threat 100) |
| Encounter: Type II | `Observe` (max 4), `EmergencyProtocol` | Three warnings 45 s apart (faster at high threat). 45 s after the third the fleet is destroyed |
| Forced recall (waits) | `AcceptRecall`, `RefuseRecall` | Raised when a gate's window ends with the fleet on the far side |

Outcomes:
- **Return**: cargo is banked, fleet `Ready`, `ExpeditionReturned` + `MapRecordAdded`.
- **Emergency protocol**: cargo banked, gate closed forever, fleet `Lost`, `State.LostFleetCount + 1`, Atlas remembers up to the evacuation.
- **Ignored last warning / refused recall**: this run's cargo is lost; only what was already home is kept. Gate closes.
- After any loss: half of materials and fuel are kept; knowledge, samples, life pieces, research and Brain are untouched. Call `RestoreFleet()`.
- **Tutorial** (first run): leads to a plausibly habitable real planet (see `PickHabitable`, ranges in `GameConfig.Tutorial*`); always non-intelligent life; its gate cannot close and no recall is raised during it.
- Odds at encounter time: no life 25%, life 60%, Type I 12%, Type II 3%; at threat 100 the Type I/II weights double (`Expeditions.EncounterOdds(threat, tutorial)`).
- Each run through a gate surveys a new world: the first visit to an exoplanet destination is the real planet, later visits are procedural neighbours.

## Events (`GameEvent` records)

`ExpeditionStarted(GateId, World, IsTutorial)`, `PhaseChanged(Phase, DurationSeconds)`, `EncounterStarted(Type, World)`, `ChoiceRequired(Kind, Options)`, `ThreatChanged(Threat, Cause)`, `TalksLost`, `DiplomacyWon(KnowledgeGained)`, `WarWon(SamplesGained)`, `TypeIIWarning(Level, Of)`, `EmergencyProtocolTriggered(GateId)`, `ExpeditionReturned(Run)`, `MapRecordAdded(Record)`, `GateDiscovered(GateId)`, `GateReached(GateId)`, `GateWarning(GateId, Level)`, `GateClosed(GateId, Reason)`, `ForcedRecall(GateId)`, `ResearchStarted(NodeId, Name, DurationSeconds)`, `ResearchCompleted(NodeId, Name)`, `BrainNodeCompleted(NodeId, Name, Index)`, `FleetLost(Cause, Evacuated)`, `FleetRestored(LostFleetCount)`, `AtlasLine(Event, Text)`, `GameWon`, `ThinkersWoken(Batch, BonusGained, TotalBonus, AwakeCount)` (bonuses are fractions: 0.05 = 5%).

`ThreatChanged` fires only on jumps from choices; read `Expedition.Threat` each frame for the meter.

Enums: `ChoiceKind { DiplomacyOrWar, TalksLost, EmergencyProtocol, ForcedRecall }`, `PlayerOption { PushDeeper, ExtendSurvey, Observe, TakeSample, ReturnHome, Diplomacy, War, GoHomeWithWhatWeHave, GoToWar, EmergencyProtocol, AcceptRecall, RefuseRecall }`.

## State types (all plain data, all saved)

**`GameState`**: `Version`, `Seed`, `RngEpoch`, `SavedUtc`, `Fleet`, `Resources`, `Research`, `Brain`, `Gates`, `NextGateNumber`, `MapRecords`, `DestinationVisits`, `WorldMonth`, `OpenTimeSeconds`, `AmbientTimerSeconds`, `Expedition`, `RunHistory`, `Flags`, `LostFleetCount`, `Atlas`, `Thinkers` (`ThinkersState { BatchesWoken }`, added in save version 2; older saves migrate to 0).

**`GameFlags`**: `TutorialDone`, `FirstLandingDone`, `FirstLifeHome`, `FirstTypeIMet`, `GameWon`, `Custom` (set of strings).

**`AtlasMemory`**: `RestoredCount`, `RememberedUpToMonth`, `LastLossEvacuated`, `AwaitingRestoreAcknowledgement`, `UsedLines`.

**`Resources`**: `Knowledge`, `DiplomacyKnowledge` (lifetime total won by diplomacy; never spent, checked as a threshold), `LifeSamples`, `LifePieces` (distinct names), `Materials`, `Fuel`.

**`FleetState`**: `Name`, `Ships` (list of `ShipGroup { Class, Count, Status, Role }`), `CountOf(ShipClass)`, `IsReady`, `IsLost`, `SetStatus(ShipStatus)`. `ShipClass { Ark, Forge, Harvester, Cradle, Warden, Seedrunner, Lantern, Descender, Tender }`, `ShipStatus { Ready, Deployed, Lost }`. `FleetCatalog.ArkName` = "Atlas"; `FleetCatalog.DefaultClasses()`; `FleetCatalog.Create(name, config)`. `ShipClassDef(Class, Count, Role)`.

**`Gate`**: `Id`, `Name`, `DestinationId`, `DestinationName`, `IsTutorialGate`, `DiscoveredAtMonth`, `ReachedAtMonth`, `ClosesAtMonth`, `TimeOffsetYears`, `Closed`, `ClosedAtMonth`, `CloseReason`, `WarningLevel`, `ReachedAnnounced`; `StateAt(month)`, `MonthsUntilReached(month)` (the countdown), `WindowFractionLeft(month)`. Enums `GateState { Ahead, Open, Closed }`, `GateWarningLevel { None, Early, Urgent }`, `GateCloseReason { WindowEnded, EmergencyProtocol, SealedAfterFleetLoss }`.

**`ExpeditionState`**: `RunNumber`, `GateId`, `DestinationId`, `World`, `IsTutorial`, `Phase`, `PhaseElapsedSeconds`, `PhaseDurationSeconds`, `Threat`, `Encounter`, `Stage`, `TypeIOutcome`, `PushDeeperCount`, `ExtendSurveyCount`, `Observations`, `SamplesTaken`, `TalksChecksDone`, `TypeIIWarningsIssued`, `TypeIIIntervalSeconds`, `ForcedRecallPending`, `WasForcedRecall`, `Cargo`, `StartedMonth`; computed `PhaseProgress` (0-1), `PhaseSecondsLeft`, `OnFarSide`. `ExpeditionCargo { Knowledge, DiplomacyKnowledge, Samples, LifePieces }`. Enums `ExpeditionPhase`, `EncounterType { NoLife, NonIntelligentLife, TypeI, TypeII }`, `EncounterStage { None, Observing, AwaitingTypeIChoice, Diplomacy, War, AwaitingTalksLostChoice, TypeIIWarnings, Done }`.

**`RunRecord`**: `Number`, `GateId`, `WorldName`, `IsTutorial`, `Encounter`, `TypeIOutcome`, `Outcome`, `KnowledgeBanked`, `DiplomacyKnowledgeBanked`, `SamplesBanked`, `LifePiecesBanked`, `FinalThreat`, `StartedMonth`, `EndedMonth`. Enums `RunOutcome { Returned, ForcedRecall, FleetLostEvacuated, FleetLostDestroyed, FleetLostRecallRefused }`, `TypeIOutcome { None, DiplomacySucceeded, War, TalksLostWentHome, TalksLostWar }`, `FleetLossCause { TypeIIEvacuated, TypeIIIgnoredWarnings, RecallRefused }`.

**`MapRecord`**: `Id`, `Kind` (`WorldSurveyed` or `GateClosed`), `GateId`, `GateName`, `DestinationId`, `World`, `Month`, `Encounter`, `TypeIOutcome`, `LifePieces`, `GateClosed`, `FleetLost`, `Note` (display text, e.g. "Type II civilization. No Ascendants. Gate closed."). One `WorldSurveyed` record per finished run; one `GateClosed` record per closed gate.

**`World`**: `Name`, `DestinationId`, `HostStar`, `GalaxyName`, `IsRealPlanet`, `Type` (`Rocky, Ocean, Desert, Lava, Ice, GasGiant, IceGiant`), `RadiusEarth`, `GravityG`, `EquilibriumTempK`, `Climate` (`Scorching, Hot, Temperate, Cold, Frozen`), `StarSpectralType`, `StarLightColour` (hex), `LifeColour` (hex), `LifePieces` (1-3 names), `DistancePc`.

## Systems

**`GateSchedule`** (`session.GateSchedule`): `ActiveGates`, `ClosedGates`, `Find(gateId)`, `StateOf(gate)`, `IsCrossable(gate)`, `Initialise()`, `Update()` (called by Tick), `Close(gate, reason)`. A gate is crossable from discovery until `ClosesAtMonth` (= reached + 90 months). Warnings: `Early` at 25% of the window left, `Urgent` at 5%. Closing a gate discovers a new one, so there are always 3 open and at least one ahead.

**`ExpeditionEngine`** (`session.Expeditions`): everything the session forwards, plus `Current`, `EncounterOdds(threat, tutorial)`, `TalksLossChance(expedition)`, `SampleSlots(expedition)`, `WarMaterialsCost`, `WarFuelCost`, `CanAffordWar`, `Advance(seconds)`.

**`ResearchSystem`** (`session.Research`): `Nodes`, `Find(nodeId)`, `Track(track)` (ordered), `NextOn(track)`, `ActiveOn(track)` (an `ActiveResearch { NodeId, Track, TotalSeconds, RemainingSeconds }` or null), `IsCompleted(nodeId)`, `CanStart(nodeId, out reason)`, `Start(nodeId)`, `Advance(seconds)`. `ResearchState { Completed, Active }`.

**`ResearchNodeDef`**: `Id` ("science-1" ... "mind-5"), `Track`, `Tier` (1-5), `Name`, `Description`, `IsShipUpgrade`, `CostKnowledge`, `CostSamples`, `CostMaterials`, `CostFuel`, `DurationMinutes` (5, 15, 45, 120, 240 by tier), `RequiredDiplomacyKnowledge`, `RequiredLifePieces`, `Effect`, `Magnitude`. Enums `ResearchTrack { Science, Propulsion, Defence, Contact, Mind }`, `ResearchEffect { None, KnowledgeYield, SampleYield, CrossingSpeed, SupplyYield, ThreatSlow, WarningTime, DiplomacyStrength, DiplomacySpeed, WarEfficiency, ResearchSpeed }`. `ResearchCatalog.DefaultNodes()` builds the 25 defaults.

**`Modifiers`**: `Modifiers.From(state, config)`, `Total(effect)`, `KnowledgeMultiplier`, `SampleMultiplier`, `SupplyMultiplier`, `WarningTimeMultiplier`, `CrossingTimeMultiplier`, `ThreatRateMultiplier`, `TalksLossMultiplier`, `DiplomacyTimeMultiplier`, `WarCostMultiplier`, `ResearchTimeMultiplier` (Mind research and the Archive Vault), `ThinkerBonus`.

**`ThinkerSystem`** (`session.Thinkers`): `BatchesWoken`, `AwakeCount` (starts at `ThinkersAwakeAtStart` = 2,000,000, +`ThinkersPerBatch` each), `Bonus` (total, capped at `ThinkerBonusCap` = 0.30), `NextBonus`, `IsCapped`, `NextFuelCost` (`ThinkerBatchFuelCost` + batches x `ThinkerBatchFuelCostStep`), `CanWake(out reason)`, `Wake()`; static `BatchBonus(config, index)` (first `ThinkerFirstBatchBonus` = 0.05, each next x `ThinkerBonusDecay` = 0.85), `BonusFor(config, batches)`, `AwakeFor(config, batches)`. `Modifiers.ThinkerBonus` holds the bonus; `ResearchTimeMultiplier` divides by (1 + it).

**`BrainSystem`** (`session.Brain`): `Nodes`, `Next`, `CompletedCount`, `IsComplete`, `MissingForNext()` (display strings; empty = ready), `CanBuildNext(out reason)`, `BuildNext()`, `OpenTimeFloorSeconds`, `OpenTimeRemainingSeconds`. `BrainState { Completed }`. `BrainNodeDef { Id, Name, RequiredResearch, RequiredLifePieces, RequiredDiplomacyKnowledge, CostKnowledge, CostSamples, RequiresOpenTimeFloor }`. `BrainCatalog.DefaultNodes()`: the ten nodes, built in order; Language Core, Empathy Loop, Self-Model and Unified Awareness need diplomacy knowledge; Unified Awareness also needs 35 hours of open time.

**`Clock`** (`session.Clock`): `Tick(realSeconds, gameOpen)`; static `FormatDate(worldMonth)` ("Year 3, Month 7") and `FormatCountdown(months)` ("12 days", "5 months", "3.5 years").

**`SaveSystem`** (static): `CurrentVersion`, `Options`, `Save(state, nowUtc)`, `Load(json)` (throws `InvalidDataException` on bad text), `SaveToFile(state, path, nowUtc)`, `LoadFromFile(path)`, `OfflineSeconds(savedUtc, nowUtc)` (0 if time went backwards), `ApplyOfflineCatchUp(state, config, research, nowUtc)`, and `Migrations`: a dictionary from "version the save is coming from" to an action that edits the raw JSON; add an entry whenever `CurrentVersion` goes up.

**`DestinationCatalog`**: `FromJson(exoplanetsJson, galaxiesJson)`, `BuiltIn()`, `Planets`, `Galaxies`, `All`, `Find(id)`, `Pick(rng, usedIds, farGalaxy = null)`, `PickHabitable(rng, usedIds, minTempK, maxTempK, minRadius, maxRadius)` (the tutorial gate's world: a real planet at 200-320 K and 0.7-1.8 Earth radii, picked by the seed; the closest planet if none fits), static `HabitabilityMiss(planet, ...)`, `FromPlanet(record)`, `FromGalaxy(record)`, `ParsePlanets(json)`, `ParseGalaxies(json)`. Records: `PlanetRecord { Name, HostStar, Ra, Dec, DistancePc, RadiusEarth, MassEarth, EquilibriumTempK, SpectralType, GalaxyName, X, Y, Z }`, `GalaxyRecord { Name, Ra, Dec, DistanceMpc, Type, X, Y, Z }`, `Destination { Id, Name, GalaxyName, Planet, Galaxy, IsFarGalaxy }`. Ids are `"exo:<planet name>"` or `"gal:<galaxy name>"`. Missing or non-numeric fields become null; rows without a name are skipped; missing or broken JSON falls back to a built-in list of 12 real planets and 10 real galaxies.

**`WorldGenerator`** (static): `Generate(destination, seed, visitIndex = 0, lifePiecePool = null)`, `DefaultLifePieces()` (24 names), `StableHash(text)`, `ClimateFor(tempK)`, `StarColour(spectralClass)`.

**`AtlasLines`** / **`AtlasVoice`**: `AtlasLines.All`, `AtlasLines.For(evt)`; `AtlasVoice.Next(evt)` (always a line, no repeats until all are used), `Maybe(evt, chance)` (the rare selector), `Ordered(evt, index)`. `AtlasEvent { Wake, GroveIntro, LabIntro, MapIntro, BridgeIntro, FirstLanding, FirstLife, NoLifeFound, LifeFound, TypeIMet, WarChosen, DiplomacyWon, TalksLost, TypeIIWarning, FleetLostRestored, FleetLostNoMemory, GateClosing, GateClosed, GateDiscovered, ForcedRecall, ResearchDone, BrainMilestone, RandomHistory, GameWon }`.

The session speaks on its own for: first landing, first life home, Type I met, war chosen, diplomacy won, talks lost, each Type II warning, forced recall, fleet restored, Brain nodes and the win (always); and for no-life/life found, gate closing/closed/discovered and research done (30% of the time). A `RandomHistory` line may come once per 10 open minutes (25%). The UI requests `Wake`, `GroveIntro`, `LabIntro`, `MapIntro` and `BridgeIntro` itself.

## GameConfig

One class, all defaults in `GameConfig.cs`. Pass a changed copy to `NewGame`/`Load`; it is not saved. Groups: encounter odds, phase minutes, clock (`RealSecondsPerWorldMonth`, `DebugTimeScale`), gates, threat, yields, Type I, Type II, Brain floor, Atlas chances, and the data tables `ResearchNodes`, `BrainNodes`, `FleetClasses`, `LifePiecePool`.

`DebugTimeScale` multiplies every real-second input, so `new GameConfig { DebugTimeScale = 60 }` makes one second a game minute.

## Known simplifications

- Encounter type is rolled per run, when the Encounter phase starts.
- Brain nodes build instantly once requirements are met (no build timer).
- A destroyed fleet's gate is sealed even without the emergency protocol.
- Materials and fuel go straight into `Resources` while the fleet is on the far side.
- The random stream is reseeded from the save on each load (reproducible, but not the same stream as an uninterrupted session).

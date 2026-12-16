# Phase 01: Skeleton

**Status: READY**

## Goal
An empty but solid game: the Godot project, the rules library with its test harness, saving, settings and input. Nothing to play yet, but everything later phases stand on.

## Read first
`AGENTS.md` (all of it) · `docs/game_bible.md` · `docs/mechanics/README.md` · `docs/mechanics/save.md` · `docs/mechanics/time_and_sleep.md` (TIM-01 to TIM-05) · `docs/ui_ux.md` (UI-40 to UI-44, UI-60, UI-61) · `docs/art_direction.md` (Performance)

## Build
1. A Godot 4.8 .NET project at `game/project.godot`, Forward+ renderer, with the folder fixed points from `AGENTS.md` section 6.
2. `game/src/Core/`: a plain C# library with no Godot types. In it: the game state, one seeded random source, the in-world clock (TIM-01 to TIM-05), and the config loader.
3. `game/config/`: the first config files and a loader that fails loudly on a missing or malformed value.
4. `game/tests/`: a test project that runs with `dotnet test`, with tests for everything in this phase.
5. Saving and loading (SAV-01 to SAV-07).
6. Input: an action map for keyboard and mouse and for controller, with rebinding (UI-40, UI-44).
7. A title screen (UI-60) and a settings screen (UI-61) that work. "New fleet" asks for the fleet's name and leads to a placeholder scene that shows the fleet name, the in-world clock running, and pause and speed controls (SPC-30).
8. The data: copy the catalogue files and pipeline from the archive branch as `AGENTS.md` section 8 allows, and load the exoplanet host-star catalogue in `Core` with a test that it parses.
9. Update `update.bat` only if your build command differs from `dotnet build` run inside `game/`.
10. Your performance budget, written in `tracking/DECISIONS.md` (`docs/art_direction.md`).

## Do NOT build
The space view, any ship or planet, gates, any mini-game, the Ark, Atlas's lines, any research or resources beyond empty placeholders in the state.

## Pass tests
- `dotnet build` and `dotnet test` succeed from `game/` with no warnings treated as errors left failing.
- The project opens in Godot 4.8 .NET with no errors.
- SAV-01 to SAV-07, each with a test. Include: save, load, compare state equal; a version-1 save migrated by a dummy version-2 migration; a truncated save file does not destroy the previous good one.
- TIM-01, TIM-04, TIM-05: the clock advances only while unpaused, at the chosen speed; the open-time counter only increases.
- SAV-06: the same seed and the same scripted actions give an identical state.
- Config: a missing value fails with a message naming the value.
- The catalogue loads and tolerates gaps in the data.

## Proof
Screenshots of the title screen, settings, and the placeholder scene. The output of `dotnet test`.

## How Praj tests it
1. Double-click `update.bat`. It pulls and builds without errors.
2. Open `game/project.godot` in Godot 4.8 and press Play.
3. New fleet, type a name. The name and a running clock show.
4. Pause, then try each speed. The clock obeys.
5. Quit, start again, Continue. The fleet name and the clock are as he left them.
6. Repeat step 4 with a controller.

## Open questions
None.

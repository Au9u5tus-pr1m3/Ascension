# HANDOFF

**Current turn: Astra**
Last updated: 15 Dec 2026, by Claude (repo kit set up)

Rules for using this file are in `AGENTS.md`. Rewrite the sections below at the end of every turn. Keep the "Log" short: one entry per turn, newest first.

## Repo state
- **Checked by Claude on 15 Dec 2026.** The repo has a first playable build on `main`, latest commit "New four-deck Ark built from the approved layout, styled after the concept art".
- **Folders:** `src/Core` (rules, plain C#), `src/Game` (Godot code: `Ark`, `Map`, `Panels`, `Ui`), `tests/Ascension.Core.Tests`, `data/` (including `ark_layout.json`), `tools/` (`layout`, `pipeline`), `scenes/Main.tscn`, `docs/` (`art-prompts/`, `art-references/` with the four deck concept images, `Ark_floor_plan.png`).
- **Run:** Godot 4.8 .NET + .NET 10 SDK; open `project.godot`, Build, then F5. **Test:** `dotnet test tests/Ascension.Core.Tests`.
- **The Ark is drawn entirely in code** (Godot `_Draw` in `src/Game/Ark`: `ArkGfx.cs`, `ArkPropArt.cs`, `ArkDeckView.cs`). There is no `art/` or `visuals/` folder yet. Astra's job is to replace the code-drawn shapes with real art, keeping the code-drawn version as a fallback. See the ownership notes in `AGENTS.md`.
- **Git LFS is not enabled** (see `docs/ASSET_SPEC.md` section 8). Do not add LFS rules until Praj has installed Git LFS.
- Earlier prompt files for ChatGPT image generation are in `docs/art-prompts/` (including `07_deck_floorplans.md`). Treat them as style input.

## Next up for Astra
Phase 1 of `docs/VISUAL_BRIEF.md`: **the Ark interior first** (Praj's call, 15 Dec 2026).
1. Read "Repo state" above, `data/ark_layout.json` and the four concept images in `docs/art-references/`. Run the project once and look at the current code-drawn Ark.
2. Build **Deck 3 (Science & Life)** first as the quality bar: a layered top-down floor plan drawn exactly to `data/ark_layout.json`, with the base, lights, emissive and state layers (`redalert`, `night`, `damage`, `grove_life`).
3. Create the `ArkDeck` scene, `visuals/scenes/AssetGallery.tscn`, `visuals/INTERFACE.md` and `art/MANIFEST.md`.
4. Save screenshots to `docs/shots/`, **commit and push to `main`, tag the handoff**, then stop and set "Current turn" to Praj. Praj pulls and tests in Godot. **Do not build the next deck until he says Deck 3 is approved.** Then one deck per turn with the same loop.
5. Space (the Sol view) and the ships are Phase 2.

## Next up for Claude
Nothing yet. After Praj approves Deck 3, wire the deck's state layers (red alert, night, damage, Grove life) to game state through `visuals/INTERFACE.md`.

## Requests for Astra
(none)

## Requests for Claude
(none)

## Questions for Praj
- Real-time 3D ships, or pre-rendered 2.5D sprites only? The brief assumes pre-rendered / layered 2.5D, which matches the v1 scope ("no 3D ships"). Recommended: keep pre-rendered.

## Known issues
(none)

## Log
- **Turn 0, Claude:** wrote `AGENTS.md`, `CLAUDE.md`, `HANDOFF.md`, `docs/ASSET_SPEC.md`, `docs/VISUAL_BRIEF.md`. No code or art changed.

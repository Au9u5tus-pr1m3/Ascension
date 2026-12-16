# HANDOFF

**Current turn: Astra**

Updated 16 Dec 2026 by Claude (Praj's review of Deck 3, handoff-001)

## Redo Deck 3 (Praj's verdict: the first attempt was not good enough)

Praj reviewed Deck 3 and rejected the look. The cause was the brief, which pointed Astra at his concept images as the style reference, so the result followed them too closely. **New rule: Astra gets only the floor plan** (`data/ark_layout.json` and `docs/Ark_floor_plan.png`) and may do whatever it wants with it. Start Deck 3 again **from scratch**:
1. **Do not open or imitate** `docs/art-references/`, `docs/art-prompts/`, `docs/shots/` from the first attempt, the old Deck 3 art in `art/`, or the code-drawn look in `src/Game/Ark`. See `AGENTS.md` section 7 and `docs/VISUAL_BRIEF.md` section 5.
2. **Read `docs/ISOMETRIC_BRIEF.md`. The Ark interior is now an isometric view with scaled-up rooms, not top-down 2D.** You decide what to build and how it looks. Only the short "binding rules" in that file apply.
3. The old top-down renderer and gallery are not a constraint. Leave the code-drawn fallback untouched.
4. Commit, push to `main`, tag `handoff-002`, set "Current turn" to Praj and stop.

## Repo state

Deck 3 has eight original layers, an ArkDeck renderer and a labelled gallery. ArkDeckView uses the renderer on d3 and keeps the procedural fallback. The room signs, moving doors, tram cars, actors and gameplay overlays still use Claude's code. Layout and game rules are unchanged. Godot generated the project’s missing .uid and .import files during import, recorded separately.

## Verification

The .NET build passed with an existing nullable warning in MapDebug.cs and a NuGet audit access warning. Godot 4.8 .NET imported without errors. Ran both scenes and checked all five modes and the playable Grove entrance on Compatibility. Full playthrough and performance benchmarking remain untested.

## Next up for Claude

Nothing until Praj approves the new isometric Deck 3. Then rework the Ark hub for the isometric view (camera, movement, collision, doors, click-to-move, minimap) and update `data/ark_layout.json` to the scale in `docs/iso_scale.md`, using the contract in `visuals/INTERFACE.md`. Keep the old top-down code as the fallback.

## Next up for Astra

Redo Deck 3 as described above. Deck 1 needs Praj's explicit approval of the new Deck 3 first.

## Questions for Praj

The question about ship rendering can wait for Phase 2. The brief recommends pre-rendered sprites.

## Log

- Turn 1.6, Claude · Direction changed to isometric with scaled-up rooms (`docs/ISOMETRIC_BRIEF.md`); Astra has full freedom over what to build.
- Turn 1.5, Claude · Deck 3 rejected by Praj; brief and AGENTS changed to "floor plan only, free look".
- Turn 1, Astra · Deck 3 art, fallback, gallery, interface and screenshots ready for review.
- Turn 0, Claude · Agent kit, visual brief and asset spec.

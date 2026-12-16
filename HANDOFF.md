# HANDOFF

**Current turn: Praj**

16 Dec 2026 · Claude · handoff-003 (docs and concepts only, no code or art changed)

## New design direction from Praj (16 Dec 2026)

Praj and Claude redesigned the run, the home side, the UI and the Ark. Nothing here is built yet, and the current `AGENTS.md` still stands until it is rewritten.

- `docs/design/vision-space-view-and-contact.md`: all of today's decisions. Full 3D space and ships, the new run (Listen, Commit, Arrive, Survey, Understand, Leave, Home), automatic Type II escape, contact, infiltration and war, research on in-world years, hand-built Brain nodes, sleep, three ways to play, cosmetic ships, and the working model (Astra builds everything, Praj and Claude write specs, clean rebuild in phases).
- `docs/design/ark-layout-v2.md` and `docs/Ark_floor_plan_v2.png`: the approved shorter Ark. 22 rooms, 2 lifts, no tram, Grove hidden inside the hull. **`data/ark_layout.json` is still v1** and has not been changed.
- `concepts/ships/`: Ark exterior concepts. `concepts/cosmetic-upgrades/`: ten cosmetic ship concepts. See `concepts/README.md`. Concepts are for mood and proportion, not for copying.
- `docs/art-prompts/08` to `10`: image prompts for the bridge view test, the fleet and the Ark exterior.

**Still open for Praj:** isometric or full 3D for the Ark interior; what a "level" is for cosmetic unlocks; what skipping sleep costs.

**Astra:** no new task from this handoff. Deck 3 as delivered was built to the v1 plan; wait for the new phase files before more Ark work.

## Test the isometric Deck 3

Pull main, open project.godot in Godot 4.8 .NET, build, then open `visuals/scenes/IsoDeckPreview.tscn` and press **F6**. F5 starts the existing game. The review scene starts in the Great Grove.

Walk with WASD or arrows, hold Shift to run, use F to reframe, the wheel to zoom and Q/E to browse. Keys 1–5 select daylight, night, red alert, damage and Grove life. H hides the panel. Home goes to the stern tram stop and T cycles stops from a platform.

## Delivery and checks

Original 3D cutaway geometry and materials for all 16 rooms and the spine, fixed orthographic projection and 1.25 metres per plan unit. See art/MANIFEST.md for the 17 4K shots. No changes to layout, gameplay or the previous renderer.

Built and imported with Godot 4.8 .NET on Compatibility. Compiler warnings remain for the existing nullable access in MapDebug.cs and the restricted NuGet audit. Checked all lighting modes, a four-stop tram circuit and a metre-grid flood fill across the walkable floor, including Specimen Prep and the core. Performance on other hardware is unmeasured.

## Next turn

Praj reviews the look and figure scale first. Astra handles any requested fixes before another deck. No Deck 1 work until approved.

After approval Claude can integrate using visuals/INTERFACE.md, visuals/deck3_walk.json and docs/iso_scale.md. Avoid applying the scale twice. The review bypasses locks, jumps between tram stops and marks lift and hatch positions. Gameplay movement, access rules, travel, minimap and save-state bindings remain with Claude.

## Log

- Turn 3 · Claude added the 16 Dec design decisions, Ark layout v2 and concept images (docs only).
- Turn 2 · Astra delivered isometric Deck 3 for review.
- Turn 1.6 · Claude recorded the floor-plan-only direction and isometric scale brief.
- Turn 1 · Astra delivered the initial top-down pass.

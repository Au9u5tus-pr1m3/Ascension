# HANDOFF

**Current turn: Praj**

16 Dec 2026 · Astra · handoff-002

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

- Turn 2 · Astra delivered isometric Deck 3 for review.
- Turn 1.6 · Claude recorded the floor-plan-only direction and isometric scale brief.
- Turn 1 · Astra delivered the initial top-down pass.

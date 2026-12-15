# ASSET_SPEC.md: technical rules for art and visuals

Owner: Astra writes to this; Claude checks against it. Visual direction lives in `VISUAL_BRIEF.md`. This file is only the technical contract.

## 1. Folders (targets; keep the repo's existing paths if they differ)

```
art/
  space/        backdrops, stars, Sun, Dyson swarm, gates, dust
  ships/<class>/  ark, forge, harvester, cradle, warden, seedrunner, lantern, descender, tender
  ark/<deck>/   deck1_command ... deck4_engineering, keel, shared
  ui/           frames, ship cards, icons
  vfx/          plumes, glows, particles, flares
  source/       .blend, .psd, layered masters (Git LFS)
  CREDITS.md    any third-party source
  MANIFEST.md   one row per delivered asset
visuals/
  scenes/       Godot scenes (SpaceBackdrop, ShipView, AssetGallery, ...)
  shaders/      .gdshader files
  INTERFACE.md  the contract with gameplay code
docs/shots/     screenshots of each delivered scene
```

## 2. Naming

- `snake_case`, ASCII only, no spaces.
- Pattern: `<category>_<name>_<variant>.<ext>`, for example `ship_seedrunner_open_profile.png`, `space_sol_swarm_layer.png`, `ark_deck3_floor.png`.
- Companion maps share the base name with a suffix: `_emission`, `_normal`, `_mask`. State layers use `_state_<name>`, for example `ark_deck1_state_redalert.png`.

## 3. Formats

- **Sprites and backdrops:** PNG, RGBA, sRGB. Tiling layers must tile seamlessly.
- **3D source models:** `.blend` or `.glb` in `art/source/`. Models are *source* for pre-rendered sprites. A real-time mesh in the game needs a note in HANDOFF and Praj's approval.
- **Shaders:** `.gdshader`, one purpose per file, commented at the top.
- **Audio** is not part of this contract.

## 4. Sizes and scale

- **Design resolution:** 1920×1080 at 60 fps. Art must still look sharp at 2560×1440.
- **Backdrop layers:** far layers at least 3840×2160. Tiling star layers 2048×2048 or larger.
- **Ship hero sprites:** long edge 2048–4096 px, depending on class. Smaller classes can be smaller.
- **Orientation:** ships face **right** (bow to the right), matching the Ark floor plans. Pivot at the centre of mass.
- **Scale cue:** a window or hatch row has the same real spacing on every ship (about 3 m), so small ships have few windows and the Ark has endless rows. Proportions between classes stay true to the real lengths in `VISUAL_BRIEF.md`.
- **Attach points:** drive nozzles, docking ports and beacons are named markers in the ship's scene (`NozzleMain`, `DockPort01`, `Beacon`, and so on) so gameplay and VFX can attach to them.

## 5. State layers (important)

Never bake gameplay state into a base image. Deliver states as separate layers or masks that code can switch or tint:
- Ark decks: base floor, lights, emissive, `redalert`, `night`, `damage`.
- Great Grove: hologram trees (cold green) and a separate life layer (warm green) that fills zone by zone.
- Cradle and Empty Grove domes: empty state and a warm-green "life inside" glow layer.
- Ship plumes: separate from hulls, so thrust can scale.
- No fleet name, player name or numbers baked into textures. Text is a runtime label.

## 6. Godot import settings

- Mipmaps on for anything that scales. Filter: linear.
- Large backdrops and ships: VRAM Compressed (high quality). UI line art and small icons: Lossless.
- Commit the `.import` and `.uid` files. Do not commit `.godot/`.

## 7. Performance budget

- 60 fps at 1080p on a mid-range PC from about 2020.
- Fleet view: up to 40 ships on screen at once, plus Tender swarms as instanced particles or a shared sprite, not 100 separate nodes.
- Total texture memory for visuals: aim for 1 GB VRAM or less.
- Particles: at most about 2,000 live particles per scene.
- Shaders must run on the Forward+ and Compatibility renderers, or HANDOFF says which one is required.

## 8. Git LFS

**Not enabled yet.** Do not add these rules until Praj has installed Git LFS and says so, because agents without it would commit broken files. When enabled, add to `.gitattributes` (needs `git lfs install` once per machine; watch GitHub's free LFS quota):

```
*.blend filter=lfs diff=lfs merge=lfs -text
*.psd   filter=lfs diff=lfs merge=lfs -text
*.glb   filter=lfs diff=lfs merge=lfs -text
*.fbx   filter=lfs diff=lfs merge=lfs -text
*.exr   filter=lfs diff=lfs merge=lfs -text
art/source/** filter=lfs diff=lfs merge=lfs -text
```

Delivered PNGs used by the game stay in normal git unless a file is over about 20 MB; then move it to LFS and say so in HANDOFF.

## 9. Manifest

`art/MANIFEST.md` has one row per delivered asset:

| File | What it is | Size (px) | Pivot | Used by (scene / panel) | Status |
|---|---|---|---|---|---|

Status is one of: `draft`, `review`, `approved`.

## 10. Proof it works

- `visuals/scenes/AssetGallery.tscn` loads every delivered asset on one screen, labelled with its file name. It is the first thing Claude opens.
- Save a screenshot of each delivered scene to `docs/shots/<scene>_<date>.png`.
- If you cannot run Godot, say so in HANDOFF so the next agent or Praj can run it.

## 11. Licensing

- Everything is original or licensed for commercial use, since a paid release is possible.
- Record any third-party source, texture pack or reference in `art/CREDITS.md`.
- No NASA logos. No franchise designs (see `AGENTS.md`).

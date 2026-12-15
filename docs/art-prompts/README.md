# Ascension art prompts

Image-generation prompts for every piece of art the game needs: 92 images across six prompt files.

## How to use

1. Open a prompt file and start a new ChatGPT image chat for that file.
2. Paste the file's STYLE BLOCK, then one prompt directly under it, and generate. Repeat for each prompt (paste the style block every time).
3. Check the result: right aspect ratio, no text in the image, transparent background where the entry says Yes, cold green only on holograms, warm green only on living things. For sprite sheets, check the grid is even; regenerate if cells are uneven.
4. Download and rename the image to the exact file name shown (lower case, underscores, `.png`).
5. Upload the files in chat. They go into the folder listed under `assets/`; the in-game size is what the image will be scaled to, so generate at the largest size ChatGPT offers.

Tip: generate the first image of each file, and if you like it, attach it to later prompts in the same chat with "match this style" for tighter consistency.

## Prompt files

| File | Contents | Prompts |
|---|---|---|
| `01_ark_interior.md` | Ark interior: rooms and tilesets | 15 |
| `02_characters.md` | Characters: player sleeve, crew machine bodies, Atlas | 7 |
| `03_ships_cards.md` | Ship class card art | 9 |
| `04_map_and_worlds.md` | Galaxy map, gates, worlds and life pieces | 27 |
| `05_ui.md` | Interface: panels, buttons, icons, title screen | 27 |
| `06_cutscene.md` | Opening cutscene stills | 7 |
| | **Total** | **92** |

## Index of every image

| # | File name | Folder | Aspect | In-game size | Transparent | Prompt file |
|---|---|---|---|---|---|---|
| 1 | `ark_cutaway_overview.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (ship overview / lift transition screen) | No | `01_ark_interior.md` |
| 2 | `room_bridge.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (full-screen room background) | No | `01_ark_interior.md` |
| 3 | `room_map_room.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (full-screen room background) | No | `01_ark_interior.md` |
| 4 | `room_comms.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (full-screen room background) | No | `01_ark_interior.md` |
| 5 | `room_research_lab.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (full-screen room background) | No | `01_ark_interior.md` |
| 6 | `room_cradle_bay.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (full-screen room background) | No | `01_ark_interior.md` |
| 7 | `room_great_grove.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (full-screen room background) | No | `01_ark_interior.md` |
| 8 | `room_hangar.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (full-screen room background) | No | `01_ark_interior.md` |
| 9 | `corridor_upper.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (scrolling corridor background, upper level) | No | `01_ark_interior.md` |
| 10 | `corridor_lower.png` | `assets/interior/rooms/` | 16:9 | 1920x1080 (scrolling corridor background, lower level) | No | `01_ark_interior.md` |
| 11 | `lift_central.png` | `assets/interior/tiles/` | 2:3 | 512x768 (lift shaft sprite joining both levels) | Yes | `01_ark_interior.md` |
| 12 | `tiles_floor.png` | `assets/interior/tiles/` | 1:1 | 1024x1024 sheet, 4x4 grid of 256px tiles (drawn at 64x64 in game) | No | `01_ark_interior.md` |
| 13 | `tiles_walls_corridor.png` | `assets/interior/tiles/` | 1:1 | 1024x1024 sheet, 4x4 grid of 256px tiles (drawn at 64x64 in game) | No | `01_ark_interior.md` |
| 14 | `doors_sheet.png` | `assets/interior/tiles/` | 3:2 | 1536x1024 sheet, 3x2 grid of 512px cells (doors drawn about 128x128 in game) | Yes | `01_ark_interior.md` |
| 15 | `props_sheet.png` | `assets/interior/tiles/` | 1:1 | 1024x1024 sheet, 4x4 grid of 256px cells (props drawn 64-128px in game) | Yes | `01_ark_interior.md` |
| 16 | `player_idle.png` | `assets/characters/` | 1:1 | 1024x1024 sheet, 2x2 grid of 512px frames (drawn about 64x96 in game) | Yes | `02_characters.md` |
| 17 | `player_walk.png` | `assets/characters/` | 1:1 | 1024x1024 sheet, 4x4 grid of 256px frames (drawn about 64x96 in game) | Yes | `02_characters.md` |
| 18 | `crew_research_idle.png` | `assets/characters/` | 1:1 | 1024x1024 sheet, 2x2 grid of 512px frames (drawn about 64x80 in game) | Yes | `02_characters.md` |
| 19 | `crew_war_idle.png` | `assets/characters/` | 1:1 | 1024x1024 sheet, 2x2 grid of 512px frames (drawn about 96x96 in game) | Yes | `02_characters.md` |
| 20 | `crew_labour_idle.png` | `assets/characters/` | 1:1 | 1024x1024 sheet, 2x2 grid of 512px frames (drawn about 80x96 in game) | Yes | `02_characters.md` |
| 21 | `atlas_sigil.png` | `assets/characters/` | 1:1 | 512x512 (shown 64-256px on panels and in dialogue) | Yes | `02_characters.md` |
| 22 | `atlas_wall_light.png` | `assets/characters/` | 3:2 | 768x512 (wall panel overlay, tiled along corridors) | Yes | `02_characters.md` |
| 23 | `card_ark.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 24 | `card_forge.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 25 | `card_harvester.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 26 | `card_cradle.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 27 | `card_warden.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 28 | `card_seedrunner.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 29 | `card_lantern.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 30 | `card_descender.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 31 | `card_tender.png` | `assets/ships/cards/` | 3:2 | 1536x1024 source (shown about 600x400 on the card) | No | `03_ships_cards.md` |
| 32 | `galaxy_spiral.png` | `assets/map/galaxies/` | 1:1 | 512x512 (drawn 32-256px on the galaxy map) | Yes | `04_map_and_worlds.md` |
| 33 | `galaxy_barred_spiral.png` | `assets/map/galaxies/` | 1:1 | 512x512 (drawn 32-256px on the galaxy map) | Yes | `04_map_and_worlds.md` |
| 34 | `galaxy_elliptical.png` | `assets/map/galaxies/` | 1:1 | 512x512 (drawn 32-256px on the galaxy map) | Yes | `04_map_and_worlds.md` |
| 35 | `galaxy_irregular.png` | `assets/map/galaxies/` | 1:1 | 512x512 (drawn 32-256px on the galaxy map) | Yes | `04_map_and_worlds.md` |
| 36 | `cluster_glow.png` | `assets/map/` | 1:1 | 1024x1024 (drawn 128-512px behind groups of galaxies) | Yes | `04_map_and_worlds.md` |
| 37 | `star_glows.png` | `assets/map/stars/` | 3:2 | 1536x1024 sheet, 4x2 grid of 384x512 cells, 7 used (stars drawn 16-64px) | Yes | `04_map_and_worlds.md` |
| 38 | `gate_marker.png` | `assets/map/gates/` | 1:1 | 256x256 (drawn 24-64px on the map) | Yes | `04_map_and_worlds.md` |
| 39 | `gate_closed_marker.png` | `assets/map/gates/` | 1:1 | 256x256 (drawn 24-64px on the map) | Yes | `04_map_and_worlds.md` |
| 40 | `gate_closeup.png` | `assets/map/gates/` | 16:9 | 1920x1080 (gate approach screen) | No | `04_map_and_worlds.md` |
| 41 | `sol_home_marker.png` | `assets/map/` | 1:1 | 256x256 (drawn 24-64px on the map) | Yes | `04_map_and_worlds.md` |
| 42 | `world_rocky.png` | `assets/map/worlds/` | 1:1 | 512x512 (drawn 48-128px) | Yes | `04_map_and_worlds.md` |
| 43 | `world_ocean.png` | `assets/map/worlds/` | 1:1 | 512x512 (drawn 48-128px) | Yes | `04_map_and_worlds.md` |
| 44 | `world_desert.png` | `assets/map/worlds/` | 1:1 | 512x512 (drawn 48-128px) | Yes | `04_map_and_worlds.md` |
| 45 | `world_ice.png` | `assets/map/worlds/` | 1:1 | 512x512 (drawn 48-128px) | Yes | `04_map_and_worlds.md` |
| 46 | `world_gas_giant.png` | `assets/map/worlds/` | 1:1 | 512x512 (drawn 48-128px) | Yes | `04_map_and_worlds.md` |
| 47 | `world_lava.png` | `assets/map/worlds/` | 1:1 | 512x512 (drawn 48-128px) | Yes | `04_map_and_worlds.md` |
| 48 | `world_living.png` | `assets/map/worlds/` | 1:1 | 512x512 (drawn 48-128px) | Yes | `04_map_and_worlds.md` |
| 49 | `life_leaf.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 50 | `life_spore.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 51 | `life_shell.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 52 | `life_neuron.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 53 | `life_wing.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 54 | `life_root.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 55 | `life_eye.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 56 | `life_coral.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 57 | `life_seed.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 58 | `life_feather.png` | `assets/map/life/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `04_map_and_worlds.md` |
| 59 | `panel_frame.png` | `assets/ui/panels/` | 1:1 | 1024x1024 (nine-slice, 96px corners; stretched to any size) | Yes | `05_ui.md` |
| 60 | `panel_frame_header.png` | `assets/ui/panels/` | 3:2 | 1536x1024 (nine-slice, 96px corners, 128px header band) | Yes | `05_ui.md` |
| 61 | `buttons_sheet.png` | `assets/ui/buttons/` | 3:2 | 1536x1024 sheet, 2x4 grid of 768x256 cells (buttons drawn about 240x80) | Yes | `05_ui.md` |
| 62 | `res_knowledge.png` | `assets/ui/resources/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 63 | `res_life_samples.png` | `assets/ui/resources/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 64 | `res_materials.png` | `assets/ui/resources/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 65 | `res_fuel.png` | `assets/ui/resources/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 66 | `track_science.png` | `assets/ui/research/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 67 | `track_propulsion.png` | `assets/ui/research/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 68 | `track_defence.png` | `assets/ui/research/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 69 | `track_contact.png` | `assets/ui/research/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 70 | `track_mind.png` | `assets/ui/research/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 71 | `threat_meter.png` | `assets/ui/meters/` | 16:9 | 1280x720 source (drawn about 480x270, or cropped to the bar) | Yes | `05_ui.md` |
| 72 | `warn_early_notice.png` | `assets/ui/warnings/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 73 | `warn_urgent.png` | `assets/ui/warnings/` | 1:1 | 256x256 (drawn 32-64px) | Yes | `05_ui.md` |
| 74 | `brain_memory_lattice.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 75 | `brain_pattern_sense.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 76 | `brain_language_core.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 77 | `brain_attention.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 78 | `brain_dream_engine.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 79 | `brain_empathy_loop.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 80 | `brain_self_model.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 81 | `brain_curiosity_drive.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 82 | `brain_sleep_cycle.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 83 | `brain_unified_awareness.png` | `assets/ui/brain/` | 1:1 | 256x256 (drawn 64-96px as a node on the Brain screen) | Yes | `05_ui.md` |
| 84 | `title_background.png` | `assets/ui/title/` | 16:9 | 1920x1080 (title screen background) | No | `05_ui.md` |
| 85 | `logo_mark.png` | `assets/ui/title/` | 1:1 | 1024x1024 (drawn 128-512px) | Yes | `05_ui.md` |
| 86 | `cut_01_darkness_light.png` | `assets/cutscene/` | 16:9 | 1920x1080 (full-screen cutscene still) | No | `06_cutscene.md` |
| 87 | `cut_02_waking_on_slab.png` | `assets/cutscene/` | 16:9 | 1920x1080 (full-screen cutscene still) | No | `06_cutscene.md` |
| 88 | `cut_03_first_corridor.png` | `assets/cutscene/` | 16:9 | 1920x1080 (full-screen cutscene still) | No | `06_cutscene.md` |
| 89 | `cut_04_great_grove.png` | `assets/cutscene/` | 16:9 | 1920x1080 (full-screen cutscene still) | No | `06_cutscene.md` |
| 90 | `cut_05_map_room.png` | `assets/cutscene/` | 16:9 | 1920x1080 (full-screen cutscene still) | No | `06_cutscene.md` |
| 91 | `cut_06_bridge.png` | `assets/cutscene/` | 16:9 | 1920x1080 (full-screen cutscene still) | No | `06_cutscene.md` |
| 92 | `cut_07_first_living_thing.png` | `assets/cutscene/` | 16:9 | 1920x1080 (full-screen cutscene still) | No | `06_cutscene.md` |

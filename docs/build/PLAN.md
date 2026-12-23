# Overnight build plan: the first expedition

Read this whole file before touching anything, then `PASS2.md`, which wins where they differ. Owner: Claude (lead). Praj approved the build at 01:39 on 23 Dec 2026 and is asleep. Nobody can answer questions: take the best reading, note it in your hand-in, carry on.

**Goal:** Praj wakes to a finished, beautiful, playable first expedition (45 to 60 minutes). His words: "I want AAA", "very good graphics, I don't want boxy shit", "gameplay needs to be very deep", "the ship feels alive".

Design source, in this order of authority: `docs/design/blueprint-first-expedition.md`, then `docs/mechanics/*.md`, then `docs/lore/*.md`. Where the blueprint differs from older docs, the blueprint wins. Concept images: `/home/claude/ref/*.jpg` (Praj's own concept art: match the vibe, light, density and materials; do not trace).

## Workspace rules
- `source /home/claude/tools/env.sh` gives `$GODOT` (4.8 .NET), `$BPY` (Python with Blender 5.3 as `bpy`), `dotnet`, `$GAME` (= `/home/claude/ascension/game/Ascension`).
- **Engine reference:** `/home/claude/tools/godot-doc/doc/classes/*.xml`. Grep it before using an API you are not sure of.
- **The machine has only 2 CPU cores and 7 GB of RAM, shared by everyone.** Never run Godot or a Blender bake directly. Use the wrappers, which queue:
  - `/home/claude/tools/shot.sh <scene.tscn> <out.png> [WxH] [seconds] [-- args]` renders one scene with the software renderer. Slow (5 to 60 s). Use 960x540 or smaller, and look at the picture with the Read tool.
  - `/home/claude/tools/gd.sh <args>` runs headless Godot (import, checks). `/home/claude/tools/bl.sh script.py [args]` runs a Blender script. `/home/claude/tools/build.sh` compiles the C# (also queued).
- Work only in the files your brief gives you. Shared files (`project.godot`, `Ascension.csproj`, `src/Core/Contracts.cs`, `art/kit.py`, `shaders/metal.gdshader`, this plan) belong to the lead: ask for a change in your hand-in, or add your own file beside them.
- **Do not run git.** The lead commits.
- C#: namespace `Ascension`, nullable on, file-scoped namespaces, no warnings left behind. `Vector3` etc. come from Godot. Pure rules live in `src/Core` and use no Godot types.
- Write code that survives missing assets: if a model or sound is not there yet, log once and carry on.
- No text, logos or names baked into textures. No copyrighted designs. No real brands.

## Fixed rules from the story
- Always "gate", never "wormhole". Warm green means real life and nothing else. Cold green means hologram or archive. Interface colour is warm amber, with pale steel for secondary.
- Noah is the only humanoid and the only one who walks. Never a clear human face anywhere, except Noah's own (`concepts/noah/`).
- Atlas calls him "Commander". Atlas is cheerful, brisk and strictly professional. He must never hint that he senses a bond with Noah.
- **Mira is not mentioned anywhere** (Praj, 23 Dec 2026). The secret group is Lumen, and only Lumen is spoken of. One sealed Lumen cylinder stands on the shelf in Noah's room.
- Names, numbers and alien words are shown, not spoken.

## World space
- Metres. Y up. **-Z is the bow, +Z the stern, +X starboard, -X port.** The ship never moves; space moves around it.
- Everything walkable has its floor at y = 0 unless stated.
- One path module = one GLB + one JSON of markers, built in local space: the path enters at local (0,0,0), runs towards local +Z and leaves at local (0,0,L) with the same heading. Inside, the path may wind up to 1.3 m either side. Machinery fills roughly x -5..5, y -2.5..5. Nothing crosses z < 0 or z > L.

### The map
| id | route | world origin | yaw | L (m) |
|---|---|---|---|---|
| `glass_bridge` | bow room | (0,0,-8) | faces bow | 28 long, up to 15 wide |
| `approach` | spine, J1 to bridge, has the lift pad to the crown | (0,0,-8) | 0 | 6 |
| `crown` | observatory above the approach | (0,5.2,-5) | | room 6x6 |
| `node` J1 | junction | (0,0,0) | | 4x4 |
| `mind_archive` | spine | (0,0,2) | 0 | 22 |
| `fibre_arch` | spine | (0,0,24) | 0 | 22 |
| `node` J2 | junction | (0,0,48) | | 4x4 |
| `gyroscope` | spine | (0,0,50) | 0 | 14 |
| `switchgear` | spine | (0,0,64) | 0 | 14 |
| `magnetic_spine` | spine | (0,0,78) | 0 | 16 |
| `node` J3 | junction | (0,0,96) | | 4x4 |
| `reactor_shield` | stern of J3 | (0,0,98) | 0 | 8, ends at the bulkhead |
| `node` P1/P2/P3 | port corners | (-26,0,0) (-26,0,48) (-26,0,96) | | 4x4 |
| `cabin_passage` | port | (-26,0,2) | 0 | 14, cabin door on its port side |
| `cabin` | room | port of the passage, x -39..-27.75, z 2.6..15.4 | | about 11 deep and 12.8 along the hull, 3.4 to 4.2 high |
| `airlock` | port | (-26,0,16) | 0 | 14 |
| `lab_windows` | port | (-26,0,30) | 0 | 16 |
| `seed_vault` | port | (-26,0,50) | 0 | 16 |
| `grove` | port, the hollow | (-26,0,66) | 0 | 28, hollow about 30 wide, 18 tall |
| `node` S1/S2/S3 | starboard corners | (26,0,0) (26,0,48) (26,0,96) | | 4x4 |
| `waking_pod` | room off S1, bow side | (26,0,-2) | faces bow | about 5x5 |
| `fabrication` | starboard | (26,0,2) | 0 | 22 |
| `scrap_recovery` | starboard | (26,0,24) | 0 | 22 |
| `crawler_bay` | starboard | (26,0,50) | 0 | 14 |
| `hangar` | starboard | (26,0,64) | 0 | 16, big pane onto the launch bay |
| `heat_exchange` | starboard | (26,0,80) | 0 | 14 |
| `hull_bridge` | crossings J1-P1, J1-S1, J3-P3 | | ±90 | 22, glazed: space on the bow side, the Stacks on the other |
| `core_bridge` | crossings J2-P2, J2-S2 | | ±90 | 22, an open bridge across the Stacks |
| `stacks_p`, `stacks_s` (`stack_walk`) | through the forward hollows, crossing to crossing | (-13,0,2) and (13,0,46) | 0 and 180 | 44, dips 3 m in the middle |
| `gallery_p`, `gallery_s` (`gallery`) | viewing lounge off P2 and S2, outboard | (-28,0,48) and (28,0,48) | -90 and 90 | 8 |
| `fuel_tanks` | crossing J3-S3 | | 90 | 22, zigzag between tanks |

Outer sides of port and starboard modules carry windows (port: local -X, starboard: local +X). Not every module needs one; airlock, cabin passage, seed vault, scrap recovery, hangar and heat exchange do.

### Marker JSON (`assets/models/ark/<id>.json`), written by the kit
`{"id","length","markers":[{"name","pos":[x,y,z],"rot":[rx,ry,rz] degrees,"props":{}}]}`
- `lamp_*` floor lamp. `spot_*` props energy, range, angle, color. `omni_*` props energy, range, color.
- `probe_*` reflection probe, props size [x,y,z].
- `use_<name>` something Noah can use: stand spot and facing; props label. `view_<name>` camera position for a close-up station. `hand_<name>` where the hand rests. `screen_<name>` a display quad, props w,h.
- `way_*` crawler path points, props next [names], kind floor|wall|ceiling. `perch_*` crawler dock. `weld_*` weld points.
- `snd_*` sound emitter, props cue, db. `fx_*` effects, props kind steam|sparks|frost|drip|dust.
- Moving parts are separate objects in the GLB named `mv_<name>` with their pivot at the joint. Collision meshes end in `-colonly`.

## Code contracts
See `src/Core/Contracts.cs` and the autoloads in `src/`. Summary:
- `Game.I` (state, clock, saving), `Director.I` (scene flow), `Say.I` (captions and voice), `Sfx.I` (sound), `Hud.I` (prompt, objective, fades).
- `SpaceView` draws everything outside the hull. `Ark` builds the ship from the map. `ArkModule` is the base class for a module's behaviour; subclass in `src/Ship/Modules/<Name>.cs` with `[Module("gyroscope")]`.
- `Station` is the base class for anything that takes over the camera (jobs, listen, lab, survey, helm).

## Quality bar for models
1. **No bare boxes.** Every hard edge has a bevel with 2 or 3 segments and smooth weighted normals. Bevel faces carry the wear mask, so edges catch light and show bare metal.
2. **Break every flat area** larger than about 0.5 m: seams, insets, raised plates, bolts, vents, labels-without-words (amber dashes), handles, cable runs.
3. **Curves everywhere they belong:** pipes with bends and flanges, coils, domes, gimbals, cables that sag, hoses, turned parts.
4. **Three sizes of detail:** big machine silhouette, medium parts, small fasteners.
5. **Dark, with small warm pools of light.** Lamps low on the wall, spill on the floor, glints on edges. Black gaps are good; flat grey is bad.
6. 200k to 700k triangles per path module. Reuse meshes for repeats.

## Hand-in
Reply with: files made, how to run or view them, what is finished, what is rough, any changes you need to shared files. Under 250 words. Pictures speak: name the best preview images.

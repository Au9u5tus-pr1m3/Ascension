# ISOMETRIC_BRIEF.md: the Ark interior, new direction (16 Dec 2026)

For Astra. This replaces the top-down 2D plan for the Ark interior. Where it disagrees with `VISUAL_BRIEF.md` section 5, this file wins.

## 1. What changed

The Ark interior is **no longer top-down 2D.** It is an **isometric view**, and the rooms are **scaled up** so that each one fills a cinematic frame. Praj loves cinematography: every room should look like a still from a film.

## 2. Your freedom

**You decide what to build.** This brief does not say what a room contains, what it looks like, what materials, palette, props, mood or lighting it has, or how you make it (3D render, painted, hybrid, procedural). Praj wants to be surprised. Design every room your own way, and aim for **high-quality assets and high-quality lighting**.

You work from **the floor plan only**: `data/ark_layout.json` and `docs/Ark_floor_plan.png`. Do not open or imitate `docs/art-references/`, `docs/art-prompts/`, earlier screenshots or art, or the code-drawn look in `src/Game/Ark`.

## 3. The only binding rules

1. **The view is isometric:** a fixed camera at a constant angle. Not top-down, not a side cutaway. The exact angle and projection are your call, but document them (section 5).
2. **The floor plan's structure stays:** which rooms exist, how they connect, their order along the spine, the lifts and the tram. Sizes change (section 4). You do not edit `data/ark_layout.json`.
3. **Warm green means real life, and nothing else.** Cold green is for holograms and archive data. (`AGENTS.md` section 4.)
4. **Game state is never baked into the art.** Normal, night, red alert, damage and Grove life must be switchable, so deliver them as separate layers or maps.
5. **Quality bar:** every room should hold up as a 16:9 film still at 4K.
6. Original work only (`AGENTS.md` section 7).

## 4. Scale

Make the rooms big enough that **each important room fits one cinematic frame** at the game camera, so the player is a small figure inside a composed shot. Pick the scale factor yourself, uniform or per room. Write your choice and the reasoning in `docs/iso_scale.md` (factor, per-room frame size, how big a 1.8 m humanoid is in pixels). Claude updates the layout file after Praj approves it.

## 5. What the game needs from you

The format is yours. These are the facts the game code needs so a player can walk through your art, however you build it:

- **Walkable area** of every room, as polygons or a mask, in the same coordinates as the art.
- **Doors, lifts and the tram stop**: where they are in each room and what they connect to.
- **Things the player walks behind or in front of**: whatever method you choose, it must be possible to draw a figure between layers.
- **Switchable lighting** for the five states above.
- **The projection** (how a screen point maps to a floor point and back), the camera angle, and the **pixel height of a 1.8 m humanoid**, written in `visuals/INTERFACE.md`.
- **A preview scene** (`visuals/scenes/IsoDeckPreview.tscn`) where Praj can walk a placeholder figure through the deck and flip the five lighting states, to judge scale and lighting. Claude will build the real game camera and movement after Praj approves the look.
- **`art/MANIFEST.md`** and a screenshot of each room in `docs/shots/`.

## 6. Repo size

The repo does not use Git LFS yet. Keep **Deck 3 under about 150 MB** committed and each file under about 25 MB, using whatever formats you judge best (PNG or lossless/lossy WebP). If you need more, say so in HANDOFF and Praj will decide about LFS. Do not add LFS rules yourself. Keep large source files (renders, scene files) out of git for now.

## 7. Order of work

1. **Deck 3 (Science & Life), from scratch.** Commit, push to `main`, tag `handoff-002`, update HANDOFF, set the turn to Praj, and stop.
2. Praj pulls, tests and approves or sends fixes. Then one deck per turn with the same loop: Deck 1, Deck 2, Deck 4, then the keel level.
3. **Later, only when Praj says:** the same quality for the fleet, with an exterior hero shot of each ship class, and the Sol view with the Dyson swarm (`VISUAL_BRIEF.md` sections 3 and 4).

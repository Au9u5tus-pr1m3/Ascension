# AGENTS.md: rules for every agent in this repo

Read this at the start of every turn. It applies to Claude, Astra (GPT) and any other agent. The owner is Praj (Prajwal Augustine). His word beats this file.

## 1. The project in brief

**Ascension** is a Godot 4.8 (.NET, C#) PC game. Humanity reached Type II in machine bodies and killed all life on Earth. Lumen, a secret group, sends a fleet through Entropy Gates (placed along the Sun's path by humanity's far-future descendants, Our Ascendants) into an inverted twin universe to collect the pieces of life needed to rebuild a mind. The player commands the fleet from the Ark, whose ship-mind is Atlas.

v1 is a walkable top-down 2D Ark (4 decks, Among Us style), a 3D universe map with gate countdowns, dashboard panels, and the expedition / encounter / research loop. The v1 question is: **is the loop fun?**

## 2. Turn-taking: one agent at a time

Praj switches agents by hand. Only one agent works in the repo at once. `HANDOFF.md` says whose turn it is.

**Start of turn**
1. Read `HANDOFF.md`. If "Current turn" names the other agent, stop and tell Praj.
2. Pull, then check `git status` is clean and read `git log -5`.
3. Read the docs your task points to.

**End of turn**
1. Leave the project in a working state. Claude: build and tests pass. Astra: the project imports in Godot with no errors and `visuals/scenes/AssetGallery.tscn` loads. If you could not run something, say so in HANDOFF.
2. Commit with the prefix `[claude]` or `[astra]`, push, and tag `handoff-NNN` (next number).
3. Update `HANDOFF.md`: what changed, what the next agent needs, open questions. Set "Current turn" to the other agent, or to Praj if a decision is needed.
4. Tell Praj in one or two lines what to do next.

## 3. Who owns what

| Area | Owner | Paths |
|---|---|---|
| Game mechanics, systems, saves, data pipeline, tests | Claude | `src/` (`src/Core` rules, `src/Game` Godot code), `data/`, `tools/`, `tests/` |
| Graphics, models, visual scenes, shaders, VFX, UI skins | Astra | `art/`, `visuals/` |
| Shared (note changes in HANDOFF) | Either | `docs/`, `HANDOFF.md`, `AGENTS.md`, `.gitattributes`, `project.godot` |

- **The Ark is currently drawn in code** (`src/Game/Ark`, using Godot `_Draw`). Astra's art replaces that drawing. To make this possible, **Astra may edit only the drawing files** `src/Game/Ark/ArkGfx.cs`, `ArkPropArt.cs` and the drawing parts of `ArkDeckView.cs`, to load textures from `art/` in place of code-drawn shapes. **Keep the code-drawn version as a fallback** when a texture is missing. Astra must not touch game logic (`ArkHub.cs`, `Actors.cs`, `ArkLive.cs`, `ArkOverlay.cs`, `OpeningSequence.cs`, anything in `src/Core`). If drawing and logic are tangled in a file, ask Claude in HANDOFF.
- **Existing folder names stay.** Do not move existing files.
- **A scene or resource has one owner: whoever owns its folder.** The other agent asks through HANDOFF instead of editing it.
- `data/ark_layout.json` is law. Astra reads it and draws to it, and never edits it. Claude changes it only when Praj asks.
- Astra never changes game numbers, balance, rules or save formats. Claude never changes art direction in `docs/VISUAL_BRIEF.md` without Praj.
- Gameplay code talks to visuals only through `visuals/INTERFACE.md`.

## 4. Canon essentials (do not break these)

- Say **"Entropy Gate"** or **"gate"**, never "wormhole" (except in real-physics docs). "Janus" is retired.
- **Gates** are at least 1,000 km wide, built as frames (all the exotic matter in a rim and struts around the opening). Ships cross one at a time, at a crawl. A gate inverts everything that crosses it.
- **Crews are synthetic minds.** No food, air or water. The player is the only humanoid aboard. Other crew are machine bodies, none humanoid.
- **Earth is lifeless**: a planet-wide city. No oceans, forests or green on it.
- **Colour rule:** cold green means hologram or archive data. **Warm green means real life, and nothing else.** Never use warm green as decoration.
- The player names the fleet. The Ark is called **Atlas**. Never bake a fleet name into a texture.
- Ships do not show weapons. Whether Wardens are armed is an open story question.
- Lore wins from `docs/lore/` if that folder exists; if the docs disagree, ask Praj.

## 5. Git rules

- Work on `main` in small commits. Never force-push. Never rewrite history. Never delete the other agent's files.
- If something of the other agent's is broken, say so in HANDOFF. Do not silently rewrite it. One-line fixes that break the build are the exception: fix it and note it.
- Do not commit `.godot/`, temp files, keys or secrets. Do commit `.import` and `.uid` files.
- Large binaries go through Git LFS (see `docs/ASSET_SPEC.md`).

## 6. Godot rules

- Godot 4.8 .NET. Game code is C#.
- Do not rename or move a file another file references. If you must, fix every reference and say so in HANDOFF.
- Keep the project opening cleanly: no missing-resource errors, no orphaned UIDs.

## 7. When unsure

- **Design or canon question:** do not invent the answer. Write it in HANDOFF under "Questions for Praj" with a recommended option, and carry on with the parts that do not depend on it.
- **Credit and licences:** everything must be original or licensed for commercial use. Record any third-party source in `art/CREDITS.md`. No NASA logos.
- **No franchise designs.** "Star Wars level" and "Star Trek level" mean production quality, not their ships or silhouettes.
- **Ark interior: floor plan only (Praj's decision, 16 Dec 2026).** For the Ark interior, Astra works from `data/ark_layout.json` and `docs/Ark_floor_plan.png` and nothing else. **Do not open or copy `docs/art-references/`, `docs/art-prompts/`, `docs/shots/` from earlier attempts, or the code-drawn look in `src/Game/Ark`.** The look is Astra's own design.

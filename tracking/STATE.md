# STATE

**Build:** the first expedition, second build, by Claude, on `claude/first-expedition`. Praj played the first build on 23 Dec 2026 for 47 minutes and sent it back with a list (`REVIEW.md`); this one answers the list. The game is in `game/Ascension/`. Plan: `docs/build/PLAN.md` and `PASS2.md`. Design: `docs/design/blueprint-first-expedition.md`. Astra's version is untouched on `main` and `codex/helios-first-light`.

**On Praj's PC:** `D:\Claude\Games\Ascension\Claude Build\Play Ascension.bat` starts it. @@WHERE@@

## In the build
- Title, settings, saving and carrying on, pause. Starting again asks first and keeps a spare copy of the old save (`save_before.json`).
- Prologue as a 3D film (2 min 13 s): Earth at Astra's angle, calm cameras, people with real motion capture.
- Waking in the pod, the walk to the glass bridge, the moving chair, the lift and the ear in the crown, choosing the gate and the burn, launch on side jets.
- **Noah himself:** his whole body from Praj's three pictures, seen from his own eyes, in the chair, in bed, in the lift, and over the shoulder on **C**.
- **The whole ship on foot:** 24 stops on one map with a door at every opening, two new paths through the Stacks, two viewing lounges, Noah's room as a penthouse, crawlers on floors, walls and ceilings that come and go by ports of their own, a small map always on screen.
- Six jobs by hand: switchgear, gyroscope, fibre arch before bed; hangar, airlock, heat exchange later.
- **Sleep:** 132 days in one go, woken just before braking.
- Braking, Gate 4, the jump, a new solar system that shows itself.
- **The survey from a table in the lab:** four lenses, five places to fill, storms that move, craft set down by hand and seen leaving, calls from the ground, the bench, fuel and materials.
- **Going down yourself:** hangar, lander, fire, cloud, a coast to walk about 500 m, weather coming in, and back.
- The recall, the crossing home, the Grove.
- @@LINES@@ written lines, shown as captions. A recording dropped into a `voice` folder beside the game plays at once (`docs/story/05_first_expedition_lines.md`).

## How it has been tested
**Only by scripts, never by a person.** Nobody has heard the sound or felt the controls of this build.
@@TESTS@@

## Known to be rough or missing
@@ROUGH@@
- Not built: contact and understanding a civilisation, sleeves, war, gates after Gate 4, a second expedition, the ending. No voices yet.

## Worth knowing
- **Load files with `Keep.Load`, never `GD.Load`.** C# once cleaned up a loaded scene on its own thread while the ship was using its parts.
- `reflection_atlas/reflection_count` is 72: more than 40 probes visited crashed the engine.
- A stop out of sight is switched off, floor and all, unless `DisableMode` is KeepActive.
- Drive C on Praj's PC is nearly full (see the handover).

## Questions for Praj
1. What comes next: more places to walk on, contact with a first civilisation, voices, or polish?
2. May Claude delete its own 291 MB of test files in `C:\Users\prajw\AppData\Roaming\Ascension`? His own saves are on D and are not touched by that.

# STATE

**Build:** the first expedition, by Claude, on `claude/first-expedition`. Praj approved it on 23 Dec 2026 at 01:39; built overnight. The game is in `game/Ascension/`. Plan: `docs/build/PLAN.md`. Design: `docs/design/blueprint-first-expedition.md`. Astra's version is untouched on `main` and `codex/helios-first-light`.

**On Praj's PC:** `D:\Claude\Games\Ascension\Claude Build\Play Ascension.bat` starts it. The game is in `Claude Build\Ascension\`, saves and shader cache in `Claude Build\Saves\`.

## In the build
- Title, settings, saving and carrying on, pause.
- Prologue as a 3D film (2 min 13 s), with captions, pause and skip.
- Waking in the pod, the walk to the glass bridge, the moving chair, the ear in the crown, choosing the gate and the burn, launch, the cruise, time speed, sleep.
- The whole ship on foot: 20 stops on one map, 38 crawlers, the sled, the optional view from outside.
- Six jobs by hand: switchgear, gyroscope, fibre arch, hangar, airlock, heat exchange.
- Braking, Gate 4, the crossing, arrival, the survey of a generated system with landings and the lab, the recall, the crossing home, and the Grove.
- 261 written lines, shown as captions. A recording dropped into a `voice` folder beside the game plays at once (`docs/story/05_first_expedition_lines.md`).

## How it has been tested
Only by scripts, never by a person.
- The exported game on the PC, title to end, with the whole prologue and every job worked by a made-up mouse that cannot leave the picture: three clean runs, the last one at 07:52 on the build that is there now.
- 25 new games in a row, and 16 openings of a save from a cold start, without a fault.
- Started exactly as a player starts it: full screen, 1920x1080, High. 105 frames a second on the title, 62 in the pod.
- About a dozen full runs without pictures, all clean. Every save opens again. Prologue keys, map, sled to every stop, outside view, pause and settings checked.
- At 1080p on the RTX 4060 Laptop, High: about 64 to 75 frames a second in the worst places, about 100 on the bridge.

## Known to be rough or missing
- **It froze once while starting** (07:25), in about 30 starts of the finished game, and could not be made to do it again. The cause is not known. Windows had little memory left to give that night (25 of 27 GB promised, and no room on drive C to grow), which may be why. If it happens, the game leaves a note in `frozen.log` in its save folder.
- **Nobody has heard the sound or felt the controls.** Loudness was measured, not listened to. A controller has never been tried.
- Crawlers sometimes pass through scenery.
- The hull and prows have less detail than the inside. The view from the hull crossings is very dark.
- Prologue: people are smooth and simple, one arm crosses the picture at 0:18, the hall at 1:22 is dark.
- No voices yet. Mira's recordings are locked, as the story asks.
- Not built: contact and understanding a civilisation, sleeves, war, gates after Gate 4, a second expedition, the ending.

## Fixed late, worth knowing
- The game closed without a word about once in ten times after the prologue: C# was cleaning up a loaded scene on its own thread while the ship was using its parts. `src/Keep.cs` keeps every loaded file, and `Director` lets the old scene be cleaned away before loading the next. **Load files with `Keep.Load`, never `GD.Load`.**
- More than 40 reflection probes visited crashed the engine: `reflection_atlas/reflection_count` is 72.
- The bridge turned white after several loads: the mirror floor is kept out of the probes.
- Drive C on Praj's PC filled up during the night (see the handover).

## Questions for Praj
1. Does the prologue keep to your "no faces, no hands" rule closely enough?
2. Are the jobs the right length and difficulty?
3. What comes next: voices, contact with a first civilisation, or polish?

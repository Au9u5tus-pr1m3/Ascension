# STATE

**Build:** the first expedition, third build, by Claude, on `claude/first-expedition`. Praj's own words and what became of each: `REVIEW.md`. The game is in `game/Ascension/`. Plan: `docs/build/PLAN.md`, `PASS2.md`, `PASS3.md`. Design: `docs/design/blueprint-first-expedition.md`. Astra's version is untouched on `main` and `codex/helios-first-light`.

**On Praj's PC since 24 Dec 2026, 00:23:** `D:\Claude\Games\Ascension\Claude Build\Play Ascension.bat` starts it, from the folder `Ascension_v3` there. The first and second build are still in `Ascension` and `Ascension_v2`. Saves are in `Saves`, kept.

## New in the third build
- **Noah after Praj's turnaround picture** (21:03): a man of muscle fibre, warm grey-brown, with thin glowing lines in the grooves, wide back and shoulders, ridged skull, amber eyes. The same body in the pod, at every job, in the chair, in bed, on the ground and over the shoulder on **C**. `docs/build/NOAH_LOOK.md`.
- **Memory:** the game asks Windows for about 5.6 GB instead of 8 to 10, and holds about 2.5 GB instead of 5. The second build most likely stopped on Praj's PC because of this, while Claude's own tests ran beside it.
- **He can walk on all three worlds with ground:** the coast, the ice moon under the living world, the ember world on the edge of night. Tips that vanish once he has done a thing, names on what he sees, and Atlas explains each thing once.
- **His hands hold what he works:** wheels, levers, isolators and fibres are gripped at the right place, and he leans in to them. The heat exchange has a new board, five copper loops with a wheel each.
- **The pod:** he may leave it after about 37 seconds of talk instead of 110; the rest of the talk walks along with him. Space goes on to the next line there and in bed. What Lumen left him is told in his room, where it stands.
- **Nothing ends in the air:** loose pipes run into their walls, black slots are filled, blank boxes have become machines.
- **Planting in the Grove:** he carries a small vial with a living light in it, sets it into the soil, the light runs under the ground to the middle, and what he brought comes up there before his eyes.
- **Frames:** every stop costs 14.5 ms or less at 2560x1440 on High (it was up to 18.6), so 69 frames a second or more.
- Launch burn 44 seconds instead of 62. The survey table has its sounds. Clouds drift with the globe. Robots weld outside on the hull. Doors, steps, launch and landing are quieter.

## In the build
- Title, settings, saving and carrying on, pause. Starting again asks first and keeps a spare copy of the old save (`save_before.json`).
- Prologue as a 3D film (2 min 13 s): Earth at Astra's angle, calm cameras, people with real motion capture.
- Waking in the pod, the walk to the glass bridge, the moving chair, the lift and the ear in the crown, choosing the gate and the burn, launch on side jets.
- **Noah himself:** his whole body, seen from his own eyes, in the chair, in bed, in the lift, and over the shoulder on **C**.
- **The whole ship on foot:** 24 stops on one map with a door at every opening, two paths through the Stacks, two viewing lounges, Noah's room as a penthouse, crawlers on floors, walls and ceilings that come and go by ports of their own, a few outside on the hull, a small map always on screen.
- Six jobs by hand: switchgear, gyroscope, fibre arch before bed; hangar, airlock, heat exchange later.
- **Sleep:** 132 days in one go, woken just before braking.
- Braking, Gate 4, the jump, a new solar system that shows itself.
- **The survey from a table in the lab:** four lenses, five places to fill, storms that move, craft set down by hand and seen leaving, calls from the ground, the bench, fuel and materials.
- **Going down yourself:** hangar, lander, fire or ice on the glass, a site of about 500 m to walk, weather coming in, and back (`docs/mechanics/landing.md`).
- The recall, the crossing home, the Grove.
- 545 written lines, shown as captions. A recording dropped into a `voice` folder beside the game plays at once (`docs/story/05_first_expedition_lines.md`).

## How it has been tested
**By a person: Praj himself, once, 24 Dec, 00:51 to 01:37.** His save and the game's log show how far he came, not how it felt; his own verdict is still to come. From the title to the pod, the walk, the crown, the chair, the launch, all three jobs, one sleep, the gate, eleven minutes on the coast of the living world, eight samples brought up, the lab, and on to the ember world. It closed normally: no stop, no fault that a player would notice. He has not been home yet, so the crossing back and the Grove have only been played by scripts.

**By scripts:**
- **The finished game, as exported, on Praj's PC, 23 Dec, 23:35 to 24 Dec, 00:25:**
  - from waking to the airlock job and from there to the end of the expedition, by keys and mouse from a script: played through, stuck nowhere, no fault;
  - from the title through the whole film to the pod;
  - down to the coast, the ice moon and the ember world and back to the hangar each time;
  - a copy of Praj's own save (second build, on the first walk) opens and goes on to the way home;
  - the start file in three cases (another build before, a normal end before, a cut-off session before).
- The same code from the project folder: the coast with pictures (23:22), every prompt in the ship (23 work, 0 problems), Waking to Free without a picture (956 m, stuck 0 times).
- **Random keys:** a script pressed anything at any time for two to seven minutes of game time at each of twelve stages, 32 runs, and could always walk on afterwards.
- Frame times: `--perf 1` at every stop, 2560x1440, High.
- Memory: 5.1 to 6.5 GB asked for (of which 2 to 3 GB lie on the graphics card), about 2.5 GB in main memory. On that evening other programs on Praj's PC had taken 30 of the 40 GB that Windows can promise, so the second build's 10 GB did not fit beside them.
- With the shipped caches: the film begins at once after Begin, and the pod follows the film without a stop.
- Sound: measured only.

## Known to be rough or missing
- Seen only as a model, never in the finished picture: the Grove's hand rails. Never seen at all: the words when he chooses the burn, the lab table asleep before the jump, his hand at the shutters.
- Noah: the fibres on his back are stronger than in Praj's picture; the lander's seat and the lift rail have not been looked at with the new body.
- Walking fast from the bridge to the hangar, single frames of up to 50 ms were seen; not clear yet whether the game or something else on the PC.
- The first ride down to a world cannot be skipped.
- "Save and quit" while he is down on a world leaves that craft marked as away.
- In the prologue the people's fingers do not move. Praj will redo the prologue later.
- A controller has never been tried through the whole game.
- In the third build one press of Space at the gyroscope ends the job at its worst, 10%. That happened to Praj; he most likely wanted to skip Atlas's line. **Fixed in the source for the next build:** Space has to be held, and the weights follow a quick hand. Fixed there too: a missing sign in the lab when a sample goes into a cradle.
- Not built: contact and understanding a civilisation, sleeves, war, gates after Gate 4, a second expedition, the ending. No voices yet.

## Worth knowing
- **Load files with `Keep.Load`, never `GD.Load`.** C# once cleaned up a loaded scene on its own thread while the ship was using its parts.
- **Parts with numbers of their own** (heat, frost, lamp level) share one table in the engine. It held 4,096; the ship has more, and what came last read the numbers of others: that made the whole ground of the ember world white. `rendering/limits/global_shader_variables/buffer_size` is 131072 now.
- **The engine keeps a taken-apart copy of every surface program in memory.** `src/Slim.cs` and `art/slim_cache.py` empty what makes it do so, 3 GB. A new kind of light (light maps, voxel light, SDF light) needs `Never` in there changed.
- `reflection_atlas/reflection_count` is 72: more than 40 probes visited crashed the engine.
- A stop out of sight is switched off, floor and all, unless `DisableMode` is KeepActive.
- Tests on Praj's PC stop by themselves when he starts the game (`Shot.Playing`). Since 23:45 they also leave his mouse, keyboard, screen and speakers alone (`Pointer`, `Shot.Aside`): the whole game asks `Pointer.Mode`, never `Input.MouseMode`.
- Drive C on Praj's PC is nearly full (see the handover).

## Questions for Praj
1. What comes next: more places to walk on, contact with a first civilisation, voices, or polish?

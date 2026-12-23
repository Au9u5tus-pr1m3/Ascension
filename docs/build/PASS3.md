# Third pass: what Praj gets after the second build

Owner: Claude (lead). Written 23 Dec 2026, 19:00. The second build went to Praj at 18:43 (`D:\Claude\Games\Ascension\Claude Build\Ascension_v2`, started by `Play Ascension.bat`). Everything on his list in `tracking/REVIEW.md` was answered in it. This pass makes it better while he plays, so that the next build is ready when his next list comes.

**Read first:** `tracking/REVIEW.md` (his words), `PASS2.md` (rules, still in force), `PLAN.md`, `PC_REVIEW.md` (how to run on his PC), `MODULES.md`. The tree is open: work in `/home/claude/ascension/game/Ascension`.

## Rules that cost us time today
- **One graphics card.** `gpu_on.sh NAME [seconds]`, go on only when it says LOCKED. Before every `run_project` and `stop_project` look with `/home/claude/tools/mine.sh NAME` that it still says MINE: a lock runs out, and a stop then kills somebody else's run. `/home/claude/tools/gpu_keep.sh NAME SECONDS` holds on to it longer. Give it back at once when a run is over. Runs under two minutes, please.
- **No new copies of the project on his PC** (each is over 1 GB and drive D is filling up). Use the names below; their folders exist.
- Drive C on his PC is nearly full: nothing goes there. Never touch `Claude Build\Saves` or `Claude Build\Ascension`, `Ascension_v2`. Never delete anything on his PC. Start programs there only through the godot connector.
- A `//` comment in front of code on the same line has broken two files. `/home/claude/tools/shaders.sh` compiles every shader in the game in 20 seconds: run it after you touch one.
- Quick checks here, without a picture: `export HERE_DIR=/home/claude/x<NAME>` (own copy: `cp -al /home/claude/xlead/proj` is NOT safe, make it with `mkdir -p $HERE_DIR && cp -r /home/claude/xlead/proj $HERE_DIR/`), then `lead_import.sh`, then `here.sh headless 400 --scene scenes/ark.tscn --stage Waking --hands 1 --caps 0 --play 1 --max 380`. It must end with "PLAYED THROUGH to Free, stuck 0 times".
- Never hand in something that does not pass that run. Never call something tested by a person when a script played it.
- Files over 95 MB cannot be pushed.

## Who does what
| Name | Folder on the PC | Job |
|---|---|---|
| `noah` | project_noah | His face and skin up close, then what was not checked with key C |
| `land` | project_land | The ice moon and the ember world on foot, from table to table |
| `speed` | project_shell (use NAME `shell` for the tools) | Smoothness: below |
| `ear` | project_moving (use NAME `moving`) | Sound at the table and overall, crawlers outside: below |
| `eye` | project_stacks (use NAME `stacks`) | Plays it as Praj would and says what he will say: below |

### `speed`
Praj's screen is 2560x1440 at 60 Hz, his card an RTX 4060 Laptop. On High a frame costs 9 to 18 ms there. **Goal: 14.5 ms or less at every stop, looking every way, with crawlers and Noah in the picture, and no single frame over 40 ms while he walks from the bridge to the hangar and back.** Nothing may look worse in a side-by-side picture.
Where it is dear now (gpu ms, 1440p): cabin_passage 18.6, seed_vault 18.1, hangar 18.2, approach 17.9, crawler_bay 17.8, J1 17.6, heat_exchange 17.5, scrap_recovery 17.5, glass_bridge 16.6. All shadows together cost 4 to 6 ms; triangles run up to 20 million a frame because every small lamp draws whole stops again. Things worth trying: `ShadowCasterMask` (done for the cabin, saved a third), casters without fine detail, shadow distance and update of far lamps, one mesh drawn once for several lamps, mesh LOD in shadows, hull crossings (10 million triangles), what `Exterior`, `Outside` and the Stacks draw while nobody can see them.
Measure with `--perf 1` (`src/Test/PerfTour.cs`; a table per stop, then what each effect costs) and `scenes/test_shell.tscn --shell walk|cost`. His PC may be doing other things: measure twice, compare within one run.
Then the start: with a cold cache the film takes 26 s to begin and the ship 43 s. The build ships its cache (`warm`), so he does not see that, but anybody else would. See if the pipelines can be built while the title is on the screen.

### `ear`
1. The survey table is nearly silent. It needs: `jar_fill` (a glass filling with something alive, once, soft), `table_hum` (very low, only while the table is awake), `ring_swing` (brass ring and the little star on its arm), the scout's hum while its light is flown, a craft leaving past the window, its landing on the globe (a tick, not a boom), a card opening. The hooks are in `src/Stations/Survey` (grep the names). **Nothing that repeats so that he could notice it:** he hated a sound that repeated at the survey.
2. Measure the whole ship where he stands: `src/Test/EarTest.cs` (`--ear a,b,c --secs 16`, real speed, no `--fixed-fps`), then `python3 /home/claude/tools/ears.py FOLDER out.png`. Look for hiss, whistles, loops shorter than a minute, places that are dead silent, steps between two places. Do the same during launch, the jump, the survey and a landing.
3. Two to four crawlers outside on the hull, small and far, seen from the bridge, the lab windows and the viewing rooms, walking or welding. No sound: there is no air. `moving`'s work is in `src/Ship/Crawler*.cs`, `art/ext_*.py`, `art/crawl_*.py`, `docs/build/MODULES.md`.
4. Crawlers in the Stacks are too bright in the haze (`stacks_haze.gdshaderinc`).

### `eye`
You have built nothing here, which is the point. Read Praj's list, then go through the game as he would and judge it as strictly as he does. He plays for looks and feel: AAA, no boxy things, nothing cut off, nothing that stretches, floats or passes through a wall, nothing confusing.
Make pictures at 1920x1080 from where a player stands, at every stop, both ways, through every door and window, at every job, in the chair, in bed, in the lift, with key C, at the survey table, on the coast. `src/Test/Playthrough.cs`, `ChairTest`, `BedTest`, `UseTest`, `LandTrip`, `SurveyShip` and `scenes/view_module.tscn` do most of the driving. Watch things that move as a row of pictures (12 a second), not one still: hands, doors, lift, body, crawlers.
Write what you find to `tracking/EYE.md` as a table: where, what he would say, how bad (1 stops him, 2 he will mention it, 3 only we see it), picture. Then fix every 1 and 2 that is small, in anybody's file, and tell me about those that are big. Send me the list early, after the first half hour, then keep going.

## Hand-in
Files, how to look at it, what is finished, what is rough. Under 200 words. Send a picture early.

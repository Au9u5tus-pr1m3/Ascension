# Building a stop on the ship

**Read first:** `PLAN.md` (all of it), `PC_REVIEW.md`, then `game/Ascension/art/kit.py`, `art/dress.py` and the finished example `art/mod_gyroscope.py`. Its result is `/home/claude/review/g.jpg`: that is the quality to match or beat. The surface table is in `src/Mats.cs`.

**What Praj asked for:** the Ark is a thinking ship that never needed people. A narrow path has been carved through it for one humanoid. Dark, warm low lamps, heavy worn machinery close on both sides, small work bays set into it, windows here and there. "Very good graphics, I don't want boxy shit." The concept picture for each stop is in `/home/claude/ref/<id>.jpg`. Keep its idea, mood, light and materials, and make it a real place you can walk through.

**How**
- One script per stop: `art/mod_<id>.py`, run with `$BPY art/mod_<id>.py` (a few seconds). It writes `assets/models/ark/<id>.glb` and `.json`.
- `Route` gives the winding path, floor, kick walls, housings, pipes, frames and lamps. Use `keepout(side, s0, s1, y0, y1)` where your hero machine stands, and build that machine by hand from the kit. **The hero machine is what people will remember**: spend most of your effort there, with real mechanical logic (what turns, what holds it, what feeds it, how it is serviced).
- The path must start at (0,0) and end at (0,L), straight for the first and last 0.6 m. Keep x within 1.3 m. Clear width 1.45 m, clear height 2.05 m. Nothing pokes into it.
- Seal the shell: from any point on the path no gap may show open space, except through real windows. Put `dark` or `black` plates behind and above everything (see the end of the example). The neighbours' ends must meet: at z = 0 and z = L stay inside x -5.5..5.5, y -2.5..5.
- Things that move are parts named `mv_<name>` with the right pivot, parented where they ride on each other. **Every stop needs at least two moving things.**
- Light: 3 to 5 floor lamps, plus 1 to 3 soft `spot_` lights from a visible fitting that shape the hero machine. Noah carries a soft chest lamp, so near things are readable. Hold contrast: pools of warm light, black gaps, glints.
- One `probe_` per stop (size about the whole stop). Without it metal looks dead.
- Markers for behaviour: `use_*`, `view_*`, `hand_*`, `screen_*`, `way_*`, `weld_*`, `perch_*`, `snd_*` (cue names are in PLAN.md's sound brief: hum_archive, hum_fibre, hum_gyro, hum_switchgear, hum_coil, hum_reactor, hum_heat, hum_tanks, hum_shredder, hum_fab, hum_crawler_bay, hum_vault, hum_hangar, hum_lab), `fx_*`. Add at least 6 `way_*` crawler points per stop on floor edges, walls or ceiling, linked with `next`.
- 200k to 700k triangles. The kit prints the count.
- New kit pieces you invent go in your own file `art/parts_<you>.py`, not in `kit.py`.
- **Behaviour class:** `src/Ship/Modules/<Name>.cs`, `[Module("<id>")] public partial class <Name> : ArkModule`, overriding `Built()` and `_Process`. Turn the rings, breathe the pistons, flicker the readers. Cheap maths only. If the stop has a job, leave `public` hooks for it as your brief says.
- Look at it on the graphics card, compare with the concept picture side by side, and improve it at least three times. Ask: does it read at a glance? Is anything a plain box? Is there detail at three sizes? Do the edges glint? Would you stop walking to look at it?

## After you build a stop or write a shader: what keeps it quick
- **A light shape for its shadows.** `python3 art/casters.py` (from `game/Ascension`, a second or two each, only what is older than its model) writes `assets/models/casters/`. Lamps draw whatever stands in their light again in every frame somebody moves there; with the light shapes that is a fifth of the triangles. A new model has to be added to `FILES` at the top. If it is forgotten, nothing looks wrong: the game prints a `[casters]` line and draws the shadows from the model itself.
- **A window.** If daylight can fall in, name the side in `src/Ship/Daylight.cs` (`Panes`, or `Glass` for a room with glass on many sides). A stop with a window that is missing there stays without sunlight.
- **A shader that lays a picture on a thing from three sides** takes it with `tri()` from `shaders/three.gdshaderinc`, which leaves out the looks that count for nothing.
- **Numbers of its own.** Every part whose shader has an `instance uniform` (metal, glow, glass, the robots) takes 16 places in one table on the card, and the `global uniform`s of the land lie in the same table. There is room for 8192 parts (`buffer_size` in `project.godot`); on the trip down to a world 4511 were in use on 23 Dec 2026. When it is full, whatever comes last gets nothing: that is how the ground of the ember world once burned white. `--mem 2 --blocks 4` writes the count into `captures/mem.log`.
- **What casts no shadow** gets no second shape for one: `Casters.Give` takes the engine's own away (340 MB on the card). If you switch a shadow on later, it is drawn from the full shape.
- **A new shader or a new kind of model:** nothing to do for a shipped build, its caches are made by playing (`docs/build/RELEASE.md`). `src/Early.cs`, which builds the card's programs beside the title and the film on a PC that has never run the game, is asleep: nobody has proven it on a cold start yet. `--pipes 1` (with `headless.py`, half a minute) writes its list `assets/warm.json` and so wakes it; the list in the tree is empty, so it does nothing.
- **What does it cost?** `src/Test/PerfTour.cs` (its options stand at the top). `--perf 3 --at STOP:0.5:0 --tries old,-lampsh,-sun` compares inside one run; add `--ab 1` for pictures of each and how far they are apart.

## After you build a stop: finish what ends in the air
`$BPY art/pipe_ends.py art/mod_X.py` (a few seconds; `--look` only lists). It runs the script of the stop, looks at it from the path as he does, and writes `assets/models/ark/<id>_ends.glb`, which `ArkModule.Ends()` hangs into the stop: every pipe that stops in the air goes on into the nearest wall, cabinets with a bare side get a screwed cover, plain blocks get a face, and slots in a wall where nothing was built are filled. The stop's own model and its crawler ports are not touched. **Run it again after every change to the stop**, or the pieces stand where the pipes used to be. `art/bow_sill.py` does the same for the last frame of the glass bridge.

Three smaller finishers work the same way and must be run again when their model is rebuilt:
- `art/bow_sill.py` writes `glass_bridge_ends.glb`: the cross bar at the foot of the last frame of the glass bow.
- `art/grove_rails.py` writes `grove_ends.glb`: the hand rails in both narrow ways into the Grove, run through all frames and held at each.
- `art/lander_clean.py` changes `assets/models/land/lander.glb` itself: takes out the thin plate edges he would see through the window, and draws two rails on to the nose bar.

## After you build a stop: measure it for the crawlers
The crawlers walk on ways that are worked out beforehand from the real triangles of each stop, every footfall of them, and the ports they climb out of are real holes in the model. **A stop that is built again has no holes and its old ways no longer fit**, so this has to run once after the last change. Until it has, the game leaves that stop's ports out by itself, and robots there may touch things. It only looks at stops that have changed since it last ran, so it does no harm to run it too often.

**Anywhere** with Python, numpy, scipy and gcc, from `game/Ascension`: `python3 art/ext_crawl_fit.py --changed` (all stops together take about ten minutes on four cores; name stops to do only those). It writes `assets/models/props/crawler_ways.json`, drills the `.glb` files and notes the holes in their `.json`.

**On Praj's PC**, which is quicker than the container:
1. Your stop must be on the PC first: `python3 /home/claude/tools/pack.py`, send every zip it names, `python3 up2.py NAME` (see `PC_REVIEW.md`).
2. Send the tools: `/home/claude/tools/art2pc.sh crawl`, then `device_commit_files` (force) `/mnt/user-data/outputs/sync/art_crawl.zip` to `D:\Claude\Games\Ascension\Claude Build\sync\art_crawl.zip`. If `crawl_pc.py` is not in `Claude Build` yet, send `art/crawl_pc.py` there too.
3. `device_bash`, timeout_ms 178000: `cd "$HOME/mnt/Ascension/Claude Build"; python3 crawl_pc.py` **again and again until it says ALL MEASURED** (it does as many stops as fit into one call and remembers them). Or name the stops: `python3 crawl_pc.py gyroscope switchgear`.
4. `device_stage_files` `...\Claude Build\sync\crawl.zip`, then `python3 /home/claude/ascension/game/Ascension/art/crawl_home.py`. It says which stops it drilled here, and names as STALE any that somebody built again in the meantime: those go round once more from step 1.
5. Pack and send as usual.

What the table says: `places` (where a robot can stand, of how many tried), `routes`, `ports 2+0` (connected + holes that lead nowhere), `lanes` (metres for the carriers), `least air` (the closest any part of a robot comes to metal). A stop with fewer than 3 places gets no robots.

**The test** (a script plays, not a person): `src/Test/CrawlDay.cs` lives through hours of ship time without pictures and writes down every robot Noah could see; `art/crawl_day.py` holds every pose against every triangle, against other robots, lids, carriers and Noah.
`godot --headless --audio-driver Dummy --fixed-fps 15 --path . scenes/test_day.tscn -- --day 3600 --seed 1 --to /tmp/day.bin`, then `python3 art/crawl_day.py /tmp/day.bin --worst 20`. On 23 Dec: 4 frames of 54,878 touched anything (before this: 57,553 of 73,444).

**Outside** two of them work on the skin of the ship: on the prows while he is on the bridge, on the ledge under the lab's windows, on the walls of the well before a viewing room (`src/Ship/CrawlersOut.cs`; silent, sparks fly straight, they hold fast while the engines burn). Their lines come from `python3 art/ext_crawl_out.py` (eight seconds; `--look DIR` draws them): run it again after `ext_ark.py`, `mod_lab_windows.py` or `mod_gallery.py`. Pictures: `--scene scenes/ark.tscn --stage Free --outtour 1`.

## The outside of the ship, and what he sees of it from inside
The hull is one model (`art/ext_ark.py` writes `assets/models/ext/ark_hull.glb`); behind it stand the prows, the engines and the trench. Nothing of it was made to be seen from behind. So where he looks along the ship from a window, a finished piece stands instead of it:
- `art/ext_port.py` writes `ark_port.glb`, two parts: `lab` (deck, flank and two lit bulkheads before the lab's windows) and `cabin` (the hull between the prow and his room). `Exterior.Along()` hangs them in, and `Exterior.Look_()` shows the one that belongs to the stop he is in and takes the prows away while he is in the lab. **A new window needs the same question: what does he see to the left and right of it, and is any of it hollow?**
- `art/ext_bay.py` writes `ark_bay.glb`: the armoured housing of the launch bay on the starboard side, the lit throat through the hull and the outer leaves. The port side is a mirror of it that stays shut.
- The great door itself is one drawing for inside and outside, `art/parts_bay.py` (width, height, the zigzag, how far the leaves run). The same numbers stand at the top of `src/Ship/Modules/Hangar.cs`: change both.

**How the door works** (`Hangar.cs`): `BayDoor` is what it is asked for, `Opening` how long it takes (6.35 s: three pins first, then the leaves), `Warn` turns the two lamps. It is shut unless a craft passes. `Launch(1..4)` and `Arrive(1..4)` send a craft out and take one in; `Keep_()` plays them by itself when a crew leaves or comes home while he stands in the gallery. When he flies himself, `Landing.cs` sets `Hangar.Ride` (his craft stands on the rails, the cradles in the middle make room) and `Ark.Hold = "hangar"` (the ship counts him as being there, so the bay stays drawn and Atlas does not greet him in the wrong room); both are taken back in `finally`.

**Looking at a model without the game:** `$BPY docs/build/tools/peek.py OUT.jpg "x,y,z tx,ty,tz fov" -- file.glb` (needs embreex: `$BPY -m pip install embreex`) draws it in a second or two from any place. Faces seen from behind are red (`--cull` leaves them out, as the game does), `--hide part`, `--move part:dx,dy,dz`, several files with `file.glb@x,y,z[,yaw][,m]`. Most mistakes in the bay were found this way.

## When you give something a sound
- Once: `Sfx.I.At(cue, node, db, pitch, range)` in the world, `Sfx.I.Play(cue, db)` in his head. A loop that something drives: `Sfx.I.Led(...)` and `Set(level, pitch)` every frame. An opening that goes over into a loop: one file and `Sfx.I.On(cue, from, db, bus)`; two players in a row leave a gap. The air of a place: `Sfx.I.Air(cue)`. A player of your own: `Sfx.I.Endless(cue)`; never set `Loop` on what `Find` gives, that file is shared by everybody.
- A bus is turned down only by `Mix.Down(bus, why, db)`; 0 lets go. Anything else is overwritten by the settings.
- Name several takes `cue_1`, `cue_2` and so on: they are never the same twice running. A loop is a minute or longer, has nothing in it that he could wait for, and no steady note: noise that swells between 500 Hz and 3 kHz is wind, whatever it is meant to be.
- How loud, measured at his ear: a voice about -18 LUFS, engines -21, music -27 to -35, his steps and doors -30 to -33, things in his hands -34 to -40, the air of the ship -36 to -45.
- Listen by measuring: `python3 art/ears_files.py [names]` goes through the files; `--ears NAME --way P1,cabin_passage,...` drifts through the ship at real speed and `--ears NAME --secs 60` writes down whatever else is going on (`src/Test/EarWalk.cs`); `python3 art/ears_walk.py FOLDER NAME out.jpg` names steps, clicks, holes, whistles and draws it.

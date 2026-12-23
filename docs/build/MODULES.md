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

# Handover for the next Claude session (25 Dec 2026)

Read this first, then `CLAUDE.md`, `AGENTS.md`, `tracking/STATE.md` and `tracking/REVIEW.md`. A copy of this file is in the Ascension project on claude.ai as `claude/HANDOVER.md`.

## Where things stand
**Claude builds the game.** On 23 Dec 2026 Praj asked for the first expedition to be rebuilt from nothing; the first build was delivered that morning. He played 47 minutes of it, as far as the survey, and sent a long list. The second build answered that list (18:43 the same day). He played it from 21:05 to 21:13, through the film and the pod, and it stopped there. At 21:03 he sent a turnaround picture that decides how Noah looks. **The third build** has that Noah, half the memory, all three worlds on foot and a long list of repairs (`Claude Build\Ascension_v3` on his PC, started by `Play Ascension.bat`). His words and what became of each: `tracking/REVIEW.md`. The rules that came out of it: `docs/design/second-pass-decisions.md`. What is in it and how it was tested: `tracking/STATE.md`. Who built what: `docs/build/PASS2.md` and `PASS3.md`; how Noah was made: `docs/build/NOAH_LOOK.md`.

Branch `claude/first-expedition`, game in `game/Ascension/`. `main` and `codex/helios-first-light` hold Astra's version and stay untouched unless Praj says otherwise.

He played the third build on 24 Dec from 00:51 to 01:37, as far as the ember world, without a stop. At 01:50 he sent six pictures with "some fixes, rest I'll tell after I play the game fully tomorrow". **The fourth build** (`Ascension_v4`, the same `Play Ascension.bat`) answers all six and what a script found when it played the whole expedition, once with the camera behind him and once through his eyes. It lies on his PC since 05:14 that morning. `main` and Astra's branch are untouched.

He played the fourth build on 24 Dec from 16:56 to 17:10, a new expedition as far as the cruise, and wrote at 17:59 that the fibre job and the gyroscope do not work with a controller. **He plays with a PlayStation controller; nothing had ever been tried with one.** **The fifth build** (`Ascension_v5`, the same `Play Ascension.bat`, on his PC since 24 Dec, 20:19) is made for it from the film to the end: `docs/build/CONTROLLER.md` has the buttons, how each job goes, the rules for anything new and the tests. Only scripts have played it, with a made-up controller. His save stands at day 40 of the cruise, two of the three jobs done, the switchgear next.

On 25 Dec he asked for the prologue to be redone: silhouettes at the window, a white silhouette on the news, the narration like the tale of the three brothers, a shock cut to the desert Earth, and **the two Earths exactly as they were**. **The sixth build** (`Ascension_v6`, the same `Play Ascension.bat`, on his PC since 25 Dec) has the new film and nothing else that is new. The film also went to him as a video in the chat, with a sample of generated voices beside his own takes, because he had asked how good they are. How the film is made and how to change one scene of it: `docs/build/FILM.md`. He has said nothing about the fifth build yet, and nothing about the film.

**Next:** his word on the film, how the controller feels to him, and his word after playing it fully, go into `tracking/REVIEW.md` first; then fix what he names, then ask what comes next.

**Everything new has to pass with `--pad 1` as well as with the mouse.** `tools/padall.sh` runs all of it without a picture.

**He likes to look at Noah from behind (key C).** Look through every change that way too: `--behind 1 --shots 14` with the whole playthrough gives 150 pictures in six minutes, `sync/sheets.py` puts them on sheets. That is how a Noah without a head at the lab table was found.

## Working on the build
- `docs/build/PLAN.md` is the map of the project, `docs/build/MODULES.md` says how a stop of the ship is made (and that the crawlers' footing has to be measured again after a stop changes), `game/Ascension/data/cues.md` lists the sounds.
- **Load files with `Keep.Load`, never `GD.Load`** (see `src/Keep.cs` for why).
- Quick checks without a picture, each under a minute: run the project headless with
  - `-- --scene scenes/ark.tscn --stage Waking --play 1 --hands 1 --caps 0` plays the whole expedition by itself. Look for PROBLEM and STUCK in `captures/live.log`.
  - `-- --scene scenes/ark.tscn --stage Free --uses all --caps 0` goes to every prompt in the ship, presses E and comes out again.
  - `-- --saves Praj` with a save copied to `user://snap_Praj.json` opens it from the title.
  - `-- --scene scenes/ark.tscn --stage Cruise --clumsy 200 --seed 3 --caps 0` presses anything at any time for 200 seconds of game time, goes to things and uses them, and then wants to walk on. It says PROBLEM when the game no longer lets him. Every stage passes it with two seeds.
  - `--says 1` lists each line Atlas says with the place he is in; `--pace walk` lets the script walk instead of run, so that one sees which lines fit on the way.
- With pictures: `scenes/test_eye.tscn --views eye` works through a list of places, looks, walks, uses and films in `eye.txt` (`src/Test/EyeTour.cs` has the words at the top); `--play 1 --job all --shots 1.5 --speed 1` shows his hands at all six jobs. `--stage Cruise --chair 1` (sit, ride, stand, call the chair back), `--stage Cruise --bed 1` (lie down, sleep, wake, get up), `scenes/test_bow.tscn --views ...` (a list of camera places), `--perf 1` (what a frame costs at every stop).
- With a controller: `docs/build/CONTROLLER.md`, tests with `--pad 1` and `--padtour 1`; `scenes/test_survey_ship.tscn --stage Survey --pad 1 --down 0` is the survey in the whole ship.
- **Is he using the PC for something else?** `docs/build/tools/pc/project_probe` (copied to `Claude Build\project_probe`) looks for 20 seconds whether a controller is in use and writes "quiet" or "IN USE" into `probe.log`. A test with the graphics card stops by itself when he picks his up. Windows had promised 37 of its 40 GB while a test ran beside his own things that evening: run what is needed and no more.
- On the PC: `docs/build/PC_REVIEW.md`. Models, textures and compile checks run in the Linux shell there; the container is slow. `ex2.py "Folder"` in `Claude Build` exports the Windows game straight into that folder in about a minute.

- **A build without the engine:** the sixth was made in minutes without Godot: `Ascension.dll` compiled in the cloud workspace, the `.pck` made from the last one with `repack.py` (`docs/build/RELEASE.md`). Good for anything that needs no import. The Linux shell on his PC starts empty in every session: .NET, Godot and `~/w` have to be set up again before `up2.py` and `ex2.py` work.

## Things that cost hours, worth knowing
- **A stop that is culled stops running and has no floor** (`ProcessMode.Disabled` takes its colliders out unless `DisableMode` is KeepActive). Anything it had switched on for the whole ship stays on. `SpaceView.RoomTurn` goes back by itself every frame for that reason.
- **Where two places overlap, `Ark.Locate(p, keep)` must keep the one he is in**, or a room vanishes round him and he falls out of the world.
- **The engine frees a sound's old settings two frames after they change**, and the sound thread may still be reading them when frames are only a millisecond or two long. That ends the game without a word (seen once headless). Hence the cap of 200 frames a second in `Shot.cs`.
- `Sfx` shares sound files: never mark a shared file as looping; that was the wind Praj heard in the survey.
- One C# file saved half done stops everybody's compile. Build right after saving, with `tools/build.sh`: plain `dotnet build` leaves a file out when it was saved while another compile was running.
- **Parts of the ship with numbers of their own (heat, frost, lamp level) and the light and air of a landing site share one table in the engine.** When it is full, what comes last reads the numbers of others: the ground of the ember world burned white. It holds 8,192 now (`buffer_size` in `project.godot`), and the ship uses about 4,500.
- **Godot 4.8 keeps a taken-apart copy of every surface program in main memory, 3 GB in this game.** `src/Slim.cs` empties what makes it do so. The first start after a store was made lighter takes a minute, so a build has to ship a pipeline cache made from the light store (`RELEASE.md`).
- "Asked for" in Windows also counts what lies on the graphics card (about 2.9 GB here): look at "in use" and at the block list (`--mem 2 --blocks 9`).

- **`stop_project` stops whatever runs, whoever started it**, and a lock on the graphics card runs out. Look with `tools/mine.sh` first.
- **The first start of a build works out thousands of small programs for the graphics card:** 26 s of black before the film, 43 s before the pod. So a build ships them: play the exported game once with a fresh data folder (`--exe ../Ascension_vN/Ascension.exe --data ../test_vN`), film, ship, table, landing, then copy `shader_cache` and `vulkan` from there into `Ascension_vN/warm`. `Play Ascension.bat` puts them beside the saves. Check it with another fresh folder that holds only `warm`.
- The test launcher cuts its line at spaces: no spaces in a build's folder name. Test scenes are not in the exported game; tests that must run there hang on `scenes/ark.tscn` (`--trip 1` for a landing, `--perf 1`, `--saves`).
- Copying files by date (`cp -u`) leaves old ones behind; `tools/mirror.py` compares what is in them.

## The drives on Praj's PC
**Drive C** is nearly full. The Linux workspace of the Claude app keeps its disk there and never shrinks by itself: keep big work off that disk (about 1.5 GB is free inside it). The game started from `Play Ascension.bat` keeps everything on D.

**Drive D** had only 11 GB left on 24 Dec. With his permission all old test and working copies were deleted that night (52 GB free then, 44 GB on 25 Dec), so `Claude Build` now holds the builds (six since 25 Dec), `Play Ascension.bat`, `Saves`, since 25 Dec `Film` (the prologue as a video, its masters in `parts`), and one working copy, `project_lead` (and the small `project_probe`). Deleting there needs his Allow in the app (`device_request_delete_permission`), which lasts for one session. The folder `_to_delete` there (1.1 GB, 25 Dec) holds the old film's files and test folders of that day; he may throw it away. The folder `Ascension` in his `AppData\Roaming` (291 MB of old test files) cannot be opened from here; he was told how to delete it himself.

**After that clean-up:** the scripts for the PC are in `docs/build/tools/pc/` (send `up2.py`, `bl2.py`, `ex2.py`, `headless.py` and `slim_cache.py` to `Claude Build` before using them, and make the folder `sync` again). A helper that needs a project of its own copies `project_lead`. The scripts of the cloud workspace are in `docs/build/tools/`; they expect to lie in `/home/claude/tools`.

## How Praj likes to work
- Design questions go in the multiple-choice question box, a few at a time, recommended option first.
- He is usually on his phone: short replies, answer first.
- Image prompts as `.md` files with file names and aspect ratios; he generates them himself.
- Record his raw decisions in `docs/design/vision-space-view-and-contact.md` (repo) and the project doc of the same name, then fold them into `docs/mechanics/` and the phase files.
- **Standing instruction: remind him when a new idea contradicts an earlier ruling.** Since 23 Dec 2026 the game does not mention Mira at all, only Lumen; what becomes of her story is his to decide.

## Where the rules live
- `docs/mechanics/` is binding. Every rule has an ID (RUN, SPC, GAT, LIS, ARR, SUR, UND, HOM, TIM, SLP, ARK, SAV, UI, PLN, SPE, END, OPN, STO, CRW, THK). Phase files ask for a test per ID.
- `docs/mechanics/species_traits.md`: the trait lists (88 options), confirmed by Praj 17 Dec.
- `docs/story/`: scripts. `01_opening_draft.md` (draft 2.5), `02_mira_recordings_outline.md` (outline 2), `03_atlas_phrases.md` (draft 2), `voice_test_sheet.md`.
- `docs/design/example_expedition.md`: one run told as a story, an illustration only.
- `phases/`: 01 to 17. `docs/roadmap.md` has their status.

## Story canon in brief
(Background. Nothing about Mira may be spoken or shown in the game since 23 Dec 2026.)
Noah (fixed, voiced) and Mira, first names only. She said "I chose this" in 2052; he protested and was uploaded by force; she was told he died. She merged in 2060, searched 100,000 years for him, founded Lumen, found the gates 10,000 years ago and Noah 1,000 years ago, built the mission, and shelved herself 100 years ago. Her 48 recordings are in his quarters, one per Brain node. Atlas is their son, does not know and never learns; he calls Noah "Commander", then "Noah" after a few missions; chatty and joyful but strictly professional until late. No named crew. Ending: the gates close for good, minds move into biological brains, the long way to the tree world. Full version: `docs/lore/canon.md`.

## Decided on 17 Dec 2026
- **Voices:** typed text to speech on ElevenLabs, with audio tags in square brackets for emotion.
- **Atlas's speech about generated things** is built from recorded clips, each a full sentence or more, joined only at pauses (STO-16 to STO-19). Names, numbers and alien words are shown, never spoken.
- **Trait lists confirmed**, with main sense, lifespan, movement, diet, day or night, size, glow, tail, one mind, priests, empire, their makers, the dead, worship you, divided, just beginning, in decline, the last few, stone and story, fallen from a higher age.
- **Language:** sound is assumed; a signed language is worked out by the thinkers, who reach the minimum on their own; other kinds are undecided and not generated.
- **Sleeves (UND-81 to UND-90):** need samples, tissue and knowledge, each with a minimum, more is better, the list can grow. Tissue comes from taking one person who will not be missed. Never killed; sedated unless the player wakes them; a woken person can refuse and only helps after the player's decoding minimum; seen as voice and silhouette only; returned, with memory, only when the fleet leaves. Not possible at Type 1.5 or above. One-mind and huge species cannot be imitated.
- **Worlds (SPE-25 to SPE-28):** about 1,000 civilisation types made and tested in advance; planets and star systems still procedural; a type is placed only on a planet that fits; a different generated name each time; 20 to 30 hand-written special civilisations with their own voiced dialogue.

## Calendar, gates and navigation (17 Dec 2026)
Praj decided this in a different chat in the Ascension project. It is now in the repo and **folded into the rules**.
- Worked numbers: `docs/lore/sol_calendar_and_gate_schedule.md`. Rules: GAT-06 to GAT-09, GAT-12, GAT-22, TIM-06, TIM-07, TIM-14, SPC-06, SPC-21, SPC-24, SPC-43 to SPC-46, RUN-06. Phases 03 and 04 updated.
- Two clocks (Earth years, Sol date). Gates spaced and angled by the digits of pi. Three gates always open. The Waking is c. 202,060 with gates 4, 5 and 6 at 3, 43 and 163 years. Fleet at 1% of light speed, parked at Neptune. Point-and-plot navigation.
- Settled with Praj: Listen is done from home before choosing a gate; Noah was uploaded by force 2053 to 2055 and shelved 2061; Gate 4 teaches the recall safely; real numbers, compressed view.
- Not yet used: Mira noticing pi in the gate gaps and angles (for her recordings); the three "still open" items at the end of the lore file.
- The project's `lore/humanity-timeline.md` is stale: it still has the older story (Elias Varo, the player telling Atlas the truth). The vision doc and `docs/lore/canon.md` override it.

**Other chats can decide things this repo does not have.** At the start of a session, read `claude/HANDOVER.md` and the newest docs in the claude.ai project as well as this file, and copy anything new into the repo.

## Waiting on Praj
- Read `03_atlas_phrases.md` draft 2: does it sound like Atlas?
- Read `example_expedition.md`: is one expedition the right length and pace?
- Mira's 48 recordings: he wanted time to think about the outline before they are written in full.
- Who narrates the opening; when Atlas was born.
- Proposals not yet confirmed: END-15 (how the DNA and tissue work), the thinkers mechanic THK-04 to THK-08, `research_projects.md`, the node names in HOM-30, the limb effects in HOM-39, recording 39 being deliberately wrong.

## Still to write
- The special civilisations (`docs/story/04_special_civilisations.md`).
- Atlas's clips for planet features, and for the sleeve, the taking and the return.
- Atlas's story lines, Noah's memories, the ending scenes, Mira's recordings in full. Phases 14b and 15 stay DRAFT until then.
- The review pass: areas 2 to 9 of nine (space view and time; gates and Listen; arrival and Type II; Survey; Understand to war; home and the Brain; the Ark and UI; the ending). Only area 1 was done.
- A second copy of each script line with audio tags, starting with the voice test sheet.

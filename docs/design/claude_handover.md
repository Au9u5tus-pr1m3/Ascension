# Handover for the next Claude session (23 Dec 2026)

Read this first, then `CLAUDE.md`, `AGENTS.md`, `tracking/STATE.md` and `tracking/REVIEW.md`. A copy of this file is in the Ascension project on claude.ai as `claude/HANDOVER.md`.

## Where things stand
**Claude builds the game.** On 23 Dec 2026 Praj asked for the first expedition to be rebuilt from nothing; the first build was delivered that morning. He played 47 minutes of it, as far as the survey, and sent a long list. **The second build answers that list and went to him the same day at 18:43** (`Claude Build\Ascension_v2` on his PC, started by `Play Ascension.bat`). His words and what became of each: `tracking/REVIEW.md`. The rules that came out of it: `docs/design/second-pass-decisions.md`. What is in it and how it was tested: `tracking/STATE.md`. Who built what: `docs/build/PASS2.md`. **The third pass is under way** (`docs/build/PASS3.md`): Noah's face, ice moon and ember world on foot, frame times, sound, and a strict look through everything.

Branch `claude/first-expedition`, game in `game/Ascension/`. `main` and `codex/helios-first-light` hold Astra's version and stay untouched unless Praj says otherwise.

**Next:** his feedback on the second build goes into `tracking/REVIEW.md` first, then fix what he names, then ask what comes next.

## Working on the build
- `docs/build/PLAN.md` is the map of the project, `docs/build/MODULES.md` says how a stop of the ship is made (and that the crawlers' footing has to be measured again after a stop changes), `game/Ascension/data/cues.md` lists the sounds.
- **Load files with `Keep.Load`, never `GD.Load`** (see `src/Keep.cs` for why).
- Quick checks without a picture, each under a minute: run the project headless with
  - `-- --scene scenes/ark.tscn --stage Waking --play 1 --hands 1 --caps 0` plays the whole expedition by itself. Look for PROBLEM and STUCK in `captures/live.log`.
  - `-- --scene scenes/ark.tscn --stage Free --uses all --caps 0` goes to every prompt in the ship, presses E and comes out again.
  - `-- --saves Praj` with a save copied to `user://snap_Praj.json` opens it from the title.
- With pictures: `--stage Cruise --chair 1` (sit, ride, stand, call the chair back), `--stage Cruise --bed 1` (lie down, sleep, wake, get up), `scenes/test_bow.tscn --views ...` (a list of camera places), `--perf 1` (what a frame costs at every stop).
- On the PC: `docs/build/PC_REVIEW.md`. Models, textures and compile checks run in the Linux shell there; the container is slow. `ex2.py "Folder"` in `Claude Build` exports the Windows game straight into that folder in about a minute.

## Things that cost hours, worth knowing
- **A stop that is culled stops running and has no floor** (`ProcessMode.Disabled` takes its colliders out unless `DisableMode` is KeepActive). Anything it had switched on for the whole ship stays on. `SpaceView.RoomTurn` goes back by itself every frame for that reason.
- **Where two places overlap, `Ark.Locate(p, keep)` must keep the one he is in**, or a room vanishes round him and he falls out of the world.
- **The engine frees a sound's old settings two frames after they change**, and the sound thread may still be reading them when frames are only a millisecond or two long. That ends the game without a word (seen once headless). Hence the cap of 200 frames a second in `Shot.cs`.
- `Sfx` shares sound files: never mark a shared file as looping; that was the wind Praj heard in the survey.
- One C# file saved half done stops everybody's compile. Build right after saving.

- **`stop_project` stops whatever runs, whoever started it**, and a lock on the graphics card runs out. Look with `tools/mine.sh` first.
- **The first start of a build works out thousands of small programs for the graphics card:** 26 s of black before the film, 43 s before the pod. So a build ships them: play the exported game once with a fresh data folder (`--exe ../Ascension_vN/Ascension.exe --data ../test_vN`), film, ship, table, landing, then copy `shader_cache` and `vulkan` from there into `Ascension_vN/warm`. `Play Ascension.bat` puts them beside the saves. Check it with another fresh folder that holds only `warm`.
- The test launcher cuts its line at spaces: no spaces in a build's folder name. Test scenes are not in the exported game; tests that must run there hang on `scenes/ark.tscn` (`--trip 1` for a landing, `--perf 1`, `--saves`).
- Copying files by date (`cp -u`) leaves old ones behind; `tools/mirror.py` compares what is in them.

## Drive C on Praj's PC
It is nearly full. The Linux workspace of the Claude app keeps its disk there and never shrinks by itself: keep big work off that disk (about 1.5 GB is free inside it). The game started from `Play Ascension.bat` keeps everything on D. The `project_*` folders and `sync` in `Claude Build` are working copies (about 25 GB) that can go when nobody is building; ask Praj before deleting anything.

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

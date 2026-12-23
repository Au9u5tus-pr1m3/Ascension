# Handover for the next Claude session (23 Dec 2026)

Read this first, then `CLAUDE.md`, `AGENTS.md`, `tracking/STATE.md` and `tracking/REVIEW.md`. A copy of this file is in the Ascension project on claude.ai as `claude/HANDOVER.md`.

## Where things stand
**Claude builds the game now.** On 23 Dec 2026 Praj asked for the first expedition to be rebuilt from nothing, overnight, with the mechanics designed before Astra. Everything he approved is in `docs/design/blueprint-first-expedition.md`. The result is on branch `claude/first-expedition`, in `game/Ascension/`; `tracking/STATE.md` says what is in it, how it was tested and what is rough. `main` and `codex/helios-first-light` hold Astra's version and stay untouched unless Praj says otherwise.

**He has not played it yet.** The next job is his feedback: write it in `tracking/REVIEW.md`, fix what he names, then ask what comes next.

## Working on the build
- `docs/build/PLAN.md` is the map of the project, `docs/build/MODULES.md` says how a stop of the ship is made, `game/Ascension/data/cues.md` lists the sounds.
- **Load files with `Keep.Load`, never `GD.Load`** (see `src/Keep.cs` for why).
- Quick check without a picture: run the project headless with `-- --scene scenes/ark.tscn --stage Waking --play 1 --hands 1 --caps 0`. It plays the whole expedition by itself in under a minute and writes `captures/live.log`. Look for PROBLEM and STUCK.
- On the PC: `project_lead/autotest.txt` holds the arguments, the Godot connector runs `project_lead`, pictures and logs land in `project_lead/captures`. `--exe self` or `--exe ../Ascension/Ascension.exe` runs the project or the finished game as a child with its saves in `Claude Build/test_data`.
- Export: from any machine with Godot 4.8 .NET and its templates, preset `Windows`. When only code or data changed, `pckd.py` in `Claude Build` puts the changed files into the package already there, and `Ascension.dll` goes into `data_Ascension_windows_x86_64`.

## Drive C on Praj's PC
At about 06:05 on 23 Dec drive C had no room left at all. Part of it was this work: the Linux workspace of the Claude app keeps its disk on drive C, it grew by several gigabytes overnight and does not shrink by itself. Since then that workspace cannot write to its own disk (reading, and writing to `D:`, still work), so `up2.py` and `ex.py` in `Claude Build` do not run until the app has been restarted with room on C. Keep big work off that disk. The game started from `Play Ascension.bat` keeps everything on D.

## How Praj likes to work
- Design questions go in the multiple-choice question box, a few at a time, recommended option first.
- He is usually on his phone: short replies, answer first.
- Image prompts as `.md` files with file names and aspect ratios; he generates them himself.
- Record his raw decisions in `docs/design/vision-space-view-and-contact.md` (repo) and the project doc of the same name, then fold them into `docs/mechanics/` and the phase files.
- **Standing instruction: remind him when a new idea contradicts an earlier ruling.** Above all: Noah never talks to Mira in person; he learns her story from her recordings; she is not woken.

## Where the rules live
- `docs/mechanics/` is binding. Every rule has an ID (RUN, SPC, GAT, LIS, ARR, SUR, UND, HOM, TIM, SLP, ARK, SAV, UI, PLN, SPE, END, OPN, STO, CRW, THK). Phase files ask for a test per ID.
- `docs/mechanics/species_traits.md`: the trait lists (88 options), confirmed by Praj 17 Dec.
- `docs/story/`: scripts. `01_opening_draft.md` (draft 2.5), `02_mira_recordings_outline.md` (outline 2), `03_atlas_phrases.md` (draft 2), `voice_test_sheet.md`.
- `docs/design/example_expedition.md`: one run told as a story, an illustration only.
- `phases/`: 01 to 17. `docs/roadmap.md` has their status.

## Story canon in brief
Noah (fixed, voiced) and Mira, first names only. She said "I chose this" in 2052; he protested and was uploaded by force; she was told he died. She merged in 2060, searched 100,000 years for him, founded Lumen, found the gates 10,000 years ago and Noah 1,000 years ago, built the mission, and shelved herself 100 years ago. Her 48 recordings are in his quarters, one per Brain node. Atlas is their son, does not know and never learns; he calls Noah "Commander", then "Noah" after a few missions; chatty and joyful but strictly professional until late. No named crew. Ending: the gates close for good, minds move into biological brains, the long way to the tree world. Full version: `docs/lore/canon.md`.

## Decided on 17 Dec 2026 (the latest session)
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

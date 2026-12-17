# Handover for the next Claude session (17 Dec 2026)

Read this first, then `CLAUDE.md`, `AGENTS.md`, `tracking/STATE.md` and `tracking/REVIEW.md`. A copy of this file is in the Ascension project on claude.ai as `claude/HANDOVER.md`.

## What this is
**Ascension**: Praj's game (Godot 4.8 .NET, C#, PC). Repo: `github.com/Au9u5tus-pr1m3/Ascension`, branch `main`. The old build is on `archive/v1-build`.

**Who does what.** Astra (an OpenAI coding agent) builds everything in `game/`. Praj and Claude write the specs: `docs/`, `phases/`, `AGENTS.md`. Claude never writes game code and never edits Astra's tracking files. Small commits prefixed `[claude]`, pushed to `main`.

**Astra has not started.** `game/` is empty; `tracking/STATE.md` says phase 01, not started. Praj chose to keep designing first.

## How Praj likes to work
- Design questions go in the multiple-choice question box, a few at a time, recommended option first.
- He is usually on his phone: short replies, answer first.
- Image prompts as `.md` files with file names and aspect ratios; he generates them himself.
- Record his raw decisions in `docs/design/vision-space-view-and-contact.md` (repo) and the project doc of the same name, then fold them into `docs/mechanics/` and the phase files.
- **Standing instruction: remind him when a new idea contradicts an earlier ruling.** Above all: Noah never talks to Mira in person; he learns her story from her recordings; she is not woken.

## Where the rules live
- `docs/mechanics/` is binding. Every rule has an ID (RUN, SPC, GAT, LIS, ARR, SUR, UND, HOM, TIM, SLP, ARK, SAV, UI, PLN, SPE, END, OPN, STO, CRW, THK). Astra writes a test per ID.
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

## Decided in another chat on 17 Dec 2026: calendar, gates and navigation
Praj settled this in a different chat in the Ascension project. It is copied into the repo as `docs/lore/sol_calendar_and_gate_schedule.md` but **not yet folded into `docs/mechanics/`**.
- Two clocks: Earth years and the Sol date (the Sun's angle on its galactic lap; 1 radian = 36,000,000 years).
- Gates are spaced by the digits of pi (gaps of 10 to 120 years); the same digit sets each gate's side angle, 200 AU off the Sun's path.
- Three gates are always observable and open. A gate closes when the Solar System passes it.
- The Waking is c. 202,060. Gates 4, 5 and 6 are open with 3, 43 and 163 years left. Gate 4 is the guided first run (life only, no civilisation, no sleep).
- The fleet travels at up to 1% of light speed and parks in orbit around Neptune.
- Navigation is point and plot: point at a gate, the ship works out the course, confirm at the launch window.
- **To do:** fold these into `gates.md`, `time_and_sleep.md`, `space_and_map.md` and `run.md`, and settle the clashes with Praj. Known clash: that file says Noah was shelved in 2061; `docs/lore/canon.md` says uploaded by force in 2053 to 2055.
- The project's `lore/humanity-timeline.md` is stale: it still has the older story (Elias Varo, the player telling Atlas the truth). The 16 and 17 Dec rulings in the vision doc and `docs/lore/canon.md` override it.
- That chat's stated next step: write the first expedition through Gate 4 (Praj had not said whether as a story beat sheet or a phase spec).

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

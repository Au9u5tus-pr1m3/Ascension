# Phase 08: Home

**Status: READY**

## Goal
Coming home matters. Life goes to the Grove and grows, knowledge becomes research, sleepers can be woken, and the years spent away have moved the world on. The loop closes: each run makes the next one different.

## Read first
`docs/mechanics/home_research_brain.md` (HOM-01 to HOM-23) · `docs/mechanics/thinkers.md` (THK-01 to THK-09) · `docs/mechanics/time_and_sleep.md` (TIM-10 to TIM-13) · `docs/mechanics/research_projects.md` · `docs/mechanics/listen.md` (LIS-40) · `docs/mechanics/ark.md` (Stations, ARK-30) · `docs/art_direction.md` (Lighting that follows the game)

## Build
1. Coming home (HOM-01 to HOM-04): cleared life pieces go to the Grove; stores update; automatic repairs and replacement Descenders; Atlas's short reactions.
2. The Grove as a station screen: a view inside the hidden Grove, cold-green holograms at first, each world's area turning warm green and growing as its life arrives. The first real life is a moment: make it one.
3. Research (HOM-10 to HOM-14): the five tracks, five projects each from `research_projects.md`, costs, one at a time per track, running on in-world time, including while away.
4. Research that changes play: at least the Science projects for Listen (LIS-40) and scan passes, and the Propulsion projects for travel and fuel. Others may be listed with their effect marked "from phase NN".
5. Sleepers (HOM-20, HOM-21), who begin work two years after waking (THK-09).
5b. The thinkers' hallucination level (THK-04 to THK-08): one level for the ship, always shown; rising when nothing new arrives, falling with each new world, life piece or finding; costing research progress when high, with affected work marked unverified.
6. A home screen that shows, on return, what changed while away: research finished, gates closed, time passed.
7. Atlas's line system (HOM-04): sets of lines per event, no repeats until a set is used, rare on routine events, skippable. Write at least three lines per event for the events that exist.

## Do NOT build
The Brain (phase 14), the Mind track's effects, crew conversations, the walkable Grove or research lab.

## Pass tests
- HOM-01 to HOM-04, HOM-10 to HOM-14, HOM-20 to HOM-23, each with a test.
- THK-04 to THK-09, each with a test. THK-06: only new discoveries lower the level. THK-08: the level is always visible and affected work is always marked.
- HOM-13: research advances during a far-side run and does not advance while the game is closed.
- A research project's effect is measurable in play (for example, Listen gathering is faster by the config amount).
- Atlas never repeats a line within a set until all are used, and never says a banned word (`AGENTS.md` section 9).
- A scripted playthrough of five runs with research between them, ending in a consistent state.
- All earlier tests still pass.

## Proof
Screenshots: the Grove empty (all holograms); the Grove after the first life; after three worlds; the research screen with the thinkers' hallucination level; unverified work caught; the level falling when new life comes home; a project finishing; the "while you were away" screen; waking a batch. A clip of the first life arriving. A frame-rate note.

## How Praj tests it
1. He comes home from the tutorial run and watches the first living thing appear among the holograms.
2. He starts research on two tracks and wakes a batch of sleepers.
3. He goes on a long run. On return he sees what finished and what closed while he was away.
4. He does Listen again and feels the upgrade.
5. He plays five runs and judges the question v1 exists to answer: **is the loop fun?**

## Open questions
- HOM-03 (automatic repairs) is a proposal. Praj confirms or changes it here.
- The thinker mechanic (THK-04 to THK-08) is Claude's design on Praj's facts. He confirms or changes it here, including how fast the level rises.

# Phase 04: Listen

**Status: READY**

## Goal
At a gate, the player reads the light coming through it in a two to three minute hands-on game, and learns what is on the other side, or learns that they cannot tell.

## Read first
`docs/mechanics/listen.md` (all) · `docs/mechanics/arrival_and_type_ii.md` (ARR-10 to ARR-22, for what a destination can be) · `docs/mechanics/ark.md` (Stations) · `docs/ui_ux.md` (UI-01 to UI-03, UI-10 to UI-14, UI-42, UI-50)

## Build
1. Destinations in `Core`: each gate's destination fixed by the seed (GAT-05, LIS-32), either a real catalogued system or a generated one, with its type (ARR-10 to ARR-14) and the facts Listen can reveal. Build the system generator and its bounds test now (ARR-20 to ARR-22).
2. The Listen station screen, opened from the space view while the fleet is at home in Neptune orbit, for any open gate (RUN-06, UI-01, UI-02).
3. Step 1, Gather (LIS-01 to LIS-03).
4. Step 2, Match (LIS-10 to LIS-12).
5. Step 3, Identify (LIS-20 to LIS-23).
6. The result (LIS-30 to LIS-33): a clear summary of what is known, what is a range and what is unknown, shown visually.
7. One Science upgrade wired end to end as a proof that research can change Listen (LIS-40). Grant it with a debug key; research itself comes in phase 08.
8. The view through the gate: at the gate, the far-side sky is visible through the frame.

## Do NOT build
The jump, the far-side system as a place, Survey, the research screen, the observatory crown room (the screen must exist; the room comes in phase 10).

## Pass tests
- LIS-01 to LIS-03, LIS-10 to LIS-12, LIS-20 to LIS-23, LIS-30 to LIS-33, each with a test.
- LIS-32: running Listen well, badly or not at all never changes the destination.
- LIS-31: the jump is never blocked by the reading.
- LIS-33: a good reading of a dead-end system reveals it; a poor one does not.
- ARR-21: 10,000 generated systems, every one physically plausible.
- ARR-22: the same seed gives the same system.
- A scripted "perfect player" finishes Listen on a near, known system within the config time for a 2 to 3 minute target.
- UI-42: Gather and Match are both completable with a controller.
- All earlier tests still pass.

## Proof
Screenshots: Gather mid-way; Match with some lines aligned; a known-system result; an unknown-system result with ranges and question marks; a far-galaxy result. A short clip of one full Listen. A frame-rate note.

## How Praj tests it
1. He flies to the nearest gate. Through the frame he can see another sky.
2. He opens Listen. He holds a drifting source steady and watches the signal build.
3. He matches element patterns to the spectrum. Facts appear as he gets them right.
4. The game identifies the system by name and shows its planets.
5. He does it again at a far gate, stops gathering early, and gets a vague result with question marks. The game still lets him choose to jump.
6. He tries it on a controller.
7. He judges: is this fun for three minutes, and would it still be fun the tenth time?

## Open questions
None. Expect tuning of difficulty and length in review.

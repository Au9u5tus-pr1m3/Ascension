# Phase 05: Jump and arrival

**Status: READY**

## Goal
The player commits, jumps, and arrives at a planet in another star system. It is the most dramatic moment in the game so far. They can look around, find a dead end, and fly home through the gate.

## Read first
`docs/mechanics/arrival_and_type_ii.md` (ARR-01 to ARR-22) · `docs/mechanics/worlds_and_species.md` (PLN-01 to PLN-07) · `docs/mechanics/run.md` (RUN-01 to RUN-05) · `docs/mechanics/gates.md` (GAT-11, GAT-20, GAT-21) · `docs/mechanics/time_and_sleep.md` (TIM-10 to TIM-12) · `docs/art_direction.md`

## Build
1. The jump (ARR-01): booster burn, the gate filling the view, the jump effect and sound, your own design.
2. Arrival (ARR-02, ARR-03): the fleet comes out close to a planet, which fills the frame; then the map becomes the destination system.
3. Far-side systems as 3D scenes built from the destination data: the star or stars with their true colour of light, planets with surfaces generated from their data (ARR-20, PLN-01 to PLN-07).
4. The same camera, movement and time controls as at home, working in any system.
5. Dead ends (ARR-12): a two-star system with no stable planets, Atlas's short explanation, the small reward (RUN-05), and the turn back.
6. No-life systems (ARR-11) as places you can fly around. Living systems may look alive from orbit but there is nothing to do there yet.
7. Leaving (RUN-03): fly back to the gate and jump home.
8. Far-side time (TIM-10 to TIM-12, GAT-20, GAT-21): the home clock advances while away; on return, other gates' countdowns have moved; the cost of staying is visible.
9. Forced recall on the far side (GAT-11), with its final warning.
10. The run as a state machine in `Core` (RUN-01 to RUN-04) covering the stages that exist.
11. The wider record view (SPC-13) with visited systems.

## Do NOT build
Scans, Descenders, samples, intelligent life, the Type II sequence (if the seed gives a Type II or intelligent system in this phase, reroll it and note that in the config).

## Pass tests
- ARR-01 to ARR-03, ARR-10 to ARR-12, ARR-20, each with a test.
- PLN-01 to PLN-07, each with a test, including 10,000 generated planets checked for plausibility and for variety.
- RUN-01 to RUN-05 for the stages built.
- TIM-10 to TIM-12 and GAT-20, GAT-21: time away equals time advanced at home; a gate whose window ends while away is closed on return.
- GAT-11 on the far side.
- A scripted playthrough: Listen, jump, arrive, leave, home, twice, ending with the right resources and clocks.
- The arrival scene holds the target frame rate.
- All earlier tests still pass.

## Proof
A clip of the full jump and arrival. Screenshots: arrival at three different star types; a dead-end system; the far-side map; the "what staying costs" display; the record view. A frame-rate note.

## How Praj tests it
1. After Listen he confirms the jump. He watches the whole sequence without touching anything.
2. He arrives at a planet. He judges: was that dramatic?
3. He zooms out to the system map, flies to another planet, looks at the star.
4. He checks what staying longer will cost at home.
5. He flies back to the gate and goes home. The home clock and gate countdowns have moved by the time he was away.
6. He jumps through a gate he could not read and finds a dead end. Atlas explains, and he still brings something home.

## Open questions
None. The jump and arrival are a matter of taste; expect more than one review round.

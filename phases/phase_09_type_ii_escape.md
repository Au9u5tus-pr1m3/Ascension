# Phase 09: Type II escape

**Status: READY**

## Goal
Sometimes the player jumps into the home of a civilization as powerful as humanity. There is nothing they can do but watch, record what they can, and escape. This closes v1.

## Read first
`docs/mechanics/arrival_and_type_ii.md` (ARR-30 to ARR-37) · `docs/mechanics/run.md` (RUN-04, RUN-21, RUN-32) · `docs/mechanics/gates.md` (GAT-30) · `docs/mechanics/thinkers.md` (THK-11) · `docs/art_direction.md` (Lighting that follows the game) · `docs/lore/canon.md`

## Build
1. Type II systems: advanced structures around the planet, the star or both, visible the moment the fleet arrives (ARR-30). Your own design, clearly not human. Several variants, so two Type II worlds do not look alike.
2. The automatic response: alert, running dark, the red-alert lighting state (ARR-30).
3. Detection (ARR-31): a level that only rises, shown clearly, reaching its threshold in a few minutes.
4. What the player can do meanwhile (ARR-32): scan and record, each adding to the knowledge carried home.
5. The escape (ARR-33, ARR-34): the pod launching with the data and the player's mind; the fleet's self-destruct; the pod coming through the gate into the Solar System as it closes; the new fleet arriving. One continuous sequence.
6. The aftermath (ARR-35 to ARR-37, RUN-32, GAT-30): the gate closed and recorded with its reason; the civilization on the record map; what was kept and lost; Atlas restored, remembering only up to the escape, with lines for it. Two in-world years pass before play resumes, while the minds are moved (THK-11), and the gate countdowns show it.
7. Turn Type II destinations on in the seed (they were rerolled until now), honouring RUN-21.

## Do NOT build
Any way to talk to, fight, or hide from a Type II civilization. Any way to stop or slow the detection. Intelligent life below Type II (still rerolled until phase 11).

## Pass tests
- ARR-30 to ARR-37, each with a test.
- ARR-31: no player action lowers or pauses detection (pausing the game aside).
- ARR-36 and RUN-32: knowledge recorded before the threshold is kept; life pieces aboard are lost; everything already home is untouched.
- RUN-21: Type II never occurs on run 1.
- GAT-30: the gate is closed for good and recorded.
- A scripted playthrough through a Type II escape and on into a normal run with the new fleet.
- All earlier tests still pass.

## Proof
A clip of the whole sequence from arrival to the new fleet. Screenshots: arrival at two different Type II worlds; the red-alert state; the detection display; the pod launch; the self-destruct; the pod at the gate; the record map entry. A frame-rate note.

## How Praj tests it
1. With a debug option he forces the next gate to lead to a Type II world.
2. He jumps. He judges the arrival: is it frightening?
3. He scans what he can while detection climbs.
4. He watches the escape without touching anything, through to the new fleet.
5. He checks what he kept, that the gate is closed on the map, and what Atlas says.
6. He plays on with the new fleet.

## Open questions
None.

## After this phase
v1 is complete. Praj plays several full games and decides what to tune before v2 (`docs/roadmap.md`).

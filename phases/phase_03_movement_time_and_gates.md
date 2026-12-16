# Phase 03: Movement, time and gates

**Status: READY**

## Goal
The fleet flies with real physics, time can be sped up, and gates sit ahead on the Sun's path with countdowns that run down and close.

## Read first
`docs/mechanics/space_and_map.md` (SPC-20 to SPC-41) · `docs/mechanics/gates.md` (all) · `docs/mechanics/time_and_sleep.md` (TIM-01 to TIM-03) · `docs/ui_ux.md` (UI-20 to UI-23, UI-30) · `docs/lore/canon.md` (Gates)

## Build
1. Ship movement in `Core`: thrust, acceleration, coasting, braking, with compressed distances (SPC-20, SPC-21).
2. Course plotting: select a destination, see the course and its travel time, confirm, fly (SPC-22, SPC-23).
3. Time controls driving every clock, with the automatic drop to 1x (SPC-30 to SPC-32).
4. The gate schedule (GAT-01 to GAT-05, GAT-10, GAT-12): three gates ahead on the Sun's path, countdowns, the early and urgent warnings, closing, a new gate detected when one closes.
5. Gates in the 3D scene: a frame at least 1,000 km wide, your own design, visible on the map with its countdown and impressive up close.
6. The approach: highlight, course offer, and the confirmation prompt at the gate (SPC-40, SPC-41). On confirm in this phase, show the booster burn and the gate growing ahead, then stop with a clear "jump comes in phase 05" hold and return the player to before the confirm.
7. The alert strip (UI-20 to UI-23) with gate warnings on it.
8. Engine and booster effects on the fleet.

## Do NOT build
The jump or anything on the far side, Listen, fuel as a limit (track it, do not enforce it), forced recall (GAT-11 needs the far side; test it in `Core` only), the Type II gate closing.

## Pass tests
- SPC-20: a ship cannot change velocity instantly; braking distance matches the physics.
- SPC-23: the shown travel time matches the simulated time within a small tolerance.
- SPC-31, SPC-32: fast-forward scales every clock equally; an alert drops speed to 1x; pause stops everything.
- GAT-01 to GAT-05, GAT-10, GAT-12, each with a test. Include: there is always at least one gate ahead across a long simulated period; a closed gate never reopens.
- GAT-11 in `Core`: recall accepted returns the fleet with its cargo; recall refused loses the fleet.
- Determinism (SAV-06) still holds with movement and gates.
- All earlier tests still pass.

## Proof
Screenshots: the map with three gates and countdowns; a plotted course with its travel time; a gate up close; the booster burn at the gate; the early and urgent warnings; a closed gate on the map. A frame-rate note.

## How Praj tests it
1. On the map he sees three gates ahead of the Sun, each with a countdown.
2. He selects the nearest gate. A course and a travel time appear. He confirms; the fleet burns and flies.
3. He fast-forwards. The trip and every countdown speed up together.
4. Near the gate the game drops to normal speed and offers the approach. The gate is huge.
5. He confirms entry: boosters fire, the gate grows, and the game tells him the jump comes later.
6. He fast-forwards a long time: warnings appear in order, a gate closes, and a new one is detected.

## Open questions
- The in-world rate at 1x and the distance compression are proposals (TIM-02, SPC-21). Praj will tune them here.

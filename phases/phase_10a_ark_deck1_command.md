# Phase 10a: The Ark in first person, Deck 1 (Command)

**Status: READY** (after v1 is approved)

## Goal
The player can stand on the bridge of their ship. Deck 1 is built in full 3D and walked in first person, with the real scene outside the glass, and its stations open the same screens the space view already uses. This phase also proves the first-person approach before the other three decks are built.

## Read first
`docs/mechanics/ark.md` (all) · `docs/design/ark-layout-v2.md` (Deck 1) · `docs/ark_floor_plan_v2.png` · `docs/ui_ux.md` (UI-01 to UI-03, UI-40 to UI-44) · `docs/art_direction.md` · `docs/lore/canon.md` (People)

## Build
1. The first-person controller: walk, look, use (ARK-50, ARK-52), on keyboard and mouse and on controller.
2. Deck 1 to the floor plan (ARK-10 to ARK-14): the bridge in the bow wedge with its floor-to-ceiling glass wall, the observatory crown above it by a stair, Comms with the locked Lumen channel room, Operations, the spine corridor, the mind core column and its walkway, both lifts, and the sealed machinery bulkhead at the stern.
3. **Windows show the real scene** (ARK-54): through the bridge glass and the observatory crown the player sees the actual current space view.
4. Stations wired by console (ARK-53, UI-01): bridge (navigation, map, scans, fleet status, jump confirm), observatory crown (Listen), Operations (fleet upkeep). Comms opens a placeholder until phase 11.
5. The bridge play mode (UI-02): standing on the bridge, tabs or hotkeys switch between all stations without walking.
6. Switching between the interior and the space view (ARK-55).
7. Hands and reflections (ARK-51): try both. Deliver the build with a setting to turn each on and off so Praj can compare.
8. Crew on Deck 1: machine-bodied figures at their posts with simple idle behaviour. They are background only (CRW-01).
9. Ship states on this deck (ARK-30): normal, in-world night, jump, red alert.
10. Lifts: working on this deck; other decks show as "not yet built".

## Do NOT build
Decks 2, 3 and 4. Sleep. Any crew conversation. The opening scene. Any third-person view of the player.

## Pass tests
- ARK-10 to ARK-14 for Deck 1: an automated check that the built rooms match the floor plan's list and adjacency.
- ARK-53, UI-01: each station opened from a console is the same screen instance type as from the space view (no duplicate implementation).
- UI-03: a scripted full run completes without ever entering the interior.
- ARK-54: with the fleet at a planet, the planet is visible through the bridge glass; at a gate, the gate is.
- ARK-56: the bridge holds the target frame rate with a planet filling the glass, measured and recorded.
- ARK-52 on a controller: every room on the deck is reachable and every console usable.
- All earlier tests still pass.

## Proof
Screenshots: the bridge looking forward through the glass in orbit of a planet, at a gate, and near the Sun; the observatory crown; Comms; Operations; the mind core walkway; each ship state on the bridge; hands on and off; reflections on and off. A walk-through clip of the whole deck. A frame-rate note.

## How Praj tests it
1. From the space view he switches to the interior and is standing on the bridge.
2. He walks to the glass. The planet, or the Sun, or the gate is really there.
3. He uses the bridge console: the same scan and navigation screens he already knows open.
4. He climbs to the observatory crown and plays Listen from there.
5. He walks the whole deck and judges the look and the scale: does it feel like a real, lived-in ship?
6. He turns hands and reflections on and off and decides which he wants.
7. He stays on the bridge and plays part of a run with hotkeys only.

## Open questions
- Hands and reflections (ARK-51): Praj decides in this review.

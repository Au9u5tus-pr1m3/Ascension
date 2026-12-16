# Phase 10d: Deck 4 (Engineering & Hangars)

**Status: READY** (after 10c is approved)

## Goal
The working end of the ship: the hangars where Descenders leave for a planet, the reactors, and the escape pod. With this the whole Ark is walkable.

## Read first
`docs/mechanics/ark.md` · `docs/design/ark-layout-v2.md` (Deck 4) · `docs/mechanics/survey.md` (SUR-10) · `docs/mechanics/arrival_and_type_ii.md` (ARR-33) · `docs/lore/fleet.md` · `docs/art_direction.md`

## Build
1. Deck 4 to the floor plan: port and starboard hangars, each with an open bay to space; engineering and the reactors at the stern; fabrication and dry dock; the armoury (locked, ARK-21); the escape pod bay in the bow.
2. Hangars that are alive: Descenders and Tenders parked, and when a Descender is launched or recovered in the game, the player standing in the hangar sees it happen. Space, and the planet, are visible through the open bay (ARK-54).
3. The hangar station by console: launch and recover Descenders.
4. The escape pod bay: during a Type II escape (phase 09), the sequence can be experienced from inside the ship up to the pod's launch.
5. Crew at work; damage and repair crews after a dangerous run (ARK-30).
6. Lifts reach all four decks. The walking play mode is now complete (UI-02).
7. The setting from the old design (walk always, or use stations from anywhere): the play-mode default in settings (UI-61).

## Do NOT build
War and the armoury's contents. Ship skins. Any crew conversation.

## Pass tests
- Deck 4 matches the floor plan's room list and adjacency. The whole Ark has exactly 22 rooms (ARK-11).
- A scripted full run completes using only the walking mode (every station reached by walking and using a console).
- A scripted full run still completes using only the space view (UI-03).
- A Descender launch in the game state always corresponds to one visible leaving the hangar.
- Frame rate holds in a hangar with the bay open onto a planet.
- All earlier tests still pass.

## Proof
Screenshots of every room; a Descender leaving past the camera; the planet through the open bay; the escape pod bay on red alert. A walk-through clip of all four decks, bow to stern. A frame-rate note.

## How Praj tests it
1. He walks to a hangar, launches a Descender from the console and watches it go.
2. He stands at the open bay and looks at the planet.
3. He plays a whole run on foot: Listen in the crown, the jump from the bridge, scans, a launch from the hangar, samples in the Cradle bay.
4. He forces a Type II world and lives the escape from inside the ship.

## Open questions
None.

# Phase 10b: Deck 2 (Habitat) and sleep

**Status: READY** (after 10a is approved)

## Goal
The part of the ship where people live, and the player's own room, where they sleep to pass time.

## Read first
`docs/mechanics/ark.md` · `docs/design/ark-layout-v2.md` (Deck 2) · `docs/mechanics/time_and_sleep.md` (SLP-01 to SLP-06) · `docs/mechanics/home_research_brain.md` (HOM-20, HOM-21, HOM-40) · `docs/art_direction.md`

## Build
1. Deck 2 to the floor plan: your quarters and the chapel in the bow, the communal hall, crew quarters (charging alcoves with keepsakes), the medical bay and sleeve workshop, the Archive Vault, and the canopy walk around the open Grove space at the stern. In this phase the Grove below is seen from the canopy walk as it stands (holograms, and any life already brought home).
2. Sleep (SLP-01 to SLP-05): choose a length, from years up to hundreds of years, or "until the next thing that needs me"; the years run past on a bar; every alert wakes the player at once. Before a long sleep the game shows what it will cost: gates that will close, and the thinkers' hallucination level rising (THK-08). Startable from the quarters, the bridge and the space view.
3. The Archive Vault station: waking sleepers (already built as a screen in phase 08), now opened from its console.
4. The communal hall and crew quarters populated with machine-bodied crew. No conversations yet.
5. Ship states on this deck, including the Sleep state in the quarters.
6. Lifts now reach Deck 2.

## Do NOT build
Decks 3 and 4. Returning memories in sleep (SLP-06, STO-05) and Mira's recordings in the quarters (STO-04): build the hooks for them, leave them empty until phases 14 and 15. Crew conversations and morale. Tiredness of any kind.

## Pass tests
- SLP-01 to SLP-05, each with a test.
- SLP-03: for every alert type, a sleeping player is woken and speed returns to 1x.
- SLP-04: no game value depends on whether the player has slept.
- Deck 2 matches the floor plan's room list and adjacency.
- Frame rate holds on the canopy walk looking down into the Grove.
- All earlier tests still pass.

## Proof
Screenshots of every room; the canopy walk view; the sleep view with its time bar; being woken by an alert. A walk-through clip. A frame-rate note.

## How Praj tests it
1. He takes the lift to Deck 2 and walks it.
2. In his quarters he sleeps "until the next thing that needs me" during a long trip, and is woken on arrival.
3. With a team on a planet, he sleeps and is woken by its report.
4. He looks down into the Grove from the canopy walk.
5. He wakes a batch of sleepers at the Archive Vault.

## Open questions
None.

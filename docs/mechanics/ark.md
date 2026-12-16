# The Ark

The flagship, Atlas's body, and the player's home. Layout approved by Praj on 16 Dec 2026: `../design/ark-layout-v2.md`, drawn in `../ark_floor_plan_v2.png`. **The floor plan is binding. The look is Astra's.**

## Exterior
- **ARK-01** Compact and heavy: about four to five times as long as it is wide, with a thick hull. An armoured wedge bow, a heavy engine block at the stern, open hangar bays in the flanks.
- **ARK-02** The command bridge sits in the upper bow behind a wide wall of floor-to-ceiling glass.
- **ARK-03** The Grove is inside the hull. No dome, garden or trees are visible from outside.
- **ARK-04** No visible weapons. The fleet's weapons are concealed and appear only in war (UND-70).
- Mood references, not for copying: `../../concepts/ships/`.

## Interior
- **ARK-10** Four decks: 1 Command, 2 Habitat, 3 Science & Life, 4 Engineering & Hangars. Bow to the right in any plan view.
- **ARK-11** 22 rooms, exactly as listed in `../design/ark-layout-v2.md`. Do not add, remove, rename or move rooms.
- **ARK-12** Each deck has a central spine corridor, two lifts (mid and bow) reaching all four decks, and the mind core: a large glowing column beside the mid lift, ringed by a walkway, on every deck.
- **ARK-13** The Great Grove occupies the stern half of Deck 3 and is two decks tall; Deck 2 opens onto it with a canopy walk.
- **ARK-14** Walking one deck end to end takes about 30 to 40 seconds.
- **ARK-15** The interior is **full 3D, in first person** (decided by Praj, 16 Dec 2026). See "First person" below.

## Stations
Each of these rooms opens one station screen. The same screen opens from the space view and from the bridge hotkeys (`../ui_ux.md`).

| Room | Deck | Station |
|---|---|---|
| Bridge | 1 | Navigation, map, scans, fleet status, jump confirm |
| Observatory crown | 1 (above the bridge) | Listen |
| Comms | 1 | Language decoding; the locked Lumen channel |
| Operations | 1 | Fleet upkeep (Harvesters, Forges), crossing order |
| Your quarters | 2 | Sleep (pass time); Mira's recordings |
| Archive Vault | 2 | Wake sleepers |
| Great Grove | 3 | The life brought home |
| Cradle bay | 3 | Sample analysis, quarantine |
| Brain chamber | 3 | The Brain's tree: study nodes |
| Research lab | 3 | The five research tracks |
| Contact lab | 3 | Choose an approach; run infiltration agents |
| Port and starboard hangars | 4 | Launch and recover Descenders |
| Escape pod bay | 4 | The Type II escape |

Rooms without a station (communal hall, crew quarters, chapel, medical bay and sleeve workshop, Biovault, engineering, fabrication and dry dock, armoury) hold crew, lore and small interactions.

## First person
- **ARK-50** Inside the Ark the player sees through their own eyes. There is no third-person camera of the player anywhere in the game.
- **ARK-51** The player's body is not shown, with two possible exceptions that are **Astra's call after trying them**: their hands, and a faint reflection of their humanoid body in glass or polished surfaces. If hands look wrong or get in the way, leave them out. If reflections cost too much or look wrong, leave them out. Record the choice in `tracking/DECISIONS.md` and show Praj both ways in the first review.
- **ARK-52** Movement: walk, look, use. No jumping puzzles, no combat. Lifts carry the player between decks.
- **ARK-53** A station is opened by looking at its console and pressing Use. It opens the same station screen as every other play mode (UI-01).
- **ARK-54** **Windows show the real scene.** Through the bridge's glass wall and every other window, the player sees the actual current space view: the planet below, the system's star, the fleet, a gate ahead. Not a painted backdrop.
- **ARK-55** Moving between the first-person interior and the space view is quick and never loses the player's place. (Proposal: one key toggles between them.)
- **ARK-56** The first-person view must hold the target frame rate on the target hardware (`AGENTS.md`, section 7), including on the bridge with a planet filling the glass.

## Locks
- **ARK-20** Contact lab: locked until the first intelligent species is found.
- **ARK-21** Armoury: locked until the hidden weapons are researched (UND-70).
- **ARK-22** Brain chamber: locked until the first Mind research completes.
- **ARK-23** The Lumen channel inside Comms: the player and Atlas only.

## Ship state
- **ARK-30** The ship shows the game's state: red alert during a Type II detection; dimmed during the in-world night; damage and repair crews after a dangerous run; the Grove warming and filling as life arrives. These are switched by game state, never baked into art (`../art_direction.md`).

## Who is aboard
- **ARK-40** Noah is the only humanoid. Crew are machine bodies of different working types, about 10 to 20 seen around the ship. None are named or spoken with (CRW-01).

# Phase 02: Space view and the Ark

**Status: READY**

## Goal
The main screen of the game: the Solar System in 3D, with one continuous zoom from the system map down to the Ark as a ship you can orbit, the Sun in the distance.

## Read first
`docs/mechanics/space_and_map.md` (SPC-01 to SPC-13) · `docs/mechanics/ark.md` (Exterior) · `docs/art_direction.md` · `docs/lore/canon.md` (The fleet) · `docs/ui_ux.md` (UI-10 to UI-14, UI-30, UI-31, UI-41)

## Build
1. The Solar System as a 3D scene: the Sun with the lattice of a Dyson sphere, the planets on their orbits, Earth as a lifeless city world.
2. The camera: continuous zoom with no cut (SPC-01), zoom toward the pointer (SPC-02), free orbit at close range (SPC-03).
3. The Ark's exterior as a 3D model, to ARK-01 to ARK-04. Your own design. Build it so the hull can be swapped later (`docs/mechanics/cosmetics.md`).
4. The rest of the fleet near the Ark in formation, each class with its own silhouette (SPC-05). Simpler models are acceptable for the other classes in this phase; the Ark is the hero.
5. At far zoom the fleet becomes an icon; at close zoom, the ships (SPC-01).
6. The map layer: labels and orbits that appear at system zoom and fade at ship zoom (SPC-10).
7. The always-on-screen strip (UI-30) with the clock and speed; other items may be empty.
8. Lighting from the Sun's true direction, with the Normal state only.

## Do NOT build
Ship movement or course plotting, gates, time advancing the planets beyond a simple orbit, any station screen, the Ark's interior, hangar launches, other star systems.

## Pass tests
- SPC-02: a test that zooming toward a screen point keeps the world point under it fixed, in and out.
- SPC-01: the fleet's representation switches between icon and ships at a config distance, with no frame where neither shows.
- The scene holds the target frame rate on the target hardware tier, measured and recorded.
- All phase 01 tests still pass.

## Proof
Screenshots: the system map; mid zoom; the Ark close from four angles (bow, stern, side, above); the fleet in formation; the Sun and its Dyson lattice behind the Ark. A frame-rate note.

## How Praj tests it
1. Start or continue a fleet. He is looking at the Solar System.
2. Wheel in toward the fleet icon. It becomes the fleet without a cut.
3. Keep zooming to the Ark. Drag to orbit it from every side. The Sun lights it from the right direction.
4. Point at a planet and zoom in; the zoom goes to the planet, not the screen centre. Zoom back out.
5. Look at the Ark and judge it: is this his ship? Is anything of the Grove visible? (It must not be.)
6. Repeat the camera moves with a controller.

## Open questions
None. Praj will judge the Ark's look in review; expect a round of changes.

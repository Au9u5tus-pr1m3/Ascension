# Space view and map

Full 3D. This is the main screen of the game.

## One continuous zoom
- **SPC-01** One camera zooms without a cut from the star-system map down to the Ark as a 3D model. At far zoom the fleet is an icon; at close zoom it is the ship.
- **SPC-02** Zoom moves toward the point under the pointer (or the controller's focus), both in and out.
- **SPC-03** At close zoom the camera orbits the Ark freely, from every angle. The system's star is visible in the distance and lights the hull from the right direction.
- **SPC-04** In the Solar System the Sun shows the faint lattice of a Dyson sphere. Earth, if shown, is a lifeless city world with no green or blue.
- **SPC-05** The larger fleet ships (Forges, Harvesters, Cradles, Wardens, Seedrunners, Lanterns) are visible near the Ark in formation. Descenders and Tenders launch from the Ark's hangar bays.

## The map
- **SPC-10** The map shows the current star system: its star or stars, known planets, the fleet, and gates with their countdowns.
- **SPC-11** In the Solar System the map shows gates ahead on the Sun's path, each with the time until the Solar System reaches it.
- **SPC-12** Any planet the fleet has visited stays on the map permanently, with what was learned there.
- **SPC-13** A wider galaxy and universe view records every system visited, every closed gate, and every Type II civilization found. It is a record, not a place the fleet flies across.

## Movement
- **SPC-20** Ships move with real physics: thrust, acceleration, coasting and braking. They do not stop instantly or turn on the spot.
- **SPC-21** Distances are compressed for play. The compression factor is config. Travel inside a system should take minutes of real time at normal speed, not hours.
- **SPC-22** Selecting a destination (a gate, a planet) plots a course automatically and shows it. The player confirms; the fleet flies it.
- **SPC-23** Travel time for a plotted course is shown before the player confirms.

## Time controls
- **SPC-30** The player can pause and can fast-forward. Speeds are config; start at 1x, 4x, 16x.
- **SPC-31** Fast-forward drops to 1x automatically when something needs the player (an alert, an arrival). Mini-games and scripted moments always run at 1x.
- **SPC-32** All in-world clocks (gate countdowns, far-side years, sleep) advance with the chosen speed. Pause stops all of them.

## Approaching a gate
- **SPC-40** When the fleet nears a gate the map highlights it and offers a course to it.
- **SPC-41** At the gate, entering needs an explicit confirmation. On confirm, the boosters fire and the gate grows ahead as the fleet closes.
- **SPC-42** The jump itself is described in `arrival_and_type_ii.md`.

# Space view and map

Full 3D. This is the main screen of the game.

## One continuous zoom
- **SPC-01** One camera zooms without a cut from the star-system map down to the Ark as a 3D model. At far zoom the fleet is an icon; at close zoom it is the ship.
- **SPC-02** Zoom moves toward the point under the pointer (or the controller's focus), both in and out.
- **SPC-03** At close zoom the camera orbits the Ark freely, from every angle. The system's star is visible in the distance and lights the hull from the right direction.
- **SPC-04** In the Solar System the Sun shows the faint lattice of a Dyson sphere. Earth, if shown, is a lifeless city world with no green or blue.
- **SPC-06 Home is Neptune.** In the Solar System the fleet parks in orbit around Neptune (decided by Praj, 17 Dec 2026), and every run starts and ends there. The open gates all lie in one patch of sky, along the Sun's direction of travel.
- **SPC-05** The larger fleet ships (Forges, Harvesters, Cradles, Wardens, Seedrunners, Lanterns) are visible near the Ark in formation. Descenders and Tenders launch from the Ark's hangar bays.

## The map
- **SPC-10** The map shows the current star system: its star or stars, known planets, the fleet, and gates with their countdowns.
- **SPC-11** In the Solar System the map shows gates ahead on the Sun's path, each with the time until the Solar System reaches it.
- **SPC-12** Any planet the fleet has visited stays on the map permanently, with what was learned there.
- **SPC-13** A wider galaxy and universe view records every system visited, every closed gate, and every Type II civilization found. It is a record, not a place the fleet flies across.

## Finding the way on foot
Decided by Praj, 23 Dec 2026.
- **SPC-14** A small round map sits in the corner whenever he walks. Up is the way he faces, the place he is in is named, and the way to where he is wanted is drawn in amber with the distance in metres.
- **SPC-15** One key (Tab) opens the whole ship: every path as it really winds, every stop by name, and the way.

## Movement
- **SPC-20** Ships move with real physics: thrust, acceleration, coasting and braking. They do not stop instantly or turn on the spot.
- **SPC-21 Real numbers, compressed view** (decided by Praj, 17 Dec 2026). Every distance, speed and time shown to the player is the real figure (AU, days, years). Only the 3D picture is squeezed so that ships, planets and gates fit on screen; the squeeze is config. The years of a long flight are covered by fast-forward (SPC-30) or sleep (SLP-01), never by waiting.
- **SPC-24 Speed.** The fleet travels at up to 1% of the speed of light, about 632 AU a year (config). A gate drifts toward the fleet's side as the Solar System moves, so a course aims at where the gate will be. Travel time to a gate is worked out from GAT-07.
- **SPC-22** Selecting a destination (a gate, a planet) plots a course automatically and shows it. The player confirms; the fleet flies it.
- **SPC-23** Travel time for a plotted course is shown before the player confirms.

## Time controls
- **SPC-30** The player can pause and can fast-forward. Speeds are config; start at 1x, 4x, 16x. **Not on a voyage in the walked ship:** there he works, then sleeps (SLP-04). Time keys remain in the survey.
- **SPC-31** Fast-forward drops to 1x automatically when something needs the player (an alert, an arrival). Mini-games and scripted moments always run at 1x.
- **SPC-32** All in-world clocks (gate countdowns, far-side years, sleep) advance with the chosen speed. Pause stops all of them.

## Choosing a gate: point and plot
The Commit stage. A small, calm interaction with no way to fail: the ship does the maths, the player points and confirms. Decided by Praj, 17 Dec 2026.
- **SPC-43 Point and lock.** From Neptune the player turns a reticle onto a gate's light, or picks the gate on the map. The reticle snaps on and the readouts arrive one at a time with the thinkers' beep: bearing, elevation, range, approach angle, travel time, closes in, far-side budget (GAT-22).
- **SPC-44 Plot.** A course line is drawn from Neptune to the intercept point, a little ahead of where the gate appears.
- **SPC-45 Window.** Bearing counts down to 0° as the ship comes round Neptune; that is the launch window. Time can be sped up.
- **SPC-46 Commit.** At 0° the player holds to confirm. Boosters fire and the flight begins. Until then nothing is spent and the player may pick another gate.

## Leaving, as it is seen from the bridge
Decided by Praj, 23 Dec 2026, after the first build seemed to back away from Neptune.
- **SPC-47** The ship never moves backwards. The clamps let go, small side jets swing it until the gate stands dead ahead over the curve of the planet, other jets stop the swing, and only then do the main engines push, gently at first. Neptune passes under the keel and falls astern.
- **SPC-48** The fleet flies with it: ships light their engines, go first, and are waiting on the far side of the gate.

## Approaching a gate
- **SPC-40** When the fleet nears a gate the map highlights it and offers a course to it.
- **SPC-41** At the gate, entering needs an explicit confirmation. On confirm, the boosters fire and the gate grows ahead as the fleet closes.
- **SPC-42** The jump itself is described in `arrival_and_type_ii.md`.

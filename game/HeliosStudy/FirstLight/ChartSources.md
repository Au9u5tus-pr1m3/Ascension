# Stellar navigation

Open the chart with K. Hover over a body or its name and roll the wheel up to inspect it. Drag to rotate. Right-drag to pan. Roll down or press Esc to return to the same map view. The 0, 1, 2 and 3 keys frame the ship, Solar System, galaxy and observable universe. Clicking a gate selects it for the mission. Scrolling over one inspects its in-game telemetry without changing the active mission.

A catalogue star can host several planets. Click the star and use W and S to choose a planet, then press Space. Scrolling over a measured system opens the selected planet or its first catalogue entry. Empty sky, illustrative structures, missing coordinates, missing radii and attempts to go beyond available detail show “Data unavailable”. A catalogue position alone supports locating a star in the index.

## Solar System

The nine local GLBs are NASA Science 3D models distributed by NASA Visualization Technology Applications and Development (VTAD). Source pages for the original assets follow.

| Model | NASA Science |
| --- | --- |
| mercury.glb | [Mercury](https://science.nasa.gov/resource/mercury-3d-model/) |
| venus.glb | [Venus](https://science.nasa.gov/resource/venus-3d-model/) |
| earth.glb | [Earth](https://science.nasa.gov/learn/heat/resource/earth-3d-model/) |
| mars.glb | [Mars](https://science.nasa.gov/resource/planet-mars-3d-model/) |
| jupiter.glb | [Jupiter](https://science.nasa.gov/resource/jupiter-3d-model/) |
| saturn.glb | [Saturn and rings](https://science.nasa.gov/resource/saturn-3d-model/) |
| uranus.glb | [Uranus](https://science.nasa.gov/resource/uranus-3d-model/) |
| neptune.glb | [Neptune](https://science.nasa.gov/resource/neptune-3d-model/) |
| sun.glb | [Sun](https://science.nasa.gov/learn/heat/resource/sun-3d-model/) |

[Planetary physical parameters](https://ssd.jpl.nasa.gov/planets/phys_par.html) come from NASA JPL Solar System Dynamics. Radii are mean radii. Rotation periods are sidereal. [NASA’s Universe glossary](https://science.nasa.gov/universe/glossary/) gives the solar radius.

The globe viewer uses the models' original geometry, UV coordinates and textures. Lighting, orientation and the ochre tint on drained Earth are artistic choices. Sol shows an archival view before the fictional enclosure. The overview compresses orbits and increases the size of the markers for readability. Positions at the fictional epoch extrapolate the game's Keplerian orbits.

## Worlds outside Sol

This application uses data from the [NASA Exoplanet Archive](https://exoplanetarchive.ipac.caltech.edu/), operated by the California Institute of Technology under contract with NASA. The snapshot and other positional catalogue sources are described in [the data manifest](data/manifest.json). Composite catalogue measurements can include estimates. Radius models use the archive's radius in Earth units and a reference circle for Earth. Grid lines are coordinate guides. There is no local surface imagery for these worlds. The worlds encountered in the playable survey, the Gates and the trip through them are fictional.

## Verification

Use the Godot project with `-- --pointer-test` after building Helios.csproj to exercise the pointer, model loading, unavailable records, braking and crossing. The regular check writes PNGs to Views. Movie Maker mode with that test records the approach from cruise through the first survey. The other checks are `--cosmos-test`, `--nav-test`, `--lesson-test`, `--survey-test` and `--check`.


# Ascension data pipeline

Builds the compact JSON catalogues in `data/` that feed the 3D universe map.

## Re-running

```
python3 tools/pipeline/build_data.py            # uses cached downloads in data/raw/
python3 tools/pipeline/build_data.py --refresh  # re-download everything
```

Python 3.9+, standard library only (needs `git` on PATH for the two catalogue
clones). Downloads are cached in `data/raw/` (git-ignored, ~450 MB mostly the
HYG repo). The script runs sanity checks (record counts, |xyz| = distance,
Proxima ~1.3 pc, M31 ~0.78 Mpc, Virgo/Coma/Perseus distances, ...) and aborts
before writing anything if one fails. Total output is ~2.5 MB.

Hand-curated inputs live in `curated.py` (famous-star list, approximate galaxy
distances, Local Group dwarfs, the cluster/supercluster list). Edit that file,
not the JSON.

## Coordinate frame (all files)

Sun-centred galactic Cartesian, right-handed: **+x -> Galactic Centre**,
**+y -> l = 90 deg (direction of galactic rotation)**, **+z -> North Galactic
Pole**. `ra`/`dec` are ICRS/J2000 decimal degrees. Units are **parsecs** in
`exoplanets`, `host_systems`, `stars`, `sun_path` and **megaparsecs** in
`galaxies`, `clusters` (1 Mpc = 1e6 pc, same axes). Godot is Y-up: map
(x, y, z) -> Godot (x, z, -y) or similar at load time.

## Outputs and sources

| File | Source | Real or hand-authored |
|---|---|---|
| `exoplanets.json` | NASA Exoplanet Archive TAP, table `pscomppars` | real |
| `host_systems.json` | grouped from the same table | real |
| `stars.json` | HYG Database v4.1 (github.com/astronexus/HYG-Database): V <= 3.0, or within 5 pc, or famous-name list; plus the Sun | real |
| `galaxies.json` | OpenNGC (github.com/mattiaverga/OpenNGC): galaxies with B <= 12.5 and all Messier galaxies; plus ~50 hand-listed Local Group dwarfs / famous objects with positions checked against NED | positions, types, magnitudes, redshifts real; **distances partly hand-authored** (see `dist_src`) |
| `clusters.json` | hand-authored list; positions and redshifts refined by the NED name resolver | hand-authored approximate, NED-refined |
| `sun_path.json` | computed (circular orbit, R0 = 8200 pc, v = 230 km/s, heading l = 90, b = 0) | computed |
| `manifest.json` | per-file source, URL, retrieval date, counts, licence, fallbacks | - |

Galaxy `dist_src` values: `curated`/`hand` = approximate literature distance
typed in by hand; `virgo_member`/`fornax_member` = assigned the cluster
distance; `hubble_flow`/`redshift` = derived from redshift with H0 = 70
(Local Group frame). Hubble-flow distances under ~30 Mpc can be off by 25% or
more because of peculiar velocities.

Supercluster, wall, void and group entries in `clusters.json` are
representative centre points for labelling, not catalogue measurements.

Source availability when last built: CDS SIMBAD and VizieR TAP were
unreachable; NED TAP was reachable but too slow for name queries (the NED
ObjectLookup service is used instead); Gaia and SDSS were reachable but are
not used.

## Credits text (for the in-game credits screen)

> **Astronomical data**
>
> This research has made use of the NASA Exoplanet Archive, which is operated
> by the California Institute of Technology, under contract with the National
> Aeronautics and Space Administration under the Exoplanet Exploration Program.
>
> Star data: HYG Database v4.1 by David Nash (astronexus.com), licensed
> CC BY-SA 4.0.
>
> Galaxy data: OpenNGC by Mattia Verga, licensed CC BY-SA 4.0.
>
> This research has made use of the NASA/IPAC Extragalactic Database (NED),
> which is funded by the National Aeronautics and Space Administration and
> operated by the California Institute of Technology.
>
> Some galaxy and cluster distances and the Sun's orbital path are approximate
> values prepared for this game.

Licence note: HYG and OpenNGC are CC BY-SA 4.0. `data/stars.json` and
`data/galaxies.json` are adapted from them, so those two data files must stay
under CC BY-SA 4.0 with the attribution above (this applies to the data files,
not the game code). If Gaia or SDSS data is added later, add "ESA/Gaia/DPAC"
and the SDSS acknowledgement.

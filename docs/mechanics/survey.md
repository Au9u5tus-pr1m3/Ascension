# Stage 4: Survey

The destination system's map is open. The player studies planets in the habitable zone and sends Descenders down.

> **Changed by Praj on 23 Dec 2026.** The survey is played in the lab, at a table with the world floating over it, not from the bridge. Landing craft are seen leaving and going down to their sites. While teams are down he can guide one live, fly a scout drone, test samples or keep the ship going. **And he can go down himself**: see `landing.md`.

## Orbital scans
- **SUR-01** A planet is scanned in separate passes the player chooses: atmosphere, heat, radio, night-side lights. More may be added by research.
- **SUR-02** Each pass reveals one layer, shown on the 3D planet itself, and costs fuel and in-world time (config).
- **SUR-03** What each pass can reveal:
  - Atmosphere: breathable gases, signs of life chemistry, weather hazards.
  - Heat: surface temperature, volcanism, industrial heat.
  - Radio: artificial signals (a radio-age civilization).
  - Night-side lights: cities or fires.
- **SUR-04** Skipping a pass leaves that layer unknown. Unknown is shown as unknown, never as "nothing there".
- **SUR-05** Several planets can be scanned in one run.

## Descenders
- **SUR-10** The fleet carries 24 Descenders. They launch from the Ark's hangar bays, and the player sees them go down.
- **SUR-11** The player picks each landing site on the 3D planet. Scan layers show what is known about each site.
- **SUR-12** A team on the surface reports in at intervals. At each report the player chooses: push on (more samples, more risk), hold, or pull out.
- **SUR-13** Several teams can be down at once, on one planet or several.
- **SUR-14** Returning teams bring samples to a Cradle and materials to the Ark.

## While teams are down
The player always has something to do. All four exist; they are introduced over the first runs (RUN-20).
- **SUR-20 Sample analysis.** Samples arriving at a Cradle are sorted and tested by hand in a short lab mini-game. A good analysis finds the useful life pieces and flags dangerous samples.
- **SUR-21 More scanning.** The player can scan other planets and land more teams.
- **SUR-22 Fleet upkeep.** Harvesters need sending on fuel runs to gas giants; Forges need pointing at asteroids for materials. Neglect lowers fuel and materials income.
- **SUR-23 Surface events.** A team calls in with a problem or a discovery that needs a quick decision. Events are drawn from a pool by planet type; outcomes depend on scan knowledge and the choice.

## Risks
- **SUR-30 Lost Descenders.** Storms, gravity or hostile life can destroy a team. The risk at a site depends on its hazards and on how far the player pushed. Lost Descenders are not replaced during a run unless a Forge builds one (costs materials and time).
- **SUR-31 Contamination.** A dangerous sample that was not caught in analysis seals that Cradle; everything in it is lost for the run. There are two Cradles.
- **SUR-32 Hidden intelligence.** If the radio and night-side passes were skipped and a civilization is there, a landing can be seen. That raises detection and starts the Understand stage on worse terms.
- **SUR-33 Low fuel.** Every scan, landing and manoeuvre burns fuel. Below the amount needed to return, the game warns; if the player continues, a forced return triggers before the fleet is stranded. The fleet can never be stranded without a warning.

## Fairness
- **SUR-40** Every loss must be traceable to a risk the player could have seen: a hazard shown by a scan, or a scan they chose to skip. No loss comes from a hidden roll alone.
- **SUR-41** A test simulates many surveys with careful play and checks that losses stay within a stated bound (config).

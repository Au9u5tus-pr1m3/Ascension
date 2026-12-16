# Phase 06: Survey I, scans and Descenders

**Status: READY**

## Goal
On the far side the player scans planets in layers, picks landing sites, sends Descenders down and brings samples back. With phase 05 this makes the first complete run that returns something real.

## Read first
`docs/mechanics/survey.md` (SUR-01 to SUR-14, SUR-33, SUR-40) · `docs/mechanics/worlds_and_species.md` (PLN-04, PLN-05, PLN-08) · `docs/mechanics/run.md` (RUN-13, RUN-20, RUN-30, RUN-31) · `docs/mechanics/ark.md` (Stations) · `docs/ui_ux.md` (UI-10 to UI-14, UI-20 to UI-23)

## Build
1. Scan passes (SUR-01 to SUR-05): atmosphere, heat, radio, night-side lights, each drawn as a layer on the 3D planet.
2. Planet surfaces that can carry those layers, generated from planet data, with life visible from orbit where there is life.
3. Fuel as a real limit, with the warning and the forced return (SUR-33, RUN-13).
4. Descenders (SUR-10 to SUR-14): launch from the Ark's hangar bays and visibly go down; site picking on the planet with what is known shown at each site; team reports with push on, hold, pull out; return with samples and materials.
5. Resources in `Core` (RUN-30): knowledge, life pieces, materials, fuel.
6. Samples go to a Cradle. In this phase the Cradle clears them automatically.
7. The tutorial run (RUN-20, RUN-21): one planet, one landing, guaranteed non-intelligent life, taught by doing (UI-50).
8. Bridge station screens for scanning and for Descenders, opened from the space view.

## Do NOT build
Sample analysis by hand, fleet upkeep, surface events, lost Descenders, contamination, hidden intelligence (those are phase 07). The Grove and research (phase 08). Intelligent life.

## Pass tests
- SUR-01 to SUR-05 and SUR-10 to SUR-14, each with a test.
- SUR-04: an unscanned layer is reported as unknown, never as empty.
- PLN-05: every scan layer agrees with the planet's data and its picture. PLN-08: landing sites and their hazards follow from the surface.
- SUR-33: the fleet can never be stranded without a warning, across many simulated runs.
- RUN-20: the tutorial run always meets non-intelligent life and cannot fail.
- A scripted playthrough of a full run that comes home with life pieces.
- All earlier tests still pass.

## Proof
Screenshots: a planet with each scan layer; all layers together; site picking with hazards shown; a Descender leaving the hangar; a team report; the fuel warning. A clip of a landing. A frame-rate note.

## How Praj tests it
1. He starts a new fleet and plays the tutorial run from Listen to home.
2. At the planet he runs each scan and watches the layer appear on the planet itself.
3. He picks a landing site and watches the Descender go down from the hangar.
4. The team reports in; he chooses to push on, then to pull out.
5. He comes home with samples. He judges: could he tell what to do at every step without reading much?
6. On a second run he scans several planets and lands several teams, and watches his fuel.

## Open questions
None.

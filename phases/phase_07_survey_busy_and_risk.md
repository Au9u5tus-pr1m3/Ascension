# Phase 07: Survey II, staying busy, and risk

**Status: READY**

## Goal
While teams are on the surface the player always has something worth doing, and their choices can now cost them. This is the phase that answers Praj's complaint about the old build: no more clicking a button and waiting.

## Read first
`docs/mechanics/survey.md` (SUR-20 to SUR-41) · `docs/mechanics/run.md` (RUN-20) · `docs/ui_ux.md` (UI-20 to UI-23, UI-42)

## Build
1. Sample analysis (SUR-20): the Cradle mini-game, by hand, finding life pieces and flagging dangerous samples.
2. Fleet upkeep (SUR-22): sending Harvesters to gas giants and Forges to asteroids, with visible results in fuel and materials, and the ships seen doing it.
3. Surface events (SUR-23): an event pool by planet type, with outcomes that depend on scan knowledge and the choice. At least 20 events to start.
4. Lost Descenders (SUR-30), including a Forge building a replacement.
5. Contamination (SUR-31), with two Cradles.
6. Hidden intelligence (SUR-32): the landing is seen, and detection rises. Until phase 11 the consequence is a forced, clean withdrawal from that planet.
7. The introduction order (RUN-20): each mechanic arrives on its own run, taught by doing.
8. Alerts for all of it (UI-20 to UI-23).

## Do NOT build
The Understand stage, the Grove, research, the walkable Cradle bay or Operations rooms.

## Pass tests
- SUR-20 to SUR-23 and SUR-30 to SUR-33, each with a test.
- SUR-40: for every way of losing something, a test shows the cause was visible to the player or was a scan they skipped.
- SUR-41: a scripted careful player's losses stay within the config bound over many runs; a scripted reckless player's do not.
- The event pool: every event is reachable, and none can be drawn on a planet type it does not fit.
- UI-42: sample analysis is completable with a controller.
- All earlier tests still pass.

## Proof
Screenshots: the analysis mini-game; a flagged dangerous sample; a Harvester at a gas giant; a Forge at an asteroid; three different surface events; a lost Descender; a sealed Cradle. A clip of a busy stretch with two teams down. A frame-rate note.

## How Praj tests it
1. He plays three runs in a row and notices a new thing to do on each.
2. With two teams down he analyses samples, sends a Harvester for fuel and answers an event, and judges: was he ever just waiting?
3. He skips the radio and night-side scans on purpose and lands anyway.
4. He pushes a team too far on a hazardous site and loses it. He judges: did that feel fair?
5. He lets a dangerous sample through and loses a Cradle.

## Open questions
None. Expect balance tuning in review.

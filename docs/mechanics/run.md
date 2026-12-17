# The run

A run is one trip through a gate and back. Source: `../design/vision-space-view-and-contact.md`, sections 9 to 12.

## Stages
- **RUN-01** A run moves through seven stages in order: Listen, Commit, Arrive, Survey, Understand, Leave, Home. Understand is skipped when the system has no intelligent life.
- **RUN-06 Listen is done from home, before choosing** (decided by Praj, 17 Dec 2026). At Neptune the player may Listen to any of the open gates from the observatory, and Listen is how they choose between them. Commit is then point and plot (SPC-43 to SPC-46) and the flight to the gate, which takes days to years.
- **RUN-02** No stage ends on a timer. A stage ends on a player action (confirming the jump, choosing to leave) or on an event defined in its mechanics file (a Type II escape, a forced recall).
- **RUN-03** The player may choose Leave at any point from Arrive onward. Leaving brings home everything collected so far.
- **RUN-04** A run can end four ways: the player leaves (including a retreat from war, UND-76); a forced recall (gate window ending); a Type II escape; the fleet is lost (a refused recall, or defeat in war against a species near Type 1.5, UND-80).
- **RUN-05** Dead-end destinations (see `arrival_and_type_ii.md`) still give a small reward: a chemical sample, a reading that adds knowledge, or a lesson from Atlas. A run never returns nothing.

## Pressures
These replace timers. Each is always visible to the player.
- **RUN-10 Gate countdown.** Every gate has a window that ends (`gates.md`). It is the main clock on a run.
- **RUN-11 Far-side years.** Time on the far side passes at home at the same rate (`time_and_sleep.md`).
- **RUN-12 Detection.** Rises while the fleet studies or works near an intelligent species (`understand_and_contact.md`), and always at a Type II world.
- **RUN-13 Supplies.** Fuel and Descenders are limited within a run (`survey.md`).

## Difficulty ramp
- **RUN-20** Mechanics are introduced over the first runs, not all at once. Run 1 (tutorial) is **Gate 4**, which has three years left at the start: Listen on a known system, one planet, one scan layer at a time, one Descender landing, guaranteed non-intelligent life, no sleep, and the gate's clock teaching the recall safely (GAT-12). Each later run may add one new mechanic until all are in. The order of introduction is config.
- **RUN-21** Type II cannot occur on run 1. Intelligent life cannot occur before the Understand stage is built and unlocked.

## What comes home
- **RUN-30** Resources: **knowledge**, **life pieces**, **materials**, **fuel**.
- **RUN-31** Life pieces go through a Cradle before the Grove (`survey.md`, `home_research_brain.md`).
- **RUN-32** After a lost fleet or a Type II escape, Lumen commissions a new fleet. Knowledge, life pieces already home, research and upgrades carry over. Anything not yet home is lost, except what the escape pod carried (`arrival_and_type_ii.md`). Two in-world years pass before play resumes in the new fleet, while the minds are moved (THK-09).

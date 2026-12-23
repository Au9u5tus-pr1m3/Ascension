# Gates

The numbers behind these rules (the pi digits, the full schedule, distances and travel times) are worked out in `../lore/sol_calendar_and_gate_schedule.md`. Decided by Praj, 17 Dec 2026. The rules here are binding; that file is the worked example Astra's tests must reproduce.

## Where and when
- **GAT-01** Gates sit ahead of the Solar System along the Sun's path through the galaxy. Each has a fixed position, so the time until the Solar System reaches it is known. A gate never lies on the path itself: it sits **200 AU to the side** of it (config), at a **side angle** around the path.
- **GAT-06 Spacing follows the digits of pi.** The gap in years between one gate and the next is set by the next digit of pi (3, 1, 4, 1, 5, 9, 2, 6, ...): **gap = 10 x 12^(digit ÷ 9)**, rounded to whole years (10, 13, 17, 23, 30, 40, 52, 69, 91, 120 for digits 0 to 9). The same digit sets that gate's side angle: **digit x 36°**. Pi never ends, so there is always another gate.
- **GAT-07 A gate's position is one 3D point**: distance ahead along the path (years left x the Sun's speed, about 47 AU a year), and the 200 AU offset at its side angle. Every figure shown to the player (range, approach angle, bearing, elevation, travel time) is worked out from that point, so the space view, the map and the bridge always agree.
- **GAT-02** Each gate shows a countdown in in-world time: years, decades or centuries (TIM-02), and the time since the gate before it closed.
- **GAT-03 Three gates are observable at all times, and an observable gate is open** (three is config). The moment one closes, the next in the row appears.
- **GAT-04** A gate closes for good when the Solar System passes it, and stays on the map as a record.
- **GAT-08 A gate's life** follows from GAT-03: it appears when the gate three places before it closes, so its life is the sum of its own gap and the two gaps before it. Shortest 30 years, longest 360.
- **GAT-09 The start.** The game begins at the Waking, about the year 202,060 (TIM-06). Gates 0 to 3 are already lost. **Gates 4, 5 and 6 are open, with 3, 43 and 163 years left.** A test builds the schedule from the digits of pi and checks it against the table in the lore file for the first 20 gates.
- **GAT-05** Each gate leads to exactly one destination system, fixed by the game seed. **Gate 4 always leads to the guided first run**: a world with life and no civilisation (RUN-20). Gate 5 is the first that can hold a civilisation.

## Going through, as it is seen from the bridge
Decided by Praj, 23 Dec 2026: he asked for the feeling of a jump in Star Wars, and for the new system to be impossible to miss. The look is our own.
- **GAT-23** One unbroken shot of about 46 seconds: nine to the lip of the ring, two while the stars stretch into lines, sixteen in the tunnel, whose colour goes from home's blue to the far star's own, then a hard stop.
- **GAT-24** The new world hangs whole and dead ahead with its star beside it, and the ship glides in. The star's name and distance from the Sun are written on the glass, then each world is named as it is seen.

## Warnings
- **GAT-10** Warnings come in order: early, urgent, closed. Start at 25% and 5% of the window remaining (config).
- **GAT-11** If the fleet is on the far side when the window ends: a final warning, then a forced recall. Accepting brings the fleet home with what it has. Refusing loses the fleet.
- **GAT-12 Gate 4 teaches the recall, safely** (decided by Praj, 17 Dec 2026; replaces "the first gate cannot close during the tutorial"). Its clock is real and runs out near the end of the guided run. Atlas calls the recall and the fleet comes home with what it has. On this run the recall cannot be refused and the fleet cannot be lost.

## Far-side time
- **GAT-20** Time on the far side advances the home clock at the same rate, so countdowns on the other gates keep running while the fleet is away (`time_and_sleep.md`).
- **GAT-21** A gate the fleet came through stays open until its own window ends; the fleet returns through it.
- **GAT-22 The far-side budget** is the gate's time left less the travel time to reach it (SPC-24). It is shown before the player commits (SPC-43) and throughout the run.

## Closing by the Ascendants
- **GAT-30** After a Type II escape the gate closes at once and is marked on the map as closed, with the reason.

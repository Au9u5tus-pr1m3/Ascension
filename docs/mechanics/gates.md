# Gates

## Schedule
- **GAT-01** Gates sit ahead of the Solar System on the Sun's path. Each has a fixed position, so the time until the Solar System reaches it is known.
- **GAT-02** Each gate shows a countdown in in-world time: years, decades or centuries (TIM-02).
- **GAT-03** There is always at least one open gate ahead. When one closes, a new one is detected further along. Start with three known gates (config).
- **GAT-04** When the Solar System passes a gate, it closes for good and stays on the map as a record.
- **GAT-05** Each gate leads to exactly one destination system, fixed by the game seed.

## Warnings
- **GAT-10** Warnings come in order: early, urgent, closed. Start at 25% and 5% of the window remaining (config).
- **GAT-11** If the fleet is on the far side when the window ends: a final warning, then a forced recall. Accepting brings the fleet home with what it has. Refusing loses the fleet.
- **GAT-12** The first gate cannot close during the tutorial run.

## Far-side time
- **GAT-20** Time on the far side advances the home clock at the same rate, so countdowns on the other gates keep running while the fleet is away (`time_and_sleep.md`).
- **GAT-21** A gate the fleet came through stays open until its own window ends; the fleet returns through it.

## Closing by the Ascendants
- **GAT-30** After a Type II escape the gate closes at once and is marked on the map as closed, with the reason.

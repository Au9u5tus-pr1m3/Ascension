# Time and sleep

## In-world time
- **TIM-01** One in-world clock drives everything: travel, gate countdowns, research, far-side years and sleep. It advances only while the game is open and unpaused, at the chosen speed (SPC-30).
- **TIM-02 The scale of time is vast** (decided by Praj, 16 Dec 2026). This is a civilization of minds that do not age. Journeys to a gate, research and waiting are counted in **years, decades and centuries**. A single sleep can be **hundreds of years** (SLP-01). Rates are config; they must make centuries pass in a way that feels like centuries without making the player wait.
- **TIM-03** The clock is shown to the player at all times.
- **TIM-06 Two calendars, always shown together** (decided by Praj, 17 Dec 2026). **Earth years**: a plain count that never resets (the game starts about 202,060). Noah is from 2052, so Atlas always gives him this. **The Sol date**: the Sun's angle on its current lap of the galaxy, in radians, written `GY 21 · 2.141 555 778 rad`. One radian is exactly 36,000,000 Earth years, so the three groups after the point are 36,000 years, 36 years and about 13 days. Sol angle = 2.136 + (Earth year − 2052) ÷ 36,000,000 (the anchor is config). It is the official calendar of the present.
- **TIM-07 Ship time.** During a run the fleet also keeps its own count of what it has lived through, shown beside the home clock.
- **TIM-04** Closing the game freezes the clock. Nothing advances while the game is closed.
- **TIM-05** A separate counter records total real time with the game open, for HOM-34 only.

## Far-side years
- **TIM-10** Time spent on the far side passes at home at the same rate. On return the home clock has advanced by the length of the run.
- **TIM-11** While the fleet is away, home continues: research progresses and the Solar System moves along its path, so other gates' countdowns run down and can close.
- **TIM-12** Before leaving for a gate, and at any time on the far side, the player can see what staying longer will cost at home (which gates will have closed).
- **TIM-13** The Republic does not notice the fleet's absence. There is no suspicion mechanic.
- **TIM-14 Time runs slower near very heavy objects.** Close to a black hole, one year for the fleet can be up to seven at home (config), never the other way round. A neutron star gives about 1.2 to 1; a planet gives nothing worth showing. Where this applies, the far-side display shows both rates and TIM-12 uses the home rate.

## Sleep
Decided by Praj, 16 Dec 2026: **sleep is only a way to wait or skip time.** It is not a need and carries no penalty. In the story the player sleeps because theirs is the original, unaltered human mind, still adjusting to a synthetic body; in play it is how they pass time.
- **SLP-01** The player can sleep in their quarters to skip in-world time. They choose how long, or "until the next thing that needs me" (an arrival, a team report, research finishing). **Sleeps are long: years, and sometimes hundreds of years.** (This replaces the earlier "a couple of hours".)
- **SLP-02** While asleep, in-world time runs very fast and a bar shows the years passing. Everything continues: travel, gate countdowns, teams on a planet, research, detection.
- **SLP-03** **The player is always woken for anything important.** Every alert in `../ui_ux.md` (UI-20) wakes them, at once, at 1x speed.
- **SLP-04** There is no tiredness, no sleep meter and no cost for never sleeping. **On a voyage, sleep is the only way to hurry time** (Praj, 23 Dec 2026): the rest of the leg goes by in about fifteen seconds, and he is woken just before braking.
- **SLP-05** He sleeps in his own bed, and is seen lying down, sleeping and getting up. The days pass on a thin line low in the picture, and the sky turns in his windows. He can wake early with the same key.
- **SLP-06** While asleep, the player may see a returning memory of Earth before the Upload (decided by Praj, 16 Dec 2026; STO-05 in `opening_story_and_crew.md`). Otherwise: a simple, calm sleep view with the time bar. A memory never delays waking for an alert (SLP-03).

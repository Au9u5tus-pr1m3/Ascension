# Sol calendar and gate schedule (v1, 17 Dec 2026)

> **Copied into the repo on 17 Dec 2026 from the Ascension project on claude.ai** (`lore/sol-calendar-and-gate-schedule.md`), where Praj decided it in another chat. **Folded into `docs/mechanics/` on 17 Dec 2026** (`gates.md`, `time_and_sleep.md`, `space_and_map.md`, `run.md`, `listen.md`). The mechanics files are binding; this file holds the worked numbers their tests must reproduce. Settled with Praj the same day: Noah was uploaded by force in 2053 to 2055 and shelved in 2061 (both true); Listen is done from home before choosing a gate; Gate 4 teaches the recall safely; every figure shown is real and only the 3D view is compressed.

**What this is.** The game's timekeeping and the rule that places every Entropy Gate in time. Decided with Praj on 17 Dec 2026. Where this doc and `humanity-timeline.md` disagree on gate dates, this doc wins.

## 1. Two clocks

| Clock | What it is | Where it shows |
|---|---|---|
| **Earth years** | Plain count of years passed in the Solar System (CE, never reset) | Everywhere, beside the Sol date. Noah is from 2052, so Atlas always gives him this. |
| **Sol date** | The Sun's angle on its current lap of the galaxy, in radians | The official calendar of the present |

During a run the fleet also has its own ship time (what it actually lived through). Far-side years count at home.

## 2. The galactic year

- The real galactic year is not known exactly (estimates run 220 to 250 million years). The game fixes it by decree.
- **1 galactic year (GY) = 72,000,000 x pi Earth years** (about 226,194,671).
- A lap is 2 pi radians, so **1 radian = exactly 36,000,000 Earth years**.
- 1 Earth year = 365.25 days.
- We are in **GY 21** (the Sun is about 4.6 billion years old).
- Check against real physics: with the Sun 26,700 light-years from the galactic centre this gives an orbital speed of about 222 km/s, inside the measured range. The Sun covers about **47 AU per year**.

## 3. Reading a Sol date

`GY 21 · 2.141 555 778 rad`

| Group | Unit | Earth time |
|---|---|---|
| 2 | radian (rad) | 36,000,000 years |
| 141 | milliradian (mrad) | 36,000 years |
| 555 | microradian (µrad) | 36 years |
| 778 | nanoradian (nrad) | about 13 days |

**Conversion:** Sol angle = 2.136 + (Earth year − 2052) ÷ 36,000,000.

**Anchor:** 2052 CE = 2.136 000 000 rad. Pinned by Claude (the Sun is roughly a third of the way through lap 21); adjustable.

The lap ends at 2 pi (6.2831853...), a number with no final digit, so the calendar never closes exactly. The halfway point of a lap is exactly pi.

## 4. Timeline in both scales

| Event | Earth year | Sol date (GY 21) |
|---|---|---|
| Noah's warning; "I chose this" | 2052 | 2.136 000 000 |
| Mira merges, first on the public record | 2060 | 2.136 000 222 |
| Noah shelved | 2061 | 2.136 000 250 |
| The Upload begins | 2150 | 2.136 002 722 |
| Republic of Sol founded | c. 2400 | 2.136 009 667 |
| Swarm begun | c. 3000 | 2.136 026 333 |
| Earth silent | c. 9000 | 2.136 193 000 |
| Type II reached | c. 12,000 | 2.136 276 333 |
| Mira woken | c. 102,060 | 2.138 778 000 |
| The Ceiling measured | c. 150,000 | 2.140 109 667 |
| Mira finds the gate light | c. 192,060 | 2.141 278 000 |
| Noah's mind recovered | c. 201,060 | 2.141 528 000 |
| Mira shelves herself | c. 201,960 | 2.141 553 000 |
| Solar System reaches Gate 0 | c. 201,984 | 2.141 553 655 |
| **The Waking, game starts** | **c. 202,060** | **2.141 555 778** |

All of human history since 2052 has moved the Sol date by about 5.6 milliradians.

## 5. Gate spacing: the digits of pi

The Ascendants placed the gates along the Sun's path. The gap between one gate and the next is set by the next digit of pi (3, 1, 4, 1, 5, 9, 2, 6, ...):

**gap in years = 10 x 12^(digit ÷ 9)**

| Digit | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|---|---|---|---|---|---|---|---|---|---|---|
| Years | 10 | 13 | 17 | 23 | 30 | 40 | 52 | 69 | 91 | 120 |

- Minimum gap 10 years, maximum 120, and digits 0 to 5 all give 10 to 40 years.
- Pi never ends and never repeats, so there is always another gate ahead.
- **Mira's discovery:** the gaps look random until the ratios between them are compared, and pi falls out. Nature does not write pi, so the gates are artificial. The first three gaps (3, 1, 4) were passed before Noah woke; one of her recordings can reveal this.

## 6. Gate life

- **Three gates are observable at all times, and an observable gate is open.** (Praj: at least three observable; exactly three is Claude's assumption.)
- **A gate closes when the Solar System passes it.**
- The moment one closes, the next one in the row appears.
- So a gate appears when the gate three places before it closes, and
  **life of gate n = gap(n−2) + gap(n−1) + gap(n)**.
- Shortest possible life 30 years, longest 360.
- A gate's time left is the **run budget**: if it closes mid-run the fleet is recalled (existing rule).
- Each gate on the map shows time since the previous gate closed and time until this one closes.

## 7. Gate schedule

The count starts about 76 years before the Waking, so four gates are already lost when Noah wakes.

| Gate | Pi digit | Gap (yrs) | Appears and opens | Closes | Life (yrs) | Sol date at closing |
|---|---|---|---|---|---|---|
| 0 | start | none | before the count | 201,984 | n/a | 2.141 553 655 |
| 1 | 3 | 23 | before the count | 202,006 | n/a | 2.141 554 291 |
| 2 | 1 | 13 | before the count | 202,020 | n/a | 2.141 554 657 |
| 3 | 4 | 30 | 201,984 | 202,050 | 66 | 2.141 555 495 |
| **The Waking** | | | | **202,060** | | **2.141 555 778** |
| **4** | 1 | 13 | 202,006 | 202,063 | 57 | 2.141 555 861 |
| 5 | 5 | 40 | 202,020 | 202,103 | 83 | 2.141 556 966 |
| 6 | 9 | 120 | 202,050 | 202,223 | 173 | 2.141 560 299 |
| 7 | 2 | 17 | 202,063 | 202,240 | 177 | 2.141 560 782 |
| 8 | 6 | 52 | 202,103 | 202,293 | 190 | 2.141 562 238 |
| 9 | 5 | 40 | 202,223 | 202,332 | 110 | 2.141 563 342 |
| 10 | 3 | 23 | 202,240 | 202,355 | 115 | 2.141 563 978 |
| 11 | 5 | 40 | 202,293 | 202,395 | 102 | 2.141 565 083 |
| 12 | 8 | 91 | 202,332 | 202,486 | 154 | 2.141 567 612 |
| 13 | 9 | 120 | 202,355 | 202,606 | 251 | 2.141 570 945 |
| 14 | 7 | 69 | 202,395 | 202,675 | 280 | 2.141 572 864 |
| 15 | 9 | 120 | 202,486 | 202,795 | 309 | 2.141 576 198 |
| 16 | 3 | 23 | 202,606 | 202,818 | 212 | 2.141 576 834 |
| 17 | 2 | 17 | 202,675 | 202,835 | 160 | 2.141 577 316 |
| 18 | 3 | 23 | 202,795 | 202,858 | 63 | 2.141 577 952 |
| 19 | 8 | 91 | 202,818 | 202,949 | 131 | 2.141 580 481 |
| 20 | 4 | 30 | 202,835 | 202,979 | 144 | 2.141 581 319 |

Later gates follow the same rule from the next digits of pi. The first 47 gaps span about 2,470 years.

**At the Waking** gates 4, 5 and 6 are open, with 3, 43 and 163 years left.

## 8. The first expedition (Gate 4)

- Gate 4 has **3 years** left when Noah wakes (Praj: 3 is fine).
- **The fleet can travel at up to 1% of light speed** (about 630 AU per year).
- Gate 4 is about 245 AU away (140 AU ahead, 200 AU to the side), roughly **136 days** at full speed.
- That leaves about 2.6 years for the far side and the return.
- Gate 4 always leads to the guided first run: a life-only world, no civilisation, no sleep. The tight clock teaches the recall rule.
- Gate 5 (43 years left) is the first gate with room for a civilisation.

## 9. Time slowing near heavy objects

- Time runs slower near the heavy object: 1 year for the fleet there can be 7 years at home, never the other way round.
- A planet cannot do this (Jupiter's effect is under a second per year). A 7-to-1 ratio needs a black hole, with the fleet about 2% above its horizon. A neutron star gives roughly 1.2 to 1.

## 10. Distance, angle and travel time

- **The fleet parks in orbit around Neptune.** Parking costs no fuel, the atmosphere is hydrogen and helium to skim, the Sun's pull is weak at 30 AU, and a mining fleet there fits Lumen's cover story. Slingshots are worthless at 1% of light speed.
- **All gates lie in the same patch of sky:** along the Sun's direction of travel, toward Cygnus, about 60° above the plane of the planets.
- **Pass distance: 200 AU.** The Sun cannot fly through a gate, so each gate sits 200 AU to the side of the Sun's path. (Claude's figure, accepted by Praj as long as the maths adds up.)
- **Sol date to distance:** 1 µrad = about 1,690 AU along the path; 1 nrad = about 1.69 AU. Shortcut: distance ahead = years left x 47 AU.
- **Range** = √(distance ahead² + 200²).
- **Approach angle** = how far the gate sits off the Solar System's heading = atan(200 ÷ distance ahead). It runs from near 0° (dead ahead) to exactly 90° (abeam) at the moment the gate closes.
- **Travel time:** the fleet moves at 632 AU per year and the gate drifts toward abeam at 47 AU per year, so the fleet aims at where the gate will be. For far gates this is close to range ÷ 680.
- **Far-side budget** = time left − travel time.
- **Side angle (from pi):** each gate sits 200 AU off the Sun's path at a fixed side angle, like an hour on a clock face around the path. **side angle = pi digit x 36°**, using the same digit that sets the gate's gap. Gate 0 is at 0°. Looking along the direction of travel: 0° = galactic north, 90° = toward the galactic centre, 180° = galactic south, 270° = away from the centre.
- **A gate's full 3D position** is three numbers: distance ahead, the 200 AU pass distance, and the side angle. In the engine each gate is stored as a 3D point (ahead, 200 x cos(side), 200 x sin(side)) and every angle shown to the player is worked out from that point, so the space view, the map and the bridge readout always agree.
- **Bearing and elevation from the bow:** one angle is not enough in 3D. The bridge shows bearing (around the ship's orbit, sweeping 0° to 360° once per orbit) and elevation (up or down from the orbit's plane). Bearing 0° is the launch window (every six days at Triton's distance); the ship pitches to the elevation as it leaves.

| Gate | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Side angle | 0° | 108° | 36° | 144° | 36° | 180° | 324° | 72° | 216° | 180° | 108° |

| Gate | 11 | 12 | 13 | 14 | 15 | 16 | 17 | 18 | 19 | 20 |
|---|---|---|---|---|---|---|---|---|---|---|
| Side angle | 180° | 288° | 324° | 252° | 324° | 108° | 72° | 108° | 288° | 144° |

At the Waking the open gates sit at 36° (Gate 4), 180° (Gate 5) and 324° (Gate 6). The side angles are a second pi pattern for Mira to have noticed.

| Gate at the Waking | Ahead | Range | Approach angle | Travel time | Far-side budget |
|---|---|---|---|---|---|
| 4 | 141 AU | 245 AU | 55° | 136 days | 2.6 years |
| 5 | 2,008 AU | 2,017 AU | 5.7° | 3.0 years | 39.8 years |
| 6 | 7,636 AU | 7,639 AU | 1.5° | 11.2 years | 151.6 years |

Neptune's own position shifts the range to a near gate by up to 15 AU either way.

## 11. Navigation: point and plot (Commit stage)

A small, aesthetic interaction with no fail state. The ship does the maths; the player only points and confirms.

1. **Point.** The player turns the reticle onto a gate's light, or picks the gate on the map.
2. **Lock.** The reticle snaps on and the readouts roll in one at a time with the thinkers' beep: bearing, elevation, range, approach angle, travel time, closes in, far-side budget.
3. **Plot.** A course line draws from Neptune orbit to the intercept point, slightly ahead of where the gate appears, because the gate drifts while the fleet flies.
4. **Window.** The bearing counts down to 0° as the ship comes round Neptune. Time can be sped up.
5. **Commit.** Hold to confirm at 0°, then boosters and the jump.

Bridge readout (bearing and elevation values are examples): `GATE 4 · BEARING 312° · ELEV +24° · RANGE 245 AU · 136 DAYS · CLOSES 3.0 Y · FAR SIDE 2.6 Y`

## Still open
- Whether the map shows exactly three gates or sometimes more.
- Whether the 2.136 rad anchor for 2052 stays.
- How the 1.3-billion-year offset in `gate-travel-time-dilation-offset.md` relates to the years that pass at home on a normal run.

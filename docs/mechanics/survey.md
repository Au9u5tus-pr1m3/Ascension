# Stage 4: Survey

**The goal: the Grove needs five kinds of life to start, so there are five empty places on the rim of the table, for water, light, heat, depth and dark, and the player fills as many as he can before the gate closes or the fuel runs out.**

The survey is played by hand at the round table in the lab. The world floats over it, 1.3 m across, lit by its own star, with its clouds and storms moving. Everything is done on the globe and on the rim, not in panels. While crews are down he can guide one, fly the scout drone, test samples, keep the ship going, or go down himself (`landing.md`).

> **Changed by Praj on 23 Dec 2026** ("show us in the lab first", "show the landers going down", "make it fun and strategic"). Built the same day in `src/Core/Survey`, `src/Stations/Survey` and `src/Expedition/SurveyStage.cs`. All numbers are in `data/survey_rules.json`, those of the small ground on the table (SUR-28) in `src/Core/Survey/GroundPlay.cs`. So far only scripts have played it, no person.

## Orbital scans
- **SUR-01** The player looks at a world in four separate ways: air, heat, radio and the night side. Each is a lens on the left of the rim. He takes one, swings its ring over the globe and lets go. More may be added by research.
- **SUR-02** A pass reads only the band under its ring (21 degrees wide, 28 with a good gyroscope) and paints that layer on the globe there. It costs fuel and in-world time, and both are shown before he lets go (config).
- **SUR-03** What each way of looking can tell:
  - Air: poison, dust, whether anything breathes. It speaks for water and light.
  - Heat: vents, quakes, cold, and how much there is. It speaks for heat.
  - Radio: the echo of the ground: tides, thin ice, how deep things lie. It speaks for depth. In a world with a civilization it also hears them.
  - Night side: large animals, and what kind of life it is. It can name any of the five.
- **SUR-04** What was not looked at stays unknown and is called unknown ("air never scanned"), never "nothing there".
- **SUR-05** There are four worlds in the system: the living world, the ice moon, the ember world and the giant. The smaller ones hang behind the globe with the signs of what could live there. The ship can be taken to another one for fuel and days. Nobody can stand on the giant; it is only fuel (SUR-22).
- **SUR-06** One layer over a place gives a trace. Two layers that agree make it a place where a craft can land.
- **SUR-07** A layer can come back blurred. A blurred layer names a danger without saying how bad it is. A second pass over the same band clears most of it.
- **SUR-08** Every lens, place, world and sample shows by its sign which of the five it could fill: bright when it is sure, faint when it is only possible. Pointing at one of the five lights up where that kind of life would feel at home.
- **SUR-09** Storms drift over the globe, one degree a day, and a broken line shows where they will be. A place can be safe this week and not the next, and he may wait for that.

## Descenders
- **SUR-10** The fleet carries 24 Descenders. Four are fitted out for a survey and stand in a tray on the right of the rim, each plainly different: all-round, armoured, deep sampler, long stay. The hangar job can change that. Everybody sees them go: the real craft drops past the lab's windows with its engines lit, and its light runs down the globe, flares in the air and lands. The same on the way back up.
- **SUR-11** He picks a craft up and sets it down on a place on the globe. Held over a place, it shows the chance that something goes wrong there. The card beside the globe says why.
- **SUR-12** A crew calls in at the end of each round (42 days). He says: once more (more finds, more risk), take them yourself (SUR-24), wait two weeks, or up.
- **SUR-13** Several crews can be down at once, four at most.
- **SUR-14** Returning crews bring their samples to the bench in the lab. The craft needs time before it can go again.
- **SUR-15** The days run by themselves at a calm pace, faster when nothing is due soon, and stop for every decision. Space lets them run.

## While teams are down
The player always has something to do, and never waits longer than about 40 seconds.
- **SUR-20 Sample analysis.** At the sealed cell in the lab he warms, lights or presses a sample with his own hand and watches what it does; with a good fibre arch he can also watch it in the dark. A test puts itself away when it has given its answer, and leaves a few words of what was seen. Each sample can only stand so many tests. He then sends it to a Cradle, the archive or the furnace. The bench says how likely it is that a good-looking one is still dangerous, and which test would have told.
- **SUR-21 More scanning.** He can go on looking, land more crews, or take the ship to another world.
- **SUR-22 Fleet upkeep.** A Harvester can be sent to the giant for fuel, twice at most. Once, while crews are out, the hangar asks for his hands: what he fits there decides what the four craft are good at, and mends them.
- **SUR-23 Surface events.** A crew calls in with a problem or a discovery and waits for his answer. Events are drawn by the kind of ground; what was looked at beforehand lowers the risk of the choices it helps with. Damage is paid in full whatever he answers.
- **SUR-24 Guiding a crew.** When a crew calls, he can take their next stretch himself, through their crawler. Finds he reaches go into their cases; a wrecked crawler damages the craft. Where the ground of a world is built he looks out of the crawler's own eyes (`landing.md`, LND-42); elsewhere he leads it over the small ground on the table (SUR-28).
- **SUR-25 The scout drone.** It can fly over a place once, for a little fuel and five days. It finds the dangers and marks what is worth collecting. Crews and he himself find marked things first, and known dangers count for less. He flies it himself: through its own eyes where the ground is built (LND-41), over the small ground on the table elsewhere.
- **SUR-26 Going down himself.** He takes one of the four craft from the hangar, alone. What he carries home goes to the bench. If he falls, what he carried is lost and he wakes in the pod.
- **SUR-27 The jar.** When something living takes one of the five places, he turns round from the bench and sees its jar on the table fill.
- **SUR-28 The place on the table.** For the scout and the crawler the globe goes out and a round piece of the place itself stands up on the table. Whatever nobody has looked at is dark glass with lines of equal height; where light has been, the ground has its own colours.
  - The scout's light goes where he points and finds whatever it rests on, good or bad. It flies for 42 seconds.
  - The crawler walks while he holds the button and stands still when he lets go. Beside a find, standing still takes it: two at most. Its charge lasts 75 seconds, and it has to come home.
  - Every danger that is known lies there as a ring and shows when it is about to strike: walk round it, wait it out, or on thin ice keep moving. In a quake the crawler has to stand still.

## Risks
- **SUR-30 Lost Descenders.** Storms, ground or hostile life can damage a craft; one that is damaged already can be lost. The risk at a place depends on its dangers, on the craft, on what is known, and on how long the crew has been pushed. A lost craft is not replaced during a run. Nobody dies: the crew come up as signal.
- **SUR-31 Contamination.** A dangerous sample that is sent to a Cradle seals it, and everything in it is lost for the run. There are two Cradles, with three places each.
- **SUR-32 Hidden intelligence.** If the radio and night-side passes were skipped and a civilization is there, a landing can be seen. That raises detection and starts the Understand stage on worse terms. Nobody lives in the system of the first expedition.
- **SUR-33 Low fuel.** Every pass, landing and passage burns fuel. The fuel for the way home is kept back and shown on the rim. Below that the game warns and refuses once; if the player insists, a forced return begins. The fleet can never be stranded.
- **SUR-34 Waiting samples die.** A living sample keeps for a limited time at the bench. The sign on the tray says when one is dying.
- **SUR-35 The gate closes.** The days left stand on the rim beside the fuel. He is warned when a quarter and when a twentieth of them is left. At the end everybody is called up, whether he agrees or not.

## Fairness
- **SUR-40** Every loss must be traceable to a risk the player could have seen: a hazard shown by a scan, or a scan he chose to skip. No loss comes from a hidden roll alone.
- **SUR-41** A test simulates many surveys and checks that losses stay within a stated bound (config): `src/Test/SurveyTests.cs`. A first-timer who follows the hints makes about six landings and fills two or three of the five in 35 to 40 minutes; careful play fills three or four, and all five about one time in six.
- **SUR-42** The first time he needs a thing, the table shows it: the thing itself breathes light and two words stand beside it ("Take a lens", "Take a craft"). Atlas says each thing once, in one line.
- **SUR-43** The way home is always open: the days on the rim ask whether to go. When enough is filled, or nothing more can be paid for, the table offers it by itself.

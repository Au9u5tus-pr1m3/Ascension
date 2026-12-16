# Stage 5: Understand, then contact, infiltration or war

Species are generated as described in `worlds_and_species.md` (SPE-01 to SPE-23). Only when a system has intelligent life below Type II (from pre-radio peoples up to about Type 1.5). The fleet starts hidden. **War is never the first move.**

## Staying hidden
- **UND-01** The fleet is undetected at the start, unless Survey gave it away (SUR-32).
- **UND-02** A detection level rises with what the player does: closer orbits and probes learn faster and raise it faster. Parking far away and listening raises it slowly or not at all.
- **UND-03** How easily a species detects the fleet depends on its technology.
- **UND-04** If detection reaches its threshold before the player has chosen an approach, the species reacts according to its own culture and technology: some hail, some hide, some attack. The player must answer with what they know so far.

## Gathering language
A species' language reaches the fleet as **signal**: radio for a radio-age species, and vibration (speech, drums, machinery, picked up by probes) for one without radio. There is no filmed footage anywhere in decoding; everything is generated from the species' language (SPE-06).
- **UND-10** A radio-age species leaks radio signals that can be recorded from a safe distance.
- **UND-11** A pre-radio species has no radio. The player must send hidden probes close to pick up vibration, which raises detection.
- **UND-12** Collecting signal takes in-world time. The more varied the sources, the more the player has to work with.

## Decoding
Decided by Praj, 16 Dec 2026: decoding is a **code-breaking mini-game** on the collected signals, and the player does not have to finish the language alone.
- **UND-20** A signal is shown and heard as patterns of sound. The player breaks the code by working out, from how patterns repeat and combine, which pattern stands for what. A few meanings are given or easy; the rest are deduced.
- **UND-21** Each correct deduction raises **understanding** of the language (0 to 100%). A wrong one costs nothing but the attempt.
- **UND-22** **The handover.** Once the player has broken enough of the code (config; start at 25% understanding), they can pass the work to the ship's language experts, who are **thinkers** (see `../lore/canon.md`, Words). The thinkers then raise understanding on their own over in-world time. The player can keep helping to speed it up, or leave them to it.
- **UND-23** Understanding is never perfect. Around 60% opens contact and around 80% opens infiltration (config). The last stretch is slow, so going in early with gaps is a real choice.
- **UND-24** **Never hectic.** There is no timer inside the mini-game. In-world time keeps running while the player solves, but nothing bad comes from thinking time: detection rises only from what the fleet sends out or how close it parks (UND-02), never from how long decoding takes. The gate's countdown still applies to the run as a whole.
- **UND-25** Contact research makes decoding faster, gives hints, and speeds the thinkers.

## What else to study
Each has its own 0 to 100% understanding and its own sources (signals, probes, orbital observation, samples).
- **UND-30 Technology and weapons.** Sets the war odds and how fast they detect the fleet.
- **UND-31 Culture and beliefs.** Sets the contact odds. Required for infiltration.
- **UND-32 Politics and factions.** Shows whether they are one people or many, and lets the player choose whom to approach.
- **UND-33 Biology.** Shows which life pieces they carry, and what an imitation sleeve must look like.

## Choosing an approach
- **UND-40** Three approaches: contact, infiltration, war. The player can also leave.
- **UND-41** Each approach shows its odds as a percentage, with the few factors pushing it up or down named beside it (for example "language 80%", "weapons unknown").
- **UND-42** An unknown factor counts against the odds and is shown as unknown, so the player can see what to study next.
- **UND-43** War cannot be chosen until contact has been tried and failed, or the species has attacked first.

## Contact
- **UND-49** Contact conversations are **generated from the species' traits by rules** (decided 16 Dec 2026), never hand-written per species. What they say, what they ask for, what offends them and what moves them all follow from SPE-01. The rules are **OPEN** and need a design session.
- **UND-50** A staged conversation of a few rounds. In each round the player picks what to say or offer from options that their understanding has unlocked.
- **UND-51** The species' mood is shown and shifts visibly after each round.
- **UND-52** Success brings the most knowledge and that world's life pieces, freely given, and is required for some Brain nodes (`home_research_brain.md`).
- **UND-53** Failure ends the talks. The player then chooses: leave with what they have, or go to war.

## Infiltration
- **UND-60** Available only for an Earth-like species below Type I, and only when language and culture understanding are both high (config; start at 80%, UND-23).
- **UND-61** Crew go down in sleeves made to imitate the species (needs biology understanding). The player never goes.
- **UND-62** The player gives agents objectives and makes the call when their cover is tested. Outcomes depend on understanding.
- **UND-63** Success brings life pieces and knowledge without the species ever knowing. A blown cover raises detection sharply and can end in UND-04.

## War
- **UND-70** A campaign for control of the planet across several steps, fought and shown from orbit.
- **UND-71** The planet's surface changes subtly as it goes: lights going out, a distant flash. Nothing graphic.
- **UND-72** War costs ships, fuel and materials, yields life pieces but little knowledge, and cannot unlock the Brain nodes that need contact.
- **UND-73** The fleet can lose. A lost war loses the fleet (RUN-04).
- **UND-74** War with a species closes any future contact with it.
- War is the largest system here and is built last. Its steps are not yet designed: **OPEN**.

# Worlds and species: how they are generated

Decided by Praj, 16 Dec 2026: planets are generated **from their data**; intelligent species are **built from linked traits**; their people are **glimpsed, never seen clearly**. This file is a first version. Items marked OPEN need a design session before the phase that uses them.

Everything here follows the general rules for generators in `AGENTS.md` section 7: seeded, bounded, and tested over many samples.

## Planets
Planets are only ever seen from orbit. The player never lands.

- **PLN-01 Inputs.** A planet is described by numbers: its star's type, output and colour; its orbit; its mass and radius; its atmosphere (gases and pressure); how much water it has; its age and tilt. For a catalogued planet the real values are used, and the seed fills only what the catalogue does not give. For a generated planet the seed gives all of them, within ranges set in config.
- **PLN-02 Derived facts.** From the inputs the game works out: surface temperature, whether water is ice, liquid or vapour, ocean coverage, ice caps, cloud cover, volcanism, and the kind of world it is (rocky, ocean, ice, desert, lava, gas giant, ice giant). The kind is a label that follows from the numbers. It is not a template that is picked first.
- **PLN-03 Surface.** What the player sees is generated from those facts: where the oceans, land, ice and cloud are, and their colours. The star's colour tints the light. Two planets with different numbers never look the same, and the same seed always gives the same planet.
- **PLN-04 Life from orbit.** If a planet has life, it shows in ways that agree with its data: the colour and spread of vegetation follow the star's light and the climate. If it has a civilization, there are night-side lights for a people with fire or cities, and none for a people without.
- **PLN-05 One source of truth.** Every scan pass (SUR-01), every landing-site hazard (SUR-11) and everything Listen can reveal (LIS-11) reads from the same planet data as the picture does. A scan can never contradict what the planet looks like.
- **PLN-06 Plausible.** No planet may break physics the player would notice: no liquid oceans on a world too hot or cold for them, no thick atmosphere on a world too small to hold one, no surface on a gas giant, no life where the data rules it out. A test generates at least 10,000 planets and checks every rule.
- **PLN-07 Variety.** A test checks that across many seeds every kind of world appears, and no single kind dominates beyond a config share.
- **PLN-10 The tree world.** One world is not generated like the rest: a 99% match for Earth with real trees and no people (HOM-40). Its place in the game is fixed by the seed, and it cannot be reached before the config point. No other world may have trees.
- **PLN-08 Landing sites.** Sites offered on a planet come from its surface: coast, plain, mountain, ice, and so on, each with hazards that follow from the terrain and weather there.

## Intelligent species
For systems with intelligent life below Type II. Canon: life on the far side is not human but close to human, with an independent origin.

- **SPE-01 Built from trait groups.** Each species has: **biology** (body plan, size, senses, what they breathe and eat); **how they organise** (one world state, rival nations, city states, clans, nomads); **what they hold sacred** (ancestors, the sky, their star, the sea, numbers, silence, and so on); **how they see strangers** (curious, fearful, welcoming, hostile, expecting visitors); **their place in history** (at peace, at war among themselves, recovering from a collapse, on the edge of one); and **technology** (from pre-radio up to about Type 1.5, including weapons). All four of the middle groups matter to play (decided 16 Dec 2026).
- **SPE-09 Bodies: anything upright.** Species share only the outline of a walking, tool-using being. Proportions, limbs, senses and size vary widely, following their planet (decided 16 Dec 2026). This is the working reading of canon's "not human but close to human".
- **SPE-02 Traits are linked, not rolled separately.** The planet shapes biology; biology and planet shape society; society and history shape beliefs; all of them shape technology and temperament. The links are data tables in config. No trait is chosen without reference to the ones it depends on. Example: a world under a dim red star gives large-eyed people adapted to low light.
- **SPE-03 No nonsense.** A list of contradictory combinations is kept in config and never generated. A test generates at least 10,000 species and checks none is contradictory.
- **SPE-10 Similar species exist.** Two species may resemble each other, in body or in ways, especially on similar worlds. Resemblance is allowed and can be something the player notices and uses; only an exact duplicate is ruled out.
- **SPE-04 Everything learnable is generated.** Each thing the player can study (UND-30 to UND-33) corresponds to real generated traits. The odds for contact, infiltration and war (UND-41) are computed from those traits and from how much the player has understood. Nothing is a bare random number.
- **SPE-05 Behaviour follows from traits.** Technology decides whether they leak signals (UND-10, UND-11) and how easily they detect the fleet (UND-03). Temperament and beliefs decide how they react if they detect it (UND-04) and how contact rounds go (UND-51).
- **SPE-06 Language.** Each species has a generated language: its own original symbols and sounds, each with a fixed meaning, the same across everything of theirs the player records. Its vocabulary reflects the species' traits (UND-28). A test proves every generated language can be decoded to the handover point (UND-37).
- **SPE-07 Life pieces.** Each species carries specific life pieces, fixed by the seed (HOM-33).
- **SPE-08 Deterministic.** The same seed gives the same species.

### The pool of civilisations (decided by Praj, 17 Dec 2026)
- **SPE-25 About 1,000 civilisation types, made in advance.** Intelligent species are not invented while the game runs. Before release, the rules above (SPE-01 to SPE-03) are used to generate a pool of about 1,000 civilisation types (config), each a complete, fixed set of traits with its vocabulary and settlements. Every one is checked by tests, and broken or dull ones are thrown out. The pool ships with the game as data. The generator and its tests stay in the build so the pool can be made again.
- **SPE-26 The world around them is procedural.** The star system, the planets and the planet itself are still generated (PLN-01 to PLN-03). Each civilisation type states what kind of world it can live on (gravity, star, climate, habitat), because its biology follows its planet (SPE-02). The game places a type only on a generated planet that fits. A test proves no type is ever placed on a planet that contradicts its traits.
- **SPE-27 A different name and a different star each time.** A civilisation's name is generated when it is placed, from the sounds of its own language (SPE-06), and is shown, never spoken (STO-17). So the same type met by two players has a different name, star system and planet. Within one playthrough a type is never used twice.
- **SPE-28 Special civilisations.** About 20 to 30 civilisations are written by hand (`docs/story/`), each with its own fixed, fully voiced Atlas dialogue. They are placed by the seed like the rest and are rare. For every other civilisation Atlas speaks from the shared clips (STO-16 to STO-19).

## Non-intelligent life
- **PLN-09** Creatures are shown as **silhouettes** only, and **Atlas describes them** in a line or two (decided 16 Dec 2026). The silhouette and the description are generated from the creature's traits, which follow from its planet in the same way a species' biology does (SPE-02). No detailed creature models.

## How their people appear
- **SPE-20 Glimpsed, never clear.** The player meets a species through signals and at a distance: sound, their buildings, machines and lights seen from orbit, and at most silhouettes or far-off figures. **Nothing relies on filmed or hand-made footage**, since that cannot be generated for a generated species. Never a clear, close view of a face or body, at any point in the game, including contact.
- **SPE-21** What is glimpsed agrees with the species' biology (SPE-01): their size, their outline, how they move.
- **SPE-22** They are near-human in outline, as canon says, but never simply humans.
- **SPE-23** This also applies to Type II civilizations: their structures are seen, their people are not.
- **SPE-24 Settlements.** A species' towns and cities, seen from orbit, are generated from its traits: size and density from technology, layout from how they organise, and what stands at the centre from what they hold sacred. The same seed gives the same settlement.

## OPEN
- The option lists and links in `species_traits.md` are Claude's proposal, awaiting Praj's confirmation at the phase 11 review.

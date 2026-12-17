# Phase 11: Understand (species, hiding, decoding, study)

**Status: READY** (after phase 10d is approved)

## Goal
Some worlds are inhabited by people. The fleet stays hidden, picks up their transmissions, and the player decodes their language piece by piece, then hands over to the thinkers. By the end the player knows who these people are and can see their chances with each approach.

## Read first
`docs/mechanics/worlds_and_species.md` (SPE-01 to SPE-28, PLN-04) · `docs/mechanics/species_traits.md` · `docs/mechanics/thinkers.md` · `docs/mechanics/understand_and_contact.md` (UND-01 to UND-43) · `docs/mechanics/survey.md` (SUR-32) · `docs/mechanics/ark.md` (Stations, ARK-20) · `docs/ui_ux.md` (UI-10 to UI-14) · `docs/art_direction.md`

## Build
1. The species generator in `Core` (SPE-01 to SPE-10), from the lists and links in `species_traits.md`, with its bulk tests.
1a. The pool (SPE-25 to SPE-27): a tool that uses the generator to make the pool of about 1,000 civilisation types as data, with each type's world requirements; placement of a type on a fitting generated planet; a name generated at placement; no type twice in one playthrough. Special civilisations (SPE-28) are not built in this phase.
2. The language generator (SPE-06): each species' own original symbols and sounds, a vocabulary of about 60 ideas in three tiers, extra words where their traits point, and a few ambiguous pairs.
3. Signs of a civilization on the planet (PLN-04): night-side lights and structures from orbit that agree with their technology. Their people are never seen clearly (SPE-20 to SPE-22).
4. Staying hidden (UND-01 to UND-04): the detection level, how orbit distance and probes change it, and each species' reaction when it reaches the threshold. Until phase 12 exists, a hail leads to a clean withdrawal; hiding and attack reactions work in full.
5. Gathering signal (UND-10 to UND-12): radio from a distance for radio-age species; probes for vibration from those without.
6. Decoding (UND-20 to UND-29, UND-34 to UND-39): transmissions, generated reports, picking keywords, tries, the snowball, tiers, ambiguous words, the handover to the thinkers and their questions, including wrong meanings supplied when the thinkers' hallucination level is high (THK-07). Station: Comms.
7. The four studies (UND-30 to UND-33), each with its own sources and its own 0 to 100%.
8. The approach screen (UND-40 to UND-43) in the Contact lab, showing odds with reasons. In this phase the player can view it and can choose to leave; contact, infiltration and war are shown as not yet available.
9. Unlock the Contact lab on first meeting a species (ARK-20). Turn intelligent destinations on in the seed.
10. Atlas's lines for first signs of intelligence and for each stage of understanding.

## Do NOT build
Contact conversations, infiltration, war. Any filmed or hand-made footage. Any clear view of a species' people.

## Pass tests
- SPE-01 to SPE-10: 10,000 generated species, none contradictory, every "never" link in `species_traits.md` respected, every trait option reachable.
- SPE-25 to SPE-27: every type in the shipped pool passes the same checks; over many generated systems no type is placed on a planet that contradicts its traits; two placements of one type get different names; a playthrough never repeats a type.
- SPE-06 and UND-37: for many generated languages, a scripted player reaches the handover point using only words from reports.
- UND-01 to UND-04, UND-10 to UND-12, UND-20 to UND-29, UND-30 to UND-43, each with a test.
- UND-24: a symbol translated once is shown translated in every earlier and later transmission.
- UND-35: detection does not change with time spent decoding.
- UND-29: every species has at least one ambiguous pair among contact-relevant words, and evidence exists that can settle it.
- An automated check that no screen shows a clear close view of a person.
- All earlier tests still pass.

## Proof
Screenshots: an inhabited planet's night side for three technology levels; the detection display; a transmission at 0%, about 30% and about 60%; an ambiguous word; a thinkers' question; each of the four studies; the approach screen with odds and reasons. A clip of decoding one language from first transmission to handover. Five generated species written out as one-paragraph summaries, for Praj to judge whether they make sense. A frame-rate note.

## How Praj tests it
1. He forces the next gate to lead to an inhabited world, and sees lights on its night side.
2. He parks far out and collects signal, then moves closer and watches detection respond.
3. He decodes: reads a report, picks a word, watches a symbol light up, and sees it appear in other messages.
4. He meets an ambiguous word and leaves it unsettled.
5. He hands over to the thinkers and answers one of their questions.
6. He reads the approach screen: can he tell why each number is what it is?
7. He reads the five species summaries and judges: do these feel like real, different peoples?
8. He judges the whole: is decoding fun, and never hectic?

## Open questions
- The trait lists in `species_traits.md` are a proposal. Praj confirms or changes them in this review.

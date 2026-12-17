# Phase 13: Infiltration

**Status: READY** (after phase 12 is approved)

## Goal
For a people the player understands well, there is a third way: send crew down among them in borrowed shapes, and run the operation from orbit.

## Read first
`docs/mechanics/understand_and_contact.md` (UND-59 to UND-69) · `docs/mechanics/worlds_and_species.md` (SPE-20 to SPE-24) · `docs/mechanics/species_traits.md` · `docs/mechanics/research_projects.md` (Contact) · `docs/ui_ux.md` (UI-10 to UI-14)

## Build
1. Availability (UND-60, UND-61): the species and understanding conditions, the imitation sleeves research, and how imitation quality sets starting suspicion
1a. Building the sleeve (UND-81 to UND-90): the sleeve screen with each need shown against its minimum; taking a person from the surface for tissue, chosen from orbit; cost raised by unusual biology; species that cannot be imitated refused with the reason shown.
2. The settlement generator and its view from orbit (SPE-24, UND-67), with agent markers, suspicion levels and voice reports.
3. The five objectives (UND-62 to UND-66) and what each brings back. Finding a weakness is rare.
4. Cover tests (UND-68, UND-69): a local's words in their language with gaps, and replies chosen from known words and studied customs.
5. Blown cover (UND-59): the species' reaction by who they are, and the three choices with their consequences (extraction seen from orbit; revealing opens contact from phase 12 on poor terms; cutting loose).
6. Station: the Contact lab. Agents leave and return through the hangars.
7. Atlas's lines, and the map record of an infiltrated world.

## Do NOT build
War. Any footage or clear view of the people. The player going down.

## Pass tests
- UND-59 to UND-69, each with a test.
- UND-82: no sleeve below any minimum; quality rises with each need and lowers starting suspicion.
- UND-83: candidates offered are always people who will not be missed; taking a person is always written to the record; being seen in the act raises detection.
- UND-88: taking is never offered at or above about Type 1.5.
- UND-89: a woken person adds nothing to understanding before the handover (UND-38); after it, waking raises language understanding faster by an amount that follows the person's traits, including none; waking is written to the record as heavier than a taking alone; they can be sedated again.
- UND-90: no camera position in the holding room gives a clear view of the person.
- UND-86: the person stays aboard until the fleet leaves, sedated unless woken; leaving always returns them alive, including a forced or hurried leaving; nothing in the game can harm or kill them.
- UND-85: over many generated species, sleeve cost follows biology, and one-mind and huge species are always refused.
- UND-60: infiltration is never offered for a species that is not Earth-like and below Type I, or below the understanding thresholds.
- UND-68: a cover test never needs a word or custom that the species does not have; replies offered are limited to what the player knows.
- UND-66: over many simulated operations a weakness is found at the config rate.
- SPE-24: 10,000 generated settlements, each consistent with its species' traits; the same seed gives the same settlement.
- A scripted careful operation succeeds unseen; a scripted careless one is blown.
- All earlier tests still pass.

## Proof
Screenshots: three settlements from different species; agents and suspicion levels; a cover test; a blown cover and each of the three choices; a weakness found. A clip of one operation from landing to return. A frame-rate note.

## How Praj tests it
1. On a suitable world, with high understanding, infiltration is offered.
2. He sends two agents with different objectives and follows them on the settlement view.
3. A local speaks to one. He reads what he can and chooses a reply.
4. He deliberately answers badly until cover is blown, then tries each of the three choices on different runs.
5. He completes a clean operation and sees the species never knew.

## Open questions
- Languages that are neither spoken nor signed are undecided (`species_traits.md`); do not generate them.

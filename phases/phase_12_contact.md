# Phase 12: Contact

**Status: READY** (after phase 11 is approved)

## Goal
The player speaks to another people for the first time, using only the words they have learned, and it can go well or badly for reasons they can understand.

## Read first
`docs/mechanics/understand_and_contact.md` (UND-40 to UND-58) · `docs/mechanics/worlds_and_species.md` (SPE-04, SPE-05, SPE-20 to SPE-22) · `docs/mechanics/species_traits.md` · `docs/mechanics/home_research_brain.md` (HOM-33) · `docs/ui_ux.md` (UI-10 to UI-14)

## Build
1. Choosing whom to approach (UND-44, UND-45): groups shown from the politics study; other groups reacting.
2. Building a message (UND-46): intents, and words from the known vocabulary only.
3. The risk preview before sending (UND-47).
4. Replies in their language with gaps (UND-48), generated from their traits (UND-49).
5. The conversation (UND-50, UND-51): rounds, a mood display that does not depend on seeing them, and misunderstandings from ambiguous words that can be repaired.
6. The three offers (UND-54 to UND-56) with their costs and consequences, including being drawn into a conflict and the world being recorded as changed.
7. Outcomes (UND-57, UND-52, UND-53): refused, tolerated, gift, friends, and what each gives. Contact-only life pieces (HOM-33).
8. A hail from a species that detected the fleet early (UND-04) now opens contact on whatever the player knows.
9. The record map entry for each species met and how it ended.
10. Atlas's lines for each outcome.

## Do NOT build
Infiltration, war (after a refusal the player can only leave, until phase 16). Telling the species about Earth. Any clear view of their people.

## Pass tests
- UND-44 to UND-58, each with a test.
- UND-46: no message can contain a word the player has not decoded.
- UND-49: every sentence a species sends is made only from its own vocabulary; 10,000 generated conversations contain no malformed message.
- UND-58: for every generated species, a scripted player with full understanding can reach a gift; shown odds match measured outcomes within tolerance.
- UND-51: an ambiguous word in a message can cause a misunderstanding; settling the word first prevents it.
- UND-56: after the promise, no further ask is possible.
- All earlier tests still pass.

## Proof
Screenshots: choosing a group; building a message; the risk preview; a reply with gaps; mood rising and falling; a misunderstanding and its repair; each offer; each of the four outcomes; the map record. A clip of one full contact from first message to a gift. A frame-rate note.

## How Praj tests it
1. On a divided world he chooses a group and sees the others react.
2. He builds a first message from the words he knows, and reads the warning about an ambiguous word.
3. He sends it anyway and gets a misunderstanding. He repairs it.
4. He reads a reply and finds parts he cannot follow.
5. He tries each offer on different species and reaches a gift at least once.
6. He goes in at about 60% on purpose and compares it with going in at 85%.
7. He judges: did he understand why it went the way it did?

## Open questions
None.

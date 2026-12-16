# Phase 14: The Brain's tree

**Status: READY** (after phase 13 is approved) for the tree. **The ending itself is DRAFT**: see the last section.

## Goal
The win condition takes shape: a tree of 47 nodes on nine limbs, leading to one, Self. Each node unlocks a recording from Mira; each limb changes the ship and changes Atlas.

## Read first
`docs/mechanics/home_research_brain.md` (HOM-22, HOM-30 to HOM-42) · `docs/mechanics/research_projects.md` (Mind) · `docs/mechanics/worlds_and_species.md` (PLN-10, SPE-07) · `docs/mechanics/ark.md` (ARK-22) · `docs/mechanics/ending.md` · `docs/art_direction.md`

## Build
1. The tree in `Core` (HOM-30 to HOM-33, HOM-36): nine limbs, 47 nodes and the crown, their order and branches, what each needs, growing more demanding as it climbs.
2. The Mind research projects that open nodes for study.
3. Building a node (HOM-37): from its research, its samples and its findings, with the progress of each shown; worked by the thinkers over in-world time, and set back by hallucination when their level is high (`docs/mechanics/thinkers.md`).
4. The tree shown in the Brain chamber and on its station screen (HOM-38), growing as nodes complete. Unlock the chamber (ARK-22).
5. Limb effects (HOM-39): each benefit, and each change in Atlas, with placeholder lines until the script exists. The hook that unlocks one of Mira's recordings per node (HOM-42, STO-04), playing placeholder audio and text until the recordings are written.
6. The tree world (PLN-10, HOM-40): the one world with real trees, reachable only late, giving the last piece.
7. The 35-hour rule on Self (HOM-34), shown to the player so it never looks like a bug.
8. On completing Self (HOM-35): a holding scene that says the ending follows, until the ending is built.

## Do NOT build
The ending scenes (`docs/mechanics/ending.md` is not yet scripted). Any assembly puzzle. Trees on any other world. Warm green on the tree display.

## Pass tests
- HOM-30 to HOM-42, each with a test. The tree has exactly 47 nodes and one crown.
- HOM-31: nodes on a limb are built in order; a limb cannot start before the limb below it; Self needs Imagination, Play and Language.
- HOM-32: the number and variety of pieces a node needs never decreases going up the tree.
- HOM-33: a piece from an intelligent species counts however it was obtained.
- HOM-34: Self cannot complete before 35 hours of open time, however fast the rest is done.
- PLN-10: across 10,000 seeds exactly one world has trees, it is always reachable, and never before the config point.
- A scripted playthrough completes the whole tree.
- An automated check that the tree display uses no warm green.
- All earlier tests still pass.

## Proof
Screenshots: the tree empty, half grown and complete; the Brain chamber at each stage; the tree world from orbit, with trees; the 35-hour display. A recording of Atlas's lines before and after three different limbs. A frame-rate note.

## How Praj tests it
1. He opens the Brain chamber and sees the tree with its first node ready.
2. He studies Sensing, then chooses a bough at Instinct.
3. After each node a recording unlocks in his quarters. After each limb he listens for how Atlas has changed, and checks the benefit.
4. With a debug option he reaches the tree world. He judges: does it feel like the one place worth the whole journey?
5. He completes Self and sees the 35-hour rule hold.

## Open questions
- The node names in HOM-30 and the benefits and changes in HOM-39 are a proposal.

## The ending (DRAFT, not part of this phase's build)
`docs/mechanics/ending.md` fixes what happens: the truth told to Atlas, flesh and brain grown from his DNA and Mira's, the choice of who comes, the gates closing for good, and the long way to a new home on the tree world. It needs a script from Praj before it can be built, and will become its own phase.

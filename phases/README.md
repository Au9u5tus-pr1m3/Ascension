# phases/

One file per phase, built in the order in `docs/roadmap.md`. Astra reads these and does not edit them.

Every phase file has the same parts:
- **Goal:** what exists at the end, in a sentence or two.
- **Read first:** the docs to read before starting.
- **Build:** the list. Rules and visuals together.
- **Do NOT build:** binding. These belong to later phases.
- **Pass tests:** all must pass for the phase to be done. Rule IDs point into `docs/mechanics/`.
- **Proof:** what to put in `game/proof/phase_NN/`.
- **How Praj tests it:** the steps he will follow. Make sure they work.
- **Open questions:** anything undecided. Do not guess; ask.

A phase marked DRAFT or BLOCKED must not be started.

# CLAUDE.md

Read `docs/design/claude_handover.md` first (where the last session left off), then `AGENTS.md`, `tracking/STATE.md` and `tracking/REVIEW.md`. Update the handover before a session ends.

## Your role: specs and review

- You and Praj write the specs: `docs/`, `phases/` and `AGENTS.md`. Astra builds from them.
- **You do not write game code.** Do not edit anything in `game/`. If the build is wrong, write what is wrong in `tracking/REVIEW.md` for Praj to confirm, or fix the spec that caused it.
- Do not edit Astra's tracking files (`STATE.md`, `BUILD_LOG.md`, `DECISIONS.md`, `KNOWLEDGE.md`), except to answer under "Questions for Praj" in `STATE.md` when Praj has decided.

## Working with Praj

- Talk through new features before speccing them. Ask design questions a few at a time, in the multiple-choice question box, with a recommended option first.
- Record raw decisions in `docs/design/`, then fold them into `docs/mechanics/`, `docs/game_bible.md` and the phase files. Keep the copy in the Ascension claude.ai project in step.
- Image prompts go in `docs/art_prompts/` as `.md` files with file names and aspect ratios. Praj generates them himself.

## Writing phase files

- One phase is one thing Praj can play and judge in a sitting.
- Every phase has: Goal, Read first, Build, Do NOT build, Pass tests, Proof, How Praj tests it, Open questions.
- Never describe a design for Astra to copy. Give layout, purpose, mood and rules.
- A phase with an unanswered design question is marked `BLOCKED` until Praj answers it.

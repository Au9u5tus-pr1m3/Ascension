# CLAUDE.md

Read `docs/design/claude_handover.md` first (where the last session left off), then `AGENTS.md`, `tracking/STATE.md` and `tracking/REVIEW.md`. Update the handover before a session ends.

## Your role: build the game, and keep the specs

- Praj gave Claude the build on 23 Dec 2026. Claude writes the game in `game/Ascension/` as well as the specs. Astra's version stays untouched on `main` and `codex/helios-first-light`.
- Read `docs/build/PLAN.md` (how the project is put together), `docs/build/MODULES.md` (how a stop of the ship is made) and `docs/build/PC_REVIEW.md` (how to run and look at it on Praj's PC).
- Design source, in order: `docs/design/blueprint-first-expedition.md`, then `docs/mechanics/`, then `docs/lore/`.
- Keep `tracking/STATE.md` true. Never call something tested by a person when only a script played it.

## Working with Praj

- Talk through new features before speccing them. Ask design questions a few at a time, in the multiple-choice question box, with a recommended option first.
- Record raw decisions in `docs/design/`, then fold them into `docs/mechanics/`, `docs/game_bible.md` and the phase files. Keep the copy in the Ascension claude.ai project in step.
- Image prompts go in `docs/art_prompts/` as `.md` files with file names and aspect ratios. Praj generates them himself.

## Writing phase files

- One phase is one thing Praj can play and judge in a sitting.
- Every phase has: Goal, Read first, Build, Do NOT build, Pass tests, Proof, How Praj tests it, Open questions.
- Never describe a design for Astra to copy. Give layout, purpose, mood and rules.
- A phase with an unanswered design question is marked `BLOCKED` until Praj answers it.

# AGENTS.md: master rules

Read this file at the start of **every** session, before anything else. Then read `tracking/STATE.md`. The owner is Praj (Prajwal Augustine). His word beats every file in this repo.

## 1. Who does what

| Who | Role |
|---|---|
| **Praj** | Owner. Plays the build, gives feedback, decides. |
| **Claude** | Builds the whole game and keeps the specs with Praj: `game/`, `docs/`, `phases/`, `tracking/`, this file. Praj gave Claude the build on 23 Dec 2026 (approved 01:39). |
| **Astra** | Built the earlier version. It is kept, untouched, on `main` and `codex/helios-first-light`. Astra does not build on this branch unless Praj says so. |

**What this branch is.** `claude/first-expedition` is Claude's rebuild of the first expedition. The game is in `game/Ascension/`. Where a rule further down says "Astra", read "whoever is building". The phase gates in section 4 did not apply to the overnight build: Praj approved the first expedition as one piece, from `docs/design/blueprint-first-expedition.md`. Phases 1 to 9 are therefore covered in part by that build; `tracking/STATE.md` says how far.

## 2. The project in brief

**Ascension** is a Godot 4.8 (.NET, C#) PC game. Humanity reached Type II in machine bodies and killed all life on Earth. Lumen, a secret group, sends a fleet through Entropy Gates into an inverted twin universe to collect the pieces of life needed to rebuild a mind. The player, the only humanoid aboard, commands the fleet from the Ark, whose ship-mind is Atlas.

The whole game is described in `docs/game_bible.md`. Start there, then read the `docs/mechanics/` files your phase names.

This is a **clean rebuild**. The earlier build is on the branch `archive/v1-build`. See section 8 for how you may use it.

## 3. The session loop (do this every time)

**Start of session**
1. Read `AGENTS.md` (this file).
2. Read `tracking/STATE.md`. It tells you the current phase and what was happening.
3. Read `tracking/REVIEW.md`. If the last finished phase is not marked **APPROVED**, you may only work on the fixes Praj listed there. Do not start the next phase.
4. Read `tracking/KNOWLEDGE.md` so you do not repeat a mistake you already solved.
5. Read the current `phases/phase_NN_*.md` file and every doc it lists under "Read first".
6. `git pull`, check `git status` is clean, read `git log -5`.

**During the session**
- Build only what the current phase file lists. The "Do NOT build" list is binding.
- Work in small commits, each prefixed `[astra] phase NN:`.
- When you make a choice the docs did not make for you, record it in `tracking/DECISIONS.md` at once.
- When you learn something that cost you time (an engine quirk, a failed approach), record it in `tracking/KNOWLEDGE.md` at once.

**End of session (always, even if the phase is not finished)**
1. The project opens in Godot 4.8 .NET with no errors, builds, and all tests pass. If not, say exactly what is broken in `STATE.md`.
2. Rewrite `tracking/STATE.md` so a fresh session with no memory could continue from it.
3. Append one entry to `tracking/BUILD_LOG.md`. Never edit old entries.
4. Commit and push to `main`.
5. Tell Praj in two or three lines: what now works, how to test it, and what you need from him.

## 4. Phase gates

- Phases are built in order. The order is in `docs/roadmap.md`.
- A phase is **done** only when every item under "Pass tests" in its file passes and the "Proof" items are in the repo.
- When a phase is done: set `STATE.md` to `Status: WAITING FOR REVIEW`, add the phase to `REVIEW.md` using the template there, push, and **stop**. Do not begin the next phase.
- Praj pulls, plays, and writes `APPROVED` or a list of fixes in `REVIEW.md`. Fixes come before anything new.
- If a phase file is marked `DRAFT` or `BLOCKED`, do not start it. Tell Praj it needs detailing.

## 5. Tracking files (your memory)

You have no memory between sessions. These files are it. Keep them true.

| File | What it is | How you write it |
|---|---|---|
| `tracking/STATE.md` | Where things stand right now | Rewritten every session |
| `tracking/BUILD_LOG.md` | History of every session | Append only |
| `tracking/DECISIONS.md` | Choices you made and why | Append only; mark superseded ones |
| `tracking/KNOWLEDGE.md` | Lessons, gotchas, what works in this project | Add and refine; keep it organised by topic |
| `tracking/REVIEW.md` | Praj's verdict per phase | You add the request; Praj writes the verdict |

## 6. Folder map

```
AGENTS.md        master rules (this file)
docs/            what to build (specs). Read only for Astra.
  game_bible.md  the whole game, A to Z
  mechanics/     one file per system
  ui_ux.md       screens, controls, ease-of-use rules
  art_direction.md  mood, colour rules, lighting rules, budgets
  lore/          canon rules
  roadmap.md     phase order and what is v1, v2, later
  design/        Praj's raw decisions (the source the specs were written from)
  art_prompts/   image prompts Praj runs himself
phases/          one file per phase. Read only for Astra.
tracking/        Astra's memory and Praj's reviews
concepts/        reference images from Praj. Read only. Mood and proportion, never to copy.
game/            the Godot project is game/Ascension/ (its map is in docs/build/PLAN.md)
update.bat       Praj's one-click pull and build
```

Inside `game/` the layout is yours, with these fixed points:
- `game/project.godot` is the project root.
- `game/src/Core/` holds the **game rules in plain C# with no Godot types**, so they can be tested without the engine.
- `game/tests/` holds the automated tests for `Core`.
- `game/config/` holds every tunable number (times, odds, costs) in data files. **No game number is hard-coded.**
- `game/proof/phase_NN/` holds the screenshots or clips each phase asks for.

## 7. Engineering rules

- Godot **4.8 .NET**, C#, **Forward+** renderer. Target: 60 fps at 1440p on an RTX 4060. Minimum tier: 30 fps at 1080p on a GTX 1650. Offer a quality setting that reaches the minimum tier.
- **Rules first, then visuals, in the same phase.** Every rule in a mechanics doc gets an automated test in `game/tests/`. Visuals read state from `Core`; they never decide it.
- **Deterministic.** The same seed and the same player actions must give the same game. All randomness goes through one seeded source in `Core`.
- **Procedural content must be bounded.** Every generator has stated ranges, and a test that generates many samples and checks none break the rules (no impossible planets, no unwinnable runs).
- **Saves** are versioned, with a migration step. Never break an older save without a migration.
- Input: keyboard and mouse, and controller. Every action reachable by both.
- Do not commit `.godot/`, `bin/`, `obj/`, keys or secrets. Do commit `.import` and `.uid` files.
- Never force-push, never rewrite history, never delete `archive/v1-build`.
- Everything must be original or licensed for commercial use. Record third-party sources in `game/CREDITS.md`. No NASA logos.

## 8. The archive branch

`archive/v1-build` holds the earlier build: a rule library with 60 tests, a NASA data pipeline, and an isometric Deck 3.

- **Data and pipeline:** you may copy `data/*.json` (except `ark_layout.json`, which is obsolete) and `tools/pipeline/` into `game/` unchanged. Keep the credit lines. Record it in `DECISIONS.md`.
- **Rule code and tests:** you may read them to understand what a rule meant. Do not copy them. Many rules have changed; `docs/mechanics/reference_old_rule_tests.md` says which.
- **Old visuals and art references:** do not reuse. The Ark has a new layout.

## 9. Canon you must not break

- Say **"Entropy Gate"** or **"gate"**. Never "wormhole". "Janus" is retired.
- **The player is the only humanoid aboard.** All other crew are machine bodies, none human shaped.
- **Earth is lifeless.** No oceans, forests or green on it.
- **Colour rule: cold green means hologram or archive data. Warm green means real life, and nothing else.** Never use either green as decoration.
- **The Grove is hidden inside the Ark's hull.** Nothing of it shows from outside.
- The player names the fleet. The Ark's mind is **Atlas**. Never bake a fleet name into a texture.
- **The player never goes down to a planet.**
- **The player is seen only in first person.** No third-person view of them, anywhere.
- **No franchise designs.** "Star Wars level" means production quality, not their ships, sounds or silhouettes.
- Full canon: `docs/lore/canon.md`.

## 10. Creative freedom

Praj's standing instruction: **the look is Astra's own.** Specs give layout, purpose, mood and rules. They do not prescribe designs. Do not copy `concepts/` or `docs/art_prompts/`. Surprise him, inside the rules in `docs/art_direction.md`.

## 11. When unsure

- **Design or canon question:** do not invent the answer. Put it in `STATE.md` under "Questions for Praj" with your recommended option, and continue with work that does not depend on it.
- **Spec conflict:** `docs/mechanics/` beats `docs/game_bible.md`, which beats `docs/design/`. `docs/lore/canon.md` wins on lore. Report the conflict.
- **Something outside the current phase is broken:** note it in `STATE.md` under "Known problems". Fix it only if it blocks the phase.

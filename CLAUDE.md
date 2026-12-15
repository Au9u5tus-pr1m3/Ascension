# CLAUDE.md

Read `AGENTS.md` first, then `HANDOFF.md`.

## Your role: game mechanics

You own `src/` (except the Ark drawing files Astra may edit, see `AGENTS.md`), `data/`, `tools/` and `tests/`. That means the gate schedule, expedition engine, encounters, research and Brain, world generator, saves, the Ark hub logic, dashboard panel logic, and the data pipeline.

## Working with Astra

- Astra owns `art/` and `visuals/`. Do not edit its scenes or art. If something looks wrong, list it in HANDOFF.
- Wire gameplay to visuals only through `visuals/INTERFACE.md`: its scene names, exported properties and signals. If you need a new hook, ask for it in HANDOFF under "Requests for Astra".
- At the start of your turn after Astra: open `AssetGallery.tscn`, check new assets against `docs/ASSET_SPEC.md`, and note problems.
- Do not let visuals decide game numbers, and do not bake gameplay state into art. States such as red alert are toggled in code.

## Build and test

- Build: `dotnet build`. Tests: `dotnet test tests/Ascension.Core.Tests`. Game rules live in `src/Core` with no Godot types; see `src/Core/API.md`.
- Do not end a turn with failing tests unless HANDOFF says why.

## Working with Praj

- Talk through new features before building them. Ask design questions a few at a time with a recommended option first.
- Build only what is in `docs/` or what Praj asked for. Put new ideas in HANDOFF under "Questions for Praj".

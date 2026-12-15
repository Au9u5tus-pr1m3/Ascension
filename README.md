# Ascension

A sci-fi expedition game built in Godot 4.8 with C#.

Humanity lives on as human minds in machine bodies and has stopped growing. Entropy Gates, placed along the Sun's path by our own far-future descendants, lead to an inverted twin universe. You command a fleet that crosses them to find life, bring it home, and rebuild the mind.

## Run it

1. Install **Godot 4.8 (.NET version)** and the **.NET 10 SDK**.
2. Open this folder in Godot (import `project.godot`).
3. Press **Build** (the hammer), then **Play** (F5).

## Controls

| Key | Action |
|---|---|
| WASD or arrow keys | Walk |
| E or Enter | Use a room, the lift, or talk to crew |
| Esc | Close a panel |
| Space | Skip Atlas's line |
| Mouse | Panels and the universe map (drag to rotate, wheel to zoom) |
| F9 | Test speed ×1 / ×10 / ×60 (for testing only) |

## What is in v1

- A walkable, top-down, two-deck Ark. Each room opens a panel: bridge, map room, comms, research lab, Cradle bay, Great Grove, hangar.
- A 3D universe map built from real data, with gate countdowns, fog of war and permanent records.
- The expedition loop: cross a gate, scout, survey, meet what lives there, come home.
- Research on five tracks that keeps running while the game is closed, and the Brain build that wins the game.
- Placeholder shapes instead of art. Image prompts are in `docs/art-prompts/`.

## Layout

| Folder | Contents |
|---|---|
| `src/Core` | Game rules in plain C# with no Godot types. See `src/Core/API.md`. |
| `src/Game` | Godot scenes built in code: `Ark`, `Map`, `Panels`, `Ui`. |
| `tests` | Automated tests for the game rules: `dotnet test tests/Ascension.Core.Tests`. |
| `data` | Real astronomy data used by the map. |
| `tools/pipeline` | The script that rebuilds `data`. |
| `docs/art-prompts` | Image-generation prompts with file names and aspect ratios. |

## Data credits

- NASA Exoplanet Archive (planets and host stars).
- HYG star database (CC BY-SA 4.0).
- OpenNGC (CC BY-SA 4.0).

Full credit lines and licence notes are in `tools/pipeline/README.md` and `data/manifest.json`.

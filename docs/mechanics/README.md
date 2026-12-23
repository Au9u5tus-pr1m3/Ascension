# mechanics/

One file per system. Each rule has an ID (for example `LIS-03`). **Every rule with an ID needs an automated test** in `game/tests/`, named so the ID can be found.

Words used the same way everywhere:
- **Config:** a number that lives in `game/config/` and is tuned in playtests. Values written here as "start at" are starting values, not law.
- **OPEN:** a question Praj has not answered. Do not build past an OPEN item; ask.
- **Proposal:** Claude's suggestion, not yet confirmed by Praj. Build it, keep it easy to change, and list it in the phase's review request.

| File | System |
|---|---|
| `run.md` | The seven stages and the pressures |
| `space_and_map.md` | The 3D space view, the map, movement, time controls |
| `gates.md` | Gate schedule, countdowns, closing, recall |
| `listen.md` | Stage 1: reading the light through a gate |
| `arrival_and_type_ii.md` | Stage 3: the jump, the reveal, dead ends, the Type II escape |
| `survey.md` | Stage 4: scans, Descenders, samples, fleet upkeep |
| `landing.md` | Going down: walking a landing site, what builds there, what comes home |
| `understand_and_contact.md` | Stage 5: study, contact, infiltration, war |
| `worlds_and_species.md` | How planets and intelligent species are generated |
| `species_traits.md` | Starting trait lists and links for species (proposal) |
| `home_research_brain.md` | Home: research, the Grove, sleepers, the Brain |
| `opening_story_and_crew.md` | The opening, how the truth is revealed, Atlas, Mira's recordings, the crew |
| `ending.md` | The ending: Atlas, the brain grown from the player's DNA, the long way |
| `thinkers.md` | Thinkers: hallucination from sameness, and the two-year transfer |
| `time_and_sleep.md` | In-world time, far-side years, sleep |
| `ark.md` | The Ark's decks, rooms and stations |
| `save.md` | Saving and loading |
| `research_projects.md` | Starting list of research projects (proposal) |
| `cosmetics.md` | Ship skins (draft) |
| `reference_old_rule_tests.md` | The archived build's 60 tests and what became of each rule |

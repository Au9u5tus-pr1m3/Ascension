# Home: research, the Grove, sleepers and the Brain

## Coming home
- **HOM-01** Cleared life pieces move from the Cradle to the Great Grove. Each world's life gets its own area, which turns from cold-green hologram to warm green and grows.
- **HOM-02** Knowledge, materials and fuel are added to the stores.
- **HOM-03** Repairs and replacement Descenders happen automatically at home. (Proposal.)
- **HOM-04** Atlas reacts to what came home, briefly. His lines are rare, do not repeat until all in a set are used, and can be skipped.

## Research
- **HOM-10** Five tracks: Science, Propulsion, Defence, Contact, Mind. One project at a time per track.
- **HOM-11** Research costs knowledge and sometimes life pieces. Ship upgrades cost materials and fuel.
- **HOM-12** What each track is for:
  - Science: Listen tools and scan passes.
  - Propulsion: faster travel and less fuel, leaving more of a gate's window for the far side.
  - Defence: staying hidden, surviving hazards, war.
  - Contact: decoding, contact options, unlocking infiltration.
  - Mind: opening the nodes of the Brain's tree for study.
- **HOM-13** **Research runs on in-world time.** It advances whenever in-world time passes, including while the fleet is on the far side. It does not advance while the game is closed.
- **HOM-14** The contents of each track (names, costs, effects) are data in `game/config/`. Start with five projects per track; a starting list is in `research_projects.md`.

## Sleepers
- **HOM-20** The Archive Vault holds the dormant sleepers. The player can spend fuel to wake a batch.
- **HOM-21** Each woken batch speeds research. The bonus shrinks with each batch and stops at a cap (config).
- **HOM-22** Research speed depends on how many thinkers are active. Thinkers lost in war are shelved (UND-77), which lowers it. Waking sleepers raises it again.

## The Brain
Designed with Praj, 16 Dec 2026. The nodes are **understanding**, not parts. Each one is something humanity has worked out about how a living mind works, learned from the life the fleet brings home. When every node is understood, there is enough to grow a real biological brain (`ending.md`).

**The tree**
- **HOM-30** Ten nodes, following the ladder of life from simple to complex, arranged as a **tree** and not a straight line:
  - Trunk: **Sensing** → **Reflex** → **Instinct**.
  - From Instinct, two boughs: **Memory** → **Imagination**; and **Feeling** → **Bonding**.
  - From Bonding, two branches: **Play** and **Language**.
  - The crown: **Self**, which needs Imagination, Play and Language.
- **HOM-31** A node can be worked on once the node below it is complete. Where the tree branches the player chooses which way to go first, usually by which life pieces they have.
- **HOM-32** **It gets more complex as it climbs.** Trunk nodes need one or two simple life pieces. Higher nodes need several, from different worlds. From Bonding upward, nodes need pieces that only an intelligent species carries (HOM-33).
- **HOM-33** A piece from an intelligent species counts the same however it was obtained: by contact, by infiltration or by war.
- **HOM-36** Each node is unlocked for study by a Mind research project (`research_projects.md`).

**Completing a node**
- **HOM-37** (Decided by Praj, 16 Dec 2026.) **Research, samples and findings build the nodes, and the nodes build up to the Brain.** Each node asks for three things: its Mind research (HOM-36), its samples (life pieces, HOM-32), and enough findings (knowledge from surveys, studies and contact). The node builds as these are supplied, and the player can see how far along each of the three is. There is no assembly puzzle. The thinkers do the work, faster with more of them active (HOM-22).
- **HOM-38** The tree is shown in the Brain chamber and on its station screen, growing as nodes complete. It is knowledge, not life: it must not use warm green (`../art_direction.md`).

**Each node changes the ship**
- **HOM-39** A completed node gives a lasting benefit and a change the player can see or hear: the thinkers gain an ability, and **Atlas himself changes**. Starting set (proposal, config):

| Node | Benefit | Change in Atlas |
|---|---|---|
| Sensing | Sharper scans | Notices small things and remarks on them |
| Reflex | Faster reactions to hazards; fewer Descenders lost | Interrupts himself; reacts before he explains |
| Instinct | Earlier warnings of danger | Says he has a bad feeling, and is sometimes right |
| Memory | Research is faster | Recalls earlier runs unprompted |
| Imagination | More options in contact and infiltration | Wonders aloud what a world might be like |
| Feeling | Crew work better together | His voice carries mood |
| Bonding | Thinkers lost in war return sooner | Asks after the crew, and after the player |
| Play | Mini-games give an extra try | Makes his first joke |
| Language | Decoding is faster | Chooses his words; goes quiet sometimes |
| Self | Completes the tree | Begins to doubt that the Republic was the whole of the problem |

**The last piece**
- **HOM-40** The node Self needs one piece that comes only from a single world: a planet that is a 99% match for Earth, the only world in the game with **real trees**, and with no people, so it is untouched. It is found late, through a gate, by a fleet that has come far enough to look for it (config: not before a set number of nodes).
- **HOM-34** Self also needs **35 hours with the game open** in total. Any time with the game open counts; time with it closed does not. No skips.
- **HOM-35** Completing Self completes the tree and begins the ending (`ending.md`).

## The crew
- **HOM-41** Named crew can be talked to, have problems the player can help with, and react to how the player treats them. Crew morale shows in the communal hall. See `opening_story_and_crew.md` (CRW-01 to CRW-05).

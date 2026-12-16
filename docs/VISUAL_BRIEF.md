# VISUAL_BRIEF.md: how Ascension should look

**Written for Astra.** Read `AGENTS.md` first, then `ASSET_SPEC.md`, then this. Praj approves everything visual.

## 0. The job

Build the look of Ascension: the space scenes, the fleet, the Ark outside and inside. **You have freedom to design, generate and build the assets** (models, textures, shaders, particles, lighting). **You do not have freedom over the layout, structure, canon or colour rules below.** Where this brief is exact, follow it. Where it says "your call", decide and note it in `art/MANIFEST.md`.

Target: **production quality like a Star Wars or Star Trek film** (rich surface detail, believable scale, dramatic lighting) with **original designs only**. Do not copy or echo any franchise ship, silhouette or logo. No wedge-shaped capital ships, no saucer-and-nacelle ships.

## 1. What "2.5D" means here

- Ships and space are built as **layered, pre-rendered or hand-built sprites placed in depth** (parallax layers, slight perspective, lit sprites), rendered in Godot 4.8 (.NET).
- 3D models are welcome as **source** for pre-rendering sprite sheets or turntables. **No real-time 3D ship meshes** in v1 unless Praj approves (the v1 scope is "no 3D ships"; this keeps to it while still giving depth).
- Every ship has at least a **profile view** (bow to the right), plus a front three-quarter and a rear three-quarter. A 16-angle turntable is better.
- The camera is mostly steady with a gentle drift (about 2% parallax shift with the mouse). It never swoops in v1.

## 2. Art direction pillars

- **Dark sci-fi.** Deep space is nearly black, with light carrying the drama.
- **Industrial and lived-in** (for ships and space): exposed structure, layered panels, practical lights, wear, scorching, micro-pitting on forward shields. This does not apply to the Ark interior, which is your own design (section 5).
- **Colour roles** (starting values; adjust the hex but keep the roles):

| Role | Colour | Hex (start) |
|---|---|---|
| Space void | Near-black blue-violet | `#05070D` |
| Sun core / corona | Pale gold-white / warm gold | `#FFF4D6` / `#FFD27A` |
| Fleet bronze (shields, Command accent) | Bronze | `#B07A3A` |
| Hulls | Matte graphite | `#2A2E35` |
| Ceramic modules | White ceramic | `#E9E6DF` |
| Drive coils | Copper | `#B8683A` |
| Drive plume | Blue-white | `#9FD4FF` to `#FFFFFF` |
| Radiators | Dull red glow | `#8A2A1E` to `#C23B22` |
| Habitat deck accent | Warm white | `#F2E8D5` |
| Science deck accent | Cold teal | `#2FA8A0` |
| Engineering deck accent | Copper-red | `#B5502F` |
| **Hologram / archive** | **Cold green** | `#5CE0B8` (desaturated, slightly bluish) |
| **Real life** | **Warm green** | `#8FD14F` |

- **Warm green is reserved for real life.** Never use it for decoration, UI chrome or effects. When it appears anywhere in the fleet, it means something living was found.
- **Lighting model, everywhere:** one hard warm key light from the Sun's direction; a cold blue fill from the stars; blue-white from drives; dull red from radiators; tiny warm window lights. Dark sides stay readable through lights and rim light.

## 3. The signature scene: the Sol view

This is the scene that sells the game. Build it in Phase 2 (the Ark interior comes first). It is the backdrop for the bridge window, the Deck 2 viewing stations, the observation crown, and the fleet dashboard. Scene name: `visuals/scenes/SpaceBackdrop.tscn`.

16:9, built from these layers (back to front), each its own parallax layer:

| # | Layer | Exact look |
|---|---|---|
| 0 | **Void** | Near-black blue-violet, very slightly lighter on the Sun's side. No flat black. |
| 1 | **Deep stars** | Thousands of tiny stars in white, blue-white, pale orange and dim red. Wildly varied brightness: most barely visible, a few percent bright enough to bloom softly, a handful with faint diffraction spikes. Uneven: clusters and empty patches. Slow twinkle on a few only. |
| 2 | **Milky Way band** | A faint, wide dust-lane band crossing the frame diagonally from lower left to upper right, low contrast so it never competes with the Sun. Warm core glow, dark dust lanes. |
| 3 | **The Sun and its Dyson swarm** | See below. Sits in the **upper right third**, "in the distance": the whole swarm is about **12–18% of the screen height**. |
| 4 | **Mid distance** | Sparse dust and ice grains catching the Sun's light. Optional extras: a **gate** (section 3.2) in the far mid-ground, and **Earth** as a distant lit planet (3.3). |
| 5 | **Fleet** | The ships, in depth, rim-lit from the Sun's side. |
| 6 | **Foreground** | Rare near-field debris and a few Tenders passing. Keep it light. |

### 3.1 The Sun and the Dyson swarm (exact)

- **The Sun:** a white-gold core with a warm gold corona and controlled bloom. It must read as the brightest thing on screen.
- **The swarm:** humanity's Dyson swarm of millions of thin collector panels in orbit. From a distance it reads as a **near-complete shell, but not a smooth ball.** It is a granular lattice of dark silver panels veiling roughly **70–85%** of the Sun.
  - Dense in bands that follow orbital planes (you can see ring-like arms), ragged and thin in other places.
  - **Light leaks:** bright rays pour through gaps, strongest in two broad beams at the poles and as scattered pin-bright holes across the shell.
  - **Edge treatment:** the limb has an orange-red glow where the swarm absorbs light, and a darker, glittering silhouette against the stars.
  - **Glints:** slow, sparse, travelling sparkles as collectors tilt through the light. One full glint sweep takes about 60 seconds. No fast flicker.
  - **Canon note:** this is a swarm, not a solid sphere. If it reads as a sphere at a glance, good. If you can see individual panels up close, even better.
- Nothing else in the frame is brighter than the Sun. Ships are lit by it from the upper right.

### 3.2 The gate (optional in the backdrop, required as its own asset)

- A **ring frame**, at least 1,000 km across, far mid-ground, with a rim of exotic-matter glow and slim struts to a structural frame. The glow is cold and pale (white-blue or pale violet), **never green**.
- **Through the throat you see a different sky**: other stars, slightly different colour balance. Optional detail (not canon yet): the far sky is mirror-reversed.
- Provide it as its own layered asset (frame, glow, throat) plus an idle shimmer. A ship crossing at a crawl is a later animation, not Phase 1.

### 3.3 Earth (optional)

- A distant planet-wide **city**, lifeless: grey-brown continents with an even grid of warm city lights on the night side, a faint industrial haze, no oceans, no clouds, no green, no blue. It must read as a dead world made of structure.

## 4. The fleet

One fleet led by an Ark. Shared design language: **bronze shields at the front, matte graphite hulls, white ceramic modules, copper drive coils, blue-white drive plumes, dull-red radiators.** Size contrast is a core effect: tiny Tenders swarm around kilometre-scale ships, and the Ark dwarfs everything.

| Class | Length | Count | Cruise | Silhouette and signature details |
|---|---|---|---|---|
| **Ark** | ~12 km | 1 | 0.002c | A long, city-sized spine. At its centre a **ring-shaped glass dome (the Great Grove)**, with cold-green hologram trees faintly glowing inside. Docking arms line the hull like ribs. Huge radiator wings. A cluster of drive nozzles at the stern. Hangar mouths and window rows. |
| **Forge** | ~3 km | 2 | 0.002c | An open frame. Huge grappling arms at the front, a glowing furnace core, conveyor-like gantries along the body. |
| **Harvester** | ~2 km | 4 | 0.005c | Heavy, blunt, heat-scarred. A wide scoop intake at the front and bulbous fuel tanks. |
| **Cradle** | ~1.5 km | 2 | 0.005c | A cluster of sealed spheres around a central spine, joined by thin tubes. Keeps its distance from the fleet. Glow inside is dark when empty and **soft warm green when samples are aboard** (separate layer). |
| **Warden** | ~600 m | 6 | 0.01c | Angular and compact. Heavy forward shield, a large dust-clearing laser, spotlight-like sensor arrays. **No visible weapons.** |
| **Seedrunner** | ~320 m | 12 | 0.01c | A needle or spear. A broad round **bronze ablative shield dish** at the bow, a sweeper laser, a survey and sensor ring, a small glass dome (the Empty Grove) with a **faint cold-green outline of a tree**, a long graphite spine, folded radiator fins, a ring-shaped copper nozzle coil, a blue-white plume. **Two modes:** *folded* (fins flat, for docking and close manoeuvring) and *open* (fins spread like dragonfly wings, cruising, insect-like). Deliver both. |
| **Lantern** | ~200 m | 4 | 0.01c | Slim, with large folding dish antennas and a bright beacon light. |
| **Descender** | ~80 m | 24 | carried | A wedge-shaped lifting body with heat-shield tiles, landing legs, and a sealed sample hold. |
| **Tender** | ~20 m | 100+ | carried | Small and boxy with thruster pods and manipulator arms. Seen in swarms. |

### 4.1 What "film quality" means for ships

Build detail in three tiers so every ship works at any scale:
1. **Silhouette** (readable at 5% of the screen): a unique, instantly recognisable outline per class.
2. **Mid detail** (about 25%): panel lines, modules, hardpoint-like fittings, radiators, hatches, lit window rows, running lights.
3. **Close detail** (100%): greebles, cable runs, rivets, plating seams, heat scorching, micro-meteorite pitting on shields, scale-true window and hatch spacing (see `ASSET_SPEC.md`), weathering that follows the hull's airflow-free, dust-impact logic.

Hull markings: generic registry codes and a class glyph, in the style of a **mining and survey fleet** (the fleet's cover). **No fleet name baked in**; the player names it at runtime.

### 4.2 The Ark in detail (hero asset)

Deliver at least:
1. **Full-length profile**, bow to the right, as a wide hero image.
2. **Front three-quarter** from above the bow.
3. **Close-ups:** the Great Grove dome (empty state, cold-green holograms), a Forge docked at a Deck 4 port, the stern drive cluster, a hangar mouth with Tenders streaming out.
4. **The Ark seen from inside a window:** a curved hull edge in the foreground, with space and the fleet beyond (used for the Deck 2 viewing stations).

Only the Ark's inhabited core is walkable (see section 5). The rest of its 12 km is engines, tanks and radiators, so the exterior must show that: most of the length is machinery.

## 5. The Ark interior (follow the layout exactly)

> **Superseded (16 Dec 2026): the Ark interior is now isometric with scaled-up rooms. Read `docs/ISOMETRIC_BRIEF.md`. Where it disagrees with this section, it wins, and its "binding rules" replace the "Fixed rules" below. The notes below on the plan's structure still describe the floor plan.**

The floor plan has a long spine corridor down the centre of every deck and rooms branching off, with the bow to the right. **Rooms, sizes, doors and lifts come from `data/ark_layout.json`. Never move or rename a room.** If the art needs a change, ask in HANDOFF. Your art replaces the code-drawn Ark in `src/Game/Ark`, room for room, and the code version stays as a fallback.

**The look is entirely your own design.** Praj's decision (16 Dec 2026): you get **only the floor plan**, `data/ark_layout.json` and `docs/Ark_floor_plan.png`, and you may do whatever you want with it. There is **no style reference**. **Do not open or imitate** `docs/art-references/`, `docs/art-prompts/`, any earlier screenshots in `docs/shots/`, or the current code-drawn look. Choose your own materials, palette, lighting, props and level of detail, and aim to surprise him. Only the rules under "Fixed rules" below are binding.

| Deck | Name | Suggested accent (optional, ignore if you have a better idea) | What is on it |
|---|---|---|---|
| 1 | **Command** | Bronze | Bridge at the bow with a wide forward window, map room, comms (with a locked inner section), administration, fleet coordination room, security post, observation crown above the bridge |
| 2 | **Habitat** | Warm white | Crew quarters (small charging alcoves with keepsakes), communal hall, medical bay, viewing lounges along the hull, sleeve workshop, chapel, Archive Vault |
| 3 | **Science & Life** | Cold teal | The **Great Grove** (the largest space, two decks tall), five research labs, Cradle bay, Brain chamber, DNA archive, Biovault, xenobiology lab, Descender prep bay, the **tram** along the spine |
| 4 | **Engineering & Hangars** | Copper-red | Two hangars (port and starboard), fusion reactors at the stern, fuel storage and refinery, fabrication, cargo holds and docking ports, dry dock |

Below Deck 4 is the keel level (reactor core access, the evacuation ship bay, the structural spine).

**Fixed rules (everything else about the look is your call)**
- **Mind core:** a huge glowing column beside the middle lift on **every deck**, ringed by a walkway.
- **Hull edges** are thick and always visible. **Windows** at viewing stations show real space beyond (use the Sol view).
- **Great Grove:** cold-green hologram trees in empty soil. Each world's life gets a zone that fills with **warm green** as life is collected. The Grove brightens as it fills.
- **Room sizes are mixed:** huge halls (Grove, hangars, communal hall), mid-size rooms, small offices and alcoves. Each deck has 4–6 cosmetic filler rooms.
- Corridors have vents, hatches and crawlway entrances. Sliding doors open as you approach.
- **States, as separate layers (never baked in):**
  - `redalert`: red alert lighting (Type II warnings).
  - `night`: areas dim in the in-world night.
  - `damage`: scorching and repair crews after dangerous runs.
  - `grove_life`: warm green zones filling in.

## 6. Work in phases (stop at each gate for Praj's review)

**Phase 1: the Ark interior (start here).**
1. **Deck 3 (Science & Life) first, as the quality bar.** It holds the Great Grove, the signature space, so it sets the look for everything else. Build it as a layered top-down floor plan from `data/ark_layout.json` (section 5), with every state layer. **Then commit and push it to `main`, tag the handoff, and stop.** Praj pulls the repo and tests it in Godot. Do not start the next deck until Praj says it is approved.
2. **One deck per turn, same loop each time:** build, push, Praj tests, Praj approves (or sends fixes), then the next deck. Order after Deck 3: Deck 1 (Command), Deck 2 (Habitat), Deck 4 (Engineering & Hangars), then the keel level. If Praj sends fixes, fix them in the next turn before building anything new.
3. Room tiles, doors (sliding), lift and tram art, the mind-core column, and the minimap and deck-sign look, all matching the deck style.
4. **Windows** show a simple placeholder starfield for now. The full Sol view replaces it in Phase 2.
5. `ArkDeck` scene, `AssetGallery.tscn`, `visuals/INTERFACE.md`, `art/MANIFEST.md`, `docs/shots/`.

**Phase 2: space and the fleet.**
`SpaceBackdrop.tscn` (the Sol view, section 3); three quality-bar ships first (**Ark** hero profile and 3/4, **Seedrunner** folded and open, **Warden**) with Praj's review, then Forge, Harvester, Cradle, Lantern, Descender and the Tender swarm; the Ark exterior close-ups and window view; the gate asset.

**Phase 3: the extras.**
UI frames and ship cards, galaxy sprites and gate markers for the 3D map, the player sprite and crew machine bodies (10–20, none humanoid), opening cutscene stills.

**Later, only when Praj says:** the gate-crossing animation (it should be next level; gameplay comes first).

## 7. The interface contract (you write it, Claude uses it)

Create `visuals/INTERFACE.md` in Phase 1. For every scene list: file path, public node names, exported properties, signals, and what each does. A starting suggestion (change it if you have a better design):

- `SpaceBackdrop`: `SunIntensity` (0–1), `SwarmGlintSpeed`, `ParallaxDrift` (Vector2), `ShowGate` (bool), `ShowEarth` (bool).
- `ShipView`: `ShipClass` (enum of the nine classes), `Mode` (`Folded` / `Open`), `ThrustLevel` (0–1), `LifeGlow` (0–1, the warm-green layer), and signals such as `NozzleReady`.
- `ArkDeck`: `Deck` (1–4), `AlertState` (`Normal` / `RedAlert`), `Night` (bool), `Damage` (0–1), `GroveLife` (0–1 or per-zone).

Claude will wire gameplay to these. Anything not in `INTERFACE.md` is internal and may change.

## 8. Do not

- Do not copy any existing franchise ship, logo or silhouette.
- Do not use warm green for anything except real life.
- Do not call gates "wormholes".
- Do not bake the fleet name, player name or game state into art.
- Do not draw visible weapons.
- Do not move or edit rooms in `data/ark_layout.json`.
- Do not put living things on Earth.
- Do not start the next phase before Praj approves the current one.

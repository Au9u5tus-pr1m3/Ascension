# Deck floor plans (top-down, game-ready)

How each walkable deck of the Ark should look. These follow the approved layout in `data/ark_layout.json` and the floor plan image `Ark_floor_plan.png`. Use them as mood and style targets for the in-game decks; later, room-by-room tiles can be cut from the same style.

Generate each deck as one long image. If the result is too detailed to read, generate the bow half and the stern half separately with the same prompt.

## STYLE BLOCK (paste this before every prompt in this file)

```text
Original art for a dark hard-sci-fi game. Strict top-down orthographic view looking straight down at a starship deck floor plan, like a detailed architectural game map; no perspective tilt, no characters in focus. Interior style: industrial and lived-in, built by engineers and worn by long service: exposed structural ribs and beams, layered wall and floor panels with seams and bolts, cable runs and pipes along the walls, grated maintenance floors in corridors, practical recessed lights casting soft pools of light, small scuffs and wear on high-traffic paths. Materials: matte graphite and gunmetal panels, white ceramic modules, bronze trims, copper conduits. Space outside the hull is near-black blue with faint stars. Colour rules: cold pale-green light only for holograms; warm yellow-green only for real living plants, which are rare; a soft bronze-white glow on walls is the ship's mind. No text, letters, numbers, logos or watermarks. Original design only; do not copy any existing game, film or ship.
```

---

## 1. `deck1_command.png`

- **Save to:** `assets/ark/decks/deck1_command.png`
- **Aspect ratio:** 16:9 (generate wide; the deck is long)
- **Transparent background:** No

**Prompt:**

```text
Top-down floor plan of Deck 1, the command deck of a huge starship, bow pointing right. Accent colour: warm bronze trims and amber console light. A central corridor runs the full length from stern (left) to bow (right) with three square lift shafts along it. At the bow, a large bridge with a wide curved forward window onto space, rows of officers' consoles facing forward, a raised command platform and a small stair leading up. Above the corridor: an administration office with desks and record terminals; a briefing room with a long table; a map room with a round holographic star-map table glowing cold pale green; a fleet coordination room with large wall displays of ship outlines. Below the corridor: the commander's office, a records store, an officers' lounge with a hull window; next to the middle lift, a glowing circular server column ringed by a walkway; a comms room with antenna consoles and a sealed inner room behind a heavy locked door; a signal-processing room; a small security post near the bridge. Thick hull walls all round with a pointed bow.
```

## 2. `deck2_habitat.png`

- **Save to:** `assets/ark/decks/deck2_habitat.png`
- **Aspect ratio:** 16:9
- **Transparent background:** No

**Prompt:**

```text
Top-down floor plan of Deck 2, the living deck of a huge starship, bow pointing right. Accent colour: warm white light and soft beige panels, the most homely deck. A central corridor from stern to bow with three square lift shafts. At the stern, the Archive Vault: a long hall of rows and rows of sealed mind-storage pods with faint indicator lights. Above the corridor: a narrow port viewing station with a long window, crew lockers, a utility room, a large communal hall with clustered seating, game tables and a small music corner, and a medical bay with sleeve-fitting cradles shaped for robotic bodies. Below the corridor: spare-body storage racks, a maintenance store, a sleeve workshop with robotic arms over a workbench, a quiet chapel with a single soft light, a glowing circular server column ringed by a walkway beside the middle lift, a starboard viewing station with a long window, rows of small personal charging alcoves each with a keepsake, and the commander's quarters next to a private viewing window. At the bow, an open railed walkway overlooking a vast garden dome on the deck below, seen from above as a big dark opening with tree crowns glowing cold pale green. Thick hull walls with a pointed bow.
```

## 3. `deck3_science_life.png`

- **Save to:** `assets/ark/decks/deck3_science_life.png`
- **Aspect ratio:** 16:9
- **Transparent background:** No

**Prompt:**

```text
Top-down floor plan of Deck 3, the science and life deck of a huge starship, bow pointing right. Accent colour: cold teal light and clean white lab surfaces. A central corridor from stern to bow with three square lift shafts, and beside it a narrow tram track running the whole length with four small station platforms. At the stern: a sealed quarantine laboratory with airlocks and glass isolation tanks; below it a cold-storage biovault with frosted cabinets and a DNA archive of tall data racks. Along the corridor: a sealed xenobiology lab behind a red-lit locked door, a lander preparation bay with sample kits, a cold room, a specimen preparation room, five research labs in a row each with its own equipment (physics instruments, an engine test rig, armour samples, a communications lab, a neural-network-like sculpture of light for the mind lab), a research hall with a wall-sized summary display, and a locked chamber beside the garden holding a strange sculptural structure under construction. A glowing circular server column ringed by a walkway beside the middle lift. At the bow, the largest space on the ship: a vast garden dome of bare soil beds and paths, filled with translucent cold pale-green hologram trees, and in one small patch a single real plant glowing warm yellow-green; the tram passes through it in a glass tube. Thick hull walls with a pointed bow.
```

## 4. `deck4_engineering_hangars.png`

- **Save to:** `assets/ark/decks/deck4_engineering_hangars.png`
- **Aspect ratio:** 16:9
- **Transparent background:** No

**Prompt:**

```text
Top-down floor plan of Deck 4, the engineering and hangar deck of a huge starship, bow pointing right. Accent colour: copper-red light, warning stripes on the floor, heavier and dirtier than the other decks. At the stern, a fusion reactor hall with two massive round reactor housings glowing blue-white through vents. A central corridor from stern to bow with three square lift shafts. Above the corridor: engineering control with banks of gauges; a spare-parts store; a fuel storage and refinery hall with big spherical tanks and pipework running to a hull docking port; a fabrication hall with robotic gantries and half-made parts; a large port hangar with small wedge-shaped landers and boxy tug craft on painted pads and a launch door in the hull. Below the corridor: radiator and life-support control, coolant pumps, a tool store, an armoury with racks of drones and defence gear, a glowing circular server column beside the middle lift, cargo holds stacked with containers beside hull docking ports, and a matching starboard hangar. At the bow, a dry dock: a long open cradle frame holding a half-built escort ship. Thick hull walls with a pointed bow.
```

## 5. `ark_cutaway_side.png` (optional)

- **Save to:** `assets/ark/ark_cutaway_side.png`
- **Aspect ratio:** 16:9
- **Transparent background:** No

**Prompt:**

```text
Side cutaway diagram of a 12-kilometre starship, bow to the right, showing four stacked inhabited decks in the forward part of a long graphite spine: a command deck on top with a small glass observation crown above the bridge, a living deck, a science deck with a two-deck-tall garden dome glowing cold green at the bow, and an engineering and hangar deck at the bottom, with a keel level beneath. A glowing server column runs vertically through all four decks at mid-ship, three lift shafts run vertically, and a tram tube runs along the science deck. Behind the decks, most of the ship's length is fuel tanks, radiator wings glowing dull red and drive nozzles with a blue-white plume. Clean technical illustration, dark background, no text.
```

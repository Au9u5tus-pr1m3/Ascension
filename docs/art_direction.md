# Art direction

**The look is Astra's own design.** Praj's standing instruction is that specs give layout, purpose, mood and rules, and stop there. An earlier brief that described the look in detail produced a copy of the reference images, and he rejected it. So this file says what the visuals must achieve and must not break. It does not say how.

## Mood
- Grounded, industrial, lived-in hard science fiction. Things look built, used and repaired.
- Production quality on the level of the best space films and games. Not their ships, sounds or silhouettes.
- Quiet most of the time; overwhelming at the big moments: the first look at a gate, the jump, the first sight of a planet, a Type II arrival.
- The Ark interior is full 3D, walked in first person. It should feel intimate and lived-in, with consoles worth looking at, and windows that open onto the real scene outside.

## Fixed rules
- **Cold green means hologram or archive data. Warm green means real life, and nothing else.** No other use of either green, anywhere, including UI.
- The player is the only humanoid figure, and is seen only in first person (ARK-50, ARK-51). Crew are machine bodies, none human shaped.
- Earth has no blue, green or cloud. It is a city.
- No visible weapons on ships, except concealed ones revealed during war (UND-70).
- The Grove never shows on the Ark's exterior.
- No text, logos or fleet names baked into textures.
- Room layout comes from `design/ark-layout-v2.md`. Never move a room for the sake of a picture.

## Lighting rules
- One lighting approach for all of space, and one for the whole Ark interior, so every deck matches. Record the approach in `tracking/DECISIONS.md` the first time you choose it.
- **Every light has a source the player can see**: a star, a console, a lamp, a window, an engine. No unexplained fill light.
- In space the system's star is the key light, from its true direction. Shadows are deep. A different star gives a different colour of light.
- Inside, shadows fall consistently across a deck.

## Lighting that follows the game
These are switched by game state, in code. Never bake them into art.

| State | When |
|---|---|
| Normal | Default |
| In-world night | The ship dims on a cycle |
| Jump | Building through the booster burn and the jump |
| Red alert, running dark | A Type II detection (ARR-30) |
| Detected | An intelligent species has noticed the fleet (UND-04) |
| Damage | After a dangerous run, until repaired |
| Grove life | The Grove warms and fills as life pieces arrive (HOM-01) |
| Sleep | The player's quarters while asleep |

How each state looks is yours to design. Each must be recognisable at a glance and must not rely on colour alone.

## Performance
- Target and minimum hardware are in `AGENTS.md`, section 7.
- Set yourself a budget for lights, draw calls and texture memory per scene in phase 1, write it in `tracking/DECISIONS.md`, and hold to it.

## Proof
For every phase with visuals, put in `game/proof/phase_NN/`:
- A screenshot of each new scene or screen in each lighting state it supports.
- A short note of the frame rate measured, on what hardware, at what settings.

## Reference images
`concepts/` holds images from Praj. They show the mood and proportions he responds to. **Do not copy them**, and do not use them as textures or backdrops.

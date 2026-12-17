# Stage 1: Listen

From home, in orbit around Neptune, the player reads the light coming through a gate to learn what is on the other side, before choosing which gate to fly to (RUN-06; decided by Praj, 17 Dec 2026, replacing "at a gate, before jumping"). Any open gate can be listened to, and a gate can be listened to again. In the story this is Mira's method: she is the astrophysicist who first found the light coming from a gate (`../lore/canon.md`). Station: the observatory crown. Target length: 2 to 3 minutes.

## Step 1: Gather
- **LIS-01** The player aims at a faint, drifting source and holds it in the reticle. Signal builds while it is held and stalls while it is not.
- **LIS-02** Drift speed and how long gathering takes depend on the destination's distance: nearer is easier. Ranges are config.
- **LIS-03** The player can stop gathering early with a weaker signal, or continue to a full one. Signal strength (0 to 100%) carries into step 2.

## Step 2: Match
- **LIS-10** The gathered light is shown as a spectrum with dark absorption lines. The player slides element patterns along it until their lines align with the spectrum's.
- **LIS-11** Each correct match reveals one fact: star type, and elements present in the star and in planet atmospheres.
- **LIS-12** A weak signal hides some lines, so some facts cannot be matched and stay unknown.

## Step 3: Identify
- **LIS-20** The reading is compared with the catalogue of known systems (real exoplanet host stars from the NASA data).
- **LIS-21** **Known system:** if the destination is a catalogued system and the reading is good enough, the match names it. The player then sees the star, its planets and their layout before jumping.
- **LIS-22** **Unknown system:** if there is no match, the player sees only what the light told them, and the jump is blind.
- **LIS-23** Very distant destinations (other galaxies) can never be fully read. Some facts always stay unknown, whatever the signal.

## Result
- **LIS-30** Every fact is shown as known, as a range, or as a question mark. Nothing is silently hidden.
- **LIS-31** The game never blocks the jump. The player may jump on any reading, even none.
- **LIS-32** The true nature of the destination is fixed by the seed before Listen starts. Listen only changes what the player knows, never what is there.
- **LIS-33** A good reading can reveal a dead-end system (for example two stars and no stable planets) before the jump, so the player can choose another gate. A poor reading cannot.

## Research
- **LIS-40** Science research adds tools: steadier aim, faster gathering, sharper spectra, a larger catalogue. Each is a named upgrade with a config value.

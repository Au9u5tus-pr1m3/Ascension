# Vision notes: space view, gate jump and contact (Praj, 16 Dec 2026)

Status: **Praj's raw design decisions, 16 Dec 2026.** This is the source the specs were written from. The binding rules are in `docs/mechanics/`, `docs/game_bible.md` and `docs/ui_ux.md`; where they differ from this file, they win. A fuller copy with the discussion history is in the Ascension project on claude.ai.

## 1. Map and space view (one continuous zoom)
- The ship appears on the Solar System map as a dot or icon.
- Zooming all the way in becomes a **3D ship** that can be viewed from every angle, with the light of our Sun in the distance.
- The map is for zooming in, zooming out and planning. **Zoom goes to where the pointer is.**
- Everything moves **to scale, on real physics**.
- Because NASA data is stored, **any visited planet shows on the map**. Possibly procedurally generated.

## 2. Approaching and entering a gate
- When closing in on a gate, the map shows it and **auto-paths** the ship to it.
- When ready, the player **confirms** entry. Boosters fire and the gate is seen in the distance, growing larger.
- Entering the gate is a **space jump**, Star Wars style, with sound effects.
- The ship comes out the other side and is met with the **first view of the planet**. The jump always arrives close to the planet. This must be very dramatic.

## 3. Arriving at a Type II civilization
- Advanced structures are visible on arrival. The ship goes on alert at once and goes dark.
- **The ship is always detected.** A detection level rises over minutes.
- When it reaches a threshold: an **emergency pod** is sent back with the data, and the ship self-destructs.
- The player sees the self-destruct animation, then the camera pans to the pod re-entering our galaxy just as the gate closes, and the **new fleet appears on screen**.

## 4. Surveying a system (3D view)
- In the far-side system, the player clicks planets in a 3D view to learn: is there intelligent life, is it safe to send drop ships, and so on.
- **The player never goes down to a planet.** Drop ships are seen being sent down. (Existing class name: **Descender**.)
- A **gameplay mechanic is needed to keep the player busy while waiting.**

## 5. Type I and in-between civilizations (Type I, below Type I, up to about 1.5)
- First analyse their language and learn to communicate. They must be understood **before first contact**.
- The fleet stays **hidden from their detection** until then.
- If communication fails, war is the fallback. **Never go to war immediately.**
- After analysing the life, the player chooses an approach based on their intelligence and weapons technology. The game shows a **probability** for each approach.
- **War:** the planet's surface changes very subtly. Perhaps a nuclear explosion is seen, nothing big.
- **Infiltration:** sneak in and blend in with them. Only possible with Earth-like intelligence below Type I, and only after understanding their culture and language extensively.

## 6. Overall requirements
- These must be **very deep mechanics**.
- The UI must be **nice to use, not a load of text**.
- Content is procedural, which means many rules that could go wrong. This needs care.

## 7. View style
- Space, ships, gates, planets and the map: **full 3D** (ship viewed from all angles, gate growing in the distance).
- Ark interior: **full 3D, first person** (decided 16 Dec 2026). No third-person view. Hands may be shown, and the body may show faintly in reflections; if either is too much, leave it out.

## 8. Decisions on conflicts with earlier docs
1. **3D ships: yes.** Visuals are built side by side with the game mechanics, not after. (The v1 scope said no 3D ships.)
2. **It is a fleet.** Only the small ships dock in the Ark and leave through its bays; the rest travel as the fleet.
3. **Type II is automatic**, for drama. There are no Type II conflicts and no Type II diplomacy:
   - They may be Type 2.5 with near-light-speed capability. The assumption is that they are always a threat.
   - Turning the ship around is too slow, hence the pod and self-destruct.
   - Lore: we have learnt the Ascendants do not want us to interact with them. They always close the gate.
   - No alien ships may follow us back.
   - The player's own mind escapes in the pod.
4. **Type I:** study first, then contact, war last, infiltration as a third route.
5. **Real physics, but not necessarily real scale.**
6. **The five timed phases are dropped.** Last time it felt like clicking a button and waiting.
7. **Far-side years pass at home**, but the Republic never notices. Lumen always leaves a cloned digital signature in place, and the Republic does not care: it will be fighting its civil war for a millennium or more.

## 9. Run structure (approved shape)
Each stage ends when the player has done something, not when a clock runs out.
1. **Listen.** At the gate, read the light coming through. Near targets read clearly; far galaxies stay vague and the player chooses whether to go anyway.
2. **Commit.** Plot the approach, confirm, boosters, jump.
3. **Arrive.** The reveal: a living system, a dead three-body system, or Type II structures and the automatic escape.
4. **Survey.** The system map opens. Pick planets in the habitable zone, scan from orbit, send Descenders.
5. **Understand.** Only with intelligent life. Stay hidden, decode language and culture, then choose contact, infiltration or, last, war, with odds shown.
6. **Leave.** The player decides when.
7. **Home.** Life to the Grove, knowledge to research, Atlas reacts.

**Pressures instead of timers**
- **The gate's own timer.** Every gate has a countdown and cannot stay open forever. This is the main clock on a run.
- **Far-side years.** They pass at home too, so a long stay can mean gates ahead have closed.
- **Detection.** Rises while studying an intelligent world.
- **Supplies.** Fuel and Descenders are limited.

**Dead ends.** Sometimes the galaxy is so far away that we cannot tell what kind of system it is. A destination can turn out to be a two-star system with a three-body problem, and the fleet has to turn back. Dead-end jumps still give something small: a chemical, a reading, or a lesson from Atlas. Sometimes it is just a teaching moment.

## 10. Stage 1, Listen
- **Two hands-on steps.** First aim and hold the faint source steady to gather light. Then match the spectrum (slide element patterns until the dark lines align) to reveal star type and composition.
- **Finding where it is: a database match.** We are reading the far side through the gate. Once the star and planet system is understood from its light, the reading is run against a database to show where in our universe it lies. Preferably this uses known systems from the NASA data.
  - **Known system:** the match identifies it, so the player jumps knowing the star, planets and layout.
  - **Unknown system:** the player understands the light and roughly what to expect, but it is a **blind jump**.
- **Poor or far readings:** facts show as ranges or question marks and the player decides whether to risk it. Nothing blocks the jump.
- **Length:** 2 to 3 minutes. Science research adds tools that make later readings faster and sharper.

## 11. Stage 4, Survey
- **Orbital scan: layered passes.** The player chooses which scans to run (atmosphere, heat, radio, night-side lights). Each reveals a layer on the 3D planet and costs gate time.
- **Descenders: pick sites, then guide.** The player chooses landing sites on the 3D planet from the scan data, then makes calls as each team reports in (push on, hold, pull out).
- **Keeping busy while teams are down:**
  - Live sample analysis: samples arrive at the Cradle and are sorted and tested in a small lab mini-game.
  - Scanning the next planet and juggling several teams.
  - Fleet upkeep: Harvester fuel runs, Forges and asteroids.
  - Surface events: teams call in with problems and discoveries needing a quick decision.
- **Risks:**
  - Lost Descenders: storms, gravity or hostile life. There are 24; replaced only at home or by a Forge.
  - Contamination: a dangerous sample seals a Cradle and what was inside is lost.
  - Hidden intelligence: scans missed a civilization and a landing risks being seen, raising detection.
  - Low fuel: every scan and landing burns fuel; running short forces an early return.
- **Design note (Claude):** introduce these gradually over the first few runs rather than all at once.

## 12. Stage 5, Understand
- **Gathering language depends on their technology.**
  - Radio-age species: intercept the signals they leak into space, from a safe distance.
  - Pre-radio species: send hidden probes close to record speech and writing. Riskier.
- **Decoding: match words to scenes.** The player pairs repeating symbols or sounds with what is happening in the recording. Each correct pairing raises an understanding percentage.
- **Four things to study besides language:**
  - Technology and weapons: sets the war odds and how fast they would detect the fleet.
  - Culture and beliefs: sets the contact odds; required for infiltration.
  - Politics and factions: one people or many; lets the player pick who to approach.
  - Biology: which pieces of life they carry, and what a sleeve must imitate.
- **Hiding: closer is better but riskier.** Close orbits and probes learn faster and raise detection faster.
- **If detected early: they react by who they are.** Some hail, some hide, some attack. The player must respond with what has been learnt so far.
- **Odds with reasons.** Each approach shows a percentage plus the few things pushing it up or down.
- **Contact: a staged conversation.** A few rounds where the player picks what to say or offer from options their understanding has unlocked. The species' mood shifts visibly after each one.
- **Infiltration: run agents from orbit.** Crew go down in imitation sleeves. The player gives objectives and makes calls when their cover is tested.
- **War: a full campaign.** A longer fight for control of the planet across several steps. Still the last resort. Fought and shown from orbit. It is the largest single system here, so it sits late in the roadmap.

## 13. Home side
- **Research: keep the five tracks, refill them** (Science, Propulsion, Defence, Contact, Mind). Science sharpens Listen and scans; Contact speeds decoding and unlocks infiltration; Defence covers stealth and war.
- **Research time runs on in-world years.** Home keeps working while the fleet is away. Real time with the game closed no longer advances research. (Replaces the real-time clock and offline catch-up rules.)
- **Brain: nodes are assembled by hand.** In the Cradle bay the player fits the pieces of life brought home into the node, like a puzzle. The right research unlocks each slot.
- **On the Ark between runs:** Atlas's stories and the Grove, the named crew, and waking sleepers.
- Assumption until confirmed: repairs and replacement Descenders happen automatically at home.
- Unchanged, to confirm: the Brain's final node still needs 35 hours with the game open.

## 14. UI and controls
- **Three ways to play a run, the player's choice:**
  1. From the 3D space view, with slim panels sliding in over it.
  2. From the bridge, jumping between stations with tabs or keys.
  3. Walking the Ark to each station, each room opening its screen.
- **Each station screen is built once.** The three modes are only three ways of reaching the same screens. Build order: space view first, bridge hotkeys second, walking last.
- **Information lives on the object itself.** Overlays, rings, colours and icons on the 3D planet or ship. Text is a short label or a tooltip the player asks for.
- **Alert strip.** Icons at the screen edge light up when something needs the player; clicking one jumps straight there.
- **Time control: pause and speed up.** Mini-games and tense moments run at normal speed.
- Input: keyboard, mouse and controller.

## 15. Story notes
- **Why the player has a humanoid body.** Explained when the game starts: the player is from that era (pre-Upload Earth), and it would have been weird to give them any other sleeve.
- **The player needs sleep.** They are adjusting to synthetic life, and their brain has been left in its primitive state to help build the evolutionary Brain (idea still to refine).
  - Decided 16 Dec 2026: **sleep is only a way to wait or skip time.** A bar shows time passing. The player is always woken for anything important. There is no penalty for not sleeping.
  - Open: what the player sees while asleep (dreams, story).

## 16. Ark exterior and layout
- The first exterior image was **too long**. The Ark is shorter and stockier. Concept images: `concepts/ships/`.
- **The Grove is hidden inside the hull.** No external glass dome.
- New floor plan: `docs/design/ark-layout-v2.md` and `docs/ark_floor_plan_v2.png` (approved 16 Dec 2026).

## 17. Cosmetic ships
- Other ship designs are **ship skins**. Decided 16 Dec 2026: there are no levels and no level upgrades; ignore the earlier idea of unlocking by level.
- Ten concept images are in `concepts/cosmetic-upgrades/`. They are concepts only, not final.
- Assumption until confirmed: cosmetics change the Ark's exterior only, not the floor plan or any rules.
- Open: how the player gets or chooses a skin.

## 18. Target hardware
- Praj's PC: RTX 4060 or 4070. The performance budget targets a 4060, with a lower tier beneath it for other players.

## 18a. Engine, worlds and species (decided 16 Dec 2026)
- **Stay with Godot.** Unreal was considered and rejected for now: its scenes and assets are binary, so Astra could not build them itself.
- **Planets are generated from their data** (temperature, water, atmosphere, star colour), not from hand-made types.
- **Intelligent species are built from linked traits**, tied to their planet and to each other.
- **Their people are glimpsed, never seen clearly:** grainy footage, silhouettes, voices, writing.
- Bodies: anything upright. Species differ in how they organise, what they hold sacred, how they see strangers and their place in history. Similar species may exist.
- **Decoding is code-breaking on radio or vibration sounds**, a mini-game. Footage cannot be generated, so none is used. Once the player has broken enough, the work goes to the ship's language experts, who are **thinkers** (the name "Synths" was considered and dropped).
- How decoding plays (Praj's design): a voice transmission is shown as gibberish; the probe or landing party reports where it came from and what was happening; the player picks a key word from the report, and if it is in the sentence that word is translated everywhere from then on. A few tries per message. The player takes it to about 60%, then the thinkers finish and sometimes ask for a call. Modelled on the film Arrival, as a game mechanic and not a course.
- Decoding is never hectic: time runs, but nothing bad comes from taking your time. Enough understanding to act, never perfect.
- Non-intelligent life is shown as silhouettes, and Atlas describes it.
- Contact conversations are generated by rules from the species' traits.
- **How contact plays:** the player builds each message from words they have decoded; replies come in the species' language with gaps where words are unknown; the player chooses which group to approach when a species is divided. The player can offer knowledge, help with their troubles, or a promise to leave them alone. Telling them the truth about Earth was considered and not chosen.
- **How infiltration plays:** agents can collect life quietly, learn what signals cannot tell, plant listening posts, prepare the ground for contact, or look for a weakness in case of war (the chance of finding one is low). The player follows them on a view of the settlement from orbit. When a local speaks to an agent, the player chooses the reply from known words and customs. If cover is blown, the species reacts by who they are and the player chooses to extract, reveal the fleet, or cut the agent loose.
- **How war plays:** the aim is to disable, take and leave, not to conquer. Each step the player picks targets on the planet from orbit, and the species answers back. The fleet fights with **hidden weapons**. War is on the record for good. Beyond that it is just a risk: going to war is a choice, and the player can retreat at any time with nothing.
- **War losses:** the whole fleet can be lost to a Type 1.5 civilization. Otherwise losses are materials and thinkers. Thinkers can always be copied, but the lost ones are shelved, so there are fewer active thinkers and less processing power for research. Against a Type II the entire fleet is always lost; only the data node goes back, and a new fleet from Lumen is waiting when it arrives.
- **Pieces taken in war count the same as gifts**, since peaceful methods are always tried first.

## 21. The Brain and the ending (decided 16 Dec 2026)
- Nodes follow **the ladder of life, getting more complex**, arranged **more like a tree**: Sensing, Reflex, Instinct, then Memory and Imagination on one bough, Feeling, Bonding, Play and Language on the other, and Self at the crown.
- Hand assembly as a puzzle was rejected ("we need a better way"). Praj's idea: once all the nodes are built there is enough to build a brain; it is grown from **the player's own DNA, kept by their friend and colleague**, since some kind of tissue is needed to grow it.
- **Each node changes the ship**, and Atlas.
- **The ending:** the player tells Atlas the truth and he trusts them. The player chooses **who comes with them**. Then the fleet and Lumen leave the Solar System while the biological brain slowly grows, and the player takes a long sleep on the way to the solar system that gave the last piece. That last planet is a 99% match with Earth, the only planet with actual trees, with no humans, so preserved. They go **the long way, in our own universe**.
- Confirmed: **research, samples and findings build the nodes, and the nodes build up to the brain.**
- **The opening:** a memory first, then waking. The first hour is one guided run ending on the first life in the Grove. The truth returns in memories, a little at a time. A few named crew, each with a thread. **Memories return in sleep** (confirmed).
- **Memories have no clear faces:** always dreamy, like a low shutter speed, relying mostly on voice and dialogue.
- **Elias keeps talking to the player throughout** and gives information about the dark side of the Republic.
- The crew have names (Claude's proposal): Ilse Marek, Dele Okoro, Mirren Shah, Kofi Brandt, Hana Soto, Anselm Roy.
- The opening can be built late, but the script needs working on.

## 22. Story changes (decided 16 Dec 2026, later the same day; these override anything above)
- **The player character speaks aloud.** All dialogue is written; Praj will generate the audio once the game is polished.
- **Everyone on the ship knows the truth about the Republic.** Atlas thinks the Republic is the problem, not synthetic humans.
- **Atlas is chatty and joyful.**
- **The player is a fixed character** and needs a name. **Elias becomes a woman** and needs a new name. She is the love interest: she loved him for 200,000 years. When they travel to the new planet at the end, **their DNA builds the flesh and brain: Adam and Eve of the new universe.**
- **The opening:** a shot of Earth; the studio title, **Studio 95**, logo **95**; the date typed along the bottom like in films, with a beeping sound that is the same as the thinkers' computing sound; two voices ("You can't do that, it's not right." "I chose this." "Choice is an illusion."); a cut to news showing her as the first human to merge, with quick glitch images of riots; narration ("It started with thinking machines...") over Earth losing its green and blue and burning to desert in a time lapse; glitches; eyes open; Atlas speaks.
- Working names (Claude's proposal): **Aden Rao** and **Elia Varo**.
- **Rule to remember (Praj asked to be reminded if he contradicts it):** the main lead never talks to the female lead in person. He learns her story from messages she recorded for when he eventually wakes. Toward the end we understand she shelved herself until he wakes, but she is not woken; he and she just head to the new planet. This replaces her talking to him live throughout.
- Confirmed: the rule covers the present; the dialogue in the opening is before he is forced to merge. All her records are in his quarters; he listens one by one; **one unlocks after every node is complete**.
- **Names: Noah and Mira, first names only.**
- **The Brain has 47 nodes leading to 1.**
- **Mira's story (Praj, 16 Dec 2026):** Noah's mind was recovered 1,000 years ago, from the city (Earth). She became a thinker scanning every shelved mind in human history to find the right match; since most minds were made from the AI refined by Noah's mind, every mind had its signature, and it took her 100,000 years to find it. She did this while learning about and infiltrating the Republic. The 100,000 years took a toll on her (thinkers doing repetitive tasks for a long time have issues) and the Republic was getting close, so she shelved herself but made sure Atlas knew what to do. **Atlas is their kid**; we get it from her last recording. His memory was severed: he only remembers that he was a common man, not that he and many others were forced to upload as thinkers. Mira uploaded in hopes that she could save him. She made sure Atlas knew the truth; he just couldn't remember, and he'll never remember.
- **Thinkers never get tired; they hallucinate after 100,000 years of the same tasks**, like current AI. **A mind transferred from one chip to another has a shelf period of 2 years**, nothing at humanity's scale; Mira has to be shelved for longer. Praj asked for this to be a gameplay mechanic (`docs/mechanics/thinkers.md`).
- Mira uploaded **to save him from his simulation**; she knew what had happened but not how to get to him in the real world. She wanted to wake him only once the mission was set up, **so that his digital signature stays in the ship and not outside it**, away from the Republic; that took her 900 years.
- Correction on hallucination: it is not from one task. **After all the time, humanity had reached the limit of thought; that is where they realise they can't find anything new, just think of things, starting hallucination for all of them.**
- **The sleeps in the game are long, sometimes hundreds of years. That is the scale of time.**
- **Noah was not aware he had a son until the last recording**, heard after finishing the Brain. He is happy, and just goes to get his mind and Mira's slowly transferred into their biological brains and go on the long nap.
- **Atlas will call you Commander; then you ask him to call you Noah after a few missions.**
- **The six named crew are dropped** (they add expense with voice).
- **Mira is the second one to merge, first according to public figures.** The elite think she is volunteering in tribute to her love, but she knows the truth.
- She says "I chose this"; **that is why Noah goes to the elite to protest** that it is not ready. **She is told he died in an accident**, but she knows he is not dead; it is confirmed when she discovers his signature within her merged mind.
- **Mira is an astrophysicist.** She discovers the light coming from a gate while searching for Noah and working in the Republic. She finds the gates 10,000 years ago, understands them exactly when she finds Noah, and then sets about building everything.
- **Atlas never gets to know that Noah is his father.** Atlas has a strictly professional relationship with him until it becomes more like a friendship towards the end. Mira knows Atlas is her son but never reveals it.
- Mira **wakes up 100,000 years ago**, ran Lumen for a long time and **stopped 100 years ago**. **He decides** not to wake her: **they want to wake up as human.**
- Confirmed: **the gates close for good, and then you go on the long journey to your new home, to start again as human, but this time, take your time.**
- Rules: `docs/mechanics/worlds_and_species.md`, `docs/mechanics/understand_and_contact.md`.
- **Voices are typed text to speech** (ElevenLabs), not Praj's own voice dubbed.
- **Atlas and generated worlds:** asked how Atlas can speak about procedural content, Praj chose **whole lines per trait**. Each trait option has two or three recorded full sentences; names, numbers and alien words are shown on screen, never spoken. About 200 extra lines.
- **Changed two hours later:** Praj asked for a knowledge graph of words with connecting phrases that can be combined. Chosen: **phrases, joined at pauses**, not single words. About 300 pieces giving thousands of combinations.

## 23. Species trait lists (confirmed by Praj, 17 Dec 2026)
- Biology kept, plus: **tail or no tail; glows in the dark; size** (small, our size, huge); **main sense** ("how they see, like infrared, heat signature, only with sound, smell... we need more"): sight, heat, sound only, smell, sees far more colours; **lifespan; how they move; active by day or night; what they eat**.
- Organise kept, plus: ruled by priests; no leaders at all; an empire and its subjects; **one mind civilisation, rare**.
- Sacred kept, plus: their makers; the dead and the afterlife.
- Strangers kept, plus: worship you; divided.
- History kept, plus: in decline; the last few; just beginning.
- Technology kept, plus: stone and story; fallen from a higher age.
- Not chosen: touch and ground tremor; electric sense; a people with nothing sacred; indifferent to strangers; grown technology.
- Lists and links: `docs/mechanics/species_traits.md`.

## 24. Sleeves (Praj, 17 Dec 2026)
- "When we have to wear their sleeves, we need enough samples and tissue and knowledge about them before we can create the sleeve."
- Tissue comes from **taking one of them**.
- A minimum of each need to build, and more is better; "it can be more than just that 3, we can decide and improve".
- Traits change how hard the sleeve is, **and some are impossible** (one mind; huge size).
- "We take them, but never kill them. We return, with memory, we don't understand how we could wipe any memory. We keep them sedated throughout."
- "We return them only once we leave."
- "Can we choose not to sedate them to understand their language?" Yes: waking is a choice, and **they can refuse**. Faster language, heavier on the record. Seen as **voice and silhouette only**.
- Taking is **not possible at Type 1.5 or above** (Praj's message said "can"; confirmed he meant can't).
- "It's not easy to understand the language without context... so we need the mini games to build a minimum, the thinkers do the rest with the abductee."
- "We strategically abduct someone who won't be missed."
- Language: "it assumes it has a sound based language; if it's a sign based language the thinkers work it out; other, idk" (undecided).
- Rules: UND-81 to UND-90.

## 25. Worlds, civilisations and Atlas's voice (Praj, 17 Dec 2026)
- Atlas's clips must be **full sentences**; the first draft was too short.
- Praj proposed making worlds in advance with fixed dialogue instead of generating them in play. Chosen: **three layers**: a tested pool made in advance, shared full-sentence Atlas clips, and 20 to 30 hand-written special ones with unique voiced dialogue.
- His change: **the pool is 1,000 types of civilisation; the world (planet, system) is procedural; the name given to the civilisation is different each time; different star systems.**
- Rules: SPE-25 to SPE-28.

## 26. Calendar, gates and navigation (Praj, 17 Dec 2026, decided in another chat; clashes settled here)
- Full text: `docs/lore/sol_calendar_and_gate_schedule.md`. Two clocks (Earth years and the Sol date); gates spaced and angled by the digits of pi; three gates always open; the Waking c. 202,060 with gates 4, 5 and 6 at 3, 43 and 163 years; fleet at 1% of light speed, parked at Neptune; point-and-plot navigation.
- **Listen is done from home, before choosing a gate.**
- **Noah: uploaded by force 2053 to 2055, shelved 2061. Both are true.**
- **Gate 4 teaches the recall, safely**: its clock is real, the recall cannot be refused on run 1.
- **Real numbers, compressed view.**
- Rules: GAT-06 to GAT-09, GAT-12, GAT-22, TIM-06, TIM-07, TIM-14, SPC-06, SPC-21, SPC-24, SPC-43 to SPC-46, RUN-06.

## 19. Working model (decided 16 Dec 2026)
- **Astra builds everything** (code and visuals). Praj and Claude write the specs, phase files and review notes.
- **Start clean:** the current build is to be archived to a branch and rebuilt from the new docs. The existing rule tests are the reference list for the new rules.
- **Full game documented, phased.** Astra stops after every phase for Praj's test.
- Done 16 Dec 2026: the new structure, the rewritten `AGENTS.md`, and the archive branch `archive/v1-build`.

# Stage 5: Understand, then contact, infiltration or war

Species are generated as described in `worlds_and_species.md` (SPE-01 to SPE-23). Only when a system has intelligent life below Type II (from pre-radio peoples up to about Type 1.5). The fleet starts hidden. **War is never the first move.**

## Staying hidden
- **UND-01** The fleet is undetected at the start, unless Survey gave it away (SUR-32).
- **UND-02** A detection level rises with what the player does: closer orbits and probes learn faster and raise it faster. Parking far away and listening raises it slowly or not at all.
- **UND-03** How easily a species detects the fleet depends on its technology.
- **UND-04** If detection reaches its threshold before the player has chosen an approach, the species reacts according to its own culture and technology: some hail, some hide, some attack. The player must answer with what they know so far.

## Gathering language
A species' language reaches the fleet as **signal**: radio for a radio-age species, and vibration (speech, drums, machinery, picked up by probes) for one without radio. There is no filmed footage anywhere in decoding; everything is generated from the species' language (SPE-06).
- **UND-10** A radio-age species leaks radio signals that can be recorded from a safe distance.
- **UND-11** A pre-radio species has no radio. The player must send hidden probes close to pick up vibration, which raises detection.
- **UND-12** Collecting signal takes in-world time. The more varied the sources, the more the player has to work with.

## Decoding
Designed with Praj, 16 Dec 2026. The model is the film Arrival: learning a language from nothing, a piece at a time, where a single misread word can matter. It is a game mechanic, not a linguistics course, and it takes the **ideas** only. Each species' symbols and sounds are generated and original; do not imitate that film's symbols or any other franchise's (`AGENTS.md`, section 9).

**How it plays**
- **UND-20 A transmission** is a short sentence in the species' language, shown as a row of their symbols and heard as their sounds. At first it is all unreadable.
- **UND-21 The report.** Each transmission comes with a short report from the probe or the landing party that picked it up: where it was and what was going on. Example: *"Picked up at a harbour at dawn. Boats were leaving."* Reports are generated from the same situation the sentence was generated from, so they are always true and always relevant.
- **UND-22 Trying a keyword.** The player picks a key word from the report (harbour, dawn, boats, leaving). If that idea is in the sentence, its symbol lights up and is translated. If not, nothing happens. Words are picked, never typed, so it works on a controller and there are no spelling or synonym problems.
- **UND-23 A few tries per transmission** (config; start at 3), so the player thinks about which word is most likely. There is no timer. New transmissions keep arriving, so the player is never stuck.
- **UND-24 It snowballs.** Once a symbol is known it is shown translated in every transmission from then on, old and new. Sentences become readable piece by piece, and each known word makes the next easier to find.
- **UND-25 Understanding** of the language (0 to 100%) is the share of the species' working vocabulary the player and the thinkers have translated.

**Simple first, then harder**
- **UND-26 Three tiers of words**, learned roughly in order because the later ones only appear in sentences once the earlier are known: **things** (water, star, boat, child), then **actions** (leave, build, give, fight), then **intent** (want, why, trade, purpose, peace). Contact depends on the intent words.
- **UND-27 No grammar to study.** The player never learns rules of word order or endings. Depth comes from the tiers and from UND-28 and UND-29.

**What makes it matter**
- **UND-28 The language shows who they are.** What a species has many words for, and which words turn up most, follows from its traits (SPE-01). A people who hold the sea sacred have several words for water. The player learns the culture by learning the words, and this feeds the culture and beliefs studies (UND-31).
- **UND-29 Ambiguous words.** Some symbols have two possible meanings that the evidence so far cannot separate (the classic case: *tool* or *weapon*). They are shown as ambiguous. More transmissions can settle them. Going into contact with a key word still ambiguous risks a misunderstanding (UND-51), and this is shown in the odds (UND-41).

**The handover**
- **UND-38 At about 60% the player hands over to the thinkers**, the ship's language experts (config). From then on understanding rises on its own over in-world time.
- **UND-39 The thinkers sometimes ask.** Now and then they bring the player a word they cannot settle, usually an ambiguous one, with the evidence. The player makes the call. A good call speeds them up; a wrong one leaves a wrong meaning in place until evidence corrects it.
- **UND-34 Never perfect.** About 60% opens contact and about 80% opens infiltration (config). The last stretch is slow, so going in early with gaps is a real choice.

**Pace**
- **UND-35 Never hectic.** In-world time keeps running while the player decodes, but nothing bad comes from thinking time. Detection rises only from what the fleet sends out or how close it parks (UND-02). The gate's countdown still applies to the run as a whole.
- **UND-36** Contact research gives more tries per transmission, reveals hints, and speeds the thinkers.

**Generation**
- **UND-37** Sentences are generated from situations the fleet can actually observe on that world, using that species' vocabulary. A test generates many languages and proves that, for each, 60% can be reached from the transmissions offered using only words that appear in reports.

## What else to study
Each has its own 0 to 100% understanding and its own sources (signals, probes, orbital observation, samples).
- **UND-30 Technology and weapons.** Sets the war odds and how fast they detect the fleet.
- **UND-31 Culture and beliefs.** Sets the contact odds. Required for infiltration.
- **UND-32 Politics and factions.** Shows whether they are one people or many, and lets the player choose whom to approach.
- **UND-33 Biology.** Shows which life pieces they carry, and what an imitation sleeve must look like.

## Choosing an approach
- **UND-40** Three approaches: contact, infiltration, war. The player can also leave.
- **UND-41** Each approach shows its odds as a percentage, with the few factors pushing it up or down named beside it (for example "language 80%", "weapons unknown").
- **UND-42** An unknown factor counts against the odds and is shown as unknown, so the player can see what to study next.
- **UND-43** War cannot be chosen until contact has been tried and failed, or the species has attacked first.

## Contact
Designed with Praj, 16 Dec 2026. Contact is by signal. The player never goes down, and the species' people are never seen clearly (SPE-20).

**Who you talk to**
- **UND-44** If the species is divided (rival nations, clans, city states), the player chooses which group to approach. The politics study (UND-32) shows the groups and what is known of each. With politics unstudied, the groups are not shown and whoever answers is decided by the species' traits.
- **UND-45** The other groups notice. Approaching one may please or anger the rest, and each group wants different things. This follows from how they organise and their place in history (SPE-01).

**Speaking**
- **UND-46 The player can only say what has been decoded.** Each message is built from an intent (greet, reassure, ask, offer, promise, withdraw) and words chosen from the known vocabulary. A gap in vocabulary limits what can be said.
- **UND-47** Before sending, the game shows the risks of the message: any word in it that is still ambiguous (UND-29), and, where culture is understood, how this group is likely to take it. Nothing is sent until the player confirms.

**Their replies**
- **UND-48** A reply arrives in their own symbols and sounds. Words the player knows are translated; the rest stay unreadable. With low understanding the player really cannot follow part of the answer.
- **UND-49** Replies, wants, and reactions are **generated from the species' traits by rules**, never hand-written per species: their opening mood from how they see strangers; what pleases or offends from what they hold sacred; what they ask for from their place in history; who speaks, and for whom, from how they organise. Every sentence they send is made from their own vocabulary.

**The conversation**
- **UND-50** A staged conversation of a few rounds (config; start at 3 to 6). There is no timer within a round.
- **UND-51** The group's mood is always shown and shifts visibly after each round. A message containing an ambiguous word may be taken the wrong way: a **misunderstanding**, which drops mood sharply. It can be repaired in a later round if the player has the words to explain.

**What the player can offer**
The player cannot tell them the truth about Earth; that is not an option in the game.
- **UND-54 Knowledge.** Science or medicine they lack. Most welcome it; some distrust it. It costs the fleet knowledge to prepare, and it is recorded on the map as a world the fleet changed.
- **UND-55 Help with their troubles.** Aid suited to their place in history: rebuilding for a people in collapse; an advantage for a people at war. Helping one side of a conflict raises the others' hostility and can draw the fleet in.
- **UND-56 A promise to leave them alone.** The fleet takes only what is freely given and does not return. It costs nothing and builds trust quickly, but once given, the player cannot ask for more than that.

**How it ends**
- **UND-57** Outcomes, from worst to best: **refused** (talks fail); **tolerated** (the fleet may sample wild life unhindered); **gift** (they freely give their life pieces); **friends** (a gift, plus knowledge of their own).
- **UND-52** Success (gift or friends) brings the most knowledge and that world's life pieces, freely given.
- **UND-53** Failure (refused) ends the talks. The player then chooses: leave with what they have, or go to war.

**Fairness**
- **UND-58** For every generated species there is at least one path to a gift for a player with full understanding, and a test proves it. Odds shown (UND-41) match the real chances within a small tolerance, and a test proves that too.

## Infiltration
Designed with Praj, 16 Dec 2026. Crew go down in sleeves made to pass as the locals, and the player runs them from orbit. The player never goes.

**When it is possible**
- **UND-60** Available only for an Earth-like species below Type I, and only when language and culture understanding are both high (config; start at 80%, UND-34).
- **UND-61** Agents wear imitation sleeves. A sleeve cannot be grown until the fleet has enough of the species to copy (UND-81 to UND-85), and the Contact research that unlocks sleeves is done. A poor imitation raises suspicion from the start.
- **UND-81 What a sleeve needs** (decided by Praj, 17 Dec 2026). Before a sleeve can be made the fleet must have enough **samples**, enough **tissue**, and enough **knowledge** of the species. The list of needs can grow beyond these three; it is config, and Praj and Claude will add to it and tune it.
- **UND-82 A minimum to build, and more is better.** Each need has a minimum (config). Below any minimum, no sleeve. Above them, more of each makes a better sleeve, and a better sleeve starts with less suspicion (UND-69). The sleeve screen shows each need as a level with its minimum marked, and the quality the sleeve would have now. Going down early in a poor sleeve is the player's choice.
- **UND-83 Tissue comes from taking one of them, and the fleet takes someone who will not be missed** (decided by Praj, 17 Dec 2026). The fleet takes a living person from the surface for study. It is the only source of tissue. The taking is strategic: the thinkers look for someone who lives apart or alone, whose absence nobody will notice, and offer the player those candidates on the view from orbit. The better the culture and politics studies (UND-31, UND-32), the more candidates and the surer the judgement. The player picks one and the moment. The only risk is being seen in the act, which raises detection (UND-03). **It is on the record for good** (END-02), seen or not.
- **UND-86 Taken, never killed, and returned when the fleet leaves** (decided by Praj, 17 Dec 2026). The person is **kept sedated unless the player chooses to wake them** (UND-89) and is **never killed**. They stay aboard for the whole of the fleet's time at that world and are **returned only once the fleet leaves**, to where they were taken from. **They keep their memory**: the fleet does not understand their minds well enough to wipe anything. If they were never woken they remember being taken, up to the moment they were sedated, and nothing of the ship. The return is part of leaving (RUN stage 6): the fleet cannot leave a world without it, however hurried the leaving. No option anywhere in the game harms or kills them, and a test proves every taking ends in a return.
- **UND-87 Their absence goes unnoticed.** Because of UND-83, nobody searches and the species' mood does not change while the fleet stays. Tissue study goes on while the person is aboard, so the tissue level rises slowly over the stay (UND-82). Their own story is told only after the fleet has gone, so it changes nothing on this run; it is written to the record.
- **UND-88 Only below about Type 1.5** (decided by Praj, 17 Dec 2026). A person can be taken only from a species below about Type 1.5 (config). At or above that they are too advanced and would catch it; the option is not offered and the game says why.
- **UND-89 Waking them is a choice** (decided by Praj, 17 Dec 2026). The default is sedated. The player may wake the person so the thinkers can learn the language by talking with them, which raises understanding far faster than transmissions alone. **It only helps once the player has built the minimum by decoding** (decided by Praj, 17 Dec 2026): a language cannot be learnt from a speaker without context, so before the handover to the thinkers (UND-38, about 60%) a woken person adds nothing. After it, the thinkers do the rest with them. For a signed language the thinkers reach that minimum on their own (`species_traits.md`). **They can refuse.** How much they give follows their traits (`species_traits.md`): a curious or welcoming person gives a lot, a fearful or hostile one gives little or nothing, and what they hold sacred decides what they will not speak of. The player can sedate them again at any time. **The cost:** once woken they remember the ship and the people on it, it weighs more heavily on the record than a taking alone (END-02), and the story they carry home is far larger (UND-87).
- **UND-90 Voice and silhouette only.** A woken person is held in a dim room in the Cradle bay. The player hears them, in their own species' sound (SPE-06), and sees a shape behind frosted glass, never a clear view (SPE-20). Their words reach the player the way any transmission does, with gaps where words are unknown (UND-48). No spoken lines are recorded for them.
- **UND-84 Samples and knowledge.** Samples are what the species leaves behind and lives among (traces, food, tools they have handled), gathered by Descenders and probes (SUR rules). Knowledge is the biology study (UND-33) together with language and culture (UND-60).
- **UND-85 Traits change the cost, and some species cannot be imitated.** Each unusual trait in a species' biology raises what is needed (config): four arms, a glow, a tail, a size unlike ours, a main sense of smell and taste (`species_traits.md`). **A one-mind species and a huge species can never be imitated**; on those worlds infiltration is closed, and the game says so and says why. A test generates many species and proves that the cost follows the traits and that the impossible cases are always refused.

**What agents can be sent to do**
Each agent is given one objective at a time.
- **UND-62 Collect life quietly.** The life pieces people keep close: crops, animals, the people's own biology. Things a Descender cannot take unseen.
- **UND-63 Learn what signals cannot tell.** History, science and beliefs from the inside. A lot of knowledge, and it raises the studies.
- **UND-64 Plant listening posts.** Hidden devices that feed decoding and the studies for the rest of the run.
- **UND-65 Prepare the ground for contact.** Find who really holds power and what they want, improving contact odds with that group (UND-41).
- **UND-66 Look for a weakness, in case of war.** The chance of finding one is low (config). If found, it improves war odds (UND-41) and can be used in the campaign.

**Following the operation**
- **UND-67** The player sees the settlement from orbit, with each agent as a marker, a suspicion level on each, and short voice reports from the agents. No footage, and no clear view of the people (SPE-20). Settlements are generated (SPE-24).

**Cover tests**
- **UND-68** From time to time a local speaks to an agent. Their words arrive in their language with gaps, like any transmission (UND-48). The player chooses the reply from words they know and customs they have studied. A gap in vocabulary or an unstudied custom is exactly where an agent slips.
- **UND-69** A good reply lowers suspicion; a poor one raises it. There is no timer on the choice.

**Blown cover**
- **UND-59** If suspicion reaches its threshold, the agent's cover is blown. The species reacts by who they are (seize, expel, fear, revere). The player then chooses: **extract** the agent with a Descender, which risks the fleet being seen; **reveal** the fleet and open contact on poor terms; or **cut the agent loose**, losing them and what they carried.
- A success brings its objective's reward without the species ever knowing the fleet was there.

## War
Designed with Praj, 16 Dec 2026. The last resort, fought and shown from orbit. Going to war is the player's choice, and it is a risk, nothing more: they can walk away at any point with nothing.

**When it is possible**
- War can be chosen only after contact has been tried and failed, or the species has attacked first (UND-43).
- **UND-70 Hidden weapons.** The fleet shows no weapons. It carries concealed ones that only come out for war, and they must first be unlocked by Defence research (`research_projects.md`). Without them the player cannot choose war; if attacked, they can only retreat.

**The aim**
- **UND-71 Disable, take, leave.** The fleet knocks out the species' ability to stop it, sends Descenders to take the life pieces by force, and goes. It is not conquest and the world is not held.

**The campaign**
- **UND-72 Targets.** From orbit the player sees what can be struck: defences, command, launch sites, power. What is shown depends on the technology study (UND-30); unstudied targets stay hidden. A weakness found by agents (UND-66) appears as a target of its own.
- **UND-73 Each step** the player picks targets, limited by weapons and fuel, and strikes. Then the species answers back, according to its technology: a people without flight cannot reach orbit at all; an atomic or spacefaring people can hurt ships.
- **UND-74 Odds** for the step are shown with their reasons before the player commits (UND-41).
- **UND-75 Taking.** When the species can no longer stop the fleet, Descenders go down and take the life pieces. Resistance on the ground can still cost Descenders (SUR-30).

**Risk and retreat**
- **UND-76 Retreat at any step.** The player can break off before or after any step. A retreat before the taking brings home nothing from that world.
- **UND-77 Losses** (decided by Praj, 16 Dec 2026). Against most species, what a step can cost is **materials and thinkers**. Lost thinkers are not gone for good, since minds can always be copied, but they are shelved: the fleet has fewer active thinkers, so research and the thinkers' other work run slower (HOM-22).
- **UND-80 The whole fleet can be lost** to a species at the top of the range, around Type 1.5. The odds show this risk plainly before each step (UND-74). A lost fleet follows RUN-32: the data comes home and Lumen has a new fleet waiting.

**What it looks like**
- **UND-78** Subtle and distant: lights going out across a night side, a far-off flash. Nothing graphic, and never a view of the people (SPE-20).

**What it leaves**
- **UND-79 On the record.** The world is marked on the map for good as one the fleet attacked, Atlas remembers it, and contact with that species is closed for the rest of the game.
- War yields life pieces but little knowledge. **Pieces taken by force count the same as pieces freely given** (decided by Praj, 16 Dec 2026: the fleet always tries peaceful ways first, so war is never a shortcut). See HOM-33.

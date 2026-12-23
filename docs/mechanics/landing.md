# Going down: the landing

**The goal: he stands on another world for ten to fifteen minutes, finds what is worth carrying home, and decides for himself when to turn back, while the place gets more dangerous every minute.**

One landing is one site: a craft, about 500 metres of ground, six carriers and a clock he can see in the sky. The same site can also be visited without him: with the scout drone, or through the eye of the team's crawler. The survey sends him there and takes back what he brings (`survey.md`, SUR-24 to SUR-26).

> **Chosen by Praj on 23 Dec 2026** ("walk one landing site: ride the lander down, explore about 500 m on foot", "explore, danger builds", "I think it's best we go down with them as well"). Built the same day in `src/Core/Land` (rules), `src/Land` (what is seen and heard) and `shaders/land`. All numbers are in `data/land.json`, all of Atlas's lines in `data/lines_land.json`.

## The place
- **LND-01** One site is one seed and one kind of ground. The same site always has the same hills, stones, plants and finds, so a second visit is to a place he knows.
- **LND-02** The ground depends on what the survey says is there: every terrain in `data/survey_rules.json` changes the proportions of its world's landscape. Finds, dangers and their strength today come from the survey as well.
- **LND-03** From the ramp he sees at least three landmarks, and each has something worth the walk. A landmark can be read with the scanner for a little knowledge. The craft always lands so that the largest thing of the place stands in the open ramp and pulls him out: the arch on the coast, the vent with the living world over it on the ice, the burning mountain beside the star on the ember world. The first time on each world, Atlas says one line about it.
- **LND-04** The living world is a warm coast: an arch, a stair of pools, a ridge of sails, old shells, a hollow rock, a headland. The ice moon is a blue cracked plain under the living world, which fills the sky: a vent that breathes, a window down into the sea, a raised plate, a field of ice teeth, a hollow that sings. The ember world is black glass on the line where night begins, with the star always half down: a burning mountain beyond the edge of the site, which he sees from everywhere and cannot reach, a river of molten rock with one crossing, chimneys that throw sparks, standing glass, a hollow tube, a garden of old pods, and the edge of the day. The giant has no ground.
- **LND-05** What is alive is warm green, and nothing else is. Large creatures are only shapes far off. Nothing on any site looks made. Trees grow on the tree world only.

## The ride
- **LND-10** He boards the craft in the hangar and rides in its seat: the bay door, once round the ship, the fall, fire on the glass where there is air, a curtain of ice where there is none, smoke over the ember world, and the ground. The site is built meanwhile, so there is no loading screen.
- **LND-11** The first ride is seen whole. Later ones can be skipped by holding Space.
- **LND-12** He lowers the ramp himself. On the way back he sits down, and the craft lifts when he says so.

## On foot
- **LND-20** Noah goes alone and is the only one who walks on two legs. The team are machines.
- **LND-21** The scanner is in his left hand. Raised, it calls out, and what is worth finding answers with a light. Held on a thing, it says what it is, what it is worth and whether it bites.
- **LND-22** He kneels and takes a find with his own hand, and sees that hand and nothing else of himself. Close to the find, he waits for it to rest between two beats, then closes his hand. Too soon and it flinches. A dangerous one that he has not read hurts him.
- **LND-23** Six carriers. When they are full he puts down what is worth least, or hands everything to the team.
- **LND-24** What the team has is safe, whatever happens to him. Finds that lie deep need the team's drill.
- **LND-25** Now and then a machine asks for him: a stone lies on its foot and he lifts it off, or a drill walks off its mark and he holds it true. Helping takes seconds and earns a find.
- **LND-26** The jets lift him over what he cannot climb: one short push, then they fill again. The pull of each world is its own; on the ice moon he can jump over a house.
- **LND-27** The lander loses him at the edge of the site. The game warns him and pushes him back.
- **LND-28** He can always see where he puts his feet. When the light goes, the lamp on his helmet comes on by itself; on the ember world it is on from the start. When he turns away from the star his eyes open, and the ground between things comes up out of the dark. On the ember world cracks beside the ways glow and light the sand around them.

- **LND-29** Atlas explains a thing once in a game: a danger, a kind of find, a place, what the scanner does. After that he only names it. What he says on every landing comes in several forms, so that the third landing does not sound like the first, and where a line would be wrong on a world (cloud over the ash, a sea on the ice), that world has its own. In `data/lines_land.json` a line can carry `when`: `first` is never said again, `again` only where he has stood before.

## Danger
- **LND-30** The danger only grows. It has five stages (calm, turning, warning, worse, last), and at the end the lander has to leave. How long that takes depends on the world, on how bad the dangers are today, and on the craft.
- **LND-31** The clock is in the sky first and on the screen second. On the coast a storm front stands on the horizon and climbs until it is overhead. On the ice the star goes down and the shadow of the ridges runs in over the plain. On the ember world a wall of ash climbs over the star: the light goes first, and the wind comes after it.
- **LND-32** At every moment he can tell three things without reading: how long he can stay, which way the lander is, and what in front of him is worth taking. The line at the top shows the time: a white point for now, a small house for when he would be back if he turned round now, red where it gets dangerous, and under it how long he can still stay out; lamps along the ways run towards the lander, and a light stands over it when it is time to go; every find has a ring that says take it, take care, or leave it. On his first landing each sign also says its name for a minute and a half (Body, Jets, The team), and once in a game Atlas explains the line at the top, the scanner if he forgets it, and what the team is for.
- **LND-33** Whatever can hit him in one blow announces itself first: sparks before lightning, a glow before a vent, a creak before the ice gives. He always has time for one step.
- **LND-34** The dangers are the survey's own: storm, tide, animals, poison, vents, quakes, dust, cold, thin ice. A danger that he meets is known from then on.
- **LND-35** Harm shows on him: four stages, seen in his seams, heard in his body, felt in his pace, and in the end in his sight. The lander heals him. A roof of rock or ice keeps the sky off and heals a little.
- **LND-36** If his body gives out, he wakes in the pod in a spare one. What he carried is gone, what the team had is not. The craft comes home without him.
- **LND-37** Molten rock costs him a fixed share of his body (`lava` in `data/land.json`) and throws him off at once, in one arc, to the nearest ground that holds. It cannot trap him.

## The drone and the crawler
- **LND-40** Both show the same ground as the walk, with the same finds in the same places. What is marked from above is marked when he walks there.
- **LND-41** The drone flies for about two minutes. He looks at a thing and holds: finds and dangers are marked. The wind has more say the longer he stays.
- **LND-42** The crawler goes for one find that lies deep. Its cells run down faster on steep ground, so the way has to be picked. At the find he holds the drill true. The weather is on its way all the time.
- **LND-43** All three worlds that have ground have both. Where a place is not built yet, the table in the lab plays them over a small relief of it.
- **LND-44** On the ice moon there is no air: the drone rides on small jets, glides further, and no wind pushes it. Molten rock stops the crawler.

## Fairness
- **LND-50** No blow without a warning, no harm from a hidden roll. Everything that hurts him can be outrun, stepped out of or sat out.
- **LND-51** A script walks many landings and checks that a careful visitor comes home with full carriers and that a careless one falls: `src/Core/Land/LandTests` (run by the test scene). A person has not checked it yet.
- **LND-52** Escape opens the menu anywhere, and the weather waits.
- **LND-53** At most one tip stands in the corner: a thing he has not done yet in this game, at the moment he could do it (raise the scanner, read a thing, use the jets, hand his finds to the team, record a place). Once he has done it, it never comes back.

## How it grows
A new place needs four things: a class that makes the ground from a seed and places its landmarks (`src/Core/Land`, one file per world), the surfaces and shapes for it, a list of what stands where, and its lines for Atlas. Ride, walking, scanner, finds, team, dangers, body, drone and crawler work on it as they are.

The light and the air of the ground are values that all shaders share (`land_star`, `land_haze` and eleven more). They lie in one table with every part of the ship that has numbers of its own (`limits/global_shader_variables/buffer_size` in `project.godot`). If that table is full, the ground burns white; the engine's log then says `Failed allocating global variable 'land_star'`.

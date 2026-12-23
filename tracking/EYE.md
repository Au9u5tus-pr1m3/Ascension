# EYE: what Praj will say

By `eye`, third pass, 23 Dec 2026. I built none of this. I went through the game as he does, 1920x1080, from where he stands. Everything here was seen in pictures taken by a script; **no person has played it.**
How bad: 1 stops him, 2 he will mention it, 3 only we see it. Pictures are in `/home/claude/review/eye/`.
**State at the closing of the tree, 23:15.** Nothing of mine in the game has changed since 22:52. The two pictures the lead asked for: `grove_vial.jpg` and `bridge_cross_bar.jpg`.

**Done, seen** = the picture after the change was looked at. **Changed, not seen** = the code is in the tree, but nobody has looked at a picture of it yet.

| # | Where | What he would say | How bad | Picture | State |
|---|---|---|---|---|---|
| 1 | Chair, E to stand and sitting down | "The camera flies through the back of the chair and through his head" | 2 | chair_rise.jpg, chair_rise_new.jpg, chair_sit_new.jpg | done, seen: both ways past his right temple |
| 2 | Chair, at the glass | "I can't read that": distance and days left half hidden behind the bar of the little screens | 2 | chair_front.jpg, chair_readout_new.jpg | done, seen |
| 3 | Chair, looking down | "His hand isn't on the lever" | 2 | chair_down.jpg, chair_down_new.jpg | done, seen |
| 4 | Launch, guard and switch | "His finger goes through it" | 2 | - | done, seen |
| 5 | Launch, 0:50 to 1:20 | "Is something still happening?" | 2 | - | the lead made the burn 44 s instead of 62 |
| 6 | Many stops: switchgear, fibre arch, magnetic spine, cabin passage, heat exchange | "That pipe ends in the air" | 2 | loose_pipes.jpg, ends_new_1 to 3.jpg | done, seen in 24 views of 15 stops: `art/pipe_ends.py` runs each into its wall |
| 7 | Gyroscope, airlock, hangar, fabrication | Plain white boxes, cabinets with a bare side, plain blocks with a pipe out of the top | 2 | gyro_boxes.jpg, ends_new_1 to 3.jpg | done, seen: screwed covers, vents, hatches, dials |
| 8 | Fabrication, scrap recovery, crawler bay, heat exchange | "Black hole in the wall": slots where nothing was built | 2 | ends_new_1.jpg, ends_new_2.jpg | done, seen: filled with the ship's own housings |
| 9 | Pod, first minute | Black patches round the window with square pixels at their edges | 2 | pod_frost.jpg, pod_frost_new.jpg | done, seen |
| 10 | Pod, first minute | The frost breaks off along straight lines where two pieces of the door meet, and scratches show through it like needles | 2 | pod_frost_new.jpg, pod_frost_now.jpg, pod_glass_now.jpg | done, seen (`metal.gdshader`): the ice runs on over the joints, no needles |
| 11 | Pod, looking left or right | Copper wires stick out of the frosted shell like thorns | 2 | pod_left.jpg | done, seen: wires above and below the window, each end in a terminal (`mod_waking_pod.py`) |
| 12 | Pod, the release | His hand closes on air behind the bar, and the bar then turns by itself | 2 | pod_release_now.jpg | done, seen: his hand closes on the bar, the bar and the hand turn together, and his eyes look at it (`PodEyes.cs`) |
| 13 | Every place he can use | "His hand goes through the wall." When he only looks at it, the wrist goes to the marker and the fingers 3 to 17 cm into the thing. Worst: the light switch and the shutters in his room, the reactor door, the airlock, the switchgear | 2 | - | done, seen at the light switch, reactor door, archive, his chair and the seed drawers (`Noah.cs`, `Fingertips`); the others are only measured on the models |
| 14 | Everywhere near him | Shadows from his chest lamp have stair-steps: crown, and the strands in the fibre arch job | 2 | lamp_steps.jpg, lamp_steps_crown.jpg, crown_shadows_before_now.jpg, strand_shadows.jpg, strand_shadows_now.jpg | done, seen in both bad places (`BodyLamp.cs`): narrower, softer, cheaper |
| 15 | Metal at an arm's length, worst in the fibre arch job | White square flecks and dotted scratches | 2 | metal_new.jpg, flecks_new.jpg | done, seen |
| 16 | Choosing the burn | Atlas's words run into "Gate 4, 245 AU" | 2 | choice_words.jpg | changed, not seen (`Hud.cs`) |
| 17 | Lift | Hand beside the rail | 2 | lift_hand.jpg | done, seen: the palm lies on it, up and down |
| 18 | Lab before the jump | The table already shows the far world | 2 | - | changed, not seen: it sleeps until the survey |
| 19 | Aft port crossing | A blank grey wall outside the window | 2 | - | changed, not seen: plated |
| 20 | Braking, the whole 48 s | "The blue fire is cut off with a ruler": the unlit prow hides the jets, black on black | 2 | brake_cut.jpg, brake_now.jpg | done, seen (`Exterior.cs`): the jets light the side of the prow, and the fire has a place it comes from |
| 21 | Crown | The Sun burns a white spot into the top of one console | 3 | - | open |
| 22 | Bridge, whenever he sits at the glass | "Those four rods end in the air": the bars of the glass floor stop at the last frame, in the middle of the view | 2 | chair_readout_new.jpg, bridge_cross_bar.jpg | done, seen: the four bars meet the cross bar (`art/bow_sill.py`) |
| 23 | Grove, "Plant it": the end of the journey | "He plants nothing." His hand is empty, and from where he is offered it his arm does not even reach the soil | 2 | grove_vial.jpg, grove_set_in.jpg | done, seen: he carries a small glass vial with a living light in it, steps up to the rail, sets it into the soil, and the light goes down into the ground (`GroveEnding.cs`, `art/prop_seed_vial.py`) |
| 24 | Waking | "When can I get up?" Measured at real speed: 192 s from black to standing, of which more than a minute was only listening | 2 | - | the lead shortened it: the release is offered 37 s after the glass is wiped, the talk goes on as he walks |
| 25 | Pod, the wiped glass | Broad black runs under the wiped place look like holes | 2 | pod_glass_now.jpg | done, seen: a few thin drips from its lower edge (`WakingPod.cs`) |
| 26 | His room, Lumen's cylinder | A limp hand hangs in front of what he wants to look at | 2 | lumen_now.jpg | done, seen: no hand where he only looks (`Noah.cs`) |
| 27 | His room, shutters | The hand comes from behind the wall: the marker stood the wrong way round | 2 | - | changed, not seen (`Noah.cs` turns such a marker over) |
| 28 | Grove, the moment after planting | "Where is it?" His eyes stay on the near rim, and what he brought grows in the middle, above the top of the picture | 1 | grove_fern_out_of_sight.jpg, grove_after_now.jpg, grove_grown_now.jpg | done, seen: the light runs on under the soil from where he set it to the middle, his eyes go with it, and the green comes up there (`GroveEnding.cs`) |
| 29 | Grove, both narrow ways in | Eight wooden-looking bars in each hang in the air between the frames | 2 | grove_bars.jpg, grove_rails_now.jpg | done, seen in the engine in plain grey, not yet in the ship's own light: one rail through all frames, held at each (`art/grove_rails.py`) |
| 30 | Pod, the release | His shoulder is a smooth balloon that fills a quarter of the picture | 3 | pod_release_now.jpg | Noah's look: `noah` |
| 31 | Hangar, and wherever white panels stand behind the words | "I can't read what it wants": the small grey line under the task and the days to the Gate vanish on white | 2 | words_on_white.jpg | done (`Hud.cs`): a soft dark corner behind both, and lighter words. Seen on the bridge and in the Grove; not yet before the white craft themselves |
| 32 | On the way down in the craft, right of the window, the whole ride | Splinters hang before the glass and two rails end in the air: the backs of the nose plates are not drawn, only their edges | 2 | lander_splinters.jpg, lander_window_now.jpg | done, seen in the engine in plain grey, not yet on a ride: no splinters, both rails reach the nose bar (`art/lander_clean.py`) |
| 33 | His room, Lumen's cylinder | The brass rail of the shelf runs across the middle of what he looks at | 3 | lumen_now.jpg | open |
| 34 | His chair by the window | E does nothing in the first three seconds while he is still sitting down | 3 | - | open: a second press works |
| 35 | Starboard gallery | A crawler outside seems to float among the stars, because the plate it stands on is as black as the sky | 2 | - | `moving` has given it a lamp |

## Not looked at by me
- **The bed** (lying down, the weeks, waking), **key C** except in the Grove, **the big map, the menu, settings and controls, the title and the film.** The lists are ready in `Claude Build/project_stacks` (`f4_bed.txt`, `e12_behind.txt`, `e10_title.txt`), run with `--scene scenes/test_eye.tscn --stage Cruise --views eye --eye res://f4_bed.txt`. With a job waiting he only rests and does not sleep, which is why `f4_bed.txt` says `rest` just before `use bunk`; that list has not run through yet.
- **The jump itself and the new system**: only the braking before it.
- **The survey table, scout, crawler and the ride down, the coast and the way home**: only from pictures that `survey` (17:22) and `land` (22:45, 23:05) took in their own runs. From those I have nothing worse than row 32, and one small thing: in the craft the skin temperature runs into its bar when it has four digits ("1,635 K").

## How to use this again
`src/Test/EyeTour.cs` walks, uses, films and logs from a plain list (`eye.txt`, commands at the top of the file). Two mistakes cost me card time and need not be made again: try every list **without a picture first** (`headless.py`, no card needed), and give places in a room by the numbers in `e14_hands.txt`, because "0,0" of a stop is not always inside it.

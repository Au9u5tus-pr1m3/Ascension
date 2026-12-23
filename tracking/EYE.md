# EYE: what Praj will say

By `eye`, third pass, 23 Dec 2026. I built none of this. I went through the game as he does, 1920x1080, from where he stands. Everything here was seen in pictures taken by a script; **no person has played it.**
How bad: 1 stops him, 2 he will mention it, 3 only we see it. Pictures are in `/home/claude/review/eye/`.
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
| 14 | Everywhere near him | Shadows from his chest lamp have stair-steps: crown, and the strands in the fibre arch job | 2 | lamp_steps.jpg, lamp_steps_crown.jpg, crown_shadows_before_now.jpg, strand_shadows.jpg | done, seen in the crown, pod and coils (`BodyLamp.cs`): narrower, softer, cheaper; not yet seen on the strands |
| 15 | Metal at an arm's length, worst in the fibre arch job | White square flecks and dotted scratches | 2 | metal_new.jpg, flecks_new.jpg | done, seen |
| 16 | Choosing the burn | Atlas's words run into "Gate 4, 245 AU" | 2 | choice_words.jpg | changed, not seen (`Hud.cs`) |
| 17 | Lift | Hand beside the rail | 2 | lift_hand.jpg | done, seen: the palm lies on it, up and down |
| 18 | Lab before the jump | The table already shows the far world | 2 | - | changed, not seen: it sleeps until the survey |
| 19 | Aft port crossing | A blank grey wall outside the window | 2 | - | changed, not seen: plated |
| 20 | Braking, the whole 48 s | "The blue fire is cut off with a ruler": the unlit prow hides the jets, black on black | 2 | brake_cut.jpg | changed, not seen (`Exterior.cs`): the jets light the side of the prow |
| 21 | Crown | The Sun burns a white spot into the top of one console | 3 | - | open |
| 22 | Bridge, whenever he sits at the glass | "Those four rods end in the air": the bars of the glass floor stop at the last frame, in the middle of the view | 2 | chair_readout_new.jpg | changed, seen only as a model: the missing cross bar is there (`art/bow_sill.py`) |
| 23 | Grove, "Plant it": the end of the journey | "He plants nothing." His hand is empty, and from where he is offered it his arm does not even reach the soil | 2 | grove_vial.jpg, grove_set_in.jpg | done, seen: he carries a small glass vial with a living light in it, steps up to the rail, sets it into the soil, and the light goes down into the ground (`GroveEnding.cs`, `art/prop_seed_vial.py`) |
| 24 | Waking | "When can I get up?" Measured at real speed: 192 s from black to standing, of which more than a minute was only listening | 2 | - | the lead shortened it: the release is offered 37 s after the glass is wiped, the talk goes on as he walks |
| 25 | Pod, the wiped glass | Broad black runs under the wiped place look like holes | 2 | pod_glass_now.jpg | done, seen: a few thin drips from its lower edge (`WakingPod.cs`) |
| 26 | His room, Lumen's cylinder | A limp hand hangs in front of what he wants to look at | 2 | - | changed, not seen: no hand where he only looks (`Noah.cs`) |
| 27 | His room, shutters | The hand comes from behind the wall: the marker stood the wrong way round | 2 | - | changed, not seen (`Noah.cs` turns such a marker over) |
| 28 | Grove, the moment after planting | "Where is it?" His eyes stay on the near rim, and what he brought grows in the middle, above the top of the picture | 1 | grove_fern_out_of_sight.jpg | changed, not seen: the light runs on under the soil from where he set it to the middle, his eyes go with it, and the green comes up there (`GroveEnding.cs`) |
| 29 | Grove, both narrow ways in | Eight wooden-looking bars hang in the air between the frames | 2 | grove_bars.jpg | changed, seen only as a model: one rail through all frames, held at each (`art/grove_rails.py`) |
| 30 | Pod, the release | His shoulder is a smooth balloon that fills a quarter of the picture | 3 | pod_release_now.jpg | Noah's look: `noah` |

## Not looked at yet
Bed, the jump itself, the new system, the survey table, craft leaving, scout, crawler, landing, way home, Grove, title and film, menus and maps, key C. His card is in use while he plays; the lists for these runs are ready.

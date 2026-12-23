# Second pass: from "it runs" to "I want to be there"

Owner: Claude (lead). Written 23 Dec 2026 after Praj's first play. His own words are in `tracking/REVIEW.md`: read them before your part. **Read `PLAN.md`, `MODULES.md` and `PC_REVIEW.md` first; their workspace rules still hold.** This page adds what is new and wins where they differ.

Praj is awake and may be using his PC. Runs open a window on his screen for a few seconds: keep them short and few.

## Rules that changed
- **No Mira.** Not in lines, headlines, props or file names a player can see. The secret group is **Lumen**, and only Lumen is spoken of.
- **Noah has a face now**: Praj's pictures in `concepts/noah/` (look at all three). Pearl skin, silver seams, gold lines at the right temple, amber eyes, amber light behind the jaw. Every other person in the game still has no clear face.
- **E** starts, sits, stands and leaves everything. **Esc** opens the menu and nothing else. Hands work with the left mouse button. No station may use E for anything but leaving.
- **Nothing stretches, floats, clips or ends in mid-air.** These are the faults he noticed first. A plain thing that is whole beats a rich thing with a hole in it.
- **Quiet ship.** Loops that call attention to themselves are gone. Machines are heard near them and not through walls.
- Load every file with `Keep.Load`, never `GD.Load` or `ResourceLoader.Load`.
- Two Blender jobs can now run at once (`bl.sh` sees to it). Close one before you start your next.
- Praj's PC compiles again with `up2.py NAME` as in `PC_REVIEW.md`. Names this time: `noah`, `cabin`, `shell`, `stacks`, `moving`, `pro`, `land`, `survey`, `lead`. The first run for a new name copies about 900 MB: give it two or three calls.
- Test from where a player stands and walk through it. Pictures of the hero side only is how the holes got past us.

## A. Noah himself (`noah`)
Owns `src/Player/*`, `art/prop_noah.py`, `assets/models/props/noah*`, `shaders/ship/pearl*`. The old hand (`HandRig`, `hand.glb`) goes when the new one is better everywhere.

**The body.** Exactly the man in the three pictures: about 1.86 m, broad shoulders, narrow waist, long smooth muscles, no hair, no nipples or genitals, bare feet. The skull sweeps back and runs into two hollow shell-like ears. Calm, handsome, still face; dark brows; amber eyes with real depth and lids that close; faintly tinted lips. Silver seams set into the skin: a loop round each shoulder, from hip bone to groin, over each kneecap, round each wrist, one line down the spine. Gold branching lines with tiny beads inlaid from the right temple to the cheek. A deep slot behind each jaw with amber light inside it. Start from the MakeHuman base mesh (CC0; `/home/claude/work_prologue/mh` has it, more targets are at `raw.githubusercontent.com/makehumancommunity/...`), then sculpt: this must not look like a default body. Face and hands are where the detail goes: 60 to 120 thousand triangles in all is fine.
**The skin.** (Overruled by Praj on 23 Dec, 19:20: living skin with synthetic elements, not porcelain; see `tracking/REVIEW.md`.) Mother of pearl over warm porcelain: soft and smooth, with fine strands of colour (rose, blue, gold) that run along the muscles and shift as he or the light moves. It must sit well in the dark warm ship: never a white blob, never grey plastic. Compare with the pictures side by side at least four times.
**The movement.** Real motion capture, not sine waves. The CMU library is free to use, also in things that are sold (credit it): `https://raw.githubusercontent.com/una-dinosauria/cmu-mocap/master/cmu-mocap-index-text.txt` lists the clips, the BVH files are in the same place. Get idle, slow walk, walk, hurried walk, run, turns, steps up and down, sit down and stand up, lie down and get up, reach, crouch and pick up, a small jump and landing. Feet never slide (lock them), and the planted foot sits on the floor it stands on.
**Arms.** Fixed lengths, always. A hand gets to a far thing because he leans, turns and steps in; if it is still too far he does not reach. The wrist turns the way a wrist can: palm-up from palm-down passes through thumb-up.

What the others will call (put a compiling stub of this up in your first half hour, then fill it):
```csharp
public partial class NoahBody : Node3D {
  public static NoahBody? I;
  public void Take(string stance, Transform3D at, float seconds = 0.6f);  // hold a whole-body stance at a place until Free: "stand", "sit", "sit_edge", "lie", "pod", "table", "crouch", "kneel", "ride"
  public void Free(float seconds = 0.6f);                                  // back to walking
  public string Stance { get; }                                            // "" when free
  public void HandTo(bool left, Transform3D? at, string pose = "rest_on", float seconds = 0.35f); // -Z along the fingers, +Y out of the back of the hand
  public bool HandThere(bool left);
  public void LookAt(Vector3? point);      // head and eyes
  public float Eyes { get; set; }          // lids: 1 open, 0 shut
  public Transform3D Head { get; }         // where his eyes are, in the world
  public bool Whole { get; set; }          // true: head and all, for a camera outside him. False: first person
}
public partial class Noah { public NoahBody Body { get; } public bool Behind { get; set; } /* third person */ }
```
For `sit` and `sit_edge` the place is the middle of the seat's surface, for `lie` the middle of the mattress with -Z towards the feet, for the rest it is between his feet; -Z is the way he faces. `Hand.Reach/Rest/Pose/Press/There` keep working and drive the right hand.
- **First person:** look down and there is his chest, legs and feet, walking in step. The head is not drawn, but its shadow and reflection are.
- **Stations** (close work on panels) put the camera anywhere. The arm must still come into the picture from his side, from the elbow out, whole and in proportion.
- **Third person:** key **C** swaps between his eyes and a camera over his right shoulder. It slides in when a wall is close, and never goes through one. He turns to walk where he is going. It works everywhere he can walk, and falls back to his eyes at stations.
- Pod: his hand comes up into the light and turns the right way.

## B. His room (`cabin`)
Owns `art/mod_cabin.py`, `art/mod_cabin_passage.py`, `src/Ship/Modules/Cabin*.cs`, `shaders/ship/cabin_*`, `assets/models/ark/cabin*`.
Match `concepts/cabin/noahs_room.png`: it is his own picture of the room. A penthouse at the edge of space. **Three huge leaning windows** in deep dark frames, floor nearly to ceiling, with the planet in them. The long curved bookcase wall on the left, books and objects, warm light under every shelf. The leather reading chair on its swivel foot, turned to the glass, with the little radio and lamp on its arm. The big soft rug. The bed in its own warm niche on the right, wood behind it, a lamp, a folded blanket. The coffered ceiling with fabric panels. The two-leaf door with the zigzag seam and amber lines. Dark bronze metal, walnut, leather, wool: the one soft place on the ship.
Make it larger than now (up to 12 m along the hull and 11 m deep, 3.4 to 4.2 m high: the space port of the passage is free), with a layout that is good to live in: you come in facing the view.
Give it: `use_bunk`, `bed_lie` (mattress, -Z to the feet, his eyes can see the windows from the pillow), `bed_edge`, `view_bed_side` (a camera beside the bed that sees him lying there with the window behind), `use_chair`, `chair_sit`, `view_chair_side`. The window side must hold up from lying in the bed, sitting in the chair and standing at the glass. The old shelf of locked recordings becomes one sealed Lumen cylinder: a dim amber thing he cannot open.
A few small things to do: lights up and down, the blinds, the radio (it can play the music cues we have), sit in the chair and turn it.

## C. The shell (`shell`)
Owns `src/Ship/Ark.cs`, `src/Ship/ArkModule.cs`, `src/Ship/Door.cs` (new), `art/mod_doors.py` (new), the `node` part of `art/mod_links.py`, and **every** `art/mod_*.py` and `parts_*.py` that no one else owns, for closing holes.
1. **Doors.** Two leaves with a zigzag seam and thin amber lines, like the door in the cabin picture, that slide into the frame at every opening between two stops. They open by themselves as he comes near (fast enough that he never waits, about 0.6 s) and close behind him. A door on the way to the current goal shows it: its amber line runs, the others are dim. A shut way shows red and stays shut (`Ark.ClosedWays`). Good sound, soft (`door_open`, `door_close` exist).
2. **Drawing only what can be seen.** Behind a closed door nothing needs drawing. Get the frame rate up with that, and never show a black hole: the next stop must be there before the leaves part. Windows that look into the hollows are the stacks' business (D): offer them `Ark.SetHall(...)` or what you two agree.
3. **No holes.** Write a leak test: flat magenta outside, stand every metre along every path, look all round, up and down, and count magenta that is not seen through real glass. Then close every leak in the models, with something that belongs there and not a flat plate where it shows. Machinery that is cut by the edge of its module (his picture: `/home/claude/ref/praj2/bug_71ee8407.png`, the copper-coil ring) gets a housing or ends properly. Floors have edges, never a drop into nothing.
4. Report the frame rate before and after.

## D. The hollows (`stacks`)
Owns `art/mod_stacks.py`, `art/parts_stacks.py`, `src/Ship/Stacks.cs`, `src/Ship/Modules/{StackWalk,Gallery,CoreBridge,HullBridge}.cs`, the `hull_bridge` and `core_bridge` models (move their build out of `mod_links.py` into your own files).
Between the spine (x 0) and each side path (x -26 and 26) lie four hollows, about 15 m wide: z 2..46 and z 50..94 on both sides. Today they are an open trench and round windows show it as broken panels and stars (`/home/claude/ref/praj2/bug_d48e997e.png`). They become **the Stacks**: the ship's memory, a canyon of dark round towers with bands of small amber windows, ribs, ring galleries, pipes and slender bridges, going down and up until haze swallows them. The third Noah picture (`concepts/noah/noah_back_stairs.png`) is exactly this place: rail, steps with lamps in the risers, the long bridge, towers beyond.
1. **The hollows**, seen from every round window, from both crossings and from the walks. 40 m or more down and up. Built from a few tower and wall pieces, placed differently in each hollow. Cheap: they are drawn together with the stops beside them. The aft port hollow is narrower: the great closed hull of the Grove bulges into it, smooth and seamless and unexplained. From outside the ship nothing changes: `Exterior` keeps its trench for the outside camera and hides it from inside.
2. **`stack_walk`**, a new path through each forward hollow: from the middle of the crossing J1-P1 (and J1-S1) to the middle of the core crossing J2-P2 (J2-S2). Steps down, a bridge between towers, a round landing with a bench to look down from, steps up. Same model both sides, turned round. This gives the ship two loops. Map: `stacks_p` at (-13,0,2) yaw 0, `stacks_s` at (13,0,46) yaw 180, length 44. The path's ends are at floor level; in between it may go down 3 m and up again (`Ark.Locate` must cope: agree with `shell`).
3. **The crossings.** The core crossings become open bridges across the Stacks, as in his picture. The hull crossings keep their stars on the bow side and get the Stacks behind glass on the other, with a door to the walk in the middle.
4. **Viewing rooms** (`gallery`): off P2 to port and off S2 to starboard, where the ship had nothing. A small dark lounge that is nearly all window, bench, low lamps, one instrument to look through. Map: `gallery_p` (-28,0,48) yaw -90, `gallery_s` (28,0,48) yaw 90, length 8.

## E. Things that move (`moving`)
Owns `src/Ship/Crawler*.cs`, `art/ext_crawl_fit.py`, `art/prop_crawler.py`, `assets/models/props/crawler*`, `carrier*`, `src/Ship/Modules/Bow.cs` (the `Approach` lift and `Crown` parts only), `art/mod_crown.py` and the lift part of the approach, `art/audio_*.py`, `src/Audio/*`.
1. **Crawlers** never pass through anything: test it (body and every foot against the stop's triangles, all day long, for every crawler, and drive the count to nothing). Many more of them on walls, ceilings and machines, gripping the surface. They come and go by small round crawl ports in the walls, never through a door. They notice Noah, make room, watch him.
2. **Noise:** most of the time you see them and hardly hear them. Soft ticks when one is close, a weld crackle that stays in its corner. Nothing through walls. Halve it, then halve it again.
3. **The lift** to the crown: he steps on, a rail comes up, it starts gently, rises past things worth seeing, stops softly, the rail drops, he walks off. No snapping of the camera, no gap in the floor, the hatch above opens and closes round it.
4. **Sound clean-up.** Find the looping wind he hears while surveying and take it out. Listen (measure) through each stage for loops with an audible repeat, hiss, or a level that nags, and fix them. The jump (G) needs new sound: a rising pull, the stretch, a long rushing tunnel with weight, a hard stop into silence, then the new system. Give the lead one cue each, with lengths.

## F. The prologue (`pro`)
Owns `src/Cinematics/Prologue/*`, `art/prologue_*.py`, `shaders/prologue/*`, `assets/models/prologue/*`, `assets/audio/prologue/*`.
Praj will redo it later. For now: (1) **Earth at Astra's angle**: globe centre at 0.320, 0.897 of the picture, radius 0.677 of its height, longitude 43, latitude -30, roll 21 degrees, turning 0.1 degrees a second, sunlight from (0.74, 0.76, -0.025), bright cyan rim. Pictures: `/home/claude/ref/praj2/astra_earth_*.jpg`, shader: `/home/claude/astra/ProloguePreview/Orbit.gdshader`. The same angle for the dead Earth at the end. (2) **Calm cameras** everywhere: slow, on rails, one idea a shot. (3) **People**: better bodies, clothes, hair, hands and skin, and real motion capture (see A) in place of the stiff poses. (4) **No Mira**: the narrator's phrase "known to the public only as Mira" is cut out of the recording cleanly, the headline and captions follow. (5) Fix the arm across the picture at 0:18 and the dark hall at 1:22.

## G. The flight, the chair, the keys, the map (`lead`)
Owns `src/Expedition/*`, `src/Space/*`, `src/Stations/{Station,Helm,ListenStation}.cs`, `src/UI/*`, `src/Story/*`, `data/*`, `src/Jobs/*`, `src/Game.cs`, `src/Director.cs`.
Leaving Neptune: the clamps let go, side jets fire (seen and heard) and the sky wheels until the gate stands ahead over the curve of the planet, then the engines build slowly and Neptune slides under and behind. Three jobs, then his bed, then a morning just before braking. The crossing in one shot. The chair. The keys. The small map.

## H. The survey (`survey`), second delivery
Owns `src/Core/Survey/*`, `src/Stations/Survey/*`, `data/survey_*.json`, `data/lines_survey.json`, `art/mod_lab_windows.py`, `src/Ship/Modules/LabWindows.cs`, `assets/models/ark/lab_windows*`, `src/Expedition/SurveyStage.cs` (new: the lead moves the Survey stage out of Expedition.cs into it).

Praj played it for about half an hour and said: show it in the lab first; show the landers going down; give me something to do while they work; the wind loop is annoying (gone); "surveying needs to be improved to make it fun and strategic". The rules underneath (`SurveyRules`, 547 lines, tested) are good and he never saw them: he saw an instrument drawn on glass, numbers and waiting. **Keep the rules, throw away the distance.**

1. **The table.** The lab becomes a room built round one great round table, 2.4 m across. The world floats over it, 1.3 m wide, solid and lit by its own star, turning, with its clouds and storms moving and night coming round. Atlas leads him there straight after the arrival ("There's a table I've been wanting to show you"). He walks round it and looks; E takes hold of it: then the mouse turns the globe and everything is done by hand on the globe and its rim, not in panels. Third person shows him leaning on it (`NoahBody` stance "table"). The real world is outside the lab's tall windows (`SpaceView.RoomTurn` turns the sky for a room that faces away from it; `cabin` uses it already).
2. **A goal he can read at a glance.** The Grove needs five kinds of life piece to start. Five empty places on the table's rim, each with a sign of what it wants (water, light, heat, depth, dark: use the kinds in the data). Every scan, site and sample shows which of the five it could fill. That is the whole strategy in one picture: where would *that* live?
3. **Looking costs something, so where you look matters.** A pass is a ring he swings over the globe and lets go: it sweeps the band he chose, not the whole world, and paints that layer on it (air, heat, echo, night). Layers lie over each other; places where they agree light up as landing sites. Fuel and days are two visible stores on the rim. He should often want one more pass and not be able to afford it.
4. **Timing.** Storms drift over the globe in real time and the table shows where they will be. A site is safe this week and not the next. Send now, or wait and lose days?
5. **Sending.** The four landing craft stand in a tray on the rim, each plainly different (armoured, deep, long stay, all-round). He picks one up and sets it on the site. **Then he sees it go:** the real lander drops away past the window with its engine lit, and on the table its small light runs down the curve, flares in the air, and lands. Same on the way back up. Never a craft that is only a word.
6. **While they work**, three or four things call for him at any time, and he chooses: *guide the team* (2 to 3 minutes, live, from the lander's crawler: real ground, choose the way, reach the deep sample before the weather), *fly the scout drone* over a site before anyone lands (finds the hazards and marks the good samples, so the risk falls), *test samples* at the bench (the existing hands-on tests, made quicker to read and more satisfying), *keep the ship going* (one of the ship's jobs calls, a Harvester run for fuel), and **go down himself**. `land` builds the ground, the crawler view and the drone view: the contract is `Landing.I.Go(site, How.OnFoot | How.Crawler | How.Drone)`. Until it is there, use a stand-in result.
7. **Pace.** A first survey is 30 to 45 minutes, four to six landings, never more than 40 seconds with nothing to decide or do. Days run by themselves at a calm rate and stop for every decision. Losing a craft must hurt and must have been avoidable.
8. **Words on screen are few.** A number only where a choice hangs on it. If a new player cannot say what the five signs, the two stores and the four craft are after two minutes, it is not done. Atlas teaches each thing once, when it is first needed, in one line.
9. The chair on the bridge no longer opens the survey. The bridge shows the same world through its glass, with the sites and craft marked on it.

Order of work: the table with the world on it, beautiful, in the finished lab; then a whole survey playable on it from start to end; then the drone, crawler and landing links; then balance with the simulations in `src/Test/SurveyTests.cs` (keep them passing, add yours).

## I. The landing (`land`), second delivery
Owns `src/Land/*`, `art/land_*.py`, `shaders/land/*`, `assets/models/land/*`, `assets/textures/land/*`. Brief below.

**What it is.** The lander carries Noah from the hangar down to one place on a world the survey has found. He walks out, explores about 500 m round the ship on foot, scans and collects, and the danger builds until he has to leave. Praj's words: "like No Man's Sky", "I think it's best we go down with them as well".
**One evening's shape:** choose *Go down with them* at the survey table → walk to the hangar, step into the lander → doors, drop, fire on the glass, cloud, ground coming up, dust, silence → the ramp opens on a whole landscape → 10 to 20 minutes out there → back up the ramp with what you carry, or lose it → the ship.
**The places** (each a real composition, not a noise field): the living world (warm coast, coral-like trees of real life in warm green, tide, wind in things that bend), the ice moon (blue cracked plain, vents throwing plumes, the ocean world huge in the sky), the ember world (black glass and thin lava on the edge of night, ash). Site type, weather and what is there come from the survey's site (`src/Core/Survey/SurveyData.cs`, `SiteMaker.cs`). The giant has no ground: no landing.
**Ground you believe:** relief with cliffs, arches, hollows and paths worth following; rock that reads at 1 m, 20 m and 500 m; plants, stones and grit in the thousands and drawn cheaply; sky, sun, the other worlds and weather that belong to that world. At least three landmarks seen from the ramp that pull you towards them, and something at each that is worth the walk.
**What he does:** a scanner in the left hand (hold to read a thing: it tells you what it is, what it is worth and what it may do), taking samples by hand, six carriers and no more, short jet hops, the crawler team working nearby and asking for him now and then. Things found here are samples for the lab and life pieces for the Grove.
**The danger builds:** each world its own (heat, storm front, cold and vents, something alive that hunts by sound or light). His body takes harm in stages you can see and hear: seams glow, movement stiffens, sight breaks up. Shelter and the lander heal. A clear warning, then a worse one, then the walk back is a race. If he falls, he wakes in the pod in a spare body: what he carried is gone, what the team sent up is not.
**Built so that it can grow:** one site = one seed + one type. 60 frames a second at 1080p on an RTX 4060 laptop. Own sky and air while down there; the ship is hidden but stays loaded, so coming home is quick.
Start with one type (the living world) and make it wonderful before the second. Use `NoahBody` for him (first and third person), `Hud` for words, `Sfx` for sound.
Contract: `Landing.I.Go(SiteState site, How how) : Task<LandingResult>` with `How.OnFoot`, `How.Crawler` (2 to 3 minutes guiding the team's machine from its own eyes) and `How.Drone` (2 minutes over the site, finding hazards and marking samples), and what he brought, what was lost and how long it took in the result; runs from `scenes/test_land.tscn` alone with `--type living --seed 7 --how foot`.

## Hand-in
As before: files, how to look at it, what is finished, what is rough, what you need changed in shared files. Under 250 words. **Send a picture you are proud of early, then again when it is better.** Tell the lead at once when you change a contract.

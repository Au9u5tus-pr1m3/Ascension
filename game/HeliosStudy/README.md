# Helios | Inside Atlas

Double-click **Play Helios - Preview.bat** in the Ascension folder to start in fullscreen. **Play Helios.bat** in the Ascension folder still starts the original dock build. You can also run the launcher inside this HeliosStudy folder. Both use the local .NET 10 SDK and Godot 4.8 .NET in `D:\Godot_v4.8-stable_mono_win64`. Import `project.godot` here to view the scene in Godot. Geometry is built on startup.

## First Light

Run **Play Ascension - First Light.bat** for the guided story. The four-part prologue plays fullscreen with captions. The broadcast loses its signal over the volunteer’s name. The camera closes briefly when the ship loads. Atlas introduces Lumen. Waking and mission guidance use text. The private archive stays sealed throughout this preview.

[Watch the chart and voyage](Views/Cosmos.mp4) · [Minimap](Views/146-route.png) · [Bridge arrival](Views/147-bridge.png) · [Solar optics](Views/149-dyson.png) · [Survey](Views/152-thermal.png)

### First expedition

1. During the film, Space pauses, C toggles captions and Esc skips to waking. During the conversation Space advances a line and Esc skips to the pod controls. Press E to open the pod.
2. Use WASD and the mouse to walk. The gold path and facing marker stay in the minimap. Press M to toggle it or Tab to follow Atlas. On controller, use the left stick or X. Movement interrupts the automatic walk. If you get turned around, press Tab again. When the bridge opens up, climb the three steps to the chair.
3. Press E at the chair and E again for solar optics. E closes the filter. Name the fleet with A and D and register with E. On controller use A and the D-pad.
4. Listen with L or controller X. Move the gold ticks onto the dark lines with A and D. Press Space or controller A to confirm. Press again to plot. When the bearing reaches zero, hold the same button until launch.
5. Launch opens an exterior view. Press V for the bridge or Z to sleep. F changes the simulation rate, P pauses and Space crosses the gate after arrival. Read each layer with Space. Pick a site with A and D, then use Space to send the Descender, collect the sample and retrieve the team. Decisions pause the mission clock. Retrieval triggers the mandatory return as Gate 04 closes.
6. At Neptune, stand with E. Follow the new route to Research and press E to transfer the sample through the Cradle. Press E after the first Grove record appears to enter free exploration.

### Free flight

**Play Ascension - Star Chart.bat** starts at the helm with the chart open. [Sol](Views/159-system.png) · [Milky Way](Views/165-disc.png) · [Observable universe](Views/168-web.png) · [Departure](Views/173-engines.png) · [Approach](Views/179-threshold.png)

1. Press **E** to open the pod. Press **K** on foot and **Space** on the Sol chart for guidance to the helm. Use **E** to sit, then **K** to open navigation. The existing G map is for the interior.
2. Scroll or use **+ / −** for continuous zoom. Drag to orbit and right-drag to pan. **0**, **1**, **2** and **3** move the camera to the hull, Sol, the Milky Way and the observable horizon. **Home** frames Sol. The three gate readouts stay visible across the range. Choose a row, click a gate in the system or use **A / D**. Click a catalogue point or press **I** in a wider view. Use A and D to browse, W and S to change planets, Space to centre the object and Esc to return to gate controls.
3. At Sol choose a gate. **L** starts an optional reading of the incoming light. Use A and D to align the gold ticks with the lines, then Space to identify the system. Use L again to inspect a match. Esc cancels tuning.
4. At the helm press **Space** to plot. Once the window opens, hold **Space** to launch. F changes speed between 1×, 4× and 16×. P pauses the navigation clock. Esc cancels before commitment. The planning view stops the expedition clock until plotting.
5. Press **Space** at the gate to cross, or Esc to turn back. On the far side, use K to inspect the log and Space to return. When the window closes the preview recalls the ship automatically. The next gate appears immediately. The log of visited counterparts survives restarts. A fresh launch resets the expedition clock.
6. On controller open the chart with Y while seated. Use LB / RB for view, D-pad for selection, right stick to orbit, triggers to zoom, right stick click to reset, X to listen, A to confirm, B to go back, left stick click for speed and Start for pause.

### Under way

The ship accelerates to 1% of light speed, coasts with the main engines off and brakes with the bow thrusters. The exterior camera follows the hull on departure. Move the mouse to orbit and use the wheel for distance. V switches between the hull and the interior. E leaves the command chair. K opens the same chart during flight. The intercept continues while you look around. F changes the clock rate and P pauses it. Warnings reset the rate. The clock eases through the burns to make departure and arrival visible.

Press **C** to walk to Noah’s bunk, then **E** to use it. **Z** opens the same sleep controls from the ship, exterior or flight chart. A and D select final braking, seven days, thirty days or one year. Space confirms, P pauses during sleep and Esc wakes early. The first warning or closure wakes Noah and returns the clock to 1×. Choose sleep again to continue. The final wake returns to the bridge for braking. Crossing always takes a separate confirmation.

On a controller use X for exterior or interior, Y for the chart, LB to walk to the bunk, RB for sleep from the ship view, D-pad to choose a duration, A to confirm, B to wake, left stick click for rate and Start to pause.

### Scope and sources

The chart compresses distances, enlarges small bodies and uses a separate drawing scale along the gate corridor. All gate readouts use the intercept calculation. The ship stays at the floating origin while the view updates the solar direction, apparent size of Neptune and distance to the gate. A gate is a fictional distortion about 1,000 km across. The chart magnifies the rings using [NASA’s ring radii](https://nssdc.gsfc.nasa.gov/planetary/factsheet/nepringfact.html). The outer envelope represents the [observable universe](https://asd.gsfc.nasa.gov/blueshift/index.php/2010/09/24/the-universe-on-a-ball/1000/). Its filaments and the spiral arms are illustrative. Only catalogue objects have selectable astronomical records.

The bridge looks out from a chosen circular parking altitude of 6,828 km above Neptune’s mean radius. All windows share one scene. The star’s unfiltered glare is brighter and wider than the physical disc. Press Z at the helm in free flight to inspect the fictional collector lattice at 0.18 AU in a 1.38° field of view. The helm points at Sol with Neptune to starboard for the opening. The orbit is held during planning.

The Sol chart uses [JPL orbital elements](https://ssd.jpl.nasa.gov/planets/approx_pos.html), [Neptune’s mean radius](https://ssd.jpl.nasa.gov/planets/phys_par.html), the [astronomical unit](https://ssd.jpl.nasa.gov/astro_par.html) and [NASA’s solar radius](https://science.nasa.gov/universe/glossary/). A fixed Kepler model advances the phases to the fictional opening. The [DE441 ephemeris](https://ssd.jpl.nasa.gov/planets/eph_export.html) ends in 17,191 CE. The geometry at 202,060 CE is illustrative. The background stars and cloud patterns are procedural. The disc and sky positions in the bridge are distinct from the compressed navigation chart.

The home clock follows the Sol calendar. Travel uses the project’s nominal Sol-relative intercept convention, with Neptune as the departure marker. Survey results, time costs and the protected recall are scripted for Gate 04. The first Grove record appears at the Research microscope. Other gates share an arrival environment. The visit log survives restarts. There is no full campaign save.

The offline [manifest](FirstLight/data/manifest.json) records sources for 6,477 exoplanets in 4,868 NASA Exoplanet Archive systems, 252 HYG entries, 891 galaxies and 99 larger structures. 28 hosts lack distance and stay in the index only. [Catalogue credits and distance methods](FirstLight/tools/pipeline/README.md) cover HYG, OpenNGC, NASA/IPAC NED and approximate values. The [NASA column definitions](https://exoplanetarchive.ipac.caltech.edu/docs/API_PS_columns.html) explain the planetary data. Gate assignments, spectra and the worlds beyond them are fiction. The opening demonstration uses TRAPPIST-1, Kepler-186 and TOI-700 as reference systems for gates 4, 5 and 6.

Run `"Play Ascension - First Light.bat" --check` for film and rule checks. Run Godot with `--path . --disable-vsync --fixed-fps 20 -- --lesson-test` to walk the guided mission end to end. Use `--path . --disable-vsync --fixed-fps 30 -- --nav-test` to check free flight. Use `--path . --disable-vsync --fixed-fps 20 -- --cosmos-test` to test the camera, flight and sleep. All three checks save review frames in Views and leave the visit log untouched.

## Noah on foot

[Watch the first-person walkthrough](Views/Helios-First-Person.mp4) · [Leaving the pod](Views/127-on-foot.png) · [Thinker archive](Views/128-imprint.png) · [Carriage controls](Views/129-carriage.png) · [Shrine](Views/130-gilt.png) · [Hologram](Views/131-touch.png) · [Helm](Views/133-helm.png)

Press **E** to open the pod. You stay at Noah's eye level from the pod through the passages to the bridge. Look with the mouse or right stick. Walk with **WASD** or the left stick. Hold **Ctrl** to move carefully, **Alt** for a brisk walk or **Shift** to run.

Noah's pearl-white right hand has five articulated fingers and fine gold inlays. It rises for interactions and lowers automatically. Use **E** at a station or **Q** at a service carriage. The hologram appears only during a data gesture or helm confirmation. Toggle both the hand and hologram with **J** or **LB**. Controls work with the animations hidden.

[Watch from the helm and follow the light through ATLAS](Views/Helios-Bridge.mp4) · 36 seconds, recorded in Godot.

## At the glass

Press **E** to open Noah's pod. After he steps out, press **R** to return to the bridge, then **P** to take the drive controls. You can also walk to the glass bridge or sit at the helm first.

* The four forward jets fire just outside the windows. After six seconds the five main engines take over. The view through the glass stays clear. **Space** switches banks immediately. This repeating test uses no fuel of its own.
* **E** lets you walk during the test. For a close view of the jets, walk around the chair to either angled corner of the glass. Use **E** near the seat to sit again.
* **Enter** switches to manual control. Use **Left** or **Right** to select a bank while idle and **Space** to start or cut a five-second burn. The selection locks until thrust reaches zero. Fuel, drive upgrades and coolant temperature apply. **Enter** returns to the test.
* **P** or **Esc** ends the test. If you stood up, you stay where you are. Crossing the bridge threshold also ends the session. **H** hides the prompts.
* On a controller, sit at the helm with **A**, then click the left stick. Use **X** in place of Space, D-pad up for manual, D-pad left or right to select, **A** to stand and **B** to leave drive control.

Press **T** for an exterior view of the main engines. The thrusters run in place in this walkthrough.

## Light aboard ATLAS

Watch the shadows of the bridge spars as Helios enters and leaves shade over roughly 103 seconds. Step into the machine passages. Low lamps anticipate movement and linger after you pass. At the forks, the ceiling lens follows Noah. Select a destination on **G** to see it point down the next passage. Two side galleries admit blue light through the window frames.

Start a trace at Optical junction and watch the pulses along the fibres. At a bench, slide the carriage with **Q** and watch the work lamp move with it. The crawlers dim their searchlights when they start welding.

## Exterior views

[Watch the front and rear thruster test](Views/Helios-Thrusters.mp4) or [tour the ship in Godot](Views/Helios-Walkthrough.mp4). Both recordings use the live 3D models and sound mix. The tour starts with the thrusters, then follows the machinery through the hull, a worker patrol, fabrication, seal repair and Noah's return to the bridge.

Press **T** to watch the five stern drives burn, coast, then see the four forward jets brake. The cameras switch every six seconds. **Space** goes straight to the other bank. **T** returns to the previous view and **V** opens free orbit. Press **H** to hide the status banner. On a controller, press the right stick to toggle the cameras and **A** to change banks.

The repeating camera diagnostic leaves Noah in place and uses no fuel of its own.

For a **live burn**, press **V**, orbit to face either end and press **Space** or controller **A**. The selected bank fires for five seconds. Press again to cut thrust early. You can orbit during the burn. Fuel, temperature and the current drive limit apply. Refuel at Propellant honeycomb and use Thermal exchange to cool down. Drive access also runs a sustained stern test.

## Operate the machines

Press **E** to operate a station. **Q** slides its equipment toward you at any of the fourteen benches. The carriage withdraws when you press Q again, step too close or walk away.

Noah briefly projects a keyboard over his hand when you start a data operation or confirm a helm action. It follows the gesture and folds away automatically. You never type. **J** also hides the projection when you hide Noah's hand.

## Where the crawlers work

Turn toward the quarters from the wake pod. A small six-legged inspection unit crosses the floor there. At the junction beyond the quarters, look down to the left for the service opening. Further openings are by the port charging loop and at the starboard junctions near the workshop and the aft crossing. The ducts are too small for Noah.

Twelve autonomous workers follow fixed maintenance paths. Their clamps close the seams at the ends of their runs. They turn back for the next pass. The seam count at Crawler dock tracks completed patrols. The larger eight-legged unit on the carriage handles the separate repair-kit job. Only this unit spends your kits or changes hull integrity.

## Visit Noah's quarters

Press **E** to leave the pod. In free exploration, press **C** to walk to Noah’s listening chair. The split door opens on approach. Press **E** to sit, **W** for the shade and **E** to stand. The private archive remains sealed. The four existing audio clips are available for playback checks in the separate `--audio-review` mode.

On foot, follow the port passage aft from the pod. Turn toward the split doors under Noah's name. You can walk straight across the threshold. The chair faces the three sloping panes. Walk to the memory tray on the left and use **E** to start playback in the chair. Step alongside the bed on the right and use **E** to rest and recharge. Use **E** again to get up.

Footsteps start silent. **F** enables a soft scuff with varying pitch and timing. **U** toggles all sound. Local tool sounds follow the nearest worker and the active shop. The cabin muffles ship noise. You can hear a low rumble during a burn on the bridge. **N** dims the lights. **F2** reduces local shadows and render resolution.

The small map appears on foot beyond the bridge and remains visible for guided walks to the helm. **M** toggles it. **G** opens the destination map. Select a stop with the arrows or wheel, then press **E** to walk there. On a controller, press **Y**, select Noah's quarters and press **A**. In the chair use **X** for playback, left and right for clips, up and down for the shade and **A** to stand.

See [the review plan](Views/Review/Remodelling.md) for concept art, in-game captures and the model inventory.

## Where to find the spacecraft

Press **E** to get out of the pod, then **B** to walk to the spacecraft dock. On a controller, open the map with **Y** and press **X**. At the entrance, press **E** to open both flight doors. Press **E** there again to return them to automatic control. Each berth can open independently for departure and recovery. Walk down the middle catwalk toward the planet. The **Descender** is on your left in berth **01** and the **Scout** is on your right in **02**. Move toward one of the two low control stands. Check the craft name in the prompt and use **E** or **A** to launch. Use it again at that stand to recall the same ship. These are automated departures and returns. The docked craft use automated flight plans.

On foot from the wake pod, follow the shrine passage straight across the main junction. Continue through Research to the starboard junction, turn right toward Crawler Service, and continue past the upper walk junction. Look for the spacecraft sign and yellow floor arrows. The bay opens on the left. From the aft junction, take the fabrication passage to starboard and turn left.

## Working inside Atlas

Each workstation sits in a recess off the main walking route. Follow the yellow threshold marks, step into the lit space and use **E** when the station name appears. The **G** map guides you all the way in. To take over a guided walk, move manually or tap **E**.

- The forward passages lead to the Thinker archive, Lumen link, research, survey, defence and contact analysis.
- The starboard route holds crawler service. Fabrication and scrap recovery face each other on the aft crossing.
- Switchgear and coolant are on the central machinery path. Hull repair, the data egress capsule and drive monitoring are on the port side.

## Test the connected systems

After operating a station, watch the top left readout. It shows the live state for ten seconds while you are there. The moving markers under the counters show local progress. You can leave while a machine runs. Closing the preview resets the session.

- **Seal repair**. Use **G** to visit Scrap recovery. Press **E** to reclaim two alloy units. At Fabrication press **E** to make a kit from two units. At Crawler dock press **E** to spend a kit and 20% of the crawler battery on repairs. Check the result at Hull inspection. Two passes bring the initial hull from 86% to 100%. Machine charging replenishes the crawler.
- **Power and heat**. Switchgear accelerates charging and fabrication. Test all five drives from Drive access. Link the Reactor bypass, raise shielding, lock the gyroscope and align the magnetic spine to increase the limit. Use Thermal exchange to lower the coolant temperature. A trip at 75 C idles the drives until you restart them below 70 C. The Propellant honeycomb replenishes the drive and launch tanks. Each launch uses 5% of the tank. Recall always works.
- **Signals and research**. Start a trace at the Optical junction and check the Lumen link. The Thinker archive speeds the trace. The helm receiver can help decode the carrier at Contact or Communications. Survey, Mind reconstruction and the deployed Scout all accelerate the research bank. Defence tracks the escort in safe mode.

## Wake and take the helm

Press **E** inside the pod. Keep walking straight past the shrine until you reach the central junction. Turn left for the bridge. Follow the optical fibres and archive racks to the glass. Walk up the low steps and press **E** behind the chair. You can also press **G**, choose **Cockpit / Listen** and press **E** for a guided walk.

From the seat, use left and right to select a panel. W and S change the gate or the receiver band. Space plots a course, isolates the signal, scans, checks fleet status or opens the Lumen channel. For a first signal, leave gate 04 selected and try Band 04. Press E to stand up. You can walk around both sides of the chair right to the glass.

## Exploring

- The left hull holds Noah's single wake pod, a small memorial to the First and a quiet cabin. Follow the branch near the pod to Mind Reconstruction. Its rotating model has 47 nodes arranged around Self.
- The port windows overlook the moon. An inner shortcut winds between the machine charging frames. Both routes meet near the inspection port.
- The starboard window route leads to Defence. Go up over Research to reach Survey. Use the descent to reach the two flight berths. Launch and recall a craft from its own berth.
- Walk aft through the magnetic windings, switchgear and propellant tanks. Follow the gyroscope to the reactor. The pressure collar is open. Circle the vessel, then return through the port drive bank. The data capsule is tucked into a short spur.

## Controls

| Action | Keyboard and mouse | Controller |
| --- | --- | --- |
| Move, look and run | WASD, mouse, Shift | Left stick, right stick, press left stick |
| Change walking pace | Ctrl or Alt | Tilt the left stick |
| Select a destination | G, arrows or wheel | Y, D-pad |
| Walk to Noah's listening chair | C | Y, select Noah's quarters, A |
| Toggle minimap | M | Automatic when walking off the bridge |
| Walk to spacecraft dock | B | Y then X |
| Use, start a walk, take over or stand | E | A |
| Bridge drive test, switch bank | P, Space | Click left stick while seated, X |
| Manual drive, select idle bank, fire or cut | Enter, arrows, Space | D-pad up, left or right, X |
| Exterior thruster cameras, switch bank | T, Space | Press right stick, A |
| Extend or retract service carriage | Q while at a bench | Misc button on supported controllers |
| Helm panel, tune and operate | Arrows, W/S and Space | D-pad and X |
| Fire or cut the facing bank in free orbit | Space | A |
| Exterior, orbit and zoom | V, mouse and wheel | X while standing, right and left sticks |
| Return to the bridge | R | D-pad left while standing |
| Toggle soft footsteps | F | Keyboard only |
| Dim lights, mute, toggle graphics quality | N, U, F2 | D-pad right, down, up |
| Prompts, hand and fullscreen | H, J, F11 | Back, LB and RB |
| Pause and quit | Esc then Q while standing | Start then Back |

Manual movement cancels guidance. R leaves equipment as it is. Restart to wake up again. The direction signs are above the pressure collars.

## Scope

This is a standalone first-person Godot walkthrough, separate from the campaign. Atlas is the ship. Lumen's conversion carries one million active Thinkers and two million on standby, represented by the archive and readouts. Noah is the only humanoid. All interior systems in this version are mechanical or computational.

The ship, cabin, pod, helm, shrine, working passages, ring chambers and docking bay are built in 3D. The station responses, signal tuning, course selection, equipment and craft movements use local preview state. Campaign progression, full combat, individual Thinker simulation and player-piloted spaceflight are outside this build. Campaign saves remain separate.

## Checks

The regular check samples eye position and orientation throughout the ship, replays 1,800 hand poses to detect stretching or drift and checks hand and keyboard visibility across the stations.

The game loads only the standalone right hand and forearm from `Models/NoahHand.glb`. To rebuild this asset from the Aster model, run `python Models/hand.py` with NumPy installed and `Models/Aster.glb` in place. The script extracts the hand, remaps the wrist and finger joints, and fits gold inlays to the surface. Play does not require Python.

Use `"Play Helios - Preview.bat" --check` from the Ascension folder in a command prompt for the route tests, overpass and glass edge. With the Godot .NET console executable in this directory, use `--path . --disable-vsync --fixed-fps 16 -- --test` for the fullscreen interaction test. Use `--path . -- --proof` for the gallery and `--path . -- --proof stops` for the view at each stop. Captures are written to Views and excluded from asset imports. Record the 12-second first-person walkthrough with `--path . --disable-vsync --fixed-fps 30 --write-movie Views/HandReview.avi -- --hand-reel`. Record the full 42-second bridge sequence, including a final manual burn, with `--path . --disable-vsync --fixed-fps 24 --write-movie Views/BridgeReview.avi -- --bridge-reel`.

# UI and controls

Praj's rule: **the game must be nice to use, and never a load of text.**

## Three ways to play a run
The player chooses, and can switch at any time, depending on how immersive and how slow they want the game to be.
1. **Space view.** The 3D view is the screen. Station screens slide in over it as slim panels.
2. **Bridge.** The player stays on the bridge and jumps between stations with tabs or hotkeys.
3. **Walking.** The player walks the Ark in first person; using a station's console opens its screen.

- **UI-01** Every station screen is built **once**. The three modes are three ways of opening the same screen. No station has a second version.
- **UI-02** Build order: space view first, bridge hotkeys second, walking third. Until walking exists, every station must be reachable from the space view.
- **UI-03** Nothing in the game requires walking. A player who never leaves the space view can finish the game.

## Showing information
- **UI-10** Information is drawn on the thing it describes: scan layers on the 3D planet, hazard rings on a landing site, a status ring on a ship, a countdown beside a gate.
- **UI-11** Text is a short label, or a tooltip the player asks for. No station screen shows more than about 40 words at once, outside the codex and Atlas's lines.
- **UI-12** Numbers that matter to a decision are shown with their reason (UND-41). A bare percentage with no reason is not allowed.
- **UI-13** Unknown is always shown as unknown (a question mark or a range), never left blank.
- **UI-14** Colour is never the only signal. Every state also has a shape, icon or label.

## Alerts
- **UI-20** A small strip of icons at the screen edge. An icon lights when something needs the player: a team reporting in, samples arriving, detection crossing a level, a gate warning, research finishing.
- **UI-21** Selecting an alert opens the right station, in whichever play mode the player is in.
- **UI-22** Alerts are ranked. A gate's final warning and a Type II detection outrank everything.
- **UI-23** An alert drops fast-forward to 1x (SPC-31).

## Always on screen during a run
- **UI-30** The in-world clock and speed; the current gate's countdown; fuel; Descenders available; detection, when it applies.
- **UI-31** These sit at the screen edges and stay small. The 3D view owns the middle of the screen.

## Controls
- **UI-40** Keyboard and mouse, and controller, with full parity. Prompts on screen match the device in use.
- **UI-41** Mouse: wheel zooms toward the pointer (SPC-02), drag orbits, click selects. Controller: an equivalent for each.
- **UI-42** Every mini-game is playable to the same standard on both.
- **UI-43** Pause and speed controls are always one press away.
- **UI-44** Keys can be rebound.

## Learning the game
- **UI-50** Each mechanic is taught the first time it appears, by doing it, with Atlas speaking a line or two. No manual screens.
- **UI-51** A codex records what the player has learned and seen, for looking things up later.

## Menus and settings
- **UI-60** Title screen: continue, new fleet (the player names the fleet), settings, quit.
- **UI-61** Settings: graphics quality (must reach the minimum tier in `AGENTS.md`), resolution, audio levels, controls, text size, play mode default.

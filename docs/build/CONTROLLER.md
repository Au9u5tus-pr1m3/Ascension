# With a controller

Praj plays with a controller (24 Dec 2026). Everything in the game has to work with one, and every word on the screen that names a key has to name the button instead. The game goes by what was touched last: a button or a stick makes it a controller, a key, a click or a real move of the mouse makes it mouse and keys again. The words change at once.

## What the buttons do

| PlayStation (his own) | Xbox | On foot | At a job, a table, a card | On the ground |
|---|---|---|---|---|
| Left stick | the same | Walk | Step from thing to thing; move what he holds | Walk |
| Left stick pressed | the same | Hurry, until he stands still | | Hurry |
| Right stick | the same | Look | The same as the left, or turn the globe | Look |
| Right stick pressed | the same | Over his shoulder | | Over his shoulder |
| D-pad | D-pad | Speed of the days, up and down, during the survey | Step from thing to thing | |
| Cross | A | Use, sit, take, next line | Take hold, press, confirm | Use and take; jets when there is nothing to take |
| Circle | B | | Put back what he holds, close the card, then step away | Get up from it, give the machine back |
| Square | X | | The other hand: close a valve, leave the rings as they are | Put down what is worth least |
| Triangle | Y | The ship from outside | | |
| L1, R1 | LB, RB | | The one before, the one after; turn the scanning ring | L1: jets |
| L2 | LT | | As Square | The scanner |
| R2 | RT | | As Cross. On the survey table: let the days run | His right hand |
| Create or Share, or the touchpad | View | Ship map and sled | | |
| Options | Menu | The menu, and nothing else | | |

The words on the screen name the controller he holds, Nintendo's too. Some helper programs show a PlayStation controller to games a second time, as an Xbox one: then the PlayStation names stay.

## How each job goes
(A is Cross, X is Square.)
- **Breakers:** the stick picks a lever, A throws it. A held and the stick pushed pulls it by hand.
- **Rings:** left and right pick the ring. A held, the weight goes the way he pushes and on round for as long as he holds it there; it gets heavier near its place, his hands shake less and less, and are still when it is right. X held leaves the rings as they are.
- **Strands:** the stick picks a strand, A sends the light. Then A held, and the stick carries the plug: quick on the way, slow near the socket, and it comes to rest there when the stick is let go.
- **Valves:** the stick picks a wheel, A opens it, X closes it.
- **Craft:** left and right pick a craft, up and down its kit. A short press goes on to the next craft, A held is done.
- **Leak:** the stick walks the crawler. At the hole, A held, the torch follows the stick round the rim.

## Rules for whoever builds something new
1. **Ask `Pads`, never the engine.** `Pads.On`: he holds a controller. `Pads.Stick` for work with the hands, `Pads.Look` for looking (his speed and direction are in it), `Pads.Flick` and `Pads.Nav` for one step in a list. `Pads.Fresh("use")` is a press that has not done anything yet, and `Pads.Spend()` says it now has: a press that answers a card must not open the door behind it.
2. **Name keys by what they do:** `"[use]  get up"`, `"Hold [grab_alt] to scan"`. Texts that go through `Hud`, `LandSign` and the job sheet are filled in by themselves; anything drawn by hand goes through `Pads.Fill`. Two different sentences: `Pads.Both(mouse, controller)`.
3. **Never move the mouse pointer for a controller.** Window pixels and picture units are not the same on a full screen. That was the fault of the fourth build: each frame the pointer jumped towards the top left corner. In a job, set `Pointer`.
4. A job names its things in `Things` and the stick steps between them by itself; what the stick does while he holds something goes into `Steer`.
5. What he does with force is felt: `Pads.Shake` for a knock, `Pads.Hum` for as long as something trembles. He can turn it off in the settings.
6. Pads are bound with device -1, any controller, because his need not be the first that Windows counts.

## How it is tested
`src/Test/FakePad.cs` sends the events a real controller sends, a little inexact, as controller number 3. No person has to hold one.
- `--scene scenes/ark.tscn --stage Waking --play 1 --pad 1 --speed 6`: the whole expedition, everything he does by stick and button. `--stage Cruise --job all --pad 1`: the six jobs (`--pull 1` pulls the levers by hand).
- `--padtour 1 --play 1 --pad 1`: title, walking, map, outside, menu and settings, chair and radio, bench, telescope, bed. Also checks that one press never does two things.
- `--scene scenes/test_survey.tscn --hands 1 --pad 1` and `scenes/test_lab.tscn`: the survey table and the bench. They also check that the stick can get to every single thing that can be pressed.
- `--scene scenes/test_survey_ship.tscn --stage Survey --pad 1 --down 0`: the survey in the whole ship, from the chair to the way home: lenses, the drone and the crawler led through their own eyes, a crew, their call, the bench.
- `--scene scenes/test_land.tscn --go 1 --eyes both --pad 1`: only the drone and the crawler.
- `--scene scenes/test_land.tscn --trip 1 --stage Survey --at lab --pad 1 --finds 3`: down to a world and back.
- `--pkeys 1 --play 1 --pad 1`: the film.
- `--scene scenes/ark.tscn --stage Cruise --clumsy 150 --seed 1 --pad 1`: somebody who presses anything at any time, and then wants to walk on. `tools/clumsy_pad.sh` does it at eleven stages.
- `--padname ps5` with any of these: what the made-up one calls itself, to see the words with PlayStation names.

`tools/padall.sh` runs all of them without a picture, about 25 minutes in the cloud workspace.

**When he uses his own controller for something else, a test on his PC ends by itself** ("PRAJ IS PLAYING" in `captures/live.log`): the graphics card is his then. Seen on 24 Dec 2026, 19:24: his own presses reached a test and pressed things in it. Never go round it with `--his 1` unless he says so.

The scripts find what cannot be done. They do not say whether it feels right: that is Praj's to say.

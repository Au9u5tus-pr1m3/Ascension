# The film before the game

Made new on 25 Dec 2026 after Praj's words of that day (`tracking/REVIEW.md`). The scenes and lines are in `docs/story/00_prologue.md`. 2 minutes 13 seconds, 24 pictures a second, 2.39 to 1. **The sound is the clock**: every cut sits on it.

| Seconds | Scene | What it is | Script | Master on Praj's PC (`Claude Build\Film\parts`) |
|---|---|---|---|---|
| 0.8 to 12.8 | Living Earth, Studio 95, 2052 | Live 3D in the game, **not touched since the fifth build** | `src/Cinematics/Prologue/PEarth.cs`, `PShots.cs` | `1_earth.mp4` (filmed from the game) |
| 12.8 to 35.2 | The two at the window | Film. Dark shapes against the curtain | `art/film/scenes/dlg.py` | `2_window.mp4` |
| 35.2 to 73.1 | The broadcast and the streets | Film. She is a white shape, everybody else is dark | `art/film/scenes/news.py` | `3_broadcast.mp4` |
| 73.1 to 120.4 | The narration | Film. A shadow theatre: a lamp, a cloth, cut paper figures | `art/film/theatre/n1.py` to `n8.py`, put in order by `narr.py` | `4_shadow_theatre.mp4` |
| 120.4 to 132.4 | Desert Earth, the years | Live 3D in the game, **not touched** | as the first | `5_desert_earth.mp4` (filmed from the game) |

Praj's rules for it: the two Earths stay exactly as they are; no 3D people; the narration looks like the tale of the three brothers in the Harry Potter film (the manner only: all figures are ours); the cut to the desert Earth is a shock.

## How the game plays it
- `PReel.cs` plays the three middle pieces, `assets/video/prologue/{window,broadcast,shadows}.ogv`, 2560 x 1072, without sound. The mix (`assets/audio/prologue/prologue.ogg`) stays the clock: a piece runs up to a third faster or a quarter slower to keep step, and jumps only when the film was moved. Measured on Praj's PC: at most 31 ms off, no jumps, over 500 pictures a second.
- `Prologue.cs` draws the letters, the captions (`captions.json`), the grain, pausing and skipping, as before. So **captions, titles and grain are not in the .ogv files**.
- `accum.gdshader` has a switch `coded`, because a film's colours arrive already coded for the screen and the 3D ones do not.
- A folder `film` beside `Ascension.exe` with the same three file names is played when the game itself has none.
- The old 3D sets and people (170 files, 160 MB) are out of the project. They are in git, commit 87a0e8d, and in the fifth build.

## Changing something
1. **A caption or a title:** `captions.json` or `PFilm.cs`. Nothing to draw.
2. **The sound of the narration:** `art/film/sound/snd.py`. Everything outside 73.1 to 120.4, except the hit at 120.4, is taken from the fifth build's mix. Then `ffmpeg -i new.wav -c:a libvorbis -q:a 6 prologue.ogg`.
3. **A scene of the shadow theatre:** each `nX.py` is one scene. `python3 farm.py 2560 OUT 170 0 T0 T1` draws the stretch from T0 to T1 in pieces of 12 pictures and stops by itself after 170 seconds; call it again until it says `0 left`; four at a time with `RANKS=4` and rank 0 to 3. `python3 join.py OUT narr.mp4` takes the newest piece for every picture. On Praj's PC about one second a picture and core. First `gcc -O3 -march=native -ffast-math -fopenmp -shared -fPIC -o grains.so grains.c -lm`. Look at single moments first: `from narr import frame; frame(99.9, 960, 402, 4)`.
4. **The window or the broadcast:** `art/film/setup.sh` puts the scripts and Astra's pictures where they are looked for, then `prep_esr.py`, `prep_big.py` (enlarge), `prep_flow.py`, `prep_walk.py` (what lies between two poses), `mask1.py`, `mask2.py` (cut out), then `python3 dlg.py` / `python3 news.py`. The enlarging takes hours without a graphics card; a new shot from pictures that are already enlarged takes minutes.
   Weights, into `/home/claude/work/nets`: `RealESRGAN_x4plus.pth` as `esr_big.pth` and `realesr-general-x4v3.pth` as `esr_small.pth` (github.com/xinntao/Real-ESRGAN, releases), `rife49.pth` (github.com/Fannovel16/ComfyUI-Frame-Interpolation, releases), `facebook/sam-vit-base` (huggingface.co) in the folder `sam`.
5. **Into the game:** `ffmpeg -i 4_shadow_theatre.mp4 -an -c:v libtheora -q:v 9 -g 24 -pix_fmt yuv420p shadows.ogv`. No import is needed.
6. **A new build without the engine:** when only the film, a sound or code has changed, `docs/build/tools/pc/repack.py` makes the new `.pck` from the last one in seconds (`RELEASE.md`).
7. **The film as one file for his phone:** `python3 final.py OUT.mp4 14` (the number is x264's quality), with `PHONE=small.mp4` in front for the small copy; the sound is added afterwards. It adds letters, captions and grain the way the game does. Run it on his PC: the cloud workspace has an encoder that ignores the quality asked for.

## Looking at it
- `--scene scenes/prologue.tscn --sheet 4,20,50,100,126 --caps 1 --into ... --name ...` photographs moments. **The first pictures after the start are dark: the scene is still fading in.** To compare the Earths, put 70 moments at 0.2 in front (done on 25 Dec: identical to the fifth build to the last digit once the grain is smoothed away).
- `--probe NAME` plays it and writes how smoothly it ran and how far the pictures were off; the finished game writes that into `captures` beside itself.
- `--film A` with `--play 1` plays title, film and pod; `--skips load,2,20,50,90,118,125,paused` tries to skip it from eight places.

## What was learned
- What makes it look like a shadow theatre and not like a cartoon: one real lamp behind the cloth that flickers, edges that go soft with the distance from the cloth, light that comes through cut slots, figures with a single joint moved by a rod, and dust. Colour appears once, in the leaves.
- What makes the cut a shock is the nothing before it: the lamp dies, half a second of black, a third of a second without any sound, then the hit and the picture on the same frame. The last line was moved forward a quarter of a second to make that room.
- Nobody but a program has checked the sound: levels and timing were measured, not heard.

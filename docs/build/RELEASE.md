# Making a build for Praj

About 20 minutes, half of it with the graphics card. Written after the second build, 23 Dec 2026.

1. Everybody has handed in, or their unfinished work is out of the tree. `tools/shaders.sh` is clean. On the PC: `python3 up2.py lead --build`, then `python3 headless.py lead --scene scenes/ark.tscn --stage Waking --hands 1 --caps 0 --play 1 --max 160` ends with "PLAYED THROUGH to Free, stuck 0 times"; the same with `--stage Free --uses all --caps 0 --max 160`.
2. `python3 ex2.py Ascension_vN` (no spaces in the name; about a minute; 1.3 GB). The builds before it stay where they are.
3. A data folder for the caches, `test_vN/Ascension First Expedition/`. It decides how much memory the game takes on Praj's PC (5.6 GB instead of 8.2), so make it clean, not from the build before:
   - copy only `shader_cache` into it (from `Ascension_v(N-1)/warm`, or from the data folder of the last long test, which has the newest shaders);
   - `python3 slim_cache.py test_vN`: takes out of every stored surface what this game never asks for (why: `src/Slim.cs`). A second time it must say `0 of ...`. It also says whether the pipeline cache in that folder is whole or was cut off;
   - **no `vulkan` folder**. The pipelines in it belong to the programs exactly as they are in the store; one that was built from the full store only makes the file three times as big.
   The first start with this folder stands about a minute while the card's programs are built. That is the only time.
4. With the graphics card, one after the other, all with `--exe ../Ascension_vN/Ascension.exe --data ../test_vN --gpu --window 1920x1080` in `project_lead/autotest.txt`:
   - `--play 1 --hands 1 --film A --caps 0 --max 260`: title, film, pod;
   - `--scene scenes/ark.tscn --stage Waking --play 1 --hands 1 --caps 1 --shots 14 --speed 6 --max 600`: the whole expedition with a picture every 14 seconds of the game (`sync/sheets.py pt_ 0 160 3 5 800 th` puts them on sheets). Before the export the same from the project folder with `--behind 1`: Praj often plays with the camera behind Noah, and what is wrong there does not show from his own eyes;
   - `--scene scenes/ark.tscn --trip 1 --stage Survey --at lab --stay 60 --max 330` (and `--world 1`, `--world 2` where there is ground): down and back;
   - the second and the third of these with `--pad 1` in place of `--hands 1`, and `--padtour 1 --play 1 --pad 1 --caps 1 --max 260`: everything with a controller and nothing else. Praj plays with one (`docs/build/CONTROLLER.md`);
   - `--perf 1 --max 480`: every stop, and what a frame costs there. It begins at the title, so without `--scene`.
   Look at the pictures: `python3` with PIL makes sheets there (`project_lead/captures`).
   Every one of these runs has to end by itself, not by being stopped: the engine writes the pipeline cache when it closes, and a file that was cut off is thrown away at the next start.
5. Once more `python3 slim_cache.py test_vN`. If it finds something (surfaces that were new in step 4), play step 4's first two runs again, because their pipelines have to be made again too. When it says `0 of ...`, copy `shader_cache` and `vulkan` from `test_vN` into `Ascension_vN/warm`.
   Try it with a fresh data folder that holds only `warm`, with `--mem 2 --blocks 9`: `--film B --roll 1` must show the first picture about 5 s after Begin; the ship alone (`--scene scenes/ark.tscn --stage Cruise --max 25`) stands 7 s after the start and asks for about 5.6 GB (`captures/mem.log`). The file in `vulkan` must not have changed afterwards.
6. A copy of Praj's save (`Saves/Ascension First Expedition/save.json`) in a data folder of its own: `--play 1 --continue 1 --hands 1 --speed 6 --until Homeward`.
7. `Play Ascension.bat`: it lies ready as `docs/build/play_ascension.bat`; change the folder name in its line `set "BUILD=..."`. It puts the shipped pipeline cache back when the last session was cut off (`running.txt`, written by `src/Game.cs`, is still there) or belonged to another build (`build.txt`). `project_lead/try.bat` is a copy without the last line, to see that it works (`--bat try.bat`).
8. `tracking/STATE.md`, `tracking/REVIEW.md`, the handover, the copy in the claude.ai project; commit and push. Then tell Praj what is new, what is rough, and that no person has played it.

**When only code, the film, a sound or other files that need no import have changed** (as in the sixth build), the engine is not needed: compile the release `Ascension.dll` in the cloud workspace (`dotnet build -c ExportRelease -p:GodotTargetPlatform=windows -r win-x64 --self-contained true`), copy the last build's folder to `Ascension_vN`, put the new `.dll` into its `data_...` folder, and make the new `.pck` from the old one with `python3 repack.py OLD.pck NEW.pck [-PREFIX_TO_DROP ...] [PATH_IN_GAME=FILE ...]` (`docs/build/tools/pc/repack.py`, seconds instead of minutes). `warm` is taken over from the last build. Then go on with step 4.

Never write into `Saves`, never delete a build or a save. Is he playing right now? `python3 project_lead/praj.py`. If he is, `tools/praj_on.sh` keeps everybody off the card.

**Seen while making the third build (24 Dec 2026):** with no pipeline cache at all the title needs more than half a minute, and the script that presses Begin has given up by then: play the ship first (`--stage Waking`), then the film. A test folder that has a save in it carries on instead of beginning: move `save.json` away first. The tests now put their window beside the last screen, take no keys, no mouse and make no sound (`Pointer`, `Shot.Aside`, and `override.cfg` in the project folders on the PC, which must never lie beside a finished build).

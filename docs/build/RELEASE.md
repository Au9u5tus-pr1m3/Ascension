# Making a build for Praj

About 20 minutes, half of it with the graphics card. Written after the second build, 23 Dec 2026.

1. Everybody has handed in, or their unfinished work is out of the tree. `tools/shaders.sh` is clean. On the PC: `python3 up2.py lead --build`, then `python3 headless.py lead --scene scenes/ark.tscn --stage Waking --hands 1 --caps 0 --play 1 --max 160` ends with "PLAYED THROUGH to Free, stuck 0 times"; the same with `--stage Free --uses all --caps 0 --max 160`.
2. `python3 ex2.py Ascension_vN` (no spaces in the name; about a minute; 1.3 GB). The builds before it stay where they are.
3. A data folder with the cache of the build before: `test_vN/Ascension First Expedition/` with `shader_cache` and `vulkan` copied from `Ascension_v(N-1)/warm`.
4. With the graphics card, one after the other, all with `--exe ../Ascension_vN/Ascension.exe --data ../test_vN --gpu --window 1920x1080` in `project_lead/autotest.txt`:
   - `--play 1 --hands 1 --film A --caps 0 --max 260`: title, film, pod;
   - `--scene scenes/ark.tscn --stage Waking --play 1 --hands 1 --caps 1 --speed 8 --max 420`: the whole expedition with pictures;
   - `--scene scenes/ark.tscn --trip 1 --stage Survey --at lab --stay 60 --max 330` (and `--world 1`, `--world 2` where there is ground): down and back;
   - `--perf 1 --max 330`: every stop, and what a frame costs there.
   Look at the pictures: `python3` with PIL makes sheets there (`project_lead/captures`).
5. Copy `shader_cache` and `vulkan` from `test_vN` into `Ascension_vN/warm`. Try it with a fresh data folder that holds only `warm`: `--film B --roll 1` must show the first picture about 5 s after Begin.
6. A copy of Praj's save (`Saves/Ascension First Expedition/save.json`) in a data folder of its own: `--play 1 --continue 1 --hands 1 --speed 6 --until Homeward`.
7. `Play Ascension.bat`: change the folder name in it. `project_lead/try.bat` is a copy without the last line, to see that it works (`--bat try.bat`).
8. `tracking/STATE.md`, `tracking/REVIEW.md`, the handover, the copy in the claude.ai project; commit and push. Then tell Praj what is new, what is rough, and that no person has played it.

Never write into `Saves`, never delete a build or a save. Is he playing right now? `python3 project_lead/praj.py`. If he is, `tools/praj_on.sh` keeps everybody off the card.

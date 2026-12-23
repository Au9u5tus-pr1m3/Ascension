# STATE

**Build:** the first expedition, by Claude, on `claude/first-expedition` (approved by Praj 23 Dec 2026, 01:39). Plan: `docs/build/PLAN.md`. Design: `docs/design/blueprint-first-expedition.md`. The game is in `game/Ascension/`.

## Where things are (updated as work lands)
- [x] Project skeleton, saving, input, captions, sound player, player, ship map, test cameras
- [x] Modelling kit (`art/kit.py`, `art/dress.py`) and surface shader; gyroscope stop as the pilot
- [ ] Space, gate and planets (helper) · [ ] Survey and lab (helper) · [ ] Sound (helper) · [ ] Prologue (helper)
- [ ] Other ship stops · [ ] Bridge and chair · [ ] Exterior · [ ] Hand · [ ] Crawlers
- [ ] Story and flight flow · [ ] Jobs · [ ] Waking · [ ] Grove and home
- [ ] Full playthrough · [ ] Speed check on the PC · [ ] Windows build delivered

## How to look at things on Praj's PC
1. `python3 /home/claude/tools/sync.py` makes zips in `/mnt/user-data/outputs/sync/`.
2. Send them with device_commit_files to `D:\Claude\Games\Ascension\Claude Build\sync\`, then in device_bash run `python3 apply.py s00NN.zip ...` in `Claude Build`.
3. Write `project/autotest.txt` (arguments) and `project/views.txt` (cameras), run the project with the Godot connector, and read `project/captures/`.

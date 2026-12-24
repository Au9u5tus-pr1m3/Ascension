# Reviewing on Praj's PC

**Since 24 Dec 2026** the PC has only `project_lead` left. The scripts named below lie in `docs/build/tools/pc/`: send them to `Claude Build` first, make the folder `sync`, and copy `project_lead` to `project_NAME` for a helper of its own.

**Before every `run_project` and `stop_project`: `/home/claude/tools/mine.sh NAME` must say MINE.** A lock runs out, and a stop then kills somebody else's run. `gpu_keep.sh NAME SECONDS` holds on to it longer.

Praj's PC has a fast Linux shell (4 cores, .NET, Godot) that compiles the C# and imports models, and an RTX 4060 that renders 1920x1080 in seconds. **You now have your own runnable copy, `project_NAME`**, so preparing, compiling and importing need no lock. Only the graphics card is shared. NAME is your prefix: `spine`, `sb` (starboard), `port`, `ext` (exterior, hand, crawlers), `space`, `survey`, `pro` (prologue), `snd`, `lead`.

1. **Pack** (Bash): `python3 /home/claude/tools/pack.py` packs every changed source file (yours and everyone else's) and prints zip names such as `p0084.zip`. "nothing to send" is fine: go to step 3. **Always send every zip it prints**, or others miss those files.
2. **Send** with `mcp__remote-devices__device_commit_files`: each `/mnt/user-data/outputs/sync/p0084.zip` to `D:\Claude\Games\Ascension\Claude Build\sync\p0084.zip`.
3. **Compile, import, aim** with `mcp__remote-devices__device_bash` (timeout_ms 180000). It queues by itself:
   `cd "$HOME/mnt/Ascension/Claude Build"; python3 up2.py NAME; printf 'switchgear 0,1.62,1,-4,180,0,64 sw_enter\nswitchgear 0,1.62,6,-6,250,0,60 sw_board\n' > project_NAME/views.txt; echo "--gpu --window 1920x1080 --scene scenes/view_module.tscn --views res://views.txt" > project_NAME/autotest.txt; : > project_NAME/captures/views.log`
   `up2.py` applies every new zip in order, compiles (errors are printed; if they are in someone else's file, wait a minute and run it again with `--build`), imports what is new, and fills your folder.
   A view line is: module, then x,y,z,pitch,yaw,roll,fov, then a picture name. Yaw 180 looks to the stern (+Z), 0 to the bow, 90 to port (-X), -90 or 270 to starboard (+X). Add `--space 1` to the options to see space outside.
   For any other scene: `echo "--gpu --window 1920x1080 --scene scenes/test_space.tscn --space gate --v 0.5 --shot res://captures/gate.jpg --shot-time 2" > project_NAME/autotest.txt` and wait for `captures/gate.log`. Add `--count 6 --every 0.5` for a series.
4. **Take the graphics card, in a message of its own** (Bash): `/home/claude/tools/gpu_on.sh NAME`. Read the answer. **Go on only if it says LOCKED.** If it says BUSY, call it again. Never put the run in the same message as this call: starting a run stops whatever run is going on, and one helper wiped out a six-minute test that way.
5. **Run** `mcp__remote-devices__godot__run_project` with `D:\Claude\Games\Ascension\Claude Build\project_NAME`, then **wait** with device_bash: `cd "$HOME/mnt/Ascension/Claude Build/project_NAME"; for i in $(seq 1 60); do [ -s captures/views.log ] && break; sleep 1; done; cat captures/views.log | cut -c1-120`, then **give it back**: `/home/claude/tools/gpu_off.sh NAME`. These three can go in one message. Only then fetch and look. If there is no log after a minute the scene crashed: read `mcp__remote-devices__godot__get_debug_output`.
6. **Fetch** with `mcp__remote-devices__device_stage_files` (`...\project_NAME\captures\sw_enter.jpg`), then `python3 /home/claude/tools/sheet.py --from NAME /home/claude/review/sw.jpg 2 960 sw_enter sw_board` and look at the sheet with the Read tool.

**Class names are shared by the whole game.** Give yours a prefix, and check `grep -rn "class YourName" src` before you add one: one clash stops everybody's code from compiling. Save C# files only when they are complete.

The PC shell can also run heavy work of yours (Python, numpy via pip, C with gcc): each call is at most 180 seconds, nothing keeps running between calls, work in `~/w/<NAME>`. Touch nothing else on the PC. Never delete anything there.


## Building models on the PC instead of here (23 Dec, 11:50: use this, the container is overloaded)
The Linux shell on Praj's PC has Blender 5.3 as a Python module now, four cores, and nobody queues there. The heaviest stop of the ship builds in 14 seconds. Any script in `art/` can run there, Python, numpy or C compiled by the script with gcc.
1. `/home/claude/tools/art2pc.sh NAME` packs `art/` into `/mnt/user-data/outputs/sync/art_NAME.zip`; send it with `device_commit_files` (force) to `D:\\Claude\\Games\\Ascension\\Claude Build\\sync\\art_NAME.zip`.
2. `device_bash`: `cd "$HOME/mnt/Ascension/Claude Build"; python3 bl2.py NAME mod_stacks.py [args]` (timeout_ms 178000; one call may take 170 seconds at most, so split long jobs). The script sees the project's assets and writes beside them; whatever it wrote is put into `sync/built_NAME.zip`.
3. `device_stage_files` that zip, then `/home/claude/tools/fromPC.sh NAME` puts the files into the project here. Pack and send as usual.
Compile checks are quicker there too: `python3 up2.py NAME --build` takes about 6 seconds.

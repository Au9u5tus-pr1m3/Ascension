# Reviewing on Praj's graphics card

An RTX 4060 Laptop renders a review in seconds at 1920x1080 with everything switched on. Use it instead of `shot.sh` whenever you can. One person at a time: take the lock first, give it back straight after. A full round takes about 30 seconds.

1. **Take the lock** (Bash): `until mkdir /tmp/pc.lock 2>/dev/null; do [ $(( $(date +%s) - $(stat -c %Y /tmp/pc.lock 2>/dev/null || date +%s) )) -gt 240 ] && rmdir /tmp/pc.lock; sleep 3; done`
2. **Import and pack** (Bash): `source /home/claude/tools/env.sh; timeout 200 $GODOT --headless --path $GAME --import 2>&1 | grep -iE '^(error|warn)' | head; python3 /home/claude/tools/sync.py` prints zip names such as `s0012.zip`. If you changed C#, run `/home/claude/tools/build.sh` before packing.
3. **Send** with `mcp__remote-devices__device_commit_files`: each `/mnt/user-data/outputs/sync/s0012.zip` to `D:\Claude\Games\Ascension\Claude Build\sync\s0012.zip`.
4. **Unpack and aim** with `mcp__remote-devices__device_bash`:
   `cd "$HOME/mnt/Ascension/Claude Build"; python3 apply.py s0012.zip; printf 'switchgear 0,1.62,1,-4,180,0,64 sw_enter\nswitchgear 0,1.62,6,-6,250,0,60 sw_board\n' > project/views.txt; echo "--gpu --window 1920x1080 --scene scenes/view_module.tscn --views res://views.txt" > project/autotest.txt; : > project/captures/views.log`
   A line is: module, then x,y,z,pitch,yaw,roll,fov, then a picture name. Yaw 180 looks to the stern (+Z), 0 to the bow, 90 to port (-X), -90 or 270 to starboard (+X). Start your picture names with your own prefix.
   For any other scene: `echo "--gpu --window 1920x1080 --scene scenes/test_space.tscn --space gate --v 0.5 --shot res://captures/gate.jpg --shot-time 2" > project/autotest.txt` and wait for `captures/gate.log`. Add `--count 6 --every 0.5` for a series.
5. **Run** `mcp__remote-devices__godot__run_project` with `D:\Claude\Games\Ascension\Claude Build\project`.
6. **Wait** with device_bash: `cd "$HOME/mnt/Ascension/Claude Build/project"; for i in $(seq 1 50); do [ -s captures/views.log ] && break; sleep 1.5; done; cat captures/views.log | cut -c1-120`. No log after a minute means the scene crashed: read `mcp__remote-devices__godot__get_debug_output`, then `mcp__remote-devices__godot__stop_project`.
7. **Fetch** with `mcp__remote-devices__device_stage_files` (`...\project\captures\sw_enter.jpg`), then `python3 /home/claude/tools/sheet.py /home/claude/review/sw.jpg 2 960 sw_enter sw_board` and look at the sheet with the Read tool.
8. **Give the lock back** (Bash): `rmdir /tmp/pc.lock`. Do this even if something failed.

Touch nothing else on the PC. Never delete anything there.

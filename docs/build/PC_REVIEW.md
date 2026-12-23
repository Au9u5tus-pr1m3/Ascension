# Reviewing on Praj's PC (version 3, 03:35: your own project folder, and the lock only for the seconds the game runs)

Praj's PC has a fast Linux shell (4 cores, .NET, Godot) that compiles the C# and imports models, and an RTX 4060 that renders 1920x1080 in seconds. **You now have your own runnable copy, `project_NAME`**, so preparing, compiling and importing need no lock. Only the graphics card is shared. NAME is your prefix: `spine`, `sb` (starboard), `port`, `ext` (exterior, hand, crawlers), `space`, `survey`, `pro` (prologue), `snd`, `lead`.

1. **Pack** (Bash): `python3 /home/claude/tools/pack.py` packs every changed source file (yours and everyone else's) and prints zip names such as `p0084.zip`. "nothing to send" is fine: go to step 3. **Always send every zip it prints**, or others miss those files.
2. **Send** with `mcp__remote-devices__device_commit_files`: each `/mnt/user-data/outputs/sync/p0084.zip` to `D:\Claude\Games\Ascension\Claude Build\sync\p0084.zip`.
3. **Compile, import, aim** with `mcp__remote-devices__device_bash` (timeout_ms 180000). No lock needed; it queues by itself:
   `cd "$HOME/mnt/Ascension/Claude Build"; python3 up2.py NAME; printf 'switchgear 0,1.62,1,-4,180,0,64 sw_enter\nswitchgear 0,1.62,6,-6,250,0,60 sw_board\n' > project_NAME/views.txt; echo "--gpu --window 1920x1080 --scene scenes/view_module.tscn --views res://views.txt" > project_NAME/autotest.txt; : > project_NAME/captures/views.log`
   `up2.py` applies every new zip in order, compiles (errors are printed; if they are in someone else's file, wait a minute and run it again with `--build`), imports what is new, and fills your folder.
   A view line is: module, then x,y,z,pitch,yaw,roll,fov, then a picture name. Yaw 180 looks to the stern (+Z), 0 to the bow, 90 to port (-X), -90 or 270 to starboard (+X). Add `--space 1` to the options to see space outside.
   For any other scene: `echo "--gpu --window 1920x1080 --scene scenes/test_space.tscn --space gate --v 0.5 --shot res://captures/gate.jpg --shot-time 2" > project_NAME/autotest.txt` and wait for `captures/gate.log`. Add `--count 6 --every 0.5` for a series.
4. **Take the graphics lock** (Bash): `until mkdir /tmp/pc.lock 2>/dev/null; do [ $(( $(date +%s) - $(stat -c %Y /tmp/pc.lock 2>/dev/null || date +%s) )) -gt 100 ] && rmdir /tmp/pc.lock; sleep 1; done`
5. **Run** `mcp__remote-devices__godot__run_project` with `D:\Claude\Games\Ascension\Claude Build\project_NAME`.
6. **Wait** with device_bash: `cd "$HOME/mnt/Ascension/Claude Build/project_NAME"; for i in $(seq 1 60); do [ -s captures/views.log ] && break; sleep 1; done; cat captures/views.log | cut -c1-120`. No log after a minute means the scene crashed: read `mcp__remote-devices__godot__get_debug_output`, then `mcp__remote-devices__godot__stop_project`.
7. **Give the lock back at once** (Bash): `rmdir /tmp/pc.lock`. Only then fetch and look. Never think or edit while you hold it.
8. **Fetch** with `mcp__remote-devices__device_stage_files` (`...\project_NAME\captures\sw_enter.jpg`), then `python3 /home/claude/tools/sheet.py --from NAME /home/claude/review/sw.jpg 2 960 sw_enter sw_board` and look at the sheet with the Read tool.

**Class names are shared by the whole game.** Give yours a prefix, and check `grep -rn "class YourName" src` before you add one: one clash stops everybody's code from compiling. Save C# files only when they are complete.

The PC shell can also run heavy work of yours (Python, numpy via pip, C with gcc): each call is at most 180 seconds, nothing keeps running between calls, work in `~/w/<NAME>`. Touch nothing else on the PC. Never delete anything there.

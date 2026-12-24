#!/bin/bash
# here.sh [headless|WxH] seconds args... : runs the game in this container from the fully imported copy (software rendering, or no picture at all)
source /home/claude/tools/env.sh; X=${HERE_DIR:-/home/claude/xport}; G=/home/claude/ascension/game/Ascension; cd $X/proj
python3 /home/claude/tools/mirror.py $X/proj
mkdir -p .godot/mono/temp/bin/Debug; cp -u $G/.godot/mono/temp/bin/Debug/* .godot/mono/temp/bin/Debug/ 2>/dev/null
M=$1; S=$2; shift 2; mkdir -p captures; : > captures/live.log; : > captures/play.log
export XDG_DATA_HOME=$X/data; mkdir -p $XDG_DATA_HOME
if [ "$M" = headless ]; then timeout $S "$GODOT" --headless --path $X/proj --fixed-fps 60 -- "$@" > $X/run.log 2>&1
else xvfb-run -a -s "-screen 0 ${M}x24" timeout $S "$GODOT" --path $X/proj --rendering-driver vulkan --audio-driver Dummy --resolution $M --fixed-fps ${FPS:-20} -- "$@" > $X/run.log 2>&1; fi
echo "exit $?"; grep -v "shot\]" captures/live.log | cut -c1-220 | tail -${L:-40}; grep -aE "^ERROR|^WARNING|xception" $X/run.log | cut -c1-200 | sort | uniq -c | sort -rn | head -8

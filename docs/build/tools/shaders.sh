#!/bin/bash
# compile every shader of the game once and name those that do not
source /home/claude/tools/env.sh; X=${HERE_DIR:-/home/claude/xlead}; python3 /home/claude/tools/mirror.py $X/proj
timeout 200 "$GODOT" --headless --path $X/proj --script res://tools_tmp/check_shaders.gd > $X/shaders.log 2>&1
grep -a "CHECKED" $X/shaders.log; grep -aE "CHECK |SHADER ERROR|EMPTY" $X/shaders.log | grep -aB1 "SHADER ERROR\|EMPTY" | cut -c1-200 | head -40

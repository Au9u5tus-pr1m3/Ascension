#!/bin/bash
# bring my own copy of the project up to date and import what is new
source /home/claude/tools/env.sh; X=/home/claude/xlead; cd $X/proj
python3 /home/claude/tools/mirror.py $X/proj; mkdir -p .godot/mono/temp/bin/Debug; cp -u $GAME/.godot/mono/temp/bin/Debug/* .godot/mono/temp/bin/Debug/ 2>/dev/null
timeout 1500 "$GODOT" --headless --path $X/proj --import > $X/imp.log 2>&1; echo "import $?"; grep -aE "^ERROR" $X/imp.log | sort | uniq -c | sort -rn | head -5 | cut -c1-200

#!/bin/bash
# exports the Windows game here, from a copy of the project that has everything imported
source /home/claude/tools/env.sh; X=/home/claude/xport; G=/home/claude/ascension/game/Ascension; cd $X || exit 1
for d in assets data materials scenes shaders src audio_buses.tres export_presets.cfg project.godot Ascension.csproj; do cp -ru "$G/$d" proj/; done
# files that no longer exist in the source
(cd proj && find assets data materials scenes shaders src -type f) | while read f; do [ -e "$G/$f" ] || rm -f "proj/$f"; done
mkdir -p out; cd proj
[ "$1" = import ] && timeout 1500 "$GODOT" --headless --path $X/proj --import > ../imp2.log 2>&1
timeout 1500 "$GODOT" --headless --path $X/proj --export-release Windows $X/out/Ascension.exe > ../exp.log 2>&1; echo "exit $?"; grep -aE "ERROR|rror:|WARN" ../exp.log | sort | uniq -c | sort -rn | head -12 | cut -c1-220; ls -la --time-style=+%H:%M $X/out | head; du -sh $X/out

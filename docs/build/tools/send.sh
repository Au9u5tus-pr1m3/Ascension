#!/bin/bash
# compile, pack, and lay the dll beside the zips, ready for device_commit_files
/home/claude/tools/build.sh | grep -E "error|Error" | sort -u | head -8
python3 /home/claude/tools/pack.py | tail -1
mkdir -p /mnt/user-data/outputs/sync/bin; cp /home/claude/ascension/game/Ascension/.godot/mono/temp/bin/Debug/Ascension.dll /mnt/user-data/outputs/sync/bin/Ascension.dll; ls -la --time-style=+%H:%M:%S /mnt/user-data/outputs/sync/bin/Ascension.dll

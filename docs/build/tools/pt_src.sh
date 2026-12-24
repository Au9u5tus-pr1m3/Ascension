#!/bin/bash
# port helper: zips every C# file and shader (nobody's models) for a private compile check on the PC
cd /home/claude/ascension/game/Ascension && rm -f /mnt/user-data/outputs/sync/pt_src.zip && zip -q -r /mnt/user-data/outputs/sync/pt_src.zip src Ascension.csproj -x '*.uid' && ls -la /mnt/user-data/outputs/sync/pt_src.zip

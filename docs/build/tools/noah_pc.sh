#!/bin/bash
# packs art/noah and prop_noah.py for the PC shell
cd /home/claude/ascension/game/Ascension/art && rm -f /mnt/user-data/outputs/sync/art_noah.zip && zip -q -r /mnt/user-data/outputs/sync/art_noah.zip noah prop_noah.py noah_moves.py -x '*__pycache__*' 2>/dev/null; ls -la --time-style=+%H:%M:%S /mnt/user-data/outputs/sync/art_noah.zip | awk '{print $5,$6}'

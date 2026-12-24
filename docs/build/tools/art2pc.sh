#!/bin/bash
# art2pc.sh NAME : packs art/ (scripts and their small helpers, no big files) for building on Praj's PC
G=/home/claude/ascension/game/Ascension/art; O=/mnt/user-data/outputs/sync/art_$1.zip; rm -f "$O"; cd $G && find . -type f -size -8M -not -path "*/__pycache__/*" -not -path "./story/*" | zip -q -@ "$O"; ls -la --time-style=+%H:%M "$O" | awk '{print $5,$7}'

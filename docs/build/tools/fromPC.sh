#!/bin/bash
# fromPC.sh NAME : after staging sync\built_NAME.zip, puts the built files into the project here
unzip -oq "/mnt/user-data/uploads/Ascension/Claude Build/sync/built_$1.zip" -d /home/claude/ascension/game/Ascension && unzip -l "/mnt/user-data/uploads/Ascension/Claude Build/sync/built_$1.zip" | tail -1

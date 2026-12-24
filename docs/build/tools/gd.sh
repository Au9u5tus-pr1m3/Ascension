#!/bin/bash
source /home/claude/tools/env.sh
exec flock -o /tmp/ascension-heavy.lock timeout ${T:-600} "$GODOT" --headless --path "$GAME" "$@"

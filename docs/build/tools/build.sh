#!/bin/bash
source /home/claude/tools/env.sh
cd "$GAME" && flock -o /tmp/ascension-build.lock bash /home/claude/tools/build_in.sh 2>&1 | grep -E 'error|warning CS|Error|Elapsed' | sort -u | sed "s#$GAME/##g" | head -${LINES_MAX:-60}
exit ${PIPESTATUS[0]}

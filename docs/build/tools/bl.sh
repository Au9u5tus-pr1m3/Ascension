#!/bin/bash
# two Blender jobs may run at once, when there is room in memory
source /home/claude/tools/env.sh
export PYTHONPATH="$GAME/art:$PYTHONPATH"
while :; do
  for n in 1 2; do
    exec {fd}>/tmp/ascension-heavy$n.lock
    if flock -n $fd; then
      if [ $n = 2 ] && [ $(awk '/MemAvailable/{print int($2/1024)}' /proc/meminfo) -lt 3300 ]; then exec {fd}>&-; continue; fi
      timeout ${T:-1500} "$BPY" "$@"; exit $?
    fi
    exec {fd}>&-
  done; sleep 1
done

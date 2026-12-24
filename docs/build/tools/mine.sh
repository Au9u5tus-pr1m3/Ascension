#!/bin/bash
# mine.sh NAME : says MINE only if NAME holds the graphics card now, and how long that still lasts. Look at it before every run_project and stop_project.
o=$(cat /tmp/pc.lock/owner 2>/dev/null); u=$(cat /tmp/pc.lock/until 2>/dev/null); [ "$o" = "$1" ] && echo "MINE" || echo "NOT MINE: held by '${o:-nobody}'"; ls -la --time-style=+%H:%M:%S /tmp/pc.lock 2>/dev/null | tail -n +2 | awk '{print $6,$7}'; date +%H:%M:%S

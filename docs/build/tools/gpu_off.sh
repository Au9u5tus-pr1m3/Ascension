#!/bin/bash
# gpu_off.sh NAME: give the graphics card back, if it is yours.
n=${1:?name}; L=/tmp/pc.lock; o=$(cat $L/owner 2>/dev/null); if [ "$o" = "$n" ] || [ -z "$o" ]; then rm -f $L/owner; rmdir $L 2>/dev/null; echo "free at $(date +%T)"; else echo "not yours: held by $o"; fi

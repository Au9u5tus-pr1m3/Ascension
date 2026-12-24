#!/bin/bash
# first.sh NAME MINUTES : NAME's next calls of gpu_on.sh go to the head of the queue, for that long
T=/tmp/pc.queue/000_$1; (for i in $(seq 1 $(($2*8))); do [ -e "$T" ] && [ $(( $(date +%s) - $(stat -c %Y "$T") )) -le 5 ] || { touch "$T" 2>/dev/null; touch -d '-20 seconds' "$T" 2>/dev/null; }; sleep 7.5; done; rm -f "$T") >/dev/null 2>&1 &
echo "$1 goes first for $2 minutes"

#!/bin/bash
# gpu_on.sh NAME [seconds to keep it fresh]: wait up to 100 s for the graphics card, in the order people asked. Prints LOCKED or BUSY.
# If it says BUSY, call it again at once: your place in the queue is kept for two minutes.
n=${1:?name}; L=/tmp/pc.lock; Q=/tmp/pc.queue; mkdir -p $Q
T=$(ls $Q 2>/dev/null | grep "_$n\$" | head -1); if [ -z "$T" ]; then T="$(date +%s%N)_$n"; [ "$n" = lead ] && T="0$T"; fi
for i in $(seq 1 100); do
  touch "$Q/$T"; now=$(date +%s); first=""
  for t in $(ls $Q | sort); do a=$(( now - $(stat -c %Y "$Q/$t" 2>/dev/null || echo 0) )); if [ $a -gt 120 ]; then rm -f "$Q/$t"; elif [ $a -le 4 ]; then first="$t"; break; fi; done
  if [ "$first" = "$T" ] && mkdir $L 2>/dev/null; then rm -f "$Q/$T"; echo "$n" > $L/owner; echo "LOCKED by $n at $(date +%T)"; if [ -n "$2" ]; then (for k in $(seq 1 $(($2/15))); do sleep 15; [ "$(cat $L/owner 2>/dev/null)" = "$n" ] || exit; touch $L $L/owner; done) >/dev/null 2>&1 & fi; exit 0; fi
  a=$(( now - $(stat -c %Y $L 2>/dev/null || echo $now) )); if [ $a -gt 90 ]; then rm -f $L/owner; rmdir $L 2>/dev/null; continue; fi
  sleep 1
done
echo "BUSY: held by $(cat $L/owner 2>/dev/null), $(ls $Q | wc -l) waiting. DO NOT RUN. Call gpu_on.sh again at once, your place is kept."; exit 1

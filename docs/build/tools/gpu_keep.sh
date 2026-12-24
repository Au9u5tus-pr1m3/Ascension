#!/bin/bash
# gpu_keep.sh NAME SECONDS : hold on to a card you already have for that much longer
L=/tmp/pc.lock; [ "$(cat $L/owner 2>/dev/null)" = "$1" ] || { echo "NOT YOURS: $(cat $L/owner 2>/dev/null)"; exit 1; }
touch $L $L/owner; (for k in $(seq 1 $(($2/15))); do sleep 15; [ "$(cat $L/owner 2>/dev/null)" = "$1" ] || exit; touch $L $L/owner; done) >/dev/null 2>&1 & echo "kept for $2 s"

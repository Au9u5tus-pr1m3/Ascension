#!/bin/bash
# praj_on.sh : Praj is playing. Nobody gets the graphics card until praj_off.sh. (The lead looks with project_lead/praj.py on his PC.)
L=/tmp/pc.lock; for i in $(seq 1 90); do [ "$(cat $L/owner 2>/dev/null)" = praj ] && break; if mkdir $L 2>/dev/null; then echo praj > $L/owner; break; fi; sleep 1; done
[ "$(cat $L/owner 2>/dev/null)" = praj ] || { echo "still held by $(cat $L/owner)"; exit 1; }
touch /tmp/praj.keep; (while [ -e /tmp/praj.keep ] && [ $(( $(date +%s) - $(stat -c %Y /tmp/praj.keep) )) -lt 900 ]; do touch $L $L/owner; sleep 10; done; [ "$(cat $L/owner 2>/dev/null)" = praj ] && { rm -f $L/owner; rmdir $L; }) >/dev/null 2>&1 &
echo "held for praj"

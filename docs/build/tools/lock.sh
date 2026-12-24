#!/bin/bash
# Lead's lock with a keep-alive (max 9 minutes).
until mkdir /tmp/pc.lock 2>/dev/null; do [ $(( $(date +%s) - $(stat -c %Y /tmp/pc.lock 2>/dev/null || date +%s) )) -gt 240 ] && rmdir /tmp/pc.lock; sleep 1.5; done
touch /tmp/pc.hold; (for i in $(seq 1 27); do [ -e /tmp/pc.hold ] || exit; touch /tmp/pc.lock; sleep 20; done) >/dev/null 2>&1 &
echo "locked $(date +%T)"

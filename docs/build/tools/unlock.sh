#!/bin/bash
rm -f /tmp/pc.hold; rmdir /tmp/pc.lock 2>/dev/null; echo "unlocked $(date +%T)"

#!/bin/bash
rm -f /tmp/praj.keep; L=/tmp/pc.lock; [ "$(cat $L/owner 2>/dev/null)" = praj ] && { rm -f $L/owner; rmdir $L; }; echo "free again"

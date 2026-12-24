#!/bin/bash
# shot.sh scene out.png [WxH] [seconds of game time] [-- extra args for the game]
source /home/claude/tools/env.sh
S="$1"; O="$2"; R="${3:-960x540}"; SEC="${4:-1.0}"; shift; shift; [ $# -gt 0 ] && shift; [ $# -gt 0 ] && shift; [ "$1" = "--" ] && shift
case "$S" in res://*) ;; *) S="res://$S";; esac
mkdir -p "$(dirname "$O")"
flock -o /tmp/ascension-heavy.lock xvfb-run -a -s "-screen 0 ${R}x24" timeout ${T:-420} "$GODOT" --path "$GAME" --rendering-driver vulkan --audio-driver Dummy --resolution "$R" --fixed-fps 10 "$S" -- --shot "$O" --shot-time "$SEC" "$@" 2>&1 | grep -vE '^$|^Godot Engine|^Vulkan|audio|Dummy|XServer|xkb|backtrace|^ *\[[0-9]+\] ' | head -${LINES_MAX:-40}
ls -la "$O" 2>/dev/null | awk '{print $5, $9}'

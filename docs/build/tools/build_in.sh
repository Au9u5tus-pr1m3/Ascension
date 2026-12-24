#!/bin/bash
# runs inside the lock: compile when any source differs from what the last good compile STARTED with (dates alone miss a file saved while somebody else was compiling)
H=.godot/mono/temp/src.md5; now=$(find src Ascension.csproj -name '*.cs' -printf '%p %s %T@\n' -o -name '*.csproj' -printf '%p %s %T@\n' | sort | md5sum | cut -c1-32)
[ "$(cat $H 2>/dev/null)" = "$now" ] || rm -f .godot/mono/temp/obj/Debug/Ascension.dll
dotnet build Ascension.csproj -p:UseSharedCompilation=false -v q -clp:NoSummary > /tmp/build_$$.out 2>&1; r=$?; cat /tmp/build_$$.out; rm -f /tmp/build_$$.out
[ $r = 0 ] && echo "$now" > $H; exit $r

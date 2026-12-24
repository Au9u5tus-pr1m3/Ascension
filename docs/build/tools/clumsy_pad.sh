#!/bin/bash
# somebody with a controller who presses anything at any time, at every stage: clumsy_pad.sh "SEEDS" "STAGES" [SECONDS OF PLAY] [REAL SECONDS AT MOST]; what came of it is in /home/claude/xport/clumsy.txt
X=/home/claude/xport; : > $X/clumsy.txt; export L=0
for s in ${1:-1 2}; do for t in ${2:-FirstWalk Listen Plot Cruise AtGate Survey Recall Homeward Home Grove Free}; do
 bash /home/claude/tools/here.sh headless ${4:-170} --scene scenes/ark.tscn --stage $t --clumsy ${3:-150} --seed $s --caps 0 --pad 1 > /dev/null 2>&1; echo "== $t $s $(date +%H:%M:%S)" >> $X/clumsy.txt; grep -aE "clumsy|PROBLEM|xception" $X/run.log | cut -c1-900 | sort -u >> $X/clumsy.txt
done; done; echo ALL DONE >> $X/clumsy.txt

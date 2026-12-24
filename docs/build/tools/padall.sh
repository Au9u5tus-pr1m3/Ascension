#!/bin/bash
# every test with the made-up controller, without a picture, one after the other: padall.sh [name...]; what each said is in /home/claude/xport/pad_NAME.txt
X=/home/claude/xport; H=/home/claude/tools/here.sh; L=0; export L
one() { n=$1; s=$2; shift 2; bash $H headless $s "$@" > $X/pad_$n.out 2>&1; cp $X/run.log $X/pad_$n.log; grep -aE "PROBLEM|STUCK|FAIL|ALL PASS|PLAYED THROUGH|SHIP DONE|TOUR DONE|thumbs|RESULT|Home after|quality|xception" $X/pad_$n.log | cut -c1-230 > $X/pad_$n.txt; echo "$n done $(date +%H:%M:%S)" >> $X/pad_all.txt; }
: > $X/pad_all.txt; all=${*:-play survey lab mouse_survey mouse_lab tour eyes ship trip jobs}
for t in $all; do case $t in
 play) one play 420 --scene scenes/ark.tscn --stage Waking --play 1 --pad 1 --padname ps5 --caps 0 --speed 1 --max 400;;
 survey) one survey 300 --scene scenes/test_survey.tscn --hands 1 --pad 1 --padname ps5;;
 lab) one lab 200 --scene scenes/test_lab.tscn --hands 1 --pad 1;;
 mouse_survey) one mouse_survey 300 --scene scenes/test_survey.tscn --hands 1;;
 mouse_lab) one mouse_lab 200 --scene scenes/test_lab.tscn --hands 1;;
 tour) one tour 300 --padtour 1 --play 1 --pad 1 --caps 0 --max 280;;
 eyes) one eyes 560 --scene scenes/test_land.tscn --go 1 --eyes both --pad 1 --every 100;;
 ship) one ship 880 --scene scenes/test_survey_ship.tscn --stage Survey --pad 1 --padname ps5 --down 0;;
 trip) one trip 700 --scene scenes/test_land.tscn --trip 1 --stage Survey --at lab --pad 1 --finds 3 --every 100 --max 660;;
 jobs) one jobs 300 --scene scenes/ark.tscn --stage Cruise --play 1 --job all --pad 1 --padname ps5 --caps 0 --max 280;;
esac; done; echo "ALL DONE" >> $X/pad_all.txt

# Aster V  /  Motion sources

Nine cyclic actions and eight stair transitions use full-body performance data. The cycles also incorporate measured lower-limb profiles from two studies. Aster has different proportions from the performers. The exported poses combine those sources with authored animation, constraints and live terrain correction. No game animation files were used.

## Credits to keep with the character

Motion capture from the [Carnegie Mellon University Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/), funded by NSF EIA-0196217. BVH conversion by Bruce Hahne of cgspeed. The [una-dinosauria mirror](https://github.com/una-dinosauria/cmu-mocap) provided the files. The CMU terms allow inclusion in commercial products and prohibit direct resale of the motion data, including conversions. The project includes the adapted, skinned character and its animation, with the original recordings kept out of the distribution.

Lower-limb profiles adapted from the works below. Both figures are © The Authors 2023 under [Creative Commons Attribution 4.0 International](https://creativecommons.org/licenses/by/4.0/). Changes include digitisation, resampling, fitting to the character, adjusting contact timing and blending with performance capture. Retain these credits and identify any additional changes in redistributed adaptations.

- Ross M. Neuman and Nicholas P. Fey. [There are unique kinematics during locomotor transitions between level ground and stair ambulation that persist with increasing stair grade](https://doi.org/10.1038/s41598-023-34857-7). Scientific Reports 13, 8576 (2023). Figure 3, steady-state ascent and descent at 25°.
- Robert V. Schulte, Erik C. Prinsen, Leendert Schaake, Robert P. G. Paassen, Marijke Zondag, Eline S. van Staveren, Mannes Poel and Jaap H. Buurke. [Database of lower limb kinematics and electromyography during gait-related activities in able-bodied subjects](https://doi.org/10.1038/s41597-023-02341-6). Scientific Data 10, 461 (2023). Figure 6, level walk and ramp averages.

## What drives each movement

| Actions | Performance | Adjustments |
| --- | --- | --- |
| WalkSlow, Walk, WalkFast | [CMU 07, trial 01](https://github.com/una-dinosauria/cmu-mocap/blob/master/data/007/07_01.bvh) | One walking stride, retimed for each speed. The measured hips, chest, head, arms and legs drive the cycle with the Schulte walking profile. |
| StairsUp | [CMU 114, trial 07](https://github.com/una-dinosauria/cmu-mocap/blob/master/data/114/114_07.bvh) | The climbing segment supplies the lateral shift, rise and arm timing. Knee lift and push-off combine the recorded leg with the Neuman and Fey ascent profile. |
| StairsDown | Same recording, separate descending segment | The lowered foot reaches ahead as the supporting knee flexes. The descent profile helps turn a short flight with landings into a repeating step sequence. |
| GentleUp, GentleDown, SlopeUp, SlopeDown | CMU 07, trial 01 | Level performance blended with Schulte ramp profiles and fitted to the game grades. |
| Idle, LookAround, Run, TurnLeft, TurnRight | Authored animation | No performance recordings in these actions. |

## Four stair transitions

Each change of level uses its own continuous section of CMU 114, trial 07. Frame counts start at zero with the calibration pose. The middle strike is our estimated first or last change of level. The two strikes around it anchor the preceding and following footfalls.

| Action | Source frames | Before | Change | After | Recorded lead |
| --- | ---: | ---: | ---: | ---: | --- |
| UpEnter | 293–522 | 312 | 397 | 490 | Left |
| UpExit | 558–775 | 579 | 655 | 749 | Right |
| DownEnter | 881–1082 | 902 | 1000 | 1052 | Right |
| DownExit | 1178–1355 | 1196 | 1281 | 1333 | Right |

Each action has an _L and an _R version. One follows the recorded lead, the other mirrors the same performance. The four segments share one recording. We mapped these five time points onto a common footfall timeline, retaining the changing posture and timing around contact. The landing turn is reduced to leave heading under player control. Recorded pelvis, chest, neck and arm motion feed the upper body. Leg angles guide swing, the support knee and the pelvis. Foot paths are fitted to the game stairs and the new leg lengths. Both legs are solved again at runtime.

These actions contain 101 poses over 100 frame intervals at 60 fps. The change of level is near frame 49 in Blender. The mixer chooses the leading foot and matches the one-shot to stride phase and distance from the edge. At a normal pace only the middle of the transition receives full weight. The beginning and end blend into the adjacent cycles. The actions do not loop.

## Reproduction notes for the cycles

The BVH samples are approximately 120 Hz. Frame zero is the initial calibration pose. The walk uses frames 58–189. On the stairs, upper-body samples use 395–579 for ascent and 1051–1196 for descent. Right-leg samples use 311–490 and 1000–1145 respectively. The leg phase is aligned to each foot's contacts on the rig. Travel-relative orientations were reconstructed through forward kinematics. A cyclic filter bridges the start and end. Aster uses the changes in arm angles around a reference posture to leave space for his shoulders and hands.

The five CSVs in the MotionProfiles folder are approximate readings of group means from the two CC BY figures. They are provided for animation reference. Percent covers a same-foot stride. Joint values are sagittal degrees, positive in hip flexion, knee flexion and ankle dorsiflexion. Overlapping traces in the stair chart required estimating some samples between adjacent grades. Decimal places support interpolation and do not indicate laboratory precision.

Baked clips are in place at 60 Hz. Godot drives travel, controls approach speed, aligns steps and solves both legs again against the actual floor. Place the gallery and the portable scene on ordinary static colliders for evaluation. The separate Sculpt scene plays the original in-place actions under studio lighting. Use the playable scenes to evaluate ground contact.

## Helios preview adaptation

The supplied Aster V5 rig and animations are rendered with a revised shell, face, eyes, neck inlay and materials. Helios mixes the supplied clips with live stride matching, two-link contact correction, body steering, wall avoidance and reaching. The original data and motion credits above apply.

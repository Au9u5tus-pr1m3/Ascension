import os, sys, time, cv2
from esr import larger; from plates import *
JOB = [('anim_wide', range(0, 8)), ('anim_answer', range(0, 7)), ('move_sway', range(4)), ('anim_argument', range(0, 6)), ('anim_smile', range(0, 7)), ('anim_plea', range(3, 9)), ('anim_reach', range(9)), ('anim_leave', range(3, 9)),
       ('anim_turn', range(9)), ('anim_walk', range(9)), ('move_podium', range(4)), ('anim_band', range(9)), ('anim_lenses', range(9)), ('move_voice', range(4)), ('anim_queue', range(9)), ('anim_riot', range(9)), ('move_barricade', range(4)), ('anim_surge', range(2, 9)), ('move_streetfire', range(4)), ('anim_rush', range(9))]
for n, ks in JOB:
    p = None
    for i in ks:
        f = f'/home/claude/work/keys/{n}_{i}.png'
        if os.path.exists(f): continue
        p = p or poses(n); t = time.time(); a = p[i]; x = larger(a); w = 2208; h = round(w * a.shape[0] / a.shape[1]); x = cv2.resize(x, (w, h), interpolation=cv2.INTER_AREA) if x.shape[1] > w else x; cv2.imwrite(f, x, [16, 1]); print(n, i, x.shape, round(time.time() - t, 1), flush=True)
print('done')

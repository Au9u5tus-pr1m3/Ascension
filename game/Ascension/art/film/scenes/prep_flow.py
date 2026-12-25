"""For every pair of poses: where each point goes, at seven moments between them. keys/flow_NAME_I.npz"""
import os, sys, time, numpy as np
from rife import between; from plates import poses
JOB = [('anim_wide', range(0, 7)), ('anim_answer', range(0, 6)), ('move_sway', range(3)), ('anim_argument', range(0, 5)), ('anim_smile', range(0, 6)), ('anim_plea', range(3, 8)), ('anim_reach', range(8)), ('anim_leave', range(3, 8)),
       ('anim_turn', range(8)), ('move_podium', range(3)), ('anim_band', range(8)), ('anim_lenses', range(8)), ('move_voice', range(3)), ('anim_queue', range(8)), ('anim_riot', range(8)), ('move_barricade', range(3)), ('anim_surge', range(2, 8)), ('move_streetfire', range(3)), ('anim_rush', range(8))]
T = [1 / 8, 2 / 8, 3 / 8, 4 / 8, 5 / 8, 6 / 8, 7 / 8]
for n, ks in JOB:
    p = None
    for i in ks:
        f = f'/home/claude/work/keys/flow_{n}_{i}.npz'
        if os.path.exists(f): continue
        p = p or poses(n); t0 = time.time(); r = [between(p[i], p[i + 1], t) for t in T]; np.savez(f.replace('.npz', '.tmp.npz'), F=np.stack([x[0] for x in r]).astype(np.float16), G=np.stack([x[1] for x in r]).astype(np.float16), M=np.stack([x[2] for x in r]).astype(np.float16)); os.replace(f.replace('.npz', '.tmp.npz'), f); print(n, i, round(time.time() - t0, 1), flush=True)
print('done')

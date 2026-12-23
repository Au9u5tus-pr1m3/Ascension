"""
The deep wells outside the round windows of the outer junctions. From inside they show how thick the ship is: plates, frames and a line of small lamps, and space at the far end.
Without them those windows look straight past the ship's own bones and past the painted towers behind the other window.
z runs outboard from the outer face of the window (x 28.17 in the ship), y is the ship's own. well_fore: P1 and, mirrored, S1. well_aft: P3 and, mirrored, S3.
+x is aft for P1 and P3. On one side stands the next stop along the side path, so that wall stays straight; the other opens as soon as nothing behind it can be seen.
    $BPY art/mod_wells.py [fore] [aft]
"""
from parts_walk import *
from parts_walk import _head
import sys
# stations: how far out, then the inner faces: bow side, aft side, bottom, top
SHAPES = dict(fore=[(.02, -1.0, 1.0, .28, 2.28), (2.7, -1.80, 1.74, -.55, 3.0), (8.8, -7.4, 1.80, -3.2, 4.9)], aft=[(.02, -1.0, 1.0, .28, 2.28), (7.8, -1.80, 2.02, -1.5, 4.0), (14.8, -1.84, 9.6, -5.2, 6.6)])
for name in sys.argv[1:] or ('fore', 'aft'):
    S = SHAPES[name]; m = Walk('well_' + name, S[-1][0], 91 if name == 'fore' else 92); g = m.rng; W = Frame(m); P = lambda s: [np.array(q, float) for q in ((s[1], s[4], s[0]), (s[2], s[4], s[0]), (s[2], s[3], s[0]), (s[1], s[3], s[0]))]
    at = lambda z: tuple(float(np.interp(z, [s[0] for s in S], [s[k] for s in S])) if k else z for k in range(5))
    for a, b in zip(S, S[1:]):
        A, B = P(a), P(b); mid = (np.mean(A, 0) + np.mean(B, 0)) / 2; dz = b[0] - a[0]
        for i in range(4):
            j = (i + 1) % 4; wide = max(np.linalg.norm(A[j] - A[i]), np.linalg.norm(B[j] - B[i])); flare(m, A[i], A[j], B[i], B[j], max(1, round(wide / 1.7)), max(1, round(dz / 1.9)), ('hull', 'graphite', 'dark', 'hull_pale'), (.42, .30, .20, .08), mid)
    # frames all the way out, closer together near the glass
    z = .55; k = 0
    while z < S[-1][0] - .4:
        q = P(at(z)); c = np.mean(q, 0); big = k % 2 == 0; w_, h_ = (.16, .20) if big else (.09, .12)
        for i in range(4):
            a, b = q[i], q[(i + 1) % 4]; e = unit(b - a); n = unit(c - (a + b) / 2); m.add(strut(a - e * .02, b + e * .02, w_, h_, n, .015), 'graphite' if big else 'gun'); (m.add(strut(a + n * h_ * .52, b + n * h_ * .52, .03, .02, n, .005), 'gun') if big else None)
            if big: L_ = np.linalg.norm(b - a); [m.add(_head(.020), 'steel', a + e * t * L_ + n * (h_ / 2 + .004), R=look(n)) for t in np.linspace(.12, .88, max(2, int(L_ / .7)))]
        for i, j in ((0, 3), (1, 2)):                      # corner blocks
            pass
        z += .95 + .10 * k; k += 1
    # a line of lamps down each side, low, and two overhead
    for i, z in enumerate(np.arange(1.0, S[-1][0] - .8, 1.55)):
        s = at(z)
        for x, yaw, on in ((s[2] - .06, 90, i % 2 == 0), (s[1] + .06, -90, i % 2 == 1)):
            if on: glowblock(W, (x, s[3] + .50, z), yaw, .24, .070, .30); m.add(rbox(.30, .12, .30, .012, 1), 'graphite', (x + math.copysign(.18, yaw), s[3] + .50, z))
        if i % 3 == 1: glowblock(W, ((s[1] + s[2]) / 2, s[4] - .05, z), 0, .30, .060, .22); m.add(rbox(.36, .34, .07, .012, 1), 'graphite', ((s[1] + s[2]) / 2, s[4] + .06, z + .05))
    # pipes along the lower corners, clamped to the frames
    for x_, sx in ((1, 1), (2, -1)):
        for k, (r, mt) in enumerate(((.060, 'copper'), (.040, 'gun'), (.030, 'dark'))):
            pts = [np.array([at(z)[x_] + sx * (.20 + .13 * k), at(z)[3] + .16, z]) for z in [s[0] + .02 for s in S]]; pts[-1][2] -= .5; m.add(tube(pts, r, 12, .3), mt)
            for z in np.arange(1.5, S[-1][0] - 1, 1.9): q = np.array([at(z)[x_] + sx * (.20 + .13 * k), at(z)[3] + .16, z]); m.add(spin([(r, -.03), (r + .018, -.026), (r + .018, .026), (r, .03)], 12, 0), 'steel', q, R=look((0, 0, 1)))
    # the lip at the skin
    q = P(S[-1]); [m.add(strut(q[i], q[(i + 1) % 4], .34, .40, (0, 0, 1), .05), 'hull_pale') for i in range(4)]
    fine(m).save()

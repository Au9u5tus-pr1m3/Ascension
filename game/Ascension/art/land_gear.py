"""What he takes to the ground. python3 art/land_gear.py [lander] [mule] [scanner] [carrier]. Saved to assets/models/land.
lander: about 10 m, nose -Z, ramp +Z, origin on the ground under its middle, cabin floor at 1.15. Moving: mv_ramp (hinge), mv_toe (on the ramp), mv_leg1..4, mv_harness_l/r, mv_stick, mv_throttle, mv_dish. glass_canopy is the window.
mule: one of the team's field machines. mv_body, mv_eye, mv_drill, mv_leg1..6_a (0.62 long) and _b (0.86), each leg part along +Y from its joint."""
import sys
from ext_lib import *
WHAT = [a for a in sys.argv[1:] if not a.startswith('-')] or ['lander', 'mule', 'scanner', 'carrier', 'waylamp']
F = 1.15
def V3(*a): return np.array(a, float)
def inw(q, c): n = np.cross(q[2] - q[0], q[3] - q[1]); return q if n @ (np.asarray(c, float) - q.mean(0)) > 0 else q[::-1]
def outw(q, c): return inw(q, 2 * q.mean(0) - np.asarray(c, float))
def cell(a, b, c, d, u0, u1, v0, v1):
    """A piece of the four-cornered face a b c d (a-b along u, a-d along v)."""
    P = lambda u, v: (a + (b - a) * u) * (1 - v) + (d + (c - d) * u) * v; return np.array([P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)])

def scr(m, kind, at, rot, w, h, part=None):
    """A lit screen: one flat face, seen from its +z."""
    R = rotm(*rot); c = np.asarray(at, float); old = m.cur; m.part(part or 'scr_' + kind.split('_')[1], c); quads(m, kind, [[c + R @ V3(-w / 2, -h / 2, 0), c + R @ V3(w / 2, -h / 2, 0), c + R @ V3(w / 2, h / 2, 0), c + R @ V3(-w / 2, h / 2, 0)]]); m.cur = old
def lander():
    m = ModX('lander', 'land', 11, reach=.9, lift=.008); rng = m.rng
    IN = [(-1.10, 0), (1.10, 0), (1.27, .34), (1.22, 1.46), (.76, 2.14), (-.76, 2.14), (-1.22, 1.46), (-1.27, .34)]; IP = lambda i, z: V3(IN[i % 8][0], F + IN[i % 8][1], z); mid = lambda z: V3(0, F + 1.05, z)
    # ---------------- the cabin, from inside
    zs = np.linspace(-2.25, 3.05, 7); skin = np.array([[IP(i, z) + (IP(i, z) - mid(z)) * .035 for i in range(8)] for z in zs]); S = loft(skin, ends=(False, False)); S = Piece(S.V, S.T[:, ::-1], -S.N, S.W, S.U); m.add(S, 'dark')
    for k, (a, b) in enumerate(zip(zs, zs[1:])):
        for i in (1, 2, 3, 4, 5, 6, 7):
            q = np.array([IP(i, a + .012), IP(i, b - .012), IP(i + 1, b - .012), IP(i + 1, a + .012)]); wall = i in (2, 6); n = 3 if wall else 1
            for j in range(n):
                c = inw(cell(q[0], q[1], q[2], q[3], .0, 1., j / n + .012, (j + 1) / n - .012), mid((a + b) / 2)); mt = {1: 'graphite', 7: 'graphite', 4: 'fibre', 3: 'hull_pale', 5: 'hull_pale'}.get(i, 'pale' if j == 1 else 'graphite' if j == 0 else 'fibre'); many(m, mt, c[None], .028, .012, .02)
                if wall and j == 2: cc = c.mean(0); many(m, 'leather', (cc + (c - cc) * [.9, .8, .92])[None], .055, .028, .0)
        if k: P = [IP(i, a) + (mid(a) - IP(i, a)) * .012 for i in (1, 2, 3, 4, 5, 6, 7, 8)]; m.add(rail(P, .075, .055, .012, 0), 'steel'); m.bolts([IP(i, a) + (mid(a) - IP(i, a)) * .05 for i in (2, 3, 6, 7)], (0, 1, 0), .012, .008)
    # floor: ribbed plates with a worn middle way and lamps along the edges
    for a, b in zip(np.linspace(-2.9, 3.05, 10), np.linspace(-2.9, 3.05, 10)[1:]):
        m.add(rbox(1.16, .05, b - a - .012, .010, 1), 'deck_rib', (0, F - .025, (a + b) / 2)); [m.add(rbox(.46, .04, b - a - .012, .010, 1), 'deck', (s * .83, F - .022, (a + b) / 2)) for s in (-1, 1)]
    for s in (-1, 1):
        m.add(rail([(s * 1.075, F + .03, -2.1), (s * 1.075, F + .03, 3.0)], .05, .05, .01, 0), 'graphite'); m.part('glow_floor', (0, F, 0)); m.add(rbox(.012, .018, 4.9, .003, 1), 'glow_lamp', (s * 1.045, F + .035, .45)); m.body()
        m.add(rail([(s * .52, F + 2.115, -1.5), (s * .52, F + 2.115, 2.9)], .10, .03, .008, 0), 'graphite'); m.part('glow_top', (0, F, 0)); m.add(rbox(.05, .012, 3.9, .003, 1), 'glow_lamp', (s * .52, F + 2.094, .7)); m.body()
        m.add(tube([(s * .98, F + 1.86, -1.6), (s * .98, F + 1.86, 2.7)], .021, 14, 0), 'brass'); [m.add(rail([(s * 1.05, F + 1.96, z), (s * .98, F + 1.86, z)], .03, .03, .006, 0), 'steel') for z in np.linspace(-1.5, 2.6, 6)]
        for y, r, mt in ((.20, .030, 'copper'), (.26, .022, 'steel'), (.115, .026, 'graphite')): m.add(tube([(s * 1.20, F + y, z) for z in (-2.1, .3, 2.9)], r, 12, 0), mt)
    # the rack: six carriers stand here on the way home
    for i in range(6): z = .15 + (i % 3) * .62; y = F + (.62 if i < 3 else 1.16); c = V3(-1.06, y, z); m.add(lathe([(.075, 0), (.105, 0), (.105, .035), (.075, .035)], 28, .004), 'steel', c); m.add(lathe([(.075, 0), (.10, 0), (.10, .02), (.075, .02)], 28, .003), 'brass', c + [0, .36, 0]); m.add(rail([c + [-.13, .02, 0], c + [-.13, .40, 0]], .07, .05, .01, 0), 'graphite'); [m.add(rail([c + [-.13, h, 0], c + [-.085, h, 0]], .05, .025, .006, 0), 'steel') for h in (.02, .37)]; m.mark(f'slot_{i + 1}', c + [0, .035, 0]); m.part(f'glow_slot_{i + 1}', c); m.add(rbox(.012, .05, .012, .003, 1), 'glow_amber', c + [-.09, .19, .055]); m.body()
    m.add(rbox(.16, .05, 1.98, .012, 2), 'graphite', (-1.13, F + .56, .77)); m.add(rbox(.16, .05, 1.98, .012, 2), 'graphite', (-1.13, F + 1.10, .77))
    # the other wall: a folding bench, a locker, a spare lamp and a coil of line
    m.add(rbox(.40, .06, 1.5, .022, 2), 'leather', (1.02, F + .50, 1.35)); m.add(rbox(.42, .035, 1.54, .01, 2), 'graphite', (1.03, F + .455, 1.35)); [m.piston((1.20, F + .16, z), (.92, F + .44, z), .022) for z in (.75, 1.95)]
    m.add(rbox(.20, .62, .66, .025, 2), 'pale', (1.12, F + 1.02, 0)); m.panel(.52, .46, (1.015, F + 1.02, 0), rot=(0, -90, 0), t=.02, amber=.5); m.add(coil(.13, .014, 5, .026, 8), 'amber', (1.10, F + 1.05, .62), rot=(0, 0, 90)); m.add(lathe([(.03, 0), (.05, .01), (.05, .13), (.065, .15), (.065, .19), (0, .19)], 20, .004), 'graphite', (1.09, F + 1.40, 1.9), rot=(70, 0, 0))
    # stern frame, with the amber line round the way out
    P = [IP(i, 3.03) + (mid(3.03) - IP(i, 3.03)) * .02 for i in (1, 2, 3, 4, 5, 6, 7, 8)]; m.add(rail(P, .16, .12, .025, 0), 'graphite'); m.part('glow_door', mid(3.0)); m.add(tube([p + (mid(3.03) - p) * .055 - [0, 0, .07] for p in P[1:-1]], .007, 8, 0), 'glow_amber'); m.body(); m.add(rbox(2.2, .06, .22, .012, 2), 'steel', (0, F - .03, 3.10))
    # the wall round the way out: the hole in it is exactly the ramp, so nothing shows past the ramp when it is up
    hw, ht = .985, 2.20; rect = [(hw, .0), (hw, .34), (hw, 1.46), (hw, ht), (-hw, ht), (-hw, 1.46), (-hw, .34), (-hw, .0)]; edge = [IP(i, 3.06) for i in (1, 2, 3, 4, 5, 6, 7, 8)]
    for i in range(7):
        a, b = edge[i] + (edge[i] - mid(3.06)) * .10, edge[i + 1] + (edge[i + 1] - mid(3.06)) * .10; c, d = V3(rect[i + 1][0], F + rect[i + 1][1], 3.06), V3(rect[i][0], F + rect[i][1], 3.06); q = np.array([a, b, c, d])
        if np.linalg.norm(np.cross(q[2] - q[0], q[3] - q[1])) < 1e-3: continue
        many(m, 'graphite', inw(q, mid(0))[None], .03, .010, .03); many(m, 'graphite', outw(q, mid(0))[None], .03, .010, .03)
    m.add(rail([(hw, F - .02, 3.06), (hw, F + ht, 3.06), (-hw, F + ht, 3.06), (-hw, F - .02, 3.06)], .07, .11, .014, 0), 'steel')
    # ---------------- the window: three rings and a chin
    A = [(1.27, .50, -2.25), (1.20, 1.46, -2.25), (.76, 2.14, -2.25)]; B = [(1.20, .34, -3.25), (1.08, 1.30, -3.25), (.66, 1.86, -3.25)]; C = [(.90, .10, -4.15), (.80, .82, -4.12), (.50, 1.22, -4.05)]; D = [(.80, -.22, -3.80), (1.02, .0, -3.0)]
    up = lambda p: V3(p[0], p[1] + F, p[2]); mr = lambda p: V3(-p[0], p[1] + F, p[2]); core = V3(0, F + .9, -2.6); G = []
    ring = lambda R: [up(R[0]), up(R[1]), up(R[2]), mr(R[2]), mr(R[1]), mr(R[0])]; ra, rb, rc = ring(A), ring(B), ring(C)
    for r0, r1 in ((ra, rb), (rb, rc)): G += [[r0[i], r1[i], r1[i + 1], r0[i + 1]] for i in range(5)]
    G += [[rc[1], rc[0], rc[5], rc[4]], [rc[2], rc[1], rc[4], rc[3]], [rc[0], up(D[0]), mr(D[0]), rc[5]], [up(D[0]), up(D[1]), mr(D[1]), mr(D[0])], [rb[0], up(D[1]), up(D[0]), rc[0]], [mr(D[1]), rb[5], rc[5], mr(D[0])]]
    G = [outw(np.array(q), core) for q in G]; m.part('glass_canopy', (0, F, -3)); quads(m, 'glass', [q.mean(0) + (q - q.mean(0)) * .985 for q in G]); m.body()
    bars = [ra, rb, rc, [up(D[1]), up(D[0]), mr(D[0]), mr(D[1])], [rc[5], rc[0]], [rb[5], mr(D[1])], [rb[0], up(D[1])], [mr(D[1]), up(D[1])], [rc[0], up(D[0])], [rc[5], mr(D[0])], [rc[1], rc[4]]] + [[ra[i], rb[i], rc[i]] for i in range(6)]
    for i, b in enumerate(bars): w = .10 if i in (0, 1) else .062; m.add(rail(b, w, w * .9, .012, 0), 'graphite'); m.add(rail([p + (core - p) * .02 for p in b], w * .5, w * .5, .008, 0), 'steel')
    for r in (ra, rb, rc): m.bolts([p + (core - p) * .055 for p in r], (0, 1, 0), .010, .008, 'brass')
    # sills between the cabin floor and the glass
    for s in (-1, 1): e = lambda p: V3(p[0] * s, p[1] + F, p[2]); q = inw(np.array([V3(s * 1.10, F, -2.25), V3(s * 1.02, F, -3.0), e(B[0]), e(A[0])]), core); many(m, 'graphite', q[None], .03, .014, .05)
    # low bar of instruments, below the sight line
    m.add(rail([(-.98, F + .16, -2.72), (-.55, F + .33, -2.96), (.55, F + .33, -2.96), (.98, F + .16, -2.72)], .30, .10, .03, .12, 5), 'graphite'); [m.add(plate(w, .16, .02, .02, .005), 'dark', (x, F + .385, -2.90), rot=(-62, 0, 0)) for x, w in ((-.36, .30), (0, .34), (.36, .30))]; [scr(m, k, V3(x, F + .385, -2.90) + rotm(-62, 0, 0) @ V3(0, 0, .0135), (-62, 0, 0), w, .125) for x, w, k in ((-.36, .26, 'scr_level'), (0, .30, 'scr_orbit'), (.36, .26, 'scr_bars'))]
    # ---------------- his seat
    z = -1.75; sy = F + .46; m.add(rail([(0, F + .01, z + .5), (0, F + .01, z - .75)], .30, .05, .014, 0), 'steel'); m.add(lathe([(.20, 0), (.24, .02), (.22, .10), (.12, .16), (.11, .32), (.20, .36), (0, .36)], 32, .012), 'graphite', (0, F + .03, z))
    m.add(prism([(-.31, -.30), (.31, -.30), (.34, .18), (.24, .30), (-.24, .30), (-.34, .18)], .09, .03, 3), 'pale', (0, sy - .085, z), rot=(90, 0, 0)); m.add(rbox(.50, .10, .30, .045, 4), 'leather', (0, sy - .035, z - .13), rot=(4, 0, 0)); m.add(rbox(.50, .09, .24, .042, 4), 'leather', (0, sy - .04, z + .13)); [m.add(rbox(.09, .15, .52, .04, 3), 'leather', (s * .27, sy, z)) for s in (-1, 1)]
    Rb = (14, 0, 0); hb = V3(0, sy, z + .27); bk = rotm(*Rb); put = lambda x, y, d: hb + bk @ V3(x, y, d); m.add(prism([(-.30, 0), (.30, 0), (.36, .45), (.30, .78), (.16, .98), (-.16, .98), (-.30, .78), (-.36, .45)], .08, .03, 3), 'pale', put(0, 0, .055), rot=Rb)
    for y0, y1, w in ((.05, .29, .46), (.31, .55, .50), (.57, .76, .44)): m.add(rbox(w, y1 - y0 - .012, .085, .036, 4), 'leather', put(0, (y0 + y1) / 2, -.02), rot=Rb)
    m.add(rbox(.27, .17, .09, .04, 4), 'leather', put(0, .89, -.03), rot=Rb); [m.add(rbox(.075, .50, .13, .032, 3), 'leather', put(s * .285, .36, -.04), rot=Rb) for s in (-1, 1)]; [m.add(rail([put(s * .2, .1, .12), put(s * .2, .9, .11)], .05, .04, .01, 0), 'steel') for s in (-1, 1)]
    for s, n in ((-1, 'l'), (1, 'r')):
        h = put(s * .17, .80, .02); m.part('mv_harness_' + n, h); m.add(sweep(np.array([(-.030, -.012), (.030, -.012), (.030, .012), (-.030, .012)]), fillet([h, h + bk @ V3(0, .03, -.12), h + bk @ V3(-s * .02, -.22, -.24), h + bk @ V3(-s * .09, -.50, -.25)], .09, 6)[0]), 'cloth'); m.add(rbox(.075, .06, .03, .010, 2), 'amber', h + bk @ V3(-s * .09, -.51, -.25), rot=Rb); m.add(lathe([(0, -.03), (.035, -.03), (.035, .03), (0, .03)], 18, .006), 'steel', h, rot=(0, 0, 90)); m.body()
        # arms with what his hands need
        a = V3(s * .47, sy + .17, z - .10); m.add(rail([(s * .40, sy - .10, z + .16), a + [0, -.04, .18], a + [0, -.03, -.20]], .07, .055, .014, .08, 4), 'graphite'); m.add(rbox(.11, .05, .34, .022, 3), 'leather', a + [0, .015, .05]); m.add(plate(.19, .13, .025, .02, .006), 'graphite', a + [s * .06, .05, -.24], rot=(-50, 0, 0)); scr(m, 'scr_dial' if s < 0 else 'scr_wave', a + V3(s * .06, .05, -.24) + rotm(-50, 0, 0) @ V3(0, 0, .0165), (-50, 0, 0), .15, .09)
        k = 'mv_throttle' if s < 0 else 'mv_stick'; m.part(k, a + [-s * .01, .02, -.17]); m.add(lathe([(.030, 0), (.022, .012), (.013, .03), (.013, .07), (.022, .085), (.026, .11), (.024, .14), (.012, .152), (0, .154)], 20, .004), 'rubber' if s > 0 else 'graphite', a + [-s * .01, .02, -.17]); m.add(lathe([(.027, .100), (.029, .102), (.029, .108), (.027, .11)], 20, 0), 'amber', a + [-s * .01, .02, -.17]); m.body()
    m.mark('seat', (0, sy, z)); m.mark('view_seat', (0, sy + .79, z - .09))
    # ---------------- the hull, from outside
    W = lambda z: spline([(-4.35, .72), (-3.6, 1.22), (-2.5, 1.62), (-.5, 1.80), (1.4, 1.80), (2.8, 1.66), (3.22, 1.58)], z); T = lambda z: spline([(-2.6, 2.42), (-1.6, 2.62), (0, 2.72), (1.8, 2.66), (3.22, 2.42)], z); L = lambda z: spline([(-4.35, -.20), (-3.8, -.42), (-2.6, -.56), (0, -.62), (2.0, -.56), (3.22, -.34)], z)
    SEC = [(-.46, 'L'), (.46, 'L'), (.86, -.12), (1.0, .55), (.97, 1.45), (.62, 'T'), (.22, 'TT'), (-.22, 'TT'), (-.62, 'T'), (-.97, 1.45), (-1.0, .55), (-.86, -.12)]
    def pt(i, z):
        x, y = SEC[i % 12]; w = float(W(z)); t = float(T(max(z, -2.6))); l = float(L(z)); y = l if y == 'L' else t if y == 'T' else t + .13 if y == 'TT' else (y if y > 0 else l * .35); return V3(x * w, F + y, z)
    st = [-4.30, -3.72, -3.05, -2.42, -1.70, -.95, -.15, .70, 1.55, 2.35, 3.16]; cc = lambda z: V3(0, F + 1.0, z)
    keep = lambda i, a: not (a < -2.5 and 3 <= i <= 9)          # the glass is there
    inner = np.array([[cc(z) + (pt(i, z) - cc(z)) * [.965, .965, 1] for i in range(12)] for z in np.linspace(-2.42, 3.14, 12)]); S = loft(inner, ends=(False, False)); m.add(S, 'dark'); S = np.array([[cc(z) + (pt(i, z) - cc(z)) * [.965, .965, 1] for i in (9, 10, 11, 0, 1, 2, 3)] for z in np.linspace(-4.28, -2.42, 6)])
    for a, b in zip(st, st[1:]):
        for i in range(12):
            if not keep(i, a): continue
            belly = i in (0, 11, 1); n = 3 if belly and i == 0 else 2 if i in (2, 3, 9, 8) else 1; q = np.array([pt(i, a + .01), pt(i, b - .01), pt(i + 1, b - .01), pt(i + 1, a + .01)])
            for j in range(n):
                c = outw(cell(q[0], q[1], q[2], q[3], 0, 1, j / n + .010, (j + 1) / n - .010), cc((a + b) / 2)); mt = 'dark' if belly else 'graphite' if (i in (2, 10) or rng.random() < .16) else 'hull_pale'; many(m, mt, c[None], .05, .018, .04); nn = unit(np.cross(c[2] - c[0], c[3] - c[1])); q2 = c.mean(0)
                if not belly and rng.random() < .42: many(m, mt, (q2 + (c - q2) * [.70, .70, .74] + nn * .048)[None], .016, .008, .006)
                if i in (3, 9) and j == 1 and -.2 < a < .75: many(m, 'amber', (q2 + (c - q2) * [1, .12, .82] + nn * .05 - [0, .10, 0])[None], .005, .003, .006)
    for s in (2, 3, 4, 9, 10, 11):
        z = [q for q in np.linspace(-2.45 if s in (4, 9) else -4.2, 3.12, 14)]; m.add(rail([pt(s, q) + unit((pt(s, q) - cc(q)) * [1, 1, 0]) * .035 for q in z], .10 if s in (3, 10) else .06, .07, .018, 0), 'graphite' if s in (3, 10) else 'steel')
    for z in (-2.44, -.95, .70, 2.35, 3.14): P = [pt(i, z) + unit((pt(i, z) - cc(z)) * [1, 1, 0]) * .035 for i in range(1, 13)]; m.add(rail(P, .13 if z in (-2.44, 3.14) else .085, .075, .02, .05, 2), 'graphite' if z in (-2.44, 3.14) else 'steel')
    m.add(rail([pt(i, -4.30) for i in (10, 11, 0, 1, 2, 3)], .12, .12, .03, .05, 2), 'graphite'); q = outw(np.array([pt(11, -4.3), pt(0, -4.3), pt(1, -4.3), pt(2, -4.3)]), cc(-3)); many(m, 'dark', q[None], .05, .02, .1)
    # stern face round the way out
    for i in range(12):
        a, b = pt(i, 3.16), pt(i + 1, 3.16); ia = cc(3.16) + (a - cc(3.16)) * [.62, .74, 1]; ib = cc(3.16) + (b - cc(3.16)) * [.62, .74, 1]
        if i == 0: continue
        many(m, 'graphite' if i % 2 else 'hull_pale', outw(np.array([a, b, ib, ia]), cc(0))[None], .05, .018, .08)
    # radiators, hatch, tanks and small things along the back
    for s in (-1, 1):
        for k in range(7): m.add(rbox(.02, .20, 1.5, .006, 1), 'dark', (s * (.52 + .085 * k), F + 2.78 - .035 * k * .9, .55), rot=(0, 0, s * -12))
        m.add(rbox(.72, .05, 1.62, .015, 1), 'graphite', (s * .78, F + 2.65, .55), rot=(0, 0, s * -14)); m.add(lathe([(0, -.95), (.13, -.92), (.19, -.78), (.19, .78), (.13, .92), (0, .95)], 26, .015), 'foil', (s * 1.50, F + 2.02, 2.0), rot=(90, 0, 0)); [m.add(band(.20, .025, .05, 28, .005), 'steel', (s * 1.50, F + 2.02, 2.0 + q), rot=(90, 0, 0)) for q in (-.5, .5)]
        m.pipe([(s * 1.50, F + 2.02, .98), (s * 1.45, F + 2.10, .7), (s * 1.10, F + 2.42, .5)], .032, 'brass', .1, 1); m.pipe([(s * 1.84, F + .30, -2.0), (s * 1.92, F + .30, -.6), (s * 1.92, F + .30, 2.6)], .038, 'steel', .1, 3); m.pipe([(s * 1.80, F + .18, -2.0), (s * 1.88, F + .18, -.6), (s * 1.88, F + .18, 2.6)], .026, 'copper', .1, 3)
    P = [(rng.uniform(-.34, .34), F + 2.86, z) for z in (-1.9, -1.35, 1.75, 2.3, 2.75)]; dress_up(m, P, np.repeat(np.eye(3)[1][None], len(P), 0), (0, 0, 1), ['hatch', 'vent', 'box', 'valve', 'fins'], (.22, .32)); m.part('mv_dish', (.30, F + 2.80, 1.45)); [m.add(p, k, (.30, F + 2.80, 1.45), scale=.42) for p, k in fittings()['dish']]; m.body(); m.add(lathe([(.02, 0), (.014, .5), (.006, 1.5), (0, 1.52)], 8, 0), 'steel', (-.34, F + 2.84, 1.9)); m.add(lathe([(.014, 0), (.005, 1.0), (0, 1.02)], 8, 0), 'steel', (-.42, F + 2.84, 2.02))
    # four engines that stand on short arms and point at the ground
    n = 0
    for s in (-1, 1):
        for z, r in ((-1.55, .46), (1.55, .54)):
            n += 1; c = V3(s * 2.72, F + 1.30, z); arm = prism([(-.52, -.12), (.52, -.12), (.60, .04), (.36, .20), (-.36, .20), (-.60, .04)], .90, .035, 2); m.add(arm, 'hull_pale', V3(s * 2.05, F + 1.32, z), rot=(0, 90, s * 4)); m.add(prism([(-.40, .0), (.40, .0), (.28, .07), (-.28, .07)], .62, .02, 1), 'graphite', V3(s * 2.05, F + 1.52, z), rot=(0, 90, s * 4)); [m.add(tube([(s * 1.75, F + 1.12, z + q), (s * 2.35, F + 1.10, z + q)], .05, 12, 0), 'steel') for q in (-.28, .28)]
            m.add(lathe([(r * .62, -.74), (r * .96, -.66), (r * 1.04, -.40), (r * 1.06, .22), (r * .98, .50), (r * .80, .66), (r * .52, .72), (0, .74)], 44, .03), 'hull_pale', c); m.add(lathe([(r * 1.07, -.30), (r * 1.13, -.27), (r * 1.13, -.10), (r * 1.07, -.07)], 44, .01), 'graphite', c); m.add(lathe([(r * 1.075, .06), (r * 1.09, .07), (r * 1.09, .15), (r * 1.075, .16)], 44, 0), 'amber' if z < 0 else 'brass', c)
            m.add(lathe([(0, -.42), (r * .30, -.44), (r * .55, -.60), (r * .74, -.98), (r * .82, -.96), (r * .72, -.62)], 44, .010), 'gun', c); [m.add(lathe([(r * q, -.70 - .1 * k), (r * (q + .06), -.69 - .1 * k), (r * (q + .06), -.66 - .1 * k), (r * q, -.65 - .1 * k)], 44, 0), 'copper', c) for k, q in ((0, .64), (1, .70), (2, .755))]
            for k in range(10): a = k / 10 * tau + .1; d = V3(math.cos(a), 0, math.sin(a)); m.add(rail([c + d * r * 1.05 + [0, -.45, 0], c + d * r * .97 + [0, -.72, 0]], .045, .035, .008, 0), 'graphite')
            m.part(f'glow_pod_{n}', c + [0, -.5, 0]); m.add(lathe([(0, -.52), (r * .52, -.60)], 36, 0), 'glow_blue', c); m.body(); m.mark(f'engine_{n}', c + [0, -1.0, 0], (0, 0, 0), r=r); [m.add(rbox(.04, .16, .5, .01, 1), 'dark', c + [s * r * 1.03, .28, q]) for q in (0,)]
    # legs
    for i, (s, z) in enumerate(((-1, -2.55), (1, -2.55), (-1, 2.45), (1, 2.45))):
        h = V3(s * 1.30, F - .20, z); p = f'mv_leg{i + 1}'; m.part(p, h); f = V3(s * 2.25, .10, z + (-.30 if z < 0 else .30)); m.add(lathe([(0, -.18), (.14, -.18), (.17, -.13), (.17, .13), (.14, .18), (0, .18)], 26, .012), 'graphite', h, rot=(90, 0, 0)); m.piston(h, f + [0, .10, 0], .10, .56, 'steel', 'hull_pale', p); m.piston(h + [-s * .10, .06, .30 if z < 0 else -.30], h + (f - h) * .66, .05, .5, 'steel', 'graphite', p); m.piston(h + [s * .42, .42, 0], h + (f - h) * .52, .045, .5, 'steel', 'graphite', p)
        m.add(lathe([(0, -.10), (.30, -.10), (.37, -.06), (.37, -.02), (.22, .05), (.12, .12), (0, .14)], 32, .012), 'graphite', f); [m.add(rbox(.05, .035, .20, .01, 1), 'steel', f + [math.cos(a) * .30, -.055, math.sin(a) * .30], rot=(0, -math.degrees(a) + 90, 0)) for a in np.linspace(0, tau, 6, endpoint=False)]; m.body()
    # ramp and toe: hinge on the sill, treads across, side rails, an amber edge
    hg = V3(0, F - .04, 3.15); L1, L2 = 2.22, 1.33; m.part('mv_ramp', hg)
    def slab(z0, z1, w0, w1, t):
        m.add(prism([(-w0 / 2, 0), (w0 / 2, 0), (w1 / 2, z1 - z0), (-w1 / 2, z1 - z0)], .07, .018, 2), 'graphite', (0, hg[1] - .035, z0), rot=(90, 0, 0)); n = int((z1 - z0) / .145)
        for k in range(n): z = z0 + (k + .5) / n * (z1 - z0); w = w0 + (w1 - w0) * (k + .5) / n; m.add(rbox(w - .22, .022, .045, .007, 1), 'deck_rib', (0, hg[1] + .008, z)); 
        for s in (-1, 1): m.add(rail([(s * (w0 / 2 - .03), hg[1] + .012, z0 + .03), (s * (w1 / 2 - .03), hg[1] + .012, z1 - .03)], .06, .07, .012, 0), 'steel'); m.add(rail([(s * (w0 / 2 - .085), hg[1] + .02, z0 + .08), (s * (w1 / 2 - .085), hg[1] + .02, z1 - .08)], .022, .02, .004, 0), 'amber'); m.add(rail([(s * w0 * .26, hg[1] - .09, z0 + .1), (s * w1 * .26, hg[1] - .09, z1 - .1)], .09, .08, .015, 0), 'dark')
    slab(3.15, 3.15 + L1, 1.96, 1.92, 0); m.add(lathe([(.055, -.98), (.055, .98)], 20, 0), 'steel', hg, rot=(0, 0, 90)); m.part('mv_toe', hg + [0, 0, L1], parent='mv_ramp'); slab(3.15 + L1 + .012, 3.15 + L1 + L2, 1.90, 1.70, 0); m.add(lathe([(.045, -.92), (.045, .92)], 20, 0), 'steel', hg + [0, 0, L1], rot=(0, 0, 90)); m.body(); [m.piston((s * 1.06, F + .62, 2.96), (s * 1.06, F + .02, 3.10), .035) for s in (-1, 1)]
    m.mark('ramp', hg); m.save()

def mule():
    m = ModX('mule', 'land', 5, reach=.35, lift=.004); O = V3(0, 0, 0); m.part('mv_body', O)
    # a low hull with a rack on its back: the big brother of the ship's crawlers
    sec = lambda w, h, **k: osec(w, h, .34, .30, .10, 3, .06); m.add(limb(1.44, [(0, .52), (.25, .74), (.7, .80), (1.2, .70), (1.44, .50)], [(0, .26), (.3, .36), (.9, .38), (1.44, .24)], sec, y=[(0, .0), (.7, .02), (1.44, .0)], b0=.05, b1=.05, z0=.72), 'graphite')
    for z0, z1, w, mt in ((-.66, -.26, .70, 'hull_pale'), (-.22, .22, .76, 'hull_pale'), (.26, .62, .70, 'graphite')): m.add(prism([(-w / 2, 0), (w / 2, 0), (w / 2 - .10, .08), (-w / 2 + .10, .08)], z1 - z0, .022, 2), mt, (0, .155, (z0 + z1) / 2)); m.bolts([(x, .235, z) for x in (-w / 2 + .15, w / 2 - .15) for z in (z0 + .06, z1 - .06)], (0, 1, 0), .012, .008)
    for s in (-1, 1): m.add(prism([(-.60, -.10), (.60, -.10), (.68, 0), (.52, .11), (-.52, .11), (-.68, 0)], .05, .016, 2), 'hull_pale', (s * .405, .02, 0), rot=(0, 90, s * 8)); m.add(prism([(-.42, -.018), (.42, -.018), (.42, .018), (-.42, .018)], .055, .004, 1), 'amber', (s * .408, .055, 0), rot=(0, 90, s * 8)); m.pipe([(s * .33, -.13, -.55), (s * .37, -.13, 0), (s * .33, -.13, .55)], .018, 'copper', .05, 3)
    # rack for what it is handed, with room for six
    for i in range(6): c = V3(-.17 + .34 * (i % 2), .235, -.26 + (i // 2) * .30); m.add(lathe([(.076, 0), (.104, 0), (.104, .05), (.076, .05)], 26, .004), 'steel', c); m.add(rbox(.02, .02, .02, .004, 1), 'glow_amber', c + [0, .03, .11]); m.mark(f'slot_{i + 1}', c + [0, .02, 0])
    for s in (-1, 1): m.add(tube([(s * .33, .22, -.46), (s * .35, .42, -.44), (s * .35, .42, .46), (s * .33, .22, .48)], .016, 12, .07), 'steel')
    m.add(lathe([(.016, 0), (.010, .5), (.004, 1.05), (0, 1.06)], 8, 0), 'steel', (.24, .2, .62)); m.add(rbox(.20, .16, .16, .025, 2), 'graphite', (-.12, .23, .62)); m.vent(.14, .08, (-.12, .24, .705), rot=(0, 0, 0), n=3)
    # drill housing underneath
    m.add(lathe([(.09, -.34), (.15, -.32), (.17, -.24), (.17, -.12), (0, -.10)], 32, .012), 'graphite', O); m.add(lathe([(.152, -.30), (.162, -.29), (.162, -.265), (.152, -.255)], 32, 0), 'brass', O)
    for i in range(6): s = -1 if i % 2 == 0 else 1; h = V3(s * .40, -.02, (i // 2 - 1) * .46); m.add(lathe([(0, -.11), (.085, -.11), (.10, -.07), (.10, .07), (.085, .11), (0, .11)], 24, .010), 'graphite', h, rot=(90, 0, 0)); m.add(lathe([(.045, -.125), (.045, .125)], 16, 0), 'steel', h, rot=(90, 0, 0))
    m.part('mv_drill', (0, -.12, 0), parent='mv_body'); m.add(lathe([(.055, .1), (.055, -.40), (.02, -.44)], 20, 0), 'steel', (0, -.12, 0)); a = np.linspace(0, tau * 5, 110); m.add(sweep([(-.028, -.007), (.028, -.007), (.028, .007), (-.028, .007)], np.stack([np.cos(a) * .062, -.16 - a / a[-1] * .36, np.sin(a) * .062], 1)), 'gun'); m.add(lathe([(.05, -.42), (.075, -.45), (.05, -.56), (0, -.62)], 16, 0), 'gun', (0, -.10, 0))
    e = V3(0, .16, -.70); m.part('mv_eye', e, parent='mv_body'); m.add(prism(octo(.40, .20, .055), .24, .024, 2), 'hull_pale', e + [0, .06, -.06]); m.add(prism(octo(.34, .15, .04), .05, .012, 2), 'dark', e + [0, .06, -.185]); m.add(rbox(.44, .03, .20, .01, 2), 'graphite', e + [0, .165, -.09])
    for x, r in ((-.085, .052), (.07, .036), (.13, .022)): m.add(lathe([(r * .82, 0), (r * 1.12, 0), (r * 1.12, .028), (r * .82, .034)], 26, .004), 'steel', e + [x, .06, -.205], rot=(-90, 0, 0)); m.part('glow_eye' + str(int(r * 1000)), e, parent='mv_eye'); m.add(lathe([(r * .80, .010), (r * .3, .022), (0, .024)], 24, 0), 'glow_amber', e + [x, .06, -.205], rot=(-90, 0, 0)); m.part('mv_eye')
    for i in range(6):
        p = m.part(f'mv_leg{i + 1}_a', O); m.add(limb(.62, [(0, .10), (.12, .125), (.5, .095), (.62, .075)], [(0, .12), (.15, .15), (.5, .10), (.62, .08)], osec, b0=.02, b1=.02), 'graphite', O, rot=(90, 0, 0)); m.add(prism([(-.045, .10), (.045, .10), (.055, .30), (.036, .50), (-.036, .50), (-.055, .30)], .03, .010, 2), 'hull_pale', (0, 0, .082)); m.add(lathe([(0, -.075), (.055, -.075), (.066, -.05), (.066, .05), (.055, .075), (0, .075)], 22, .008), 'steel', (0, .62, 0), rot=(0, 0, 90)); m.piston((0, .10, -.066), (0, .47, -.056), .017); [m.add(rbox(.034, .036, .034, .006, 1), 'graphite', (0, y, z)) for y, z in ((.10, -.052), (.47, -.044))]
        m.part(f'mv_leg{i + 1}_b', O); m.add(limb(.80, [(0, .075), (.10, .085), (.5, .055), (.80, .034)], [(0, .085), (.10, .10), (.5, .06), (.80, .036)], osec, b0=.015, b1=.01), 'graphite', O, rot=(90, 0, 0)); m.add(prism([(-.030, .12), (.030, .12), (.034, .30), (.018, .56), (-.018, .56), (-.034, .30)], .024, .008, 2), 'hull_pale', (0, 0, .056)); m.add(lathe([(0, .78), (.028, .78), (.040, .80), (.055, .85), (.050, .865), (0, .868)], 18, .004), 'rubber', O); m.add(lathe([(.030, .70), (.036, .71), (.036, .73), (.030, .74)], 18, 0), 'brass', O)
    m.body(); m.save(rays=20)

def scanner():
    m = ModX('scanner', 'land', 3, reach=.05, lift=.0008); O = V3(0, 0, 0)
    # a grip under a long body; forward is -Z, held at the origin
    m.add(limb(.235, [(0, .040), (.05, .056), (.16, .052), (.235, .040)], [(0, .030), (.05, .040), (.16, .036), (.235, .028)], osec, b0=.006, b1=.006, z0=.075), 'graphite', (0, .038, 0)); m.add(prism([(-.022, -.085), (.022, -.085), (.024, .07), (.012, .085), (-.012, .085), (-.024, .07)], .016, .004, 2), 'hull_pale', (0, .064, -.045), rot=(-90, 0, 0))
    m.add(limb(.105, [(0, .030), (.05, .034), (.105, .031)], [(0, .036), (.06, .042), (.105, .036)], osec, b0=.006, b1=.006), 'rubber', (0, .028, .018), rot=(-78, 0, 0)); [m.add(rbox(.036, .003, .044, .001, 1), 'graphite', (0, -.012 - .018 * k, .010 + .004 * k), rot=(12, 0, 0)) for k in range(4)]
    m.add(plate(.050, .072, .010, .008, .002), 'graphite', (0, .072, .048), rot=(-58, 0, 0)); scr(m, 'scr_wave', V3(0, .072, .048) + rotm(-58, 0, 0) @ V3(0, 0, .0062), (-58, 0, 0), .042, .060, 'scr_read')
    for s in (-1, 1): m.add(tube([(s * .026, .046, .05), (s * .031, .050, -.04), (s * .026, .044, -.13)], .0030, 8, .02), 'brass'); m.bolts([(s * .027, .038, z) for z in (.05, -.02, -.09)], (s, 0, 0), .003, .002)
    c = V3(0, .040, -.165); m.add(lathe([(.013, 0), (.018, .004), (.018, .016), (.013, .022)], 24, .002), 'steel', c, rot=(-90, 0, 0)); m.part('mv_dish', c + [0, 0, -.02]); m.add(lathe([(.008, 0), (.012, .003), (.020, .010), (.030, .024), (.036, .040), (.034, .041), (.027, .026), (.016, .014), (0, .010)], 32, .001), 'hull_pale', c + [0, 0, -.016], rot=(-90, 0, 0))
    for k in range(3): a = k / 3 * tau; d = V3(math.cos(a), math.sin(a), 0); m.add(rail([c + d * .012 + [0, 0, -.018], c + d * .040 + [0, 0, -.052], c + d * .044 + [0, 0, -.074]], .006, .004, .001, .01, 3), 'steel')
    m.add(lathe([(.0035, 0), (.0035, .045), (.006, .050), (.004, .056), (0, .057)], 12, 0), 'brass', c + [0, 0, -.02], rot=(-90, 0, 0)); m.part('glow_tip', c + [0, 0, -.075], parent='mv_dish'); m.add(lathe([(0, -.004), (.0045, 0), (0, .004)], 12, 0), 'glow_amber', c + [0, 0, -.076], rot=(-90, 0, 0)); m.body(); m.save(rays=20)

def carrier():
    # one of six: a clear tube between two caps, with a ring that lights when something is inside
    m = ModX('carrier', 'land', 7, reach=.08, lift=.001); m.add(lathe([(0, 0), (.066, 0), (.072, .006), (.072, .046), (.064, .052), (0, .052)], 36, .003), 'graphite'); m.add(lathe([(0, .300), (.064, .300), (.072, .306), (.072, .338), (.060, .350), (.034, .352), (.030, .372), (0, .374)], 36, .003), 'graphite'); m.add(lathe([(.0725, .018), (.0755, .020), (.0755, .034), (.0725, .036)], 36, 0), 'hull_pale'); m.add(tube([(-.028, .366, 0), (-.030, .392, 0), (.030, .392, 0), (.028, .366, 0)], .006, 10, .012), 'steel')
    for k in range(3): a = k / 3 * tau; m.add(rail([(math.cos(a) * .067, .05, math.sin(a) * .067), (math.cos(a) * .067, .302, math.sin(a) * .067)], .007, .005, .001, 0), 'steel')
    m.part('glass_tube', (0, 0, 0)); m.add(lathe([(.060, .052), (.060, .300)], 32, 0), 'glass'); m.part('glow_ring', (0, 0, 0)); m.add(lathe([(.060, .056), (.0635, .057), (.0635, .061), (.060, .062)], 32, 0), 'glow_amber'); m.body(); m.save(rays=20)
def waylamp():
    # what the team marks its ways with: a spike pushed into the ground, a warm light under a hood
    m = ModX('waylamp', 'land', 9, reach=.06, lift=.001); m.add(lathe([(0, -.24), (.006, -.10), (.011, 0), (.011, .40), (.015, .42), (.015, .45), (.009, .46), (.009, .60), (0, .60)], 14, .002), 'graphite'); m.add(lathe([(.011, .0), (.034, .003), (.042, .012), (.030, .023), (.011, .027)], 22, .002), 'steel'); m.add(lathe([(.0112, .27), (.0128, .272), (.0128, .325), (.0112, .327)], 14, 0), 'amber')
    m.add(lathe([(0, .594), (.028, .599), (.038, .612), (.038, .628), (.030, .635), (0, .635)], 28, .002), 'graphite'); m.add(lathe([(.0382, .614), (.0410, .616), (.0410, .624), (.0382, .626)], 28, 0), 'brass'); m.add(lathe([(0, .772), (.020, .768), (.046, .748), (.048, .738), (.040, .735), (0, .735)], 28, .002), 'graphite'); m.add(lathe([(.004, .770), (.004, .790), (0, .792)], 10, 0), 'brass')
    for k in range(3): a = k / 3 * tau + .4; m.add(tube([(math.cos(a) * .035, .632, math.sin(a) * .035), (math.cos(a) * .037, .685, math.sin(a) * .037), (math.cos(a) * .035, .738, math.sin(a) * .035)], .0028, 8, .01), 'steel')
    m.part('glow_bulb', (0, .685, 0)); m.add(lathe([(0, .637), (.022, .641), (.029, .662), (.030, .690), (.025, .722), (.012, .734), (0, .735)], 20, 0), 'glow_lamp'); m.body(); m.save(rays=20)
for w in WHAT: globals()[w]()

"""
The two kinds of crossing between the hulls.
  core_bridge   amidships: a dark way through the wall of a great tower, then an open bridge across the Stacks. In the middle a gap in one rail leads to the walk.
  hull_bridge   fore and aft: glass to the stars on one side, the Stacks behind glass on the other, and a door to the walk in the middle.
One model serves both sides of the ship, so what differs is made twice and src/Ship/Modules/{CoreBridge,HullBridge}.cs shows the right one: l is local -x, r is local +x.
"""
from parts_walk import *
from parts_walk import _head
import sys
which = [a for a in sys.argv[1:] if not a.startswith('-')] or ['core_bridge']
MOUTH = [(-1.24, -.14), (1.24, -.14), (1.24, 2.06), (.80, 2.58), (-.80, 2.58), (-1.24, 2.06)]                 # the opening in a gate piece of the Stacks

def vestibule(m, r, z0, z1, order):
    """The way through the wall of the tower: close machinery, a low ceiling, two lamps."""
    s0, s1 = min(z0, z1) + .34 * (z0 == 0), max(z0, z1) - .34 * (z1 == 22); zc = (z0 + z1) / 2; Lz = z1 - z0; r.floor('plate', z0, z1, under=False)
    for sd in (-1, 1): r.skirt(sd, s0, s1); lining(r, sd, s0, s1, order=order[::sd])
    for x, w in ((-1.99, .02), (1.99, .02)): m.add(rbox(.04, 7.3, Lz, .002, 1), 'dark', (x, 1.2, zc))
    m.add(rbox(4, .04, Lz, .002, 1), 'dark', (0, 3.30, zc)); m.add(rbox(4, .04, Lz, .002, 1), 'dark', (0, -1.2, zc)); m.add(rbox(1.6, .06, Lz, .01, 1), 'dark', (0, 3.02, zc))
    for q in np.arange(s0 + .5, s1, .98): m.add(rail([(-1.5, 1.9, q), (-1.05, 2.62, q), (-.62, 2.86, q), (.62, 2.86, q), (1.05, 2.62, q), (1.5, 1.9, q)], .13, .17, .016, .10, 4), 'graphite'); [m.add(_head(.014), 'steel', (x, 2.775, q), rot=(180, 0, 0)) for x in (-.5, .5)]
    for x, rr, mt in ((-.35, .045, 'copper'), (-.18, .028, 'gun'), (.12, .06, 'dark'), (.34, .03, 'brass')): m.add(pole(rr, Lz, 12, 3), mt, (x, 2.93 - rr * .3, z0), R=look((0, 0, 1)))
    for z in ((z0, z1) if False else ()): pass
def mouth_plate(m, z, t=.10):
    """The end of the vestibule: a plate that fits round the opening in the tower's wall."""
    O = [(-2, -2.4), (2, -2.4), (2, 4.9), (-2, 4.9)]
    for a, b, c, d in ((-2, -1.22, -2.4, 4.9), (1.22, 2, -2.4, 4.9), (-1.24, 1.24, 2.56, 4.9), (-1.24, 1.24, -2.4, -.36)): m.add(rbox(b - a, d - c, t, .006, 1), 'dark', ((a + b) / 2, (c + d) / 2, z))
    for s in (-1, 1): m.add(prism([(s * 1.26, 2.04), (s * 1.26, 2.62), (s * .78, 2.62)][::s], t, .006, 1), 'dark', (0, 0, z))

def core_bridge():
    L = 22; m = Walk('core_bridge', L, 41); r = Route(m, [(0, 0), (0, L)], 1.5); m.parts.pop('walls-colonly', None); W = Frame(m); A0, A1, B0, B1 = 4.25, 5.62, 16.38, 17.75; w = 2.6; G0, G1 = 9.5, 12.5
    vestibule(m, r, 0, A0, [2, 0, 4]); vestibule(m, r, B1, L, [1, 5, 3]); mouth_plate(m, A0 + .05); mouth_plate(m, B1 - .05)
    for z0, z1 in ((A0, A1), (B0, B1)): deck(W, z1 - z0, 2.1, z0, True, .7, False, False)
    deck(W, B0 - A1, w, A1, False); truss(W, B0 - A1 - .1, w, A1 + .05, (2.5, 1.0, 2.5), 1.34); runs(W, B0 - A1, w, A1, ext=(A1 - A0 - .02, B1 - B0 - .02))
    X = w / 2 + .065
    for sd in (-1, 1):
        n = 'l' if sd < 0 else 'r'
        for a, b in ((A1, G0), (G1, B0)): girder(W, sd, b - a, w, a)
        railing(W, [(sd * X, 0, A1 + .06), (sd * X, 0, G0)]); railing(W, [(sd * X, 0, G1), (sd * X, 0, B0 - .06)])
        # the middle: closed, or open to the walk
        m.part(f'mv_side_{n}_shut'); girder(W, sd, G1 - G0, w, G0); railing(W, [(sd * X, 0, G0), (sd * X, 0, G1)], start=False, end=False); brick(W, (sd * (w / 2 - .055), .0, 11.0), 90)
        m.part(f'mv_side_{n}_open'); girder(W, sd, G1 - G0, w, G0, kick=False); nx = 3
        for i in range(nx): W.add(tread(.63, 1.0 - .012), 'deck_rib', (sd * (w / 2 + .345), -.012, G0 + i + .5))
        W.add(rbox(.62, .16, 2.96, .012, 1), 'graphite', (sd * (w / 2 + .35), -.115, 11)); W.add(rbox(.05, .006, 2.6, .002, 1), 'amber', (sd * (w / 2 + .10), .004, 11))
        for z in (G0, G1): handrail(W, [(sd * X, 1.04, z), (sd * 2.0, 1.04, z)]); [W.add(tube([(sd * X, 1.04 * 0 + h, z), (sd * 2.0, h, z)], .019, 10, 0), 'gun') for h in (.66, .33)]; W.add(rbox(.66, .31, .10, .012, 1), 'graphite', (sd * (w / 2 + .35), -.135, z + (.06 if z == G1 else -.06)))
        m.body()
        # what holds him: rails, and the wall of the gap when it is shut
        for a, b in ((0, A1), (A1, G0), (G1, B0), (B0, L)): x = {0: .75, A1: w / 2, G1: w / 2, B0: .75}[a]; x = 1.0 if (a, b) in ((0, A1), (B0, L)) and False else x; guard_wall(m, [(sd * x, 0, a), (sd * x, 0, b)], 2.2)
        for z in (A1, B0): guard_wall(m, [(sd * .75, 0, z), (sd * w / 2, 0, z)], 2.2)
        for z in (G0, G1): guard_wall(m, [(sd * w / 2, 0, z), (sd * 2.02, 0, z)], 2.2)
        guard_wall(m, [(sd * w / 2, 0, G0), (sd * w / 2, 0, G1)], 2.2, f'stop_{n}-colonly')
        floor_solid(m, [(sd * w / 2, 0, G0), (sd * 2.05, 0, G0), (sd * 2.05, 0, G1), (sd * w / 2, 0, G1)])
        # lamps on the edge of the deck, one real one for every two that only glow
        for i, z in enumerate((6.35, 8.75, 13.25, 15.65)):
            if (i + (sd > 0)) % 2 == 0: block_lamp(W, (sd * (w / 2 - .020), .080, z), 90 * sd)
            else: brick(W, (sd * (w / 2 - .055), .0, z), 90)
    floor_solid(m, [(-w / 2, 0, 0), (w / 2, 0, 0), (w / 2, 0, L), (-w / 2, 0, L)])
    r.lamps([(-1, 2.1), (1, 3.4), (1, 19.6), (-1, 20.9)]); [m.mark(f'omni_v{i + 1}', (0, 2.35, z), energy=.32, range=2.6, color='#ffc892') for i, z in enumerate((2.1, 19.9))]
    # a lamp over each mouth, that lies along the bridge
    for i, (z, d) in enumerate(((A1 + .02, 1), (B0 - .02, -1))):
        o = np.array([0, 2.86, z + d * .42]); m.add(rail([(0, 3.02, z - d * .56), (0, 3.02, z + d * .42), o + [0, .06, 0]], .05, .06, .010, .08, 3), 'graphite'); m.add(rbox(.17, .045, .30, .010, 2), 'graphite', (0, 2.992, z - d * .38)); [m.add(_head(.012), 'steel', (x_, 3.014, z - d * q_), R=look((0, 1, 0))) for x_ in (-.06, .06) for q_ in (.28, .48)]; m.add(spin([(.045, .10), (.085, .06), (.10, -.03), (.094, -.03), (.075, .04)][::-1], 20, .003), 'graphite', o); m.add(disc(.088, 20), 'glow_lamp', o + [0, -.012, 0], rot=(180, 0, 0)); aim(m, f'spot_{"ab"[i]}', o + [0, -.03, 0], (0, 0, z + d * 1.5), energy=3.2, range=6.5, angle=58, color='#ffd2a0', fog=.5)
    m.mark('probe_a', (0, 1.5, 11), size=[9, 9, 23]); hush(m, lambda c, d: c[1] < -.05 or c[1] > 1.5 or abs(c[0]) > .95)
    # crawlers: along both girders, down the truss, and through the vestibules
    for sd, t in ((-1, 'a'), (1, 'b')): ways(m, t, [(sd * .68, .30, z) for z in (.9, 2.4, 3.9)] + [(sd * 1.20, .0, z) for z in (5.9, 7.4, 8.9)]); ways(m, t + 'x', [(sd * 1.20, .0, z) for z in (13.1, 14.6, 16.1)] + [(sd * .68, .30, z) for z in (18.1, 19.6, 21.1)])
    ways(m, 'under', [(-.55, -.34, z) for z in np.arange(6.4, 16.2, 1.6)], 'ceiling', (0, -1, 0)); [m.mark(f'weld_{i + 1}', p) for i, p in enumerate(((1.36, -.30, 7.2), (-1.36, -.30, 14.4)))]
    finish(m, 3.7)

# ---------------------------------------------------------------- the glazed crossing
def ell(th, a=1.45, b=1.63, y0=1.05): t = math.radians(th); return np.array([a * math.cos(t), y0 + b * math.sin(t)])
def hull_bridge():
    """A walk between stars and Stacks: a tube of curved glass on slim polished ribs, low consoles at the foot of it, one dark spine overhead.
    The first and last two bays run inside the walls of the ship and are closed. Bays 5 and 6 are made twice for each side: glass, or a flat wall with the door to the walk."""
    L = 22; m = Walk('hull_bridge', L, 31); r = Route(m, [(0, 0), (0, L)], 1.5); m.parts.pop('walls-colonly', None); g = m.rng; r.floor('rib', under=False); T0, T1 = -18, 77; BAY = 2.2; W = Frame(m); shut = (0, 1, 8, 9); mid = (4, 5); nm = lambda s: 'l' if s < 0 else 'r'
    home = lambda s, i: m.part(f'mv_side_{nm(s)}_glass') if i in mid else m.body()
    th = np.linspace(T0, T1, 22); slim = barprof(.92); half = lambda s, k=1.0, dy=0.0, t0=T0: [np.array([s * p[0] * k, p[1] + (p[1] - 1.05) * dy, 0]) for p in (ell(t) for t in np.linspace(t0, 90, 30))]
    for s in (-1, 1):                                       # ---- glass, or curved covers where walls stand close outside
        P = np.array([ell(t) for t in th]); N = np.array([unit([math.cos(math.radians(t)) / 1.45, math.sin(math.radians(t)) / 1.63, 0]) for t in th])
        for i in range(10):
            z0, z1 = i * BAY, (i + 1) * BAY; home(s, i)
            if i in shut:
                for (t0, t1), mt in zip(((-18, 14), (16, 46), (48, 77)), ('graphite', 'graphite', 'graphite')):
                    q = np.linspace(t0, t1, 9); o = [ell(t, 1.50, 1.68) for t in q]; n_ = [ell(t, 1.455, 1.635) for t in q[::-1]]; O = [(s * p[0], p[1]) for p in o + n_]; ar = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(O, O[1:] + O[:1])); m.add(prism(O if ar > 0 else O[::-1], BAY - .20, .010, 2), mt, (0, 0, (z0 + z1) / 2)); tm = math.radians((t0 + t1) / 2); c = ell((t0 + t1) / 2, 1.45, 1.63); f = Frame(m, (s * c[0], c[1], (z0 + z1) / 2), R=facing_in(s, tm)); [f.add(_head(.013), 'steel', (x, y, 0), R=LZ) for x in (-.90, .90) for y in (-.26, .26)]
                    if t0 != 16: f.pipe([(-.95, .20, .03), (-.30, .20, .03), (-.20, .08, .03), (.95, .08, .03)], .016, 'copper', bend=.06, clamps=2)
                    if t0 == 16: f.add(plate(.62, .34, .018, .05, .005), 'pale' if i in (1, 8) else 'gun', (-.26 * s, 0, .006)); f.vent(.40, .26, (.68 * s, 0, .006), n=6); ember(f, (-.55 * s, .235, .012), 0, .30, .016, .010)
                for z in np.arange(z0 + .55, z1 - .2, .55): m.add(rail([np.array([s * q_[0], q_[1], z]) for q_ in (ell(t, 1.435, 1.615) for t in np.linspace(-15, 77, 16))], .055, .040, .008, 0), 'gun')
                m.add(prism([(s * a, b) for a, b in ([(1.52, -.45), (1.98, -.45), (1.98, 2.95), (.4, 2.95), (.4, 2.80), (1.1, 2.25), (1.52, 1.4)] if s > 0 else [(1.52, 1.4), (1.1, 2.25), (.4, 2.80), (.4, 2.95), (1.98, 2.95), (1.98, -.45), (1.52, -.45)])], BAY, .005, 1), 'graphite', (0, 0, (z0 + z1) / 2)); continue
            m.part(f'mv_side_{nm(s)}_glass_pane' if i in mid else 'mv_glass_tube'); V = np.vstack([np.column_stack([P[:, 0] * s, P[:, 1], np.full(len(P), z)]) for z in (z0, z1)]); k = len(P); m.add(Piece(V, [q for j in range(k - 1) for q in ((j, j + 1, j + k + 1), (j, j + k + 1, j + k))], np.vstack([N * [s, 1, 1]] * 2)), 'glass')
    m.body()
    for z, d in ((4.28, 1), (17.72, -1)):                   # where the glass begins the ship's wall ends: a collar round the tube
        for s in (-1, 1):
            c = [ell(t, 1.52, 1.70) for t in np.linspace(-20, 90, 18)]; Q = [(s * p[0], p[1]) for p in c] + [(0, 5.8), (s * 2.06, 5.8), (s * 2.06, -3.4), (0, -3.4), (0, -.52), (s * 1.42, -.52)]; ar = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(Q, Q[1:] + Q[:1])); m.add(prism(Q if ar > 0 else Q[::-1], .12, .010, 1), 'dark', (0, 0, z)); m.add(rail([np.array([s * p[0] * 1.10, p[1] + (p[1] - 1.05) * .09, z + d * .09]) for p in c], .10, .16, .014, 0), 'graphite')
            for y in (3.6, 4.7, -1.5, -2.6): m.add(rbox(1.9, .22, .14, .02, 2), 'graphite', (s * 1.02, y, z + d * .09))
            m.add(rbox(.16, 9.1, .20, .02, 2), 'graphite', (s * 1.96, 1.2, z + d * .06)); [m.add(_head(.018), 'steel', (s * 1.96, y, z + d * .165), R=look((0, 0, d))) for y in np.arange(-3.1, 5.6, .55)]; m.add(block(.26, .05, .012), 'glow_amber', (s * 1.02, 3.6, z + d * .166))
    for i in range(11):                                     # ---- ribs: slim polished ones at every bay, a heavy one at the ends, where the walls begin, and in the middle
        big = i in (0, 2, 5, 8, 10); z = min(max(i * BAY, .16), L - .16)
        for s in (-1, 1):
            m.part(f'mv_side_{nm(s)}_glass') if i == 5 else m.body(); A = half(s); m.add(sweep(slim if s < 0 else slim[::-1] * [1, 1], [p + [0, 0, z] for p in A], cap=False), 'chrome')
            if big:
                m.add(rail([p * [1.02, 1.0, 1] + [0, (p[1] - 1.05) * .03, z] for p in A], .20, .13, .018, 0), 'graphite'); [m.add(rail([p * [.975, 1, 1] - [0, (p[1] - 1.05) * .035, 0] + [0, 0, z + d] for p in A], .035, .05, .008, 0), 'gun') for d in (-.075, .075)]
                for t in np.linspace(T0 + 9, 84, 8): c = ell(t); m.add(_head(.014), 'steel', np.array([s * c[0] * .995, c[1], z + .104]), R=look((0, 0, 1)))
            f = F(m, (s * 1.395, .60, z), rot=(0, -90 * s, 0)); f.add(prism(octo(.13 if not big else .30, .15, .03), .08, .010, 3), 'pale' if big else 'gun'); f.add(_head(.016), 'chrome', (0, .0, .040), R=LZ)
    for s in (-1, 1):
        for i in range(2, 8): home(s, i); c = ell(33); n = -unit([math.cos(math.radians(33)) / 1.45 * s, math.sin(math.radians(33)) / 1.63, 0]); m.add(extrude(barprof(.62), (c[0] * s, c[1], i * BAY + .02), (c[0] * s, c[1], (i + 1) * BAY - .02), n), 'chrome')
    m.body()
    for i in range(10):                                     # ---- the spine overhead: ducts, a rack of cable, and a line of soft light
        z = i * BAY + 1.1; mt = 'pale' if i % 3 == 1 else 'graphite'; m.add(prism([(-.20, 2.475), (.20, 2.475), (.33, 2.56), (.36, 2.66), (.30, 2.80), (-.30, 2.80), (-.36, 2.66), (-.33, 2.56)], 2.17, .014, 3), 'graphite', (0, 0, z)); m.add(rail([(0, 2.472, z - .95), (0, 2.472, z + .95)], .17, .014, .004, 0), 'dark')
        for s in (-1, 1): f = F(m, (s * .345, 2.60, z), R=rotm(0, 90 * s, 0) @ rotm(24, 0, 0)); f.panel(1.10, .10, (-.35, .0, .002), mat=mt, t=.010, c=.02); f.vent(.44, .07, (.62, 0, .004), n=4); m.add(rail([(s * .125, 2.470, z - .98), (s * .125, 2.470, z + .98)], .012, .008, .002, 0), 'steel')
        [m.add(_head(.010), 'steel', (s * .165, 2.474, z + d), rot=(180, 0, 0)) for s in (-1, 1) for d in (-.95, 0, .95)]; u = F(m, (0, 2.462, z), R=rotm(90, 0, 0)); u.panel(.15, .62, (0, .55, 0), mat=mt, t=.010, c=.02); u.add(quad(.10, .30), 'scr_level', (0, -.30, .010), rot=(0, 0, 90)) if i % 3 == 0 else u.panel(.15, .62, (0, -.55, 0), mat='graphite', t=.010, c=.02)
    for x, rr, mt in ((-.42, .024, 'brass'), (.42, .024, 'copper'), (-.475, .014, 'rubber'), (.475, .016, 'steel')): y = ell(math.degrees(math.acos(min(1, abs(x) / 1.45))))[1] - .055; m.add(tube([(x, y, .1), (x, y, L - .1)], rr, 12, 0), mt); [m.add(rbox(.07, .014, .035, .004, 1), 'gun', (x, y - rr * .2, z)) for z in np.arange(1.1, L, 2.2)]
    for s in (-1, 1):                                       # ---- the sills: low consoles along both sides, with a polished handrail
        for i in range(1, 10): home(s, i); m.add(prism([(.02, -.34), (.02, .12), (.05, .16), (.05, .40), (.17, .465), (.45, .545), (.59, .545), (.59, -.34)], .075, 0, 1), 'dark', (s * .815, 0, i * BAY + .01), scale=(s, 1, 1), rnd=.4)          # what shows in the joints between them
        for i in range(10):
            home(s, i); z = i * BAY + 1.11; mt = 'pale' if (i + (s > 0)) % 4 == 0 else 'graphite'; m.add(prism([(0, -.35), (0, .13), (.030, .17), (.030, .27), (.012, .30), (.030, .40), (.16, .475), (.44, .555), (.60, .555), (.60, -.35)], 2.155, .012, 3), mt, (s * .815, 0, z), scale=(s, 1, 1)); m.add(rail([(s * .836, .150, z - 1.0), (s * .836, .150, z + 1.0)], .010, .008, .002, 0), 'glow_amber'); m.add(rail([(s * .834, .285, z - 1.05), (s * .834, .285, z + 1.05)], .020, .022, .004, 0), 'steel')
            f = F(m, (s * .848, .345, z), R=rotm(0, -90 * s, 0) @ rotm(-3, 0, 0)); f.panel(.92, .085, (-.46 * s, .006, -.006), mat='graphite' if mt == 'pale' else 'pale', t=.010, c=.018, amber=.5 if g.random() < .3 else 0); f.vent(.60, .070, (.50 * s, .006, -.004), n=4); lo = F(m, (s * .815, .02, z), R=rotm(0, -90 * s, 0)); lo.panel(1.5, .14, (0, .02, .001), mat='graphite', t=.008, c=.03)
            tp = F(m, (s * 1.115, .519, z), R=rotm(0, -90 * s, 0) @ rotm(-90 + 15.9, 0, 0))
            if (i + (s > 0) * 2) % 3 == 0: t = tray(tp, .92, .235, (0, 0, .001), c=.02); display(t, .25, .135, ('wave', 'bars', 'rows')[i % 3], (-.28, -.012, .006), 'gun', hood=.018); [dial(t, .040, (-.07 + j * .105, .025, .006)) for j in range(3)]; [jewel(t, (-.09 + j * .040, -.065, .006), .0062, g.random() < .7) for j in range(6)]; keys(t, 5, 4, (.335, -.012, .006), .024, .022)
            else: tp.panel(.80, .20, (-.42, 0, .001), mat='graphite' if mt == 'pale' else 'pale', t=.012, c=.04, inset=.03); tp.pipe([(.05, -.05, .022), (.35, -.05, .022), (.46, .05, .022), (1.0, .05, .022)], .014, 'brass', bend=.06, clamps=2); tp.pipe([(.05, .00, .022), (.32, .00, .022), (.42, .09, .022), (1.0, .09, .022)], .011, 'copper', bend=.06, clamps=2)
            m.add(lathe([(0, 0), (.032, 0), (.034, .008), (.018, .018), (.013, .030), (.0105, .42), (.015, .43), (.015, .455), (0, .455)], 18, .0015), 'gun', (s * .895, .475, z)); m.add(lathe([(.019, -.022), (.026, -.018), (.026, .018), (.019, .022)], 20, .001), 'brass', (s * .895, .945, z), R=LZ)
        m.body(); x = s * .895                              # the rail comes down to the console at both ends and at both sides of the middle, so it is whole with or without the door
        for a, b in ((.30, 8.62), (13.38, L - .30)): m.add(tube([(x, .50, a), (x, .945, a + .12), (x, .945, b - .12), (x, .50, b)], .0185, 16, .10), 'chrome')
        m.part(f'mv_side_{nm(s)}_glass'); m.add(tube([(x, .50, 8.98), (x, .945, 9.10), (x, .945, 12.90), (x, .50, 13.02)], .0185, 16, .10), 'chrome'); m.body()
        for z in (8.78, 13.22): m.add(prism([(0, -.35), (0, .13), (.030, .17), (.030, .40), (.16, .475), (.44, .555), (.66, .555), (.66, -.35)], .05, .008, 2), 'pale', (s * .812, 0, z), scale=(s, 1, 1))
    m.add(rbox(3.0, .12, L, .03), 'graphite', (0, -.42, L / 2)); [m.add(rail([(s * 1.38, -.10, a), (s * 1.38, -.10, b)], .12, .62, .03, 0), 'graphite') for s in (-1, 1) for a, b in ((.02, 8.82), (13.18, L - .02))]
    for s in (-1, 1): [m.add(rail([(s * 1.445, .52, a), (s * 1.445, .52, b)], .05, .06, .010, 0), 'chrome') for a, b in ((.02, 8.8), (13.2, L - .02))]; m.part(f'mv_side_{nm(s)}_glass'); m.add(rail([(s * 1.38, -.10, 8.82), (s * 1.38, -.10, 13.18)], .12, .62, .03, 0), 'graphite'); m.add(rail([(s * 1.445, .52, 8.8), (s * 1.445, .52, 13.2)], .05, .06, .010, 0), 'chrome'); m.body()
    for z, d in ((.05, 1), (L - .05, -1)):                  # ---- the collars where the tube meets the ship
        for s in (-1, 1):
            o = [(s * c[0] * 1.09, c[1] + (c[1] - 1.05) * .07) for c in (ell(t) for t in np.linspace(-18, 90, 18))]; i_ = [(0, 2.19), (s * .50, 2.19), (s * .815, 1.71), (s * .815, .1), (s * .815, -.5), (s * 1.5, -.5)]; Q = [(a, b) for a, b in o + i_]; ar = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(Q, Q[1:] + Q[:1])); m.add(prism(Q if ar > 0 else Q[::-1], .10, .012, 2), 'graphite', (0, 0, z))
            f = F(m, (0, 0, z + d * .05), rot=(0, 0 if d > 0 else 180, 0)); q = s * d; f.panel(.26, .62, (q * 1.04, 1.18, 0), mat='pale', c=.05, t=.016, amber=.35); dial(f, .050, (q * 1.02, 1.62, .004)); f.pipe([(q * .90, .62, .02), (q * .90, 1.76, .02), (q * .56, 2.30, .02), (0, 2.34, .02)], .014, 'brass', bend=.12, clamps=3); [f.add(_head(.016), 'steel', (q * a, b, 0), R=LZ) for a, b in ((1.24, .84), (1.27, 1.40), (1.14, 1.90), (.80, 2.30), (.36, 2.42))]
        m.add(rail([(-.835, -.05, z + d * .06), (-.835, 1.715, z + d * .06), (-.51, 2.205, z + d * .06), (.51, 2.205, z + d * .06), (.835, 1.715, z + d * .06), (.835, -.05, z + d * .06)], .05, .035, .008, .18, 6), 'steel')
    # ---- the door to the walk: a flat wall across the two middle bays. The door itself is the ship's own and stands in the plane x = 2
    for s in (-1, 1):
        n = nm(s); m.part(f'mv_side_{n}_door'); D = F(m, (s * 1.66, 0, 11), rot=(0, -90 * s, 0)); XW = 2.16              # +z faces the corridor
        for e in (-1, 1):
            D.add(prism([(e * a, b) for a, b in ([(1.06, -.30), (XW, -.30), (XW, 2.86), (1.06, 2.86)] if e > 0 else [(XW, -.30), (1.06, -.30), (1.06, 2.86), (XW, 2.86)])], .05, .008, 2), 'dark', (0, 0, -.025)); D.panel(.92, .92, (e * 1.60, .78, 0), mat='graphite', c=.06, t=.022, inset=.05); D.panel(.92, .62, (e * 1.60, 1.60, 0), mat='pale' if e > 0 else 'graphite', c=.05, t=.022); D.panel(.92, .50, (e * 1.60, 2.22, 0), mat='graphite', c=.05, t=.018); D.panel(.92, .22, (e * 1.60, .16, 0), mat='gun', c=.03, t=.018)
            D.add(rbox(.08, 2.95, .13, .014, 2), 'graphite', (e * 1.10, 1.30, .03)); [D.add(_head(.014), 'steel', (e * 1.10, y, .096), R=LZ) for y in np.arange(.2, 2.7, .42)]; D.add(rbox(1.0, .035, .05, .008, 1), 'gun', (e * 1.62, 1.265, .02)); ember(D, (e * 1.60, 2.53, .004), 0, .42, .020, .016)
            f = D.sub((e * 1.60, 1.60, .024)); (display(f, .30, .17, 'rows', (-.18, .05, .004), 'gun', hood=.02), [dial(f, .045, (.12 + j * .13, .07, .004)) for j in range(2)], keys(f, 6, 2, (.18, -.13, .004), .026, .022)) if e > 0 else (scope(f, .15, 'orbit', (-.15, 0, .004)), [toggle(f, (.14 + j * .05, .10, .004), j % 2 == 0) for j in range(4)], display(f, .22, .09, 'level', (.22, -.08, .004), 'gun'))
            # cheeks: from the curve of the tube to the flat wall
            z = 11 + (XW + .02) * (-e * s); c = [ell(t, 1.44, 1.62) for t in np.linspace(-14, 84, 15)]; Q = [(s * p[0], p[1]) for p in c] + [(s * .15, 2.90), (s * 1.70, 2.90), (s * 1.70, .60)]; ar = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(Q, Q[1:] + Q[:1])); m.add(prism(Q if ar > 0 else Q[::-1], .05, .008, 2), 'graphite', (0, 0, z)); m.add(rbox(.90, 1.0, .05, .008, 1), 'graphite', (s * 1.25, .10, z))
        D.add(prism([(-1.06, 2.58), (1.06, 2.58), (1.06, 2.86), (-1.06, 2.86)], .06, .008, 2), 'graphite', (0, 0, -.02)); D.panel(1.5, .17, (0, 2.72, .010), mat='pale', c=.03, t=.016, amber=.5); m.add(rbox(1.42, .05, XW * 2, .008, 1), 'dark', (s * 1.02, 2.88, 11))
        for q in (-1.6, -.55, .55, 1.6): m.add(rail([(s * .34, 2.60, 11 + q), (s * .8, 2.80, 11 + q), (s * 1.62, 2.80, 11 + q)], .06, .09, .010, .12, 4), 'gun')
        m.add(rbox(1.26, .036, 1.62, .006, 2), 'deck_rib', (s * 1.38, -.018, 11)); [m.add(rbox(1.26, .30, .06, .010, 1), 'graphite', (s * 1.38, -.13, 11 + e * .84)) for e in (-1, 1)]; m.add(rbox(.05, .006, 1.44, .002, 1), 'amber', (s * .84, .002, 11))
        for e in (-1, 1): m.add(rbox(.56, .30, 1.28, .014, 2), 'graphite', (s * 1.36, .10, 11 + e * 1.50)); m.add(rbox(.58, .02, 1.30, .005, 1), 'gun', (s * 1.36, .26, 11 + e * 1.50)); brick(W, (s * 1.02, 0, 11 + e * 1.02), 90 if False else 0, .20, .06)
        m.mark(f'omni_door_{n}', (s * 1.15, 2.35, 11), energy=.45, range=2.6, color='#ffc792'); m.body()
        # ---- what the hollow sees of the crossing, and what closes the slot it lies in: a hood above, an apron below
        m.part(f'mv_side_{n}_hall'); H0, H1 = 3.4, 18.6; Lh = H1 - H0; zc = 11
        O = [(.30, 2.86), (1.0, 3.06), (2.03, 3.46), (2.03, 3.56), (.9, 3.18), (.30, 2.98)]; m.add(prism([(s * a, b) for a, b in (O if s > 0 else O[::-1])], Lh, .010, 1), 'dark', (0, 0, zc)); O = [(1.42, -.40), (1.42, -.56), (2.03, -1.34), (2.03, -1.18)]; m.add(prism([(s * a, b) for a, b in (O if s > 0 else O[::-1])], Lh, .010, 1), 'dark', (0, 0, zc))
        for z in np.arange(H0 + .3, H1, 1.1): m.add(strut((s * .5, 2.84, z), (s * 2.0, 3.40, z), .07, .10, bev=.010), 'graphite'); m.add(strut((s * 1.46, -.54, z), (s * 2.0, -1.24, z), .07, .10, bev=.010), 'graphite')
        for y, h in ((3.42, .16), (-1.22, .16)): m.add(rbox(.12, h, Lh, .014, 2), 'graphite', (s * 1.99, y, zc))
        [m.add(block(.012, .05, .24), 'stk_lamp', (s * 2.052, 3.42, z)) for z in np.arange(H0 + 1.1, H1, 2.2)]
        for x, y, rr, mt in ((1.62, -.62, .05, 'copper'), (1.72, -.76, .03, 'gun'), (1.30, 3.02, .045, 'dark')): m.add(pole(rr, Lh, 11, 8), mt, (s * x, y, H0), R=look((0, 0, 1)))
        m.body()
    for i, z in enumerate((1.1, 5.5, 16.5, 20.9)): m.lamp(((-1) ** i * .822, .215, z), 90 * (-1) ** i, w=.15, h=.060)
    for z in (5.5, 16.5): m.add(lathe([(0, 0), (.060, 0), (.072, .012), (.072, .05), (0, .05)], 28, .004), 'gun', (0, 2.44, z)); m.add(lathe([(.05, .0), (0, -.004)], 28, 0), 'glow_lamp', (0, 2.438, z)); m.mark('spot_' + 'ab'[z > 9], (0, 2.42, z), (-90, 0, 0), energy=1.6, range=4, angle=62, color='#ffe2c0', fog=.2)
    m.mark('probe_a', (0, 1.3, 11), size=[4, 4, 23])
    # ---- floor, and what holds him
    floor_solid(m, [(-.76, 0, 0), (.76, 0, 0), (.76, 0, L), (-.76, 0, L)])
    for s in (-1, 1):
        n = nm(s); floor_solid(m, [(s * .74, 0, 10.18), (s * 2.05, 0, 10.18), (s * 2.05, 0, 11.82), (s * .74, 0, 11.82)]); [guard_wall(m, [(s * .76, 0, a), (s * .76, 0, b)], 2.2) for a, b in ((0, 10.2), (11.8, L))]; [guard_wall(m, [(s * .76, 0, z), (s * 2.02, 0, z)], 2.2) for z in (10.2, 11.8)]; guard_wall(m, [(s * .76, 0, 10.2), (s * .76, 0, 11.8)], 2.2, f'stop_{n}-colonly')
    for s, t in ((-1, 'a'), (1, 'b')): ways(m, t, [(s * 1.10, .55, z) for z in (1.6, 3.8, 6.0, 8.2)]); ways(m, t + 'x', [(s * 1.10, .55, z) for z in (13.9, 16.0, 18.2, 20.4)])
    finish(hush(m, lambda c, d: c[1] < .02 or c[1] > 2.2 or (d[0] < .10 and c[1] < .62)), 4.4)
def facing_in(s, t):
    """A frame on the inside of the tube at angle t: z points to the middle, y up the curve, x along the walk."""
    z = -unit([math.cos(t) / 1.45 * s, math.sin(t) / 1.63, 0]); y = unit(np.array([0, 1., 0]) - z * z[1]) if abs(z[1]) < .98 else np.array([-s, 0, 0]); return np.column_stack([np.cross(y, z), y, z])
for n in which: globals()[n]()

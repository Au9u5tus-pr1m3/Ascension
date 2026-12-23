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
    for x, w in ((-1.99, .02), (1.99, .02)): m.add(rbox(.04, 7.3, Lz, .002, 1), 'black', (x, 1.2, zc))
    m.add(rbox(4, .04, Lz, .002, 1), 'black', (0, 3.30, zc)); m.add(rbox(4, .04, Lz, .002, 1), 'black', (0, -1.2, zc)); m.add(rbox(1.6, .06, Lz, .01, 1), 'dark', (0, 3.02, zc))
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
    deck(W, B0 - A1, w, A1, False); truss(W, B0 - A1 - .1, w, A1 + .05, (2.5, 1.0, 2.5), 1.34); runs(W, B0 - A1, w, A1)
    X = w / 2 + .065
    for sd in (-1, 1):
        n = 'l' if sd < 0 else 'r'
        for a, b in ((A1, G0), (G1, B0)): girder(W, sd, b - a, w, a)
        railing(W, [(sd * X, 0, A1 + .06), (sd * X, 0, G0)]); railing(W, [(sd * X, 0, G1), (sd * X, 0, B0 - .06)])
        # the middle: closed, or open to the walk
        m.part(f'side_{n}_shut'); girder(W, sd, G1 - G0, w, G0); railing(W, [(sd * X, 0, G0), (sd * X, 0, G1)], start=False, end=False); brick(W, (sd * (w / 2 - .055), .0, 11.0), 90)
        m.part(f'side_{n}_open'); girder(W, sd, G1 - G0, w, G0, kick=False); nx = 3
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
        o = np.array([0, 2.86, z + d * .42]); m.add(rail([(0, 3.02, z), (0, 3.02, z + d * .42), o + [0, .06, 0]], .05, .06, .010, .08, 3), 'graphite'); m.add(spin([(.045, .10), (.085, .06), (.10, -.03), (.094, -.03), (.075, .04)][::-1], 20, .003), 'graphite', o); m.add(disc(.088, 20), 'glow_lamp', o + [0, -.012, 0], rot=(180, 0, 0)); aim(m, f'spot_{"ab"[i]}', o + [0, -.03, 0], (0, 0, z + d * 1.5), energy=3.2, range=6.5, angle=58, color='#ffd2a0', fog=.5)
    m.mark('probe_a', (0, 1.5, 11), size=[9, 9, 23]); hush(m, lambda c, d: c[1] < -.05 or c[1] > 1.5 or abs(c[0]) > .95)
    # crawlers: along both girders, down the truss, and through the vestibules
    for sd, t in ((-1, 'a'), (1, 'b')): ways(m, t, [(sd * .68, .30, z) for z in (.9, 2.4, 3.9)] + [(sd * 1.20, .0, z) for z in (5.9, 7.4, 8.9)]); ways(m, t + 'x', [(sd * 1.20, .0, z) for z in (13.1, 14.6, 16.1)] + [(sd * .68, .30, z) for z in (18.1, 19.6, 21.1)])
    ways(m, 'under', [(-.55, -.34, z) for z in np.arange(6.4, 16.2, 1.6)], 'ceiling', (0, -1, 0)); [m.mark(f'weld_{i + 1}', p) for i, p in enumerate(((1.36, -.30, 7.2), (-1.36, -.30, 14.4)))]
    finish(m, 3.7)
for n in which: globals()[n]()

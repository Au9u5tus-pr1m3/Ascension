"""What the glass on the port side looks along: from inside, the ship's hull is not drawn, and the lab's end windows looked past the ship's own flank into the hollow of the prow.
Ship space, port side only (x below zero). Two parts, shown by src/Ship/Exterior.cs while he stands in the room they belong to:
    lab      the terrace the lab stands on: a deck of armour, the flank of the next room along it, and a tall bulkhead with lit windows at either end
    cabin    the hull between the prow and the cabin, and the wall that closes it, so that the prow is no open shell
Markers lamp_lab_* and lamp_cabin_* are work lamps with a fitting each."""
from ext_bay import *
PALE = dict(hull=.62, hull_pale=.20, graphite=.18); DARK = dict(graphite=.55, hull=.30, dark=.15)
def lamp(m, p, name, foot, at, down=(0, -1, 0), **k):
    """A work lamp on an arm that stands out of the plating."""
    foot, at = np.asarray(foot, float), np.asarray(at, float); d = unit(at - foot); m.add(rail([foot, foot + (at - foot) * .8, at], .11, .11, .02, .25, 3), 'steel', part=p); m.add(rbox(.34, .34, .12, .03, 1), 'graphite', foot, R=look(d) @ rotm(90, 0, 0), part=p); n = unit(np.asarray(down, float)); m.add(lathe([(0, -.12), (.17, -.12), (.27, .05), (.27, .18), (.22, .18), (.18, .06), (0, .06)], 18, .01), 'graphite', at + n * .05, R=look(n), part=p); m.add(lathe([(.20, .10), (0, .10)], 18, 0), 'glow_win', at + n * .05, R=look(n), rnd=.93, part=p); m.mark(name, at + n * .75, **k)
def end_wall(m, p, z, s, xi, xo, y0, y1, cut, cols, rows, seed):
    """A bulkhead across the terrace, from the ship's side at xi out to xo (both below zero). s is 1 when it faces the stern, -1 when it faces the bow."""
    g = np.random.default_rng(seed); q = lambda x, y, d=0.: (x, y, z + s * d); L, R_ = (xo, xi) if s > 0 else (xi, xo); ym = y1 - cut; xc = xo + cut * .92
    clad(m, p, q(L, y0), q(R_, y0), q(R_, ym), q(L, ym), cols, rows, PALE, h=(.06, .20), jit=.20, win=.10); T = [q(xo, ym), q(xi, ym), q(xi, y1), q(xc, y1)] if s > 0 else [q(xi, ym), q(xo, ym), q(xc, y1), q(xi, y1)]; clad(m, p, *T, cols, 2, PALE, h=(.06, .18), jit=.18)
    # the corner post and the coping: what stands against the stars
    P = [q(xo, y0 - 1, .10), q(xo, ym, .10), q(xc, y1, .10), q(xi - .2, y1, .10)]; m.add(rail(P, .62, .70, .11, .5, 3), 'hull_pale', part=p); m.add(rail([np.array(a) + [.42, 0, s * .22] for a in P[:3]] + [np.array(P[3]) + [0, -.40, s * .22]], .16, .20, .03, .4, 3), 'graphite', part=p)
    for x in np.linspace(xo + 1.9, xi - 1.4, max(2, int(abs(xi - xo) / 2.6))): m.add(rail([q(x, y0, .16), q(x, y1 - .3, .16)], .34, .34, .06, 0), 'graphite', part=p); m.add(rail([q(x, y0, .36), q(x, y1 - .5, .36)], .10, .08, .015, 0), 'steel', part=p)
    # two rows of rooms with the lamps on
    al = np.array([s, 0, 0.]); n = np.array([0, 0, float(s)]); up = np.array([0, 1., 0])
    for y, hh, w, k, off in ((2.35, .95, 1.28, 4, 0.), (-.05, .55, .92, 3, .9)):
        xs = [(xo + xi) / 2 + (i - (k - 1) / 2) * (w + .16) + off for i in range(k)]; c = np.array(q((xs[0] + xs[-1]) / 2, y, .24)); W_ = xs[-1] - xs[0] + w + .5; R = np.column_stack([al, up, n]); m.add(prism(octo(W_, hh + .46, .22), .34, .06, 2), 'graphite', c, R=R, part=p); m.add(prism(octo(W_ - .22, hh + .20, .14), .06, .02, 1), 'dark', c + n * .18, R=R, part=p)
        Q = [[np.array(q(x, y, .455)) + al * a * w * .47 + up * b * hh * .5 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for x in xs]; quads(m, 'glow_win', np.array(Q), p, g.uniform(.25, .95, k), big=True); m.add(rail([q(xs[0] - w * .6, y + hh * .5 + .34, .42), q(xs[-1] + w * .6, y + hh * .5 + .34, .42)], .16, .52, .04, 0), 'hull_pale', part=p)
    # conduits down the inner corner, a ladder by the post, boxes
    for i, (r, mt) in enumerate(((.12, 'steel'), (.09, 'brass'), (.16, 'graphite'), (.07, 'copper'))): x = xi - .45 - i * .34; m.add(tube([q(x, y1 - .9, .1), q(x, y1 - .9, .42), q(x, y0 + 1.1 + .5 * i, .42), q(x - .5, y0 + .7 + .5 * i, .42), q(x - .5, y0 - .5, .42)], r, 10, .3, 3), mt, part=p); [m.add(rbox(.46, .12, .30, .02, 1), 'graphite', q(x, y, .30), part=p) for y in np.arange(y0 + 2.2, y1 - 1.2, 1.7)]
    for d in (-.22, .22): m.add(tube([q(xo + 1.05 + d, y0, .42), q(xo + 1.05 + d, ym - .3, .42)], .035, 7, 0), 'steel', part=p)
    k = int((ym - .4 - y0) / .36); scatter(m, tube([(-.22, 0, 0), (.22, 0, 0)], .022, 6, 0), 'steel', [q(xo + 1.05, y0 + .2 + i * .36, .42) for i in range(k)], np.repeat(np.eye(3)[None], k, 0), 1., p)
    k = 9; P = np.stack([g.uniform(xo + 1.2, xi - 1.0, k), g.uniform(y0 + .8, y1 - 1.0, k), np.full(k, z + s * .20)], 1); keep = (abs(P[:, 1] - 2.35) > 1.1) & (abs(P[:, 1] + .05) > .8); dress_up(m, P[keep], np.repeat(n[None], keep.sum(), 0), EY, ['hatch', 'vent', 'box', 'valve', 'fins', 'duct'], (.55, .95), p)
def lab(m):
    p = 'lab'; m.part(p, (-36, 0, 38)); g = m.rng; XI, ZA, ZB = -31.95, 16.3, 47.0
    # the deck: armour that falls away towards the edge of the hull, and the edge itself
    prof = [(XI, -1.30), (-37.6, -2.15), (-43.6, -3.35), (-46.2, -7.6)]
    for (x1, y1), (x0, y0), nx, h in zip(prof, prof[1:], (3, 3, 2), ((.05, .16), (.05, .20), (.06, .2))):
        for za, zb in ((ZA, 24.0), (24.0, 31.6), (31.6, 39.2), (39.2, ZB)): clad(m, p, (x0, y0, zb), (x1, y1, zb), (x1, y1, za), (x0, y0, za), nx, 4, PALE if x0 < -38 else DARK, h=h, jit=.24, win=.05, greeb=(['hatch', 'vent', 'box', 'dome', 'duct', 'fins', 'step', 'valve'], 4, (.5, 1.0)) if x0 > -44 else ())
    for x, y in prof[1:3]: m.add(rail([(x, y + .10, ZA), (x, y + .10, ZB)], .36, .30, .06, 0), 'hull_pale', part=p)
    for z in np.arange(ZA + 3.2, ZB - 1, 6.1): m.add(rail([(XI, -1.10, z), (-37.6, -1.95, z), (-43.6, -3.12, z)], .42, .28, .06, .2, 2), 'graphite', part=p)
    for x, r, mt in ((-33.0, .16, 'steel'), (-33.5, .10, 'brass'), (-40.4, .20, 'graphite')): y = np.interp(-x, [-a for a, _ in prof], [b for _, b in prof]) + .46; m.add(tube([(x, y, ZA + .3), (x, y, ZB - .3)], r, 10, 0), mt, part=p); [m.add(rbox(r * 3.2, .5, .22, .03, 1), 'graphite', (x, y - .16, z), part=p) for z in np.arange(ZA + 1.5, ZB, 3.05)]
    # a rail for whoever works out there: posts, two bars, small lamps
    xs, ys = -42.9, -3.1; zz = np.arange(ZA + 1.0, ZB - .5, 1.9); scatter(m, rbox(.06, 1.05, .06, .012, 1), 'steel', [(xs, ys + .55, z) for z in zz], np.repeat(np.eye(3)[None], len(zz), 0), 1., p); [m.add(tube([(xs, ys + h, ZA + .8), (xs, ys + h, ZB - .8)], .032, 7, 0), 'steel', part=p) for h in (.62, 1.06)]; L = np.array([[(xs + .06, ys + .20, z + .3), (xs + .06, ys + .20, z + .7), (xs + .06, ys + .28, z + .7), (xs + .06, ys + .28, z + .3)] for z in zz[::2]]); n = np.cross(L[0, 2] - L[0, 0], L[0, 3] - L[0, 1]); quads(m, 'glow_win', L if n[0] > 0 else L[:, ::-1], p, np.full(len(L), .93))
    # the flank of the airlock, towards the bow, and the short wall beside the lab's first and last window
    machine_wall(m, XI, ZA, 30.6, -1.6, 6.1, -1, p, (), 1.15, depth=.95, rib=3.6)
    for z, s in ((30.62, 1), (45.36, -1)):
        q = lambda x, y, z=z: (x, y, z); L, R_ = (XI, -28.2) if s > 0 else (-28.2, XI); clad(m, p, q(L, -2.0), q(R_, -2.0), q(R_, 5.7), q(L, 5.7), 3, 5, PALE, h=(.05, .14), jit=.16, win=.05); m.add(rail([(XI, -2.0, z + s * .05), (XI, 5.9, z + s * .05)], .46, .46, .08, 0), 'hull_pale', part=p); m.add(rail([(XI, 5.8, z + s * .05), (-28, 5.8, z + s * .05)], .40, .44, .08, 0), 'graphite', part=p)
        for i, (x, r, mt) in enumerate(((-31.05, .085, 'brass'), (-30.8, .055, 'steel'), (-30.62, .055, 'copper'))): m.add(tube([(x, 5.4, z + s * .1), (x, 5.4, z + s * .34), (x, -1.9, z + s * .34)], r, 9, .15, 3), mt, part=p); [m.add(rbox(.24, .09, .26, .016, 1), 'graphite', (x, y, z + s * .24), part=p) for y in (4.2, 2.6, 1.0, -.6)]
        dress_up(m, [(-31.45, 2.9, z + s * .14), (-31.4, .9, z + s * .14), (-29.7, 2.0, z + s * .14)], np.repeat([[0, 0, float(s)]], 3, 0), EY, ['vent', 'box', 'hatch'], (.40, .55), p)
    end_wall(m, p, ZA, 1, XI, -40.3, -3.6, 6.5, 2.4, 4, 4, 3); end_wall(m, p, ZB, -1, XI, -39.2, -3.6, 5.9, 2.2, 3, 4, 8)
    lamp(m, p, 'lamp_lab_1', (-36.2, 5.6, ZA + .2), (-36.2, 6.1, ZA + 2.0), (0, -.72, -.70), energy=2.6, range=11); lamp(m, p, 'lamp_lab_2', (-41.8, -2.9, 24.4), (-41.8, -1.5, 24.4), (.90, -.42, 0), energy=1.9, range=10); lamp(m, p, 'lamp_lab_3', (XI, 5.2, 30.7), (-32.4, 5.6, 31.9), (.2, -.6, -.78), energy=1.3, range=7); lamp(m, p, 'lamp_lab_4', (-35.6, 5.0, ZB - .2), (-35.6, 5.5, ZB - 1.9), (0, -.72, .70), energy=2.2, range=10)
def cabin(m):
    """The hull from the prow back to the cabin, mirrored to port, and the wall that ends it."""
    a = ModX('x', 'ext', 77, one=True); a.part('cabin'); hull_side(a, -8, 1.7, 'cabin'); m.part('cabin', (-34, 0, -3)); FL = np.array([-1, 1, 1.])
    for mt, lst in a.parts['cabin'].by.items(): m.parts['cabin'].by.setdefault(mt, []).extend((Piece(q.V * FL, q.T[:, ::-1], q.N * FL, q.W, q.U), r, w) for q, r, w in lst)
    z = 1.72; E_ = {k: edge(k, z)[:2] * [-1, 1] for k in 'BCD'}; X = -31.7; top, bot = (X, float(np.interp(X, [E_['B'][0] - .01, -20], [E_['B'][1], 8.4]))), (X, float(np.interp(-X, [16, -E_['D'][0]], [-11.8, E_['D'][1]]))); mid = float(E_['C'][1]); P3 = lambda p: (p[0], p[1], z)
    clad(m, 'cabin', P3(E_['C']), P3((X, mid)), P3(top), P3(E_['B']), 3, 4, PALE, h=(.05, .16), jit=.16, win=.12); clad(m, 'cabin', P3(E_['D']), P3((X, bot[1])), P3((X, mid)), P3(E_['C']), 3, 4, PALE, h=(.05, .16), jit=.16, win=.12); m.add(rail([P3(E_['B']), P3(E_['C']), P3(E_['D'])], .5, .46, .09, .3, 3), 'hull_pale', part='cabin')
    lamp(m, 'cabin', 'lamp_cabin_1', P3((-38.6, .2)), (-39.4, 1.6, -.6), (-.3, -.6, -.74), energy=1.5, range=9)
def make_port(): m = ModX('ark_port', 'ext', 61, reach=2.2, lift=.03, one=True); lab(m); cabin(m); m.save()
if __name__ == '__main__': make_port()

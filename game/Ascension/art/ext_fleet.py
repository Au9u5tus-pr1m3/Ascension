"""Other ships of the fleet, seen from the bridge at a distance: harvester, forge, cradle, seedrunner, lantern, warden. Metres, bow -Z, origin in the middle.
Engines are parts named glow_engine* (material glow_blue), windows glow_win. Exterior.Ship("forge") loads one ready dressed."""
from ext_lib import *
EX, EY, EZ = np.eye(3)
def shell(m, sec, W, T, B, zs, mats, part='body', h=(.06, .2), y0=0, b=.05, wide=1):
    """Armour over a lofted body. sec: outline shares (x of half width, y of top or bottom height), clockwise from below. Returns places and normals for fittings."""
    n = len(sec); pt = lambda i, z: np.array([sec[i % n][0] * float(W(z)), y0 + sec[i % n][1] * float(T(z) if sec[i % n][1] > 0 else B(z)), z]); names, pr = list(mats), np.array(list(mats.values()), float); pr /= pr.sum(); S = np.array([[np.array([0, y0, z]) + (pt(i, z) - [0, y0, z]) * [.97, .97, 1] for i in range(n)] for z in np.linspace(zs[0], zs[-1], 14)]); m.add(loft(S), 'dark', part=part); Q = {k: [] for k in names}; hh = {k: [] for k in names}; pts = []
    for a, bb in zip(zs, zs[1:]):
        for i in range(n):
            p, q, r, s = pt(i, a), pt(i, bb), pt(i + 1, bb), pt(i + 1, a); L = np.linalg.norm(s - p); k = max(1, round(L / wide / 3))
            for u in range(k):
                f = lambda t0, x, y: x + (y - x) * t0; c = np.array([f(u / k, p, s), f(u / k, q, r), f((u + 1) / k, q, r), f((u + 1) / k, p, s)]); mid = c.mean(0); c = mid + (c - mid) * (1 - .05 / max(.4, np.linalg.norm(c[0] - mid))); nn = np.cross(c[2] - c[0], c[3] - c[1]); c = c if nn @ (mid - [0, y0, mid[2]]) > 0 else c[::-1]; w = names[m.rng.choice(len(names), p=pr)]; Q[w].append(c); hh[w].append(m.rng.uniform(*h)); pts.append((mid, unit(np.cross(c[2] - c[0], c[3] - c[1]))))
    for k in names:
        if Q[k]: many(m, k, np.array(Q[k]), np.array(hh[k]), b, .1, part)
    return pts
def sprinkle(m, pts, n, kinds, size, part='body', test=lambda p, q: True):
    c = [(p, q) for p, q in pts if test(p, q)]; i = m.rng.integers(0, len(c), n); j = m.rng.normal(0, .5, (n, 3)); P = np.array([c[k][0] for k in i]); N = np.array([c[k][1] for k in i]); j -= N * (j * N).sum(1)[:, None]; dress_up(m, P + j + N * .1, N, EZ, kinds, size, part)
def windows(m, pts, n, part='body', test=lambda p, q: True):
    c = [(p, q) for p, q in pts if test(p, q)]; W = []
    for k in m.rng.integers(0, len(c), n): p, q = c[k]; W += rows_of_windows(p + q * .22, EZ, unit(np.cross(EZ, q)), q, m.rng.integers(1, 3), m.rng.integers(2, 6), .34, .18, .5, .42, .85, m.rng)
    A = np.array(W); f = np.cross(A[:, 2] - A[:, 0], A[:, 3] - A[:, 1]); out = (f * (A.mean(1) * [1, 1, 0])).sum(1); quads(m, 'glow_win', np.where((out < 0)[:, None, None], A[:, ::-1], A), part)
def engine(m, i, at, r, d=EZ):
    R = look(d); at = np.asarray(at, float); m.add(lathe([(0, -r * .5), (r * .8, -r * .5), (r, -r * .2), (r * 1.08, r * .35), (r * 1.0, r * .75), (r * .9, r * .75), (r * .78, r * .2), (r * .6, 0), (0, 0)], 40, r * .03, n=1), 'gun', at, R=R); m.add(lathe([(r * 1.03, -r * .05), (r * 1.14, 0), (r * 1.14, r * .16), (r * 1.06, r * .2)], 40, 0), 'steel', at, R=R); m.part(f'glow_engine{i}', at); m.add(lathe([(r * .7, r * .06), (0, r * .06)], 32, 0), 'glow_blue', at, R=R); m.body()
OCT = [(-.42, -1), (.42, -1), (1, -.42), (1, .42), (.42, 1), (-.42, 1), (-1, .42), (-1, -.42)]
C_ = lambda *k: (lambda z: spline(k, z))
def outward(q, ref): return q if np.cross(q[2] - q[0], q[3] - q[1]) @ ref > 0 else q[::-1]

def harvester():
    """Blunt fuel skimmer, 66 m: a great scoop mouth, swollen tanks, a scorched belly."""
    m = ModX('harvester', 'ext', 2, reach=3, lift=.03, one=True); P = shell(m, OCT, C_((-18, 6.2), (-8, 7.2), (12, 7.0), (24, 5.2)), C_((-18, 4.6), (-8, 5.6), (12, 5.6), (24, 4.2)), C_((-18, 4.6), (0, 5.2), (24, 4.0)), np.linspace(-18, 24, 15), dict(hull=.5, hull_pale=.34, graphite=.16)); sprinkle(m, P, 70, ['hatch', 'vent', 'box', 'duct', 'pipes', 'mast', 'dish'], (.8, 1.8), test=lambda p, q: q[1] > .2); windows(m, P, 34, test=lambda p, q: abs(q[0]) > .5)
    lip = [(9.2, 4.6), (10.0, 0), (8.6, -5.2), (-8.6, -5.2), (-10.0, 0), (-9.2, 4.6)]; back = [(5.6, 3.4), (6.0, 0), (5.2, -3.6), (-5.2, -3.6), (-6.0, 0), (-5.6, 3.4)]
    for i in range(6):
        j = (i + 1) % 6; a, b, c, d = np.array([*lip[i], -33.]), np.array([*lip[j], -33.]), np.array([*back[j], -17.]), np.array([*back[i], -17.])
        for u in range(3):
            for v in range(3): f = lambda s, t: (a + (b - a) * s) * (1 - t) + (d + (c - d) * s) * t; q = np.array([f(u / 3 + .01, v / 3 + .01), f((u + 1) / 3 - .01, v / 3 + .01), f((u + 1) / 3 - .01, (v + 1) / 3 - .01), f(u / 3 + .01, (v + 1) / 3 - .01)]); rad = q.mean(0) * [1, 1, 0]; q = outward(q, rad); many(m, 'hull' if v else 'graphite', q[None], .4, .1, .1); many(m, 'dark', (q[::-1] - unit(rad) * .35)[None], .1, .05, .1)
        m.add(rail([a, b], .9, .9, .2, 0), 'steel')
    for x in (-5.4, -1.8, 1.8, 5.4): m.add(rbox(.35, 8.6, 9, .08, 1), 'graphite', (x, -.3, -27))
    m.add(prism([(-6, -3.6), (6, -3.6), (6, 3.4), (-6, 3.4)], .6, .1, 1), 'black', (0, 0, -18.2)); m.part('glow_mouth', (0, 0, -18)); quads(m, 'glow_heat', np.array([outward(np.array([(x - .5, y - .12, -18.6), (x + .5, y - .12, -18.6), (x + .5, y + .12, -18.6), (x - .5, y + .12, -18.6)]), -EZ) for x in np.arange(-5, 5.1, 1.5) for y in (-2.2, 0, 2.2)])); m.body()
    for s in (-1, 1):
        for z, r in ((-7.5, 4.3), (3.2, 4.7), (14, 4.3)):
            c = np.array([s * 10.2, .4, z]); m.add(lathe([(math.sin(t) * r, -math.cos(t) * r) for t in np.linspace(.12, math.pi - .12, 20)], 40, 0), 'hull_pale' if z != 3.2 else 'steel', c)
            for y in (-.68, 0, .68): m.add(band(math.sqrt(1 - y * y) * r + .12, .4, .5, 48, .08), 'graphite', c + [0, y * r, 0])
            m.add(rail([c, c - [s * 5, 0, 0]], 1.6, 1.4, .2, 0), 'graphite')
        m.add(tube([(s * 8.6, 4.2, -10), (s * 9.4, 5.2, -6), (s * 9.4, 5.4, 13), (s * 6, 4.6, 19)], .45, 10, 2, 4), 'brass'); m.add(rail([(s * 13.4, -.6, -12), (s * 13.6, -.6, 18)], .9, 1.4, .2, 0), 'graphite')
    for i, (x, y, r) in enumerate(((-3.2, 0, 2.5), (3.2, 0, 2.5), (0, 3.4, 1.4), (0, -3.2, 1.4))): engine(m, i + 1, (x, y, 24.6), r)
    m.save()
def forge():
    """Skeletal foundry, 78 m: a lattice frame, a glowing furnace, four arms that grip rock."""
    m = ModX('forge', 'ext', 3, reach=3, lift=.03, one=True); g = m.rng; R0 = [(-7.5, -6), (7.5, -6), (7.5, 6), (-7.5, 6)]
    for x, y in R0: truss(m, (x, y, -26), (x, y, 30), 2.0, 22, .16, 'graphite')
    for z in (-26, -12, 2, 16, 30):
        for i in range(4): m.add(rail([(*R0[i], z), (*R0[(i + 1) % 4], z)], 1.5, 1.5, .25, 0), 'hull')
        dress_up(m, [(x, 6.9, z) for x in (-5, 0, 5)], [EY] * 3, EX, ['box', 'tank', 'duct', 'valve'], (1.2, 2))
    for k, z in enumerate(np.arange(-8.5, 9, 2.1)): m.add(lathe([(4.6, -.7), (5.2, -.6), (5.2, .6), (4.6, .7)], 44, .1), 'graphite' if k % 2 else 'steel', (0, 0, z), rot=(90, 0, 0))
    m.add(lathe([(0, -9.6), (4.7, -9.6), (4.9, -9), (4.9, -8.6)], 44, .1), 'hull', rot=(90, 0, 0)); m.add(lathe([(4.9, 8.6), (4.9, 9), (4.7, 9.6), (0, 9.6)], 44, .1), 'hull', rot=(90, 0, 0)); m.part('glow_furnace'); m.add(lathe([(4.3, -8.8), (4.3, 8.8)], 44, 0), 'glow_heat', rot=(90, 0, 0)); m.body()
    for a in np.arange(8) / 8 * tau: c = np.array([math.cos(a) * 5.6, math.sin(a) * 5.6, 0]); m.add(rail([c + [0, 0, -9.5], c + [0, 0, 9.5]], .7, .5, .1, 0), 'hull')
    P = shell(m, OCT, C_((14, 6.4), (30, 6.0), (36, 4.6)), C_((14, 5.2), (36, 4.0)), C_((14, 5.2), (36, 4.0)), np.linspace(15, 36, 9), dict(hull=.6, hull_pale=.2, graphite=.2)); sprinkle(m, P, 46, ['vent', 'box', 'duct', 'pipes', 'mast', 'tank'], (1, 2)); windows(m, P, 26, test=lambda p, q: abs(q[1]) < .8)
    for x in (-3.2, 0, 3.2):
        for y in (-3, 0, 3):
            for z in np.arange(-24, -11.5, 2.8):
                if g.random() < .8: m.add(rbox(2.6, 2.5, 2.4, .15, 1), g.choice(['steel', 'foil', 'copper', 'graphite'], p=[.5, .15, .1, .25]), (x, y, z))
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        a, b, c, d = np.array([sx * 7.5, sy * 6, -27]), np.array([sx * 14.5, sy * 10, -34]), np.array([sx * 12.5, sy * 8.6, -45]), np.array([sx * 5.2, sy * 3.4, -51]); m.part(f'mv_arm{i + 1}', a)
        for p, q, w in ((a, b, 2.2), (b, c, 1.9), (c, d, 1.5)): m.add(rail([p, q], w, w * 1.1, .3, 0), 'hull'); m.add(rail([p + (q - p) * .15 + [0, sy * w * .55, 0], p + (q - p) * .85 + [0, sy * w * .55, 0]], w * .5, .4, .1, 0), 'hull_pale')
        for p, r in ((a, 1.9), (b, 1.8), (c, 1.5)): m.add(lathe([(0, -r), (r, -r), (r * 1.1, -r * .7), (r * 1.1, r * .7), (r, r), (0, r)], 28, .12), 'steel', p, R=look((sy, -sx, 0)))
        m.piston(a + [0, 0, -1], b + (c - b) * .35, .5); m.add(prism([(-.9, 0), (.9, 0), (.3, 3.6), (-.1, 4.0)], 1.0, .15, 1), 'steel', d, R=look(unit([-sx * .7, -sy * .5, -.5]))); m.body()
    for i, (x, y) in enumerate(((-2.8, -1.6), (2.8, -1.6), (0, 2.4))): engine(m, i + 1, (x, y, 36.6), 2.2)
    m.save()
def cradle():
    """Quarantine laboratory, 46 m: sealed spheres on thin necks round a spine."""
    m = ModX('cradle', 'ext', 4, reach=3, lift=.03, one=True); truss(m, (0, 0, -22), (0, 0, 14), 2.4, 18, .14, 'steel'); m.add(tube([(0, 0, -22), (0, 0, 16)], .8, 16, 0), 'hull_pale')
    for k, z in enumerate((-15, -6, 3)):
        for i in range(4):
            a = i / 4 * tau + k * .4; r = 3.3 if (i + k) % 2 else 2.7; w = np.array([math.cos(a), math.sin(a), 0]); c = w * 7.6 + EZ * z; m.add(lathe([(math.sin(t) * r, -math.cos(t) * r) for t in np.linspace(.1, math.pi - .1, 22)], 40, 0), 'hull_pale', c, R=look(w)); m.add(tube([w * .8 + EZ * z, w * 4.7 + EZ * z], .55, 14, 0), 'steel')
            for q in (-.5, .5): m.add(band(math.sqrt(1 - q * q) * r + .08, .3, .35, 44, .06), 'graphite', c + w * q * r, R=look(w))
            m.add(lathe([(1.3, 0), (1.3, .5), (.9, .8), (0, .8)], 24, .06), 'graphite', c + w * (r - .3), R=look(w)); u = np.array([-math.sin(a), math.cos(a), 0]); quads(m, 'glow_win', np.array([outward(np.array(q), u) for q in rows_of_windows(c + u * (r + .02), EZ, w, u, 1, 4, .4, .3, .6)]))
    P = shell(m, OCT, C_((10, 3.2), (16, 4.0), (22, 3.0)), C_((10, 3.0), (16, 3.6), (22, 2.8)), C_((10, 3.0), (22, 2.8)), np.linspace(10, 22, 6), dict(hull=.5, hull_pale=.3, graphite=.2)); sprinkle(m, P, 18, ['vent', 'box', 'dish', 'mast'], (1, 1.6)); windows(m, P, 10)
    for i, x in enumerate((-1.7, 1.7)): engine(m, i + 1, (x, 0, 22.5), 1.5)
    m.save()
def seedrunner():
    """Long-range scout, 34 m: a needle with a sensor crown and probe racks."""
    m = ModX('seedrunner', 'ext', 5, reach=2, lift=.02, one=True); P = shell(m, OCT, C_((-17, .25), (-8, .9), (2, 1.5), (10, 1.9), (15, 1.3)), C_((-17, .2), (-8, .8), (2, 1.2), (10, 1.5), (15, 1.1)), C_((-17, .2), (2, 1.0), (10, 1.3), (15, 1.0)), np.linspace(-17, 15, 15), dict(hull_pale=.6, hull=.25, graphite=.15), h=(.03, .08), b=.02, wide=.5); sprinkle(m, P, 26, ['vent', 'hatch', 'duct', 'fins', 'box'], (.35, .7)); windows(m, P, 5, test=lambda p, q: p[2] > 0)
    for i in range(3):
        a = i / 3 * tau + math.pi / 2; u = np.array([math.cos(a), math.sin(a), 0]); m.add(rail([u * 1.2 + EZ * 6, u * 4.2 + EZ * 11, u * 4.2 + EZ * 14.5], .5, .22, .05, .5, 3), 'graphite'); engine(m, i + 1, u * 4.2 + EZ * 15, .8); m.add(lathe([(0, -2.2), (.5, -1.9), (.75, -1), (.75, .6), (.5, 1)], 24, .04), 'hull', u * 4.2 + EZ * 13.6, rot=(90, 0, 0))
        for k in range(3): m.add(lathe([(0, -.7), (.2, -.6), (.24, .4), (0, .6)], 14, 0), 'steel', u * 1.7 + EZ * (-3 + k * 1.9), rot=(90, 0, 0))
    engine(m, 4, (0, 0, 15.4), .9)
    for a in np.arange(5) / 5 * tau: m.add(tube([(0, 0, -16.5), (math.cos(a) * 1.4, math.sin(a) * 1.4, -19)], .03, 5, 0), 'steel')
    m.save()
def lantern():
    """Relay, 26 m: two great dishes on a slim mast and a bright beacon."""
    m = ModX('lantern', 'ext', 6, reach=2, lift=.02, one=True); truss(m, (0, 0, -9), (0, 0, 9), 1.3, 12, .08, 'steel'); P = shell(m, OCT, C_((-3, 1.5), (4, 1.8), (9, 1.2)), C_((-3, 1.3), (9, 1.1)), C_((-3, 1.3), (9, 1.1)), np.linspace(-3, 9, 7), dict(hull=.5, hull_pale=.3, graphite=.2), h=(.03, .1), b=.02, wide=.6); sprinkle(m, P, 14, ['vent', 'box', 'duct', 'mast'], (.5, .9)); windows(m, P, 5)
    for s in (-1, 1):
        o = np.array([s * 2.2, 0, -5.5]); D = look((s * .75, .2, -.65)); m.add(rail([(0, 0, -4.5), o], .5, .5, .08, 0), 'graphite'); prof = [(.4 + 5.6 * t, 1.98 * t * t) for t in np.linspace(0, 1, 12)]; m.add(lathe([(a, b + .12) for a, b in prof[::-1]], 48, 0), 'hull_pale', o + D @ [0, .5, 0], R=D); m.add(lathe(prof, 48, 0), 'graphite', o + D @ [0, .5, 0], R=D)
        for a in np.arange(12) / 12 * tau: m.add(tube([o + D @ np.array([math.cos(a) * q[0], .42 + q[1], math.sin(a) * q[0]]) for q in prof[::2]], .06, 5, 0), 'steel')
        for a in np.arange(3) / 3 * tau: m.add(tube([o + D @ np.array([math.cos(a) * 3.8, 1.5, math.sin(a) * 3.8]), o + D @ np.array([0, 4.6, 0])], .05, 5, 0), 'steel')
        m.add(lathe([(.4, 4.3), (.5, 4.6), (.3, 5), (0, 5)], 16, 0), 'steel', o, R=D)
    m.add(lathe([(.5, 0), (.5, .4), (.3, .6)], 20, .03), 'graphite', (0, 1.4, 2)); m.add(tube([(0, 1.8, 2), (0, 5.6, 2)], .1, 8, 0), 'steel'); m.part('glow_beacon', (0, 5.8, 2)); m.add(lathe([(math.sin(t) * .3, -math.cos(t) * .3) for t in np.linspace(.1, 3.04, 10)], 18, 0), 'glow_white', (0, 5.8, 2)); m.body()
    for i, x in enumerate((-.7, .7)): engine(m, i + 1, (x, 0, 9.4), .62)
    m.save()
def warden():
    """Escort, 38 m: broad and low, all shield in front."""
    m = ModX('warden', 'ext', 7, reach=2.4, lift=.02, one=True); S = [(-.5, -1), (.5, -1), (1, -.1), (.86, .35), (.4, 1), (-.4, 1), (-.86, .35), (-1, -.1)]; P = shell(m, S, C_((-14, 3.4), (-4, 5.6), (10, 6.2), (18, 4.6)), C_((-14, 1.6), (0, 3.0), (10, 3.2), (18, 2.4)), C_((-14, 1.6), (0, 2.4), (18, 2.0)), np.linspace(-14, 18, 13), dict(hull=.6, hull_pale=.25, graphite=.15), h=(.05, .16)); sprinkle(m, P, 44, ['hatch', 'vent', 'box', 'duct', 'mast', 'fins', 'dome'], (.7, 1.3)); windows(m, P, 16, test=lambda p, q: abs(q[1]) < .85)
    for s in (-1, 1):
        for y0, y1, z in ((.4, 4.4, -16.5), (-3.8, .1, -17)): many(m, 'hull_pale' if y0 > 0 else 'hull', outward(np.array([(s * .2, y0, z - 1.6), (s * .2, y1, z - .4), (s * 6.4, y1 * .8, z + 2.6), (s * 7.4, y0, z + 2.2)]), -EZ)[None], .5, .16, .5)
        m.add(rail([(s * 3.5, 0, -13), (s * 3.8, 0, -16)], 1.2, 1.0, .15, 0), 'graphite'); m.add(rail([(s * 6.4, -.2, 0), (s * 7.6, -.4, 6), (s * 7.6, -.4, 16)], 1.3, 1.5, .2, 1, 3), 'graphite'); engine(m, 2 + (s > 0), (s * 7.6, -.4, 16.6), 1.0)
    engine(m, 1, (0, .2, 18.6), 1.7); m.save()
if __name__ == '__main__':
    A = ['harvester', 'forge', 'cradle', 'seedrunner', 'lantern', 'warden']
    for w in ([a for a in sys.argv[1:] if a in A] or A): globals()[w]()

"""Fuel: a zigzag of deck squeezed between wound-fibre spheres twice Noah's height, with more above and below.
A crossing, so both ends are plain and straight."""
from kit import *; from dress import *; from parts_starboard import *
m = Mod('fuel_tanks', 22, 83); g = m.rng; W = F(m)
VX = [(0, 0), (0, 2.1), (.95, 4.5), (-.85, 7.9), (.95, 11.3), (-.85, 14.7), (.78, 17.8), (0, 19.9), (0, 22)]; r = Route(m, VX); s_ = r.z_to_s; HW = .725; ZW0, ZW1 = 2.02, 19.98

# ================================================================ the deck: straight runs, hard corners
PT = np.array([(x, 0, z) for x, z in VX], float); D = np.diff(PT, axis=0); D /= np.linalg.norm(D, axis=1, keepdims=True); NS = np.stack([D[:, 2], np.zeros(len(D)), -D[:, 0]], 1)      # NS points to starboard
def mitre(i):
    if i == 0: return NS[0]
    if i == len(PT) - 1: return NS[-1]
    b = unit(NS[i - 1] + NS[i]); return b / (b @ NS[i])
EDGE = {sd: np.array([PT[i] + mitre(i) * HW * sd for i in range(len(PT))]) for sd in (-1, 1)}
def edge(sd, i, t, out=0.0, y=0.0): return EDGE[sd][i] + (EDGE[sd][i + 1] - EDGE[sd][i]) * t + NS[i] * sd * out + [0, y, 0]
def yaw(i): return math.degrees(math.atan2(D[i][0], D[i][2]))
for i in range(len(PT) - 1):
    L = np.linalg.norm(PT[i + 1] - PT[i]); k = max(1, int(round(L / 1.75))); cut = [0] + [(j + 1) / k + g.uniform(-.04, .04) for j in range(k - 1)] + [1]
    for a, b in zip(cut, cut[1:]):
        q = [edge(1, i, a, -.012), edge(1, i, b, -.012), edge(-1, i, b, -.012), edge(-1, i, a, -.012)]; c = np.mean(q, 0); poly = [(p[0], -p[2]) for p in (c + (p - c) * (1 - .009 / np.linalg.norm(p - c)) for p in q)]; m.add(prism(poly, .040, .006, 2), 'deck', (0, -.020, 0), rot=(-90, 0, 0)); m.bolts([p + (c - p) * .11 for p in q], Y, .013, .003)
    if i in (2, 4, 5): p = (edge(1, i, .5) + edge(-1, i, .5)) / 2 + NS[i] * .42 * (1 if i % 2 else -1); m.add(rbox(.038, .003, .20, .001, 1), 'amber', p + [0, .0015, 0], rot=(0, yaw(i) + 3, 0))
for sd in (-1, 1): m.add(rail([p + [0, -.035, 0] for p in EDGE[sd]], .055, .085, .012, .02, 2), 'steel'); m.add(rail([p * [1, 1, 1] - mitre(i) * sd * .20 + [0, -.16, 0] for i, p in enumerate(EDGE[sd])], .10, .20, .014, .02, 2), 'graphite')
for i in range(1, len(PT) - 2):
    for t in (.2, .5, .8): p = PT[i] + (PT[i + 1] - PT[i]) * t; m.add(rbox(1.9, .12, .14, .016), 'graphite', p - [0, .24, 0], rot=(0, yaw(i), 0)); m.add(rail([p + NS[i] * -.7 - [0, .28, 0], p + NS[i] * -.35 - [0, 1.3, 0], p - [0, 2.6, 0]], .08, .10, .012, .1), 'graphite'); m.add(rail([p + NS[i] * .7 - [0, .28, 0], p + NS[i] * .35 - [0, 1.3, 0], p - [0, 2.6, 0]], .08, .10, .012, .1), 'graphite')
for x, rr, mt in ((-.35, .05, 'brass'), (-.1, .07, 'foil'), (.2, .045, 'steel')): m.add(tube([p - [0, .42, 0] + mitre(i) * x for i, p in enumerate(PT)], rr, 12, .25), mt)

# ================================================================ the tanks
tau4 = math.pi / 2
class Tank:
    def __init__(s, c, R, hero=False, look_=90.0, n=0, ribs=16, seg=None):
        s.c, s.R, s.n = np.asarray(c, float), R, n; seg = seg or (104 if hero else 44); M = rotm(g.uniform(-30, 30), g.uniform(0, 360), g.uniform(-30, 30)); m.add(ball(R, seg), 'fibre', s.c, R=M)
        for i in range(ribs):      # wound tows: flat ribbons on great circles, all leaning differently
            w_ = g.uniform(.07, .20); h = .0035 + .0045 * g.random(); Q = rotm(0, g.uniform(0, 360), 0) @ rotm(g.uniform(-74, 74), 0, 0); m.add(loop_lathe([(R - .01, -w_ / 2), (R + h, -w_ / 2 * .9), (R + h, w_ / 2 * .9), (R - .01, w_ / 2)], 100 if hero else 48, 0), 'fibre', s.c, R=Q, wear=.2)
    def at(s, az, el, off=0.0): a, e = math.radians(az), math.radians(el); d = np.array([math.cos(e) * math.sin(a), math.sin(e), math.cos(e) * math.cos(a)]); return s.c + d * (s.R + off)
    def out(s, az, el): return unit(s.at(az, el) - s.c)
    def frame(s, az, el=0.0, off=0.0, part=None):
        """+z away from the tank, +y up along its side."""
        z = s.out(az, el); x = unit(np.cross(Y, z)); return F(m, s.at(az, el, off), R=np.column_stack([x, np.cross(z, x), z]), part=part)
    def belt(s, h=.27, hero=True):
        R = s.R; sg = 128 if hero else 52; m.add(loop_lathe([(R - .06, -h / 2), (R + .045, -h / 2), (R + .062, -h / 2 + .02), (R + .062, h / 2 - .02), (R + .045, h / 2), (R - .06, h / 2)], sg, .006, n=2), 'steel', s.c)
        if hero: [m.add(loop_lathe([(R + .058, y - .010), (R + .070, y - .008), (R + .070, y + .008), (R + .058, y + .010)], sg, .003), 'gun', s.c) for y in (-h * .40, h * .40)]
    def block(s, az, w=.20, h=.40, mat='pale', amber=False):
        f = s.frame(az, 0, .02); f.add(prism(octo(w, h, .035), .13, .018, 3), mat, (0, 0, .055)); f.bolts([(0, v, .12) for v in (-h * .34, h * .34)], r=.017); f.add(rbox(w * .55, h * .36, .02, .006), 'graphite', (0, 0, .118))
        for sx in (-1, 1): f.add(rbox(.07, .21, .075, .012), 'steel', (sx * (w / 2 + .05), 0, .045)); f.bolts([(sx * (w / 2 + .055), 0, .083)], r=.014)
        if amber: s.frame(az - 7, 0, .0635).add(rbox(.042, .20, .004, .001, 1), 'amber')
        return f
    def pipes(s, az, el1=36, jog=7, n=3, up=True, rr=.014, mt='steel', fit=True):
        """Thin lines from a belt block over the tank's shoulder."""
        sg = 1 if up else -1; e0 = math.degrees(.21 / s.R); k = 57.3 / s.R
        for i in range(n):
            o = (i - (n - 1) / 2) * .062 * k; P = [s.at(az + o, sg * e0, .045), s.at(az + o, sg * (e0 + 5 + (n - i if jog > 0 else i) * 1.6), .04)] + [s.at(az + o + jog * q, sg * (e0 + 9 + (n - i if jog > 0 else i) * 1.6), .04) for q in (.35, .7)] + [s.at(az + o + jog, sg * (e0 + 13 + (n - i if jog > 0 else i) * 1.6), .04)] + [s.at(az + o * .8 + jog, sg * e, .04) for e in np.linspace(e0 + 20, el1, 5)]; m.add(tube(P, rr, 9 if fit else 6, .06), mt)
            if not fit: continue
            union(W, P[0] - (P[1] - P[0]) * .02, P[1] - P[0], rr * 1.12, L=3.4); q = P[-3]; m.add(lathe([(rr, -.03), (rr * 1.9, -.03), (rr * 1.9, .03), (rr, .03)], 14, .003), 'brass', q, R=look(P[-2] - P[-3]))
        return az + jog, sg * el1
    def boss(s, az, el, r0=.15):
        f = s.frame(az, el, -.005); f.add(lathe([(0, 0), (r0, 0), (r0, .030), (r0 * .92, .042), (r0 * .66, .042), (r0 * .62, .06), (r0 * .62, .15), (r0 * .56, .17), (0, .17)], 44, .005), 'brass', R=LZ); [f.add(bolt(.011, .009), 'steel', (math.cos(a) * r0 * .82, math.sin(a) * r0 * .82, .042), R=LZ) for a in np.linspace(0, tau, 10, endpoint=False)]; f.add(lathe([(r0 * .63, .08), (r0 * .67, .085), (r0 * .67, .115), (r0 * .63, .12)], 40, .002), 'steel', R=LZ); return f
    def straps(s, azs, lo=-66, hi=-6, mat='graphite', w=.17):
        for a in azs: P = [s.at(a, e, .035) for e in np.linspace(hi, lo, 12)]; m.add(rail(P, w, .07, .012, 0), mat); f = s.frame(a, hi - 4, .05); f.add(prism(octo(w * 1.3, .22, .03), .09, .014, 3), 'pale'); f.bolts([(0, v, .045) for v in (-.06, .06)], r=.015)
    def pole(s, up=1):
        f = F(m, s.c, R=rotm(0 if up > 0 else 180, 0, 0)); R = s.R; f.add(lathe([(0, R + .06), (.16, R + .06), (.20, R + .04), (.36, R - .01), (.42, R - .05), (.0, R - .05)], 48, .008), 'gun'); f.add(lathe([(.10, R + .06), (.14, R + .06), (.14, R + .11), (.10, R + .11)], 32, .004), 'brass')
GAP = .50; RR = 2.2; CY = 1.16
H = []
for n, i in enumerate((2, 3, 4, 5, 6)):
    sd = -1 if VX[i][0] > 0 else 1; x = VX[i][0] + sd * (HW + GAP + RR); t = Tank((x, CY, VX[i][1]), RR, True, 90 if sd < 0 else -90, n + 1, 20); t.belt(); f0 = 90 if sd < 0 else -90; t.f0 = f0; t.sd = sd; t.pole(); t.straps([f0 + a for a in (-62, -24, 24, 62, 150, 210)]); H.append(t)
    for a, mt, am in ((-44, 'pale', True), (21, 'pale', False), (52, 'graphite', True)): t.block(f0 + a, .20 if a != 21 else .24, .42, mt, am)
    a1, e1 = t.pipes(f0 - 44, 38, 9); t.boss(a1, e1 + 6, .15); a2, e2 = t.pipes(f0 + 21, 52, -8, 3 if n % 2 else 2); t.boss(a2 + 5, e2 + 6, .12) if n % 2 else None; t.pipes(f0 + 21, 40, 8, 3, False)
    t.pipes(f0 + 52, 60, 6, 2); [m.add(tube([t.at(f0 + a, e, .03) for e in np.linspace(6, 84, 16)], .011, 8, 0), 'steel') for a in (-80, -26, 34, 84)]
    # the fill gauge: a stack of small lights beside the block, and a spinning boil-off pump on the belt
    q = t.frame(f0 - 10, 0, .062); q.add(prism(octo(.34, .19, .03), .05, .010, 3), 'graphite', (0, 0, .02)); [F(m, q(-.126 + k * .036, 0, .048), R=q.R, part=f'glow_level_{n + 1}_{k + 1}').add(rbox(.022, .085, .006, .002, 1), 'glow_amber') for k in range(8)]; q.add(rbox(.30, .008, .008, .002, 1), 'steel', (0, .056, .048)); q.add(rbox(.30, .008, .008, .002, 1), 'steel', (0, -.056, .048))
    q = t.frame(f0 + 5, 0, .06); q.add(prism(octo(.36, .34, .05), .12, .016, 3), 'pale', (0, .01, .05)); fl = q.mover(f'mv_fly_{n + 1}', (0, .01, .15)); fl.add(torus(.115, .016, 56, 10), 'steel'); [fl.add(rbox(.022, .20, .012, .004), 'steel', rot=(0, 0, a)) for a in (0, 60, 120)]; fl.add(lathe([(0, -.03), (.034, -.03), (.034, .03), (.02, .042), (0, .042)], 24, .003), 'brass', R=LZ); fl.add(rbox(.024, .024, .02, .003), 'amber', (0, .115, .004)); q.add(lathe([(.135, .0), (.155, 0), (.155, .05), (.135, .05)], 48, .004), 'graphite', (0, .01, .11), R=LZ); gauge(q.sub((.0, .27, .06)), .062, f'mv_needle_{n + 1}'); q.pipe([(0, .17, .05), (0, .23, .05)], .012, 'brass')
SECOND = [((-4.75, .75, 7.9), 2.25), ((4.75, 1.55, 4.3), 2.2), ((4.8, .7, 11.3), 2.3), ((-4.7, 1.5, 14.7), 2.25), ((4.7, 1.3, 17.75), 2.15), ((-5.6, 3.9, 11.2), 2.0), ((5.7, 4.2, 7.8), 2.1), ((-5.6, 4.2, 4.6), 1.9), ((5.6, 4.1, 14.6), 2.0),
          ((1.3, 5.25, 5.2), 2.3), ((-1.35, 5.35, 8.8), 2.35), ((1.35, 5.25, 12.6), 2.35), ((-1.2, 5.3, 16.4), 2.3), ((-1.6, -4.6, 6.2), 2.5), ((1.9, -4.3, 9.7), 2.4), ((-1.8, -4.5, 13.2), 2.5), ((1.7, -4.4, 16.6), 2.4), ((2.0, -4.4, 4.0), 2.2), ((-5.0, -3.4, 10.6), 2.4), ((5.2, -3.5, 13.0), 2.4)]
for i, (c, R) in enumerate(SECOND):
    t = Tank(c, R, False, ribs=6); up = c[1] > 3; f0 = math.degrees(math.atan2(-c[0], (11 - c[2]) * .3))
    if i < 5: t.belt(.25, False); [t.block(f0 + a, .22, .42, 'pale' if k else 'graphite', k == 0) for k, a in enumerate((-22, 20))]; t.pipes(f0 + 20, 46, -8, 3, fit=False); t.pipes(f0 - 22, 34, 7, 2, False, fit=False); t.boss(f0 + 12, 50, .14); t.straps((f0 - 40, f0 + 44))
    elif up: t.pole(-1); [m.add(tube([t.at(a0 + k * 1.6, e, .03) for e in np.linspace(-82, 6, 14)], .014, 6, 0), 'steel') for a0 in (40, 160, 280) for k in (0, 1, 2)]; t.belt(.22, False)
    else: t.belt(.2, False); [m.add(tube([t.at(a0 + k * 1.8, e, .03) for e in np.linspace(4, 84, 12)], .016, 6, 0), 'brass' if k == 1 else 'steel') for a0 in (20, 200) for k in (0, 1, 2)]; t.pole(1)

# ================================================================ kerbs, saddles and plumbing in the gaps between tanks
def kerb(sd, i, t0, t1, mat='graphite', h=.36, lamp=None):
    L = np.linalg.norm(EDGE[sd][i + 1] - EDGE[sd][i]) * (t1 - t0); f = F(m, edge(sd, i, (t0 + t1) / 2, .05), rot=(0, yaw(i) + (-90 if sd > 0 else 90), 0)); f.add(prism([(0, -.10), (0, h * .62), (-.06, h), (-.24, h), (-.24, -.10)], L, .014, 3), mat, R=SIDE); f.add(rail([(-L / 2 + .03, h * .2, .004), (L / 2 - .03, h * .2, .004)], .03, .02, .006, 0), 'steel')
    if L > .7: f.panel(L * .5, h * .34, (L * .14 * sd, h * .36, .001), mat='pale' if mat != 'pale' else 'graphite', t=.012, seam=False, amber=.5 if g.random() < .5 else 0)
    if lamp is not None: m.lamp(edge(sd, i, lamp, .035, .155), yaw(i) + (90 if sd > 0 else -90))
    return f
kerb(1, 1, .32, .98, 'graphite', .36, .62); kerb(1, 2, .02, .34, 'pale'); kerb(-1, 2, .70, .99, 'graphite', .36, .86); kerb(-1, 3, .01, .30, 'pale', .36); kerb(1, 3, .70, .99, 'pale', .36); kerb(1, 4, .01, .30, 'graphite', .36, .15); kerb(-1, 4, .70, .99, 'graphite'); kerb(-1, 5, .01, .32, 'graphite', .36, .17); kerb(1, 5, .68, .99, 'pale'); kerb(1, 6, .02, .66, 'graphite', .36, .34); kerb(-1, 1, .02, .40, 'pale', .40)
def cluster(i, sd, z, hgt, mat, n=0):
    """What stands in the pocket outside a corner: a pale faceted housing, a manifold with brass unions, risers to the tanks above."""
    c = EDGE[sd][i] + np.array([sd * .12, 0, 0]); f = F(m, c, rot=(0, -90 * sd, 0)); f.add(prism([(-.02, .05), (-.02, hgt - .20), (-.12, hgt), (-.62, hgt), (-.62, .05)], 1.10, .022, 3), mat, (0, 0, -.18), R=SIDE); f.panel(.72, hgt * .52, (0, hgt * .46, -.199), mat='graphite' if mat == 'pale' else 'pale', inset=.06, amber=.3); f.add(rbox(.045, hgt * .5, .006, .002, 1), 'amber', (.46, hgt * .46, -.196))
    b = f.sub((0, hgt, -.50)); b.add(prism(octo(.62, .20, .03), .20, .014, 3), 'steel', (0, .10, 0)); b.bolts([(x, .10, .10) for x in (-.25, .25)], r=.014)
    for k in range(4):
        x = -.195 + k * .13; b.add(prism(octo(.10, .13, .018), .22, .010), 'pale' if k % 2 else 'graphite', (x, .11, .01)); union(b, (x, .20, .0), Y, .021, L=2.8); e = b(x, .26, .0); zq = (k - 1.5) * .085; P = [e, e + [0, .42 + .07 * k, 0], e + [sd * .09, .74 + .07 * k, zq * .5], e + [sd * .09, 2.2, zq * .5], e + [-sd * .10, 2.9 + .07 * k, zq], e + [-sd * .10, 5.2, zq]]; m.add(tube(P, .021, 12, .14), 'steel' if k != 1 else 'copper'); [m.add(lathe([(.021, -.022), (.034, -.022), (.034, .022), (.021, .022)], 14, .003), 'brass', P[2] + [0, y, 0]) for y in (.06, 1.0)]
    m.add(prism(octo(.42, .07, .015), .05, .008), 'graphite', c + [sd * (.68 + .09), hgt + 1.35, 0], rot=(0, 90, 0)); m.add(prism(octo(.42, .07, .015), .05, .008), 'graphite', c + [sd * (.68 + .09), hgt + 2.1, 0], rot=(0, 90, 0))
    for x in (-.40, .40): b.add(lathe([(0, 0), (.055, 0), (.06, .02), (.06, .22), (.04, .26), (.02, .27), (.02, .34), (0, .34)], 26, .005), 'brass' if x < 0 else 'gun', (x, -.02, .02))
    return f
for i, hgt, mt in ((2, 1.02, 'pale'), (3, .88, 'graphite'), (4, 1.06, 'graphite'), (5, .92, 'pale'), (6, 1.0, 'graphite')): cluster(i, 1 if VX[i][0] > 0 else -1, VX[i][1], hgt, mt)
for i in (2, 3, 4, 5, 6):       # frost-wrapped feed line that dips under the deck from tank to tank
    a, b = H[i - 2].c, (H[i - 1].c if i < 6 else H[i - 2].c + [2.5, 0, 2]); duct(W, [a + [0, -RR - .12, 0], a + [0, -RR - .5, .3], (a + b) / 2 + [0, -RR - .75, 0], b + [0, -RR - .5, -.3], b + [0, -RR - .12, 0]], .13, bend=.5, dent=.008, bands=1.6, ties=0, ends=False, sides=16)

# ================================================================ plain straight ends, and the bulkheads that open onto the hall
for a, b in ((0, s_(ZW0)), (s_(ZW1), r.L)): r.floor(s0=a, s1=b, under=True) if False else None; r.skirt(-1, a, b); r.skirt(1, a, b)
def passage(z0, z1):
    for sd in (-1, 1):
        f = F(m, (sd * (HW + .06), 0, (z0 + z1) / 2), rot=(0, -90 * sd, 0)); L = z1 - z0
        for k in range(2): x = (k - .5) * L / 2; mt = 'pale' if (k + (sd > 0)) % 2 else 'graphite'; f.add(prism([(-.02, .30), (.0, .5), (.0, 1.35), (-.12, 1.60), (-.12, 2.1), (.02, 2.35), (.02, 2.62), (-.7, 2.62), (-.7, .30)], L / 2 - .016, .018, 3), mt, (x, 0, 0), R=SIDE); f.panel(L / 2 * .7, .62, (x, .94, .001), mat='graphite' if mt == 'pale' else 'pale', inset=.05, amber=.3 if k else 0); f.vent(L / 2 * .5, .22, (x, 1.84, -.118)); f.bolts([(x + a_ * L * .2, 2.48, .02) for a_ in (-1, 1)], r=.015)
        f.pipe([(-L / 2, 1.66, -.04), (L / 2, 1.66, -.04)], .03, 'brass', clamps=2, ends=False)
    m.add(prism([(-.9, 2.58), (.9, 2.58), (.75, 2.95), (-.75, 2.95)], z1 - z0, .02), 'graphite', (0, 0, (z0 + z1) / 2)); m.panel(.7, .9, (0, 2.578, (z0 + z1) / 2), rot=(90, 0, 0), mat='graphite', amber=.3); m.add(tube([(.45, 2.52, z0), (.45, 2.52, z1)], .04, 14, 0), 'steel'); m.add(tube([(-.5, 2.50, z0), (-.5, 2.50, z1)], .055, 14, 0), 'foil')
passage(.02, ZW0 - .10); passage(ZW1 + .10, 21.98)
for z, s in ((ZW0, 1), (ZW1, -1)):
    f = F(m, (0, 0, z), rot=(0, 0 if s > 0 else 180, 0)); f.add(skin(ring_rect(17, 15, 160, (0, .2)), flat, ring_rect(1.86, 3.22, 160, (0, -.30), .42), .22, 8, .02), 'graphite', (0, 1.25, .08)); f.add(skin(ring_rect(2.42, 3.76, 120, (0, -.30), .62), flat, ring_rect(1.80, 3.16, 120, (0, -.30), .41), .16, 3, .02), 'pale', (0, 1.25, .16)); o = ring_rect(2.13, 3.48, 120, (0, -.30), .52); f.bolts([(o[k][0], o[k][1] + 1.25, .16) for k in range(3, 120, 6)], r=.017); f.add(rail([(-.90, -.02, .0), (-.90, 2.0, .0), (-.52, 2.50, .0), (.52, 2.50, .0), (.90, 2.0, .0), (.90, -.02, .0)], .06, .34, .014, .05, 3), 'steel')
    for a in np.arange(-6, 7, 2.0): f.add(rail([(a, -6.5, .12), (a, 7.4, .12)], .16, .12, .02, 0), 'graphite') if abs(a) > 1.5 else None
    seal(m, 2.0, z0=0.0, x=5.45) if s > 0 else [m.add(rbox(.08, 7.4, 2.0, .01, 1), 'dark', (sx * 5.45, 1.23, 21)) for sx in (-1, 1)] + [m.add(rbox(10.9, .08, 2.0, .01, 1), 'dark', (0, 4.95, 21)), m.add(rbox(10.9, .06, 2.0, .01, 1), 'black', (0, -2.48, 21))]
for sx in (-1, 1):       # the hall itself
    for k, z in enumerate(np.arange(ZW0 + 1.12, ZW1, 2.24)): m.add(prism(octo(2.2, 14.6, .2), .12, .02), 'dark', (sx * 8.2, .4, z), rot=(0, -90 * sx, 0)); m.add(rail([(sx * 8.0, -6.6, z + 1.12), (sx * 8.0, 6.2, z + 1.12), (sx * 6.4, 7.6, z + 1.12)], .3, .34, .03, .4), 'dark')
m.add(rbox(16.6, .1, 18.2, .02, 1), 'dark', (0, 7.75, 11)); m.add(rbox(16.6, .1, 18.2, .02, 1), 'dark', (0, -6.9, 11))

burn(m, 1)          # outside of it all: sides, roof and floor. The two ends are the bulkheads the passages go through, and stay open there
plating(m, -8.1, 8.1, 2.2, 19.8, (0, 7.695, 0), np.column_stack([(1., 0, 0), (0, 0, 1.), (0, -1., 0)]), seed=44, size=(1.5, 2.3), part='hull_glass_roof')
for x_ in (-1, 1): m.add(rbox(.08, 15.3, 18.2, 0, 1), 'dark', (x_ * 8.6, .45, 11), rnd=.4)
for y_ in (-7.24, 8.14): m.add(rbox(17.3, .08, 18.2, 0, 1), 'dark', (0, y_, 11), rnd=.5)
for z_ in (2.06, 19.94): m.add(rbox(17.3, 1.6, .06, 0, 1), 'dark', (0, -6.55, z_), rnd=.6)          # below the bulkheads
for k_, z_ in enumerate(np.arange(3.2, 19.5, 2.6)): m.add(rbox(16.2, .34, .10, .012, 1), 'graphite', (0, -6.68, z_), rnd=(k_ * .37) % 1); m.add(rbox(16.2, .04, .26, .008, 1), 'graphite', (0, -6.50, z_), rnd=(k_ * .37) % 1)
for x_, r_, mt_ in ((-5.2, .30, 'dark'), (-2.1, .16, 'steel'), (.9, .22, 'graphite'), (3.4, .12, 'copper'), (5.9, .26, 'dark')): m.add(tube([(x_, -6.48 + r_, 2.0), (x_, -6.48 + r_, 20.0)], r_, 14, 0), mt_, rnd=.3)
# ---- lamps, lights, markers
m.lamp(edge(-1, 0, .5, .035, .165), -90); m.lamp(edge(1, 7, .5, .035, .165), 90)
def head(n, p, to, **k):
    p = np.asarray(p, float); f = F(m, p, R=look(np.asarray(to, float) - p)); f.add(lathe([(0, -.15), (.07, -.15), (.11, -.05), (.125, .05), (.105, .05), (.08, .0), (0, -.02)], 28, .005), 'graphite'); F(m, p, R=f.R, part=f'glow_tank_{n}').add(disc(.082, .01, 28), 'glow_lamp'); m.add(tube(hang(p - f.R @ [0, .15, 0], p + [0, 1.4, 0], .05, 8), .012, 7, 0), 'rubber'); aim(m, f'spot_{n}', p + f.R @ [0, .05, 0], to, **k)
head(1, (.55, 2.72, 3.1), H[0].at(75, 24), energy=2.6, range=5, angle=60, color='#ffe2c0'); head(2, (-.45, 2.74, 6.3), H[1].at(-100, 24), energy=2.6, range=5, angle=60, color='#ffd9b0'); head(3, (.6, 2.74, 13.0), H[3].at(-110, 26), energy=2.6, range=5, angle=60, color='#ffe2c0'); head(4, (-.35, 2.74, 9.6), H[2].at(110, 24), energy=2.4, range=5, angle=58, color='#ffd2a0'); head(5, (-.35, 2.74, 16.4), H[4].at(110, 26), energy=2.4, range=5, angle=58, color='#ffd9b0')
m.mark('omni_up', (0, 3.2, 11), energy=.5, range=8, color='#caa680', fog=0); m.mark('omni_down', (0, -1.6, 9), energy=.55, range=6, color='#ff9d4c', fog=0)
m.mark('probe_a', (0, 1.6, 7), size=[9, 9, 11]); m.mark('probe_b', (0, 1.6, 15.5), size=[9, 9, 11]); m.mark('snd_tanks', (0, 1.4, 11), cue='hum_tanks', db=1, range=18)
p = H[1]; f = p.frame(p.f0 - 30, 0, .06); hand(m, 'hand_tank', f(0, .03, .015), f.R @ [-.9, .1, 0], f.R[:, 2]); m.mark('use_tank', (-.62, 0, 7.7), (0, -90, 0)); m.mark('view_tank', (-.70, 1.62, 7.1), (4, -118, 0)); m.mark('fx_steam_1', H[0].at(60, 48, .2), kind='steam'); m.mark('fx_steam_2', H[2].at(120, 50, .2), kind='steam')
m.mark('weld_a', H[1].at(-70, -4, .02), euler(look(H[1].out(-70, -4)) @ rotm(-90, 0, 0))); m.mark('weld_b', H[2].at(66, 3, .02), euler(look(H[2].out(66, 3)) @ rotm(-90, 0, 0))); m.mark('perch_01', edge(1, 6, .4, .16, .37))
ways(m, 'a', [(.45, 0, .4), (.45, 0, 1.9)] + [EDGE[1 if VX[i][0] > 0 else -1][i] * [.82, 1, 1] for i in (2, 3, 4, 5, 6)] + [(.45, 0, 20.1), (.45, 0, 21.6)], links={3: ['way_b1']})
ways(m, 'b', [H[1].at(-100, e, .0) for e in (-14, 8, 34, 62)], 'wall', np.array([H[1].out(-100, e) for e in (-14, 8, 34, 62)]), links={0: ['way_a4']}); chunk(m); m.save()

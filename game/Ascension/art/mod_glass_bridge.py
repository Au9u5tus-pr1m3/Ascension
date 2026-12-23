"""
The glass bow. A faceted lantern of glass and polished bars, its floor included, with the chair's rail down the middle.
Two wedge desks by the door, four sunken round consoles further out, lamp posts, and behind it all the ship's own machinery holding the glass.
"""
from parts_bow import *
from parts_bow import _head, _scr
m = Mod('glass_bridge', 28, 5); g = m.rng; UP = np.array([0, 1., 0])
# stations: z, half floor, half waist, waist height, half roof, roof height
S = [(0, 4.3, 5.7, 2.3, 3.3, 5.0), (-6, 5.1, 6.7, 2.4, 4.0, 5.3), (-12, 5.6, 7.3, 2.45, 4.4, 5.45), (-18, 5.6, 7.3, 2.45, 4.4, 5.45), (-23.5, 4.5, 5.7, 2.3, 3.3, 5.1), (-28, 3.0, 3.7, 2.05, 2.0, 4.25)]
KEEL = [(.80, -1.15), (.82, -1.35), (.84, -1.5), (.84, -1.5), (.80, -1.3), (.70, -.85)]
def ring(i): z, f, w, wy, r, ry = S[i]; k, ky = KEEL[i]; return dict(fl=np.array([-f, 0, z]), fr=np.array([f, 0, z]), wl=np.array([-w, wy, z]), wr=np.array([w, wy, z]), rl=np.array([-r, ry, z]), rr=np.array([r, ry, z]), kl=np.array([-f * k, ky, z]), kr=np.array([f * k, ky, z]))
G = [ring(i) for i in range(6)]; E = [('fl', 'wl'), ('wl', 'rl'), ('rl', 'rr'), ('rr', 'wr'), ('wr', 'fr'), ('fl', 'kl'), ('kl', 'kr'), ('kr', 'fr')]; f5 = G[5]
xs = lambda z: float(np.interp(-z, [-s[0] for s in S], [s[1] for s in S])); mid = lambda p: np.array([0, 2.3, p[2]])

# ---------------------------------------------------------------- the glass
m.part('mv_glass')
for a, b in zip(G, G[1:]):
    for p, q in E: m.add(pane([a[p], a[q], b[q], b[p]]), 'glass')
for P in (('fl', 'fr', 'wr', 'wl'), ('wl', 'wr', 'rr', 'rl'), ('kl', 'kr', 'fr', 'fl')): m.add(pane([f5[k] for k in P]), 'glass')
# ---------------------------------------------------------------- the frame: polished bars, a line of light along each
def inn(a, b): c = (np.asarray(a) + b) / 2; return mid(c) - c
KR = (1.7, .80, .80, .80, .92, 1.05)
for i, R in enumerate(G):
    for p, q in E:
        low = p[0] == 'k' or q[0] == 'k'; m.part('mv_keel' if low else 'body'); bar_at(m, R[p], R[q], inn(R[p], R[q]), KR[i] * (.8 if low else 1), fast=0 if low else 1.9)
    for k in R: low = k[0] == 'k'; m.part('mv_keel' if low else 'body'); hub_at(m, R[k], mid(R[k]) - R[k] + ([0, 0, -1.2] if i == 5 else 0), (1.5 if i == 0 else 1.0) * (.8 if low else 1))
    if i < 5:
        for k, r in (('wl', 1.12), ('wr', 1.12), ('rl', 1.12), ('rr', 1.12), ('fl', 1.0), ('fr', 1.0), ('kl', .8), ('kr', .8)): m.part('mv_keel' if k[0] == 'k' else 'body'); bar_at(m, R[k], G[i + 1][k], inn(R[k], G[i + 1][k]), r, fast=0 if k[0] == 'k' else 1.9)
        m.part('body')
        for p, q in (('fl', 'wl'), ('fr', 'wr')):                          # one slim leaning mullion in each lower side pane
            a, b = R[p] * .5 + G[i + 1][p] * .5, R[q] * .38 + G[i + 1][q] * .62; n = unit(mid(a) - a); m.add(tube([a + n * .012, b + n * .012], .0095, 12, 0), 'chrome'); [m.add(lathe([(.009, 0), (.018, 0), (.018, .03), (.013, .04), (.009, .04)], 16, .001), 'gun', p_ + n * .012, R=look(d)) for p_, d in ((a, b - a), (b, a - b))]
# ---------------------------------------------------------------- the glass floor in its fine grid, laid out to the frame above
zs = [0, -3, -6, -9, -12, -15, -18, -20.75, -23.5, -28]; XL = (-2.15, -.62, .62, 2.15)
def strip(a, b, w=.020): m.part('body'); m.add(rail([np.array(a) + [0, -.006, 0], np.array(b) + [0, -.006, 0]], w, .016, .003, 0), 'chrome')
for z in zs[1:-1]: strip((-xs(z), 0, z), (xs(z), 0, z))
for x in XL: z1 = -28 if xs(-28) > abs(x) else -28; strip((x, 0, 0), (x, 0, z1))
for z in zs[1:-1]:
    for x in XL: m.part('body'); m.add(lathe([(.034, -.012), (.034, .001), (.030, .004), (0, .004)], 24, .001), 'chrome', (x, 0, z)); m.add(_scr(.011), 'gun', (x, .0035, z))
m.part('mv_floor_glass')
for z0, z1 in zip(zs, zs[1:]):
    for x0, x1 in zip((-9,) + XL, XL + (9,)): c = lambda x, z: np.array([np.clip(x, -xs(z), xs(z)), -.012, z]); m.add(pane([c(x0, z0), c(x1, z0), c(x1, z1), c(x0, z1)]), 'glass_floor')
m.body(); m.solid(Piece([(-7, 0, 1), (7, 0, 1), (7, 0, -29), (-7, 0, -29)], [(0, 1, 2), (0, 2, 3), (0, 2, 1), (0, 3, 2)]))
for s in (-1, 1):
    for a, b in zip(G, G[1:]): q = np.array([-.35, 0, 0]); V = [(p[0] * s, y, p[2]) for p in (a['fr'] + q, b['fr'] + q) for y in (0, 2.6)]; m.solid(Piece(V, [(0, 1, 3), (0, 3, 2), (0, 3, 1), (0, 2, 3)]))
m.solid(rbox(7, 3, .2, 0), (0, 1.5, -27.4)); [m.solid(rbox(4.6, 3, .3, 0), (x, 1.5, .15)) for x in (-3.25, 3.25)]; [m.solid(rbox(3.3, 3, .5, 0), (x, 1.5, -.22)) for x in (-2.95, 2.95)]

# ---------------------------------------------------------------- the chair's rail
m.part('zone_rail')
for x in (-.36, .36):
    m.add(rail([(x, -.012, -1.3), (x, -.012, -25.6)], .105, .030, .006, 0), 'gun'); m.add(rail([(x, .010, -1.34), (x, .010, -25.56)], .030, .024, .004, 0), 'gun'); m.add(rail([(x, .0245, -1.30), (x, .0245, -25.60)], .052, .015, .005, 0), 'chrome'); m.add(rail([(x * .845, .0045, -1.5), (x * .845, .0045, -25.4)], .007, .005, .001, 0), 'glow_amber')
    for z in np.arange(-1.6, -25.5, -.75): [m.add(_scr(.0090), 'steel', (x + d, .003, z)) for d in (-.040, .040)]
m.add(rail([(0, -.012, -1.3), (0, -.012, -25.6)], .100, .028, .006, 0), 'gun'); tooth = rbox(.058, .017, .026, .003, 1)
for z in np.arange(-1.40, -25.5, -.052): m.add(tooth, 'steel', (0, .0095, z), wear=.8)
for x in (-.043, .043): m.add(rail([(x, .006, -1.34), (x, .006, -25.56)], .010, .020, .002, 0), 'gun')
for z in np.arange(-1.55, -25.6, -1.5):
    m.add(prism(octo(.98, .075, .016), .018, .004), 'gun', (0, -.030, z), rot=(-90, 0, 0)); [m.add(lathe([(.017, 0), (.017, .004), (.013, .007), (0, .007)], 20, .001), 'chrome', (x, -.021, z)) for x in (-.455, .455)]
for z, d in ((-1.34, 1), (-25.56, -1)):                                  # a buffer at each end of the run
    for x in (-.36, .36): m.add(prism(octo(.10, .060, .016), .09, .008, 3), 'graphite', (x, .035, z + d * .02)); m.add(lathe([(0, 0), (.020, 0), (.020, .010), (.014, .013), (.014, .040), (.021, .044), (.021, .056), (0, .058)], 24, .0015), 'rubber', (x, .042, z - d * .025), R=look((0, 0, -d))); m.add(hoop(.023, .005, .007, 24, .001), 'glow_amber', (x, .042, z - d * .036), R=look((0, 0, -d)))

# ---------------------------------------------------------------- desks, consoles, lamps
for s, fills in ((-1, ['drive', 'nav', 'knobs', 'screens']), (1, ['screens', 'nav', 'knobs', 'drive'])):
    m.part('zone_desk_' + 'lr'[s > 0]); c = np.array([s * 1.0, 0, -1.6]); wedge(m, c, s, 16, 80, 2.75, fills, int(s > 0)); P = lambda a, r, y: c + [s * math.sin(math.radians(a)) * r, y, -math.cos(math.radians(a)) * r]
    ax = lambda a: np.array([s * math.cos(math.radians(a)), 0, math.sin(math.radians(a))]); [lightbar(m, P(a, 3.085, 1.198), P(a, 2.93, 1.43), P(a, 2.64, .90), ax(a), .54, 'spot_desk_' + 'lr'[s > 0] if a == 40 else None, energy=1.15, range=2.0, angle=62, color='#ffd2a0', fog=0, shadow=0) for a in (24, 40, 56)]
    m.mark('omni_desk_' + 'lr'[s > 0], P(40, 2.36, .50), energy=.42, range=1.7, color='#ff9c48'); m.mark('omni_desk2_' + 'lr'[s > 0], P(40, 2.50, 1.32), energy=.22, range=1.3, color='#ffb060')
for i, (x, z, R, h, fc) in enumerate(((-3.75, -10.2, 1.25, .80, 204.7), (3.75, -10.2, 1.25, .80, 155.3), (-3.5, -19.6, .82, .78, 191), (3.5, -19.6, .82, .78, 169))):
    m.part(f'zone_ring_{i + 1}'); ringconsole(m, (x, 0, z), R, fc, h=h); m.solid(lathe([(0, 0), (R * 1.15, 0), (R * 1.15, 1.2), (0, 1.2)], 16, 0), (x, 0, z)); m.mark(f'omni_ring{i + 1}', (x, .86 * h / .8, z), energy=.62 if R > 1 else .40, range=2.7 if R > 1 else 1.9, color='#ff9f4c')
m.part('zone_posts')
for x, z in ((-4.45, -5.6), (4.45, -5.6), (-5.10, -15.2), (5.10, -15.2), (-3.4, -24.6), (3.4, -24.6)): lamppost(m, x, z, 1.46 if z > -6 else 1.12)

# ---------------------------------------------------------------- the back wall: the ship takes hold of the glass
m.part('zone_back'); W = lambda x, y, z=0: np.array([x, y, z], float)
for s in (-1, 1): Q = [(1.0, -.1), (4.5, -.1), (5.9, 2.3), (3.4, 5.1), (0, 5.1), (0, 2.5), (.75, 2.5), (1.0, 2.2)]; m.add(prism([(s * a, b) for a, b in (Q if s > 0 else Q[::-1])], .34, .02, 2), 'dark', (0, 0, .20))
for s in (-1, 1):
    for x0, x1, y0, y1, k in ((1.30, 2.70, 3.10, 3.92, 0), (2.78, 4.10, 2.94, 3.66, 1), (4.18, 5.30, 2.60, 3.20, 0), (1.30, 2.56, 4.02, 4.86, 1), (2.64, 3.62, 3.76, 4.50, 0), (1.30, 2.72, 1.52, 2.96, 0), (2.80, 4.00, 1.52, 2.36, 1), (4.10, 5.06, .84, 2.10, 0), (.30, 1.16, 4.60, 4.94, 1)):
        m.panel(x1 - x0, y1 - y0, (s * (x0 + x1) / 2, (y0 + y1) / 2, .030), rot=(0, 180, 0), mat='graphite' if k else 'dark', t=.020, c=.07, inset=.05 if k else 0, br=.010); m.add(rail([(s * (x1 + .04), y0, .02), (s * (x1 + .04), y1, .02)], .035, .06, .008, 0), 'gun')
    for x, y, w, h in ((3.42, 3.30, .46, .26), (1.72, 3.52, .40, .30), (4.58, 1.45, .44, .60)): m.vent(w, h, (s * x, y, .006), rot=(0, 180, 0))
P = [W(-4.40, -.02), W(-5.78, 2.31), W(-3.34, 5.02), W(3.34, 5.02), W(5.78, 2.31), W(4.40, -.02)]; sc = lambda k, z: [W(p[0] * k, 2.4 + (p[1] - 2.4) * k, z) for p in P]
m.add(rail(sc(.985, -.02), .34, .30, .028, .08, 3), 'graphite'); m.add(rail(sc(.925, -.10), .24, .10, .014, .08, 3), 'gun'); m.add(rail(sc(.900, -.20), .020, .020, .004, .08, 3), 'chrome'); m.add(rail(sc(.958, -.195), .012, .010, .002, .08, 3), 'glow_amber')
for a, b in zip(sc(.985, -.19), sc(.985, -.19)[1:]):
    n = int(np.linalg.norm(b - a) / .42)
    for i in range(n): q = a + (b - a) * (i + .5) / n; m.add(_head(.017), 'steel', q, R=look((0, 0, -1)))
D = [W(-1.17, -.05), W(-1.17, 2.02), W(-.68, 2.62), W(.68, 2.62), W(1.17, 2.02), W(1.17, -.05)]; dk = lambda dx, dy, z: [W(p[0] * (1 + dx), p[1] + (dy if p[1] > 1 else 0), z) for p in D]     # the door's own frame
m.add(rail(dk(.03, .03, -.10), .46, .27, .026, .08, 4), 'graphite'); m.add(rail(dk(-.085, -.07, -.10), .50, .055, .012, .07, 4), 'pale'); m.add(rail(dk(-.112, -.095, -.33), .016, .016, .004, .07, 4), 'chrome'); m.add(rail(dk(-.055, -.045, -.345), .012, .010, .002, .07, 4), 'glow_amber'); m.add(rail(dk(.14, .12, -.06), .32, .06, .012, .08, 4), 'gun')
for s in (-1, 1):
    d = F(m, (s * 1.205, 0, -.333), rot=(0, 180, 0)); d.panel(.155, .52, (0, 1.42, 0), mat='pale', c=.03, amber=.4 if s > 0 else 0); d.panel(.155, .34, (0, .86, 0), mat='graphite', c=.03); display(d, .10, .070, 'rows' if s > 0 else 'level', (0, 1.80, 0), 'gun'); [d.add(_head(.015), 'steel', (0, y, 0), R=LZ) for y in (.52, 1.08)]
    m.add(plate(.36, .15, .05, .03, .010), 'gun', (s * .945, 2.345, -.35), rot=(0, 180, s * 50.6)); [m.add(_head(.015), 'steel', (s * .945 + s * k * .635, 2.345 - k * .773, -.378), R=look((0, 0, -1))) for k in (-.12, .12)]
lt = F(m, (0, 2.655, -.335), rot=(0, 180, 0)); lt.panel(.86, .17, (0, .0, 0), mat='pale', c=.035); display(lt, .30, .046, 'level', (0, 0, .032), 'gun'); [lt.add(_head(.012), 'steel', (x * .24, 0, .030), R=LZ) for x in (-1, 1)]
# a great bearing over the door, and four arms that carry the load of the bow out to its corners
H = np.array([0, 3.78, -.06]); hb = F(m, H, rot=(0, 180, 0)); hb.add(loop_lathe([(.44, -.10), (.80, -.10), (.80, .10), (.74, .16), (.52, .16), (.44, .10)], 96, .016), 'graphite', R=LZ); hb.add(loop_lathe([(.545, .15), (.705, .15), (.690, .195), (.560, .195)], 96, .008), 'steel', R=LZ); hb.add(hoop(.735, .014, .02, 96, .004), 'brass', (0, 0, .165), R=LZ); hb.add(hoop(.53, .010, .014, 96, .002), 'glow_amber', (0, 0, .172), R=LZ); hb.add(lathe([(.46, -.02), (.40, .02), (.40, .09), (.34, .12), (.30, .12)][::-1], 72, .006), 'gun', R=LZ); hb.add(loop_lathe([(.305, .02), (.385, .02), (.385, .085), (.305, .085)], 72, .02), 'winding', R=LZ)
hb.add(lathe([(0, .14), (.15, .14), (.19, .11), (.19, .0), (0, .0)][::-1], 56, .008), 'graphite', R=LZ); hb.add(lathe([(0, .152), (.10, .150), (.118, .142), (.118, .12), (0, .12)][::-1], 48, .002), 'glow_lamp', R=LZ); [hb.add(rbox(.30, .030, .035, .008), 'gun', (math.cos(a) * .245, math.sin(a) * .245, .115), rot=(0, 0, math.degrees(a))) for a in np.radians([45, 135, 225, 315])]; [hb.add(_head(.018), 'steel', (math.cos(a) * .628, math.sin(a) * .628, .195), R=LZ) for a in np.linspace(0, tau, 20, endpoint=False)]; [hb.add(tube([(math.cos(a) * .035, math.sin(a) * .035 * 0 + (k - 1) * .06, .165), (math.cos(a) * .035 + .0, (k - 1) * .06, .165)], .004, 6, 0), 'gun') for k in () for a in ()]
[hb.add(rail([(-.125, y, .162), (.125, y, .162)], .012, .012, .003, 0), 'gun') for y in (-.06, 0, .06)]
def arm(a, b, w0=.36, w1=.24, mat='pale', z=-.16):
    a, b = np.array([a[0], a[1], z]), np.array([b[0], b[1], z]); y = unit(b - a); zz = np.array([0, 0, -1.]); f = F(m, a, R=np.column_stack([np.cross(y, zz), y, zz])); L = np.linalg.norm(b - a); f.add(prism([(-w0 / 2, 0), (w0 / 2, 0), (w1 / 2, L), (-w1 / 2, L)], .13, .016, 3), mat); f.add(prism([(-w0 / 2 - .03, .02), (w0 / 2 + .03, .02), (w1 / 2 + .03, L - .02), (-w1 / 2 - .03, L - .02)], .05, .010, 2), 'gun', (0, 0, -.03))
    n = max(2, int(L / .52))
    for i in range(n):
        t = (i + .5) / n; ww = w0 + (w1 - w0) * t; h = L / n - .11; f.add(prism(octo(ww - .10, h, .05), .012, .004), 'dark', (0, t * L, .062)); f.add(prism([(-(ww - .15) / 2, -h / 2 + .03), (-(ww - .15) / 2 + .035, -h / 2 + .03), ((ww - .15) / 2, h / 2 - .03), ((ww - .15) / 2 - .035, h / 2 - .03)][::1], .022, .005), mat, (0, t * L, .062)); [f.add(_head(.010), 'steel', (x * (ww / 2 - .026), t * L + yy, .065), R=LZ) for x in (-1, 1) for yy in (-h / 2, h / 2)]
    for q, r in ((0, w0 * .60), (L, w1 * .66)): f.add(lathe([(0, -.10), (r, -.10), (r, .055), (r * .92, .085), (r * .62, .085), (r * .58, .070), (0, .070)], 44, .008), 'graphite', (0, q, .02), R=LZ); f.add(lathe([(0, 0), (r * .46, 0), (r * .46, .03), (r * .36, .045), (0, .045)], 36, .004), 'chrome', (0, q, .088), R=LZ); f.add(hoop(r * .56, .012, .012, 40, .002), 'brass', (0, q, .094), R=LZ); [f.add(_head(.010), 'steel', (math.cos(k) * r * .77, q + math.sin(k) * r * .77, .104), R=LZ) for k in np.linspace(0, tau, 8, endpoint=False)]
    return f, L
for s in (-1, 1):
    arm((s * .62, 4.10), (s * 3.02, 4.74)); arm((s * .74, 3.42), (s * 5.12, 2.36)); arm((s * 1.62, 2.52), (s * 4.02, .34), .30, .24, 'graphite', -.10)
    m.piston((s * 1.05, 3.05, -.26), (s * 3.55, 2.46, -.26), .050, rod='chrome'); m.piston((s * 1.10, 4.42, -.22), (s * 2.45, 4.80, -.22), .038, rod='chrome')
    # low housings with things worth looking at above them, between the arms
    for i, (x, w) in enumerate(((2.12, 1.12), (3.36, 1.16))):
        f = F(m, (s * x, 0, -.10), rot=(0, 180, 0)); SR = np.column_stack([[0, 0, 1], [0, 1, 0], [-1, 0, 0]]); f.add(prism([(-.1, -.05), (.10, -.05), (.10, .06), (.15, .10), (.15, .52), (.05, .74), (-.1, .80)], w - .03, .014, 3), 'graphite' if i else 'pale', R=SR)
        f.panel(w * .52, .30, (-w * .18, .31, .152), mat='graphite' if i else 'pale', inset=.03, t=.014, amber=.35 if i else 0, c=.04); f.vent(w * .26, .25, (w * .27, .31, .155)); sl = F(m, (s * x, .632, -.202), rot=(0, 180, 0)).sub(rot=(-24.4, 0, 0)); display(sl, w * .26, .090, 'bars' if i else 'wave', (-w * .24, 0, .004), 'gun'); keys(sl, 6, 2, (w * .04, 0, .004), .028, .022); [dial(sl, .036, (w * .25 + k * .10, 0, .006)) for k in (0, 1)]; f.add(rail([(-w / 2 + .06, .015, .118), (w / 2 - .06, .015, .118)], .012, .010, .002, 0), 'glow_amber')
        BANKS[(4, 0, 5, 2)[i + (2 if s > 0 else 0)]](Frame(m, (s * x, -.20, -.52), 180), w - .10)
    # what runs between: fat ducts, cable looms, brass lines, all heading for the corners of the glass
    f = F(m); sb.duct(f, [(s * 1.62, 5.0, -.02), (s * 1.62, 4.86, -.14), (s * 2.9, 3.62, -.14), (s * 4.55, 3.62, -.12)], .115, 'foil', bend=.30, bands=.7, ties=.16, dent=.008)
    for k in range(5): m.pipe([(s * (1.50 + k * .075), 2.70 + k * .02, -.10 - .015 * (k % 2)), (s * (1.86 + k * .075), 3.02 + k * .05, -.11), (s * (3.4 + k * .06), 3.02 + k * .062, -.11), (s * (4.6 + k * .02), 3.10 + k * .085, -.05)], (.022, .016, .026, .016, .020)[k], ('brass', 'copper', 'steel', 'rubber', 'brass')[k], .16, 2)
    for k in range(7): m.add(tube(hang((s * (.55 + .05 * k), 4.72 - .02 * k, -.16), (s * (2.2 + .30 * k), 4.95 - (.10 * max(0, k - 3)), -.10), .18 + .05 * (k % 3)), .012 + .003 * (k % 2), 8, 0), 'rubber' if k % 3 else 'copper')
    m.lamp((s * 1.46, .205, -.245), 0); m.add(prism(octo(.34, .20, .03), .14, .010), 'gun', (s * 1.46, .205, -.17))
    # claws that close on the first ring of the glass
    for (x, y), an in (((4.36, .06), 60), ((5.62, 2.34), 0), ((3.30, 4.92), 48)):
        f = F(m, (s * x, y, -.22), R=rotm(0, 180, 0) @ rotm(0, 0, -s * an if s > 0 else an)); f.add(prism(octo(.42, .34, .07), .16, .018, 3), 'pale'); f.add(prism(octo(.30, .22, .05), .05, .010, 2), 'graphite', (0, 0, .095)); f.add(lathe([(0, 0), (.062, 0), (.062, .025), (.048, .038), (0, .038)], 36, .003), 'chrome', (0, 0, .118), R=LZ); [f.add(_head(.014), 'steel', (a * .165, b * .12, .080), R=LZ) for a in (-1, 1) for b in (-1, 1)]
        f.add(prism([(-.15, -.05), (.15, -.05), (.10, .05), (-.10, .05)], .52, .012, 3), 'pale', (0, .0, .30)); f.add(rbox(.12, .02, .40, .005), 'amber', (0, .052, .30))
m.mark('omni_wall_l', (-2.7, 2.3, -1.3), energy=.34, range=3.6, color='#ffc890'); m.mark('omni_wall_r', (2.7, 2.3, -1.3), energy=.34, range=3.6, color='#ffc890'); aim(m, 'spot_hub', (0, 3.78, -.30), (0, 0, -1.9), energy=2.4, range=5.5, angle=50, color='#ffd9ac', fog=.2)

# ---------------------------------------------------------------- markers and light
m.body(); m.mark('probe_a', (0, 2.2, -14), size=[16, 9, 30], intensity=1.0); m.mark('use_chair', (0, 0, -3.1), (0, 0, 0)); m.mark('chair_home', (0, 0, -3.6)); m.mark('chair_front', (0, 0, -23.6)); m.mark('use_view', (-2.0, 0, -25.4), (0, 0, 0)); m.mark('snd_a', (0, 1, -8), cue='bed_bridge', db=-6, range=40)
def fitting(at, to):
    at, to = np.asarray(at, float), np.asarray(to, float); d = unit(to - at); m.add(lathe([(0, -.10), (.030, -.10), (.034, -.09), (.034, -.02), (.046, .02), (.046, .035), (.040, .035), (.036, .010), (0, .010)], 32, .003), 'gun', at, R=look(d)); m.add(lathe([(0, 0), (.034, 0), (.034, .004), (0, .005)], 28, .001), 'glow_lamp', at + d * .014, R=look(d))
for n_, at, to, k in (('spot_l', (-4.05, 4.52, -.55), (-2.6, .8, -4.0), dict(energy=2.3, range=7, angle=40, color='#ffd9ac', fog=0)), ('spot_r', (4.05, 4.52, -.55), (2.6, .8, -4.0), dict(energy=2.3, range=7, angle=40, color='#ffd9ac', fog=0)), ('spot_m', (0, 5.20, -6.02), (0, 0, -3.5), dict(energy=2.6, range=8, angle=30, color='#ffe6c8', fog=0))): fitting(at, to); aim(m, n_, np.asarray(at) + unit(np.asarray(to, float) - at) * .05, to, **k)
fine(m).save()

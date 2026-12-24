"""The launch bay from outside: an armoured housing on the widest line of the hull, a deep lit throat, and the outer face of the door. Ship space, like ext_ark.py, which
leaves the hull open where the throat goes through. Built for starboard; Exterior.cs mirrors it to port, where the door is always shut.
Parts: housing, throat, mv_out_l (towards the bow) and mv_out_r, line_out_l and line_out_r on them, glow_throat, glow_guide_1..3."""
from ext_ark import *
import parts_bay as B
from parts_bay import OY, W, H, F
CUT_IN = 1.72; ZM = 72.0; X_IN, X_OUT, X_LEAF = 43.80, 47.90, 43.10            # the throat runs from X_IN to X_OUT; the outer face of the door stands at X_LEAF
Z0, Z1, E = 59.6, 84.4, 4.8                                     # full height between these, then down to the hull over E metres
#        on the hull behind B     shelf        chamfer        nose         chamfer       shelf          on the hull again
FULL = [(35.4, 8.42), (44.6, 6.30), (47.9, 4.30), (47.9, OY), (47.9, -6.10), (45.0, -8.40), (40.58, -9.0)]
END = [(35.4, 8.30), (39.6, 4.0), (43.4, .2), (45.8, -2.2), (44.11, -4.4), (42.3, -6.76), (40.58, -9.0)]
def sect(z):
    k = np.clip((Z0 - z) / E if z < Z0 else (z - Z1) / E, 0, 1); return np.array([[a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, z] for a, b in zip(FULL, END)])
def clad(m, part, a, b, c, d, nu, nv, mats, h=(.07, .22), gap=.05, jit=.22, down=.10, bev=.06, win=0.0, under='dark', holes=0.0, greeb=()):
    """Armour on a four-cornered face. a, b, c, d run round it anticlockwise as seen from outside; nu plates from a to b, nv from b to c."""
    g = m.rng; a, b, c, d = (np.asarray(q, float) for q in (a, b, c, d)); at = lambda u, v: (a + (b - a) * u) * (1 - v) + (d + (c - d) * u) * v; n = unit(np.cross(c - a, d - b)); Q = {k: [] for k in mats}; hh = {k: [] for k in mats}; names = list(mats); pr = np.array([mats[k] for k in names], float); pr /= pr.sum(); w = []
    vs = np.linspace(0, 1, nv + 1); vs[1:-1] += g.uniform(-.5, .5, nv - 1) * jit / nv; LU, LV = np.linalg.norm(b - a) + 1e-6, np.linalg.norm(d - a) + 1e-6
    for j in range(nv):
        us = np.linspace(0, 1, nu + 1); us[1:-1] += g.uniform(-1, 1, nu - 1) * jit / nu
        for i in range(nu):
            du, dv = gap / LU / 2, gap / LV / 2; P = np.array([at(us[i] + du, vs[j] + dv), at(us[i + 1] - du, vs[j] + dv), at(us[i + 1] - du, vs[j + 1] - dv), at(us[i] + du, vs[j + 1] - dv)]); k = names[g.choice(len(names), p=pr)]; q = g.uniform(*h); Q[k].append(P); hh[k].append(q); r = g.random(); e = P.mean(0)
            if r < .22: s = g.uniform(.55, .80); Q[k].append(e + (P - e) * s + n * q); hh[k].append(.08)
            elif r < .34: x, y = P[1] - P[0], P[3] - P[0]; s, t = g.uniform(.2, .4), g.uniform(.5, .8); Q.setdefault('dark', []).append(np.array([e + x * p * s / 2 + y * o * t / 2 for p, o in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) + n * q); hh.setdefault('dark', []).append(.05)
            if g.random() < win: al, up = unit(P[1] - P[0]), unit(P[3] - P[0]); w += rows_of_windows(e + n * (q + .02) + up * g.uniform(-.2, .2), al, up, n, int(g.integers(1, 3)), max(2, int(np.linalg.norm(P[1] - P[0]) / .62 * g.uniform(.4, .8))), rng=g, keep=g.uniform(.5, .95), lift=.03)
    for k in Q:
        if Q[k]: many(m, k, np.array(Q[k]), np.array(hh[k]), bev, down, part)
    if w: quads(m, 'glow_win', np.array(w), part)
    if under:      # follows the face, which may be twisted
        q = np.linspace(0, 1, 7); V = np.array([at(x, y) - n * down * .95 for y in q for x in q]); T = [t for j in range(6) for i in range(6) for t in ((j * 7 + i, j * 7 + i + 1, j * 7 + i + 8), (j * 7 + i, j * 7 + i + 8, j * 7 + i + 7))]; m.add(Piece(V, T), under, part=part, wear=0)
    if greeb: kinds, k, size = greeb; u, v = g.uniform(.08, .92, k), g.uniform(.12, .88, k); dress_up(m, np.array([at(p, q) for p, q in zip(u, v)]) + n * .16, np.repeat(n[None], k, 0), EZ, kinds, size, part)
    return n
def housing(m):
    p = 'housing'; m.part(p, (42, OY, ZM)); g = m.rng; HULL = dict(hull=.74, graphite=.16, hull_pale=.10); S0, S1 = sect(Z0), sect(Z1); T0, T1 = sect(Z0 - E), sect(Z1 + E)
    # seen from outside with the bow on the right: a is low towards the stern
    face = lambda i, j, za, zb, **k: clad(m, p, sect(zb)[j], sect(za)[j], sect(za)[i], sect(zb)[i], **k)
    zs = (Z0, 66.0, ZM, 78.0, Z1)
    for za, zb in zip(zs, zs[1:]):
        face(0, 1, za, zb, nu=2, nv=3, mats=HULL, win=.10, greeb=(['hatch', 'vent', 'box', 'duct', 'fins', 'dome', 'pipes', 'step'], 4, (.7, 1.3))); face(1, 2, za, zb, nu=2, nv=2, mats=HULL, win=.0 if za > 65 and zb < 79 else .35); face(4, 5, za, zb, nu=2, nv=2, mats=HULL, win=.25); face(5, 6, za, zb, nu=2, nv=2, mats=dict(hull=.6, graphite=.4), win=.12, greeb=(['vent', 'box', 'pipes', 'valve', 'tank'], 2, (.7, 1.2)))
    for a, b, c in ((T0, S0, 1), (S1, T1, 0)):              # the ends run down onto the hull
        for i, (nu, nv) in enumerate(((3, 4), (3, 3), (3, 4), (3, 4), (3, 2), (3, 2))): clad(m, p, b[i + 1], a[i + 1], a[i], b[i], nu, nv, HULL, win=.12 if i in (1, 3) else 0, h=(.05, .16))
    # the nose: a broad face either side of the mouth
    for za, zb in ((Z0, 64.1), (79.9, Z1)): clad(m, p, (X_OUT, -6.10, zb), (X_OUT, -6.10, za), (X_OUT, 4.30, za), (X_OUT, 4.30, zb), 2, 5, dict(hull=.62, hull_pale=.24, graphite=.14), jit=.16)
    # trim along every edge of the block
    for i, (w, mt) in zip((1, 2, 4, 5), ((.42, 'graphite'), (.50, 'hull_pale'), (.50, 'hull_pale'), (.42, 'graphite'))):
        z = np.array([Z0 - E, Z0, 65.8, ZM, 78.2, Z1, Z1 + E]);
        for za, zb in zip(z, z[1:]): a, b = sect(za)[i], sect(zb)[i]; m.add(rail([a + (b - a) * .008, b - (b - a) * .008], w, w, w * .24, 0), mt, part=p)
    for z in (Z0, Z1): S = sect(z); m.add(rail(S[[0, 1, 2]], .46, .40, .09, .3, 3), 'graphite', part=p); m.add(rail(S[[2, 4]], .46, .40, .09, 0), 'graphite', part=p); m.add(rail(S[[4, 5, 6]], .46, .40, .09, .3, 3), 'graphite', part=p)
    # the lip of the mouth
    M = F(m, (X_OUT, OY, ZM), rot=(0, 90, 0), part=p); RR = lambda w, h, c: B.ring_rect(w, h, 160, cut=c)
    M.add(B.skin(RR(15.9, 10.44, 0), B.flat, RR(14.7, 8.9, 2.2), .55, 4, .06), 'graphite', (0, 0, .06)); M.add(B.skin(RR(15.2, 9.5, 2.45), B.flat, RR(14.0, 8.1, 1.95), .50, 4, .09), 'hull_pale', (0, 0, .40)); M.add(B.skin(RR(14.2, 8.3, 2.0), B.flat, RR(13.8, 7.9, 1.88), .70, 2, .05), 'steel', (0, 0, .28))
    o = RR(14.62, 8.82, 2.2)
    for k in range(0, 160, 4): M.add(bolt(.075, .055), 'steel', (o[k][0], o[k][1], .40), R=look((0, 0, 1)))
    for x0, x1, y in ((-5.0, 5.0, 4.36), (-5.0, 5.0, -4.36)):       # worn amber blocks along the top and the bottom
        for x in np.arange(x0 + .4, x1, .95): M.add(B.D.stripe(.42, .34, 1), 'amber', (x, y, .4035))
    for s in (-1, 1):
        for y in np.arange(-2.0, 2.1, .95): M.add(B.D.stripe(.34, .42, 0), 'amber', (s * 7.31, y, .4035))
        for y in (-2.6, 2.6): M.add(prism(octo(1.0, .62, .14), .42, .05, 2), 'graphite', (s * 7.30, y * 1.18, .46)); M.add(lathe([(0, 0), (.22, 0), (.24, .04), (.24, .16), (.18, .20), (0, .20)], 24, .012), 'steel', (s * 7.30, y * 1.18, .66), R=look((0, 0, 1)))
        # rams that pull the leaves, their backs showing through the armour
        for y in (-3.3, 3.0): m.add(prism(octo(3.4, .9, .2), .5, .08, 2), 'graphite', (X_OUT + .05, OY + y, ZM + s * 10.4), R=rotm(0, 90, 0), part=p); m.add(tube([(X_OUT + .36, OY + y, ZM + s * 8.95), (X_OUT + .36, OY + y, ZM + s * 11.8)], .15, 18, 0), 'steel', part=p); [m.add(band(.24, .11, .22, 22, .02), 'brass', (X_OUT + .36, OY + y, ZM + s * q), rot=(90, 0, 0), part=p) for q in (9.25, 10.4, 11.5)]
    # the glass over the mouth, where nobody stands
    a, b = np.array(FULL[1]), np.array(FULL[2]); al = np.array([0, 0, -1.]); up = unit(np.array([*(a - b), 0])); n = unit(np.cross(al, up)); c = np.array([*((a + b) / 2), ZM]) + n * .34; R = np.column_stack([al, up, n])
    m.add(prism(octo(8.6, 1.75, .42), .55, .09, 2), 'graphite', c - n * .10, R=R, part=p); m.add(prism(octo(8.0, 1.25, .3), .10, .03, 1), 'dark', c + n * .16, R=R, part=p); pane = [[c + n * .225 + al * (x - .58) - up * .46, c + n * .225 + al * (x + .58) - up * .46, c + n * .225 + al * (x + .58) + up * .46, c + n * .225 + al * (x - .58) + up * .46] for x in np.linspace(-3.15, 3.15, 6)]; quads(m, 'glow_win', np.array(pane), p, g.uniform(.2, .95, 6), big=True); [m.add(rail([c + n * .24 + al * x - up * .56, c + n * .24 + al * x + up * .56], .11, .14, .025, 0), 'steel', part=p) for x in np.linspace(-3.78, 3.78, 7)]; m.add(rail([c + n * .30 + up * .78 - al * 4.2, c + n * .30 + up * .78 + al * 4.2], .30, .5, .06, 0), 'hull_pale', part=p)
    dress_up(m, [(41.6, 7.2, 62.0), (42.4, 7.0, 82.6), (40.4, 7.4, 80.2)], np.repeat(EY[None], 3, 0), EZ, ['mast'], (1.2, 1.9), p); dress_up(m, [(41.2, 7.3, 65.2), (40.8, 7.4, 78.6)], np.repeat(EY[None], 2, 0), EX, ['dish'], (1.3, 1.6), p)
    # lamps that wash the block, each with its fitting: they stand off on short arms
    for i, (y, z) in enumerate(((5.4, 64.6), (5.4, 79.4))): m.add(rail([(X_OUT - .5, y - .6, z), (X_OUT + .9, y + .1, z), (X_OUT + 1.5, y - .3, z)], .14, .14, .03, .3, 3), 'steel', part=p); m.add(lathe([(0, -.10), (.20, -.10), (.30, .06), (.30, .20), (.25, .20), (.21, .08), (0, .08)], 18, .01), 'graphite', (X_OUT + 1.55, y - .42, z), R=look((-.55, -.85, 0)), part=p); m.mark(f'lamp_{i + 1}', (X_OUT + 1.9, y - 1.6, z), energy=2.2, range=9.5)
def throat(m):
    p = 'throat'; m.part(p, (45, OY, ZM)); g = m.rng; O, I = [np.array(B.mouth(q)) for q in (.70, .28)]; X = lambda q, x: np.array([x, OY + q[1], ZM - q[0]]); MT = dict(graphite=.62, dark=.26, hull=.12)
    for i in range(8):
        j = (i + 1) % 8; wide = np.linalg.norm(O[j] - O[i]) > 3; clad(m, p, X(I[j], X_IN), X(I[i], X_IN), X(O[i], X_OUT + .2), X(O[j], X_OUT + .2), 5 if wide and abs(O[i][1] - O[j][1]) < .1 else 3 if wide else 2, 2, MT, h=(.02, .07), gap=.045, bev=.022, under='dark')
    ring = lambda d, x: [X(q, x) for q in B.mouth(d)]
    for x, w, h, mt, d in ((X_IN + .10, .24, .22, 'steel', .24), (X_IN + 1.62, .46, .30, 'graphite', .40), (X_IN + 3.02, .46, .30, 'graphite', .55)): m.add(rail(ring(d, x), w, h, .05, .10, 2, closed=True), mt, part=p)
    # where the leaves run: floor, roof and the end of each pocket, so that nobody looks into the hull past their edges
    for y, s in ((OY + 3.98, -1), (OY - 3.98, 1)): m.add(rbox(1.9, .10, 27.6, .02, 1), 'dark', (42.95, y, ZM), part=p); [m.add(rail([(x, y + s * .09, ZM - 13.6), (x, y + s * .09, ZM + 13.6)], .12, .10, .02, 0), 'steel', part=p) for x in (42.55, 43.25)]
    for s in (-1, 1): m.add(rbox(1.9, 8.1, .12, .02, 1), 'dark', (42.95, OY, ZM + s * 13.8), part=p)
    F(m, (X_IN + .02, OY, ZM), rot=(0, -90, 0), part=p).add(B.skin(B.ring_rect(27.6, 8.06, 160), B.flat, B.ring_rect(W + .60, H + .60, 160, cut=CUT_IN), .10, 2, .02), 'dark')
    for a, b in ((-13.6, -6.55), (6.55, 13.6)): clad(m, p, (X_IN - .06, OY - 3.86, ZM + a), (X_IN - .06, OY - 3.86, ZM + b), (X_IN - .06, OY + 3.86, ZM + b), (X_IN - .06, OY + 3.86, ZM + a), 5, 5, dict(graphite=.6, dark=.28, hull=.12), h=(.01, .05), gap=.05, bev=.018, under='')
    # one ring of lamps, and the same light in short bars deeper out
    m.part('glow_throat', (45, OY, ZM)); q = np.array(B.mouth(.36))
    for x, fill in ((X_IN + .86, .80), (X_IN + 2.34, .46)):
        d = .36 if x < X_IN + 1 else .50; q = np.array(B.mouth(d))
        for i in range(8):
            a, b = X(q[i], x), X(q[(i + 1) % 8], x); L = np.linalg.norm(b - a); k = max(1, round(L / 1.55)); n = unit(np.array([x, OY, ZM]) - (a + b) / 2)
            for t in range(k):
                c = a + (b - a) * (t + .5) / k; hw = L / k * fill / 2; al = unit(b - a); Q = np.array([c - al * hw - EX * .055, c + al * hw - EX * .055, c + al * hw + EX * .055, c - al * hw + EX * .055]) + n * .135; Q = Q if np.cross(Q[2] - Q[0], Q[3] - Q[1]) @ n > 0 else Q[::-1]; m.add(Piece(Q, [[0, 1, 2], [0, 2, 3]], np.repeat(n[None], 4, 0)), 'glow_lamp'); m.add(rbox(.26, .16, hw * 2 + .16, .03, 1), 'graphite', c + n * .050, R=np.column_stack([EX, n, np.cross(EX, n)]), part=p)
    # chevrons of light on the nose that run into the mouth
    for i in range(3):
        m.part(f'glow_guide_{i + 1}', (X_OUT, OY, ZM))
        for s in (-1, 1):
            z = ZM + s * (8.45 + i * 1.30); P = np.array([(X_OUT + .30, OY - 1.5, z + s * .55), (X_OUT + .30, OY, z - s * .10), (X_OUT + .30, OY + 1.5, z + s * .55)]); m.add(rail(P, .16, .05, .012, 0), 'glow_amber'); m.add(rail(P - [.05, 0, 0], .34, .10, .025, 0), 'graphite', part=p)
    m.body()
def gallery(m):
    """The gallery over the bay as whoever flies in sees it: warm rooms behind its five panes. From the gallery itself nothing of this shows, it faces away. The numbers are those of mod_hangar.py."""
    m.part('gallery', (27.4, 1.9, ZM)); g = B.F(m, (26 + 1.42, 0, 64 + 8.0), rot=(0, -90, 0)); f = g.sub((0, .99, 0), rot=(-15.0, 0, 0)); Q = []
    for i in range(5):
        x = (i - 2) * 2.20; Q.append([f(x + .88, .20, -.19), f(x - .88, .20, -.19), f(x - .88, 1.56, -.19), f(x + .88, 1.56, -.19)])
    quads(m, 'glow_win', np.array(Q), 'gallery', np.array([.42, .71, .55, .83, .64]), big=True)
def door(m):
    """The face that space sees. Local x runs towards the bow here, so the outlines are turned round."""
    f = F(m, (X_LEAF, OY, ZM), rot=(0, 90, 0))
    for s in (-1, 1):
        n = 'lr'[s > 0]; q = f.mover('mv_out_' + n); B.leaf(q, s, .24, .30, True); m.parts['line_out_' + n] = B.Part(f.p, B.euler(f.R), 'mv_out_' + n); B.lines(F(m, f.p, R=f.R, part='line_out_' + n) if False else line(m, f, 'line_out_' + n), s, .24, True)
    m.parts['mv_out_pins'] = B.Part(f.p, B.euler(f.R), 'mv_out_l'); B.pins(line(m, f, 'mv_out_pins'), .24, True)
def line(m, f, name): q = F(m, f.p, R=f.R); q.k = name; return q
def make_bay():
    m = ModX('ark_bay', 'ext', 51, reach=3.2, lift=.03, one=True); housing(m); throat(m); gallery(m); door(m); m.save()
if __name__ == '__main__': make_bay()

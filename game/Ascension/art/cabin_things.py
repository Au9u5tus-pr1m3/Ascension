"""What stands in Noah's room: the curved wall of books, the chair, the bed, the rug, the long cabinet, and the small things on them. Called by mod_cabin.py."""
from parts_cabin import *
CLOTH = os.path.join(HERE, 'cabin_cloth.npz')      # folded and draped cloth, made once by cabin_drape.py

# ---------------------------------------------------------------- the wall of books
class Case:
    """The bookcase bends: it is built straight, a to the right, b up, c into the room, and then laid on its arc."""
    def __init__(s, S, E, sag):
        S, E = np.array(S, float), np.array(E, float); t = E - S; c = np.linalg.norm(t); t /= c; n = np.array([-t[1], t[0]]); n = n if n[1] < 0 else -n      # n points into the room (to the bow)
        s.R = c * c / (8 * sag) + sag / 2; s.C = (S + E) / 2 + n * (s.R - sag); s.u0 = unit(S - s.C); s.L = 2 * s.R * math.asin(c / 2 / s.R); th = math.atan2(s.u0[0] * (E - s.C)[1] - s.u0[1] * (E - s.C)[0], s.u0 @ (E - s.C)); s.sg = np.sign(th)
    def at(s, a, b, c=0): t = a / s.R * s.sg; u = np.array([s.u0[0] * math.cos(t) - s.u0[1] * math.sin(t), s.u0[1] * math.cos(t) + s.u0[0] * math.sin(t)]); p = s.C + u * (s.R - c); return np.array([p[0], b, p[1]])
    def rot(s, a): t = a / s.R * s.sg; u = np.array([s.u0[0] * math.cos(t) - s.u0[1] * math.sin(t), s.u0[1] * math.cos(t) + s.u0[0] * math.sin(t)]); T = np.array([-u[1], u[0]]) * s.sg; return np.column_stack([[T[0], 0, T[1]], [0, 1, 0], [-u[0], 0, -u[1]]])
    def bend(s, p):
        t = p.V[:, 0] / s.R * s.sg; c, n = np.cos(t), np.sin(t); u = np.stack([s.u0[0] * c - s.u0[1] * n, s.u0[1] * c + s.u0[0] * n], 1); T = np.stack([-u[:, 1], u[:, 0]], 1) * s.sg; q = s.C + u * (s.R - p.V[:, 2:3]); V = np.stack([q[:, 0], p.V[:, 1], q[:, 1]], 1); N = np.stack([T[:, 0] * p.N[:, 0] - u[:, 0] * p.N[:, 2], p.N[:, 1], T[:, 1] * p.N[:, 0] - u[:, 1] * p.N[:, 2]], 1); return Piece(V, p.T, N, p.W, p.U)

def volume(w, h, d, tile, bulge=.006):
    """One book, spine to +z: a cloth or leather case round a block of pages. The spine's picture is one tile of cabin_spines."""
    n = 7; x = np.linspace(-1, 1, n); z = (1 - x ** 2) * bulge; X = x * (w / 2 - .0012); tx, ty = tile % 8, tile // 8; out = []; y = np.array([-h / 2, h / 2])
    def wall(P, uv=None):
        P = np.asarray(P, float); k = len(P); V = np.stack([np.column_stack([P[:, 0], np.full(k, v), P[:, 1]]) for v in y]); U = np.zeros((2, k, 2)); q = (P[:, 0] / w + .5) if uv else np.zeros(k)
        for r in range(2): U[r, :, 0] = (tx + .02 + q * .96) / 8 if uv else -1 - np.arange(k) * .1; U[r, :, 1] = (ty + (.985 if r == 0 else .015)) / 4 if uv else y[r]
        return grid(V, U=U.reshape(-1, 2))
    out.append(wall(np.column_stack([X, z]), True)); t = .0026; e = .0035
    for s in (-1, 1): P = [(s * (w / 2 - .0012), 0), (s * (w / 2 - .0026), -.0045), (s * w / 2, -.009), (s * w / 2, -d), (s * (w / 2 - t), -d), (s * (w / 2 - t), -.004)]; out.append(wall(P if s > 0 else P[::-1]))
    rim = [(-w / 2, -d), (-w / 2, -.009), (-w / 2 + .0026, -.0045)] + list(zip(X, z)) + [(w / 2 - .0026, -.0045), (w / 2, -.009), (w / 2, -d)]; inn = [(-w / 2 + t, -d), (-w / 2 + t, -.009), (-w / 2 + t, -.004)] + list(zip(X * .86, z - t * 1.2)) + [(w / 2 - t, -.004), (w / 2 - t, -.009), (w / 2 - t, -d)]
    for v, up in ((h / 2, True), (-h / 2, False)): a = np.array([(p[0], v, p[1]) for p in rim]); b = np.array([(p[0], v, p[1]) for p in inn]); G = grid(np.stack([a, b]), flip=not up, U=np.full((2 * len(a), 2), -1.5)); out.append(G)
    p = join(*out); c = np.array([0, 0, -d / 2]); return Piece(p.V, p.T, p.N, None, p.U), rbox(w - t * 2, h - e * 2, d - .010, .001, 1).moved((0, 0, -d / 2 + .001))

SHADES = dict(green=.06, black=.16, brown=.27, oxblood=.38, tan=.50, cream=.62, navy=.73, umber=.84, sand=.95)      # where the shader finds each cover colour
def row(m, K, a0, a1, b, top, g, short=0.0, lean=True):
    """Fill a stretch of shelf with books that belong together in twos and fives, tall by short, one or two leaning."""
    a = a0; names = list(SHADES); pw = np.array([.13, .18, .20, .14, .12, .05, .06, .09, .03]); last = None
    while a < a1 - .016:
        n = int(g.choice([1, 1, 1, 2, 3, 4, 5], p=[.30, .18, .12, .16, .11, .08, .05])); big = g.random(); h = min(g.uniform(.19, .25) if big < .55 else g.uniform(.24, .30) if big < .92 else g.uniform(.30, .325), top - .012 - short); w = float(np.clip(g.gamma(4.2, .0082) + .010, .015, .066)); d = min(h * g.uniform(.68, .80), .235); t = int(g.integers(32)); sh = SHADES[g.choice(names, p=pw)]; put = g.uniform(-.052, -.030)
        for i in range(n):
            ww = w * (1 if n > 2 else g.uniform(.85, 1.15)); hh = h - (g.uniform(0, .014) if n < 3 else 0)
            if a + ww > a1: a = a1; break
            tilt = 0
            if lean and n == 1 and g.random() < .10 and a + ww + .06 < a1: tilt = g.uniform(5, 13);
            c, pg = volume(ww - .0006, hh, d, t, g.uniform(.003, .009)); ex = math.sin(math.radians(tilt)) * hh; mid = a + ww / 2 + ex / 2; R = K.rot(mid) @ rotm(0, g.uniform(-1.2, 1.2), 0) @ rotm(0, 0, tilt); P = K.at(mid, b + hh / 2 * math.cos(math.radians(tilt)) + abs(ww / 2 * math.sin(math.radians(tilt))), put + g.uniform(-.004, .004)); r = sh + g.uniform(-.035, .035); m.add(c, 'leather.book', P, R=R, rnd=r); m.add(pg, 'cloth.paper', P, R=R); a += ww + ex
        if g.random() < .10: a += g.uniform(.01, .04)
def pile(m, K, a, b, g, n=4, w=.235):
    y = b
    for i in range(n):
        h = w * g.uniform(.86, 1.05); t = g.uniform(.018, .046); c, pg = volume(t, h, h * .74, int(g.integers(32)), .005); R = K.rot(a) @ rotm(0, g.uniform(-7, 7), 0) @ rotm(0, 0, 90); P = K.at(a, y + t / 2, -.045 + g.uniform(-.012, .012)); r = SHADES[g.choice(list(SHADES))]; m.add(c, 'leather.book', P, R=R, rnd=r); m.add(pg, 'cloth.paper', P, R=R); y += t
    return y

def bookcase(m, S, E):
    g = np.random.default_rng(41); K = Case(S, E, .36); LA = K.L; D = .36; H = 2.99; TH = .042; B = [.64, 1.045, 1.44, 1.83, 2.21, 2.58]; TOP = 2.95; A = [.022, LA / 3, LA * 2 / 3, LA - TH / 2]; add = lambda p, mt, L=.12, **k: m.add(K.bend(tess(p, L)), mt, **k); bd = lambda w, h, d, a, b, c, ax=0, r=.004, L=.12, mt='wood.case': m.add(K.bend(gbox(w, h, d, r, L, ax, g).moved((a, b, c))), mt)
    # uprights; the last one bends over into the top, as in his picture
    for i, a in enumerate(A[:3]): bd(TH, TOP - .02, D, a, (TOP - .02) / 2 + .01, -D / 2, 1, .004, (9, .085, .09))
    q = .30; P = np.array([(LA, .0), (LA, H - q)] + [(LA - q + q * math.cos(t), H - q + q * math.sin(t)) for t in np.linspace(0, math.pi / 2, 12)[1:]] + [(0, H)]); poly = strip2(P, 0, TH); poly = poly if len(poly) else None; pr = gprism(poly, D + .012, .005, .10, .10, cap=0); ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); j = np.argmin(((pr.V[:, None, :2] - P[None]) ** 2).sum(-1), 1)
    seg = np.clip(j, 1, len(P) - 2); tt = np.array([(P[k + 1] - P[k - 1]) / np.linalg.norm(P[k + 1] - P[k - 1]) for k in seg]); pr.U = np.stack([ln[seg] + ((pr.V[:, :2] - P[seg]) * tt).sum(1), pr.V[:, 2] + .3], 1).astype(np.float32); m.add(K.bend(pr.moved((0, 0, -D / 2))), 'wood.case')
    bd(LA - .10, .05, D + .02, LA / 2 - .05, H + .022, -D / 2, 0, .008); bd(LA - .16, .026, D - .02, LA / 2 - .08, H + .058, -D / 2, 0, .008)
    # back boards, shelves with a rounded lip, brass rails, and the light under every shelf
    for i in range(3):
        a0, a1 = A[i] + TH / 2, A[i + 1] - TH / 2; w = a1 - a0; mid = (a0 + a1) / 2
        for k in range(4): bd(w / 4 - .003, TOP - .64, .012, a0 + (k + .5) * w / 4, (TOP + .64) / 2, -D + .006, 1, .002, (.09, .065, 9), 'wood.back')
        for j, b in enumerate(B + [TOP]):
            if 0 < j < 6: bd(w + .004, .034, D - .02, mid, b - .017, -D / 2 - .004, 0, .007, (.09, 9, .075))
            if j == 0: continue
            u = b - .034 if j < 6 else b - .001; n = 3
            for k in range(n): e0, e1 = a0 + .035 + (w - .07) * k / n, a0 + .035 + (w - .07) * (k + 1) / n; m.strip(K.at(e0, u - .001, -.105), K.at(e1, u - .001, -.105), K.rot((e0 + e1) / 2) @ [0, -.80, -.60], 1, .62, w=.014, reach=.95, h=.006, face=K.rot((e0 + e1) / 2) @ [0, -.96, .28])
        for j, b in enumerate(B):
            y = b + .118; m.add(K.bend(tube([(x, y, -.012) for x in np.linspace(a0, a1, 16)], .0048, 8, 0)), 'brass.rail')
            for x, s in ((a0, 1), (a1, -1)): m.add(lathe([(0, 0), (.013, 0), (.013, .003), (.008, .006), (.0072, .016), (0, .016)], 16, .0015), 'brass.rail', K.at(x, y, -.012), R=K.rot(x) @ look((s, 0, 0)))
            for x in (a0 + w / 2,): m.add(K.bend(tube([(x, y, -.014), (x, y - .02, -.020), (x, b + .002, -.022)], .0034, 7, .02)), 'brass.rail')
        # below: a deeper chest with four drawers and brass pulls let into them
        bd(w + TH * 1.2, .042, D + .115, mid, .619, -D / 2 + .052, 0, .010); bd(w + TH, .53, .02, mid, .335, .062, 0, .003, (.12, .2, 9), 'wood.dark'); bd(w + TH, .068, .03, mid, .034, .055, 0, .004)
        for s in (0, 1):
            for r in (0, 1):
                dw, dh = w / 2 - .012, .252; x, y = a0 + (s + .5) * w / 2, .205 + r * .262; bd(dw - .006, dh - .006, .022, x, y, .080, 0, .005); Rk, o = K.rot(x), K.at(x, y + .030, .0915); fr = soft_rect(.128, .042, .007, 60)
                m.add(framed(fr, [(-.004, -.004), (.008, -.004), (.008, .0035), (-.001, .0035), (-.004, .001)], .0014, 2), 'brass.rail', o, R=Rk); m.add(prism(fr * .97, .003, .0005, 1), 'brass.deep', o + Rk @ [0, 0, -.0025], R=Rk); m.add(rbox(.118, .007, .010, .002), 'brass.rail', o + Rk @ [0, .0165, -.001], R=Rk)
    for a in A: bd(TH + .016, .60, .03, a if a > .1 else a + .01, .30, .078, 1, .005)
    bd(.03, .62, D + .09, LA - .010, .31, -D / 2 + .045, 1, .006)
    # what stands where: (section, shelf) -> places kept free
    slots = {(1, 2): [(.80, 1.36, 'sphere')], (1, 1): [(.62, .92, 'chest')], (2, 2): [(.42, .92, 'lumen')], (0, 3): [(.12, .46, 'sculpture')], (2, 1): [(.96, 1.36, 'pile')], (2, 4): [(.30, .66, 'vessel')], (0, 2): [(.70, 1.12, 'pile')], (1, 4): [(.25, .56, 'box')], (0, 1): [(.10, .52, 'sextant')], (2, 0): [(.02, .34, 'rolls')], (1, 5): [(1.02, 1.32, 'pile')], (0, 5): [(.44, .74, 'glass')]}; places = {}
    for i in range(3):
        a0, a1 = A[i] + TH / 2 + .006, A[i + 1] - TH / 2 - .006
        for j, b in enumerate(B):
            top = (B + [TOP])[j + 1] - b - .036; x = a0; short = 0
            for s0, s1, what in slots.get((i, j), []): row(m, K, x, a0 + s0, b, top, g); places[what if what != 'pile' else f'pile{i}{j}'] = (a0 + (s0 + s1) / 2, b); x = a0 + s1
            end = a1 - (.24 if (i, j) == (2, 5) else 0); row(m, K, x, end, b, top, g)
            if (i, j) == (2, 5): row(m, K, end, a1 - .03, b, top - .10, g, lean=False)
    for k, (a, b) in places.items():
        if k.startswith('pile'): y = pile(m, K, a, b, g, int(g.integers(3, 6)))
    # above: a curved wall of dark plates up to the ceiling
    for i in range(6): w = LA / 6; m.add(K.bend(gprism(octo(w - .008, 1.10, .03), .03, .006, .3, cap=.26).moved(((i + .5) * w, 3.62, -.20))), 'graphite.panel'); [m.add(bolt(.012, .008), 'brass', K.at((i + .5) * w + sx * (w / 2 - .05), y, -.185), R=K.rot((i + .5) * w) @ look(Z)) for sx in (-1, 1) for y in (3.14, 3.40)]
    m.add(K.bend(gbox(LA + .1, 3.1, .03, .003, (.3, 1, 9)).moved((LA / 2, 1.52, -D - .03))), 'dark')
    return K, places

# ---------------------------------------------------------------- small things
def things_on_shelves(m, K, places, g):
    def spot(k, dc=-.15): a, b = places[k]; return K.at(a, b, dc), K.rot(a)
    P, R = spot('sphere', -.17)      # armillary sphere
    m.add(lathe([(0, 0), (.056, 0), (.058, .006), (.050, .012), (.030, .016), (.014, .026), (.009, .040), (.013, .050), (.009, .060), (.007, .082), (0, .082)], 36, .002), 'brass.rail', P); c = P + Y * .178; m.add(ball(.040, 28, 16), 'gun.globe', c)
    for i, (rr, ax, w) in enumerate(((.098, (.1, 0, 1), .007), (.098, (1, .05, .1), .007), (.090, (.35, 1, .1), .012), (.082, (-.3, .8, .5), .005), (.076, (.75, .6, -.2), .005))): m.add(band(rr, .0022, w, 64, .0006), 'brass.rail', c, R=look(ax))
    m.add(tube([c - unit((.35, 1, .1)) * .104, c + unit((.35, 1, .1)) * .104], .0022, 8, 0), 'brass.rail'); m.add(tube([c + [math.cos(t) * .106, math.sin(t) * .106, 0] for t in np.linspace(-1.2, -1.94, 10)], .004, 8, 0), 'brass.rail')
    P, R = spot('chest', -.13); w, h, d = .235, .165, .17      # a locked strong box
    m.add(rbox(w, h * .74, d, .006, 3), 'gun.box', P + Y * h * .37, R=R); m.add(rbox(w + .004, h * .25, d + .004, .006, 3), 'gun.box', P + Y * h * .875, R=R)
    for sx in (-1, 1):
        for sy, hh in ((.012, .03), (h - .015, .03)): m.add(rbox(.032, hh, .030, .003), 'gun.box', P + R @ [sx * (w / 2 - .010), sy, d / 2 - .010], R=R); m.add(bolt(.0042, .003), 'brass.rail', P + R @ [sx * (w / 2 - .012), sy, d / 2 + .005], R=R @ look(Z))
    m.add(rbox(.026, .058, .006, .002), 'brass.rail', P + R @ [.045, h * .74, d / 2 + .004], R=R); m.add(loop_lathe([(.008, -.002), (.0115, -.002), (.0115, .002), (.008, .002)], 20, .0008), 'brass.rail', P + R @ [.045, h * .60, d / 2 + .009], R=R @ look(Z)); m.add(tube([(-.04, 0, 0), (-.04, .022, 0), (.04, .022, 0), (.04, 0, 0)], .004, 8, .01), 'brass.rail', P + Y * h, R=R)
    # the sealed Lumen cylinder: smoked glass round something that glows, held shut by a band and a seal that no longer opens
    P, R = spot('lumen', -.15); m.add(lathe([(0, 0), (.078, 0), (.080, .005), (.074, .014), (.056, .018), (.054, .026), (0, .026)], 48, .002), 'gun.box', P); lc = P + Y * .026; r_, h_ = .040, .205
    m.add(lathe([(0, 0), (r_ + .006, 0), (r_ + .006, .022), (r_, .026), (r_, .028)], 44, .0015), 'brass.old', lc); m.add(lathe([(r_, h_ - .028), (r_ + .006, h_ - .024), (r_ + .006, h_), (r_ - .004, h_ + .006), (.012, h_ + .008), (.012, h_ + .016), (0, h_ + .017)], 44, .0015), 'brass.old', lc)
    for t in range(4): a = t * tau / 4 + .4; m.add(rbox(.008, h_ - .04, .005, .0015), 'brass.old', lc + [math.cos(a) * (r_ + .003), h_ / 2, math.sin(a) * (r_ + .003)], R=look(Y) @ rotm(0, 0, 0) @ rotm(0, -math.degrees(a) + 90, 0))
    old = m.cur; m.part('glow_lumen', lc); q = [np.array([(r_ - .010 + .004 * math.sin(k * 2.1 + t * 3)) * math.cos(t), .034 + k * .0105, (r_ - .010 + .004 * math.cos(k * 1.7 + t * 2)) * math.sin(t)]) for k in range(14) for t in np.linspace(0, tau, 18, endpoint=False)]; m.add(sweep(circle(.0016, 6), np.array(q), False), 'glow_lumen', lc); m.add(lathe([(0, .03), (.010, .034), (.012, .10), (.010, h_ - .034), (0, h_ - .03)], 20, .002), 'glow_lumen', lc); m.cur = old
    m.part('glass_lumen', lc); m.add(lathe([(r_ - .001, .026), (r_ - .001, h_ - .026)], 44, 0), 'glass_warm.lumen', lc); m.cur = old; m.add(prism(soft_rect(.030, .034, .006, 32), .010, .002), 'brass.old', lc + R @ [0, h_ * .5, r_ + .006], R=R); m.add(rbox(.004, .016, .003, .001, 1), 'black.room', lc + R @ [0, h_ * .5, r_ + .0115], R=R); m.mark('lumen', lc + Y * .10)
    # a small dark sculpture: one closed twist of stone
    P, R = spot('sculpture', -.15); t = np.linspace(0, tau, 120, endpoint=False); path = np.stack([np.sin(t) * (.055 + .012 * np.cos(2 * t)), .125 + .085 * np.cos(t), .030 * np.sin(2 * t)], 1); d_, n_, s_ = frames(path, True); k = 20; a = np.linspace(0, tau, k, endpoint=False); rr = .017 + .010 * np.sin(t * 1.0 + .6) ** 2; V = np.stack([path + (s_ * math.cos(x + 0) + n_ * math.sin(x) * .7) * rr[:, None] for x in a], 1); m.add(grid(V, True, True, flip=True), 'ceramic.stone', P + Y * .012, R=R); m.add(rbox(.10, .024, .075, .004), 'ceramic.stone', P + Y * .012, R=R); m.add(rbox(.13, .012, .10, .003), 'wood.dark', P + Y * .006, R=R)
    P, R = spot('vessel', -.15); m.add(lathe([(0, .004), (.030, 0), (.036, .004), (.062, .050), (.070, .098), (.058, .150), (.030, .184), (.024, .206), (.031, .224), (.029, .226), (.021, .207), (.027, .184), (.054, .148), (0, .10)], 52, .002), 'ceramic.dark', P)
    P, R = spot('box', -.15); m.add(grain(rbox(.22, .085, .15, .005, 3), 0, g), 'wood.case', P + Y * .0425, R=R); m.add(grain(rbox(.224, .030, .154, .005, 3), 0, g), 'wood.case', P + Y * .102, R=R); m.add(rbox(.020, .026, .004, .001), 'brass.rail', P + R @ [0, .088, .078], R=R); m.add(rbox(.226, .003, .156, .001, 1), 'brass.rail', P + Y * .086, R=R)
    P, R = spot('glass', -.15)      # sand glass
    for s in (-1, 1): m.add(lathe([(0, 0), (.044, 0), (.046, .004), (.044, .010), (0, .010)], 36, .0015), 'brass.rail', P + Y * (.0 if s < 0 else .190));
    for t in range(3): a = t * tau / 3; m.add(tube([(math.cos(a) * .038, .008, math.sin(a) * .038), (math.cos(a) * .038, .192, math.sin(a) * .038)], .0030, 8, 0), 'brass.rail', P)
    m.part('glass_sand', P); m.add(lathe([(0, .012), (.026, .014), (.031, .040), (.022, .072), (.005, .098), (.005, .102), (.022, .128), (.031, .160), (.026, .186), (0, .188)], 36, .002), 'glass', P); m.cur = 'body'; m.add(lathe([(0, .014), (.024, .016), (.027, .034), (.014, .044), (0, .052)], 28, .002), 'pale.sand', P)
    P, R = spot('sextant', -.13); c = P + Y * .02      # a navigator's instrument, leaning in its stand
    m.add(rbox(.24, .016, .10, .004), 'wood.dark', P + Y * .008, R=R); Q = R @ rotm(-14, 0, 0); f = lambda *v: c + Q @ np.array(v, float); m.add(tube([f(-.10, .0, 0), f(0, .165, 0), f(.10, .0, 0)], .0042, 9, .006), 'brass.rail'); arc_ = [f(.150 * math.sin(t), .150 - .150 * math.cos(t) - .004 + .0, 0) for t in np.linspace(-.72, .72, 26)]; m.add(sweep(np.array([(-.007, -.002), (.007, -.002), (.007, .002), (-.007, .002)]), arc_), 'brass.rail'); m.add(tube([f(0, .160, .008), f(.035, .006, .010)], .0036, 8, 0), 'brass.rail'); m.add(tube([f(-.052, .090, .014), f(.045, .104, .014)], .0095, 14, 0), 'gun.box'); m.add(band(.013, .004, .010, 24, .001), 'brass.rail', f(-.052, .090, .014), R=look(Q @ [1, .14, 0])); m.add(prism(soft_rect(.026, .034, .004, 24), .003, .0008), 'steel.room', f(.0, .150, .014), R=Q); m.add(lathe([(0, 0), (.012, 0), (.013, .004), (.012, .012), (0, .013)], 20, .001), 'gun.box', f(.036, .004, .010), R=Q @ look(Z))
    P, R = spot('rolls', -.17)        # rolled charts in a crate
    for i in range(9): x, y = (i % 5) * .058 - .116 + (.029 if i > 4 else 0), .034 + (.050 if i > 4 else 0); rr = .021 + .005 * g.random(); L_ = g.uniform(.24, .29); m.add(lathe([(rr * .45, 0), (rr, 0), (rr, L_), (rr * .45, L_), (rr * .45, L_ - .02), (0, L_ - .02)], 20, .001), 'cloth.paper', P + R @ [x, y, -.13 + g.uniform(-.01, .01)], R=R @ look(Z)); m.add(band(rr + .0008, .001, .010, 20, .0003), 'leather.book', P + R @ [x, y, .03], R=R @ look(Z), rnd=.38)

# ---------------------------------------------------------------- the chair
def dome(Q, h, k=9, p=2.2, seed=0, lump=.003, edge=.35):
    """A stuffed panel of any outline."""
    Q = ccw(Q); c = Q.mean(0); f = 1 - np.linspace(0, 1, k) ** 1.4 * .985; z = h * (1 - np.clip((f - .0) / 1, 0, 1) ** (2 / edge)) ** (1 / p); q = rings([np.column_stack([c + (Q - c) * a, np.full(len(Q), b)]) for a, b in zip(f, z)]); V = q.V.copy(); V[:, 2] += noise3(V, 7, seed) * lump * (V[:, 2] > h * .3); return Piece(V, q.T, None, None, V[:, :2])
def chair(m, C, yaw):
    """After his picture: worn hide in a bronze cradle on a swivel foot, a radio on one arm and a small lamp on the other. He faces the chair's own -z."""
    RC = rotm(0, yaw, 0); put = lambda *v: C + RC @ np.array(v, float); g = np.random.default_rng(5); SX = np.column_stack([-Z, Y, X])             # silhouettes drawn in (forward, up), pushed out sideways
    def add(p, mt, at=(0, 0, 0), R=None, **k): m.add(p, mt, put(*at), R=RC if R is None else RC @ R, **k)
    side = lambda poly, w, mt, x, b=.006, seg=3: add(prism(ccw(np.array(poly, float)), w, b, seg), mt, (x, 0, 0), SX)
    m.body(); m.fine = None
    # the foot stands still: two rings of plates
    m.add(lathe([(0, 0), (.515, 0), (.520, .010), (.512, .036), (.488, .050), (.415, .055), (.400, .044), (.372, .044), (.366, .030), (0, .030)], 96, .004), 'bronze.foot' if False else 'brass.bronze', C)
    for i in range(12): a = i / 12 * tau + .1; m.bolts([C + [math.cos(a) * .452, .0525, math.sin(a) * .452]], Y, .012, .007, 'brass.rail')
    for i in range(6): a = i / 6 * tau; m.add(rbox(.116, .004, .005, .001, 1), 'dark', C + [math.cos(a) * .458, .0525, math.sin(a) * .458], R=rotm(0, -math.degrees(a), 0)); a += .5; m.add(rbox(.004, .022, .070, .001, 1), 'dark', C + [math.cos(a) * .515, .021, math.sin(a) * .515], R=rotm(0, -math.degrees(a), 0))
    m.part('mv_chair', C, (0, yaw, 0))
    add(lathe([(0, .034), (.340, .034), (.345, .040), (.345, .078), (.330, .088), (.262, .092), (.250, .100), (.232, .150), (.205, .176), (0, .176)], 80, .004), 'graphite.beam')
    for i in range(6): a = i / 6 * tau + .26; add(prism([(-.088, 0), (.088, 0), (.080, .062), (-.080, .062)], .055, .007, 3), 'brass.bronze', (math.cos(a) * .336, .048, math.sin(a) * .336), rotm(0, -math.degrees(a) + 90, 0)); add(bolt(.009, .006), 'brass.rail', (math.cos(a) * .364, .078, math.sin(a) * .364), look((math.cos(a), 0, math.sin(a))))
    # the bowl under the seat and the bronze belt round its back
    zz = np.linspace(-1, 1, 34); ph = np.linspace(-math.pi / 2, math.pi / 2, 30); hw = .325 * (1 - np.abs(zz) ** 3.2) ** .42; low = .172 + .185 * np.abs(zz) ** 2.4; zc = -.03 - zz * .395; V = np.stack([np.stack([hw * math.sin(p), .405 - (.405 - low) * abs(math.cos(p)) ** .62, zc], 1) for p in ph], 1); b_ = grid(V, U=np.stack([np.tile(ph * .3, 34), np.repeat(zc, 30)], 1)); b_ = b_ if ((b_.V - [0, .42, 0]) * b_.N).sum(1).mean() > 0 else Piece(b_.V, b_.T[:, ::-1], -b_.N, None, b_.U); add(b_, 'leather.side')
    belt = [(-.338, .06), (-.342, .16), (-.318, .27), (-.250, .335), (-.12, .362), (0, .368), (.12, .362), (.250, .335), (.318, .27), (.342, .16), (.338, .06)]; bp = curve([(x, 0, z) for x, z in belt], 70); prof = fillet([(-.008, -.052), (.012, -.052), (.012, .052), (-.008, .052)], .005, 3, True)[0]
    add(sweep(prof * [-1, 1], bp), 'brass.bronze', (0, .345, 0)); add(sweep(circle(.006, 8), bp * [1.022, 1, 1.018]), 'brass.rail', (0, .384, 0)); [add(bolt(.010, .007), 'brass.rail', (x * 1.03, .33, z * 1.03), look((x, 0, z))) for x, z in ((-.24, .335), (.24, .335), (-.334, .20), (.334, .20))]
    # side frames: one sweep of bronze from under the seat, round the hinge and forward along the arm
    for s in (-1, 1):
        x = s * .356; arm = np.vstack([curve([(-.10, .235), (-.225, .275), (-.285, .375), (-.262, .480), (-.170, .548), (-.02, .572), (.17, .584), (.335, .590)], 60)]); side(strip2(arm, -.030, .030), .030, 'brass.bronze', x + s * .004); side(strip2(arm[8:-3], -.019, .019), .036, 'brass.dull', x + s * .006, .004)
        add(lathe([(0, 0), (.072, 0), (.074, .006), (.070, .016), (.044, .018), (.040, .024), (.018, .024), (.016, .018), (0, .018)], 44, .003), 'brass.bronze', (x + s * .018, .452, .222), look((s, 0, 0))); add(prism(circle(.013, 6), .014, .002), 'steel.room', (x + s * .044, .452, .222), facing((s, 0, 0)))
        Q = resample(fillet(np.array([(-.165, .300), (-.05, .225), (.18, .222), (.345, .262), (.395, .360), (.372, .470), (.29, .525), (.02, .520), (-.13, .478), (-.185, .400)]), .06, 6, True)[0], 120); d_ = dome(Q, .034, 11, seed=3 + s); add(d_, 'leather.side', (x - s * .004, 0, 0), SX if s > 0 else SX @ np.diag([1, 1, 1.]) if False else (np.column_stack([-Z, Y, X]) if s > 0 else np.column_stack([-Z, Y, X]) @ np.diag([1., 1., -1.])), scale=1.0) if s > 0 else add(Piece(d_.V * [1, 1, -1], d_.T[:, ::-1], d_.N * [1, 1, -1], d_.W, d_.U), 'leather.side', (x + .004, 0, 0), SX)
        add(tube(np.column_stack([Q, np.full(len(Q), s * .006)]), .0062, 8, 0, closed=True), 'leather.pipe', (x, 0, 0), SX); [add(bolt(.0075, .005), 'brass.rail', (x + s * .021, y, -f), look((s, 0, 0))) for f, y in ((-.265, .33), (-.21, .524), (.06, .578), (.25, .588))]
        # the arm pad
        a_ = slab(.108, .455, .066, .030, .010, 15, lump=.004, seed=8 + s); add(a_, 'leather.arm', (x, .640, -.105), rotm(-90, 0, 0) @ rotm(0, 0, 0)); add(piping(.100, .448, .030, .0045), 'leather.pipe', (x, .624, -.105), rotm(-90, 0, 0)); add(rbox(.075, .012, .40, .004), 'graphite.beam', (x, .606, -.105))
    # seat, calf rest, back, in thick stitched cushions
    seat = slab(.560, .590, .150, .062, .030, 26, seams=((0, -.150), (0, .150)), depth=.016, wide=.010, lump=.006, seed=2); add(seat, 'leather.chair', (0, .385, -.060), rotm(-86, 0, 0)); add(piping(.545, .575, .062, .0055), 'leather.pipe', (0, .420, -.060), rotm(-86, 0, 0))
    add(slab(.520, .330, .100, .044, .020, 20, seams=((1, .0),), depth=.012, seed=4), 'leather.chair', (0, .285, -.400), rotm(28, 0, 0) @ rotm(0, 180, 0)); add(rbox(.40, .26, .03, .010), 'graphite.beam', (0, .27, -.350), rotm(28, 0, 0))
    BK = rotm(17, 0, 0); bo = np.array([0, .415, .185]); bk = lambda x, u, n=0: bo + BK @ np.array([x, u, n], float)                 # up the back, n behind him
    add(slab(.545, .760, .128, .056, .026, 28, seams=((1, -.215), (1, .0), (1, .200)), depth=.018, wide=.011, lump=.006, seed=6), 'leather.chair', bk(0, .375, .02), BK @ rotm(0, 180, 0)); add(piping(.534, .748, .056, .0055), 'leather.pipe', bk(0, .375, .052), BK)
    add(slab(.575, .700, .072, .034, .012, 26, seams=((0, -.165), (0, .165)), depth=.008, wide=.007, lump=.005, seed=7), 'leather.chair', bk(0, .345, .098), BK); add(piping(.562, .688, .034, .005), 'leather.pipe', bk(0, .345, .122), BK)
    for s in (-1, 1): add(slab(.100, .640, .120, .046, .014, 18, lump=.004, seed=9 + s), 'leather.chair', bk(s * .262, .345, -.026), BK @ rotm(0, s * -16, 0))
    # bronze on the back: a long strap, shoulder guards, a foot bracket
    st = curve([bk(0, -.020, .150), bk(0, .10, .150), bk(0, .40, .149), bk(0, .66, .147), bk(0, .74, .135), bk(0, .80, .128)], 40); add(sweep(fillet([(-.027, -.0045), (.027, -.0045), (.027, .0045), (-.027, .0045)], .003, 2, True)[0], st), 'brass.bronze'); [add(bolt(.0065, .004), 'brass.rail', bk(0, u, .155), BK @ look(Z)) for u in (.06, .22, .46, .62)]
    add(tube([bk(-.055, -.030, .148), bk(.055, -.030, .148)], .0105, 14, 0), 'brass.bronze'); [add(rbox(.020, .050, .034, .004), 'brass.bronze', bk(s * .058, -.030, .138), BK) for s in (-1, 1)]
    for s in (-1, 1):
        sh = lambda b0, b1, w0, w1, o=0: prism(fillet(ccw(np.array([(w0 * s, b0), (w1 * s, b0), (w1 * s, b1 - .03), ((w1 - .03) * s, b1), (w0 * s, b1)])), .010, 3, True)[0], .012, .004, 3)
        add(sh(.545, .690, .175, .296), 'brass.bronze', bk(0, 0, .136), BK); add(prism([(-.045, -.070), (.045, -.070), (.045, .070), (-.045, .070)], .012, .004, 3), 'brass.bronze', bk(s * .297, .618, .095), BK @ rotm(0, 90, 0)); add(rbox(.05, .012, .092, .004), 'brass.bronze', bk(s * .262, .696, .092), BK); add(rbox(.030, .088, .016, .005), 'brass.bronze', bk(s * .300, .610, .085), BK @ rotm(0, 90, 0)); [add(bolt(.0068, .004), 'brass.rail', bk(s * x, u, .142), BK @ look(Z)) for x, u in ((.195, .565), (.272, .565), (.195, .670))]
        add(sh(.0, .085, .195, .294), 'brass.bronze', bk(0, 0, .136), BK); add(bolt(.0068, .004), 'brass.rail', bk(s * .222, .058, .142), BK @ look(Z))
    # the head roll
    hc = bk(0, .845, .040); prof = superell(.166, .186, 2.7, 44); xs = np.array([-.235, -.234, -.226, -.212, -.19, -.142, -.136, -.124, -.118, -.06, 0, .06, .118, .124, .136, .142, .19, .212, .226, .234, .235]); k_ = np.array([.60, .72, .88, .965, 1.0, 1.005, .975, .975, 1.004, 1.010, 1.012, 1.010, 1.004, .975, .975, 1.005, 1.0, .965, .88, .72, .60])
    V = np.stack([np.column_stack([np.full(44, x), prof[:, 1] * k, prof[:, 0] * k]) for x, k in zip(xs, k_)]); V[..., 1:] += noise3(V.reshape(-1, 3), 9, 4).reshape(V.shape[:2])[..., None] * .003; r_ = grid(V, False, True, U=np.stack([np.repeat(xs, 44), np.tile(np.arange(44) * .0125, len(xs))], 1)); r_ = r_ if (r_.V * r_.N)[:, 1:].sum(1).mean() > 0 else Piece(r_.V, r_.T[:, ::-1], -r_.N, None, r_.U); add(r_, 'leather.chair', hc, BK)
    for s in (-1, 1): cap = dome(np.column_stack([prof[:, 0], prof[:, 1]]) * .80, .012, 7, seed=20 + s); add(cap, 'leather.chair', hc + BK @ [s * .234, 0, 0], BK @ np.column_stack([[0, 0, -s], Y, [s, 0, 0]])); q = prof * .905; add(tube(np.column_stack([np.full(44, s * .2285), q[:, 1], q[:, 0]]), .0052, 8, 0, closed=True), 'leather.pipe', hc, BK); q = prof * 1.040; add(sweep(np.array([(-.0125, -.003), (.0125, -.003), (.0125, .003), (-.0125, .003)]), np.column_stack([np.full(44, s * .130), q[:, 1], q[:, 0]]), True), 'leather.pipe', hc, BK)
    add(tube([hc + BK @ [-.10, -.018, .094], hc + BK @ [.10, -.018, .094]], .0085, 14, 0), 'brass.bronze'); add(prism(octo(.075, .040, .008), .014, .004), 'brass.bronze', hc + BK @ [0, -.030, .096], BK); [add(rbox(.016, .036, .018, .004), 'brass.bronze', hc + BK @ [s * .098, -.018, .090], BK) for s in (-1, 1)]
    # right arm: hinge, tube, elbow, and the radio turned to him
    j0 = np.array([.362, .588, -.365]); add(lathe([(0, -.040), (.044, -.040), (.047, -.034), (.047, .034), (.044, .040), (0, .040)], 40, .003), 'brass.bronze', j0, look(X)); add(lathe([(0, 0), (.030, 0), (.030, .006), (.012, .008), (0, .008)], 32, .002), 'steel.room', j0 + [.041, 0, 0], look(X)); add(rbox(.034, .052, .060, .008), 'brass.bronze', j0 + [0, -.012, .040])
    j1 = np.array([.455, .640, -.640]); add(tube([j0 + [.010, .004, -.03], j1], .0155, 18, 0), 'steel.warm'); add(lathe([(.0155, 0), (.021, .002), (.021, .040), (.0155, .042)], 20, .002), 'brass.bronze', j0 + unit(j1 - j0) * .055, look(j1 - j0)); add(lathe([(0, -.028), (.026, -.028), (.029, -.022), (.029, .022), (.026, .028), (0, .028)], 32, .003), 'brass.bronze', j1, look(X)); add(tube([j1, j1 + [0, .075, 0]], .013, 14, 0), 'brass.bronze'); add(lathe([(0, 0), (.022, 0), (.024, .006), (.018, .018), (0, .018)], 28, .002), 'graphite.beam', j1 + [0, .062, 0])
    RQ = rotm(-8, -24, 0); rc = j1 + np.array([0, .165, 0]); ra = lambda *v: rc + RQ @ np.array(v, float); w, h, d = .310, .160, .078; add(prism(soft_rect(w, h, .016, 60), d, .006, 3), 'brass.bronze', rc, RQ); add(prism(soft_rect(w - .016, h - .016, .011, 60), .006, .002), 'graphite.beam', ra(0, 0, d / 2 + .001), RQ)
    m.mark('radio', put(*ra(0, 0, d / 2)), tuple(np.array(euler(RC @ RQ)))); s_ = Piece([(-.080, -.052, 0), (.080, -.052, 0), (.080, .052, 0), (-.080, .052, 0)], [[0, 1, 2], [0, 2, 3]], None, None, [(0, 1), (1, 1), (1, 0), (0, 0)]); add(s_, 'screen.radio', ra(-.054, .002, d / 2 + .0046), RQ); add(framed(soft_rect(.166, .110, .008, 60), [(-.003, 0), (.006, 0), (.006, .005), (-.003, .003)], .0014), 'steel.warm', ra(-.054, .002, d / 2 + .003), RQ)
    kn = [(.0, .0), (.026, 0), (.027, .003), (.0265, .024), (.023, .029), (0, .029)]; add(lathe(kn, 44, .0018), 'steel.warm', ra(.088, -.016, d / 2 + .004), RQ @ look(Z)); add(band(.031, .003, .003, 44, .0008), 'brass.rail', ra(.088, -.016, d / 2 + .0055), RQ @ look(Z)); [add(rbox(.0024, .0022, .020, .0006, 1), 'steel.warm', ra(.088 + math.cos(t) * .0265, -.016 + math.sin(t) * .0265, d / 2 + .017), RQ @ rotm(0, 0, math.degrees(t))) for t in np.arange(30) / 30 * tau]; add(rbox(.0025, .012, .001, .0003, 1), 'amber', ra(.088, -.006, d / 2 + .0335), RQ)
    for x, y, r in ((.070, .048, .0085), (.104, .050, .006), (.124, .050, .006)): add(lathe([(0, 0), (r, 0), (r, .010), (r * .8, .012), (0, .012)], 20, .001), 'steel.warm', ra(x, y, d / 2 + .004), RQ @ look(Z))
    [add(bolt(.0055, .003), 'brass.rail', ra(sx * .142, sy * .067, d / 2 + .0045), RQ @ look(Z)) for sx in (-1, 1) for sy in (-1, 1)]; m.vent(.16, .05, put(*ra(-.02, 0, -d / 2 - .001)), R=RC @ RQ @ rotm(0, 180, 0), n=6, mat='dark', frame='graphite.beam')
    # left arm: a small lamp on a jointed stem
    l0 = np.array([-.362, .600, -.345]); add(lathe([(0, 0), (.026, 0), (.027, .006), (.014, .012), (.0085, .020), (0, .020)], 28, .002), 'brass.rail', l0 + [0, .008, 0]); l1, l2, l3 = l0 + [0, .23, .015], l0 + [-.03, .40, .115], l0 + [.030, .415, .215]; add(tube([l0 + [0, .02, 0], l1], .0052, 12, 0), 'brass.rail'); add(tube([l1, l2], .0048, 12, 0), 'brass.rail'); [add(ball(.0095, 18, 10), 'brass.rail', q) for q in (l1, l2)]; add(tube([l2, l3], .0045, 12, 0), 'brass.rail'); dn = unit((.20, -1, .16)); add(lathe([(.016, -.030), (.044, .032), (.0455, .034), (.0425, .034), (.012, -.026)], 36, .0015), 'brass.rail', l3 + dn * .012, look(dn))
    m.part('glow_chair', put(*(l3 + dn * .02)), parent='mv_chair'); add(ball(.0165, 18, 12), 'glow_lamp', l3 + dn * .020); m.part('mv_chair'); m.mark('lamp_chair_at', put(*(l3 + dn * .045)), tuple(euler(RC @ look(dn) @ rotm(90, 0, 0)))); m.body()
    m.mark('chair_sit', put(0, .455, -.055), (0, yaw, 0)); m.mark('chair', C, (0, yaw, 0)); return put

# ---------------------------------------------------------------- the bed
def pillow(w, h, t, seed=0, n=46):
    """A full pillow lying flat (x across, z towards the feet, y up): drawn-in sides, soft peaks at the corners, creases that run in from the seams."""
    u, v = np.meshgrid(np.linspace(-1, 1, n), np.linspace(-1, 1, n), indexing='ij'); u, v = np.sin(u * math.pi / 2) * .35 + u * .65, np.sin(v * math.pi / 2) * .35 + v * .65; g = np.random.default_rng(seed); out = []
    for s in (1, -1):
        X = u * w / 2 * (1 - .085 * (1 - v ** 2) * np.abs(u) ** 3); Z_ = v * h / 2 * (1 - .10 * (1 - u ** 2) * np.abs(v) ** 3); f = np.clip(1 - np.abs(u) ** 2.7, 0, 1) ** .62 * np.clip(1 - np.abs(v) ** 2.7, 0, 1) ** .62; H = f * t * (.54 if s > 0 else .40); ang = np.arctan2(v, u); rr = np.maximum(np.abs(u), np.abs(v)); cr = np.zeros_like(u)
        for c in range(4):
            cu, cv = [(1, 1), (-1, 1), (-1, -1), (1, -1)][c]; d = np.hypot(u - cu, v - cv); a = np.arctan2(v - cv, u - cu); cr += np.sin(a * g.uniform(9, 13) + g.uniform(0, 6)) * np.exp(-(d / .55) ** 2) * .55
        cr += np.sin(ang * 23 + noise3(np.stack([u, v, u * 0], -1), 2.0, seed).reshape(u.shape) * 4) * np.clip((rr - .52) / .48, 0, 1) ** 1.2 * .38; q = np.stack([X, H * s, Z_], -1); lump = noise3(q * [1, 0, 1], 3.6, seed + 3).reshape(u.shape); q[..., 1] += s * (cr * .0062 + lump * .010) * np.clip(f * 2.2, 0, 1) - .014 * np.exp(-((u - .1) ** 2 + (v + .1) ** 2) / .16) * (s > 0); out.append(grid(q, flip=s < 0, U=np.stack([X.ravel(), Z_.ravel()], 1)))
    p = join(*out); N = p.N.copy(); return Piece(p.V, p.T, None, None, p.U) if ((p.V - p.V.mean(0)) * N).sum(1).mean() > 0 else Piece(p.V, p.T[:, ::-1], None, None, p.U)
def bed(m, x0, x1, z0, z1, H, g):
    """Dark metal round a walnut plinth that glows, a deep mattress, linen and wool. The head lies in the niche at z0."""
    w, l, cx, cz = x1 - x0, z1 - z0, (x0 + x1) / 2, (z0 + z1) / 2; RH = .315
    for s in (-1, 1): m.add(gbox(.075, .150, l, .010, 0.36), 'graphite.frame', (cx + s * (w / 2 + .025), RH - .055, cz)); m.add(gbox(.060, .012, l - .02, .004, 0.36), 'steel.frame', (cx + s * (w / 2 + .024), RH + .024, cz))
    m.add(gbox(w + .125, .150, .080, .010, 0.36), 'graphite.frame', (cx, RH - .055, z1 + .030)); m.add(gbox(w + .11, .012, .064, .004, 0.36), 'steel.frame', (cx, RH + .024, z1 + .030))
    for s in (-1, 1): m.add(gprism(octo(.105, .150, .022), RH + .040, .009, 0.36, cap=0.36), 'graphite.frame', (cx + s * (w / 2 + .012), (RH + .040) / 2, z1 + .008), R=rotm(-90, 0, 0)) ; m.bolts([(cx + s * (w / 2 + .064), RH - .05, z1 - .02)], X * s, .017, .011, 'brass'); m.bolts([(cx + s * (w / 2 - .02), RH - .05, z1 + .071)], Z, .017, .011, 'brass')
    for s in (-1, 1): [m.bolts([(cx + s * (w / 2 + .0625), RH - .055, z0 + l * t)], X * s, .014, .009, 'brass') for t in (.3, .62)]; [m.add(rbox(.004, .152, .006, .001, 1), 'dark', (cx + s * (w / 2 + .0625), RH - .055, z0 + l * t)) for t in (.18, .5, .82)]
    m.bolts([(cx + u, RH - .055, z1 + .0705) for u in (-.36, .36)], Z, .014, .009, 'brass'); m.add(rbox(.006, .152, .004, .001, 1), 'dark', (cx, RH - .055, z1 + .0705))
    # plinth, set back, lit from above
    pw, pl = w - .16, l - .10; m.add(gbox(pw, .185, pl, .006, 0.36, 2, g), 'wood.case', (cx, .0925, cz - .03)); m.add(rbox(pw + .02, .02, pl + .02, .004), 'dark', (cx, .010, cz - .03))
    for s in (-1, 1): m.strip((cx + s * (w / 2 - .035), RH - .134, z0 + .15), (cx + s * (w / 2 - .035), RH - .134, z1 - .05), (-s * .18, -1, 0), 2, .85, w=.014, reach=1.6)
    m.strip((cx - w / 2 + .06, RH - .134, z1 - .030), (cx + w / 2 - .06, RH - .134, z1 - .030), (0, -1, -.18), 2, .85, w=.014, reach=1.6); m.add(rbox(w - .02, .03, l - .02, .004), 'dark', (cx, RH - .02, cz))
    MT = slab(w - .055, l - .045, .230, .075, .018, 34, lump=.006, seed=31); m.add(MT, 'cloth.sheet', (cx, RH + .090, cz - .012), R=rotm(-90, 0, 0)); top = RH + .095 + .115 + .010
    # pillows: a big one propped against the back, another leaning on it; both give where they rest
    for wd, ht, th, at, rot, sd in ((.80, .54, .245, (cx - .17, top + .215, z0 + .160), (64, 3, 4), 3), (.82, .56, .265, (cx + .12, top + .140, z0 + .400), (34, -4, -2), 8)):
        p = pillow(wd, ht, th, sd).moved(at, rotm(*rot)); V = np.asarray(p.V, float).copy(); f = top - .002; V[:, 1] = f + .016 * np.logaddexp(0, (V[:, 1] - f) / .016); V[:, 2] = z0 - .055 + .014 * np.logaddexp(0, (V[:, 2] - z0 + .055) / .014); m.add(Piece(V, p.T, None, None, p.U), 'cloth.pillow')
    d = np.load(CLOTH); C = {}
    for n in ('sheet', 'blanket'):
        V, T, U = d[n + '_V'], d[n + '_T'], d[n + '_U']; k = len(V) // 3; inner = ((T >= k) & (T < 2 * k)).all(1); nx, ny = d[n + '_n']
        if n == 'blanket': inner &= ((T - k) // nx < (d['blanket_fold'][0] - .03) * (ny - 1)).all(1)          # where the wool is folded back its underside is what one sees
        C[n] = (V + [0, .003 if n == 'blanket' else 0, 0], T[~inner], U, k)
    # the linen well under the wool is never seen: leave it out
    from mathutils.kdtree import KDTree
    V, T, U, k = C['blanket']; kt = KDTree(k); [kt.insert(v, i) for i, v in enumerate(V[:k].tolist())]; kt.balance(); nx, ny = d['blanket_n']; j = int(d['blanket_fold'][0] * (ny - 1)); hem = np.unique(np.r_[T[(T >= 2 * k).any(1)].ravel(), np.arange((j - 1) * nx, (j + 3) * nx)]); hem = hem[hem < k]; ke = KDTree(len(hem)); [ke.insert(V[i].tolist(), j) for j, i in enumerate(hem)]; ke.balance()
    Vs, Ts, Us, ks = C['sheet']; near = np.array([kt.find(v)[2] < .05 and ke.find(v)[2] > .11 for v in Vs.tolist()]); C['sheet'] = (Vs, Ts[~near[Ts].all(1)], Us, ks)
    for n, mt in (('sheet', 'cloth.sheet'), ('blanket', 'cloth.blanket')): V, T, U, _ = C[n]; m.add(Piece(V, T, None, None, U), mt, (cx, 0, cz))
    # the wool's edge is sewn over with yarn
    V, T, U, k = C['blanket']; nx, ny = d['blanket_n']; G = V[:3 * k].reshape(3, ny, nx, 3).astype(float); face = G[1] if G[1, -4:, :, 1].mean() > G[0, -4:, :, 1].mean() else G[0]; E, I = G[2, -1], face[-3]; mid = face[-1]; ln = np.r_[0, np.cumsum(np.linalg.norm(np.diff(E, axis=0), axis=1))]; at = np.arange(.012, ln[-1] - .008, .0165); pick = lambda A, s: np.stack([np.interp(s, ln, A[:, c]) for c in range(3)], 1); o = np.array([cx, 0, cz]); up = np.array([0, .0012, 0])
    e, q, n = pick(E, at), pick(I, at), pick(mid, at); out = e - n; out /= np.linalg.norm(out, axis=1, keepdims=True) + 1e-9
    for a_, b_, c_ in zip(e + out * .001, n + up, q + up): m.add(tube([a_, b_ + out[0] * .001, (b_ + c_) / 2 + up, c_ - up * 2], .0017, 5, 0), 'cloth.yarn', o)
    m.add(tube(pick(E, np.linspace(0, ln[-1], 150)) + np.array([0, .0008, 0]), .0024, 6, 0), 'cloth.yarn', o)
    return top

# ---------------------------------------------------------------- the rug
def rug(m, W, RW, a0, a1, s0, s1, g):
    w, h = a1 - a0, s1 - s0; F = facing(Y, up=(0, 0, -1)); o = W((a0 + a1) / 2, 0, (s0 + s1) / 2); nx, ny = int(w / .065), int(h / .065); x, y = np.meshgrid(np.linspace(-w / 2, w / 2, nx), np.linspace(-h / 2, h / 2, ny)); e = np.minimum(w / 2 - np.abs(x), h / 2 - np.abs(y)); z = .019 + noise3(np.stack([x, y, x * 0], -1), .9, 4).reshape(x.shape) * .0030 * np.clip(e / .3, 0, 1); p = grid(np.stack([x, y, z], -1), U=np.stack([x.ravel(), y.ravel()], 1)); m.add(p, 'rug.pile', o, R=RW @ F)
    q = soft_rect(w + .012, h + .012, .02, 400); pr = superell(.034, .027, 2.4, 10); b = sweep(pr, np.column_stack([q, np.full(len(q), .0135)]), True); b.U = np.stack([b.U[:, 1], b.U[:, 0]], 1); m.add(b, 'rug.edge', o, R=RW @ F)

# ---------------------------------------------------------------- the long cabinet by the door, and what he keeps on it
def cabinet(m, XE, z0, z1, g):
    F = Face(m, (XE, 0, (z0 + z1) / 2), -X); w, d, h = z1 - z0, .44, .70; bd = lambda a, b, c, u, v, t, ax=0, r=.005, mt='wood.case', L=.11: F.add(tess(grain(rbox(a, b, c, r), ax, g), L), mt, u, v, t)
    bd(w, .038, d + .02, 0, h, d / 2 + .02, 0, .010); bd(w - .06, .035, d - .05, 0, .125, d / 2); [bd(.034, h - .12, d - .02, s * (w / 2 - .035), h / 2 + .055, d / 2, 1) for s in (-1, 1)]; bd(w - .08, h - .14, .02, 0, h / 2 + .05, .05, 0, .003, 'wood.dark'); F.add(gbox(w - .30, .10, d - .12, .006, 0.36), 'graphite.beam', 0, .055, d / 2 - .02)
    n = 4; dw = (w - .10) / n
    for i in range(n):
        u = -(w - .10) / 2 + (i + .5) * dw
        if i in (0, 3): bd(dw - .007, h - .185, .022, u, (h - .02 + .145) / 2, d - .015, 1); hy, hx = (h + .10) / 2, u + (dw / 2 - .055) * (1 if i == 0 else -1); F.add(framed(soft_rect(.040, .16, .008, 60), [(-.004, -.004), (.007, -.004), (.007, .0035), (-.004, .001)], .0014), 'brass.rail', hx, hy, d - .003); F.add(prism(soft_rect(.038, .158, .008, 60), .003, .0005, 1), 'brass.deep', hx, hy, d - .006)
        else:
            for k in range(3): dh = (h - .185) / 3; v = .150 + (k + .5) * dh; bd(dw - .007, dh - .007, .022, u, v, d - .015); F.add(framed(soft_rect(.128, .036, .007, 60), [(-.004, -.004), (.007, -.004), (.007, .0035), (-.004, .001)], .0014), 'brass.rail', u, v + .02, d - .003); F.add(prism(soft_rect(.126, .034, .007, 60), .003, .0005, 1), 'brass.deep', u, v + .02, d - .006)
    # on it: the Ark, small enough to hold, on two brass posts
    q = -.52; top = h + .019; F.add(gbox(.62, .034, .20, .008, .12, 0, g), 'wood.dark', q, top + .017, d * .5); F.add(gbox(.585, .004, .165, .001, .3), 'brass.dull', q, top + .035, d * .5); A = np.load(os.path.join(HERE, 'cabin_ship.npz')); S = F.R @ rotm(0, 90, 0) @ rotm(-3, 0, 5); o = F(q, top + .185, d * .5)
    for f, mt in (('ark_hull', 'pale.ship'), ('ark_prows', 'brass.ship'), ('ark_engines', 'brass.ship')): V, T, G = A[f + '_V'], A[f + '_T'], A[f + '_G']; m.add(Piece(V, T[~G]), mt, o, R=S); (m.add(Piece(V, T[G]), 'amber', o, R=S) if G.any() else None)
    for a in (-.15, .17): m.add(tube([F(q + a, top + .036, d * .5), F(q + a, top + .150, d * .5)], .0042, 12, 0), 'brass.rail'); m.add(lathe([(0, 0), (.015, 0), (.016, .004), (.007, .009), (0, .009)], 24, .001), 'brass.rail', F(q + a, top + .036, d * .5))
    # a shallow bowl of stones from somewhere, an open book with a tree in it, a lens on a stand, a lamp
    c = F(.36, top, d * .52); m.add(lathe([(0, .010), (.050, .010), (.054, 0), (.066, 0), (.104, .030), (.128, .062), (.126, .066), (.119, .062), (.094, .034), (.050, .018), (0, .017)], 56, .003), 'ceramic.dark', c); [m.add(crumple(ball(1, 18, 11, *(g.uniform(.016, .030, 3) * [1, .62, 1])), .004, 30, i * 5), ('ceramic.stone', 'pale.stone', 'gun.box', 'ceramic.wall')[i % 4], c + [math.cos(i * 2.4) * .045 * (i > 0), .030 + .010 * (i % 3), math.sin(i * 2.4) * .045 * (i > 0)], rot=tuple(g.uniform(0, 360, 3))) for i in range(8)]
    b = F(.86, top, d * .55); Rb = F.R @ rotm(0, 7, 0); bw_, bh = .165, .235; m.add(prism(soft_rect(2 * bw_ + .012, bh + .010, .006, 32), .005, .0015), 'leather.pipe', b + Y * .0025, R=Rb @ rotm(-90, 0, 0))
    for sd in (-1, 1): u = np.linspace(0, 1, 16); hh = .020 * np.sin(np.clip(u * 3.0, 0, math.pi / 2)) * (1 - u * .35) + .003; m.add(toward(grid(np.stack([np.column_stack([sd * u * bw_, hh, np.full(16, v)]) for v in np.linspace(-bh / 2, bh / 2, 7)]), U=np.stack([np.tile(sd * u * bw_, 7), np.repeat(np.linspace(-bh / 2, bh / 2, 7), 16)], 1)), (0, 9, 0)), 'cloth.paper', b + Y * .003, R=Rb); m.add(toward(grid(np.stack([np.column_stack([np.full(6, sd * bw_), np.full(6, y), np.linspace(-bh / 2, bh / 2, 6)]) for y in (0, hh[-1])])), (sd * 9, 0, 0)), 'cloth.paper', b + Y * .003, R=Rb)
    q_ = np.random.default_rng(5); segs = []
    def grow(p, a, ln, w_, k):
        if k == 0: return
        pts = [p]
        for _ in range(4): a += q_.normal(0, .13); p = p + np.array([math.sin(a), math.cos(a)]) * ln / 4; pts.append(p)
        segs.append((np.array(pts), w_)); [grow(p, a + q_.uniform(.22, .62) * (1 if i % 2 else -1), ln * q_.uniform(.62, .80), w_ * .66, k - 1) for i in range(2 if k > 1 else 3)]
    grow(np.array([0., 0.]), 0, .30, .0085, 6)
    for pts, w_ in segs: P = np.column_stack([pts * .165, np.zeros(len(pts))]); dd = np.gradient(P, axis=0); dd /= np.linalg.norm(dd, axis=1, keepdims=True) + 1e-9; sd = np.column_stack([-dd[:, 1], dd[:, 0], dd[:, 2] * 0]) * w_ * .165 * .5; m.add(toward(grid(np.stack([P - sd, P + sd], 1)), (0, 0, 9)), 'black.room', b + Rb @ [.082, .0262, .080], R=Rb @ rotm(-90, 0, 0))
    m.add(lathe([(0, 0), (.0014, .006), (.0034, .016), (.0034, .150), (0, .150)], 10, .0004), 'brass.rail', b + Rb @ [-.02, .0275, .03], R=Rb @ look((.8, .02, .5)))
    e = F(1.28, top, d * .45); m.add(lathe([(0, 0), (.070, 0), (.073, .006), (.060, .014), (.018, .022), (.0085, .034), (.0075, .250), (.012, .256), (.012, .268), (0, .270)], 40, .002), 'brass.rail', e); m.add(lathe([(.058, .262), (.094, .190), (.0955, .190), (.0595, .264)], 44, .001), 'brass.old', e); m.add(lathe([(.057, .261), (.092, .191)], 44, 0), 'brass.deep', e)
    old = m.cur; m.part('glow_ceil'); Mod.add(m, ball(.022, 18, 12), 'glow_lamp.ceil', e + Y * .222); m.cur = old; m.light(e + Y * .205, (0, -1, 0), 0, .30, 1.8); m.light(e + Y * .262, (0, 1, 0), 0, .16, 1.6)
    c = F(-1.18, top, d * .5); m.add(lathe([(0, 0), (.052, 0), (.055, .006), (.040, .014), (.010, .022), (.007, .034), (.007, .120), (0, .120)], 36, .002), 'brass.rail', c); m.add(loop_lathe([(.068, -.006), (.076, -.006), (.076, .006), (.068, .006)], 56, .002), 'brass.rail', c + Y * .195, R=look(F.R @ [.25, .1, 1])); m.part('glass_lens', c + Y * .195, euler(look(F.R @ [.25, .1, 1]))); m.add(lathe([(.068, 0), (.050, .006), (.026, .010), (0, .0115)], 40, 0), 'glass', c + Y * .195, R=look(F.R @ [.25, .1, 1])); m.cur = old
    m.strip(F(-w / 2 + .20, .102, d - .10), F(w / 2 - .20, .102, d - .10), (0, -1, 0), 0, .55, w=.012, reach=1.6)
    return F, h + .019

def bedside(m, x, z, g):
    """A small walnut shelf in the niche by the pillow: a round lamp, a book, a glass of water."""
    m.add(gbox(.30, .030, .21, .007, .08, 0, g), 'wood.case', (x, 1.02, z)); [m.add(tube([(x + s * .10, 1.008, z - .10), (x + s * .10, .93, z - .098), (x + s * .10, 1.006, z + .06)], .006, 10, .03), 'brass.rail') for s in (-1, 1)]
    c = np.array([x - .075, 1.036, z - .02]); m.add(lathe([(0, 0), (.040, 0), (.043, .005), (.036, .014), (.024, .020), (0, .020)], 36, .002), 'brass.rail', c); old = m.cur; m.part('glow_bed'); Mod.add(m, ball(.050, 30, 18), 'glow_globe', c + Y * .064); m.cur = old; m.light([c + Y * .064 + np.array(o) * .035 for o in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, 0, 1))], None, 2, .046, 2.6)
    k, pg = volume(.024, .20, .14, 9, .005); R = rotm(0, 14, 0) @ rotm(0, 0, 90); m.add(k, 'leather.book', (x + .075, 1.048, z + .055), R=R, rnd=.38); m.add(pg, 'cloth.paper', (x + .075, 1.048, z + .055), R=R)
def build(m, W, RW, E1, NI, XE, ZR, quick):
    g = np.random.default_rng(12); m.body()
    S, E = (XE - .0, 10.02), (-5.98, 9.42); K, places = bookcase(m, S, E); things_on_shelves(m, K, places, g)
    rug(m, W, RW, -7.35, -2.30, 2.15, 5.30, g); BX0, BX1, BZ0, BZ1 = -7.52, -5.98, 1.50, 3.72; top = bed(m, BX0, BX1, BZ0, BZ1, .6, g); cab, ch = cabinet(m, XE, 2.15, 5.15, g); bedside(m, -5.86, ZR - .20, g)
    CC = W(-6.72, 0, 1.46); YAW = 77.0; put = chair(m, CC, YAW)
    # ---- unseen: where he can walk, and what he bumps into
    P = lambda *a: W(*a)[[0, 2]]; ground(m, -12.9, XE + .25, .62, 11.4); arc = [K.at(a, 0, .12)[[0, 2]] for a in np.linspace(0, K.L, 14)]; wl = lambda q, h=2.4: wallrun(m, [tuple(x) for x in q], h)
    wl([(XE - .02, 7.80), (XE - .02, 10.0)] ); wl(arc + [K.at(K.L + .02, 0, -.40)[[0, 2]], P(-8.60, 0, 1.0), P(-8.60, 0, .04), P(0, 0, .04), P(-.02, 0, 1.02)]); wl([P(-.02, 0, 1.02), P(.20, 0, 1.02), P(.20, 0, .66), P(.98, 0, .66), P(.98, 0, 1.72), P(1.40, 0, 1.72), P(1.40, 0, 2.94), P(.20, 0, 2.94), P(.20, 0, 2.58), P(-.02, 0, 2.58), P(-.02, 0, 3.1), (BX0 - .06, ZR + .05), (BX0 - .06, BZ1 + .08), (BX1 + .06, BZ1 + .08), (BX1 + .06, ZR + .05), (XE - .02, ZR + .05)]); wl([(XE - .50, ZR), (XE - .50, 5.20), (XE - .02, 5.20), (XE - .02, 6.20)])
    wl([(CC[0] + math.cos(t) * .53, CC[2] + math.sin(t) * .53) for t in np.linspace(0, tau, 15)], 1.2)
    # ---- places to be
    cx, cz = (BX0 + BX1) / 2, (BZ0 + BZ1) / 2; m.mark('use_bunk', (BX1 + .42, 0, 2.95), (0, -90, 0), label='Lie down'); m.mark('hand_bunk', (BX1 - .15, top + .02, 2.95), (0, 90, 0)); m.mark('bed_edge', (BX1 - .16, top + .005, 2.95), (0, -90, 0)); m.mark('bed_lie', (cx, top + .005, cz - .23), (0, 180, 0)); aim(m, 'view_bed_side', np.array([-3.55, 1.28, 2.18]), np.array([-7.1, .86, 3.75])); aim(m, 'view_bunk', np.array([cx, top + .30, BZ0 + .36]), W(-3.4, 1.7, 0))
    m.mark('use_chair', put(.0, 0, .80), (0, YAW, 0), label='Sit'); m.mark('hand_chair', put(.10, 1.26, .43), (0, YAW, 0)); aim(m, 'view_chair_side', put(1.55, 1.12, 1.75), put(.10, .86, -.40)); m.mark('use_lights', (XE - .30, 0, 8.35), (0, -90, 0), label='Lights'); m.mark('hand_lights', (XE - .04, 1.24, 8.35), (0, -90, 0)); m.mark('use_blinds', W(-2.92, 0, .42), tuple(euler(np.column_stack([-NI if False else E1 * 0 + np.cross(Y, NI), Y, NI]))), label='Blinds'); m.mark('hand_blinds', W(-2.92, 1.22, .02), (0, 125 - 180, 0))
    m.mark('use_lumen', K.at(places['lumen'][0], 0, .62), tuple(euler(K.rot(places['lumen'][0]))), label='Look at it'); m.mark('hand_lumen', K.at(places['lumen'][0], places['lumen'][1] + .13, .03), (0, 180, 0)); aim(m, 'view_lumen', K.at(places['lumen'][0] - .05, 1.60, .50), K.at(places['lumen'][0], places['lumen'][1] + .11, -.15)); m.mark('door2', W(.10, 0, 1.80), tuple(euler(np.column_stack([np.cross(Y, E1), Y, E1]))))
    m.mark('probe_a', (-6.2, 2.0, 6.2), size=[10.6, 4.6, 11.0], intensity=1.0); m.mark('fog_out', W(-4.3, 1.6, -9.0), (0, 125, 0), size=[26, 14, 16]); m.mark('snd_quiet', (-5, 1.6, 6), cue='bed_cabin', db=-8, range=10)
    m.mark('win_mid', W(-4.3, 1.95, .1)); m.mark('case_mid', K.at(K.L * .55, 1.6, 0), tuple(euler(K.rot(K.L * .55)))); m.mark('niche', (cx, 1.55, ZR + .25))

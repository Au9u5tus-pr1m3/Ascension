"""The fibre arch: glass fibres sweep from round pedestals over the path into racks of plugs, a tunnel of hair with light running through it."""
from parts_spine import *
L = 22; m = Mod('fibre_arch', L, 33); g = m.rng
def ss(a): a = np.clip(a, 0, 1); return a * a * (3 - 2 * a)
r = Route(m, [(.85 * math.sin(tau * z / L) * ss(z / 4.5) * ss((L - z) / 4.5), z) for z in np.linspace(0, L, 45)])
PED = [3.1, 8.3, 14.1, 19.3]; PLAT, PR = 1.80, .98; JOB = 11.2
shell(m, L); portal(m, 0, 1); portal(m, L, -1); r.floor('rib'); r.skirt(-1); r.overhead(n=5)
gaps = list(zip([0] + [q + PR + .02 for q in PED], [q - PR - .02 for q in PED] + [r.L]))
for a, b in gaps: r.skirt(1, a, b)
for q in PED: r.keepout(1, q - PR - .06, q + PR + .06)
r.wall(1, high=False); r.lamps([(-1, 1.6), (-1, 6.2), (-1, 13.4), (-1, 18.6)])
def lat(P): q = np.interp(P[..., 2], r.P[:, 2], r.S); return (P[..., 0] - np.interp(q, r.S, r.P[:, 0])) * np.interp(q, r.S, r.X[:, 0]), q

# ---------------------------------------------------------------- glass
FR = .0024
def strands(P, w, part, rnd=None, depth=None, rad=FR, sides=4, mat='glass'):
    """P is (strands, points, 3). uv.x runs 0..1 along each strand, uv.y is metres; colour g is how deep it lies in its bundle, b is its own random."""
    if part not in m.parts: m.part(part); m.body()
    n, k = P.shape[:2]; d = np.gradient(P, axis=1); d /= np.linalg.norm(d, axis=2, keepdims=True) + 1e-9; w = np.broadcast_to(np.asarray(w, float), (n, 3))[:, None, :]; a = w - d * np.sum(w * d, 2, keepdims=True); a /= np.linalg.norm(a, axis=2, keepdims=True) + 1e-9; b = np.cross(d, a); t = np.arange(sides) / sides * tau
    N = a[:, :, None] * np.cos(t)[None, None, :, None] + b[:, :, None] * np.sin(t)[None, None, :, None]; V = P[:, :, None] + N * rad; ln = np.concatenate([np.zeros((n, 1)), np.cumsum(np.linalg.norm(np.diff(P, axis=1), axis=2), 1)], 1)
    i, j = np.meshgrid(np.arange(k - 1), np.arange(sides), indexing='ij'); i, j = i.ravel(), j.ravel(); q = (j + 1) % sides; T = np.vstack([np.stack([i * sides + j, (i + 1) * sides + q, i * sides + q], 1), np.stack([i * sides + j, (i + 1) * sides + j, (i + 1) * sides + q], 1)])[:, ::-1]
    for s in range(n): U = np.stack([np.repeat(ln[s] / ln[s, -1], sides), np.repeat(ln[s], sides)], 1); m.add(Piece(V[s].reshape(-1, 3), T, N[s].reshape(-1, 3), np.full(k * sides, 1. if depth is None else depth[s]), U), mat, part=part, rnd=g.random() if rnd is None else rnd[s])
def herm(p0, t0, p1, t1, n): t = np.linspace(0, 1, n)[None, :, None]; p0, t0, p1, t1 = (np.asarray(v, float)[:, None, :] for v in (p0, t0, p1, t1)); return (2 * t**3 - 3 * t**2 + 1) * p0 + (t**3 - 2 * t**2 + t) * t0 + (3 * t**2 - 2 * t**3) * p1 + (t**3 - t**2) * t1
def through(K, D, S, n, fuzz=.022):
    """Smooth strands through control points K with directions D (each a list of (strands,3)); S scales the pull of each stretch."""
    N = len(K[0]); out = []
    for i, k in enumerate(n):
        c = np.linalg.norm(K[i + 1] - K[i], axis=1, keepdims=True); q = herm(K[i], D[i] * c * S[i][0], K[i + 1], D[i + 1] * c * S[i][1], k); o = g.normal(0, fuzz * min(1, c.mean() / 1.2), (N, 1, 3)) * np.where(g.random((N, 1, 1)) < .05, 3.2, 1); q = q + o * np.sin(np.linspace(0, math.pi, k))[None, :, None] ** 1.5; out.append(q if i == 0 else q[:, 1:])
    P = np.concatenate(out, 1); l, q = lat(P); push = np.clip((2.16 - P[..., 1]) / .25, 0, 1); lim = .80; sx = np.where(l > 0, 1., -1.); need = np.maximum(0, lim - np.abs(l)) * push * sx; X_ = np.stack([np.interp(q, r.S, r.X[:, 0]), np.zeros_like(q), np.interp(q, r.S, r.X[:, 2])], -1); return P + X_ * need[..., None]
def comb(c, ax, dr, slots=14, rows=3, sx=.0225, sy=.020, rod=3.7):
    """The toothed clamp that holds a bundle flat. Returns each strand's place in it."""
    up = np.cross(dr, ax); up = up if up[1] > 0 else -up; R = np.column_stack([unit(ax), unit(up), unit(np.cross(ax, up))]); G = Frame(m, c, R=R); w = slots * sx + .05; h = rows * sy + .012
    for y in (-1, 1): G.add(prism(octo(w, .024, .006), .048, .005), 'pale', (0, y * (h / 2 + .010), 0))
    for x in (-1, 1): G.add(prism(octo(.026, h + .040, .008), .056, .005), 'pale', (x * (w / 2 - .008), 0, 0)); G.bolts([(x * (w / 2 - .008), 0, .028)], r=.0085)
    peg = lathe([(.0044, 0), (.0034, .015), (0, .015)], 6, 0)
    for i in range(slots + 1):
        x = (i - slots / 2) * sx; G.add(rbox(.004, h, .040, .001, 1), 'gun', (x, 0, 0)); [G.add(peg, 'steel', (x, y * (h / 2 + .010), z), R=look((0, 0, sg))) for y in (-1, 1) for z, sg in ((.024, 1), (-.024, -1))]
    for x in (-1, 1): a = G.p((x * (w / 2 - .03), h / 2 + .02, 0)); m.add(tube([a, a + [0, .05, 0], [a[0], rod, a[2]]], .0045, 6, 0), 'steel'); m.add(lathe([(0, 0), (.009, 0), (.009, .06), (0, .06)], 8, .001), 'brass', a + [0, .12, 0])
    return np.array([G.p(((i % slots - (slots - 1) / 2) * sx, ((i // slots) - (rows - 1) / 2) * sy, 0)) for i in range(slots * rows)])

# ---------------------------------------------------------------- pedestals
fer = lathe([(.0145, 0), (.0145, .022), (.0105, .026), (.0105, .066), (.0082, .070), (.0082, .088), (0, .088)], 9, 0)
def pedestal(n, q):
    c = r.at(q, PLAT); P = Frame(m, c, r.yaw(q) - 90); lt = lambda prof, mt, seg=80, b=.012: P.add(lathe(prof, seg, b), mat=mt)
    lt([(0, 0), (PR, 0), (PR, .10), (PR - .03, .14), (PR - .10, .14), (0, .14)], 'graphite'); lt([(PR - .11, .13), (PR - .11, .24)], 'dark'); P.add(loop_lathe([(PR - .20, .235), (PR - .035, .235), (PR - .015, .26), (PR - .015, .37), (PR - .045, .40), (PR - .20, .40)], 80, .012, n=2), 'graphite')
    lt([(PR - .15, .39), (PR - .15, .50)], 'dark'); P.add(loop_lathe(circle(.021, 12) + [PR - .095, .445], 88, 0), 'brass'); P.add(loop_lathe([(PR - .24, .655), (PR - .085, .655), (PR - .065, .675), (PR - .065, .755), (PR - .10, .79), (PR - .24, .79)], 80, .012, n=2), 'steel'); lt([(0, .775), (PR - .15, .775), (PR - .15, .815), (PR - .17, .828), (0, .828)], 'gun', 88, .008)
    for i in range(20): a = i / 20 * tau; P.add(bolt(.013, .010), 'steel', (math.cos(a) * (PR - .165), .790, math.sin(a) * (PR - .165)))
    for a in np.radians(np.arange(8, 368, 60)):   # fixed pale clamps that hold the rings
        G = Frame(m, P.p((math.sin(a) * (PR - .02), .30, math.cos(a) * (PR - .02))), R=P.R @ rotm(0, math.degrees(a), 0)); G.add(prism([(-.15, -.10), (.15, -.10), (.15, .05), (.11, .10), (-.11, .10), (-.15, .06)], .055, .013, 3), 'pale', (0, 0, .012)); G.socks([(x, y, .040) for x in (-.11, .11) for y in (-.06, .05)], r=.0115); G.add(flat([(-.010, -.04), (.010, -.04), (.010, .04), (-.010, .04)]), 'amber', (.045, -.01, .0405)); G.add(rbox(.07, .46, .05, .010), 'gun', (0, .26, -.055)); G.add(prism(octo(.13, .075, .02), .06, .010), 'graphite', (0, .43, -.035)); G.bolts([(0, .43, -.004)], r=.012)
    # the selector ring turns slowly between them
    P.part(f'mv_ring_{n}', (0, .57, 0)); P.add(loop_lathe([(PR - .21, .505), (PR - .075, .505), (PR - .05, .53), (PR - .05, .615), (PR - .075, .645), (PR - .21, .645)], 80, .010, n=2), 'graphite')
    for i in range(48): a = i / 48 * tau; P.add(rbox(.006, .05 if i % 6 == 0 else .024, .004, .001, 1), 'pale' if i % 6 else 'brass', (math.sin(a) * (PR - .049), .572, math.cos(a) * (PR - .049)), rot=(0, math.degrees(a), 0))
    for a in np.radians((20, 140, 260)): G = Frame(m, P.p((math.sin(a) * (PR - .045), .575, math.cos(a) * (PR - .045))), R=P.R @ rotm(0, math.degrees(a), 0)); G.add(prism(octo(.19, .105, .024), .040, .010, 3), 'pale', (0, 0, .010)); G.socks([(-.065, 0, .030), (.065, 0, .030)], r=.010)
    P.body(); F2 = []
    for rad, k in ((PR - .24, 44), (PR - .345, 38), (PR - .45, 30), (PR - .56, 22)):
        P.add(band(rad + .022, .044, .014, 72, .004), 'steel', (0, .832, 0))
        for i in range(k): a = (i + .5 * (k % 4 == 2)) / k * tau; p = P.p((math.cos(a) * rad, .838, math.sin(a) * rad)); m.add(fer, 'steel' if g.random() < .8 else 'brass', p); F2.append(p + [0, .086, 0])
    P.add(lathe([(0, .82), (.28, .82), (.28, .88), (.22, .93), (.09, .95), (.07, 1.02), (0, 1.02)], 48, .012), 'pale'); P.socks([(math.cos(a) * .24, .905, math.sin(a) * .24) for a in np.arange(0, tau, tau / 6)], (0, 1, 0), .013); return np.array(F2), c
ends = []
for n, q in enumerate(PED, 1): ends.append(pedestal(n, q))
for q in PED: m.lamp(r.at(q - .16, PLAT - PR - .012, .185), r.yaw(q) + 90)

# ---------------------------------------------------------------- racks of plugs on the port side
RF = 1.10; NC = 33; qe = np.linspace(.32, r.L - .32, NC + 1); LV = [.66, 1.11, 1.56, 2.01, 2.46, 2.91]; COLS = {}
pin = lathe([(.0078, 0), (.0078, .040), (.0050, .045), (.0050, .082), (0, .082)], 7, 0); cap = lathe([(.0085, 0), (.0085, .030), (0, .032)], 7, 0)
def rack_frame(k): a, b = r.at(qe[k], -RF), r.at(qe[k + 1], -RF); d = -unit((b - a) * [1, 0, 1]); return Frame(m, (a + b) / 2, R=np.column_stack([d, Y, np.cross(d, Y)])), np.linalg.norm(b - a)
def isjob(k): return abs((qe[k] + qe[k + 1]) / 2 - JOB) < .98
def pins(k): F, w = COLS[k]; return F, w, [(x, y) for x in np.linspace(-.19, .19, 8) for y in np.linspace(-.105, .105, 5)]
want = {}   # blocks that a bundle runs to
plan = [(0, -1.7, 3), (0, -.5, 5), (0, .5, 2), (0, 1.4, 4), (0, 2.4, 3), (0, 3.3, 1), (1, -1.9, 4), (1, -1.0, 2), (1, -.1, 5), (1, .7, 1), (1, 1.4, 3), (1, 1.75, 5), (2, -1.6, 4), (2, -.9, 2), (2, .1, 5), (2, 1.1, 3), (2, 2.0, 1), (2, 2.9, 4), (3, -1.9, 2), (3, -1.0, 5), (3, -.1, 3), (3, .7, 1), (3, 1.5, 4), (3, 2.1, 2)]
for k in range(NC): COLS[k] = rack_frame(k)
for b, (p, dq, lv) in enumerate(plan):
    k = int(np.clip(np.searchsorted(qe, PED[p] + dq) - 1, 0, NC - 1)); tr = 0
    while isjob(k) or (k, lv) in want: k = int(np.clip(k + (1 if tr % 2 == 0 else -1) * (tr + 1), 0, NC - 1)); tr += 1
    want[k, lv] = b
for k in range(NC):
    F, w = COLS[k]
    if isjob(k): continue
    F.add(rbox(w + .05, 3.3, .04, .004, 1), 'dark', (0, 1.95, -.36)); [F.add(tube([(x, .34, -.30), (x, 3.6, -.30)], rr, 9, 0), mt) for x, rr, mt in ((-.18, .03, 'dark'), (.05, .018, 'brass'), (.2, .04, 'graphite'))]
    for iv, y in enumerate(LV):
        spare = g.random() < .30; F.add(prism([(-.27, -.022), (.27, -.022), (.30, .008), (.30, .022), (-.30, .022), (-.30, .008)], .30, .008), 'graphite' if (k + iv) % 3 else 'steel', (0, y - .185, -.11))
        if (k, iv) in want or spare:
            F.add(prism([(-.262, -.150), (.262, -.150), (.262, -.09), (.246, -.075), (.246, -.02), (.262, -.005), (.262, .055), (.246, .07), (.246, .12), (.225, .150), (-.225, .150), (-.246, .12), (-.246, .07), (-.262, .055), (-.262, -.005), (-.246, -.02), (-.246, -.075), (-.262, -.09)], .085, .009, 2), 'pale', (0, y, -.085)); F.add(rbox(.44, .262, .02, .004), 'gun', (0, y, -.036))
            for j in range(5): F.add(rbox(.455, .018, .028, .004), 'pale', (0, y - .105 + j * .0525 - .0262, -.026))
            F.bolts([(x, y + a, -.0425) for x in (-.243, .243) for a in (-.115, .035)], r=.0085); F.add(rbox(.40, .22, .16, .01), 'graphite', (0, y, -.20))
            for x, a in pins(k)[2]: F.add(pin if (k, iv) in want or g.random() < .5 else cap, 'steel' if g.random() < .85 else 'brass', (x, y + a, -.028), rot=(90, 0, 0))
        else: F.panel(w - .15, .30, (0, y, -.10 + g.uniform(-.03, .03)), mat=g.choice(['graphite', 'graphite', 'pale', 'dark']), c=.05, inset=.04 if g.random() < .5 else 0, amber=.3 if g.random() < .25 else 0); (F.vent(.26, .10, (0, y - .03, -.06)) if g.random() < .3 else None)
for k in range(NC + 1):   # uprights
    if (k < NC and isjob(k)) and (k > 0 and isjob(k - 1)): continue
    F = Frame(m, r.at(qe[k], -RF), r.yaw(qe[k]) + 90); big = k % 4 == 2; a = [(.050, .33)] + sum([[(.050, y + .10), (.078, y + .14), (.078, y + .29), (.050, y + .33)] for y in LV[:-1]], []) + [(.050, 3.6)]
    F.add(prism(a + [(-x, y) for x, y in a[::-1]], .16 if not big else .22, .010), 'graphite' if not big else 'pale', (0, 0, -.06)); F.socks([(0, y + .215, .022 if not big else .052) for y in LV[:-1]], r=.013)
    if big: F.pipe([(0, .4, .075), (0, 1.32, .075), (.0, 3.5, .075)], .013, 'brass', clamps=6); F.panel(.12, .46, (0, 1.56, .05), mat='graphite', c=.03, amber=.3)
m.add(rail(r.line(.3, r.L - .3, -(RF - .02), 3.62, .3), .30, .16, .02, 0), 'graphite')

# ---------------------------------------------------------------- the bundles
WY = np.array([0, 1., 0])
for p in range(4):
    F2, c = ends[p]; mine = sorted([(kv, b) for kv, b in want.items() if plan[b][0] == p], key=lambda t: t[0][0]); base = np.vstack([F2 + [.004, 0, 0], F2 - [.004, 0, 0]]); base = base[np.argsort(base[:, 2] + g.normal(0, .02, len(base)))]; sl = np.array_split(np.arange(len(base)), len(mine))
    for (kv, b), idx in zip(mine, sl):
        k, lv = kv; F, w, pp = pins(k); tgt = F.p((0, LV[lv], .055)); cen = base[idx].mean(0); u = unit((tgt - cen) * [1, 0, 1]); ax = np.cross(u, WY); ax = ax if ax[2] > 0 else -ax; sp = tgt - cen; hi = 2.36 + .055 * lv + .10 * (b % 3); idx = g.permutation(idx)[:40]; S = base[idx]; n = len(S)
        lc = lambda x, y: r.at(float(np.interp(cen[2] + sp[2] * (PLAT - x) / (PLAT + RF), r.P[:, 2], r.S)), x, y)
        d1 = unit(u + [0, .42, 0]); d2 = unit(u - [0, .22, 0]); c1 = comb(lc(.98, hi - .18), ax, d1); c2 = comb(lc(-.22 - .03 * (5 - lv), hi + .14 + .02 * lv), ax, d2) if b % 2 == 0 or lv < 3 else None
        o = np.argsort((S - cen) @ ax); S = S[o]; rk = (np.arange(n) * 14 / n).astype(int); row = np.zeros(n, int)
        for q in range(14): t = np.where(rk == q)[0]; row[t[np.argsort((S[t] - cen) @ -u)]] = np.arange(len(t))[::-1] * -1 + len(t) - 1 if False else np.arange(len(t))
        slot = np.minimum(row, 2) * 14 + rk; pr = np.array([F.p((x, LV[lv] + y, .056)) for x, y in pp]); sx = 1 if ax @ F.R[:, 0] > 0 else -1; order = np.lexsort((pr[:, 1], pr @ (ax))); E = np.zeros((n, 3)); so = np.lexsort((-row, rk)); E[so] = pr[order[np.linspace(0, 39, n).astype(int)]]
        up = np.tile(WY, (n, 1)) + g.normal(0, .06, (n, 3)) + (S - c) * [.35, 0, .35]; inn = np.tile(-F.R[:, 2], (n, 1)); D1, D2 = np.tile(d1, (n, 1)), np.tile(d2, (n, 1)); dp = np.array([.35, .65, 1.])[np.minimum(row, 2)]
        if c2 is not None: K = [S, c1[slot], c2[slot], E]; D = [up, D1, D2, inn]; Sc = [(1.05, .9), (.95, .95), (1.05, .85 if lv > 2 else 1.25)]; nn = [13, 5, 13]
        else: K = [S, c1[slot], E]; D = [up, D1, inn]; Sc = [(1.05, .9), (1.15, .95)]; nn = [13, 17]
        strands(through(K, D, Sc, nn), ax, 'glass_fibres', depth=dp)
# long hair swept back along the roof, and curtains that fall from the dark behind the pedestals
for i, (q0, q1, x0, x1, y0) in enumerate([(.4, 7.0, .55, -.35, 2.78), (2.2, 9.5, -.55, .5, 2.92), (6.0, 13.2, .7, -.2, 2.86), (9.0, 16.4, -.5, .45, 2.96), (12.2, 19.0, .3, -.6, 2.84), (15.5, 21.7, .7, -.1, 2.95)]):
    qs = np.linspace(q0, q1, 4); xs = np.linspace(x0, x1, 4); cs = []
    for j in range(4): d = unit(r.at(min(qs[j] + .1, r.L), 0) - r.at(max(qs[j] - .1, 0), 0) + [.0001, 0, 0]); ax = np.cross(WY, d); cs.append((comb(r.at(qs[j], xs[j], y0 + [.25, 0, .02, .30][j]), ax, d), d))
    N = 42; strands(through([c[0] for c in cs], [np.tile(c[1], (N, 1)) for c in cs], [(1, 1)] * 3, [8, 8, 8], .05), X, 'glass_fibres', sides=3, depth=np.repeat([.4, .7, 1.], 14))
for p, q in enumerate(PED):
    F2, c = ends[p]
    for j, (dq, x) in enumerate(((-.55, 2.55), (.35, 2.75), (.95, 2.35))):
        T = r.at(np.clip(q + dq, .3, r.L - .3), x, 4.55); N = 34; A = T + np.stack([g.normal(0, .10, N), np.zeros(N), g.normal(0, .16, N)], 1); th = g.uniform(0, tau, N); rd = np.sqrt(g.random(N)) * .30; bk = c + (T - c) * [.42, 0, .42] + [0, .93, 0]; E = bk + np.stack([np.cos(th) * rd * .8, np.zeros(N), np.sin(th) * rd], 1); E = F2[np.argmin(((E[:, None] - F2[None]) ** 2).sum(2), 1)]
        strands(through([A, E], [np.tile([0, -1., 0], (N, 1)) + g.normal(0, .08, (N, 3)), np.tile([0, -1., 0], (N, 1))], [(1.2, 1.2)], [15], .07), Z, 'glass_fibres', sides=3, depth=g.uniform(.2, .6, N))

# ---------------------------------------------------------------- the splice bay: twelve strands within reach, one of them dead
J = Frame(m, r.at(JOB, -(.725 + .30)), r.yaw(JOB) + 90)
J.add(rbox(1.95, 3.3, .04, .004), 'dark', (0, 1.95, -.42)); [J.add(rbox(.05, 3.0, .45, .008), 'graphite', (s * .955, 1.8, -.26)) for s in (-1, 1)]
for s in (-1, 1): J.add(prism([(-.075, .34), (.075, .34), (.075, .95), (.055, 1.0), (.055, 2.20), (.10, 2.30), (.10, 2.62), (-.075, 2.62)], .24, .016, 3), 'pale', (s * .93, 0, -.03), scale=(s, 1, 1)); J.socks([(s * .93, y, .092) for y in (.50, .86, 1.5, 2.42)], r=.014); J.add(stripe(.10, .035, .8), 'amber', (s * .925, 2.12, .0915)); J.pipe([(s * .80, .5, -.22), (s * .80, 1.1, -.22), (s * .80, 2.6, -.22)], .016, 'brass', clamps=4)
J.add(prism([(-.12, -.36), (.0, -.36), (.06, -.30), (.06, -.10), (-.02, -.02), (-.12, -.02)], 1.74, .014, 3), 'graphite', (0, 2.62, -.12), rot=(0, -90, 0)); J.panel(1.2, .15, (0, 2.42, -.055), mat='pale', c=.03, amber=.5)
bx = lambda poly, ln, mt, b=.012, **k: J.add(prism([(-z, y) for z, y in poly], ln, b, 3), mt, rot=(0, 90, 0), **k)
bx([(-.06, .33), (.10, .33), (.10, .60), (.16, .74), (.16, .96), (.12, 1.01), (-.10, 1.11), (-.40, 1.11), (-.40, .33)], 1.76, 'graphite', .016); [J.panel(.50, .17, (x, .85, .16), mat='pale', c=.03, amber=.4 if x > 0 else 0) for x in (-.56, 0, .56)]; [J.vent(.42, .12, (x, .47, .10)) for x in (-.5, .5)]; J.panel(.36, .14, (0, .47, .10), mat='graphite', c=.02)
TI = 24; ds = np.array([0, math.sin(math.radians(TI)), math.cos(math.radians(TI))]); SX = (np.arange(12) - 5.5) * .104; SY, SZ = 1.265, -.115
bx([(-.36, 1.10), (-.02, 1.10), (-.02, 1.135), (-.105, 1.345), (-.16, 1.375), (-.36, 1.375)], 1.50, 'pale', .012); J.add(plate(1.36, .118, .012, .02, .004), 'gun', (0, SY, SZ), rot=(-TI, 0, 0)); J.add(rail([(-.70, 1.385, -.18), (.70, 1.385, -.18)], .06, .016, .004, 0), 'steel')
for i in range(12):
    p = np.array([SX[i], SY, SZ]) + ds * .006; J.add(lathe([(.0165, 0), (.0225, 0), (.0225, .010), (.0165, .013)], 26, .002), 'brass', p, R=look(ds)); J.add(lathe([(0, 0), (.0165, 0), (.0165, .001), (0, .001)], 20, 0), 'black', p + ds * .002, R=look(ds)); J.add(flat([(-.012, -.003), (.012, -.003), (.012, .003), (-.012, .003)], .002), 'amber' if i % 3 == 0 else 'pale', np.array([SX[i], SY, SZ]) + J.R.T @ J.R @ rotm(-TI, 0, 0) @ [0, -.042, .006], rot=(-TI, 0, 0)); J.mark(f'socket_{i + 1:02d}', p, (-TI, 0, 0))
    J.part(f'glow_sock_{i + 1:02d}', p); J.add(lathe([(.0232, .001), (.0252, .001), (.0252, .003), (.0232, .003)], 26, 0), 'glow_amber', p, R=look(ds)); J.body()
J.add(prism(octo(1.30, .055, .012), .07, .008), 'pale', (0, 2.235, .02)); J.add(rbox(1.24, .02, .05, .004), 'gun', (0, 2.202, .02)); [J.add(tube([(x, 2.25, .02), (x, 2.36, -.02), (x, 2.45, -.12)], .010, 8, .05), 'steel') for x in (-.55, .55)]
TX = SX * .92 + .085 + np.array([.02, -.015, .01, .03, -.02, .0, .025, -.01, .015, -.03, .01, .02]); A = np.stack([TX, np.full(12, 2.195), np.full(12, .02)], 1); E = np.stack([SX, np.full(12, SY), np.full(12, SZ)], 1) + ds * .098; mid = (A + E) / 2 + np.stack([np.array([.05, -.03, .02, .06, -.05, .03, -.04, .05, .0, -.05, .04, -.02]), np.array([-.05, .02, -.08, .0, -.03, -.09, .03, -.06, -.02, -.10, .01, -.05]), np.array([.10, .055, .13, .075, .11, .065, .12, .085, .14, .06, .105, .08])], 1)
J2 = lambda Q: Q @ J.R.T + J.o; dm = E - A; dm /= np.linalg.norm(dm, axis=1, keepdims=True); PS = through([J2(A), J2(mid), J2(E)], [np.tile(J.d((0, -1, .25)), (12, 1)), dm @ J.R.T, np.tile(J.d(-ds), (12, 1))], [(.9, .9), (.9, 1.2)], [15, 17], .0); N4 = [f'mv_strand_{i + 1:02d}' for i in range(12)]
for i in range(12):
    J.part(N4[i], A[i]); m.body(); strands(PS[i:i + 1], J.R[:, 0], N4[i], depth=[1.], rad=.0034, sides=6); s0 = np.array([SX[i], SY, SZ]) + ds * .006; J.part(f'mv_plug_{i + 1:02d}', s0, (-TI, 0, 0)); pl = lambda prof, mt, b=.0015, sg=20: J.add(lathe(prof, sg, b), mt, s0, R=look(ds))
    pl([(0, -.022), (.006, -.022), (.006, .002), (0, .002)], 'ceramic'); pl([(0, .001), (.0145, .001), (.0145, .020), (.0120, .024), (.0120, .030), (0, .030)], 'steel'); pl([(.0, .029), (.0135, .029), (.0155, .033), (.0155, .066), (.0125, .074), (0, .074)], 'pale'); pl([(.0157, .040), (.0168, .041), (.0168, .046), (.0157, .047)], 'amber' if i % 3 == 0 else 'graphite'); pl([(0, .073), (.0075, .073), (.0055, .098), (0, .098)], 'rubber', .001, 14); [J.add(rbox(.0025, .003, .022, .0008, 1), 'gun', s0 + rotm(-TI, 0, 0) @ [math.cos(a) * .0156, math.sin(a) * .0156, .055], R=rotm(-TI, 0, 0) @ rotm(0, 0, math.degrees(a) - 90)) for a in np.arange(0, tau, tau / 8)]; m.body(); J.mark(f'plug_{i + 1:02d}', s0, (-TI, 0, 0))
# a tester with its dark screen, and the joining tool in its cradle
J.add(prism(octo(.27, .19, .03), .06, .012, 3), 'graphite', (.60, 1.60, -.33), rot=(-8, -14, 0)); J.add(rbox(.21, .125, .006, .002), 'screen', (.60 - .0075, 1.604, -.2985), rot=(-8, -14, 0)); J.mark('screen_fibre', (.592, 1.605, -.2935), (-8, -14, 0), w=.205, h=.12); J.add(tube([(.60, 1.50, -.35), (.60, 1.42, -.33), (.60, 1.38, -.25)], .012, 9, .04), 'gun'); J.socks([(.492, 1.52, -.327), (.708, 1.52, -.273)], r=.007)
J.add(prism([(-.10, -.02), (.09, -.03), (.11, .01), (.10, .035), (-.06, .045), (-.11, .02)], .045, .012, 3), 'pale', (-.62, 1.445, -.25), rot=(0, 18, 0)); J.add(lathe([(0, 0), (.014, 0), (.012, .05), (.006, .07), (0, .07)], 18, .002), 'brass', (-.525, 1.445, -.28), R=look(rotm(0, 18, 0) @ [1, 0, 0])); J.add(rbox(.12, .02, .09, .005), 'gun', (-.62, 1.405, -.25), rot=(0, 18, 0)); J.add(tube([(-.72, 1.45, -.22), (-.80, 1.40, -.2), (-.80, 1.2, -.3), (-.78, .9, -.3)], .008, 8, .08), 'rubber')

# ---------------------------------------------------------------- a splicer head that wanders on a ceiling rail above the pedestals
m.add(rail(r.line(1.2, r.L - 1.2, 1.95, 3.45, .3), .07, .10, .010, 0), 'steel'); m.add(rail(r.line(1.2, r.L - 1.2, 1.95, 3.56, .3), .20, .09, .014, 0), 'graphite'); qq = np.linspace(1.8, r.L - 1.8, 26); m.mark('rail_head', r.at(qq[0], 1.95, 3.4), pts=[[round(float(v), 4) for v in (q, *r.at(q, 1.95)[[0, 2]], r.yaw(q) - 90)] for q in qq])
H = Frame(m, r.at(5.6, 1.95, 3.40), r.yaw(5.6) - 90); H.part('mv_head'); H.add(prism(octo(.26, .10, .025), .16, .012, 3), 'graphite', (0, -.02, 0)); [H.add(lathe([(0, -.02), (.035, -.02), (.035, .02), (0, .02)], 20, .003), 'steel', (x, .035, z), rot=(90, 0, 0)) for x in (-.08, .08) for z in (-.055, .055)]; H.add(lathe([(0, -.30), (.030, -.30), (.030, -.05), (0, -.05)], 24, .003), 'steel'); H.add(lathe([(0, -.34), (.055, -.34), (.055, -.27), (0, -.27)], 28, .006), 'brass')
H.part('mv_head_arm', (0, -.33, 0), parent='mv_head'); H.add(prism([(-.075, .05), (.075, .05), (.095, -.06), (.095, -.24), (.05, -.30), (-.05, -.30), (-.095, -.24), (-.095, -.06)], .15, .020, 3), 'pale', (0, -.38, .02), rot=(-18, 0, 0)); H.panel(.12, .13, (0, -.47, .118), rot=(-18, 0, 0), mat='graphite', c=.03); H.add(lathe([(0, -.09), (.040, -.09), (.040, .09), (0, .09)], 24, .005), 'gun', (0, -.33, 0), rot=(0, 0, 90)); H.add(prism([(-.055, 0), (.055, 0), (.040, -.13), (-.040, -.13)], .10, .014, 3), 'pale', (0, -.655, .115), rot=(-18, 0, 0))
for i in range(5): H.add(lathe([(0, 0), (.005, 0), (.004, .055), (0, .055)], 8, .0005), 'steel', (-.028 + i * .014, -.775, .155), R=look((0, -.95, .31)))
H.part('glow_head', (0, -.60, .19), parent='mv_head_arm'); H.add(lathe([(0, 0), (.011, 0), (.011, .003), (0, .003)], 18, 0), 'glow_amber', (0, -.595, .178), R=look((0, .31, .95))); H.body()

# ---------------------------------------------------------------- lights and markers
def lit(F, n, a, b, **k):
    a, b = np.array(a, float), np.array(b, float); d = unit(b - a); F.add(lathe([(0, 0), (.045, 0), (.055, .02), (.055, .09), (.04, .115), (0, .115)], 24, .006), 'graphite', a - d * .12, R=look(d)); F.add(band(.048, .009, .012, 24, .003), 'brass', a - d * .008, R=look(d)); F.part('glow_' + n, a); F.add(lathe([(0, 0), (.033, 0), (.033, .004), (0, .004)], 20, 0), 'glow_lamp', a - d * .010, R=look(d)); F.body(); F.aim(n, a, b, **k)
W = Frame(m); lit(W, 'spot_a', r.at(5.4, .35, 3.25), r.at(3.4, .95, 1.55), energy=5.0, range=6.5, angle=50, color='#ffdcb0'); lit(W, 'spot_b', r.at(16.6, .30, 3.25), r.at(14.4, .9, 1.5), energy=5.0, range=6.5, angle=50, color='#ffdcb0'); lit(J, 'spot_c', (-.35, 2.36, .10), (.0, 1.35, -.02), energy=2.6, range=2.6, angle=52, color='#ffe4c4'); lit(W, 'spot_d', r.at(9.4, -.55, 3.2), r.at(8.0, 1.4, 1.3), energy=4.2, range=6, angle=48, color='#ffd2a0')
m.mark('probe_a', r.at(5.5, 0, 1.8), size=[9, 7, 13]); m.mark('probe_b', r.at(r.L - 5.5, 0, 1.8), size=[9, 7, 13]); J.mark('use_fibre', (0, 0, .98)); J.mark('hand_fibre', (0, 1.33, .06), (0, 180, 0)); J.aim('view_fibre', (.24, 1.66, 1.00), (-.01, 1.565, -.10), fov=56)
for i, q in enumerate((5.0, 17.0)): m.mark(f'snd_{i + 1}', r.at(q, .5, 1.8), cue='hum_fibre', db=-1, range=15)
ways(m, 'a', [r.at(q, -.86, .36) for q in np.arange(.8, r.L - .4, 2.0)]); ways(m, 'b', [r.at(q, .2 * math.sin(q), 3.70) for q in np.arange(1.0, r.L - .6, 2.6)], 'ceiling', (0, -1, 0)); [ways(m, f'p{i + 1}', [ends[i][1] + [math.cos(a) * (PR - .30), .83, math.sin(a) * (PR - .30)] for a in np.arange(0, tau, tau / 6)], 'floor', loop=True) for i in range(4)]; J.mark('perch_a', (.55, 1.12, -.30)); J.mark('weld_a', (0, 1.30, -.08))
finish(m)

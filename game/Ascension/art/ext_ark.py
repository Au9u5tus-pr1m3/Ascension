"""The Ark from outside. The starboard hull is built once and mirrored by Exterior.cs; the trench, spine and engines are built whole.
Ship space: bow -Z. Prow tips near z = -52, stern near z = 248, 96 m across. Interiors keep |x| < 5.6 (spine) and 20.4 .. 31.5 (flanks) clear."""
from ext_lib import *
EX, EY, EZ = np.eye(3); ZS = np.array([-52, -40, -14, 0, 20, 70, 120, 175, 215, 248.])
TR = dict(A=([13.0, 11.2, 10.8, 12.5, 13.5, 14, 14, 14, 13.5, 13.5], [2.2, 4.8, 7.2, 8.4, 9.6, 11, 11.6, 11.4, 10.6, 8.4]), B=([24.5, 26, 29.5, 31, 33, 35, 36.3, 36.5, 36.2, 34.5], [1.6, 3.8, 6.0, 6.9, 7.6, 8.6, 9.0, 8.8, 8.2, 6.4]),
    C=([30.5, 33, 38.5, 40.5, 42.5, 45.8, 47.8, 48, 47.4, 44], [-3.6, -3.4, -3.0, -2.8, -2.6, -2.2, -2, -2, -2.2, -2.6]), D=([26.5, 28, 32, 33.5, 35, 37.2, 38.5, 38.5, 38, 35.5], [-9, -10, -11.6, -12.2, -12.6, -13.4, -14, -14, -13.4, -11.6]), E=([13.5, 12.6, 13, 14, 15, 16, 16, 16, 15.5, 14.5], [-8.6, -9.6, -11.2, -11.8, -12.2, -13, -13.6, -13.6, -13, -11.2]))
def edge(k, z): z = np.asarray(z, float); return np.stack([np.interp(z, ZS, TR[k][0]), np.interp(z, ZS, TR[k][1]), z], -1)
class Facet:
    """One long face of the hull between two edges. u runs 0 to 1 from the first edge to the second."""
    def __init__(s, a, b): s.a, s.b = a, b
    def at(s, u, z): P, Q = edge(s.a, z), edge(s.b, z); return P + (Q - P) * np.asarray(u, float)[..., None]
    def normal(s, u, z): du = edge(s.b, z) - edge(s.a, z); dz = s.at(u, np.asarray(z) + .5) - s.at(u, np.asarray(z) - .5); return norm(np.cross(dz, du))
    def width(s, z): return float(np.linalg.norm(edge(s.b, z) - edge(s.a, z)))
TOP, FLANK, LOWER, BELLY, INNER = Facet('A', 'B'), Facet('B', 'C'), Facet('C', 'D'), Facet('D', 'E'), Facet('E', 'A'); K = 'ABCDE'
# where one colour ends and the next begins: z on the edges A, B, C, D
CUT = [(-52, -52, -52, -52), (-8, -26, -34, -34), (40, 52, 60, 60), (45, 57, 65, 65), (51, 63, 71, 71), (60, 72, 80, 80), (128, 134, 138, 138), (160, 152, 146, 146), (170, 162, 156, 156), (176, 168, 162, 162), (184, 176, 170, 170), (192, 184, 178, 178), (248, 248, 248, 248)]
def piece_of(m, F, e0, e1, c0, c1, z0, z1, wide, long, mats, part, h=(.08, .24), gap=.065, holes=.02, windows=0.0, greeb=.0, block=None, b=.075, u0=0, u1=1, gate=None):
    """Cover part of a face with staggered armour. e0, e1 index the edges in CUT; c0, c1 are the colour cuts either side. Only plates between z0 and z1 are made."""
    g = m.rng; za, zb = (CUT[c0][e0], CUT[c0][e1]), (CUT[c1][e0], CUT[c1][e1]); mid = (sum(za) + sum(zb)) / 4; W = F.width(np.clip(mid, -52, 248)) * (u1 - u0); nu = max(1, round(W / wide)); cuts = np.linspace(u0, u1, nu + 1); cuts[1:-1] += g.uniform(-.12, .12, nu - 1) / nu; Q = {k: [] for k in mats}; hh = {k: [] for k in mats}; holesP, win = [], []; names = list(mats); pr = np.array([mats[k] for k in names]); pr = pr / pr.sum()
    for i in range(nu):
        ua, ub = cuts[i], cuts[i + 1]; um = (ua + ub) / 2; s0, s1 = za[0] + (za[1] - za[0]) * um, zb[0] + (zb[1] - zb[0]) * um; L = s1 - s0
        if L < .4: continue
        n = max(1, round(L / long)); q = np.linspace(0, 1, n + 1); q[1:-1] += g.uniform(-.28, .28, n - 1) / n
        for j in range(n):
            zz = lambda u, t: (za[0] + (za[1] - za[0]) * u) * (1 - t) + (zb[0] + (zb[1] - zb[0]) * u) * t; zc = zz(um, (q[j] + q[j + 1]) / 2)
            if not z0 <= zc < z1: continue
            if block is not None and block(um, zc): continue
            if gate is not None and gated(gate, ua, ub, zz(um, q[j]), zz(um, q[j + 1])): continue
            du, dq = gap / max(W, 1) / 2, gap / L / 2; uu = np.array([ua + du, ua + du, ub - du, ub - du]); tt = np.array([q[j] + dq, q[j + 1] - dq, q[j + 1] - dq, q[j] + dq]); P = F.at(uu, np.array([zz(a, t) for a, t in zip(uu, tt)])); r = g.random()
            if r < holes: holesP.append((P, F.normal(um, zc))); continue
            k = names[g.choice(len(names), p=pr)]; Q[k].append(P); hh[k].append(g.uniform(*h)); r = g.random()
            if r < .16: c = P.mean(0); s = g.uniform(.5, .78); Q[k].append(c + (P - c) * s + F.normal(um, zc) * hh[k][-1]); hh[k].append(.09)
            elif r < .24: c = P.mean(0); s = np.array([g.uniform(.2, .4), g.uniform(.5, .8)]); x, y = P[3] - P[0], P[1] - P[0]; off = x * g.uniform(-.2, .2); D = np.array([c + off + x * a * s[0] / 2 + y * d * s[1] / 2 for a, d in ((-1, -1), (-1, 1), (1, 1), (1, -1))]) + F.normal(um, zc) * hh[k][-1]; Q.setdefault('dark', []).append(D); hh.setdefault('dark', []).append(.05)
            if g.random() < .42 and k != 'amber': nrm = F.normal(um, zc); t = g.uniform(.1, .9); c = P[0] + (P[1] - P[0]) * t + nrm * (hh[k][-1] if hh.get(k) else .2); al = norm(P[1] - P[0]); ac = norm(P[3] - P[0]); win += rows_of_windows(c + ac * .22, al, ac, nrm, 1, int(g.integers(1, 4)), .16, .10, g.uniform(.4, 1.6), rng=None, lift=.02)
            if g.random() < windows:
                nrm = F.normal(um, zc); al = norm(P[1] - P[0]); ac = norm(P[3] - P[0]); win += rows_of_windows(P.mean(0) + nrm * (hh[k][-1] if k in hh and hh[k] else .3) + ac * g.uniform(-.25, .25) * W / nu, al, ac, nrm, g.integers(1, 4), max(2, int(np.linalg.norm(P[1] - P[0]) / .62 * g.uniform(.3, .85))), rng=g, keep=g.uniform(.35, .95), lift=.03)
    # facing: make sure the corners run the right way round
    for k in Q:
        if not Q[k]: continue
        A = np.array(Q[k]); n = np.cross(A[:, 2] - A[:, 0], A[:, 3] - A[:, 1]); z = A.mean(1)[:, 2]; ref = F.normal(np.full(len(A), .5), z); A = np.where(((n * ref).sum(1) < 0)[:, None, None], A[:, ::-1], A); many(m, k, A, np.array(hh[k]), b, .3, part)
    if win: A = np.array(win); n = np.cross(A[:, 2] - A[:, 0], A[:, 3] - A[:, 1]); ref = F.normal(np.full(len(A), .5), A.mean(1)[:, 2]); A = np.where(((n * ref).sum(1) < 0)[:, None, None], A[:, ::-1], A); quads(m, 'glow_win', A, part)
    for P, n in holesP:
        c = P.mean(0); a, bb = P[1] - P[0], P[3] - P[0]; k = max(2, int(np.linalg.norm(a) * np.linalg.norm(bb) / 2.2)); pts = np.array([c + a * g.uniform(-.4, .4) + bb * g.uniform(-.38, .38) for _ in range(k)]); dress_up(m, pts - n * .1, np.repeat(n[None], k, 0), EZ, ['vent', 'box', 'pipes', 'duct', 'fins', 'tank', 'valve'], (.5, 1.0), part)
    if greeb > 0 and min(z1, max(zb)) > max(z0, min(za)):
        k = int(greeb * W * max(0, min(z1, max(zb)) - max(z0, min(za)))); uu, zq = g.uniform(u0 + .04, u1 - .04, k), g.uniform(max(z0, min(za)), min(z1, max(zb)), k); lo, hi = za[0] + (za[1] - za[0]) * uu, zb[0] + (zb[1] - zb[0]) * uu; ok = (zq > lo + .6) & (zq < hi - .6)
        if block is not None: ok &= ~np.array([bool(block(a, z)) for a, z in zip(uu, zq)], bool)
        if gate is not None: ok &= ~((uu > gate[1][0] - .03) & (uu < gate[1][1] + .03) & (zq > gate[1][2] - 1) & (zq < gate[1][3] + 1))
        dress_up(m, F.at(uu[ok], zq[ok]) + F.normal(uu[ok], zq[ok]) * .2, F.normal(uu[ok], zq[ok]), EZ, ['hatch', 'vent', 'box', 'dome', 'step', 'duct', 'hatch', 'fins'] + (['mast', 'dish'] if F is TOP else ['step', 'pipes']), (.6, 1.4), part)
# the launch bay (ext_bay.py), as (face: hole, housing): each is u from, u to, z from, z to on that face
BAY = {'FLANK': ((.46, 1.0, 64.6, 79.4), (.03, 1.0, 58.2, 85.8)), 'LOWER': ((0.0, .31, 64.6, 79.4), (0.0, .56, 58.2, 85.8))}
def gated(g, ua, ub, za, zb): h, c = g; za, zb = min(za, zb), max(za, zb); return (ub > h[0] and ua < h[1] and zb > h[2] and za < h[3]) or (ua >= c[0] and ub <= c[1] and za >= c[2] and zb <= c[3])
def skin(m, F, z0, z1, part, mat='dark', dz=4.0, sink=.12, hole=None, u=(0., .5, 1.)):
    """The dark surface under the armour, so nothing is see-through."""
    if hole is not None and z0 < hole[3] and z1 > hole[2]:
        a, b = max(z0, hole[2]), min(z1, hole[3]); [skin(m, F, p, q, part, mat, dz, sink) for p, q in ((z0, a), (b, z1)) if q - p > .01]; [skin(m, F, a, b, part, mat, dz, sink, None, (p, (p + q) / 2, q)) for p, q in ((0., hole[0]), (hole[1], 1.)) if q - p > .01]; return
    z = np.unique(np.concatenate([np.arange(z0, z1, dz), [z1], ZS[(ZS > z0) & (ZS < z1)]])); u = np.array(u); P = np.stack([F.at(np.full(len(z), a), z) - F.normal(np.full(len(z), a), z) * sink for a in u], 1); V = P.reshape(-1, 3); T = _g(len(z), 3); c = np.cross(V[T[0, 1]] - V[T[0, 0]], V[T[0, 2]] - V[T[0, 0]]); T = T if c @ F.normal(.5, (z0 + z1) / 2) > 0 else T[:, ::-1]; m.add(Piece(V, T), mat, part=part, wear=0)
def _g(m, n): i, j = np.meshgrid(np.arange(m - 1), np.arange(n - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); a = i * n + j; return np.vstack([np.stack([a, a + 1, a + n + 1], 1), np.stack([a, a + n + 1, a + n], 1)])
def ridge(m, k, z0, z1, w, mat, part, step=9.0, out=(0, 0)):
    """A trim beam along an edge, in lengths with small gaps."""
    z = z0
    while z < z1 - .5:
        e = min(z1, z + m.rng.uniform(.6, 1.4) * step); zz = np.unique(np.concatenate([[z + .06, e - .06], ZS[(ZS > z + .1) & (ZS < e - .1)]])); P = edge(k, zz) + np.array([out[0], out[1], 0]); m.add(rail(P, w, w, w * .26, 0), mat, part=part); z = e
def radiator(m, F, z0, z1, part, ua=.06, ub=.94, pitch=.62, deep=.95, rows=2):
    """A bank of tall black fins in a sunken bay, with hot slits glowing at its foot."""
    zs = np.arange(z0 + .6, z1 - .4, pitch); g = m.rng; uu = np.linspace(ua, ub, rows + 1); mid = F.at(np.full(2, .5), np.array([z0, z1])); Q = []
    for r in range(rows):
        a, b = uu[r] + .012, uu[r + 1] - .012; A, B, N = F.at(np.full(len(zs), a), zs), F.at(np.full(len(zs), b), zs), F.normal(np.full(len(zs), (a + b) / 2), zs); L = np.linalg.norm(B - A, axis=1); y = norm(B - A); x = N; R = np.stack([x, y, np.cross(x, y)], -1); fin = prism([(-.9, 0), (0, .035), (.10, .10), (.10, .90), (0, .965), (-.9, 1)], .16, .03, 1); scatter(m, fin, 'dark', A + N * .28, R, np.stack([np.full(len(zs), deep), L, np.full(len(zs), 1.)], 1), part)
        m.add(rail(np.stack([F.at(b if r == rows - 1 else b + .012, z) + F.normal(b, z) * .1 for z in np.arange(z0, z1 + .1, 6.)]), .5, .34, .07, 0), 'graphite', part=part)
    for z in np.arange(z0, z1 + .1, 7.5):
        P = np.stack([F.at(q, z) + F.normal(q, z) * .22 for q in (ua - .03, .5, ub + .03)]); m.add(rail(P, .55, .5, .09, 0), 'hull', part=part)
    # hot slits
    n = int((z1 - z0) / 1.25); zc = np.linspace(z0 + .8, z1 - .8, n); keep = g.random(n) < .62; zc = zc[keep]; u = np.full(len(zc), ub - .035); P, N = F.at(u, zc), F.normal(u, zc); d = norm(F.at(u - .1, zc) - F.at(u, zc)); h = g.uniform(.3, 1.5, len(zc))[:, None]; quads(m, 'glow_heat', np.stack([P + N * .12 + EZ * -.16, P + N * .12 + EZ * .16, P + N * .12 + EZ * .16 + d * h, P + N * .12 - EZ * .16 + d * h], 1), part)
def machine_wall(m, x, z0, z1, y0, y1, face, part, holes=(), dens=1.0, rib=5.4, windows=1.0, depth=1.6):
    """A deep wall of ship machinery on the plane x, facing +1 or -1: ribs, housings, ducts, pipes, walkways, windows. holes are (z, half width, y0, y1) kept clear."""
    g = m.rng; N = np.array([face, 0., 0.]); clear = lambda z, y, r=0: any(abs(z - h[0]) < h[1] + r and h[2] - r < y < h[3] + r for h in holes); H = y1 - y0
    Q = []; hs = []
    for z in np.arange(z0, z1, 2.6):
        for y in np.arange(y0, y1, 2.1):
            if not clear(z + 1.3, y + 1.05, .6): Q.append([(x, y + .04, z + .04), (x, y + .04, min(z + 2.56, z1)), (x, min(y + 2.06, y1), min(z + 2.56, z1)), (x, min(y + 2.06, y1), z + .04)]); hs.append(g.uniform(.05, .4))
    A = np.array(Q); A = A if face < 0 else A[:, ::-1]; n = np.cross(A[0, 2] - A[0, 0], A[0, 3] - A[0, 1]); A = A if n[0] * face > 0 else A[:, ::-1]; many(m, 'dark', A, np.array(hs), .06, .1, part)
    for z in np.arange(z0 + rib / 2, z1, rib):      # ribs
        if any(abs(z - h[0]) < h[1] + .5 for h in holes): continue
        P = [(x, y0, z), (x + face * depth * .7, y0 + H * .10, z), (x + face * depth, y0 + H * .34, z), (x + face * depth * .82, y0 + H * .72, z), (x + face * .2, y1, z)]; m.add(rail(P, .55, .7, .09, .5, 2), 'graphite', part=part); m.add(rail([np.array(p) + [face * .36, 0, 0] for p in P[1:4]], .16, .3, .03, .4, 2), 'steel', part=part)
    k = int(dens * (z1 - z0) * H / 7.5)             # housings
    for _ in range(k):
        w, h, d = g.uniform(1.2, 4.2), g.uniform(.8, 2.4), g.uniform(.5, depth * .9); z, y = g.uniform(z0 + w / 2, z1 - w / 2), g.uniform(y0 + h / 2, y1 - h / 2)
        if clear(z, y, 1.6): continue
        c = min(h, d) * .28; pr = [(0, -h / 2), (d - c, -h / 2), (d, -h / 2 + c), (d, h / 2 - c * 1.6), (d - c * 1.6, h / 2), (0, h / 2)]; p = prism(pr, w, .06, 1); m.add(p, g.choice(['hull', 'graphite', 'hull', 'hull_pale', 'dark'], p=[.36, .28, .14, .10, .12]), (x, y, z), R=np.column_stack([N, EY, np.cross(N, EY)]), part=part)
        if g.random() < .62 * windows: quads(m, 'glow_win', np.array(rows_of_windows((x + face * d, y - c * .3, z), EZ * -face, EY, N, max(1, int(h / .7)), max(1, int(w / .75)), w=.46, h=.22, gx=.66, gy=.5, keep=g.uniform(.4, .95), rng=g)) if h > .5 else [], part)
        if g.random() < .4: dress_up(m, [(x + face * d * g.uniform(.2, .8), y + h / 2, z + w * g.uniform(-.3, .3))], [EY], EZ, ['box', 'valve', 'tank', 'pipes', 'fins'], (.5, .9), part)
    for _ in range(int(dens * H * 1.15)):           # long pipes and ducts
        y, r, d = g.uniform(y0 + .4, y1 - .4), g.choice([.12, .18, .26, .4]), g.uniform(.5, depth * 1.05); a, b = sorted(g.uniform(z0, z1, 2)); 
        if b - a < 8: b = min(z1, a + 12)
        runs = [(a, b)]
        for h in holes: runs = [q for s0, s1 in runs for q in (((s0, h[0] - h[1] - .6), (h[0] + h[1] + .6, s1)) if h[2] - .6 < y < h[3] + .6 and s0 < h[0] < s1 else ((s0, s1),)) if q[1] - q[0] > 2]
        for s0, s1 in runs: q = g.uniform(-1.2, 1.2); zm = (s0 + s1) / 2; m.add(tube([(x, y, s0), (x + face * d, y, s0 + .2), (x + face * d, y, zm), (x + face * d, np.clip(y + q, y0, y1), zm + abs(q)), (x + face * d, np.clip(y + q, y0, y1), s1 - .2), (x, np.clip(y + q, y0, y1), s1)], r, 9, r * 2.6, 3), g.choice(['steel', 'graphite', 'brass', 'dark', 'hull_pale'], p=[.3, .3, .14, .16, .1]), part=part)
    for y in np.arange(y0 + 2.2, y1 - 1, 4.4):      # walkways with a line of light under the rail
        a = z0
        while a < z1 - 4:
            b = min(z1, a + g.uniform(9, 26))
            if g.random() < .8 and not any(a < h[0] + h[1] and b > h[0] - h[1] and h[2] - 1.5 < y < h[3] + 1.5 for h in holes):
                m.add(rail([(x + face * (depth + .3), y, a), (x + face * (depth + .3), y, b)], 1.1, .14, .03, 0), 'graphite', part=part); m.add(tube([(x + face * (depth + .82), y + 1, a), (x + face * (depth + .82), y + 1, b)], .035, 6, 0), 'steel', part=part)
                zz = np.arange(a + .5, b, 2.); scatter(m, rbox(.06, 1, .06, .01, 1), 'steel', [(x + face * (depth + .82), y + .5, q) for q in zz], np.repeat(np.eye(3)[None], len(zz), 0), 1., part)
                zz = np.arange(a + .6, b - .4, 1.7); c = x + face * (depth + .86); L = np.array([[(c, y - .05, q), (c, y - .05, q + .9), (c, y + .05, q + .9), (c, y + .05, q)] for q in zz]); quads(m, 'glow_win', L if face < 0 else L[:, ::-1], part)
            a = b + g.uniform(1, 5)
def lit_bridge(m, z, y, x0, x1, part, w=3.0, h=2.6):
    """An enclosed gantry across the trench: lattice sides, window band, lamps below."""
    L = x1 - x0; c = (x0 + x1) / 2; g = m.rng; m.add(prism([(-w / 2, -h * .30), (-w * .34, -h / 2), (w * .34, -h / 2), (w / 2, -h * .30), (w / 2, h * .28), (w * .34, h / 2), (-w * .34, h / 2), (-w / 2, h * .28)], L, .08, 1), 'graphite', (c, y, z), R=rotm(0, 90, 0), part=part)
    for s in (-1, 1): truss(m, (x0, y - .1, z + s * (w / 2 + .35)), (x1, y - .1, z + s * (w / 2 + .35)), .62, max(6, int(L / 1.6)), .05, 'steel', part); n = int(L / .8); quads(m, 'glow_win', np.array([[(x0 + .4 + i * .8 + (0 if s > 0 else .58), y - .35, z + s * (w / 2 + .012)), (x0 + .4 + i * .8 + (.58 if s > 0 else 0), y - .35, z + s * (w / 2 + .012)), (x0 + .4 + i * .8 + (.58 if s > 0 else 0), y + .42, z + s * (w / 2 + .012)), (x0 + .4 + i * .8 + (0 if s > 0 else .58), y + .42, z + s * (w / 2 + .012))] for i in range(n) if g.random() < .82]), part)
    xs = np.arange(x0 + 1.2, x1, 3.2); dress_up(m, [(x, y + h / 2, z + g.uniform(-.5, .5)) for x in xs], np.repeat(EY[None], len(xs), 0), EX, ['box', 'vent', 'duct', 'hatch'], (.6, .95), part)

def jets(m, part):
    """The bow face of the starboard prow: an armoured frame, a dark bay and two deep ribbed forward jets."""
    z = -52.; P = [edge(k, z)[:2] for k in 'ABCDE']; c = np.mean(P, 0); ang = lambda f: [tuple(c + (np.array(p) - c) * f) for p in P]; ccw = lambda q: q if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1])) > 0 else q[::-1]
    for f0, f1, d, mat, zz in ((1.02, .84, 2.2, 'hull', z - .5), (.86, .78, 1.2, 'graphite', z - .15)):
        a, b = ccw(ang(f0)), ccw(ang(f1)); n = len(a); Q = []
        for i in range(n):
            j = (i + 1) % n; k = max(1, int(np.linalg.norm(np.subtract(a[j], a[i])) / 3.4))
            for q in range(k): t0, t1 = q / k + .006, (q + 1) / k - .006; L = lambda u, v, t: (*(np.array(u) + (np.array(v) - u) * t), zz); Q.append([L(a[i], a[j], t0), L(b[i], b[j], t0), L(b[i], b[j], t1), L(a[i], a[j], t1)])
        Q = np.array(Q); nn = np.cross(Q[:, 2] - Q[:, 0], Q[:, 3] - Q[:, 1]); Q = np.where((nn[:, 2] > 0)[:, None, None], Q[:, ::-1], Q); many(m, mat, Q, d * .4, .12, d, part)
    m.add(prism(ccw(ang(.86)), .4, .05, 1), 'black', (0, 0, z + 5.5), part=part); inner = ccw(ang(.80)); n = len(inner); Q = np.array([[(*inner[i], z), (*inner[(i + 1) % n], z), (*inner[(i + 1) % n], z + 5.4), (*inner[i], z + 5.4)] for i in range(n)]); many(m, 'dark', Q[:, ::-1], .15, .05, .1, part); many(m, 'dark', Q, .15, .05, .1, part)
    R = look(-EZ)
    for x, y in ((17.9, -3.3), (24.4, -3.5)):
        r = 2.75; prof = [(r * 1.16, -5.2), (r * 1.16, -.4), (r * 1.10, .35), (r * 1.0, .5), (r * .94, .2)]
        for i in range(9): d = -.2 - i * .62; q = r * (.93 - i * .045); prof += [(q, d), (q, d - .30), (q * .955, d - .36), (q * .955, d - .60)]
        prof += [(r * .48, -5.9), (0, -5.9)]; o = np.array([x, y, z - .6]); outer = [p for p in prof[:5]]; m.add(lathe(outer, 56, .06, n=1), 'gun', o, R=R, part=part); m.add(lathe(prof[4:], 56, 0), 'copper', o, R=R, part=part)
        for i in range(10): a = i / 10 * tau; m.add(rbox(.34, 1.7, .5, .06, 1), 'graphite', o + np.array([math.cos(a) * r * 1.22, math.sin(a) * r * 1.22, .9]), R=rotm(0, 0, math.degrees(a)) @ rotm(90, 0, 90), part=part)
        m.part('glow_jet_a' if x < 20 else 'glow_jet_b'); m.add(lathe([(r * .50, -5.6), (0, -5.6)], 40, 0), 'glow_jet', o, R=R); [m.add(lathe([(r * (.93 - i * .045) * .957, -.2 - i * .62 - .58), (r * (.93 - i * .045) * .9, -.2 - i * .62 - .60)], 56, 0), 'glow_jet', o, R=R) for i in range(3, 9)]; m.body()
    # a line of small lamps along the bottom lip, as in the pictures
    D, E_ = edge('D', z), edge('E', z); t = np.linspace(.08, .92, 15); C = D + (E_ - D) * t[:, None]; C = C + (np.array([*c, z]) - C) * .10; Q = np.array([[(q[0] - .28, q[1] - .05, z - 1.42), (q[0] + .28, q[1] - .05, z - 1.42), (q[0] + .28, q[1] + .09, z - 1.42), (q[0] - .28, q[1] + .09, z - 1.42)] for q in C]); quads(m, 'glow_win', Q[:, ::-1], part)

# ================================================================ what is in each file
def soffit(m, z0, z1, part):
    """Underside of the deck that overhangs the trench, and the lit lip along its edge."""
    g = m.rng; z = z0
    while z < z1 - .5:
        e = min(z1, z + g.uniform(3.4, 6)); e = z1 if z1 - e < 1.5 else e; a, b = edge('A', z + .05), edge('A', e - .05); w0, w1 = 20.4 - a[0], 20.4 - b[0]; ya, yb = TOP.at((20.4 - a[0]) / (edge('B', z)[0] - a[0]), z)[1], TOP.at((20.4 - b[0]) / (edge('B', e)[0] - b[0]), e)[1]
        for t0, t1 in ((.02, .32), (.34, .66), (.68, .98)): L = lambda p, w, y1, t: (p[0] + w * t, p[1] + (y1 - p[1]) * t - .95, p[2]); q = np.array([[L(a, w0, ya, t0), L(b, w1, yb, t0), L(b, w1, yb, t1), L(a, w0, ya, t1)]]); n = np.cross(q[0, 2] - q[0, 0], q[0, 3] - q[0, 1]); many(m, g.choice(['graphite', 'dark', 'hull'], p=[.5, .3, .2]), q if n[1] < 0 else q[:, ::-1], g.uniform(.05, .4), .06, .1, part)
        q = np.array([[a + [-.05, .2, 0], b + [-.05, .2, 0], b + [-.05, -1.2, 0], a + [-.05, -1.2, 0]]]); n = np.cross(q[0, 2] - q[0, 0], q[0, 3] - q[0, 1]); many(m, 'hull', q if n[0] < 0 else q[:, ::-1], .16, .06, .1, part)
        if g.random() < .7: k = max(2, int((e - z) / .9 * g.uniform(.4, .9))); W = np.array(rows_of_windows((a + b) / 2 + [-.24, -.62, 0], EZ, EY, -EX, 1, k, .5, .2, .8, rng=g, keep=.9)); n = np.cross(W[:, 2] - W[:, 0], W[:, 3] - W[:, 1]) if len(W) else None; (quads(m, 'glow_win', np.where((n[:, 0] > 0)[:, None, None], W[:, ::-1], W), part) if len(W) else None)
        if g.random() < .5: m.add(rail([(a[0] + .3, a[1] - 1.1, z + .4), (20.2, ya - 1.3, z + .4)], .4, .5, .07, 0), 'graphite', part=part)
        z = e
def flank_blocks(u, z): return HANG[0] - 1 < z < HANG[1] + 1
HANG = (60.5, 83.5)
def hull_side(m, z0, z1, part, fine=False):
    """The armour of the starboard hull between two z stations."""
    P, S = dict(hull=.86, graphite=.14), dict(hull_pale=.9, hull=.1); w, l = (2.5, 4.8) if fine else (3.5, 7.4); kw = dict(part=part, z0=z0, z1=z1, h=(.07, .20) if fine else (.08, .26))
    for F, k in ((TOP, ''), (FLANK, 'FLANK'), (LOWER, 'LOWER'), (BELLY, '')): skin(m, F, z0, z1, part, hole=BAY[k][0] if k else None)
    MT = [P, S, P, dict(amber=1), S, S, P, S, P, dict(amber=1), S, P]
    for i, mt in enumerate(MT):
        lo, hi = min(CUT[i]), max(CUT[i + 1])
        if hi < z0 or lo > z1: continue
        rad_top = i == 6; rad = i in (5, 6)
        if not rad_top: piece_of(m, TOP, 0, 1, i, i + 1, wide=w, long=l, mats=mt, windows=.11, greeb=0 if i in (3, 9) else .013, holes=0 if i in (3, 9) else .006, **kw)
        if not rad: piece_of(m, FLANK, 1, 2, i, i + 1, wide=w, long=l, mats=mt, windows=.24, greeb=0 if i in (3, 9) else .009, holes=0 if i in (3, 9) else .006, gate=BAY['FLANK'], **kw)
        lw = mt if i in (3, 9) else dict(hull=.8, graphite=.2); piece_of(m, LOWER, 2, 3, i, i + 1, wide=w, long=l, mats=lw, windows=.46, greeb=.02, holes=.03, u0=.10, gate=BAY['LOWER'], **kw)
        piece_of(m, BELLY, 3, 3, i, i + 1, wide=4.4, long=9, mats=dict(hull=.8, graphite=.2), windows=.03, greeb=.004, holes=.03, **kw)
    ridge(m, 'A', z0, z1, .62, 'graphite', part); ridge(m, 'B', z0, z1, .40, 'hull', part); ridge(m, 'D', z0, z1, .5, 'graphite', part)
    # the belt along the widest line: a groove with ribs and lamps
    z = np.arange(z0 + .6, z1, 1.5); z = z[(z < 56) | (z > 88)]; C, N = edge('C', z), norm(FLANK.normal(np.ones(len(z)), z) + LOWER.normal(np.zeros(len(z)), z)); scatter(m, rbox(.5, .9, .42, .08, 1), 'graphite', C + N * .05, frame_of(N, EZ), 1., part); 
    for a, b in ((z0, min(z1, 56.)), (max(z0, 88.), z1)):
        if b - a > 1: zz = np.append(np.arange(a, b - .5, 6.), b); m.add(rail(edge('C', zz) + [.25, .42, 0], .34, .3, .07, 0), 'hull', part=part); m.add(rail(edge('C', zz) + [.12, -.62, 0], .34, .3, .07, 0), 'hull', part=part)
   
    k = m.rng.random(len(z)) < .55; zc = z[k] + .75; q = edge('C', zc) + N[k] * .22; quads(m, 'glow_win', np.stack([q + [0, -.10, .42], q + [0, -.10, -.42], q + [0, .10, -.42], q + [0, .10, .42]], 1), part)

def bays(m, part):
    """Hangar mouths low on the starboard flank."""
    for a, b in ((61.5, 71.0), (73.0, 82.5)):
        for u0, u1 in ((.64, .95),):
            Q = np.stack([LOWER.at(np.array([u0, u0, u1, u1]), np.array([a, b, b, a]))]); n = LOWER.normal(.5, (a + b) / 2); c = Q[0].mean(0); fr = Q[0] + n * .3; 
            for i in range(4): m.add(rail([fr[i], fr[(i + 1) % 4]], .9, .8, .14, 0), 'hull_pale' if i % 2 else 'graphite', part=part)
            m.add(rail([Q[0][0] + n * .62, Q[0][1] + n * .62], .3, .2, .04, 0), 'amber', part=part); back = Q[0] - n * 5; quads(m, 'dark', back[None] if np.cross(back[2] - back[0], back[3] - back[1]) @ n > 0 else back[None, ::-1], part)
            for i in range(4): j = (i + 1) % 4; w = np.array([Q[0][i], Q[0][j], back[j], back[i]]); w = w if np.cross(w[2] - w[0], w[3] - w[1]) @ (c - n * 3 - w.mean(0)) > 0 else w[::-1]; many(m, 'graphite', w[None], .1, .05, .1, part)
            for t in np.linspace(.12, .88, 5): p = Q[0][0] + (Q[0][1] - Q[0][0]) * t - n * 2.5; quads(m, 'glow_win', np.array([[p + [0, -.1, -.6], p + [0, -.1, .6], p + [0, -.1, .6] - n * .5, p + [0, -.1, -.6] - n * .5]]), part, np.array([.95]))
            for t in (.25, .5, .75): p = back[0] + (back[1] - back[0]) * t + (back[3] - back[0]) * .5 + n * .1; quads(m, 'glow_win', np.array(rows_of_windows(p, EZ, norm(back[3] - back[0]), n, 3, 3, .7, .3, 1, .8)), part)

def make_prows():
    """Starboard prow, drawn on both sides, plus the walls the crossings look out on."""
    m = ModX('ark_prows', 'ext', 7, reach=5.0, lift=.04, one=True); hull_side(m, -52, -8, 'body', True); jets(m, 'body'); skin(m, INNER, -52, -9, 'body')
    # the face the glass bridge looks at: armour above, open machinery below
    CUT.append((-52, -52)); CUT.append((-9, -9)); i = len(CUT) - 2; piece_of(m, INNER, 0, 1, i, i + 1, wide=1.55, long=3.1, mats=dict(hull=.66, graphite=.22, hull_pale=.12), part='body', z0=-52, z1=-9, h=(.05, .24), windows=.16, greeb=.10, holes=.05, u0=.46, b=.045, gap=.05)
    p = 'body'; g = m.rng
    for z in np.arange(-49, -10, 3.1): a, b = INNER.at(.02, z), INNER.at(.45, z); n = INNER.normal(.3, z); m.add(rail([a + n * .3, (a + b) / 2 + n * .95, b + n * .3], .5, .5, .08, .4, 2), 'graphite', part=p)
    for k in range(9): u, r, d = g.uniform(.05, .42), g.choice([.12, .2, .3]), g.uniform(.2, .75); z = np.arange(-50, -10, 5.); m.add(tube([INNER.at(u, q) + INNER.normal(u, q) * d for q in z], r, 9, 0), g.choice(['steel', 'brass', 'graphite', 'dark']), part=p)
    u, z = g.uniform(.05, .43, 90), g.uniform(-49, -11, 90); dress_up(m, INNER.at(u, z) + INNER.normal(u, z) * .1, INNER.normal(u, z), EZ, ['box', 'tank', 'vent', 'duct', 'valve', 'fins', 'pipes'], (.5, 1.1), p)
    W = []; [W.extend(rows_of_windows(INNER.at(a, b) + INNER.normal(a, b) * .5, EZ, norm(edge('A', b) - edge('E', b)), INNER.normal(a, b), g.integers(1, 3), g.integers(2, 7), rng=g, keep=.8)) for a, b in zip(g.uniform(.06, .43, 46), g.uniform(-49, -11, 46))]; A = np.array(W); n = np.cross(A[:, 2] - A[:, 0], A[:, 3] - A[:, 1]); A = np.where((n[:, 0] > 0)[:, None, None], A[:, ::-1], A); quads(m, 'glow_win', A, p)
    # galleries: long glazed slots with warm rooms behind, facing the glass bridge
    on = lambda a, z, d=0: INNER.at(a, z) + INNER.normal(a, z) * d; upv = lambda a, z: norm(INNER.at(a + .02, z) - INNER.at(a - .02, z))
    for a, z, L_, hh in ((.60, -44.5, 7.5, 1.0), (.79, -34.5, 9.0, .8), (.56, -31.0, 6.0, 1.2), (.70, -21.5, 8.5, 1.1), (.88, -17.0, 6.0, .7), (.55, -15.0, 5.0, 1.0)):
        c, nn, uu = on(a, z, .26), INNER.normal(a, z), upv(a, z); F_ = np.column_stack([EZ, uu, np.cross(EZ, uu)]); s_ = 1 if F_[:, 2] @ nn > 0 else -1; P4 = [(-L_ / 2, -hh / 2), (L_ / 2, -hh / 2), (L_ / 2, hh / 2), (-L_ / 2, hh / 2)]; W3 = [c + EZ * x + uu * y for x, y in P4]
        for k in range(4): m.add(rail([W3[k] - unit(W3[(k + 1) % 4] - W3[k]) * .12, W3[(k + 1) % 4] + unit(W3[(k + 1) % 4] - W3[k]) * .12], .26, .34, .05, 0), 'graphite' if k % 2 else 'hull_pale', part=p)
        n_ = int(L_ / .95); Q = np.array([[c + EZ * (-L_ / 2 + (i + .06) * L_ / n_) - uu * hh * .46, c + EZ * (-L_ / 2 + (i + .94) * L_ / n_) - uu * hh * .46, c + EZ * (-L_ / 2 + (i + .94) * L_ / n_) + uu * hh * .46, c + EZ * (-L_ / 2 + (i + .06) * L_ / n_) + uu * hh * .46] for i in range(n_)]); f_ = np.cross(Q[0, 2] - Q[0, 0], Q[0, 3] - Q[0, 1]) @ nn; quads(m, 'glow_win', Q if f_ > 0 else Q[:, ::-1], p, g.uniform(.05, .95, n_), big=True)
        for i in range(n_ + 1): q = c + EZ * (-L_ / 2 + i * L_ / n_); m.add(rail([q - uu * hh * .5, q + uu * hh * .5], .09, .16, .02, 0), 'steel', part=p)
        m.add(rail([c - uu * hh * .62 + nn * .5 - EZ * L_ * .52, c - uu * hh * .62 + nn * .5 + EZ * L_ * .52], .8, .1, .03, 0), 'graphite', part=p)
    # cable runs, ladders and work lamps
    for k in range(7): a = .50 + k * .068 + g.uniform(-.01, .01); z = np.arange(-50.5, -9.6, 2.4); r = g.choice([.05, .08, .12]); d = .32 + g.uniform(0, .12); m.add(tube([on(a, q, d) for q in z], r, 8, 0), g.choice(['steel', 'brass', 'rubber', 'graphite']), part=p); [m.add(rbox(.12, r * 3.4, r * 3.2, .02, 1), 'graphite', on(a, q, d), R=np.column_stack([EZ, upv(a, q), np.cross(EZ, upv(a, q))]), part=p) for q in z[1::2]]
    for z in (-47.6, -38.6, -26.4, -12.4):
        A0, A1 = .47, .97
        for dz in (-.24, .24): m.add(tube([on(q, z, .42) + EZ * dz for q in np.linspace(A0, A1, 6)], .035, 7, 0), 'steel', part=p)
        n_ = int(np.linalg.norm(on(A1, z) - on(A0, z)) / .34); P0 = np.array([on(q, z, .42) - EZ * .24 for q in np.linspace(A0, A1, n_)]); scatter(m, lathe([(.02, 0), (.02, .48)], 6, 0), 'steel', P0, np.repeat(look(EZ)[None], n_, 0), 1., p)
    for i, (a, z) in enumerate(((.93, -46.5), (.92, -36), (.93, -25), (.92, -13.5), (.44, -41), (.44, -20))):
        c, nn, uu = on(a, z, .3), INNER.normal(a, z), upv(a, z); up_ = 1 if a < .5 else -1; m.add(rail([c, c + nn * .55, c + nn * .8 + uu * up_ * .12], .09, .09, .02, .1, 2), 'steel', part=p); h_ = c + nn * .86 + uu * up_ * .16; D = look(unit(uu * up_ - nn * .55)); m.add(lathe([(0, -.16), (.10, -.16), (.17, .02), (.17, .10), (.14, .10), (.12, .03), (0, .03)], 18, .01), 'graphite', h_, R=D, part=p); m.part('glow_lamps', (0, 0, 0)); m.add(lathe([(.125, .035), (0, .035)], 16, 0), 'glow_win', h_, R=D, rnd=.93); m.body(); m.mark(f'lamp_{i + 1}', h_ + uu * up_ * .5 + nn * .35, energy=1.5, range=8.5)
    k = 260; u, z = g.uniform(.48, .97, k), g.uniform(-50, -10.5, k); dress_up(m, INNER.at(u, z) + INNER.normal(u, z) * .2, INNER.normal(u, z), EZ, ['hatch', 'vent', 'box', 'valve', 'fins', 'duct', 'step', 'pipes'], (.16, .42), p)
    # the step where the trench opens behind the bridge
    Q = np.array([[(10.9 + i * 2.35, -11 + j * 3.6, -8.6), (13.2 + i * 2.35, -11 + j * 3.6, -8.6), (13.2 + i * 2.35, -7.5 + j * 3.6, -8.6), (10.9 + i * 2.35, -7.5 + j * 3.6, -8.6)] for i in range(4) for j in range(5)]); many(m, 'graphite', Q, g.uniform(.1, .5, len(Q)), .07, .2, p); many(m, 'graphite', Q[:, ::-1] + [0, 0, .3], g.uniform(.1, .5, len(Q)), .07, .2, p); m.save()

def make_trench():
    """Everything between the hulls near the crossings: seen from the glass corridors as well as from outside."""
    m = ModX('ark_trench', 'ext', 21, reach=5.0, lift=.04, one=True); GLZ = lambda z: (z, 2.0, -.9, 3.1); CORE = (48, 6.4, -8.9, 6.0)      # what the crossings take up
    m.part('side0', (0, 0, -8)); machine_wall(m, 20.1, -8, 40, -11.5, 8.4, -1, 'side0', [GLZ(0)]); m.part('side1', (0, 0, 40)); machine_wall(m, 20.1, 40, 88, -11.5, 9.6, -1, 'side1', [CORE]); m.part('side2', (0, 0, 104)); machine_wall(m, 20.1, 104, 109, -11.5, 9.6, -1, 'side2')
    m.part('spine0', (0, 0, 3)); machine_wall(m, 6.0, 3.0, 40, -11.6, 5.4, 1, 'spine0', (), .9, depth=1.3, rib=4.6); m.part('spine1', (0, 0, 40)); machine_wall(m, 6.0, 40, 88, -11.6, 5.4, 1, 'spine1', [CORE], .9, depth=1.3, rib=4.6)
    # by the aft crossings the two sides differ: a glass corridor to port, the fuel tanks to starboard
    m.part('endp', (0, 0, 96)); machine_wall(m, -20.1, 88, 104, -11.5, 9.6, 1, 'endp', [GLZ(96)]); machine_wall(m, -6.0, 88, 108, -11.6, 5.4, -1, 'endp', [GLZ(96)], .9, depth=1.3, rib=4.6); TANK = (96, 5.9, -3.0, 5.6); m.part('ends', (0, 0, 96)); machine_wall(m, 20.1, 88, 104, -11.5, 9.6, -1, 'ends', [TANK]); machine_wall(m, 6.0, 88, 108, -11.6, 5.4, 1, 'ends', [TANK], .9, depth=1.3, rib=4.6)
    for q, (a, b) in (('soffit0', (-9, 40)), ('soffit1', (40, 109))): m.part(q, (16, 8, a)); soffit(m, a, b, q)
    for q, z, sx in (('side0', 0, 1), ('endp', 96, -1)):      # collars where a glass corridor meets the hull
        for x, w in ((20.0, 1.3), (6.6, .9)):
            if q == 'side0' and x < 7: continue
            P = [(sx * x, -.95, z - 2.0), (sx * x, 3.15, z - 2.0), (sx * x, 3.15, z + 2.0), (sx * x, -.95, z + 2.0)]
            for i in range(4): m.add(rail([P[i], P[(i + 1) % 4]], w, .55, .1, 0), 'hull' if i % 2 else 'graphite', part=q)
    # the floor of the trench, and the roof of the spine
    p = 'floor'; m.part(p); g = m.rng; Q, hs = [], []
    for z in np.arange(-6, 108, 3.4):
        for x in np.arange(6.2, 20, 2.75): Q.append([(x, -11.4, z), (x, -11.4, z + 3.3), (x + 2.65, -11.4, z + 3.3), (x + 2.65, -11.4, z)]); hs.append(g.uniform(.1, 1.1))
    many(m, 'dark', np.array(Q), np.array(hs), .08, .2, p); k = 210; P = np.stack([g.uniform(7, 19, k), np.full(k, -10.8), g.uniform(-5, 107, k)], 1); dress_up(m, P, np.repeat(EY[None], k, 0), EZ, ['box', 'tank', 'duct', 'fins', 'pipes', 'step', 'vent', 'dome', 'valve'], (1.0, 2.6), p)
    for x in np.arange(8, 19.5, 1.9): a = g.uniform(-6, 20); m.add(tube([(x, -10.2, a), (x, -9.6 + g.uniform(-.4, .3), a + 1), (x, -9.6, g.uniform(70, 106)), (x, -11, 107)], g.choice([.3, .45, .6]), 10, 1.2, 3), g.choice(['steel', 'graphite', 'brass', 'hull_pale']), part=p)
    W = []; [W.extend(rows_of_windows((a, -9.0 + g.uniform(-.8, 1), b), EX, EZ, EY, 1, g.integers(2, 6), .5, .24, rng=g, keep=.85)) for a, b in zip(g.uniform(7, 19, 90), g.uniform(-5, 106, 90))]; A = np.array(W); n = np.cross(A[:, 2] - A[:, 0], A[:, 3] - A[:, 1]); quads(m, 'glow_win', np.where((n[:, 1] < 0)[:, None, None], A[:, ::-1], A), p)
    for z, y in ((15.5, 3.2), (31.5, -2.6), (64, 4.6), (80.5, -3.0)): lit_bridge(m, z, y, 6.6, 19.6, p)
    for i, (x, y, z) in enumerate(((17.4, 5.6, 8), (8.6, -3.6, 9.5), (17.2, -6.5, 22), (17.4, 5.8, 86), (8.8, -3.8, 84), (17.2, -6.6, 72))):      # lamps that show the walls off from the glass corridors
        s_ = 1 if x > 12 else -1; m.add(rail([(x + s_ * 2.2, y, z), (x, y, z), (x - s_ * .2, y - .25, z)], .12, .12, .02, .15, 2), 'steel', part=p); m.add(lathe([(0, .2), (.12, .2), (.24, 0), (.24, -.1), (.2, -.1), (.17, -.02), (0, -.02)][::-1], 18, .01), 'graphite', (x - s_ * .2, y - .4, z), part=p); m.add(lathe([(0, -.03), (.17, -.03)], 16, 0), 'glow_win', (x - s_ * .2, y - .4, z), rnd=.93, part=p); m.mark(f'lamp_{i + 1}', (x - s_ * .3, y - 1.1, z), energy=1.6, range=10)
    p = 'roof'; m.part(p); pr = [(-6.0, 5.0), (-5.2, 6.1), (-2.4, 6.7), (2.4, 6.7), (5.2, 6.1), (6.0, 5.0)]
    for z in np.arange(3, 108, 4.2):
        for (x0, y0), (x1, y1) in zip(pr, pr[1:]): c = z + 4.1; q = np.array([[(x0, y0, z), (x0, y0, c), (x1, y1, c), (x1, y1, z)]]); many(m, g.choice(['hull', 'hull', 'graphite', 'hull_pale']), q, g.uniform(.1, .3), .07, .3, p)
    k = 120; z = g.uniform(4, 107, k); x = g.uniform(-4.4, 4.4, k); dress_up(m, np.stack([x, 6.7 - np.maximum(0, abs(x) - 2.4) * .22, z], 1), np.repeat(EY[None], k, 0), EZ, ['hatch', 'vent', 'box', 'duct', 'dome', 'mast', 'pipes', 'tank', 'fins', 'step', 'box', 'duct'], (.7, 1.5), p)
    for s in (-3.4, -1.5, 1.7, 3.2): m.add(tube([(s, 6.6, 6), (s, 7.3, 7), (s, 7.3, 60 + s * 6), (s, 7.1, 100), (s, 6.4, 104)], g.choice([.2, .3, .42]), 10, .8, 3), g.choice(['steel', 'graphite', 'brass']), part=p)
    m.save()

def make_hull():
    """The rest: flanks from behind the prow to the engines, the radiators, hangars and the stepped block over the centre engine."""
    m = ModX('ark_hull', 'ext', 33, reach=7.0, lift=.05, one=True); 
    for i, (a, b) in enumerate(((-8, 62), (62, 110), (110, 158), (158, 206), (206, 247))):
        p = f'hull{i}'; m.part(p, (30, 0, (a + b) / 2)); hull_side(m, a, b, p)
        if i in (0, 1): pass
        if a >= 110: 
            zz = (a, b); machine_wall(m, 14.6 if a < 200 else 14.4, a, b, -11, 9.2 if a < 200 else 8.0, -1, p, (), .8, rib=6.2)
    for (a, b, p) in ((89.6, 109, 'hull1'), (111, 134, 'hull2')): radiator(m, FLANK, a, b, p)
    # louvres let into the top, in front of the stern armour
    for (a, b, p) in ((131, 156, 'hull2'),): radiator(m, TOP, a, b, p, .08, .92, .7, .8, 3)
    m.part('hangars', (36, -8, 72)); bays(m, 'hangars'); g = m.rng
    m.part('cross', (0, 0, 48))
    for sx in (-1, 1):
        for z in (43.6, 48, 52.4): lit_bridge(m, z, 2.6, *sorted((sx * 5.8, sx * 20.4)), 'cross', 4.2, 5.6)
        for z in (45, 51): lit_bridge(m, z, -5.4, *sorted((sx * 5.8, sx * 20.4)), 'cross', 5.0, 5.0)
        Q = np.array([[(sx * (6 + i * 2.05), 5.6, 42.2 + j * 3.95), (sx * (8 + i * 2.05), 5.6, 42.2 + j * 3.95), (sx * (8 + i * 2.05), 5.6, 46 + j * 3.95), (sx * (6 + i * 2.05), 5.6, 46 + j * 3.95)] for i in range(7) for j in range(3)]); nn = np.cross(Q[:, 2] - Q[:, 0], Q[:, 3] - Q[:, 1]); many(m, 'hull', np.where((nn[:, 1] < 0)[:, None, None], Q[:, ::-1], Q), g.uniform(.1, .5, len(Q)), .08, .5, 'cross')
    for z, y, r in ((93.2, .2, 1.9), (96.6, 2.4, 1.7), (99.2, -.4, 2.0)): m.add(lathe([(0, -7.2), (r * .7, -7.0), (r, -6.2), (r, 6.2), (r * .7, 7.0), (0, 7.2)], 40, .15), 'steel' if r < 1.8 else 'hull_pale', (13.1, y, z), rot=(0, 0, 90), part='cross'); [m.add(band(r + .1, .25, .5, 40, .06), 'graphite', (13.1 + q, y, z), rot=(0, 0, 90), part='cross') for q in (-4.4, 0, 4.4)]
    lit_bridge(m, 96, -2.4, 5.8, 20.4, 'cross', 3.2, 1.6)
    # stern faces of the two hulls
    m.part('stern', (28, 0, 248)); z = 248.; P = [edge(k, z)[:2] for k in 'ABCDE']; c = np.mean(P, 0); ccw = lambda q: q if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1])) > 0 else q[::-1]; f = lambda s: ccw([tuple(c + (np.array(p) - c) * s) for p in P])
    for s0, s1, h, mt, zz in ((1.02, .88, .7, 'hull', z), (.90, .80, .3, 'graphite', z - .4)):
        a, b = f(s0), f(s1); n = len(a); Q = []
        for i in range(n):
            j = (i + 1) % n; k = max(1, int(np.linalg.norm(np.subtract(a[j], a[i])) / 4))
            for q in range(k): t0, t1 = q / k + .005, (q + 1) / k - .005; L = lambda u, v, t: (*(np.array(u) + (np.array(v) - u) * t), zz); Q.append([L(a[i], a[j], t0), L(a[i], a[j], t1), L(b[i], b[j], t1), L(b[i], b[j], t0)])
        Q = np.array(Q); nn = np.cross(Q[:, 2] - Q[:, 0], Q[:, 3] - Q[:, 1]); many(m, mt, np.where((nn[:, 2] < 0)[:, None, None], Q[:, ::-1], Q), h, .14, 1.5, 'stern')
    m.add(prism(f(.86), .5, .05, 1), 'dark', (0, 0, z - 3), part='stern'); g = m.rng; k = 60; th = g.uniform(0, tau, k); rr = g.uniform(.2, .74, k); pts = np.array([[c[0] + math.cos(a) * r * 15, c[1] + math.sin(a) * r * 9.5, z - 2.7] for a, r in zip(th, rr)]); dress_up(m, pts, np.repeat(EZ[None], k, 0), EX, ['box', 'pipes', 'tank', 'duct', 'fins'], (.8, 1.6), 'stern')
    # the centre block, rising in steps to a small tower
    tiers = [(108, 247, 10.6, -9.5, 5.2), (116, 238, 9.2, 5.2, 8.6), (126, 214, 7.4, 8.6, 11.4), (134, 190, 5.4, 11.4, 14.2), (140, 166, 3.6, 14.2, 17.4), (145, 156, 2.2, 17.4, 19.8)]
    for i, (a, b, w, y0, y1) in enumerate(tiers):
        p = f'mid{i // 2}'; m.part(p, (0, 0, 170)); s = 1.6 if i else 3.0; z = a
        while z < b - 1:
            e = min(b, z + g.uniform(5, 9)); e = b if b - e < 3 else e; mt = g.choice(['hull', 'hull', 'graphite', 'hull_pale'], p=[.45, .25, .15, .15]); taper = np.clip((np.array([z, e]) - a) / 10, .35, 1) if i else np.array([1, 1.]); tail = np.clip((b - np.array([z, e])) / 9, .5, 1) if i else np.array([1, 1.]); ww = w * np.minimum(taper ** .4, tail ** .5); hh = y0 + (y1 - y0) * np.minimum(taper ** .5, tail ** .4)
            for sx in (-1, 1):
                for (xa, ya), (xb, yb) in (((1, 0), (1, .55)), ((1, .55), (.82, 1))): Q = [(sx * ww[0] * xa, y0 + (hh[0] - y0) * ya, z + .06), (sx * ww[1] * xa, y0 + (hh[1] - y0) * ya, e - .06), (sx * ww[1] * xb, y0 + (hh[1] - y0) * yb, e - .06), (sx * ww[0] * xb, y0 + (hh[0] - y0) * yb, z + .06)]; Q = np.array(Q); nn = np.cross(Q[2] - Q[0], Q[3] - Q[1]); many(m, mt, (Q if nn[0] * sx > 0 else Q[::-1])[None], g.uniform(.12, .4), .09, .4, p)
            Q = np.array([(-ww[0] * .82, hh[0], z + .06), (-ww[1] * .82, hh[1], e - .06), (ww[1] * .82, hh[1], e - .06), (ww[0] * .82, hh[0], z + .06)]); mid = (Q[[0, 1]] + Q[[3, 2]]) / 2
            for q in ([Q[0], Q[1], mid[1], mid[0]], [mid[0], mid[1], Q[2], Q[3]]): many(m, g.choice(['hull', 'hull_pale', 'graphite'], p=[.5, .35, .15]), np.array(q)[None], g.uniform(.1, .3), .08, .3, p)
            W = []
            for sx in (-1, 1):
                if g.random() < .85: W.extend(rows_of_windows((sx * (w * 1.0 + .45), y0 + (y1 - y0) * .3, (z + e) / 2), EZ * -sx, EY, EX * sx, g.integers(1, 3), max(2, int((e - z) / .8)), .5, .24, .72, .6, g.uniform(.4, .95), g))
            if W: quads(m, 'glow_win', np.array(W), p)
            z = e
        for zz, d in ((a, -1), (b, 1)):
            if i == 0 and d > 0: continue
            Q = np.array([(-w * .95, y0, zz), (w * .95, y0, zz), (w * .8, y1 * .98, zz), (-w * .8, y1 * .98, zz)]); many(m, 'graphite', (Q if d > 0 else Q[::-1])[None], .2, .1, .5, p)
        if i and i < 5: k = int((b - a) / 3.2); x = g.uniform(-w * .7, w * .7, k); z_ = g.uniform(a + 8, b - 6, k); dress_up(m, np.stack([x, np.full(k, y1 + .1), z_], 1), np.repeat(EY[None], k, 0), EZ, ['hatch', 'vent', 'box', 'duct', 'dome', 'mast', 'dish', 'step'], (.8, 1.7), p)
        for sx in (-1, 1): m.add(rail([(sx * (w + .5), y0 + .3, a + 3), (sx * (w + .5), y0 + .3, b - 3)], .8, .5, .1, 0), 'graphite', part=p)
    dress_up(m, [(.6, 19.8, 149), (-1, 19.8, 153), (0, 19.8, 146)], [EY] * 3, EZ, ['mast'], (2.2, 3.4), 'mid2')
    for i in range(16): sx = (-1, 1)[i % 2]; y = g.uniform(-9, 4); a, b = sorted(g.uniform(110, 244, 2)); b = max(b, a + 14); m.add(tube([(sx * 10.4, y, a), (sx * 11.7, y, a + .5), (sx * 11.7, y, b - .5), (sx * 10.4, y, b)], g.choice([.25, .4, .6]), 9, .9, 3), g.choice(['steel', 'graphite', 'brass', 'hull_pale']), part='mid0')
    for z, y in ((121, 5.4), (133.5, 1.5)): [lit_bridge(m, z, y, *(s), 'mid0') for s in ((10.6, 14.6),)]
    m.save()

def make_engines():
    """Five round engines: two, one, two. Each glowing part is its own object so thrust can light it."""
    m = ModX('ark_engines', 'ext', 5, reach=4.0, lift=.04, one=True); R = look(EZ)
    for i, (x, y, r, z) in enumerate(((-37.0, -2.6, 5.0, 248.), (-23.6, -2.4, 5.0, 248.), (0, -2.0, 8.2, 249.), (23.6, -2.4, 5.0, 248.), (37.0, -2.6, 5.0, 248.))):
        o = np.array([x, y, z]); p = f'engine{i + 1}'; m.part(p, o); s = r / 5
        m.add(lathe([(r * 1.02, -4 * s), (r * 1.22, -4 * s), (r * 1.26, -1 * s), (r * 1.22, .9 * s), (r * 1.10, 1.5 * s), (r * 1.0, 1.5 * s), (r * .96, 1.0 * s), (r * .96, -.4 * s), (r * .88, -.6 * s), (r * .88, -1.5 * s), (r * .79, -1.7 * s), (r * .79, -2.5 * s), (r * .70, -2.7 * s), (r * .70, -3.4 * s), (r * .3, -3.6 * s)], 96, .08 * s, n=1), 'graphite', o, R=R)
        m.add(lathe([(r * 1.235, .2 * s), (r * 1.29, .25 * s), (r * 1.29, .6 * s), (r * 1.23, .65 * s)], 96, 0), 'steel', o, R=R); m.add(lathe([(r * 1.265, -1.4 * s), (r * 1.31, -1.35 * s), (r * 1.31, -.9 * s), (r * 1.26, -.85 * s)], 96, 0), 'brass', o, R=R)
        n = 36 if i != 2 else 48; a = np.arange(n) / n * tau; C = np.stack([np.cos(a), np.sin(a), np.zeros(n)], 1); RR = np.array([rotm(0, 0, math.degrees(q)) for q in a]); scatter(m, rbox(.34 * s, .30 * s, 2.6 * s, .05, 1), 'hull', o + C * r * 1.27 + EZ * -.4 * s, RR, 1., p); scatter(m, rbox(.8 * s, .12 * s, .5 * s, .03, 1), 'steel', o + C * r * 1.05 + EZ * 1.5 * s, RR, 1., p)
        for q in range(4): m.add(lathe([(r * (.94 - q * .085), -(.5 + q * .95) * s), (r * (.905 - q * .085), -(.5 + q * .95) * s)], 96, 0), 'steel', o, R=R)
        # vanes across the throat
        n = 24 if i != 2 else 36; a = np.arange(n) / n * tau; C = np.stack([np.cos(a), np.sin(a), np.zeros(n)], 1); RR = np.array([rotm(0, 0, math.degrees(q)) for q in a]); scatter(m, rbox(r * .36, .10 * s, .8 * s, .02, 1), 'dark', o + C * r * .50 + EZ * -2.7 * s, RR, 1., p); m.add(lathe([(r * .30, -3.4 * s), (r * .30, -2.2 * s), (r * .24, -1.7 * s), (0, -1.5 * s)], 48, .05, n=1), 'gun', o, R=R)
        m.part(f'glow_engine{i + 1}', o); m.add(lathe([(r * .69, -3.0 * s), (r * .31, -3.2 * s)], 96, 0), 'glow_engine', o, R=R)
        for q in range(3): m.add(lathe([(r * (.875 - q * .087), -(1.40 + q * .95) * s), (r * (.80 - q * .087), -(1.62 + q * .95) * s)], 96, 0), 'glow_engine', o, R=R)
        for q in (.36, .46, .56, .64): m.add(lathe([(r * (q + .012), -2.18 * s), (r * (q - .012), -2.18 * s)], 80, 0), 'glow_engine', o, R=R)
    # the collar round the centre engine
    p = 'collar'; m.part(p, (0, -2, 249)); oc = lambda s: [(s * a, s * b - 2) for a, b in ((-4.4, -10.6), (4.4, -10.6), (10.6, -4.4), (10.6, 4.4), (4.4, 10.6), (-4.4, 10.6), (-10.6, 4.4), (-10.6, -4.4))]; A, B = oc(1.12), oc(.98); Q = np.array([[(*A[i], 247.4), (*A[(i + 1) % 8], 247.4), (*B[(i + 1) % 8], 249.2), (*B[i], 249.2)] for i in range(8)]); many(m, 'hull', Q, .5, .16, 1.2, p); A2 = oc(1.12); Q = np.array([[(*A2[i], 238), (*A2[(i + 1) % 8], 238), (*A2[(i + 1) % 8], 247.2), (*A2[i], 247.2)] for i in range(8)]); many(m, 'graphite', Q, .3, .12, .5, p); Q = np.array([[(*oc(1.0)[i], 247.6), (*oc(1.0)[(i + 1) % 8], 247.6), (*(np.array(oc(1.0)[(i + 1) % 8]) * .84 + [0, -.32]), 246.6), (*(np.array(oc(1.0)[i]) * .84 + [0, -.32]), 246.6)] for i in range(8)]); many(m, 'dark', Q, .15, .08, .3, p); m.add(prism(oc(.9), .5, .1, 1), 'black', (0, 0, 239.6), part=p); m.save()

if __name__ == '__main__':
    for w in ([a for a in sys.argv[1:] if a in ('prows', 'trench', 'hull', 'engines')] or ['prows', 'trench', 'hull', 'engines']): globals()['make_' + w]()

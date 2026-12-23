"""
The inside of the hull: what a stop is closed with, so that no gap between the machines shows open space, a black sheet, or a floor that falls into nothing.
    hull(m, L)                       walls, roof and the pit under the path, all with ribs, plates, ducts and lamps far down
    ends(m, L)                       cuts the machines back from the two door frames and gives every pipe that meets the bulkhead a collar
Everything here is dark and cheap and stands behind the machines. It uses its own random numbers, so adding it changes nothing else in a stop.
"""
from kit import *
import kit
X_, Y_, Z_ = np.eye(3); LZ = rotm(90, 0, 0)
KEEP = set()
class kept:
    """with kept(m): whatever is added belongs to the doorway itself and is not cut back from it."""
    def __init__(s, m): s.m = m
    def count(s): return {(n, k): len(l) for n, p in s.m.parts.items() for k, l in p.by.items()}
    def __enter__(s): s.n = s.count(); return s
    def __exit__(s, *_):
        for n, p in s.m.parts.items():
            for k, l in p.by.items(): KEEP.update(id(t[0]) for t in l[s.n.get((n, k), 0):])
def tidy(m, L, **k):
    """Have ends() run by itself when this stop is saved."""
    m.tidy = dict(L=L, **k); return m
_save = kit.Mod.save
def save(s, *a, **k):
    if getattr(s, 'tidy', None): t, s.tidy = s.tidy, None; ends(s, **t); slices(s, t['L'])
    return _save(s, *a, **k)
kit.Mod.save = save
def slices(m, L, step=4.0):
    """A stop saved as one great mesh is redrawn whole for the shadow of every lamp in it. Cut it into lengths, and keep small fittings out of the shadows (a part with 'glass' in its name casts none)."""
    B = m.parts.get('body')
    if B is None or sum(len(q.T) for l in B.by.values() for q, _, _ in l) < 90000: return
    m.parts.pop('body'); n = max(1, round(L / step)); old = dict(m.parts); m.parts.clear(); [m.parts.setdefault(f'{t}_{i + 1}', Part()) for t in ('body', 'fine_glass') for i in range(n)]
    for mt, lst in B.by.items():
        for q, r, w in lst:
            lo, hi = q.V.min(0), q.V.max(0); d = np.sort(hi - lo); tag = 'fine_glass' if mt != 'black' and (len(q.T) <= 18 or d[2] < .075 or (d[1] < .042 and d[2] < .5) or (d[0] < .031 and mt != 'dark')) else 'body'; put = lambda i, p: m.parts[f'{tag}_{i + 1}'].by.setdefault(mt, []).append((p, r, w))
            if hi[2] - lo[2] > step * 1.6 and len(q.T) > 60:
                c = np.clip((q.V[q.T, 2].mean(1) / L * n).astype(int), 0, n - 1)
                for i in np.unique(c): T = q.T[c == i]; u, inv = np.unique(T, return_inverse=True); put(i, Piece(q.V[u], inv.reshape(-1, 3), q.N[u], q.W[u], q.U[u]))
            else: put(int(np.clip((lo[2] + hi[2]) / 2 / L * n, 0, n - 1)), q)
    m.parts.update(old); m.cur = 'body_1'
def burn(m, n):
    """Use up random numbers that an older version of a helper drew, so that everything after it stays where it was."""
    for _ in range(n): m.rng.random()
@lru_cache(None)
def _screw(r): return lathe([(r, 0), (r, r * .62), (r * .86, r * .78), (r * .56, r * .78), (r * .52, r * .28), (0, r * .28)], 8, 0)
@lru_cache(None)
def _cap(r): return lathe([(r, 0), (r, r * .55), (r * .72, r * .8), (0, r * .8)], 6, 0)          # a bolt head seen from two metres and more: 30 triangles
def cover(w, h, t=.03, c=.05): return plate(w, h, t, min(c, min(w, h) * .3), .008, 1)
@lru_cache(None)
def quilt(w, h, d, seed):
    """An insulation blanket: foil, stitched down along its edges, slack between."""
    nx, ny = max(4, int(w / .09)), max(4, int(h / .09)); g = np.random.default_rng(seed); x, y = np.meshgrid(np.linspace(-1, 1, nx + 1), np.linspace(-1, 1, ny + 1)); n = sum(np.sin(x * a * w * 4 + y * b * h * 4 + p) * q for a, b, p, q in zip(g.uniform(-3, 3, 7), g.uniform(-3, 3, 7), g.uniform(0, 6, 7), g.uniform(.2, .5, 7))); z = d * ((1 - np.abs(x) ** 5) * (1 - np.abs(y) ** 5)) * (.62 + .16 * n)
    V = np.stack([x.ravel() * w / 2, y.ravel() * h / 2, z.ravel()], 1); T = []
    for j in range(ny):
        for i in range(nx): a, b, c, e = j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i; T += [(a, b, c), (a, c, e)]
    return Piece(V, T)

def hull(m, L, x=5.50, y0=-2.46, y1=4.92, z0=0.0, sides=(-1, 1), holes=(), roof=True, pit=True, pitch=1.4, seed=7, inner=2.4, lamps=True, wide=None, shaft=None):
    """Close a stop. shaft (x0, x1, z0, z1) is left open in the roof. holes are (side, za, zb, ya, yb): stretches of wall left open for a window. inner: how near to the path things may hang from the roof. wide: (port, starboard) distance of each wall when they differ."""
    g = np.random.default_rng(seed); n = max(1, round((L - z0) / pitch)); pz = (L - z0) / n; w = wide or (x, x); xs = {-1: w[0], 1: w[1]}; H = y1 - y0; back = lambda pc, at, **k: m.add(pc, 'dark', at, rnd=g.random(), part='body', **k)
    def add(pc, mt, at=(0, 0, 0), **k):
        """Details of the hull stand in no lamp's way: they go into parts that cast no shadow, cut into lengths. Only the plain sheets behind them do, to keep the Sun out."""
        z = pc.V[:, 2] if 'R' not in k and 'rot' not in k else np.zeros(1); nm = 'hull_glass_run' if np.ptp(z) > 5 else f'hull_glass_{int(max(0, (at[2] + z.mean()) // 4.4)) + 1}'; m.parts.setdefault(nm, Part()); return m.add(pc, mt, at, rnd=g.random(), part=nm, **k)
    for s in sides:
        X = xs[s]; R = rotm(0, -90 * s, 0)                      # faces the path
        for i in range(n):
            za, zc = z0 + i * pz, z0 + (i + .5) * pz; cut = [h for h in holes if h[0] == s and h[1] < za + pz - .01 and h[2] > za + .01]; spans = [(y0, y1)]
            for h in cut: spans = [q for a, b in spans for q in ((a, min(b, h[3])), (max(a, h[4]), b)) if q[1] - q[0] > .05]
            for a, b in spans: back(rbox(pz + .02, b - a + .02, .08, .006, 1), (s * (X + .04), (a + b) / 2, zc), R=R)
            # plates of different heights and thickness, here and there a quilt of foil
            y = y0 + .10
            while y < y1 - .25:
                h = min(g.choice([.62, .86, 1.12, 1.45]), y1 - .08 - y); k = g.random(); mt = g.choice(['dark', 'graphite', 'gun'], p=[.5, .4, .1]); t = g.uniform(.03, .09)
                if h > .2 and not any(q[3] - .1 < y + h and q[4] + .1 > y for q in cut):
                    c = (s * (X - .002), y + h / 2, zc)
                    if k < .16: add(quilt(round(pz - .26, 2), round(h - .10, 2), .07, int(g.integers(5))), 'foil', c, R=R)
                    else:
                        add(cover(round(pz - .24, 2), round(h - .06, 2), round(t, 2)), mt, np.array(c) - [s * t / 2, 0, 0], R=R); [add(_cap(.014), 'steel', np.array(c) + [-s * t, (h / 2 - .09) * b, (pz / 2 - .19) * a], R=look((-s, 0, 0))) for a in (-1, 1) for b in (-1, 1)]
                        if k > .82: add(rbox(.30, .022, .05, .006, 1), 'gun', np.array(c) - [s * (t + .02), 0, 0], R=R); add(rbox(.05, .004, .004, .001, 1), 'glow_amber', np.array(c) - [s * (t + .046), 0, .09], R=R)
                y += h
        for i in range(n + 1):                                   # ribs like those of a boat, standing off the plates
            z = min(max(z0 + i * pz, z0 + .14), L - .14); full = not any(h[0] == s and h[1] < z + .1 and h[2] > z - .1 for h in holes)
            if full: add(rbox(.07, H, .30, .010, 1), 'graphite', (s * (X - .14), (y0 + y1) / 2, z), R=R @ rotm(0, 0, 0)); add(rbox(.22, H, .035, .008, 1), 'graphite', (s * (X - .30), (y0 + y1) / 2, z), R=R); [add(_cap(.017), 'steel', (s * (X - .3175), yy, z + d), R=look((-s, 0, 0))) for yy in np.arange(y0 + .35, y1, .55) for d in (-.07, .07)]
        for y in (-1.35, .05, 1.35, 2.75, 3.95):                  # stringers
            for a, b in runs(z0, L, [(h[1], h[2]) for h in holes if h[0] == s and h[3] < y + .1 and h[4] > y - .1]): add(rail([(s * (X - .10), y, a), (s * (X - .10), y, b)], .16, .06, .008, 0), 'graphite')
        # the ship's services: they come through one bulkhead and leave through the other
        for y, r, mt, d in ((-1.72, .15, 'dark', .52), (-1.02, .07, 'steel', .46), (-.80, .05, 'copper', .44), (.42, .11, 'foil', .50), (.70, .045, 'brass', .42), (1.72, .13, 'graphite', .54), (2.02, .05, 'steel', .42), (3.18, .19, 'dark', .60), (3.52, .06, 'foil', .44), (4.35, .10, 'gun', .48)):
            if g.random() < .22: continue
            for a, b in runs(z0, L, [(h[1] - .2, h[2] + .2) for h in holes if h[0] == s and h[3] < y + r + .1 and h[4] > y - r - .1]):
                P = [(s * (X - d), y, a), (s * (X - d), y, b)]; P = ([(s * X, y, a)] if a > z0 + .05 else []) + P + ([(s * X, y, b)] if b < L - .05 else []); add(tube(P, r, 12, r * 2.2 if len(P) > 2 else 0), mt)
                for z in np.arange(z0 + pz, L - .1, pz): (add(prism(octo(r * 2 + .06, r * 2 + .06, r * .7), .05, .006, 1), 'gun', (s * (X - d), y, z)), add(rbox(d - .30, .05, .04, .006, 1), 'gun', (s * (X - (d + .30) / 2 + .0), y, z))) if a < z < b else None
    if roof:
        a, b = -xs[-1], xs[1]; c, wd = (a + b) / 2, b - a
        for i in range(n):
            zc = z0 + (i + .5) * pz; xx = a + .1; za, zb = zc - pz / 2 - .01, zc + pz / 2 + .01; cuts = [(a - .1, b + .1, za, zb)]
            if shaft and shaft[2] < zb and shaft[3] > za: q0, q1 = max(za, shaft[2]), min(zb, shaft[3]); cuts = [r_ for r_ in ((a - .1, shaft[0], q0, q1), (shaft[1], b + .1, q0, q1), (a - .1, b + .1, za, q0), (a - .1, b + .1, q1, zb)) if r_[1] - r_[0] > .01 and r_[3] - r_[2] > .01]
            for u0, u1, v0, v1 in cuts: back(rbox(u1 - u0, .08, v1 - v0, .006 if v1 - v0 > .03 else 0, 1), ((u0 + u1) / 2, y1 + .04, (v0 + v1) / 2))
            while xx < b - .3:
                w_ = min(g.choice([.8, 1.1, 1.5]), b - .1 - xx); t = g.uniform(.03, .08)
                if shaft and xx < shaft[1] and xx + w_ > shaft[0] and shaft[2] < zb and shaft[3] > za: xx += w_; continue
                add(cover(round(w_ - .06, 2), round(pz - .24, 2), round(t, 2)), g.choice(['dark', 'graphite'], p=[.6, .4]), (xx + w_ / 2, y1 - t / 2, zc), rot=(90, 0, 0)); xx += w_
        for i in range(n + 1):
            z = min(max(z0 + i * pz, z0 + .14), L - .14)
            for u0, u1 in runs(a, b, [shaft[:2]] if shaft and shaft[2] < z + .12 and shaft[3] > z - .12 else []): add(rbox(u1 - u0, .30, .07, .010, 1), 'graphite', ((u0 + u1) / 2, y1 - .15, z)); add(rbox(u1 - u0, .035, .22, .008, 1), 'graphite', ((u0 + u1) / 2, y1 - .31, z)); [add(_cap(.017), 'steel', (xx, y1 - .3275, z + d), R=look((0, -1, 0))) for xx in np.arange(u0 + .4, u1, .7) for d in (-.07, .07)]
        for xx, r, mt, d in ((-4.3, .22, 'dark', .62), (-3.5, .08, 'steel', .46), (-2.7, .14, 'foil', .52), (-1.5, .10, 'graphite', .50), (-.6, .055, 'copper', .44), (.5, .17, 'dark', .56), (1.6, .07, 'brass', .46), (2.6, .20, 'graphite', .60), (3.6, .09, 'steel', .46), (4.4, .13, 'foil', .54)):
            if g.random() < .2 or abs(xx) > min(xs.values()) - .5 or y1 - d - r < 3.95 and abs(xx) < inner or shaft and shaft[0] - r - .05 < xx < shaft[1] + r + .05: continue
            add(tube([(xx, y1 - d, z0), (xx, y1 - d, L)], r, 12, 0), mt); [(add(prism(octo(r * 2 + .06, r * 2 + .06, r * .7), .05, .006, 1), 'gun', (xx, y1 - d, z)), add(rbox(.05, d - .28, .04, .006, 1), 'gun', (xx, y1 - (d + .28) / 2, z))) for z in np.arange(z0 + pz, L - .1, pz)]
    if pit:
        # the floor of the hull, a good way down: beams, plates, big mains, and a lamp or two to show how deep it is
        a, b = -xs[-1], xs[1]; c, wd = (a + b) / 2, b - a
        for i in range(n):
            zc = z0 + (i + .5) * pz; back(rbox(wd + .2, .08, pz + .02, .006, 1), (c, y0 - .04, zc)); xx = a + .1
            while xx < b - .3: w_ = min(g.choice([.9, 1.3, 1.7]), b - .1 - xx); add(cover(round(w_ - .08, 2), round(pz - .26, 2), .05), g.choice(['dark', 'deck_rib', 'graphite'], p=[.45, .3, .25]), (xx + w_ / 2, y0 + .025, zc), rot=(-90, 0, 0)); xx += w_
        for i in range(n + 1): z = min(max(z0 + i * pz, z0 + .12), L - .12); add(rbox(wd, .34, .08, .012, 1), 'graphite', (c, y0 + .17, z)); add(rbox(wd, .035, .22, .008, 1), 'graphite', (c, y0 + .35, z)); [add(rbox(.10, -.30 - y0 - .36, .10, .014), 'graphite', (sx * 1.02, (y0 + .36 - .30) / 2, z)) for sx in (-1, 1)]; add(rbox(2.5, .12, .10, .014), 'graphite', (0, -.36, z))
        for xx, y, r, mt in ((-3.9, y0 + .62, .24, 'dark'), (-2.6, y0 + .52, .13, 'steel'), (-1.75, y0 + .47, .08, 'copper'), (1.7, y0 + .50, .11, 'foil'), (2.7, y0 + .60, .22, 'graphite'), (3.9, y0 + .50, .12, 'brass'), (.35, y0 + .55, .17, 'dark')):
            if abs(xx) > min(xs.values()) - .4: continue
            add(tube([(xx, y, z0), (xx, y, L)], r, 12, 0), mt); [add(prism(octo(r * 2 + .06, r * 2 + .06, r * .7), .06, .006, 1), 'gun', (xx, y, z)) for z in np.arange(z0 + pz, L - .1, pz)]
        for i in range(1, n, 2):
            for sx in (-1, 1): add(rbox(.24, .05, .03, .008), 'gun', (sx * 1.02, y0 + .62, z0 + i * pz + .07)); add(rbox(.17, .018, .008, .002, 1), 'glow_amber', (sx * 1.02, y0 + .62, z0 + i * pz + .088))
        if lamps: [m.mark(f'omni_pit_{i + 1}', (sx * 1.9, y0 + 1.05, z0 + (L - z0) * q), energy=.42, range=3.4, color='#ffb066', fog=0) for i, (sx, q) in enumerate(((1, .28), (-1, .72)) if L > 9 else ((1, .5),))]
    return m
def plating(m, x0, x1, y0, y1, at=(0, 0, 0), R=None, seed=1, holes=(), size=(.7, 1.25), t=(.03, .08), rib=True, mats=(('dark', .45), ('graphite', .42), ('gun', .13)), part=None, amber=True):
    """Cover a flat wall with plates, ribs and screws. The wall lies in x and y and faces +z of the frame at/R. holes are (xa, xb, ya, yb) left open. It draws its own random numbers."""
    g = np.random.default_rng(seed); R = np.eye(3) if R is None else np.asarray(R, float); at = np.asarray(at, float); part = part or 'hull_glass_wall'; m.parts.setdefault(part, Part()); mt_, pr = zip(*mats)
    put = lambda pc, mt, q, r=None: m.add(pc, mt, at + R @ np.asarray(q, float), R=R if r is None else R @ r, rnd=g.random(), part=part); xs = [x0]; free = lambda a, b, c, d: not any(a < h[1] - .01 and b > h[0] + .01 and c < h[3] - .01 and d > h[2] + .01 for h in holes)
    edges = sorted({x0, x1, *[e for h in holes for e in h[:2] if x0 < e < x1]})
    for a, b in zip(edges, edges[1:]):
        n = max(1, round((b - a) / g.uniform(*size))); xs += [a + (b - a) * (i + 1) / n for i in range(n)]
    for a, b in zip(xs, xs[1:]):
        rows = sorted({y0, y1, *[e for h in holes for e in h[2:] if h[0] < b - .01 and h[1] > a + .01 and y0 < e < y1]})
        for c, d in zip(rows, rows[1:]):
            y = c
            while y < d - .05:
                h = min(g.choice([.62, .86, 1.12, 1.45]), d - y); h = d - y if d - y - h < .3 else h
                if free(a, b, y, y + h) and b - a > .16:
                    w_, h_, k = b - a - (.16 if rib else .05), h - .05, g.uniform(*t); put(cover(round(w_, 2), round(h_, 2), round(k, 3)), g.choice(mt_, p=pr), ((a + b) / 2, y + h / 2, k / 2))
                    if h_ > .2 and w_ > .2: [put(_cap(.014), 'steel', ((a + b) / 2 + u * (w_ / 2 - .07), y + h / 2 + v * (h_ / 2 - .07), k), LZ) for u in (-1, 1) for v in (-1, 1)]
                    if amber and g.random() < .12 and h_ > .5: put(rbox(.05, .16, .03, .006, 1), 'gun', ((a + b) / 2 + w_ * .3, y + h * .62, k + .012)); put(rbox(.010, .09, .004, .001, 1), 'glow_amber', ((a + b) / 2 + w_ * .3, y + h * .62, k + .029))
                y += h
    if rib:
        for x in xs:
            for c, d in runs(y0, y1, sorted((h[2], h[3]) for h in holes if h[0] + .01 < x < h[1] - .01)): put(rbox(.055, d - c, .12, .010, 1), 'graphite', (x, (c + d) / 2, .06)); put(rbox(.13, d - c, .022, .006, 1), 'graphite', (x, (c + d) / 2, .125)); [put(_cap(.013), 'steel', (x + e, y, .136), LZ) for y in np.arange(c + .22, d - .05, .5) for e in (-.045, .045)]
    return m
def coffer(m, r, s0, s1, y=3.71, w=3.6):
    """The underside of the ceiling over a path r: beams across it, covers between them, a run of conduit along either edge. No shadows, and its own random numbers."""
    g = np.random.default_rng(int(r.L * 100) + len(m.id)); down = rotm(90, 0, 0)
    def add(pc, mt, q, x, dy, R=None): p = np.asarray(r.at(q, x, y + dy), float); nm = f'hull_glass_{int(max(0, p[2] // 4.4)) + 1}'; m.parts.setdefault(nm, Part()); T = rotm(0, r.yaw(q), 0); m.add(pc, mt, p, R=T if R is None else T @ R, rnd=g.random(), part=nm)
    B = [q for q in np.arange(s0, s1 + .01, 1.0) if .42 < q < r.L - .42]
    for q in B:
        add(rbox(w, .11, .030, .006, 1), 'graphite', q, 0, -.055); add(rbox(w, .018, .115, .005, 1), 'graphite', q, 0, -.115)
        for x in np.arange(-w / 2 + .15, w / 2, .55): add(_cap(.013), 'steel', q, x, -.1235, look((0, -1, 0)))
    for q in np.arange(s0 + .5, s1, 1.0):
        x = -w / 2 + .05
        while x < w / 2 - .3:
            u = min(g.choice([.62, .84, 1.16]), w / 2 - .05 - x); u = w / 2 - .05 - x if w / 2 - .05 - x - u < .3 else u; t = g.uniform(.02, .055); add(cover(round(u - .05, 2), .80, round(t, 3)), g.choice(['dark', 'graphite', 'gun'], p=[.46, .42, .12]), q, x + u / 2, -t / 2, down)
            for a in (-1, 1):
                for b in (-1, 1): add(_cap(.012), 'steel', q + b * .33, x + u / 2 + a * (u / 2 - .09), -t, look((0, -1, 0)))
            x += u
    for sd in (-1, 1):
        for dx, dy, rr, mt in ((.10, -.155, .021, 'steel'), (.155, -.145, .013, 'copper' if sd > 0 else 'brass')):
            L = r.line(max(s0, .0), min(s1, r.L), sd * (w / 2 - dx), y + dy); m.parts.setdefault('hull_glass_run', Part()); m.add(tube(L, rr, 9, 0), mt, rnd=g.random(), part='hull_glass_run')
        for q in B: add(rbox(.13, .012, .035, .003, 1), 'gun', q, sd * (w / 2 - .125), -.178); add(rbox(.012, .06, .03, .003, 1), 'gun', q, sd * (w / 2 - .185), -.150)
    return m
def runs(a, b, gaps):
    """What is left of the stretch a to b once the gaps are taken out."""
    out = [(a, b)]
    for p, q in gaps: out = [r for u, v in out for r in ((u, min(v, p)), (max(u, q), v)) if r[1] - r[0] > .12]
    return out

# ---------------------------------------------------------------- where a stop meets its bulkheads
def clip(p, z, keep):
    """Cut a piece at a plane across the stop. keep=1 keeps what lies towards +z. The cut is closed with a flat face."""
    s = (p.V[:, 2] - z) * keep
    if (s >= -1e-5).all(): return p
    if (s <= 1e-5).all(): return None
    A = np.column_stack([p.V, p.N, p.W, p.U]).astype(float); V = list(A); T = []; edge = {}; cutv = []
    def cross(i, j):
        k = (min(i, j), max(i, j))
        if k not in edge: t = s[i] / (s[i] - s[j]); q = A[i] + (A[j] - A[i]) * t; q[2] = z; edge[k] = len(V); V.append(q)
        return edge[k]
    for t in p.T:
        o = [int(v) for v in t]; inn = [s[v] > 0 for v in o]; c = sum(inn)
        if c == 3: T.append(o); continue
        if c == 0: continue
        i = inn.index(True) if c == 1 else inn.index(False); a, b, d = o[i], o[(i + 1) % 3], o[(i + 2) % 3]; u, w = cross(a, b), cross(a, d)
        if c == 1: T.append([a, u, w]); cutv.append((u, w))
        else: T += [[u, b, d], [u, d, w]]; cutv.append((w, u))
    V = np.array(V); q = Piece(V[:, :3], T, V[:, 3:6], V[:, 6], V[:, 7:9])
    if cutv:                                                      # one fan per separate outline
        nxt = {}; [nxt.setdefault(b, []).append(a) for a, b in cutv]; caps = []
        while nxt:
            a = next(iter(nxt)); loop = [a]
            while loop[-1] in nxt:
                l = nxt[loop[-1]]; b = l.pop(); (nxt.pop(loop[-1]) if not l else None)
                if b == loop[0]: break
                loop.append(b)
            if len(loop) < 3: continue
            P = V[loop, :3]; o = P.mean(0); k = len(loop); C = np.vstack([P, o]); F = [[j, (j + 1) % k, k] for j in range(k)]; nz = np.cross(P[0] - o, P[1] - o)[2] if k else 1; ar = sum((P[j][0] - o[0]) * (P[(j + 1) % k][1] - o[1]) - (P[(j + 1) % k][0] - o[0]) * (P[j][1] - o[1]) for j in range(k)); F = F if (ar > 0) == (keep < 0) else [f[::-1] for f in F]; caps.append(Piece(C, F, np.repeat([[0, 0, -float(keep)]], k + 1, 0)))
        q = join(q, *caps) if caps else q
    return q
def ends(m, L, depth=.285, half=1.10, top=2.70, both=(True, True), collars=True):
    """Clear the space of the two door frames (|x| under half, up to top, depth from the end), and give each pipe that runs into the bulkhead a collar where it goes in."""
    n = c = 0; q = lambda p: (p.V.min(0), p.V.max(0)); done = set()
    for nm, part in list(m.parts.items()):
        if nm.endswith('-colonly') or nm.startswith('mv_'): continue
        for mt, lst in list(part.by.items()):
            out = []
            for p, r, w in lst:
                lo, hi = q(p)
                if id(p) in KEEP: out.append((p, r, w)); continue
                for on, z, k in ((both[0], depth, 1), (both[1], L - depth, -1)):
                    if p is None or not on or (lo[2] >= z if k > 0 else hi[2] <= z) or hi[1] < .012 or lo[1] > top or lo[0] > half or hi[0] < -half or mt in ('black',) or nm.startswith('glow_'): continue
                    if hi[1] > top + .9 and hi[1] - lo[1] > 2.6 and hi[0] - lo[0] > 3: continue             # an arch that stands round the door on purpose
                    p = clip(p, z, k); n += 1
                if p is not None and len(p.T): out.append((p, r, w))
                if not collars: continue
                for on, z, k in ((both[0], .10, 1), (both[1], L - .10, -1)):
                    if not on or not (lo[2] < z < hi[2]) or hi[2] - lo[2] < .5 or mt in ('black', 'dark') and hi[0] - lo[0] > .5: continue
                    d = np.abs(p.V[:, 2] - z) if p is not None else np.array([9.]); near = p.V[d < .35] if p is not None else np.zeros((0, 3))
                    if len(near) < 6: continue
                    a, b = near[:, :2].min(0), near[:, :2].max(0); sz = b - a; cxy = (a + b) / 2; rr = sz.max() / 2
                    if .018 < rr < .26 and sz.min() / sz.max() > .82 and (abs(cxy[0]) > half + rr or cxy[1] > top) and cxy[1] > -2.2 and (round(cxy[0], 1), round(cxy[1], 1), k) not in done: done.add((round(cxy[0], 1), round(cxy[1], 1), k)); m.parts.setdefault('hull_glass_' + ('a' if k > 0 else 'b'), Part()).by.setdefault('gun', []).append((lathe([(rr, -.02), (rr * 1.55 + .012, -.02), (rr * 1.55 + .012, .018), (rr * 1.42 + .008, .026), (rr * 1.16 + .004, .030), (rr * 1.12, .052), (rr, .056)], 22, .003).moved((cxy[0], cxy[1], z), look((0, 0, k))), .5, 1.)); c += 1
            part.by[mt] = out
    print(f'  ends: {n} pieces cut back from the doors, {c} collars'); return m

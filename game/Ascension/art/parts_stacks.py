"""
Pieces of the Stacks, the ship's memory: tower lengths that stand on each other without end, the outside of the three hulls' paths,
slender bridges, galleries. They are few, they are shared, and src/Ship/Stacks.cs sets them out from the list written by mod_stacks.py.

All metal of a piece is one surface called 'stk'. Its vertex data says what it is made of:
  colour r = shade in corners, g = wear on edges, b = random per part, a = light of the piece's own windows falling on it (square root)
  uv.x = which metal (see METAL), uv.y = 1 where the shader may draw fine upright lines (name the metal with a + behind it: 'dark+')
Windows are surfaces called 'stk_win' with uv counted in cells. 'stk_lamp' is a small lamp. 'stk_rack' is glass with lit volumes behind it.
Every piece comes twice: name_0 for near, name_1 for the haze.
"""
from parts_bow import *
from parts_bow import _head
METAL = ['dark', 'graphite', 'gun', 'steel', 'copper', 'brass', 'pale', 'rubber', 'black']

# ---------------------------------------------------------------- exact, cheap shapes: flat faces stay flat, bevels carry the wear
def unit_rows(N): return N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-9)
def _corners(P, b, closed):
    """Turn an outline into faces and bevels: a list of (p0, p1, n0, n1, wear)."""
    P = [np.asarray(p, float) for p in P]; n = len(P); m = n if closed else n - 1; d = [unit(P[(i + 1) % n] - P[i]) for i in range(m)]; nr = [np.array([v[1], -v[0]]) for v in d]; L = [np.linalg.norm(P[(i + 1) % n] - P[i]) for i in range(m)]; cut = np.zeros(n)
    for i in range(n):
        if not closed and i in (0, n - 1): continue
        k, j = (i - 1) % m, i % m; cut[i] = min(b, L[k] * .4, L[j] * .4) if d[k] @ d[j] < .985 else 0
    out = []
    for i in range(m):
        j = (i + 1) % n; out.append((P[i] + d[i] * cut[i], P[j] - d[i] * cut[j], nr[i], nr[i], 0.))
        if cut[j] > 0 and (closed or j < n - 1): k = (i + 1) % m; out.append((P[j] - d[i] * cut[j], P[j] + d[k] * cut[j], nr[i], nr[k], 1.))
    return out
def spin(P, seg, b=.02, arc=(0, 360), closed=False, cuts=1):
    """Turned about +Y. P is (radius, height) with the outside to the right of the way it runs: upwards on an outer face."""
    a = np.radians(np.linspace(arc[0], arc[1], seg + 1)); S, C = np.sin(a), np.cos(a); V, N, W, T, o = [], [], [], [], 0
    for p0, p1, n0, n1, w in _corners(P, b, closed):
        k = cuts if w == 0 and np.linalg.norm(p1 - p0) > .5 else 1
        for t in np.linspace(0, 1, k + 1): p, n = p0 + (p1 - p0) * t, n0 + (n1 - n0) * t; V.append(np.stack([S * p[0], np.full(seg + 1, p[1]), C * p[0]], 1)); N.append(np.stack([S * n[0], np.full(seg + 1, n[1]), C * n[0]], 1)); W.append(np.full(seg + 1, w))
        for r in range(k): i = np.arange(seg) + o + r * (seg + 1); T += [np.stack([i, i + 1, i + seg + 2], 1), np.stack([i, i + seg + 2, i + seg + 1], 1)]
        o += (k + 1) * (seg + 1)
    return Piece(np.vstack(V), np.vstack(T), unit_rows(np.vstack(N)), np.concatenate(W))
@lru_cache(None)
def post(w, h, d, b=.012, n=1):
    """An upright member from y 0 to h with its front at z = 0: face, bevels and sides, cut into n lengths so baked light can follow it."""
    P = [(w / 2, -d), (w / 2, 0), (-w / 2, 0), (-w / 2, -d)] if b <= 0 else [(w / 2, -d), (w / 2, -b), (w / 2 - b, 0), (-w / 2 + b, 0), (-w / 2, -b), (-w / 2, -d)]; nr = [(1, 0), (0, 1), (-1, 0)] if b <= 0 else [(1, 0), None, (0, 1), None, (-1, 0)]; V, N, W, T, o = [], [], [], [], 0; ys = np.linspace(0, h, n + 1)
    for i in range(len(P) - 1):
        n0, n1, w_ = (nr[i], nr[i], 0) if nr[i] else (nr[i - 1], nr[i + 1], 1)
        for y in ys: V += [(P[i][0], y, P[i][1]), (P[i + 1][0], y, P[i + 1][1])]; N += [(n0[0], 0, n0[1]), (n1[0], 0, n1[1])]; W += [w_, w_]
        for r in range(n): a = o + r * 2; T += [(a, a + 2, a + 1), (a + 1, a + 2, a + 3)]
        o += 2 * (n + 1)
    return Piece(V, T, N, W)
@lru_cache(None)
def pole(r, h, sides=8, n=1):
    """An open round bar from y 0 to h."""
    a = np.linspace(0, tau, sides, endpoint=False); C = np.stack([np.sin(a), np.zeros(sides), np.cos(a)], 1); V = np.vstack([C * r + [0, y, 0] for y in np.linspace(0, h, n + 1)]); T = []
    for k in range(n):
        for i in range(sides): j = (i + 1) % sides; p, q = k * sides, (k + 1) * sides; T += [(p + i, p + j, q + j), (p + i, q + j, q + i)]
    return Piece(V, T, np.tile(C, (n + 1, 1)))
@lru_cache(None)
def block(x, y, z, b=0.0):
    """A box of twelve flat triangles, or a bevelled one."""
    if b > 0: return rbox(x, y, z, b, 1)
    V, N, T = [], [], []
    for ax in range(3):
        for s in (-1, 1):
            u, v = np.eye(3)[(ax + 1) % 3], np.eye(3)[(ax + 2) % 3]; n = np.eye(3)[ax] * s; o = len(V); h = np.array([x, y, z]) / 2; q = [(-1, -1), (1, -1), (1, 1), (-1, 1)] if s > 0 else [(-1, -1), (-1, 1), (1, 1), (1, -1)]
            for a, c in q: V.append((n + u * a + v * c) * h); N.append(n)
            T += [(o, o + 1, o + 2), (o, o + 2, o + 3)]
    return Piece(V, T, N)
def rod(a, b, r, sides=6):
    """A straight round bar between two points."""
    a, b = np.asarray(a, float), np.asarray(b, float); return pole(1.0, 1.0, sides, 1).moved(a, look(b - a), (r, np.linalg.norm(b - a), r))
def strut(a, b, w, h, up=(0, 1, 0), bev=0.0):
    """A straight square bar between two points: w across, h along 'up'."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; L = np.linalg.norm(d); z = d / L; x = unit(np.cross(np.asarray(up, float), z)) if abs(z @ unit(up)) < .98 else unit(np.cross([1., 0, 0], z)); y = np.cross(z, x); return block(round(w, 3), round(h, 3), round(L, 3), bev).moved((a + b) / 2, np.column_stack([x, y, z]))
def hoopv(R, y, h, t, seg, b=.02, arc=(0, 360)):
    """A flat band round a tower: outer face at R, h high, t thick."""
    return spin([(R - t, y), (R, y), (R, y + h), (R - t, y + h)], seg, b, arc)
def winband(R, y0, y1, pitch, rows, seg, arc=(0, 360)):
    """A strip of small windows round a tower. uv runs in cells."""
    a = np.radians(np.linspace(arc[0], arc[1], seg + 1)); n = max(1, round(R * abs(a[-1] - a[0]) / pitch)); u = np.linspace(0, n, seg + 1); S, C = np.sin(a), np.cos(a); V = np.vstack([np.stack([S * R, np.full(seg + 1, y), C * R], 1) for y in (y0, y1)]); i = np.arange(seg)
    return Piece(V, np.vstack([np.stack([i, i + 1, i + seg + 2], 1), np.stack([i, i + seg + 2, i + seg + 1], 1)]), np.tile(np.stack([S, np.zeros(seg + 1), C], 1), (2, 1)), None, np.vstack([np.stack([u, np.zeros(seg + 1)], 1), np.stack([u, np.full(seg + 1, rows)], 1)]))
def winq(w, h, cols, rows, u0=0):
    """A flat patch of small windows, facing +z, standing on y = 0."""
    return Piece([(-w / 2, 0, 0), (w / 2, 0, 0), (w / 2, h, 0), (-w / 2, h, 0)], [(0, 1, 2), (0, 2, 3)], [(0, 0, 1)] * 4, None, [(u0, 0), (u0 + cols, 0), (u0 + cols, rows), (u0, rows)])
def rackq(w, h, shelves, u0=0):
    """Glass with shelves of lit volumes behind it. uv.x in metres, uv.y in shelves."""
    return Piece([(-w / 2, 0, 0), (w / 2, 0, 0), (w / 2, h, 0), (-w / 2, h, 0)], [(0, 1, 2), (0, 2, 3)], [(0, 0, 1)] * 4, None, [(u0, 0), (u0 + w, 0), (u0 + w, shelves), (u0, shelves)])

# ---------------------------------------------------------------- a file of pieces
class Kit(Mod):
    """Many named pieces in one GLB, each round its own origin. stack = height at which the piece repeats, so the bake knows its neighbours."""
    def __init__(s, id, seed=95, folder='ark'): super().__init__(id, 0, seed, folder); s.stack = {}
    def piece(s, name, stack=None, pivot=(0, 0, 0)): s.part(name, pivot); s.stack[name] = stack; return s
    def face(s, a, r, y=0.0): a = math.radians(a); return Frame(s, (math.sin(a) * r, y, math.cos(a) * r), R=rotm(0, math.degrees(a), 0))   # +z points out of the tower
    def write(s, rays=36, reach=2.6):
        parts = {}
        for n, p in s.parts.items():
            if not p.by: continue
            parts[n] = packed(p); glow(parts[n], s.stack.get(n), rays, reach)
        d = os.path.join(OUT, s.folder); os.makedirs(d, exist_ok=True); path = os.path.join(d, s.id + '.glb'); tris = write_glb(path, parts, s.parts)
        for n, p in parts.items(): print(f'   {n:16} {sum(len(t) for _, t in p[5]):7,} triangles, ' + ', '.join(f'{m} {len(t):,}' for m, t in p[5]))
        print(f'{s.id}: {tris:,} triangles, {len(parts)} pieces, {os.path.getsize(path) / 1e6:.1f} MB, {time.time() - s.t0:.1f}s', flush=True); return parts
def packed(p):
    """All metals of a part in one surface, with their number in uv.x."""
    V, N, C, U, G, o = [], [], [], [], {}, 0
    for m, lst in p.by.items():
        lines = m.endswith('+'); m = m.rstrip('+'); key = 'stk' if m in METAL else m
        for q, r, w in lst: k = len(q.V); V.append(q.V); N.append(q.N); c = np.zeros((k, 4)); c[:, 0] = 1; c[:, 1] = q.W * w; c[:, 2] = r; C.append(c); U.append(np.column_stack([np.full(k, min(METAL.index(m), 7) + .5), np.full(k, float(lines))]) if key == 'stk' else q.U); G.setdefault(key, []).append(q.T + o); o += k
    return [np.vstack(V), None, np.vstack(N), np.vstack(C).astype(np.float32), np.vstack(U), [(m, np.vstack(t)) for m, t in G.items()]]
GLOWS = (('stk_win', .34, 7.), ('stk_rack', 1.0, 4.), ('stk_lamp', 9., 200.))          # surface, brightness, points on each square metre
def glow(part, stack=None, rays=36, reach=2.6, extra=None, chan=3):
    """Bake shade (colour r) and the light of the piece's own windows and lamps (colour a, square root). extra = (points, normals, power) of more lights."""
    from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
    V, _, N, C, U, G = part; tr = {m: t for m, t in G}; solid = [t for m, t in G if not m.startswith('glass')]
    if not solid: return
    T = np.vstack(solid); X = V[T].astype(np.float32); X = np.concatenate([X] + ([X + np.array([0, k * stack, 0], np.float32) for k in (-1, 1)] if stack else [])); sc = rs.EmbreeScene(); TriangleMesh(sc, X)
    i = np.arange(rays) + .5; ph = i * 2.399963; z = np.sqrt(1 - i / rays); rr = np.sqrt(i / rays); D0 = np.stack([np.cos(ph) * rr, np.sin(ph) * rr, z], 1); g = np.random.default_rng(1); up = np.where(np.abs(N[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]); X_ = np.cross(up, N); X_ /= np.linalg.norm(X_, axis=1, keepdims=True) + 1e-9; Y_ = np.cross(N, X_); O = (V + N * .012).astype(np.float32); turn_ = g.random(len(V)) * tau; hit = np.zeros(len(V), np.float32)
    for d in D0:
        a, b = d[0] * np.cos(turn_) - d[1] * np.sin(turn_), d[0] * np.sin(turn_) + d[1] * np.cos(turn_); t = sc.run(O, (X_ * a[:, None] + Y_ * b[:, None] + N * d[2]).astype(np.float32), query='DISTANCE', dists=np.full(len(V), reach, np.float32)); hit += np.where(t < reach, 1 - (t / reach) ** 1.2 * .7, 0)
    C[:, 0] = np.clip(1 - hit / rays * 1.10, .02, 1)
    # light from windows and lamps: points spread over them, the strongest few tested for sight
    E, En, Ea = [], [], []
    for m, k, dens in GLOWS:
        if m not in tr: continue
        t = tr[m]; a, b, c = V[t[:, 0]], V[t[:, 1]], V[t[:, 2]]; nn = np.cross(b - a, c - a); ar = np.linalg.norm(nn, axis=1) / 2; nn /= ar[:, None] * 2 + 1e-9; cnt = np.maximum(1, np.ceil(ar * dens)).astype(int); idx = np.repeat(np.arange(len(t)), cnt); u, v = g.random(len(idx)), g.random(len(idx)); f = u + v > 1; u[f], v[f] = 1 - u[f], 1 - v[f]
        E.append(a[idx] + (b - a)[idx] * u[:, None] + (c - a)[idx] * v[:, None]); En.append(nn[idx]); Ea.append((ar / cnt)[idx] * k)
    if extra is not None: E.append(extra[0]); En.append(extra[1]); Ea.append(extra[2])
    if not E: return
    E, En, Ea = np.vstack(E), np.vstack(En), np.concatenate(Ea)
    if stack: E = np.vstack([E, E + [0, stack, 0], E - [0, stack, 0]]); En = np.tile(En, (3, 1)); Ea = np.tile(Ea, 3)
    warm = np.zeros(len(V), np.float32); K = min(10, len(E)); cs = max(200, int(6e6 / len(E)))
    for s0 in range(0, len(V), cs):
        v, n = V[s0:s0 + cs], N[s0:s0 + cs]; d = (E[None] - v[:, None]).astype(np.float32); d2 = (d * d).sum(-1) + .02; dn = np.sqrt(d2); f = np.maximum(0, (d * n[:, None].astype(np.float32)).sum(-1) / dn) * np.maximum(0, -(d * En[None].astype(np.float32)).sum(-1) / dn) / d2 * Ea[None].astype(np.float32) / math.pi; tot = f.sum(1); best = np.argpartition(-f, K - 1, 1)[:, :K]; fb = np.take_along_axis(f, best, 1); see = np.zeros_like(fb)
        for q in range(K):
            to = E[best[:, q]] + En[best[:, q]] * .03 - (v + n * .02); L = np.linalg.norm(to, axis=1); ok = fb[:, q] > 1e-5
            if ok.any(): t = sc.run((v[ok] + n[ok] * .02).astype(np.float32), (to[ok] / L[ok, None]).astype(np.float32), query='DISTANCE', dists=np.full(ok.sum(), 12, np.float32)); see[ok, q] = t > L[ok] - .05
        warm[s0:s0 + cs] = tot * (fb * see).sum(1) / (fb.sum(1) + 1e-9)
    C[:, chan] = np.sqrt(np.clip(warm, 0, 1))

# ---------------------------------------------------------------- what stands on a tower's skin. q is the detail: 0 near, 1 in the haze
def gallery(m, R, y, q, w=.85, lamps=9, deck='graphite', arc=(0, 360)):
    """A ring platform with a rail and small lamps along its edge. R is its outer edge."""
    k = (arc[1] - arc[0]) / 360; seg = max(6, int((96 if q == 0 else 36) * k)); m.add(spin([(R - w, y - .05), (R - .06, y - .14), (R, y - .14), (R, y + .05), (R - .05, y + .05), (R - .05, y), (R - w, y)], seg, .012 if q == 0 else 0, arc), deck)
    if q == 0: m.add(spin([(R - .07, y - .30), (R - .02, y - .30), (R - .02, y - .14), (R - .07, y - .14)], seg, 0, arc), 'gun')
    n = max(5, int(tau * R * k / (1.15 if q == 0 else 2.3))); H = 1.06; at = lambda i, o=0: arc[0] + (i + o) / n * (arc[1] - arc[0])
    for i in range(n): m.face(at(i, .5), R - .035, y + .05).add(post(.045, H, .05, .008 if q == 0 else 0), 'gun')
    for h, r in ((H, .026), (H * .52, .014)): m.add(spin([(R - .06 + math.cos(a) * r, y + .05 + h + math.sin(a) * r) for a in np.linspace(-math.pi, math.pi, 7 if q == 0 else 4)[:-1]], seg, 0, arc, closed=True), 'copper' if h > .8 else 'gun')
    for i in range(lamps): m.face(arc[0] + (i + .37) / lamps * (arc[1] - arc[0]), R + .004, y - .045).add(block(.20, .07, .012), 'stk_lamp')
def underside(m, R0, R1, y0, y1, q, n=24, mat='dark'):
    """The flare under a drum: a cone with brackets."""
    seg = 96 if q == 0 else 36; m.add(spin([(R0, y0), (R0 + (R1 - R0) * .55, y0 + (y1 - y0) * .42), (R1, y1)], seg, .03 if q == 0 else 0), mat); n = n if q == 0 else n // 2
    br = prism([(R0 - .1, y0 - .35), (R0 + .16, y0 - .35), (R1 - .10, y1 - .26), (R1 - .10, y1), (R0 - .1, y1)], .14, .02 if q == 0 else 0, 1)
    for i in range(n): m.face((i + .5) / n * 360, 0).add(br, 'graphite', rot=(0, -90, 0))
def drum(m, R0, R1, y0, y1, q, bands=((.17, 4), (.74, 3)), pitch=.235, plates=24, rail=True, deck_w=.9, cap=.45):
    """A wide round body on a tower: flared foot, window bands between lips, belts of plates, a gallery on top."""
    g = m.rng; seg = 96 if q == 0 else 36; h = y1 - y0; f0 = min(1.1, (R1 - R0) * .85); underside(m, R0, R1, y0 - f0, y0, q, plates); ys = [y0]; fine = q == 0
    for t, rows in bands:
        a = y0 + h * t; b = a + rows * .150 + .05; m.add(spin([(R1, ys[-1]), (R1, a - .07), (R1 + .06, a - .05), (R1 + .06, a), (R1 - .16, a + .02)], seg, .012 if fine else 0), 'dark'); m.add(winband(R1 - .15, a + .02, b - .02, pitch, rows, seg), 'stk_win'); m.add(spin([(R1 - .16, b - .02), (R1 + .10, b), (R1 + .10, b + .05), (R1, b + .10)], seg, .012 if fine else 0), 'graphite'); ys.append(b + .10)
        if fine: [m.face((i + .5) / (plates * 2) * 360, R1 + .03, a).add(post(.05, b - a, .16, .008), 'gun') for i in range(plates * 2)]
    m.add(spin([(R1, ys[-1]), (R1, y1), (R1 - cap * .7, y1 + cap), (R0 - .2, y1 + cap)], seg, .035 if fine else 0), 'dark')
    lo, hi = ys[1], y0 + h * bands[-1][0] - .07 if len(bands) > 1 else y1     # the belt between two bands
    if hi - lo > .3:
        for i in range(plates):
            f = m.face((i + .5) / plates * 360, R1, (lo + hi) / 2); w = tau * R1 / plates * .90; k = g.random()
            if fine:
                if k < .84: f.add(slab(w, (hi - lo) * .84, .09, .018), 'graphite' if k < .7 else 'gun', (0, 0, .055))
                elif k < .93: f.vent(w * .8, (hi - lo) * .6, (0, 0, .02), n=7)
                else: f.add(slab(w * .5, (hi - lo) * .84, .16, .02), 'copper', (0, 0, .12))
            elif k < .8 and i % 2: f.add(slab(w * 1.9, (hi - lo) * .8, .09, .02), 'graphite', (0, 0, .055))
    if fine:
        for i in range(plates * 2): m.face((i + .25) / plates / 2 * 360, R1, y0 + .1).add(_head(.03), 'steel', R=LZ)
        for i in range(5): a = g.uniform(0, 360); m.add(spin([(R1 + .02, y0 - .02), (R1 + .10, y0), (R1 + .10, y1), (R1 + .02, y1 + .05)], 3, .01, (a, a + 24 / R1)), 'graphite')
    if rail: gallery(m, R1 - cap * .5 + .25, y1 + cap + .06, q, deck_w, lamps=max(5, int(R1 * 1.4)))
def member(m, k, a, R, H, q, w, y0=0.0):
    """One slot of a tower's fluting. w is the width of the slot in metres."""
    g = m.rng; f = m.face(a, R, y0); fine = q == 0; n = max(1, round(H / (1.0 if fine else 2.6)))
    if k == 'fin': f.add(post(.17, H, .62, .022 if fine else 0, n), 'graphite', (0, 0, .58)); (f.add(post(.30, H, .06, .012, n), 'dark', (0, 0, .30)) if fine else None)
    elif k == 'fin2': [f.add(post(.10, H, .40, .016 if fine else 0, n), 'graphite', (x, 0, .38)) for x in ((-w * .26, w * .26) if fine else (0,))]
    elif k == 'col':
        f.add(pole(.25, H, 14 if fine else 7, n), 'dark', (0, 0, .20))
        if fine: [f.add(spin([(.25, 0), (.31, .03), (.31, .15), (.25, .18)], 14, 0), 'gun', (0, y, .20)) for y in np.arange(.5, H - .2, 1.6)]
    elif k == 'pipes':
        for i, (x, r, mt) in enumerate(((-w * .28, .10, 'copper'), (-w * .02, .065, 'dark'), (w * .22, .12, 'dark'))):
            if fine or i != 1: f.add(pole(r, H, 10 if fine else 5, n), mt, (x, 0, .14))
        if fine: [f.add(block(w * .86, .07, .10, .01), 'gun', (0, y, .20)) for y in np.arange(.7, H, 2.0)]
    elif k == 'pan':
        y = 0
        while y < H - .05:
            h = min(H - y, g.uniform(1.1, 2.5) * (1 if fine else 1.6)); h = H - y if H - y - h < .5 else h; r = g.random(); mt = 'dark+' if r < .62 else 'graphite+' if r < .92 else 'gun'
            if fine and r > .86 and h > .6: f.vent(w * .62, h * .55, (0, y + h / 2, .03), n=int(h * 5))
            else: f.add(slab(w * .80, h - .05, .10, .016), mt, (0, y + h / 2, .09 + .05 * g.random()))
            if fine and g.random() < .5: f.add(slab(w * .5, h * .4, .06, .012), 'graphite', (g.uniform(-.1, .1), y + h * g.uniform(.35, .65), .19))
            y += h
        if fine: [f.add(post(.045, H, .12, 0, n), 'gun', (x * w * .47, 0, .12)) for x in (-1, 1)]
    elif k == 'strip':                                     # one column of cells between two thin fins
        f.add(winq(.16, H, 1, max(1, round(H / .215))), 'stk_win', (0, 0, .03)); [f.add(post(.055, H, .20, .01 if fine else 0, n), 'graphite', (x * .125, 0, .17)) for x in (-1, 1)]
        if fine: f.add(slab(w * .28, H - .1, .08, .012), 'dark+', (-w * .34, H / 2, .07)); f.add(pole(.05, H, 7, n), 'copper' if g.random() < .5 else 'dark', (w * .33, 0, .08))
    elif k == 'win':                                       # patches of small windows, floor above floor
        W = w * .84; c = max(2, round(W / .185)); y = .25; f.add(slab(w * .98, H, .05, .0005), 'dark+', (0, H / 2, 0))
        while y < H - .9:
            r = int(g.integers(2, 8)); h = r * .155
            if y + h > H - .2: break
            if g.random() < .74: f.add(winq(W, h, c, r, int(g.integers(40))), 'stk_win', (0, y, .035)); (f.add(slab(w * .95, .06, .12, .01), 'gun', (0, y - .05, .12)) if fine else None)
            y += h + g.uniform(.25, 1.1)
        [f.add(post(.06, H, .16, .01 if fine else 0, n), 'graphite', (x * w * .47, 0, .15)) for x in (-1, 1)]
def flute(m, R, H, pattern, q, hoops=(.15, 2.75, 5.45), core=True, y0=0.0, a0=0.0, arc=360.0):
    """The shaft of a tower: a dark core, upright members all round, and thin hoops that hold them."""
    n = len(pattern); w = R * math.radians(arc) / n; seg = max(3, int((96 if q == 0 else 36) * arc / 360)); ar = (a0, a0 + arc)
    if core: m.add(spin([(R, y0), (R, y0 + H)], seg, 0, ar, cuts=max(1, round(H / (1 if q == 0 else 2.6)))), 'dark+')
    for i, k in enumerate(pattern): member(m, k, a0 + (i + .5) * arc / n, R, H, q, w, y0)
    for y in hoops: m.add(hoopv(R + .66, y0 + y, .13, .10, seg, .014 if q == 0 else 0, ar), 'gun'); (m.add(hoopv(R + .60, y0 + y - .035, .20, .30, seg, 0, ar), 'dark') if q == 0 else None)
def cage(m, R, Rc, H, n, q, pat):
    """An open frame of columns round a slimmer core: light falls through it."""
    flute(m, Rc, H, pat, q, hoops=()); g = m.rng; seg = 96 if q == 0 else 36; k = max(2, int(H / (1.0 if q == 0 else 2.6)))
    for i in range(n):
        f = m.face((i + .5) / n * 360, R)
        if q == 0: f.add(post(.36, H, .09, .02, k), 'graphite', (0, 0, .22)); f.add(post(.12, H, .30, 0, k), 'dark', (0, 0, .15)); f.add(post(.30, H, .06, 0, k), 'graphite', (0, 0, -.12))
        else: f.add(post(.34, H, .36, 0, k), 'graphite', (0, 0, .2))
    for y in (.12, H / 2 + .12):
        m.add(spin([(R - .30, y), (R + .16, y), (R + .16, y + .34), (R - .30, y + .34)], seg, .025 if q == 0 else 0, closed=True), 'graphite'); m.add(spin([(R - .05, y + .36), (Rc + .3, y + .36)], seg, 0), 'dark'); m.add(spin([(Rc + .3, y + .30), (R - .05, y + .30)], seg, 0), 'dark'); nl = max(5, int(R * 1.1))
        for i in range(nl): m.face((i + .4) / nl * 360, R + .17, y + .17).add(block(.22, .07, .012), 'stk_lamp')
    for i in range(n):        # braces in some bays
        if g.random() < .36: y = g.choice([.46, H / 2 + .46]); a, b = (i + .5) / n * tau, (i + 1.5) / n * tau; s = int(g.integers(2)); p = lambda t, h: (math.sin(t) * R, h, math.cos(t) * R); m.add(strut(p(a, y + (H / 2 - .4) * s), p(b, y + (H / 2 - .4) * (1 - s)), .09, .16), 'dark')

# ---------------------------------------------------------------- the pieces
BIG = 6.6                                                  # radius of a great tower's shaft; its fins reach .6 further
PAT_A = ['fin', 'pan', 'win', 'fin2', 'pan', 'pipes', 'fin', 'strip', 'pan', 'col', 'pan', 'fin2', 'fin', 'win', 'pan', 'fin2', 'pipes', 'pan', 'fin', 'pan', 'strip', 'fin2', 'win', 'pan', 'fin', 'pan', 'pipes', 'fin2', 'pan', 'win', 'fin', 'col', 'pan', 'fin2', 'strip', 'pan']
PAT_B = ['fin', 'win', 'win', 'fin2', 'pan', 'strip', 'fin', 'pan', 'col', 'fin2', 'pan', 'win', 'fin', 'win', 'win', 'fin2', 'pipes', 'pan', 'fin', 'strip', 'pan', 'fin2', 'pan', 'pan', 'fin', 'pipes', 'win', 'fin2', 'win', 'strip', 'fin', 'pan', 'pan', 'fin2', 'col', 'win']
MED = 2.05; PAT_M = ['fin2', 'strip', 'pan', 'fin2', 'win', 'pan', 'fin2', 'pipes', 'strip', 'fin2', 'pan', 'win', 'fin2', 'strip', 'pan', 'fin2', 'win', 'pipes']
def great(m, q):
    """The great towers, in lengths of eight metres."""
    t = f'_{q}'
    m.piece('great_shaft_a' + t, 8); flute(m, BIG, 8, PAT_A, q)
    m.piece('great_shaft_b' + t, 8); flute(m, BIG, 8, PAT_B, q, hoops=(1.1, 4.2, 6.9))
    m.piece('great_drum' + t, 8); flute(m, BIG, 1.6, PAT_A, q, hoops=()); flute(m, BIG, 2.4, PAT_A, q, hoops=(1.9,), y0=5.6); drum(m, BIG + .3, 8.75, 2.35, 5.15, q)
    m.piece('great_step' + t, 8); [flute(m, BIG, h, PAT_B, q, hoops=(), y0=y) for y, h in ((0, .6), (3.05, .55), (6.8, 1.2))]; drum(m, BIG + .3, 7.95, 1.35, 2.75, q, bands=((.26, 3),), rail=False, cap=.3); drum(m, BIG + .4, 9.3, 4.55, 6.35, q, bands=((.22, 4),), plates=28)
    m.piece('great_cage' + t, 8); cage(m, BIG + .35, 4.5, 8, 18, q, PAT_M + PAT_M[:8])
def medium(m, q):
    t = f'_{q}'; m.piece('mid_shaft' + t, 8); flute(m, MED, 8, PAT_M, q, hoops=(.4, 3.1, 5.8))
    m.piece('mid_drum' + t, 8); flute(m, MED, 1.7, PAT_M, q, hoops=(.4,)); flute(m, MED, 3.0, PAT_M, q, hoops=(2.3,), y0=5.0); drum(m, MED + .35, 3.25, 2.6, 4.7, q, bands=((.15, 3), (.70, 2)), pitch=.21, plates=12, deck_w=.75, cap=.3)
    m.piece('mid_cage' + t, 8); cage(m, MED + .35, 1.15, 8, 9, q, ['pan', 'strip', 'fin2', 'pipes', 'pan', 'strip', 'fin2'])
    m.piece('mid_racks' + t, 8); racks(m, MED, 8, 9, q)
    m.piece('slim' + t, 8); k = 8 if q == 0 else 3; m.add(pole(.34, 8, 18 if q == 0 else 9, k), 'dark')
    for i in range(7): a = i / 7 * tau; r = (.17, .11, .21, .09, .15, .12, .19)[i]; m.add(pole(r, 8, 9 if q == 0 else 5, k), ('dark', 'copper', 'graphite', 'gun', 'dark', 'brass', 'graphite')[i], (math.sin(a) * (.36 + r), 0, math.cos(a) * (.36 + r)))
    for y in (.6, 2.6, 4.6, 6.6): m.add(hoopv(.82, y, .16, .48, 24 if q == 0 else 12, .015 if q == 0 else 0), 'graphite'); m.face(y * 77, .825, y + .08).add(block(.12, .07, .012), 'stk_lamp')
def racks(m, R, H, n, q):
    """A library length: tall glass between posts, and behind it shelf over shelf of lit volumes."""
    fine = q == 0; Rg = R + .12; w = 2 * Rg * math.sin(math.pi / n); ra = Rg * math.cos(math.pi / n); g = m.rng; m.add(spin([(R - .4, 0), (R - .4, H)], 24, 0), 'dark')
    for y0, h in ((.55, 3.0), (4.55, 3.0)):
        for i in range(n):
            f = m.face((i + .5) / n * 360, ra, y0)
            if g.random() < .16:
                f.add(slab(w * .96, h, .1, .02), 'dark+', (0, h / 2, 0))
                if fine: [f.add(slab(w * .7, h * .28, .06, .014), 'graphite', (0, h * (.2 + .3 * j), .05)) for j in range(3)]
                continue
            f.add(rackq(w * .92, h, 8, g.uniform(0, 40)), 'stk_rack')
            for x in (-1, 1): f.add(post(.045, h, .10, .008 if fine else 0, 3), 'gun', (x * w * .46, 0, .05))
            if fine: f.add(post(.022, h, .05, 0, 3), 'gun', (0, 0, .03)); [f.add(block(w * .92, .030, .045), 'gun', (0, h * j / 2, .02)) for j in (0, 1, 2)]
        for y, hh in ((y0 - .30, .30), (y0 + h, .30)): m.add(spin([(R - .3, y), (Rg + .16, y), (Rg + .16, y + hh), (R - .3, y + hh)], 48 if fine else 18, .02 if fine else 0), 'graphite')
    for i in range(n):
        f = m.face(i / n * 360, Rg, 0); f.add(post(.16, H, .22, .02 if fine else 0, 8 if fine else 3), 'graphite', (0, 0, .13))
        if fine: f.add(pole(.035, H, 7, 8), 'copper', (.12, 0, .06))
    for y in (0.0, 4.0): m.add(hoopv(Rg + .30, y, .22, .34, 48 if fine else 18, .02 if fine else 0), 'dark'); [m.face((i + .5) / 4 * 360 + y * 11, Rg + .305, y + .11).add(block(.16, .06, .012), 'stk_lamp') for i in range(4)]

# ---------------------------------------------------------------- the outside of a path: walls of the canyon at the height where Noah walks
LO, HI = -3.3, 5.7                                          # a path's box, as seen from the hollows
def bulge(m, name, q, R=7.6, gate=False):
    """Where a great tower takes a path through itself its side swells out of the wall. x along the wall, z out of it, y as in the ship. The tower's middle lies 6 m behind the wall."""
    m.piece(f'{name}_{q}', None, (0, 0, 6.0)); fine = q == 0; A = 40.0; seg = 28 if fine else 10; ar = (-A, A); g = m.rng; pat = ['fin2', 'win', 'pan', 'strip', 'fin', 'pan', 'win', 'fin2', 'pipes', 'pan'] if not gate else ['fin2', 'win', 'fin', 'pan', 'pan', 'fin', 'strip', 'fin2']; n = len(pat); w = R * math.radians(2 * A) / n; bv = lambda b: b if fine else 0; ag = math.degrees(math.asin(1.62 / R))
    for i, k in enumerate(pat):
        a = -A + (i + .5) * 2 * A / n
        for y0, y1 in (((LO, -.62), (3.15, HI)) if gate and abs(a) < ag + 3 else ((LO, HI),)): member(m, k, a, R, y1 - y0, q, w, y0)
    for y0, y1, a0, a1 in (((LO, -.45, -A, A), (3.0, HI, -A, A), (-.45, 3.0, -A, -ag), (-.45, 3.0, ag, A)) if gate else ((LO, HI, -A, A),)): m.add(spin([(R, y0), (R, y1)], max(3, int(seg * (a1 - a0) / 2 / A)), 0, (a0, a1), cuts=9 if fine else 3), 'dark+')
    for y, rows in ((4.05, 4),) if gate else ((3.30, 4), (-1.80, 3)):         # a band of windows held by two heavy hoops
        b = y + rows * .165; m.add(spin([(R + .3, y - .42), (R + .86, y - .26), (R + .86, y - .02), (R + .70, y)], seg, bv(.02), ar), 'graphite'); m.add(winband(R + .71, y, b, .225, rows, seg, ar), 'stk_win'); m.add(spin([(R + .70, b), (R + .92, b + .02), (R + .92, b + .24), (R + .3, b + .46)], seg, bv(.02), ar), 'graphite')
        if fine: [m.face(a, R + .84, y).add(post(.05, b - y, .14, .008), 'gun') for a in np.linspace(-A + 1, A - 1, 21)]
    for y in ((LO + .05, 5.25) if gate else (LO + .05, .75, 5.25)): m.add(hoopv(R + .72, y, .20, .30, seg, bv(.02), ar), 'gun')
    if not gate: [m.face(a, R + .74, .85).add(block(.24, .07, .012), 'stk_lamp') for a in (-23, 6, 25)]
    else:                                                   # the mouth: a deep square-shouldered frame in the round wall
        zf = R + .95; O = [(-1.66, -.62), (1.66, -.62), (1.66, 2.34), (1.14, 2.98), (-1.14, 2.98), (-1.66, 2.34)]; I = [(-1.24, -.14), (1.24, -.14), (1.24, 2.06), (.80, 2.58), (-.80, 2.58), (-1.24, 2.06)]; M_ = Frame(m)
        for a, b, c, d in zip(O, O[1:] + O[:1], I, I[1:] + I[:1]): M_.add(prism([a, b, d, c], 1.3, bv(.03), 2), 'graphite', (0, 0, zf - .65))
        for s in (-1, 1): M_.panel(.28, 1.5, (s * 1.45, .95, zf), mat='gun', c=.04, t=.02); M_.add(block(.09, .9, .012), 'stk_lamp', (s * 1.45, .95, zf + .026))
        M_.panel(1.5, .24, (0, 2.78, zf), mat='gun', c=.04, t=.02)
def casing(m, name, q, kind=0, L=10.0):
    """Ten metres of the outside of a path: frames, a duct, pipes, plates, narrow windows, a girder above and below. x along the wall, z out of it, y as in the ship."""
    m.piece(f'{name}_{q}'); fine = q == 0; g = m.rng; bv = lambda b: b if fine else 0
    nx, ny = (10, 9) if fine else (4, 4); X_, Y_ = np.meshgrid(np.linspace(-L / 2, L / 2, nx + 1), np.linspace(LO, HI, ny + 1)); V = np.stack([X_.ravel(), Y_.ravel(), np.zeros(X_.size)], 1); k = nx + 1; m.add(Piece(V, [t for j in range(ny) for i in range(nx) for t in ((j * k + i, j * k + i + 1, (j + 1) * k + i + 1), (j * k + i, (j + 1) * k + i + 1, (j + 1) * k + i))], np.tile([0, 0, 1.], (len(V), 1))), 'dark+')
    P = [(LO + .1, .30), (LO + .9, .62), (-.6, .84), (2.6, .84), (4.7, .62), (HI - .1, .30)]
    for x in np.arange(-L / 2, L / 2 - .1, 2.5):            # frames, like the ribs of a hull
        for (y0, z0), (y1, z1) in zip(P, P[1:]): m.add(strut((x, y0, z0 - .20), (x, y1, z1 - .20), .24, .40, (0, 0, 1), bv(.03)), 'graphite'); (m.add(strut((x, y0, z0 + .02), (x, y1, z1 + .02), .36, .05, (0, 0, 1), .012), 'dark') if fine else None)
        if fine: [m.add(_head(.030), 'steel', (x + s * .13, y, np.interp(y, [p[0] for p in P], [p[1] for p in P]) + .045), R=LZ) for s in (-1, 1) for y in np.arange(LO + .5, HI - .3, .62)]
    for y, h, d in ((LO, .55, .52), (HI - .55, .55, .55)): m.add(prism([(0, 0), (d * .7, 0), (d, .14), (d, h - .10), (d * .8, h), (0, h)], L, bv(.03), 1), 'graphite', (0, y, 0), rot=(0, 90, 0), scale=(-1, 1, 1))
    for i in range(5): m.add(block(.30, .07, .012), 'stk_lamp', (-L / 2 + 1 + i * 2, LO + .30, .528))
    runs = [(3.72, .30, 'dark', .42), (3.18, .10, 'copper', .52), (2.96, .06, 'gun', .52), (-1.55, .17, 'dark', .46), (-1.98, .085, 'copper', .50), (-2.22, .05, 'gun', .50)] if kind == 0 else [(4.25, .16, 'copper', .48), (3.80, .16, 'dark', .48), (3.45, .06, 'gun', .50), (-.95, .09, 'copper', .50), (-1.80, .34, 'dark', .40)]
    for y, r, mt, z in runs:                                # what runs along it
        m.add(pole(r, L, 14 if fine and r > .1 else 8 if fine else 6, 10 if fine else 4), mt, (-L / 2, y, z), R=look((1, 0, 0)))
        if fine: [m.add(spin([(r, -.05), (r * 1.22 + .01, -.05), (r * 1.22 + .01, .05), (r, .05)], 14, .008), 'gun', (x, y, z), R=look((1, 0, 0))) for x in np.arange(-L / 2 + .6 + g.uniform(0, .5), L / 2, 1.25 if r < .12 else 2.5)]
        if fine: [m.add(spin([(r, -.018), (r + .034, -.018), (r + .034, .018), (r, .018)], 12, 0), 'gun', (x + sd * .137, y, z), R=look((1, 0, 0))) for x in np.arange(-L / 2, L / 2 - .1, 2.5) for sd in (-1, 1) if x + sd > -L / 2]          # a flange on each side of every frame it goes through
    for b in range(4):                                      # what fills the bays
        c = -L / 2 + 1.25 + 2.5 * b; w = 2.14; r = (b * 2 + kind * 3) % 5; f = Frame(m, (c, .5, .10))
        if r in (0, 3):
            f.add(winq(w, .555, 10, 4, int(g.integers(40))), 'stk_win', (0, .05, .06)); [f.add(slab(w + .1, .11, .20, .02), 'gun', (0, y, .22)) for y in (-.02, .675)]; f.add(slab(w, .66, .10, .02), 'dark', (0, -.50, .10)); f.add(slab(w, .9, .12, .02), 'graphite', (0, 1.27, .12))
            if fine: f.vent(w * .5, .4, (.2, 1.27, .125), n=8)
        elif r == 1:
            for j, (px, pw) in enumerate(((-.56, .98), (.54, 1.02))):
                f.add(slab(pw, 1.65, .16, .025), 'graphite' if j else 'gun', (px, .20, .16))
                if fine: f.add(slab(pw * .7, .6, .06, .014), 'dark', (px, .52, .21)); f.vent(pw * .6, .36, (px, -.28, .165), n=7); [f.add(_head(.022), 'steel', (px + s * pw * .42, y, .16), R=LZ) for s in (-1, 1) for y in (-.52, .92)]
            f.add(winq(w, .185, 11, 1, int(g.integers(40))), 'stk_win', (0, 1.30, .05)); f.add(slab(w, .09, .16, .01), 'gun', (0, 1.23, .15))
        elif r == 2:
            f.add(slab(w, 2.4, .08, .02), 'dark', (0, 0, .06))
            for j in range(5):
                f.add(pole(.075, 2.5, 8 if fine else 5, 3), 'copper' if j in (1, 3) else 'dark', (-.8 + j * .4, -1.25, .17))
                if fine: f.add(spin([(.075, 0), (.12, .02), (.12, .12), (.075, .14)], 10, 0), 'brass', (-.8 + j * .4, -.2 + .13 * (j % 3), .17))
            [f.add(block(w, .10, .20, bv(.015)), 'gun', (0, y, .16)) for y in (.8, -.8)]
            for y in (1.27, -1.27): f.add(block(w + .22, .30, .30, bv(.03)), 'graphite', (0, y, .17)); [f.add(spin([(.075, 0), (.125, 0), (.125, .05), (.075, .05)], 10, 0), 'gun', (-.8 + j * .4, y - .15 * np.sign(y) - (.05 if y > 0 else 0), .17)) for j in range(5)] if fine else None          # every pipe comes out of one box and goes into another
        else:
            R_ = .52; f.add(spin([(R_ * .7, -w / 2), (R_, -w / 2 + .2), (R_, w / 2 - .2), (R_ * .7, w / 2)], 24 if fine else 10, bv(.02)), 'dark', (0, .10, .10), rot=(0, 0, 90)); [f.add(spin([(R_, -.05), (R_ + .05, -.05), (R_ + .05, .05), (R_, .05)], 24 if fine else 10, 0), 'gun', (x, .10, .10), rot=(0, 0, 90)) for x in (-.6, 0, .6)]; f.add(winq(w, .37, 10, 3, int(g.integers(40))), 'stk_win', (0, 1.02, .05)); f.add(slab(w, .09, .18, .01), 'gun', (0, .95, .16))
        if g.random() < .75: m.add(slab(1.5, .5, .10, .02), 'graphite', (c + g.uniform(-.3, .3), 4.75, .22))
        if kind == 0: m.add(slab(w, .42, .10, .02), 'graphite', (c, -1.08, .20))
def bulkhead(m, name, q, W=7.0, H=8.0, lamps=1):
    """A square of the wall that closes the hollows towards the bow and the stern: deep ribs, a run of windows, ducts. x across, z out of it, y 0 to 8."""
    m.piece(f'{name}_{q}', H); fine = q == 0; g = m.rng; bv = lambda b: b if fine else 0; nx, ny = (8, 8) if fine else (3, 3); X_, Y_ = np.meshgrid(np.linspace(-W / 2, W / 2, nx + 1), np.linspace(0, H, ny + 1)); V = np.stack([X_.ravel(), Y_.ravel(), np.zeros(X_.size)], 1); k = nx + 1; m.add(Piece(V, [t for j in range(ny) for i in range(nx) for t in ((j * k + i, j * k + i + 1, (j + 1) * k + i + 1), (j * k + i, (j + 1) * k + i + 1, (j + 1) * k + i))], np.tile([0, 0, 1.], (len(V), 1))), 'dark+')
    kx = W / 7
    for x, w in ((-W / 2 + .3, .5), (-1.15 * kx, .30), (1.15 * kx, .30), (W / 2 - .3, .5)): m.add(post(w, H, .8, bv(.03), 8 if fine else 3), 'graphite', (x, 0, .8 if w > .4 else .55)); (m.add(post(w * 1.4, H, .06, .012, 8), 'dark', (x, 0, .5)) if fine else None)
    for y in (.1, 4.1): m.add(slab(W, .42, .7, .03), 'graphite', (0, y + .2, .66)); m.add(slab(W, .10, .2, .02), 'gun', (0, y + .48, .74)); (m.add(block(.26, .07, .012), 'stk_lamp', (float(np.random.default_rng(len(name) + int(y)).uniform(-2.6, 2.6)), y + .2, .668)) if y < 4 else None)
    for y0 in (0, 4):
        for x, w in ((-2.05 * kx, 1.4 * kx), (0, 1.9 * kx), (2.05 * kx, 1.4 * kx)):
            r = g.random(); f = Frame(m, (x, y0 + .8, .06))
            if r < .45: n = int(g.integers(2, 5)); f.add(winq(w, n * .2, round(w / .25), n, int(g.integers(40))), 'stk_win', (0, .5 + g.uniform(0, 1), .02)); f.add(slab(w, .5, .12, .02), 'graphite', (0, .1, .10)); f.add(slab(w, .6, .12, .02), 'dark', (0, 2.6, .10))
            elif r < .75: [f.add(pole(.10, 3.3, 9 if fine else 5, 3), 'copper' if j == 1 else 'dark', (-w * .3 + j * w * .3, -.2, .14)) for j in range(3)]
            else: f.add(slab(w, 1.4, .18, .025), 'graphite', (0, .8, .16)); f.add(slab(w, 1.0, .12, .02), 'gun', (0, 2.2, .12)); (f.vent(w * .6, .5, (0, .9, .17), n=8) if fine else None)

def yard(m, name, q, W=15.0, D=10.8):
    """The floor of the open well before a hull crossing: plates, ducts and boxes, seen from above. x across, z along the ship, top at about y = 0."""
    m.piece(f'{name}_{q}'); fine = q == 0; g = m.rng; m.add(block(W, .1, D), 'dark', (0, -.6, 0))
    for i in range(6):
        for j in range(4): m.add(block(W / 6 - .06, g.uniform(.2, .55), D / 4 - .06, .03 if fine else 0), g.choice(['graphite', 'dark', 'gun'], p=[.5, .35, .15]), (-W / 2 + (i + .5) * W / 6, -.45, -D / 2 + (j + .5) * D / 4))
    for x, r, mt in ((-5.2, .32, 'dark'), (-4.3, .16, 'copper'), (-.8, .42, 'graphite'), (1.6, .14, 'copper'), (4.9, .28, 'dark')): m.add(pole(r, D, 12 if fine else 7, 4), mt, (x, .05 + r, -D / 2), R=look((0, 0, 1))); [m.add(spin([(r, -.06), (r + .05, -.05), (r + .05, .05), (r, .06)], 14, .01), 'gun', (x, .05 + r, z), R=look((0, 0, 1))) for z in np.arange(-D / 2 + .9, D / 2, 1.9)] if fine else None
    for x, z, h in ((-2.6, -2.2, 1.0), (3.2, 1.4, .8), (6.3, -3.0, 1.3), (-6.4, 2.6, .9)): m.add(block(1.5, h, 1.9, .05 if fine else 0), 'graphite', (x, h / 2 - .2, z)); m.add(winq(1.2, .32, 6, 2, int(g.integers(30))), 'stk_win', (x, h * .3, z - .955), rot=(0, 180, 0))

# ---------------------------------------------------------------- slender bridges from tower to tower
def gantry(m, name, L, q, w=1.1, d=.95):
    """A walkway nobody walks: x along it from 0 to L, deck at y = 0."""
    m.piece(f'{name}_{q}'); fine = q == 0; n = max(3, round(L / 1.35)); s = L / n; m.add(block(L, .07, w), 'graphite', (L / 2, -.035, 0)); H = 1.02
    for z in (-w / 2, w / 2):
        e = 1 if z > 0 else -1; m.add(block(L, .20, .06, .012 if fine else 0), 'gun', (L / 2, -.10, z)); m.add(block(L, .11, .10, .015 if fine else 0), 'graphite', (L / 2, -d, z * .8))
        for i in range(n): a, b = ((i * s, -.16, z), ((i + 1) * s, -d + .03, z * .8)) if i % 2 else ((i * s, -d + .03, z * .8), ((i + 1) * s, -.16, z)); m.add(strut(a, b, .07, .09), 'graphite'); m.add(strut((i * s, -.16, z), (i * s, -d, z * .8), .06, .07), 'dark')
        for i in range(n + 1): m.add(block(.045, H, .045), 'gun', (min(max(i * s, .03), L - .03), H / 2, z + e * .01))
        for h, r in ((H, .030), (H * .55, .015), (H * .25, .012)): (m.add(rod((0, h, z + e * .01), (L, h, z + e * .01), r, 6 if fine else 4), 'copper' if h > .9 else 'gun') if fine or h > .4 else None)
        for i in range(0, n, 2): m.add(block(.20, .07, .05), 'stk_lamp', ((i + .5) * s, .045, z * .93))
    for i in range(n + 1): m.add(block(.07, .08, w * .8), 'dark', (min(i * s, L - .04), -d, 0))
def seed_hull(m, name, q):
    """The closed hull that swells into the aft port hollow. Smooth, without a seam, and nobody says what it is. Its middle lies at (-31, 1, 80.2) in the ship."""
    m.piece(f'{name}_{q}'); nu, nv = (132, 96) if q == 0 else (60, 40); V = []; pw = lambda v, e: abs(v) ** e * (1 if v > 0 else -1)
    for i in range(nu + 1):
        z = -math.cos(i / nu * math.pi); k = max(0., 1 - abs(z) ** 6) ** (1 / 3.6)
        for j in range(nv): t = j / nv * tau; V.append((18 * pw(math.cos(t), .94) * k, 12 * pw(math.sin(t), .94) * k, z * 14.3))
    p = Piece(V, [t for i in range(nu) for j in range(nv) for t in ((i * nv + j, i * nv + (j + 1) % nv, (i + 1) * nv + (j + 1) % nv), (i * nv + j, (i + 1) * nv + (j + 1) % nv, (i + 1) * nv + j))]); p = Piece(p.V, p.T[:, ::-1]) if (p.N * p.V).sum(1).mean() < 0 else p; T = p.T[(p.V[p.T][:, :, 0] > 6.5).any(1)]; k = np.unique(T); at = np.zeros(len(p.V), int); at[k] = np.arange(len(k)); p = Piece(p.V[k], at[T], p.N[k]); m.add(p, 'stk_shell')          # only the side that shows: the rest would stand in the rooms behind it

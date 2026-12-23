"""
What grows on the living world. No trees: sails that stand across the wind, fronds that lean, shelves, bells, shells, and the short hair of the ground.
    python3 art/land_life.py [name ...] [--look out.jpg]
Vertex colour: red how far it gives to the wind (0 at the root), green its own beat, blue how thin it is (1 lets light through), alpha shade.
"""
import numpy as np, os, sys, struct, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', 'assets', 'models', 'land'); tau = math.tau
class M:
    """A mesh being gathered: points, normals, uv, colours, triangles."""
    def __init__(s): s.V, s.N, s.U, s.C, s.T, s.n = [], [], [], [], [], 0
    def add(s, V, T, U=None, C=None, N=None):
        V = np.asarray(V, np.float32).reshape(-1, 3); T = np.asarray(T, np.int64).reshape(-1, 3); n = len(V)
        if N is None: f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); N = np.zeros_like(V); [np.add.at(N, T[:, k], f) for k in range(3)]
        N = N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-12); s.V.append(V); s.N.append(np.asarray(N, np.float32)); s.U.append(np.zeros((n, 2), np.float32) if U is None else np.asarray(U, np.float32).reshape(-1, 2)); s.C.append(np.tile([0, .5, 0, 1.], (n, 1)) if C is None else np.asarray(C, float).reshape(-1, 4)); s.T.append(T + s.n); s.n += n
    def done(s): return np.vstack(s.V), np.vstack(s.N), np.vstack(s.U), np.clip(np.vstack(s.C), 0, 1), np.vstack(s.T).astype(np.uint32)
    def take(s, o, R=np.eye(3), at=(0, 0, 0), k=1., phase=None):
        V, N, U, C, T = o; C = C.copy(); C[:, 1] = C[:, 1] if phase is None else phase; s.V.append((V * k @ np.asarray(R).T + at).astype(np.float32)); s.N.append((N @ np.asarray(R).T).astype(np.float32)); s.U.append(U); s.C.append(C); s.T.append(T.astype(np.int64) + s.n); s.n += len(V)
def rot(ax, a):
    c, s = math.cos(a), math.sin(a); return np.array({'x': [[1, 0, 0], [0, c, -s], [0, s, c]], 'y': [[c, 0, s], [0, 1, 0], [-s, 0, c]], 'z': [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[ax])
def gridT(a, b, wrap=False): i, j = np.meshgrid(np.arange(a - 1), np.arange(b if wrap else b - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); q = (j + 1) % b; A, B, C_, D = i * b + j, i * b + q, (i + 1) * b + q, (i + 1) * b + j; return np.vstack([np.stack([A, B, C_], 1), np.stack([A, C_, D], 1)])
def frames(P):
    d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9; n = np.zeros_like(P); u = np.array([0, 0, 1.]) if abs(d[0][2]) < .9 else np.array([1., 0, 0]); n[0] = u - d[0] * (u @ d[0]); n[0] /= np.linalg.norm(n[0])
    for i in range(1, len(P)): v = n[i - 1] - d[i] * (n[i - 1] @ d[i]); n[i] = v / (np.linalg.norm(v) + 1e-9)
    return d, n, np.cross(d, n)
def tube(m, P, r, k=6, C=None, cap=True, u0=0.):
    P = np.asarray(P, float); n = len(P); r = np.broadcast_to(r, (n,)); d, a, b = frames(P); t = np.arange(k) / k * tau; V = P[:, None] + r[:, None, None] * (np.cos(t)[None, :, None] * a[:, None] + np.sin(t)[None, :, None] * b[:, None]); N = np.cos(t)[None, :, None] * a[:, None] + np.sin(t)[None, :, None] * b[:, None]; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; U = np.stack(np.broadcast_arrays((np.arange(k) / k)[None], (L + u0)[:, None]), -1); c = np.repeat(np.asarray(C, float)[:, None], k, 1) if C is not None else None; T = gridT(n, k, True); W = V.reshape(-1, 3); f = np.cross(W[T[0, 1]] - W[T[0, 0]], W[T[0, 2]] - W[T[0, 0]]); T = T if f @ N.reshape(-1, 3)[T[0, 0]] > 0 else T[:, ::-1]; m.add(V, T, U, c, N.reshape(-1, 3))
def smooth(P, n): P = np.asarray(P, float); t = np.linspace(0, len(P) - 1, n); i = np.clip(t.astype(int), 0, len(P) - 2); f = (t - i)[:, None]; g = lambda k: P[np.clip(k, 0, len(P) - 1)]; a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2); return .5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f ** 2 + (3 * b - a - 3 * c + d) * f ** 3)
def glb(path, parts):
    buf = bytearray(); views, acc, meshes, nodes = [], [], [], []
    def put(a, target, ct, ty, norm=False, mm=False):
        while len(buf) % 4: buf.append(0)
        views.append({'buffer': 0, 'byteOffset': len(buf), 'byteLength': a.nbytes, 'target': target}); buf.extend(a.tobytes()); d = {'bufferView': len(views) - 1, 'componentType': ct, 'count': len(a), 'type': ty}
        if norm: d['normalized'] = True
        if mm: d['min'], d['max'] = a.min(0).tolist(), a.max(0).tolist()
        acc.append(d); return len(acc) - 1
    for name, o in parts.items():
        V, N, U, C, T = o.done() if isinstance(o, M) else o; i = put(T.ravel().astype(np.uint32), 34963, 5125, 'SCALAR'); meshes.append({'name': name, 'primitives': [{'attributes': {'POSITION': put(V.astype(np.float32), 34962, 5126, 'VEC3', mm=True), 'NORMAL': put(N.astype(np.float32), 34962, 5126, 'VEC3'), 'TEXCOORD_0': put(U.astype(np.float32), 34962, 5126, 'VEC2'), 'COLOR_0': put((C * 255 + .5).astype(np.uint8), 34962, 5121, 'VEC4', True)}, 'indices': i}]}); nodes.append({'name': name, 'mesh': len(meshes) - 1})
    js = json.dumps({'asset': {'version': '2.0', 'generator': 'ascension land'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}], 'nodes': nodes, 'meshes': meshes, 'accessors': acc, 'bufferViews': views, 'buffers': [{'byteLength': len(buf)}]}, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
    while len(buf) % 4: buf.append(0)
    os.makedirs(os.path.dirname(path), exist_ok=True); open(path, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(buf)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(buf), 0x004E4942) + bytes(buf)); print(f'  {os.path.basename(path)}: ' + ', '.join(f'{k} {len((v.done() if isinstance(v, M) else v)[4])}' for k, v in parts.items()), round(os.path.getsize(path) / 1e6, 2), 'MB')

# ---------------------------------------------------------------- sails: living fans that stand across the wind
def sail(seed, rays=11, wide=1.0, per=7, nr=36, tilt=0.):
    """One tall and about one wide, foot at the origin, facing +z: stiff rays from one foot, a thin web slung between them, the rays' tips standing clear of it.
    UV: across (0..1), out from the foot (0..1). The net of veins comes from a picture."""
    g = np.random.default_rng(seed); m = M(); beat = g.random(); ph = g.uniform(0, tau, 8); ta = np.linspace(-1, 1, rays) + np.r_[0, g.uniform(-.25, .25, rays - 2), 0] / rays; nt = (rays - 1) * per + 1; th = np.interp(np.arange(nt) / per, np.arange(rays), ta); k = (np.arange(nt) % per) / per; dip = 4 * k * (1 - k); spread = math.radians(66) * wide
    Rr = lambda t: (.93 - .36 * np.abs(t) ** 2.2 + .05 * np.sin(t * 3 + ph[0]) + .035 * np.sin(t * 8 + ph[1])) * (1 + .16 * tilt * t)
    def at(t, r):
        a = t * spread * (.55 + .45 * r ** .7) + tilt * .25 * r; d = r * Rr(t); x = np.sin(a) * d; y = np.cos(a * .92) * d + .015; z = .24 * np.sin(a) ** 2 * d - .20 * d ** 2.2 + .05 * np.sin(r * 4.2 + ph[2] + t * 1.5) * r + .022 * np.sin(t * 7 + ph[3]) * r; return np.stack([x, y, z], -1)
    rho = np.linspace(0, 1, nr) ** .9; T_, R_ = np.meshgrid(th, .05 + rho * .95, indexing='xy'); D = np.broadcast_to(dip[None], R_.shape); Re = R_ * (1 - (.115 + .05 * np.sin(np.arange(nt) // per * 2.1 + ph[4]))[None] * D * R_ ** 3); V = at(T_, Re); V[..., 2] -= .035 * D * R_ ** 1.2 * (1 + .6 * np.sin(np.arange(nt) // per * 1.7 + ph[5]))[None]; V[..., 2] += .012 * np.sin(R_ * 23 + ph[6]) * D * R_
    C = np.stack([R_ ** 1.7, np.full_like(R_, beat), .30 + .70 * np.clip(R_ * 1.3, 0, 1), .50 + .50 * R_], -1); m.add(V, gridT(nr, nt), np.stack([T_ * .5 + .5, R_], -1), C)
    for i, t in enumerate(ta):
        s = np.linspace(0, 1, 18); over = 1.0 + g.uniform(.015, .075); P = at(np.full(18, t), s * over); P[:, 2] += .003; w = (.0135 - .0100 * s ** .7) * (1.1 - .25 * abs(t)); tube(m, P, w, 6, np.stack([np.clip(s * over, 0, 1) ** 1.7, np.full(18, beat), np.zeros(18), .55 + .45 * s], -1))
        if i % 2 == 0 and abs(t) < .95:
            for sd in (-1, 1): s0 = g.uniform(.42, .60); s = np.linspace(s0, 1.0, 9); dt = sd * (ta[1] - ta[0]) * .40 * ((s - s0) / (1 - s0)) ** .8; P = at(t + dt, s * .965); P[:, 2] -= .02 * ((s - s0) / (1 - s0)); tube(m, P, .0052 - .0032 * (s - s0) / (1 - s0), 4, np.stack([s ** 1.7, np.full(9, beat), np.zeros(9), np.ones(9) * .9], -1))
    a = np.linspace(0, tau, 26, endpoint=False); prof = [(.095, -.05), (.080, -.010), (.052, .012), (.032, .036), (.020, .062)]; P = np.array([[[r * math.cos(q) * (1 + .28 * math.sin(q * 5 + ph[1])), y, .75 * r * math.sin(q) * (1 + .28 * math.sin(q * 5 + ph[1]))] for q in a] for r, y in prof]); m.add(P, gridT(5, 26, True)[:, ::-1], None, np.tile([0, .5, 0, .5], (130, 1))); return m
# ---------------------------------------------------------------- fronds
def frond(seed, n=9, leaf=22, seg=7, lod=0):
    """A clump of tall fronds, about one metre high, that lean the same way."""
    g = np.random.default_rng(seed); m = M()
    for i in range(n):
        a = i / n * tau + g.uniform(-.5, .5); L = g.uniform(.62, 1.05) * (1.0 if i else 1.18); lean = g.uniform(.22, .62); out = np.array([math.cos(a), 0, math.sin(a)]); base = out * g.uniform(.01, .07); s = np.linspace(0, 1, 18 if lod == 0 else 8); ang = s ** 1.5 * 1.15 * lean; dx = np.cumsum(np.sin(ang)) / len(s) * L; dy = np.cumsum(np.cos(ang)) / len(s) * L; P = base + out * dx[:, None] + np.array([0, 1, 0]) * dy[:, None]; bt = g.random(); w = .0085 * (1 - s * .8) * (1.2 if lod else 1)
        tube(m, P, w, 5 if lod == 0 else 3, np.stack([s ** 1.4, np.full_like(s, bt), np.full_like(s, .1), .55 + .45 * s], -1)); d, nn, bb = frames(P); side = np.cross(out, [0, 1, 0]); k = leaf if lod == 0 else 9
        for u in np.linspace(.14, .985, k):
            p = np.array([np.interp(u, s, P[:, c]) for c in range(3)]); dr = np.array([np.interp(u, s, d[:, c]) for c in range(3)]); ln = .165 * L * math.sin(math.pi * min(1, u * .9 + .10)) ** .8 + .012
            for sd in (-1, 1):
                t = np.linspace(0, 1, seg if lod == 0 else 3); D = side * sd * .86 + dr * .52; D /= np.linalg.norm(D); up = np.cross(dr, side); mid = p + D * (t * ln)[:, None] + dr * (t ** 2 * ln * .35)[:, None] - np.array([0, 1, 0]) * (t ** 2 * ln * .22)[:, None]; hw = ln * (.115 if lod == 0 else .20) * np.sin(np.clip(t * .92 + .06, 0, 1) * math.pi) ** .65; W = dr * hw[:, None]
                V = np.stack([mid - W, mid + W], 1) if lod else np.stack([mid - W + up * (hw * .35)[:, None], mid, mid + W + up * (hw * .35)[:, None]], 1); kk = V.shape[1]; c = np.stack([np.full((len(t), kk), u ** 1.4) + t[:, None] * .06, np.full((len(t), kk), bt), np.full((len(t), kk), .92), np.full((len(t), kk), .62 + .38 * u)], -1); m.add(V, gridT(len(t), kk), np.stack(np.broadcast_arrays(np.linspace(0, 1, kk)[None], t[:, None]), -1), c)
    return m
# ---------------------------------------------------------------- the hair of the ground: short curled blades
def hair(seed, n=26, seg=4, h=.20, spread=.24, curl=1.1, w=.0065, wind=1.3, bead=0):
    """Blades from one patch. A high curl with a high wind rolls the tips up tight, like something not yet unrolled."""
    g = np.random.default_rng(seed); m = M()
    for i in range(n):
        r = spread * math.sqrt(g.random()); a = g.uniform(0, tau); b = np.array([math.cos(a) * r, -.012, math.sin(a) * r]); L = h * g.uniform(.55, 1.15) * (1.1 - .5 * r / spread); f = g.uniform(0, tau); o = np.array([math.cos(f), 0, math.sin(f)]); s = np.linspace(0, 1, seg + 1) if wind < 2 else np.r_[np.linspace(0, .55, seg // 2 + 1)[:-1], np.linspace(.55, 1, seg + 1 - seg // 2)]; fine = np.linspace(0, 1, 60); an = (fine ** wind) * curl * g.uniform(.75, 1.25); x = np.interp(s, fine, np.cumsum(np.sin(an)) / 60) * L; y = np.interp(s, fine, np.cumsum(np.cos(an)) / 60) * L; P = b + o * x[:, None] + np.array([0, 1, 0]) * y[:, None]; sd = np.cross(o, [0, 1, 0]); ww = w * g.uniform(.7, 1.3) * (1 - s ** 2.2 * (.92 if not bead else .55)); V = np.stack([P - sd * ww[:, None], P + sd * ww[:, None]], 1)
        N = np.cross(np.gradient(P, axis=0), sd); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9; N = N * np.sign(N[:, 1:2] + 1e-6) * .55 + np.array([0, .75, 0]); N = np.repeat(N[:, None], 2, 1); bt = g.random(); c = np.stack([np.repeat((s ** 1.5)[:, None], 2, 1), np.full((seg + 1, 2), bt), np.full((seg + 1, 2), .9), np.repeat((.30 + .70 * s)[:, None], 2, 1)], -1); m.add(V, gridT(seg + 1, 2), np.stack(np.broadcast_arrays(np.array([0, 1.])[None], s[:, None]), -1), c, N.reshape(-1, 3))
        if bead: q = w * bead * g.uniform(.8, 1.3); o6 = np.array([[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]]) * q + P[-1]; m.add(o6, [[0, 2, 4], [4, 2, 1], [1, 2, 5], [5, 2, 0], [4, 3, 0], [1, 3, 4], [5, 3, 1], [0, 3, 5]], np.tile([.5, 2.], (6, 1)), np.tile([1, bt, 1, 1], (6, 1)))
    return m
def cups(seed, n=7, tall=False):
    """Little cups on short stalks, open to the sky, each with a wet floor."""
    g = np.random.default_rng(seed); m = M()
    for i in range(n):
        a = i * 2.4 + g.uniform(-.4, .4); r = .05 + .11 * math.sqrt(i / n) * g.uniform(.8, 1.3); at = np.array([math.cos(a) * r, 0, math.sin(a) * r]) if i else np.zeros(3); S = g.uniform(.022, .050) * (1.3 if i == 0 else 1); H = S * g.uniform(1.2, 2.2) * (2.2 if tall else 1); lean = np.array([math.cos(a), 0, math.sin(a)]) * g.uniform(0, .35) * H; k = 9; b = np.arange(k) / k * tau; prof = [(.26, -.1), (.20, .30), (.34, .52), (.80, .72), (1.0, 1.0), (.90, .98), (.62, .74), (0.05, .66)]; V = np.array([[at + lean * max(y, 0) + np.array([math.cos(q) * p * S * (1 + .10 * math.sin(q * 3 + i) * (p > .7)), y * H, math.sin(q) * p * S * (1 + .10 * math.sin(q * 3 + i) * (p > .7))]) for q in b] for p, y in prof]); T = gridT(len(prof), k, True); c = np.array([[max(y, 0) ** 1.5 * .5, g.random(), .15 + .85 * (j in (3, 4, 5)), .35 + .65 * min(1, max(y, 0) + .1) * (1 if j < 6 else .6)] for j, (p, y) in enumerate(prof)]); m.add(V, T[:, ::-1], np.stack(np.broadcast_arrays((np.arange(k) / k)[None], (np.arange(len(prof)) / 7)[:, None]), -1), np.repeat(c[:, None], k, 1))
    return m
# ---------------------------------------------------------------- shelves: cups of living plate climbing round a core, each holding a little water
def shelves(seed, n=13, h=1.0):
    g = np.random.default_rng(seed); m = M(); sp = smooth([(0, -.05, 0), (g.uniform(-.05, .05), .3, g.uniform(-.05, .05)), (g.uniform(-.09, .09), .65, g.uniform(-.09, .09)), (g.uniform(-.1, .1), 1., g.uniform(-.1, .1))], 24) * [1, h, 1]; tube(m, sp, .075 * (1 - np.linspace(0, 1, 24) * .62) + .02, 9, np.stack([np.linspace(0, .10, 24), np.full(24, .5), np.zeros(24), np.full(24, .5)], -1)); a0 = g.uniform(0, tau)
    for i in range(n):
        u = (i + .6) / n; c = np.array([np.interp(u, np.linspace(0, 1, 24), sp[:, k]) for k in range(3)]); a = a0 + i * 2.25 + g.uniform(-.3, .3); R = (.13 + .27 * u ** 1.6) * g.uniform(.7, 1.15) * (1.35 if i == n - 1 else 1); na, nr = 26, 7; fan = 3.02 if i == n - 1 else g.uniform(1.0, 1.75); t = np.linspace(-fan, fan, na); r = np.linspace(0, 1, nr); A, Q = np.meshgrid(t, r, indexing='xy'); wob = 1 + .10 * np.sin(A * 6 + i) + .06 * np.sin(A * 13 + i * 2); rad = .03 + Q * R * wob * (1 - (.0 if i == n - 1 else .30) * np.abs(A / fan) ** 3); y = .20 * R * (Q ** 2.2) + .018 * np.sin(A * 9 + i) * Q; bt = g.random(); shape = lambda dy: np.stack([np.cos(A + a) * rad, y + dy, np.sin(A + a) * rad], -1) + c
        V = shape(0); C = np.stack([.05 + .25 * Q * (.4 + u), np.full_like(Q, bt), .25 + .75 * Q, .5 + .5 * Q], -1); T = gridT(nr, na); m.add(V, T[:, ::-1], np.stack([A / fan * .5 + .5, Q], -1), C); V2 = shape(-.022 * (1 - Q * .85) - .012); C2 = C.copy(); C2[..., 3] *= .6; m.add(V2, T, np.stack([A / fan * .5 + .5, Q], -1), C2)
        e = np.concatenate([V[-1], V2[-1][::-1]]); q = np.array([[k, k + 1, 2 * na - 2 - k] for k in range(na - 1)] + [[k, 2 * na - 2 - k, 2 * na - 1 - k] for k in range(na - 1)]); m.add(e, q, np.ones((2 * na, 2)), np.concatenate([C[-1], C2[-1][::-1]]))
    return m
# ---------------------------------------------------------------- bells: hang from rock, light up when it grows dark
def bell(seed):
    """Hangs from the origin, one metre long: a thread, a cup with ribs, and a heart that glows (uv.y above 2)."""
    m = M(); L = .55; s = np.linspace(0, 1, 10); P = np.stack([.03 * np.sin(s * 5 + seed), -s * L, .03 * np.cos(s * 4)], 1); tube(m, P, .0065 + .004 * s, 5, np.stack([s * .5, np.full(10, .5), np.full(10, .3), np.full(10, .7)], -1)); o = P[-1]; na, nr = 30, 12; a = np.linspace(0, tau, na, endpoint=False); q = np.linspace(0, 1, nr); rad = .012 + .125 * np.sin(np.clip(q * .82 + .02, 0, 1) * math.pi) ** .85 + .055 * np.clip((q - .82) / .18, 0, 1) ** 1.6; y = -.36 * q; A, Q = np.meshgrid(a, q, indexing='xy'); rb = 1 + .055 * np.cos(A * 6) * np.sin(Q * math.pi) + .10 * np.cos(A * 6) * np.clip((Q - .8) * 5, 0, 1)
    V = np.stack([np.cos(A) * np.interp(Q, q, rad) * rb, np.interp(Q, q, y) - .02 * np.cos(A * 6) * np.clip((Q - .85) * 6, 0, 1), np.sin(A) * np.interp(Q, q, rad) * rb], -1) + o; T = gridT(nr, na, True); m.add(V, T[:, ::-1], np.stack([A / tau * 6, Q], -1), np.stack([.5 + .5 * Q, np.full_like(Q, .5), .5 + .5 * Q, .7 + .3 * Q], -1))
    u = np.linspace(0, math.pi, 8); w = np.arange(9) / 9 * tau; UU, WW = np.meshgrid(u, w, indexing='ij'); V = np.stack([np.sin(UU) * np.cos(WW) * .030, -np.cos(UU) * .055 - .15, np.sin(UU) * np.sin(WW) * .030], -1) + o; m.add(V, gridT(8, 9, True), np.stack([WW / tau, 2.5 + UU * 0], -1), np.stack([np.full_like(UU, .8), np.full_like(UU, .5), np.ones_like(UU), np.ones_like(UU)], -1))
    for k in range(5): b = k / 5 * tau + .3; t = np.linspace(0, 1, 7); tube(m, o + np.stack([np.cos(b) * (.02 + .02 * np.sin(t * 6 + k)), -.18 - t * .27, np.sin(b) * (.02 + .02 * np.cos(t * 5 + k))], 1), .0032 * (1 - t * .7), 4, np.stack([.8 + .2 * t, np.full(7, .5), np.ones(7), np.ones(7)], -1), u0=2.0)
    return m
# ---------------------------------------------------------------- counting shells: a crowd of hinged shells on one rock
def shell_half(n=18, k=9, fine=False):
    """fine: for kneeling beside. Every rib of it runs out into a scallop of the rim."""
    t = np.linspace(-1, 1, n); r = np.linspace(0, 1, k); A, Q = np.meshgrid(t, r, indexing='xy'); a = A * 1.15; R = .5 * (1 + (.035 * np.cos(A * 26.7) * Q ** 3 + .03 * np.cos(A * 5 + 1) if fine else .06 * np.cos(A * 17))) * (1 - .12 * np.abs(A) ** 3); x = np.sin(a) * Q * R; z = np.cos(a) * Q * R; y = .20 * np.sin(np.clip(Q * .93, 0, 1) * math.pi * .72) ** .8 * (1 - .25 * np.abs(A) ** 2) + (.014 * np.cos(A * 26.7) * Q ** .8 + .006 * np.sin(Q * 38) * Q if fine else .012 * np.cos(A * 17 * math.pi / 2) * Q); return np.stack([x, y, z], -1), A, Q
def shells(seed, n=11, res=(18, 9)):
    """Each shell has its hinge at the back; the lid opens in the shader (uv.y 1..2 is the lid, colour green the beat)."""
    g = np.random.default_rng(seed); m = M()
    for i in range(n):
        S = g.uniform(.10, .24) * (1.35 if i == 0 else 1); r = .02 if i == 0 else g.uniform(.12, .36); a = i * 2.4 + g.uniform(-.4, .4); at = np.array([math.cos(a) * r, .01 + .03 * g.random(), math.sin(a) * r]); Ry = rot('y', g.uniform(0, tau)) @ rot('x', g.uniform(-.35, .1)); V, A, Q = shell_half(*res, res[0] > 18); T = gridT(res[1], res[0])
        for lid in (0, 1): W = V * [1, 1 if lid else -.55, 1] * S; W = W @ Ry.T + at; m.add(W, T if lid else T[:, ::-1], np.stack([A * .5 + .5, Q * .98 + lid], -1), np.stack([np.zeros_like(Q), np.full_like(Q, i / n), np.full_like(Q, .3), .45 + .55 * Q], -1))
    return m
def great_shell(turns=3.4, na=420, nb=34):
    """An old coiled shell, six metres across and long empty: stands on its edge, half sunk, mouth low towards +z."""
    m = M(); t = np.linspace(0, turns * tau, na); K = .172; R = 1.95 * np.exp(-K * t); b = np.arange(nb) / nb * tau; V = np.zeros((na, nb, 3)); U = np.zeros((na, nb, 2)); mid = np.zeros((na, 3))
    for i in range(na):
        rib = max(0, math.cos(t[i] * 13)) ** 2; flare = 1 + .22 * max(0, 1 - t[i] / .35) ** 2; c = np.array([0, math.sin(t[i]) * R[i], math.cos(t[i]) * R[i]]); o = c / np.linalg.norm(c); ax = np.array([1., 0, 0]); mid[i] = c; cb, sb = np.cos(b), np.sin(b); r1 = .60 * R[i] * flare * (1 + .075 * rib * np.clip(.4 + cb, 0, 1)); r2 = .50 * R[i] * flare * (1 + .06 * rib); V[i] = c + (np.sign(cb) * np.abs(cb) ** .9 * r1)[:, None] * o * np.where(cb > 0, 1, .62)[:, None] + (np.sign(sb) * np.abs(sb) ** .85 * r2)[:, None] * ax; U[i, :, 0] = b / tau; U[i, :, 1] = t[i] / tau
    sh = np.stack([np.zeros((na, nb)), np.full((na, nb), .5), np.zeros((na, nb)), np.clip(.55 + .45 * np.cos(b)[None] + .2, .45, 1) * np.ones((na, 1))], -1); m.add(V, gridT(na, nb, True), U, sh); k = 90; inner = mid[:k, None] + (V[:k] - mid[:k, None]) * .94; m.add(inner, gridT(k, nb, True)[:, ::-1], U[:k] + [0, 10], np.tile([0, .5, 0, .55], (k * nb, 1))); m.add(np.stack([V[0], inner[0]], 0), gridT(2, nb, True)); V_, N_, U_, C_, T_ = m.done(); f = np.cross(V_[T_[:, 1]] - V_[T_[:, 0]], V_[T_[:, 2]] - V_[T_[:, 0]]); q = (f[:na] * (V_[T_[:na, 0]] - np.repeat(mid, nb, 0)[T_[:na, 0]])).sum()
    if q < 0: T_ = T_[:, ::-1]; N_ = -N_
    Rm = rot('z', .30) @ rot('x', .35); return V_ @ Rm.T, N_ @ Rm.T, U_, C_, T_
# ---------------------------------------------------------------- columns of cooled lava
def columns(seed, r=6.5, w=.95, top=4.2, plain=False):
    from scipy.spatial import Voronoi
    g = np.random.default_rng(seed); n = int(r * 1.5 / w) + 2; P = np.array([(i + .5 * (j % 2) + g.uniform(-.24, .24), j * .866 + g.uniform(-.24, .24)) for i in range(-n, n + 1) for j in range(-n, n + 1)]) * w; vo = Voronoi(P); m = M()
    for i, p in enumerate(P):
        d = np.linalg.norm(p) / r; reg = vo.regions[vo.point_region[i]]
        if d > 1 or -1 in reg or len(reg) < 4: continue
        q = vo.vertices[reg]; q = q[np.argsort(np.arctan2(q[:, 1] - p[1], q[:, 0] - p[0]))[::-1]]; c = q.mean(0); q = c + (q - c) * .965; Y = max(top * (1 - d * d * 1.05) + g.uniform(-.28, .28) * top * .8, -.6 + g.uniform(0, .5)); ys = [-3.2]; y = -3.2 + g.uniform(.3, 1.2)
        while y < Y - .25: ys += [y - .016, y, y + .016]; y += g.uniform(.45, 1.25)
        ins = [1.0]
        for _ in range((len(ys) - 1) // 3): ins += [1., .955, 1. + g.uniform(-.015, .015)]
        ys += [Y - .05, Y - .012, Y]; ins += [1., .965, .90]; k = len(q); tilt = g.uniform(-.05, .05, 2); V = np.array([[(c[0] + (v[0] - c[0]) * s, yy + ((v - c) @ tilt if j_ >= len(ys) - 3 else 0), c[1] + (v[1] - c[1]) * s) for v in q] for j_, (yy, s) in enumerate(zip(ys, ins))]); V = np.roll(np.repeat(V, 2, 1).reshape(len(ys), 2 * k, 3), -1, 1); sh = np.array([.35 if abs(s - .955) < 1e-6 else 1. for s in ins]) * np.clip(.45 + .55 * (np.array(ys) + 3.2) / (Y + 3.21), 0, 1); T = []
        if plain: V, sh, ys = V[[0, -1]], sh[[0, -1]], [ys[0], ys[-1]]
        for a in range(len(ys) - 1):
            for b in range(0, 2 * k, 2): e = (b + 1) % (2 * k); T += [[a * 2 * k + b, a * 2 * k + e, (a + 1) * 2 * k + e], [a * 2 * k + b, (a + 1) * 2 * k + e, (a + 1) * 2 * k + b]]
        rn = g.random(); C = np.stack(np.broadcast_arrays(sh[:, None], np.linspace(.5, .62, len(ys))[:, None], rn, 1.), -1) * np.ones((len(ys), 2 * k, 1)); m.add(V, T, None, C); m.add(np.vstack([V[-1, ::2], [[c[0], Y + .012, c[1]]]]), [[b, (b + 1) % k, k] for b in range(k)], None, np.tile([1, .66, rn, 1.], (k + 1, 1)))
    V, N, U, C, T = m.done(); f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); return (V, N, U, C, T) if f[:, 1].sum() > 0 else (V, -N, U, C, T[:, ::-1])
# ---------------------------------------------------------------- things to find, one for each form a living thing takes
def stalk(seed=3, n=4):
    """A stem that bows over and carries its own bells, about 1.5 m tall."""
    g = np.random.default_rng(seed); m = M(); P = smooth([(0, -.05, 0), (.03, .5, .02), (.02, 1.05, .10), (.0, 1.42, .34), (-.02, 1.48, .66), (-.03, 1.36, .92)], 40); s = np.linspace(0, 1, 40); tube(m, P, .034 * (1 - s * .78) + .012 * np.exp(-s * 14), 16, np.stack([s ** 1.6 * .5, np.full(40, .4), np.full(40, .15), .5 + .5 * s], -1)); b = bell(2).done()
    for i, u in enumerate(np.linspace(.62, 1.0, n)): p = np.array([np.interp(u, s, P[:, k]) for k in range(3)]); m.take(b, rot('y', i * 1.9), p, .50 + .16 * (i % 2) + .05 * i, phase=i / n)
    for i in range(7): a = i / 7 * tau; L = g.uniform(.16, .30); t = np.linspace(0, 1, 7); q = np.stack([np.cos(a) * t * L, .10 * np.sin(t * 2.6) * L * 2.2 - .01, np.sin(a) * t * L], 1); w = .035 * np.sin(np.clip(t * .9 + .08, 0, 1) * math.pi) ** .7; sd = np.array([-math.sin(a), 0, math.cos(a)]); V = np.stack([q - sd * w[:, None], q + [0, -.012, 0], q + sd * w[:, None]], 1); m.add(V, gridT(7, 3), None, np.stack([np.repeat((t * .1)[:, None], 3, 1), np.full((7, 3), .5), np.full((7, 3), .9), np.full((7, 3), .7)], -1))
    return m
def pod(seed=5):
    """A husk the size of a helmet, split down one side, seeds still in it."""
    g = np.random.default_rng(seed); m = M(); nu, nv = 118, 44; u = np.linspace(.12, tau - .12, nu); v = np.linspace(0, math.pi, nv); U_, V_ = np.meshgrid(u, v, indexing='xy'); gape = .10 * np.sin(V_) * np.exp(-np.minimum(U_, tau - U_) ** 2 * 1.4); r = .165 * (1 + .05 * np.cos(U_ * 9)) + gape; p = np.stack([np.sin(V_) * np.cos(U_) * r, -np.cos(V_) * .23 + .19, np.sin(V_) * np.sin(U_) * r], -1); p = np.roll(p, 0, 0); c = np.stack([np.full_like(U_, .0), np.full_like(U_, .5), np.full_like(U_, .2), .55 + .45 * np.sin(V_)], -1); T = gridT(nv, nu); m.add(p, T, np.stack([U_ / tau, V_ / math.pi], -1), c); q = p.copy(); q[..., 0] *= .90; q[..., 2] *= .90; m.add(q, T[:, ::-1], np.stack([U_ / tau, V_ / math.pi + 3], -1), c * [1, 1, 1, .5])
    for i in range(26): a = g.uniform(-1.2, 1.2); y = g.uniform(.08, .30); rr = g.uniform(.03, .125); at = np.array([math.cos(a) * rr, y, math.sin(a) * rr]); R = rot('y', g.uniform(0, 6)) @ rot('x', g.uniform(0, 6)); uu = np.linspace(0, math.pi, 7); ww = np.arange(8) / 8 * tau; A, B = np.meshgrid(uu, ww, indexing='ij'); e = np.stack([np.sin(A) * np.cos(B) * .017, -np.cos(A) * .030, np.sin(A) * np.sin(B) * .017], -1) @ R.T + at; m.add(e, gridT(7, 8, True), np.stack([B / tau, np.full_like(A, 2.5)], -1), np.stack([np.zeros_like(A), np.full_like(A, g.random()), np.full_like(A, .8), np.ones_like(A)], -1))
    return m
def skin(seed=6, R=.85):
    """A wet film laid over the stones, creased like cloth, a metre and a half across."""
    g = np.random.default_rng(seed); m = M(); na, nr = 156, 40; a = np.linspace(0, tau, na, endpoint=False); r = np.linspace(0, 1, nr); A, Q = np.meshgrid(a, r, indexing='xy'); ph = g.uniform(0, tau, 6); E = R * (.80 + .13 * np.sin(A * 3 + ph[0]) + .07 * np.sin(A * 7 + ph[1]) + .03 * np.sin(A * 17 + ph[2])); x, z = np.cos(A) * Q * E, np.sin(A) * Q * E; y = .045 + .055 * np.sin(x * 5 + ph[3]) * np.sin(z * 6 + ph[4]) + .022 * np.sin(x * 14 + z * 9 + ph[5]) * Q + .012 * np.sin(A * 24) * Q ** 3 - .055 * Q ** 6; m.add(np.stack([x, y, z], -1), gridT(nr, na, True)[:, ::-1], np.stack([A / tau, Q], -1), np.stack([Q * .15, np.full_like(Q, .5), .45 + .55 * Q, np.ones_like(Q)], -1)); return m
def puff(seed=7, n=9):
    """Soft caps of powder, crowded together, each with a mouth on top."""
    g = np.random.default_rng(seed); m = M()
    for i in range(n): S = g.uniform(.05, .13) * (1.5 if i == 0 else 1); rr = 0 if i == 0 else g.uniform(.12, .30); a = i * 2.4; at = np.array([math.cos(a) * rr, -.01, math.sin(a) * rr]); k = 44; b = np.arange(k) / k * tau; prof = smooth([(.35, 0), (.62, .18), (.95, .55), (1.0, .95), (.86, 1.30), (.52, 1.52), (.24, 1.60), (.20, 1.56), (.10, 1.42)], 26); V = np.array([[at + np.array([math.cos(q) * p * S * (1 + .04 * math.sin(q * 5 + i)), y * S, math.sin(q) * p * S * (1 + .04 * math.sin(q * 5 + i))]) for q in b] for p, y in prof]); m.add(V, gridT(len(prof), k, True)[:, ::-1], np.stack(np.broadcast_arrays((np.arange(k) / k)[None], (np.arange(len(prof)) / 25)[:, None]), -1), np.array([[[y * .04, i / n, .35 + .4 * (y > 1), .35 + .65 * min(1, y / 1.1) * (1 if j < 20 else .4)]] * k for j, (p, y) in enumerate(prof)]))
    return m
def knot(seed=8):
    """Pale threads out of the ground, tied in a knot that is never the same twice."""
    g = np.random.default_rng(seed); m = M()
    for i in range(16):
        a = i / 16 * tau + g.uniform(-.15, .15); L = g.uniform(.45, .95); st = np.array([math.cos(a) * L, -.01, math.sin(a) * L]); c = g.normal(size=(5, 3)) * [.10, .07, .10] + [0, .20, 0]; b = a + math.pi + g.uniform(-.9, .9); en = np.array([math.cos(b) * L * .8, -.01, math.sin(b) * L * .8]); P = smooth(np.vstack([[st], [st * .55 + [0, .06, 0]], c, [en * .55 + [0, .06, 0]], [en]]), 84); s = np.linspace(0, 1, 84); tube(m, P, .0055 + .0045 * np.sin(s * math.pi), 9, np.stack([np.sin(s * math.pi) * .18, np.full(84, i / 16), np.full(84, .6), .55 + .45 * np.sin(s * math.pi)], -1))
    return m
def crystal(seed=9, n=34):
    """A spiral of blades with something moving in the seams."""
    g = np.random.default_rng(seed); m = M()
    for i in range(n):
        t = i / n; a = t * tau * 2.6; r = .05 + .30 * t; h = (.52 - .34 * t) * g.uniform(.7, 1.15); w = .035 + .035 * (1 - t) * g.uniform(.6, 1.2); R = rot('y', -a + g.uniform(-.3, .3)) @ rot('z', -.25 - .75 * t); at = np.array([math.cos(a) * r, -.04, math.sin(a) * r]); k = 6; q = np.arange(k) / k * tau; low = np.stack([np.cos(q) * w, np.zeros(k), np.sin(q) * w * .7], 1); mid = low * [1.12, 1, 1.12] + [0, h * .72, 0]; tip = np.array([[w * .25, h, 0]]); V = np.vstack([low, mid, tip]); F = []
        for j in range(k): e = (j + 1) % k; F += [[j, e, k + e], [j, k + e, k + j], [k + j, k + e, 2 * k]]
        F = np.array(F); f = V[F].reshape(-1, 3) @ R.T + at; T = np.arange(len(f)).reshape(-1, 3); m.add(f, T[:, ::-1], np.repeat(np.stack([np.tile([0, 1, .5], len(F))[:len(f)], (V[F].reshape(-1, 3)[:, 1] / h)], 1)[:, :], 1, 0), np.stack([np.zeros(len(f)), np.full(len(f), t), np.full(len(f), .7), .5 + .5 * V[F].reshape(-1, 3)[:, 1] / h], 1))
    return m
def swimmer(seed=10):
    """A clear slip of a thing, forty centimetres long, swims along +z."""
    m = M(); nb, k = 44, 18; u = np.linspace(0, 1, nb); pr = .042 * np.sin(np.clip(u * .96 + .03, 0, 1) ** .62 * math.pi) ** .9 * (1 - u * .35); a = np.arange(k) / k * tau; V = np.array([[[math.cos(q) * r, math.sin(q) * r * .72, .20 - s * .40] for q in a] for s, r in zip(u, pr)]); m.add(V, gridT(nb, k, True), np.stack(np.broadcast_arrays((a / tau)[None], u[:, None]), -1), np.stack([np.repeat(u[:, None], k, 1), np.full((nb, k), .5), np.full((nb, k), .8), np.ones((nb, k))], -1))
    for sd in (-1, 1): v = np.linspace(0, 1, 12); Uu, Vv = np.meshgrid(u, v, indexing='ij'); rc = .24 * np.sin(np.clip(Uu * 1.04, 0, 1) ** .8 * math.pi).clip(0) ** .75; x = sd * (np.interp(Uu, u, pr) * .7 + Vv * rc); m.add(np.stack([x, .008 * np.sin(Uu * 21 + Vv * 3) * Vv, .20 - Uu * .40 - Vv ** 1.6 * rc * .55], -1), gridT(nb, 12), np.stack([Vv, Uu], -1), np.stack([Uu, np.full_like(Uu, .5), np.ones_like(Uu), .6 + .4 * Vv], -1))
    return m
SETS = {
    'finds': lambda: {'stalk': stalk(), 'pod': pod(), 'skin': skin(), 'puff': puff(), 'knot': knot(), 'crystal': crystal(), 'swimmer': swimmer(), 'shell': shells(1, 11, (103, 14))},
    'sails': lambda: {'sail_1': sail(1, 11), 'sail_2': sail(2, 9, .82, 7, 36, .35), 'sail_3': sail(5, 13, 1.14, 6, 36, -.25), 'sail_small_1': sail(8, 9, .95, 4, 18), 'sail_small_2': sail(9, 7, .80, 4, 18, .3)},
    'fronds': lambda: {'frond_1': frond(1), 'frond_2': frond(2, 7), 'frond_3': frond(3, 12, 20), 'frond_far': frond(1, 8, lod=1)},
    'hair': lambda: {'hair_1': hair(1, 20, 7, .17, .24, 5.2, .0085, 2.6), 'hair_2': hair(2, 24, 4, .24, .26, 1.0, .0062), 'hair_3': hair(3, 24, 4, .11, .24, .9, .0085, 1.3, 1.25), 'hair_4': hair(12, 18, 7, .22, .25, 4.4, .0075, 3.0), 'hair_far_1': hair(4, 9, 2, .20, .30, 1.4, .017), 'hair_far_2': hair(5, 9, 2, .26, .30, 1.0, .016), 'reed_1': hair(6, 16, 6, .95, .22, .45, .0075), 'reed_2': hair(7, 12, 6, 1.25, .20, .6, .008, 1.3, 1.5), 'cups_1': cups(1), 'cups_2': cups(2, 5, True), 'cups_3': cups(3, 9)},
    'shelves': lambda: {'shelf_1': shelves(1, 8), 'shelf_2': shelves(4, 5), 'shelf_3': shelves(6, 11)},
    'bells': lambda: {'bell_1': bell(1), 'bell_2': bell(4)},
    'shells': lambda: {'shells_1': shells(1), 'shells_2': shells(2, 7), 'great_shell': great_shell()},
    'columns': lambda: {'columns_1': columns(7, 6.2, .72, 3.6), 'columns_2': columns(8, 5.0, .62, 2.1), 'columns_3': columns(9, 4.2, .80, 5.8), 'columns_1_col': columns(7, 6.2, .72, 3.6, True), 'columns_2_col': columns(8, 5.0, .62, 2.1, True), 'columns_3_col': columns(9, 4.2, .80, 5.8, True)},
}
def look(parts, W=640, H=640, yaw=25, pitch=12):
    import cv2; rows = []; K = 420000
    for name, o in parts.items():
        V, N, U, C, T = o.done() if isinstance(o, M) else o; r = np.random.default_rng(0); ar = np.linalg.norm(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]), axis=1); k = r.choice(len(T), K, p=ar / ar.sum()); b = r.random((K, 2)); fl = b.sum(1) > 1; b[fl] = 1 - b[fl]; w = np.column_stack([1 - b.sum(1), b]); f = lambda A: (A[T[k]] * w[..., None]).sum(1); P, Nn, Cc = f(V), f(N), f(C); a, q = np.radians([yaw, pitch]); c = (V.min(0) + V.max(0)) / 2; p = P - c; x = p[:, 0] * np.cos(a) - p[:, 2] * np.sin(a); z = p[:, 0] * np.sin(a) + p[:, 2] * np.cos(a); y = p[:, 1] * np.cos(q) - z * np.sin(q); z = p[:, 1] * np.sin(q) + z * np.cos(q); s = min(W / (np.ptp(x) * 1.1), H / (np.ptp(y) * 1.1))
        u = (W / 2 + (x - (x.min() + x.max()) / 2) * s).astype(int).clip(0, W - 1); v = (H / 2 - (y - (y.min() + y.max()) / 2) * s).astype(int).clip(0, H - 1); l = np.array((-.5, .6, .6)); l /= np.linalg.norm(l); sh = np.abs(Nn @ l) * .8 * Cc[:, 3] + .15; o_ = np.argsort(z); im = np.full((H, W), .12, np.float32); im[v[o_], u[o_]] = sh[o_]; im = (np.clip(im, 0, 1) ** .7 * 255).astype(np.uint8); cv2.putText(im, f'{name} {len(T)}', (10, 26), 0, .7, 255, 1); rows.append(im)
    while len(rows) % 4: rows.append(np.zeros((H, W), np.uint8))
    return cv2.vconcat([cv2.hconcat(rows[i:i + 4]) for i in range(0, len(rows), 4)])
if __name__ == '__main__':
    a = sys.argv[1:]; pic = None; pics = []
    if '--look' in a: i = a.index('--look'); pic = a[i + 1]; del a[i:i + 2]
    for k in a or SETS:
        p = SETS[k](); glb(f'{OUT}/{k}.glb', p)
        if pic: pics.append(look(p))
    if pic: import cv2; cv2.imwrite(pic, cv2.vconcat(pics), [1, 85])

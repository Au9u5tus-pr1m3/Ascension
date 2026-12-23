"""
Extra modelling pieces for things with curved skins: the hand, the crawlers, the lander, the hull.
    loft()  a closed skin through changing outlines            limb()  a loft along -z with rounded ends
    wrap()  a curved plate with real thickness and worn edges   gear()  a ribbed roller for joints
ModX is kit.Mod with corner shade tuned to the size of the thing.
"""
from kit import *

def norm(v): v = np.asarray(v, float); return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)
def spline(keys, x):
    """Smooth curve through (x, value) keys, no overshoot."""
    k = np.asarray(keys, float); X, Y = k[:, 0], k[:, 1]; x = np.asarray(x, float)
    if len(X) == 1: return np.full(x.shape, Y[0])
    h = np.diff(X); d = np.diff(Y) / h; m = np.zeros(len(X)); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(X) - 1): m[i] = 0 if d[i - 1] * d[i] <= 0 else 3 * (h[i - 1] + h[i]) / ((2 * h[i] + h[i - 1]) / d[i - 1] + (h[i] + 2 * h[i - 1]) / d[i])
    i = np.clip(np.searchsorted(X, x) - 1, 0, len(h) - 1); t = np.clip((x - X[i]) / h[i], 0, 1); a, b = Y[i], Y[i + 1]
    return a * (2 * t ** 3 - 3 * t ** 2 + 1) + b * (3 * t ** 2 - 2 * t ** 3) + h[i] * (m[i] * (t ** 3 - 2 * t ** 2 + t) + m[i + 1] * (t ** 3 - t ** 2))
def curve(v):
    """A number, a list of keys or a function, as a function."""
    return v if callable(v) else (lambda x, c=v: np.full(np.shape(x), float(c))) if np.isscalar(v) else (lambda x, c=v: spline(c, x))
def inset(Q, d):
    """Move a closed anticlockwise outline inwards by d."""
    Q = np.asarray(Q, float); e = norm(np.roll(Q, -1, 0) - Q); n = np.stack([-e[:, 1], e[:, 0]], 1); b = norm(n + np.roll(n, 1, 0)); c = np.clip((b * n).sum(1), .4, 1); return Q + b * (d / c)[:, None]
def rsec(w, h, r=.3, n=5):
    """Rounded rectangle outline, always the same number of points for the same n. r is a share of the smaller side."""
    k = min(w, h) * min(r, .4999); P = []
    for cx, cy, a in ((w / 2 - k, h / 2 - k, 0), (-w / 2 + k, h / 2 - k, 90), (-w / 2 + k, -h / 2 + k, 180), (w / 2 - k, -h / 2 + k, 270)): t = np.radians(a + np.linspace(0, 90, n + 1)); P += [(cx + math.cos(q) * k, cy + math.sin(q) * k) for q in t]
    return np.array(P)
def osec(w, h, ct=.3, cb=.3, r=.12, n=3, sl=0.0):
    """Eight-sided outline with softened corners: ct, cb cut the top and bottom corners; sl leans the sides in at the top."""
    a, b, k = w / 2, h / 2, min(w, h); t, u = ct * k, cb * k; P = [(a - u, -b), (a, -b + u), (a - sl * h, b - t), (a - sl * h - t, b), (-a + sl * h + t, b), (-a + sl * h, b - t), (-a, -b + u), (-a + u, -b)]; Q, w_ = fillet(P, r * k, n, True); return Q
def _grid(m, n, close=False, off=0):
    i, j = np.meshgrid(np.arange(m - 1), np.arange(n if close else n - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); q = (j + 1) % n; a, b, c, d = i * n + j, i * n + q, (i + 1) * n + q, (i + 1) * n + j; return np.vstack([np.stack([a, b, c], 1), np.stack([a, c, d], 1)]) + off
def _facing(V, T, ref=None):
    """Turn the triangles so they face outwards (closed skins: by volume)."""
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; o = V.mean(0) if ref is None else ref; return T if np.einsum('ij,ij->', np.cross(b - a, c - a), (a + b + c) / 3 - o) > 0 else T[:, ::-1]
def loft(S, W=None, ends=(True, True)):
    """Skin through outlines: S is (stations, points, 3). Flat ends are closed with a fan."""
    S = np.asarray(S, float); m, n = S.shape[:2]; V = S.reshape(-1, 3); T = _grid(m, n, True); W = np.zeros(m * n) if W is None else np.asarray(W, float).reshape(-1); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(S.mean(1), axis=0), axis=1))]); pr = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(S[m // 2], axis=0), axis=1))]); U = np.stack([np.tile(pr, m), np.repeat(L, n)], 1)
    add = []
    for e, on in ((0, ends[0]), (m - 1, ends[1])):
        if on: k = len(V) + len(add); add.append(S[e].mean(0)); r = np.arange(n) + e * n; q = np.roll(r, -1); f = np.stack([np.full(n, k), q, r], 1) if e == 0 else np.stack([np.full(n, k), r, q], 1); T = np.vstack([T, f])
    if add: V = np.vstack([V, add]); W = np.append(W, np.zeros(len(add))); U = np.vstack([U, np.zeros((len(add), 2))])
    T = _facing(V, T); ar = np.linalg.norm(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]), axis=1); T = T[ar > 1e-14]; return Piece(V, T, weighted(V.astype(np.float64), T), W, U)
def limb(L, w, h, sec=None, x=0, y=0, b0=.002, b1=.002, nz=14, seg=4, z0=0, worn=.8, **k):
    """A body running from z0 to z0-L. w, h, x, y are numbers, keys or functions of the distance along it. The ends are rounded by b0, b1."""
    sec = sec or rsec; w, h, x, y = map(curve, (w, h, x, y))
    rows = [(b0 - b0 * math.sin(t), b0 * (1 - math.cos(t)), 1.) for t in np.linspace(math.pi / 2, 0, seg + 1)] if b0 > 0 else [(0., 0., 0.)]
    rows = [(d, i, wr if 0 < c < len(rows) - 1 else 0.) for c, (d, i, wr) in enumerate(rows)]; mid = [(d, 0., 0.) for d in np.linspace(b0, L - b1, nz + 1)[(1 if b0 > 0 else 1):-1]]
    end = [(L - b1 + b1 * math.sin(t), b1 * (1 - math.cos(t)), 1.) for t in np.linspace(0, math.pi / 2, seg + 1)] if b1 > 0 else [(L, 0., 0.)]; end = [(d, i, wr if 0 < c < len(end) - 1 else 0.) for c, (d, i, wr) in enumerate(end)]
    S, W = [], []
    for d, i, wr in rows + mid + end: O = sec(float(w(d)), float(h(d)), **k); O = inset(O, i) if i > 1e-9 else O; S.append(np.column_stack([O[:, 0] + float(x(d)), O[:, 1] + float(y(d)), np.full(len(O), z0 - d)])); W.append(np.full(len(O), wr * worn))
    return loft(np.array(S), np.array(W))
def gear(r, w, n=12, amp=.16, b=.001, seg=5, q=2):
    """A roller along x with soft ribs across it: rubber over a joint."""
    a = np.linspace(0, tau, n * seg, endpoint=False); s = np.sin(np.clip(np.cos(a * n) * 2.2, -1, 1) * math.pi / 2); R = r * (1 + amp * .5 * (s - 1)); O = np.stack([np.cos(a) * R, np.sin(a) * R], 1); th = np.linspace(0, math.pi / 2, q + 1); rows = [(-w / 2 + b * (1 - math.sin(t)), b * (1 - math.cos(t))) for t in th[::-1]] + [(w / 2 - b * (1 - math.sin(t)), b * (1 - math.cos(t))) for t in th]
    return loft(np.array([np.column_stack([np.full(len(O), x), inset(O, i)[:, 1], inset(O, i)[:, 0]]) for x, i in rows]))
def disc(prof, seg=20, wear=()):
    """A small turned part without rounded corners, for things a few millimetres across. wear lists the profile points that show bare metal."""
    p = lathe(prof[::-1] if prof[0][1] > prof[-1][1] else prof, seg, 0); return p
def screw(r=.0022, h=.0006, seg=14):
    """A flush socket screw standing along +y."""
    return lathe([(r, -r * .2), (r, h * .3), (r * .86, h), (r * .54, h), (r * .44, h * .5), (r * .40, -r * .5), (0, -r * .5)], seg, 0)
def pin(r, w, seg=20):
    """The cap on the end of a joint: a turned disc with a groove and a centre bore, along +y from 0 to w."""
    return lathe([(r, 0), (r, w * .72), (r * .93, w), (r * .76, w), (r * .72, w * .66), (r * .64, w * .66), (r * .60, w * .92), (r * .26, w * .92), (r * .20, w * .5), (0, w * .5)], seg, 0)

class Skin:
    """A curved plate and a way to ask where a point on it is."""
    def __init__(s, piece, f): s.piece, s.f = piece, f
    def at(s, a, v, lift=0.0):
        """Place at arc length a from the middle and distance v along: position and frame (x across, z out)."""
        q = lambda i, j: s.f(np.array([i]), np.array([float(j)]))[0]; e = s.half * .02; p = q(a, v); da = q(a + e, v) - q(a - e, v); dv = q(a, v + e) - q(a, v - e); x = unit(da); n = unit(np.cross(da, dv)); n = n if n @ (p - s.base) > 0 else -n; y = unit(np.cross(n, x)); return p + n * lift, np.column_stack([x, y, n])
def wrap(prof, r, L, t=.002, b=.0008, kx=1, ky=1, ox=0, oy=0, v0=0.0, cut=(0, 0, 0, 0), start=None, end=None, nv=10, seg=3, place=None, step=None, rn=4, back=False, worn=1.0, roundcut=True, nc=6, lip=None, span=None):
    """
    A plate that wraps over a cross-section. prof runs from one low edge over the top to the other (x, y); its corners are rounded by r.
    It runs from v0 to v0+L along -z (or wherever place(x, y, v) puts it). kx, ky, ox, oy change the section along v.
    cut is the corner radius at (start left, start right, end left, end right). start, end shift those edges: functions of -1..1 across.
    """
    P, _ = fillet(prof, r, rn); al = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); H = al[-1] / 2; al = al - H; kx, ky, ox, oy = map(curve, (kx, ky, ox, oy)); place = place or (lambda x, y, v: np.stack([x, y, -v], -1))
    def f(a, v, al=al, H=H): a = np.clip(a, -H, H); v = np.asarray(v, float); x, y = np.interp(a, al, P[:, 0]), np.interp(a, al, P[:, 1]); return place(x * kx(v) + ox(v), y * ky(v) + oy(v), v)
    if span is not None:
        s0, s1 = span[0] * H, span[1] * H; full = f; mid_, H0 = (s0 + s1) / 2, H; al = np.concatenate([[s0], al[(al > s0) & (al < s1)], [s1]]) - mid_; H = (s1 - s0) / 2; f = lambda a, v, g=full, o=mid_: g(np.asarray(a) + o, v)
    e = b * 1.3; step = step or max(2 * H / 26, b * 2); A = set(np.round(np.linspace(-H, H, max(3, int(2 * H / step) + 1)), 7)) | {float(round(x, 7)) for x in al if abs(x) < H - e} | {-H + e, H - e, -H, H}
    for c, sg in ((max(cut[0], cut[2]), -1), (max(cut[1], cut[3]), 1)):
        if c > 0: A |= {sg * (H - c * (1 - math.cos(q))) for q in np.linspace(0, math.pi / 2, nc + 1)}
    A = np.array(sorted(A)); keep = [0]
    for i in range(1, len(A)):
        if A[i] - A[keep[-1]] > b * .25: keep.append(i)
    if keep[-1] != len(A) - 1: keep[-1] = len(A) - 1
    A = A[keep]; n = A / H; lo = np.zeros(len(A)) if start is None else np.array([float(start(q)) for q in n]); hi = np.zeros(len(A)) if end is None else np.array([float(end(q)) for q in n])
    for (c, sd, tgt) in ((cut[0], -1, 0), (cut[1], 1, 0), (cut[2], -1, 1), (cut[3], 1, 1)):
        if c > 0:
            d = (A + H) if sd < 0 else (H - A); g = np.where(d < c, c - np.sqrt(np.maximum(c * c - (c - d) ** 2, 0)) if roundcut else c - d, 0); lo = lo + g if tgt == 0 else lo; hi = hi - g if tgt == 1 else hi
    q = np.unique(np.round(np.concatenate([[0, min(.2, e / L)], np.linspace(0, 1, nv + 1), [1 - min(.2, e / L), 1]]), 6)); q = q[np.concatenate([[True], np.diff(q) > .25 * min(.2, e / L)])]; q[-1] = 1; m, k = len(A), len(q)
    vv = v0 + lo[:, None] + (L + hi - lo)[:, None] * q[None]; G = f(np.repeat(A, k), vv.ravel()).reshape(m, k, 3); du = np.gradient(G, axis=0); dv = np.gradient(G, axis=1); N = norm(np.cross(du, dv)); down = np.zeros(3)
    c0 = G.reshape(-1, 3).mean(0); base = place(np.array([0.]), np.array([float(P[:, 1].min()) - abs(np.ptp(P[:, 1])) - .2 * H]), np.array([v0 + L / 2]))[0]; N = N if np.einsum('ijk,ijk->', N, G - base) > 0 else -N
    loop = [(i, 0) for i in range(m)] + [(m - 1, j) for j in range(1, k)] + [(i, k - 1) for i in range(m - 2, -1, -1)] + [(0, j) for j in range(k - 2, 0, -1)]; li = np.array(loop); B = G[li[:, 0], li[:, 1]]; NB = N[li[:, 0], li[:, 1]]; inn = G[np.clip(li[:, 0], 1, m - 2), np.clip(li[:, 1], 1, k - 2)]; Tn = norm(np.roll(B, -1, 0) - np.roll(B, 1, 0)); O = norm(np.cross(NB, Tn)); O = O if ((B - inn) * O).sum() > 0 else -O
    V = [G.reshape(-1, 3)]; W = [np.zeros(m * k)]; idx = li[:, 0] * k + li[:, 1]; W[0][idx] = .35; T = [_grid(m, k)]; o = m * k; prev = idx; nl = len(idx); rings = [(b * math.sin(a), b * (1 - math.cos(a)), 1. if s < seg else .3) for s, a in zip(range(1, seg + 1), np.linspace(0, math.pi / 2, seg + 1)[1:])] + [(b, t, 0.), (0., t, 0.), (-(1.5 * t if lip is None else lip), t, 0.)]
    for out, dn, w in rings:
        V.append(B + O * out - NB * dn); W.append(np.full(nl, w)); cur = np.arange(nl) + o; o += nl; p2, c2 = np.roll(prev, -1), np.roll(cur, -1); T.append(np.vstack([np.stack([prev, p2, c2], 1), np.stack([prev, c2, cur], 1)])); prev = cur
    if back: V.append((G - N * t).reshape(-1, 3)); W.append(np.zeros(m * k)); T.append(_grid(m, k, off=o)[:, ::-1])
    V = np.vstack(V); a, bb, cc = G[0, 0], G[1, 0], G[1, 1]; fl = np.dot(np.cross(V[T[0][:, 1]] - V[T[0][:, 0]], V[T[0][:, 2]] - V[T[0][:, 0]]), np.ones(3)) ; fn = np.cross(V[T[0][:, 1]] - V[T[0][:, 0]], V[T[0][:, 2]] - V[T[0][:, 0]]); same = np.einsum('ij,ij->', fn, N.reshape(-1, 3)[T[0][:, 0]]) > 0
    top = T[0] if same else T[0][:, ::-1]; rest = np.vstack(T[1:1 + len(rings)]); rn_ = np.cross(V[rest[:, 1]] - V[rest[:, 0]], V[rest[:, 2]] - V[rest[:, 0]]); half = len(rest) // len(rings); ref = np.concatenate([O, O]) + np.concatenate([NB, NB]) * .5; rest = rest if np.einsum('ij,ij->', rn_[:half], ref) > 0 else rest[:, ::-1]; Ts = [top, rest]
    if back: bk = T[-1]; bn = np.cross(V[bk[:, 1]] - V[bk[:, 0]], V[bk[:, 2]] - V[bk[:, 0]]); Ts.append(bk if np.einsum('ij,ij->', bn, N.reshape(-1, 3)[bk[:, 0] - (len(V) - m * k)]) < 0 else bk[:, ::-1])
    TT = np.vstack(Ts); ar = np.linalg.norm(np.cross(V[TT[:, 1]] - V[TT[:, 0]], V[TT[:, 2]] - V[TT[:, 0]]), axis=1); TT = TT[ar > 1e-15]; W = np.concatenate(W) * worn; U = np.zeros((len(V), 2)); U[:m * k] = np.stack([np.repeat(A, k), vv.ravel()], 1)
    sk = Skin(Piece(V, TT, weighted(V, TT), W, U), f); sk.half = H; sk.base = base; return sk

def stadium(r, l, n=9, k=.80):
    """Outline of a fork plate: round at the joint, running back l."""
    a = np.linspace(-90, 90, n); return [(r * math.cos(math.radians(t)), r * math.sin(math.radians(t))) for t in a] + [(-l, r * k), (-l - r * .25, r * .5), (-l - r * .25, -r * .5), (-l, -r * k)]
class Joint:
    """A moving part with its own place and turn. put() takes positions in the joint's space, in units of u metres."""
    def __init__(s, m, name, o, R=None, parent=None, u=.001):
        s.m, s.name, s.o, s.R, s.u = m, name, np.asarray(o, float), np.eye(3) if R is None else np.asarray(R), u; m.part(name, s.o * u, euler(s.R), parent.name if isinstance(parent, Joint) else parent)
    def put(s, piece, mat, at=(0, 0, 0), R=None, scale=1.0, wear=1.0, rnd=None): return s.m.add(piece, mat, (s.o + s.R @ np.asarray(at, float)) * s.u, R=s.R if R is None else s.R @ R, scale=np.asarray(scale) * s.u, part=s.name, wear=wear, rnd=rnd)
    def on(s, sk, a, v, piece, mat, lift=0.0, turn=0, wear=.6): p, F = sk.at(a, v, lift); return s.put(piece, mat, p, F @ rotm(90, 0, 0) @ rotm(0, turn, 0), wear=wear)
    def sub(s, name, at, R=None): return Joint(s.m, name, s.o + s.R @ np.asarray(at, float), s.R if R is None else s.R @ R, s, s.u)
    def fork(s, z, r, w, l, t, mat='graphite', cap='steel', capr=.52, y=0):
        """Two plates that hold the next joint, with turned pins."""
        P = prism(stadium(r, l), t, t * .28, 2)
        for sx in (-1, 1): s.put(P, mat, (sx * (w / 2 - t / 2), y, z), rotm(0, 90, 0)); s.put(pin(r * capr, t * .62), cap, (sx * (w / 2 - t * .1), y, z), rotm(0, 0, -90 * sx)); s.put(lathe([(r * capr * 1.24, 0), (r * capr * 1.24, t * .22), (r * capr, t * .22)], 20, 0), 'dark', (sx * (w / 2 - t * .05), y, z), rotm(0, 0, -90 * sx))

class ModX(Mod):
    """kit.Mod for things that are not a stretch of corridor. size sets how far corner shade reaches, in metres."""
    ORDER = ['pale', 'graphite', 'steel', 'dark', 'brass', 'copper', 'amber', 'rubber', 'foil', 'fibre', 'ceramic', 'gun', 'hull', 'hull_pale', 'winding', 'deck']      # same list in FineMats (HandRig.cs)
    def __init__(s, id, folder='props', seed=95, reach=.75, lift=.006, one=False): super().__init__(id, 0, seed, folder); s.reach, s.lift, s.one = reach, lift, one
    def save(s, bake=True, rays=28):
        """With one=True every part becomes a single surface called 'multi'; the surface number goes in vertex alpha, so a part is one draw call."""
        parts = {}
        for n, p in s.parts.items():
            if not p.by: continue
            V, N, C, U, G, o = [], [], [], [], {}, 0
            for m, lst in p.by.items():
                merge = s.one and m in s.ORDER; a = s.ORDER.index(m) / 255 if merge else 1.; g = 'multi' if merge else m
                for q, r, w in lst: V.append(q.V); N.append(q.N); U.append(q.U); C.append(np.stack([np.ones(len(q.V)), q.W * w, np.full(len(q.V), r), np.full(len(q.V), a)], 1)); G.setdefault(g, []).append(q.T + o); o += len(q.V)
            parts[n] = (np.vstack(V), None, np.vstack(N), np.vstack(C).astype(np.float32), np.vstack(U), [(g, np.vstack(t)) for g, t in G.items()])
        if bake: s._bake(parts, rays)
        d = os.path.join(OUT, s.folder); os.makedirs(d, exist_ok=True); tris = write_glb(os.path.join(d, s.id + '.glb'), parts, s.parts)
        if s.marks: json.dump(dict(id=s.id, length=0, markers=s.marks), open(os.path.join(d, s.id + '.json'), 'w'))
        print(f'{s.id}: {tris:,} triangles, {len(parts)} parts, {sum(len(p[5]) for p in parts.values())} surfaces, {os.path.getsize(os.path.join(d, s.id + ".glb")) / 1e6:.1f} MB, {time.time() - s.t0:.1f}s', flush=True); return tris
    def _bake(s, parts, rays=28, dist=None):
        from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
        dist = s.reach; VV, TT, o = [], [], 0
        for n, (V, T, N, C, U, G) in parts.items():
            g = [t for k, t in G if not k.startswith(('glass', 'glow'))]
            if n.endswith('-colonly') or not g: continue
            VV.append(V); TT.append(np.concatenate(g) + o); o += len(V)
        if not VV: return
        sc = rs.EmbreeScene(); A = np.vstack(VV).astype(np.float32); TriangleMesh(sc, A[np.vstack(TT)].astype(np.float32)); g = np.random.default_rng(1); i = np.arange(rays) + .5; ph = i * 2.399963; z = np.sqrt(1 - i / rays); rr = np.sqrt(i / rays); D0 = np.stack([np.cos(ph) * rr, np.sin(ph) * rr, z], 1)
        for n, (V, T, N, C, U, G) in parts.items():
            if n.endswith('-colonly'): continue
            hit = np.zeros(len(V), np.float32); up = np.where(np.abs(N[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]); X = np.cross(up, N); X /= np.linalg.norm(X, axis=1, keepdims=True) + 1e-9; Y = np.cross(N, X); O = (V + N * s.lift).astype(np.float32); turn = g.random(len(V)) * tau
            for d in D0:
                a, b = d[0] * np.cos(turn) - d[1] * np.sin(turn), d[0] * np.sin(turn) + d[1] * np.cos(turn); Dr = (X * a[:, None] + Y * b[:, None] + N * d[2]).astype(np.float32); t = sc.run(O, Dr, query='DISTANCE', dists=np.full(len(V), dist, np.float32)); hit += np.where(t < dist, 1 - (t / dist) ** 1.4 * .6, 0)
            C[:, 0] = np.clip(1 - hit / rays * 1.12, .02, 1) ** 1.05

"""
Tools for Noah's room.
  grain()    lays a picture (wood, cloth) along a piece's own axis, in metres
  tess()     cuts big faces small enough to carry baked light
  clip()     cuts a piece with a plane
  Room       a Mod that also bakes light: strips, lamps and windows, with soft shadows and what the walls throw back
Baked light goes out in four groups, so the game can turn each up and down:
  UV2.x ceiling and wall strips   UV2.y the shelves   CUSTOM0.x the bed   CUSTOM0.y the windows
"""
from parts_port import *
import kit as _k

# ---------------------------------------------------------------- pictures on pieces
def grain(p, along=0, g=None, u0=None, v0=None):
    """UV in metres: u runs along one of the piece's own axes. Faces that point different ways get their own points, so nothing smears round an edge."""
    V, T = p.V, p.T; n = np.abs(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])); k = n.argmax(1); q, inv = np.unique(T.astype(np.int64) * 3 + k[:, None], return_inverse=True); vi, ki = q // 3, q % 3; P = V[vi]; rest = [i for i in range(3) if i != along]
    u = np.where(ki == along, P[:, rest[0]] * .15, P[:, along]); v = np.where(ki == along, P[:, rest[1]], np.where(ki == rest[0], P[:, rest[1]], P[:, rest[0]])) + ki * .2
    if g is not None: u0 = g.random() * 1.6 if u0 is None else u0; v0 = (g.integers(4) + .5) * .2 if v0 is None else v0
    return Piece(P, inv.reshape(-1, 3), p.N[vi], p.W[vi], np.stack([u + (u0 or 0), v + (v0 or 0)], 1))
def tess(p, L=.14, rounds=9):
    """Halve every edge longer than L, everywhere at once, so no seams open."""
    V, T, N, W, U = p.V.astype(np.float64), p.T.astype(np.int64), p.N.astype(np.float64), p.W.astype(np.float64), p.U.astype(np.float64)
    for _ in range(rounds):
        E = np.sort(np.stack([T, np.roll(T, -1, 1)], -1), -1); key = E[..., 0] * len(V) + E[..., 1]; q, inv = np.unique(key, return_inverse=True); inv = inv.reshape(-1, 3); a, b = q // len(V), q % len(V); long = np.linalg.norm(V[a] - V[b], axis=1) > L
        if not long.any(): break
        idx = np.full(len(q), -1); idx[long] = len(V) + np.arange(long.sum()); a, b = a[long], b[long]; V, N, W, U = (np.concatenate([x, (x[a] + x[b]) / 2]) for x in (V, N, W, U)); M = idx[inv]; c = (M >= 0).sum(1); out = [T[c == 0]]
        s = c == 3; t, h = T[s], M[s]; out += [np.stack(x, 1) for x in ((t[:, 0], h[:, 0], h[:, 2]), (h[:, 0], t[:, 1], h[:, 1]), (h[:, 2], h[:, 1], t[:, 2]), (h[:, 0], h[:, 1], h[:, 2]))]
        s = c == 1; t, h = T[s], M[s]; r = (h >= 0).argmax(1); i = np.arange(len(t)); A, B, C, m_ = t[i, r], t[i, (r + 1) % 3], t[i, (r + 2) % 3], h[i, r]; out += [np.stack(x, 1) for x in ((A, m_, C), (m_, B, C))]
        s = c == 2; t, h = T[s], M[s]; r = (h < 0).argmax(1); i = np.arange(len(t)); A, B, C, m1, m2 = t[i, r], t[i, (r + 1) % 3], t[i, (r + 2) % 3], h[i, (r + 1) % 3], h[i, (r + 2) % 3]; out += [np.stack(x, 1) for x in ((A, B, m1), (A, m1, m2), (m2, m1, C))]
        T = np.vstack(out)
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12; return Piece(V, T, N, W, U)
def clip(p, at, n):
    """Keep what lies on the side n points to. The cut is left open."""
    if p is None: return None
    V, T = p.V.astype(np.float64), p.T; d = (V - np.asarray(at, float)) @ unit(n); s = d[T] >= 0; c = s.sum(1); V, N, W, U = V, p.N.astype(np.float64), p.W.astype(np.float64), p.U.astype(np.float64); out = [T[c == 3]]; add = []; base = len(V)
    def cut(i, j):
        nonlocal base; t = (d[i] / (d[i] - d[j]))[:, None]; add.append(tuple(x[i] * (1 - t) + x[j] * t if x.ndim > 1 else x[i] * (1 - t[:, 0]) + x[j] * t[:, 0] for x in (V, N, W, U))); r = base + np.arange(len(i)); base += len(i); return r
    for k in (1, 2):
        q = T[c == k]
        if not len(q): continue
        r = (s[c == k] == (k == 1)).argmax(1); i = np.arange(len(q)); A, B, C = q[i, r], q[i, (r + 1) % 3], q[i, (r + 2) % 3]; ab, ac = cut(A, B), cut(A, C); out += [np.stack([A, ab, ac], 1)] if k == 1 else [np.stack([ab, B, C], 1), np.stack([ab, C, ac], 1)]
    if add: V, N, W, U = (np.concatenate([x] + [a[i] for a in add]) for i, x in enumerate((V, N, W, U)))
    T = np.vstack(out)
    if not len(T): return None
    u, inv = np.unique(T, return_inverse=True); return Piece(V[u], inv.reshape(-1, 3), N[u], W[u], U[u])
def plan_uv(p, a=0, b=2, k=1.0): return Piece(p.V, p.T, p.N, p.W, np.stack([p.V[:, a], p.V[:, b]], 1) * k)
def offset(P, d):
    """Move an open 2D line sideways (to its left) by d, with clean corners."""
    P = np.asarray(P, float); e = np.diff(P, axis=0); n = np.stack([-e[:, 1], e[:, 0]], 1) / np.linalg.norm(e, axis=1, keepdims=True); m = np.vstack([n[:1], n[:-1] + n[1:], n[-1:]]); m /= np.linalg.norm(m, axis=1, keepdims=True); c = np.concatenate([[1], (m[1:-1] * n[1:]).sum(1), [1]]); return P + m * (d / c)[:, None]
def strip2(P, d0, d1): return np.vstack([offset(P, d0), offset(P, d1)[::-1]])
def sub(P, L, closed=True, w=None):
    """Put points on long edges, and only there."""
    P = np.asarray(P, float); out, ww = [], []
    for i in range(len(P) if closed else len(P) - 1): a, b = P[i], P[(i + 1) % len(P)]; n = max(1, int(math.ceil(np.linalg.norm(b - a) / L - 1e-6))); out += [a + (b - a) * k / n for k in range(n)]; ww += [w[i] if w is not None else 0.] + [0.] * (n - 1)
    if not closed: out.append(P[-1]); ww.append(0.)
    return (np.array(out), np.array(ww)) if w is not None else np.array(out)
def _axis(H, b, L): n = max(1, int(math.ceil(2 * (H - b) / L - 1e-6))); return np.concatenate([[-H], np.linspace(-(H - b), H - b, n + 1), [H]])
def gbox(x, y, z, b=.006, L=.32, along=None, g=None):
    """A block with rounded edges on an even grid: L is the longest step, one number or one per axis. With `along`, the wood or cloth picture runs that way."""
    H = np.array([x, y, z]) / 2; b = min(b, H.min() * .9); L = np.ones(3) * L; C = [_axis(H[i], b, L[i]) for i in range(3)]; out = []; u0, v0 = (g.random() * 1.6, (g.integers(4) + .5) * .2) if g is not None else (0, 0)
    for ax in range(3):
        i, j = (ax + 1) % 3, (ax + 2) % 3
        for s in (-1, 1):
            A, B = np.meshgrid(C[i], C[j], indexing='ij'); P = np.zeros(A.shape + (3,)); P[..., ax] = s * H[ax]; P[..., i] = A; P[..., j] = B; core = np.clip(P, -(H - b), H - b); v = P - core; n = v / np.linalg.norm(v, axis=-1, keepdims=True); Q = core + n * b; q = grid(Q, W=((np.abs(v) > 1e-7).sum(-1) > 1) * 1., flip=s > 0); q.N = n.reshape(-1, 3).astype(np.float32)
            if along is not None: r = [k for k in range(3) if k != along]; k = [c for c in range(3) if c not in (ax, along)][0]; q.U = np.stack([Q[..., r[0]] * .15 + u0, Q[..., r[1]] + v0] if ax == along else [Q[..., along] + u0, Q[..., k] + v0 + ax * .2], -1).reshape(-1, 2).astype(np.float32)
            else: q.U = np.stack([Q[..., i], Q[..., j]], -1).reshape(-1, 2).astype(np.float32)
            out.append(q)
    return join(*out)
def gprism(poly, depth, b=.008, L=.32, Ld=None, cap=.34, seg=2, rc=None):
    """Any outline pushed out along z with every edge rounded, on an even grid."""
    from mathutils.geometry import tessellate_polygon; from mathutils import Vector
    b = min(b, depth * .45); Q, w = fillet(ccw(poly), rc or b * 1.3, seg, True); keep = np.linalg.norm(Q - np.roll(Q, 1, 0), axis=1) > 1e-6; Q, w = Q[keep], w[keep]; Q, w = sub(Q, L, True, w); e = np.roll(Q, -1, 0) - Q; ln = np.linalg.norm(e, axis=1, keepdims=True); en = np.stack([e[:, 1], -e[:, 0]], 1) / ln; N = en * ln ** 2 + np.roll(en * ln ** 2, 1, 0); N /= np.linalg.norm(N, axis=1, keepdims=True); d = depth / 2; k = 1 - math.sqrt(.5); nd = max(1, int(math.ceil((depth - 2 * b) / (Ld or L) - 1e-6)))
    lev = [(-d, b, 0, -1, 0), (-d + b * k, b * k, .7071, -.7071, 1)] + [(z, 0, 1, 0, 0) for z in np.linspace(-d + b, d - b, nd + 1)] + [(d - b * k, b * k, .7071, .7071, 1), (d, b, 0, 1, 0)]; V = np.stack([np.column_stack([Q - N * o, np.full(len(Q), z)]) for z, o, _, _, _ in lev]); NN = np.stack([np.column_stack([N * a, np.full(len(Q), c)]) for _, _, a, c, _ in lev]); W = np.stack([np.maximum(np.full(len(Q), float(m)), w) for *_, m in lev]); per = np.concatenate([[0], np.cumsum(ln[:-1, 0])]); U = np.stack([np.column_stack([per, np.full(len(Q), z)]) for z, *_ in lev]); s = grid(V, False, True, W, True, U.reshape(-1, 2)); s.N = NN.reshape(-1, 3).astype(np.float32)
    if (np.cross(s.V[s.T[:, 1]] - s.V[s.T[:, 0]], s.V[s.T[:, 2]] - s.V[s.T[:, 0]]) * s.N[s.T].sum(1)).sum() < 0: s.T = s.T[:, ::-1]
    R = Q - N * b; T = np.array(tessellate_polygon([[Vector((*p, 0)) for p in R]])); a = np.cross(R[T[:, 1]] - R[T[:, 0]], R[T[:, 2]] - R[T[:, 0]]) if False else (R[T[:, 1]] - R[T[:, 0]])[:, 0] * (R[T[:, 2]] - R[T[:, 0]])[:, 1] - (R[T[:, 1]] - R[T[:, 0]])[:, 1] * (R[T[:, 2]] - R[T[:, 0]])[:, 0]; T = np.where(a[:, None] > 0, T, T[:, ::-1]); out = [s]
    for z, f in ((-d, -1), (d, 1)): c = Piece(np.column_stack([R, np.full(len(R), z)]), T if f > 0 else T[:, ::-1], np.tile([0, 0, f], (len(R), 1)), None, R); out.append(tess(c, cap) if cap else c)
    return join(*out)
def bar(P, d0, d1, wide, **k): return gprism(strip2(P, d0, d1), wide, **k)
def pad(w, h, t=.031, step=.13, seed=0, g=None, lump=.0035):
    """Cloth stretched over a board: a low cushion with a tight edge."""
    ed = np.array([0, .003, .010, .024, .055]); ax = lambda s: np.concatenate([-s / 2 + ed, np.linspace(-s / 2 + ed[-1], s / 2 - ed[-1], max(2, int(math.ceil((s - 2 * ed[-1]) / step)) + 1))[1:-1], s / 2 - ed[::-1]]); x, y = np.meshgrid(ax(w), ax(h)); f = lambda e: np.clip(1 - (1 - np.clip(e / .055, 0, 1)) ** 2.6, 0, 1) ** .6; e = f(w / 2 - np.abs(x)) * f(h / 2 - np.abs(y)); z = t * e * (.80 + .20 * np.clip(1 - (2 * x / w) ** 2, 0, 1) * np.clip(1 - (2 * y / h) ** 2, 0, 1)); P = np.stack([x, y, z], -1); P[..., 2] += noise3(P, 4.0, seed).reshape(z.shape) * lump * e; o = (g.random(), g.random()) if g is not None else (0, 0); return grid(P, U=np.stack([x.ravel() + o[0], y.ravel() + o[1]], 1))
def slab(w, h, d, r=.05, puff=.02, n=14, seams=(), depth=.010, wide=.012, lump=.004, seed=0, e=2.6):
    """A stuffed cushion, whole: rounded all over, swollen in the middle of its broad faces, with stitched grooves. seams are (axis, place) lines on both broad faces: axis 0 runs across x."""
    q = np.linspace(-1, 1, n); f = np.sign(q) * (1 - (1 - np.abs(q)) ** 1.5); G = []
    for ax in range(3):
        for sg in (-1, 1): A, B = np.meshgrid(f, f, indexing='ij'); c = np.zeros((n, n, 3)); c[..., ax] = sg; c[..., (ax + 1) % 3] = A; c[..., (ax + 2) % 3] = B; G.append((c, sg < 0))
    H = np.array([w, h, d]) / 2; r = min(r, H.min() * .98); out = []
    for c, fl in G:
        P = c * H; core = np.clip(P, -(H - r), H - r); v = P - core; k = np.linalg.norm(v, axis=-1, keepdims=True); on = k[..., 0] > 1e-9; v = np.where(k > 1e-9, v / np.maximum(k, 1e-9), 0); P = np.where(on[..., None], core + v * r, P); a, b = P[..., 0] / H[0], P[..., 1] / H[1]; sw = np.clip(1 - np.abs(a) ** e, 0, 1) * np.clip(1 - np.abs(b) ** e, 0, 1); z = np.sign(P[..., 2]) * np.clip(np.abs(P[..., 2]) / H[2], 0, 1) ** 2; P[..., 2] += z * sw * puff
        side = np.sign(P[..., 0]) * np.clip(np.abs(a), 0, 1) ** 8 * np.clip(1 - np.abs(b) ** 3, 0, 1) * np.clip(1 - np.abs(P[..., 2] / H[2]) ** 2, 0, 1); P[..., 0] += side * puff * .45; side = np.sign(P[..., 1]) * np.clip(np.abs(b), 0, 1) ** 8 * np.clip(1 - np.abs(a) ** 3, 0, 1) * np.clip(1 - np.abs(P[..., 2] / H[2]) ** 2, 0, 1); P[..., 1] += side * puff * .45
        for ax, at in seams: g_ = np.exp(-((P[..., ax] - at) / wide) ** 2) + .55 * np.exp(-((P[..., ax] - at) / (wide * 4.5)) ** 2); P[..., 2] -= z * depth * g_
        P[..., 2] += z * noise3(P, 6.5, seed).reshape(n, n) * lump; out.append(grid(P, flip=fl))
    p = join(*out); key = np.round(p.V / 1e-4).astype(np.int64); _, idx, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); V = p.V[idx]; T = inv.reshape(-1)[p.T]; T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]; N = _k.weighted(V, T);
    if (N * V).sum(1).mean() < 0: T = T[:, ::-1]; N = -N
    return Piece(V, T, N, None, V[:, [0, 1]])

class Face:
    """A flat wall to build on: a to the right as you face it, b up, c into the room."""
    def __init__(s, m, at, normal): s.m, s.o, s.R = m, np.asarray(at, float), facing(normal)
    def __call__(s, a, b, c=0): return s.o + s.R @ np.array([a, b, c], float)
    def add(s, piece, mat, a=0, b=0, c=0, R=None, **k): return s.m.add(piece, mat, at=s(a, b, c), R=s.R if R is None else s.R @ R, **k)
    def panel(s, w, h, a, b, c=0, **k): s.m.panel(w, h, s(a, b, c), R=s.R, **k)
    def bolts(s, pts, r=.012, h=.008, mat='brass'): s.m.bolts([s(*p) for p in pts], s.R @ [0, 0, 1], r, h, mat)
    def cloth(s, w, h, a, b, c=0, frame=.055, cut=.03, mat='cloth.wall', trim='copper', fmat='graphite.beam', seed=0, depth=.045, step=.13):
        """An upholstered panel sunk in a metal frame, with a thin line of copper where they meet. cut is one corner or four (bottom left, bottom right, top right, top left)."""
        cut = np.ones(4) * cut; Q = sub(oct_soft(w - frame * 2, h - frame * 2, np.maximum(cut - frame * .6, .010), .010), .4); R = s.R; at = s(a, b, c)
        s.m.add(framed(Q, [(0, 0), (frame, 0), (frame, depth), (frame * .35, depth), (0, depth * .62)], .006, 2), fmat, at, R=R); s.m.add(framed(Q, [(-.007, .0), (.001, .0), (.001, depth * .5), (-.007, depth * .5)], .002, 1), trim, at, R=R); W_, H_ = w - frame * 2 + .012, h - frame * 2 + .012; p = pad(W_, H_, .031, step, seed, s.m.rng)
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
            if cut[k] > .05: e = cut[k] - frame * .6; p = clip(p, (sx * (W_ / 2 - e / 2), sy * (H_ / 2 - e / 2), 0), (-sx, -sy, 0))
        s.m.add(p, mat, at, R=R)

# ---------------------------------------------------------------- the room, with its light
ALBEDO = dict(cloth=.17, wood=.11, leather=.09, rug=.20, deck=.06, graphite=.055, dark=.03, steel=.12, brass=.16, copper=.14, black=.0, rubber=.02, gun=.08, ceramic=.5, screen=.02, pale=.25, paper=.42, book=.10)
ALIAS = {'dark': 'dark.room', 'steel': 'steel.room', 'graphite': 'graphite.room', 'brass': 'brass.room', 'gun': 'gun.room', 'copper': 'copper.room', 'pale': 'pale.room', 'rubber': 'rubber.room'}
class Room(Mod):
    def __init__(s, *a, **k): super().__init__(*a, **k); s.src = []; s.panes = []; s.shut = []; s.fine = None; s.quick = False
    def add(s, piece, mat, at=(0, 0, 0), rot=None, R=None, scale=1.0, part=None, rnd=None, wear=1.0, mirror=False, fine=None):
        if piece is None: return None
        f = s.fine if fine is None else fine
        if f and not mat.startswith(('glow', 'glass')): piece = tess(piece, f)
        return super().add(piece, ALIAS.get(mat, mat), at, rot, R, scale, part, rnd, wear, mirror)
    # ---- lamps
    def strip(s, a, b, down, group, power=1.0, w=.014, reach=2.6, part=None, mat=None, step=.09, socket=True, h=.008, face=None):
        """A line of warm light from a to b that shines along `down`. power is per metre."""
        a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; L = np.linalg.norm(d); ray = unit(down); f = ray if face is None else unit(face); x = unit(d); y = np.cross(f, x); R = np.column_stack([x, y, f]); c = (a + b) / 2; old = s.cur; name = part or 'glow_' + ('ceil', 'shelf', 'bed', 'sky')[group]
        if name not in s.parts: s.part(name)
        s.cur = name; mat = mat or 'glow_lamp.' + ('ceil', 'shelf', 'bed', 'sky')[group]; super().add(rbox(L, w, h, .003, 1), mat, c + f * h * .5, R=R); s.cur = old
        if socket: s.add(rbox(L + .018, w + .016, .010, .002, 1), 'dark', c - f * .004, R=R)
        n = max(1, int(round(L / step))); t = (np.arange(n) + .5) / n; s.light(a + d * t[:, None] + f * (h + .004), ray, group, power * L / n, reach)
    def light(s, P, d, group, power=1.0, reach=3.0, soft=.05):
        P = np.asarray(P, float).reshape(-1, 3); D = None if d is None else np.broadcast_to(unit(d), P.shape); s.src.append((P, D, group, power, reach, soft))
    def pane(s, C, U, V, n, nu=6, nv=6, power=1.0): s.panes.append((np.asarray(C, float), np.asarray(U, float), np.asarray(V, float), unit(n), nu, nv, power))
    # ---- saving
    def save(s, bake=True, rays=64, bounces=2, still=('body',), block=()):
        parts = {}
        for n, p in s.parts.items():
            if not p.by: continue
            V, T, N, C, U, G, o = [], [], [], [], [], [], 0
            for mt, lst in p.by.items():
                ts = []
                for q, r, w in lst: V.append(q.V); N.append(q.N); U.append(q.U); C.append(np.stack([np.ones(len(q.V)), q.W * w, np.full(len(q.V), r), np.ones(len(q.V))], 1)); ts.append(q.T + o); o += len(q.V)
                G.append((mt, np.vstack(ts)))
            parts[n] = (np.vstack(V), None, np.vstack(N), np.vstack(C).astype(np.float32), np.vstack(U), G)
        L = s._glow(parts, rays, bounces, still, block) if bake else {}
        d = os.path.join(OUT, s.folder); os.makedirs(d, exist_ok=True); tris = write_glb2(os.path.join(d, s.id + '.glb'), parts, s.parts, L); json.dump(dict(id=s.id, length=s.L, markers=s.marks), open(os.path.join(d, s.id + '.json'), 'w'))
        print(f'{s.id}: {tris:,} triangles, {len(parts)} parts, {len(s.marks)} markers, {os.path.getsize(os.path.join(d, s.id + ".glb")) / 1e6:.1f} MB, {time.time() - s.t0:.1f}s', flush=True); return tris
    def _glow(s, parts, rays, bounces, still, block):
        """Light on every point: straight from the lamps and windows, then what the room throws back. Also the shade in corners."""
        from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
        t0 = time.time(); VV, NN, TT, AL, own, o = [], [], [], [], {}, 0; skip = ('glass', 'glow')
        for n, (V, _, N, C, U, G) in parts.items():
            if n.endswith('-colonly') or n.startswith('glow_') or not (n in still or n in block or n.startswith(tuple(block) or ('\0',))): continue
            K = [(mt, t) for mt, t in G if not mt.startswith(skip)]
            if not K: continue
            own[n] = (o, len(V)); a = np.full(len(V), .1, np.float32)
            for mt, t in K: a[np.unique(t)] = ALBEDO.get(mt.split('.')[0], .1) if mt not in ALBEDO else ALBEDO[mt]
            VV.append(V); NN.append(N); AL.append(a); TT.append(np.vstack([t for _, t in K]) + o); o += len(V)
        real = o
        for q in s.shut: VV.append(q.V); NN.append(q.N); AL.append(np.full(len(q.V), .05, np.float32)); TT.append(q.T + o); o += len(q.V)        # things that stop light but belong to other models, such as a shut door
        V = np.vstack(VV).astype(np.float32); N = np.vstack(NN).astype(np.float32); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9; T = np.vstack(TT).astype(np.int64); A = np.concatenate(AL); sc = rs.EmbreeScene(); TriangleMesh(sc, V[T].astype(np.float32)); E = np.zeros((len(V), 4), np.float32); O = V + N * .004; g = np.random.default_rng(3); cnt = 0
        cell = 1.0; lo = V.min(0) - .01; ci = np.floor((V - lo) / cell).astype(np.int64); dim = ci.max(0) + 1; key = (ci[:, 0] * dim[1] + ci[:, 1]) * dim[2] + ci[:, 2]; order = np.argsort(key, kind='stable'); start = np.searchsorted(key[order], np.arange(dim.prod() + 1))
        def around(p, r):
            a, b = np.maximum(np.floor((p - r - lo) / cell).astype(int), 0), np.minimum(np.floor((p + r - lo) / cell).astype(int), dim - 1); L = [order[start[(x * dim[1] + y) * dim[2] + a[2]]:start[(x * dim[1] + y) * dim[2] + b[2] + 1]] for x in range(a[0], b[0] + 1) for y in range(a[1], b[1] + 1)]; return np.concatenate(L) if L else np.zeros(0, int)
        def lit(k, p, dirn, f_, grp):
            nonlocal cnt
            d = p - O[k]; r2 = (d * d).sum(1); r = np.sqrt(r2) + 1e-6; u = d / r[:, None]; f = np.clip((u * N[k]).sum(1), 0, 1) * f_(r2, r, u); q = f > 1.5e-4; k, u, r, f = k[q], u[q], r[q], f[q]
            if len(k): hit = sc.run(O[k], u.astype(np.float32), query='OCCLUDED', dists=np.maximum(r - .012, .001).astype(np.float32)); E[k[hit < 0], grp] += f[hit < 0] / math.pi; cnt += len(k)
        for P, D, grp, pw, reach, soft in s.src:
            for i in range(len(P)): dn = None if D is None else D[i]; lit(around(P[i], reach), P[i], dn, lambda r2, r, u: pw / (r2 + soft * soft) * np.clip(1 - (r / reach) ** 4, 0, 1) ** 2 * (1 if dn is None else np.clip(-(u @ dn), 0, 1)), grp)
        every = np.arange(len(V))
        for C, U, W, n, nu, nv, pw in s.panes:
            ar = np.linalg.norm(U) * np.linalg.norm(W) * 4 / (nu * nv)
            for i in range(nu):
                for j in range(nv): lit(every, C + U * ((i + .5) / nu * 2 - 1) + W * ((j + .5) / nv * 2 - 1), n, lambda r2, r, u: np.clip(-(u @ n), 0, 1) / (r2 + .06) * pw * ar, 3)
        t1 = time.time()
        def basis(n): up = np.where(np.abs(n[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]); X = np.cross(up, n); X /= np.linalg.norm(X, axis=1, keepdims=True) + 1e-9; return X, np.cross(n, X)
        def fan(k): i = np.arange(k) + .5; ph = i * 2.399963; z = np.sqrt(1 - i / k); rr = np.sqrt(i / k); return np.stack([np.cos(ph) * rr, np.sin(ph) * rr, z], 1)
        def dirs(X, Y_, n, d, ct, st): a, c = d[0] * ct - d[1] * st, d[0] * st + d[1] * ct; return (X * a[:, None] + Y_ * c[:, None] + n * d[2]).astype(np.float32)
        # shade in corners, for every point
        X, Yy = basis(N); turn = g.random(len(V)) * tau; ct, st = np.cos(turn), np.sin(turn); occ = np.zeros(len(V), np.float32); nr = 14 if s.quick else 26
        for d in fan(nr): t = sc.run(O.astype(np.float32), dirs(X, Yy, N, d, ct, st), query='DISTANCE', dists=np.full(len(V), .75, np.float32)); occ += np.where(t < .75, 1 - (t / .75) ** 1.4 * .6, 0)
        occ *= rays / nr; total = E.copy(); last = E.copy()
        # what the room throws back changes slowly: work it out once for each hand's breadth and each way of facing
        kq = np.concatenate([np.floor(V / .09).astype(np.int64), np.round(N * 1.6).astype(np.int64)], 1); _, first, grp = np.unique(kq, axis=0, return_index=True, return_inverse=True); grp = grp.reshape(-1); m_ = len(first); cn = np.bincount(grp, minlength=m_)[:, None]; mean = lambda x: np.stack([np.bincount(grp, x[:, c], m_) for c in range(x.shape[1])], 1) / cn; vp = first; nn = N[vp]; oo = O[vp].astype(np.float32); X, Yy = basis(nn); turn = g.random(m_) * tau; ct, st = np.cos(turn), np.sin(turn)
        for b in range(bounces):
            src = last * A[:, None]; got = np.zeros((m_, 4), np.float32)
            for d in fan(rays): h = sc.run(oo, dirs(X, Yy, nn, d, ct, st), output=True); pid = h['primID']; q = np.nonzero(pid >= 0)[0]; t = T[pid[q]]; u, v = h['u'][q][:, None], h['v'][q][:, None]; got[q] += src[t[:, 0]] * (1 - u - v) + src[t[:, 1]] * u + src[t[:, 2]] * v
            last = (got / rays)[grp]; total += last
        # a little smoothing between neighbours that face the same way
        e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); ok = (N[e[:, 0]] * N[e[:, 1]]).sum(1) > .93; e = e[ok]; w = np.ones(len(V)) + np.bincount(e[:, 0], minlength=len(V)) * .5 + np.bincount(e[:, 1], minlength=len(V)) * .5
        for _ in range(3): sm = np.stack([total[:, c] + np.bincount(e[:, 0], total[e[:, 1], c], len(V)) * .5 + np.bincount(e[:, 1], total[e[:, 0], c], len(V)) * .5 for c in range(4)], 1); total = total * .35 + sm / w[:, None] * .65
        total = total.astype(np.float32); print(f'  {m_:,} patches', end='')
        shade = np.clip(1 - occ / rays * 1.12, .02, 1) ** 1.05; out = {}
        for n, (o0, k) in own.items():
            parts[n][3][:, 0] = shade[o0:o0 + k]; out[n] = total[o0:o0 + k] if n in still else None
            for mt, t in parts[n][5]:
                if mt.endswith('.ship'): i = np.unique(t); parts[n][3][i, 0] = .55 + .45 * parts[n][3][i, 0]      # a small thing full of corners would go black
        print(f'  light: {len(V):,} points, {cnt / 1e6:.1f}M rays from lamps in {t1 - t0:.0f}s, {bounces} bounces in {time.time() - t1:.0f}s; middle values {np.round(np.percentile(total, 90, axis=0), 3)}', flush=True); return out

def write_glb2(path, parts, info, light):
    """kit.write_glb, with the baked light as a second and third pair of UVs."""
    buf, views, acc, meshes, nodes, mats, mi = [], [], [], [], [], [], {}; off = 0; tris = 0
    def put(a, target, ctype, typ, mm=False, normd=False):
        nonlocal off
        b = a.tobytes(); b += b'\0' * (-len(b) % 4); views.append(dict(buffer=0, byteOffset=off, byteLength=len(b), target=target)); buf.append(b); off += len(b); e = dict(bufferView=len(views) - 1, componentType=ctype, count=len(a), type=typ)
        if mm: e['min'], e['max'] = a.min(0).tolist(), a.max(0).tolist()
        if normd: e['normalized'] = True
        acc.append(e); return len(acc) - 1
    order = list(parts); idx = {n: i for i, n in enumerate(order)}
    for n in order:
        V, _, N, C, U, G = parts[n]; p = info[n]; Rw, pw = p.R, p.p; V2 = ((V - pw) @ Rw).astype(np.float32); N2 = (N @ Rw).astype(np.float32); N2 /= np.linalg.norm(N2, axis=1, keepdims=True) + 1e-9; pr = []; E = light.get(n)
        for m, T in G:
            if m not in mi: mi[m] = len(mats); mats.append(dict(name=m, pbrMetallicRoughness=dict(metallicFactor=0, roughnessFactor=.5)))
            u, inv = np.unique(T, return_inverse=True); inv = inv.reshape(-1).astype(np.uint32); tris += len(T); at = dict(POSITION=put(V2[u], 34962, 5126, 'VEC3', True), NORMAL=put(N2[u], 34962, 5126, 'VEC3')); at['TEXCOORD_0'] = put(U[u].astype(np.float32), 34962, 5126, 'VEC2')
            if E is not None: at['TEXCOORD_1'] = put(E[u][:, :2].astype(np.float32), 34962, 5126, 'VEC2'); at['TEXCOORD_2'] = put(E[u][:, 2:].astype(np.float32), 34962, 5126, 'VEC2')
            at['COLOR_0'] = put((np.clip(C[u], 0, 1) * 255 + .5).astype(np.uint8), 34962, 5121, 'VEC4', normd=True); pr.append(dict(attributes=at, indices=put(inv, 34963, 5125, 'SCALAR'), material=mi[m]))
        meshes.append(dict(name=n, primitives=pr)); nd = dict(name=n, mesh=len(meshes) - 1); par = info[n].parent
        if par in idx: q = info[par]; t = q.R.T @ (p.p - q.p); Rl = q.R.T @ p.R
        else: t, Rl = p.p, p.R
        if np.abs(t).max() > 1e-6: nd['translation'] = [float(v) for v in t]
        if np.abs(Rl - np.eye(3)).max() > 1e-6: nd['rotation'] = quat(Rl)
        nodes.append(nd)
    roots = []
    for i, n in enumerate(order):
        par = info[n].parent
        if par in idx: nodes[idx[par]].setdefault('children', []).append(i)
        else: roots.append(i)
    g = dict(asset=dict(version='2.0', generator='Ascension kit'), scene=0, scenes=[dict(nodes=roots)], nodes=nodes, meshes=meshes, materials=mats, accessors=acc, bufferViews=views, buffers=[dict(byteLength=off)]); js = json.dumps(g, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4); bb = b''.join(buf)
    with open(path, 'wb') as f: f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(bb))); f.write(struct.pack('<II', len(js), 0x4E4F534A)); f.write(js); f.write(struct.pack('<II', len(bb), 0x004E4942)); f.write(bb)
    return tris

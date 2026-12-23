"""
The modelling kit for Ascension. Everything is in Godot space: metres, x starboard, y up, z towards the stern.
Pieces are small meshes with smooth weighted normals and a wear mask on every bevel.
A Mod collects pieces, bakes corner shade, and writes a GLB plus a JSON of markers.

    from kit import *
    m = Mod('gyroscope', 14)
    m.add(rbox(1, .4, .6, b=.02), 'pale', at=(1.4, .2, 3))
    m.save()
"""
import bpy, bmesh, numpy as np, math, json, os, struct, sys, time
from functools import lru_cache
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', 'assets', 'models')
tau = math.tau

# ---------------------------------------------------------------- maths
def rotm(rx=0, ry=0, rz=0):
    """Godot's YXZ Euler order, in degrees."""
    a, b, c = np.radians([rx, ry, rz]); X = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
    Y = np.array([[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]]); Z = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]])
    return Y @ X @ Z
def unit(v): v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)
def look(d, up=(0, 1, 0)):
    """Rotation matrix whose +Y axis points along d (pieces such as lathes and bolts stand along +Y)."""
    y = unit(d); u = np.asarray(up, float); u = np.array([1., 0, 0]) if abs(y @ unit(u)) > .97 else u
    x = unit(np.cross(u, y)); return np.column_stack([x, y, np.cross(x, y)])
def euler(R):
    """Matrix to Godot YXZ degrees."""
    x = math.asin(np.clip(-R[1, 2], -1, 1)); return tuple(np.degrees([x, math.atan2(R[0, 2], R[2, 2]), math.atan2(R[1, 0], R[1, 1])]))

# ---------------------------------------------------------------- pieces
class Piece:
    __slots__ = ('V', 'T', 'N', 'W', 'U')
    def __init__(s, V, T, N=None, W=None, U=None):
        s.V = np.asarray(V, np.float32).reshape(-1, 3); s.T = np.asarray(T, np.int32).reshape(-1, 3)
        s.N = weighted(s.V, s.T) if N is None else np.asarray(N, np.float32); s.W = np.zeros(len(s.V), np.float32) if W is None else np.asarray(W, np.float32)
        s.U = np.zeros((len(s.V), 2), np.float32) if U is None else np.asarray(U, np.float32)
    def moved(s, at=(0, 0, 0), R=None, scale=1.0):
        sc = np.asarray(scale, float) * np.ones(3); V = s.V * sc; N = s.N / sc
        if R is not None: V = V @ np.asarray(R).T; N = N @ np.asarray(R).T
        N = N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-9); T = s.T if np.prod(sc) > 0 else s.T[:, ::-1]
        return Piece(V + np.asarray(at, float), T, N, s.W, s.U)
def join(*ps):
    ps = [p for p in ps if p is not None and len(p.V)]; o = np.cumsum([0] + [len(p.V) for p in ps[:-1]])
    return Piece(np.vstack([p.V for p in ps]), np.vstack([p.T + k for p, k in zip(ps, o)]), np.vstack([p.N for p in ps]), np.concatenate([p.W for p in ps]), np.vstack([p.U for p in ps]))
def weighted(V, T):
    """Area-weighted normals: big faces stay flat, bevels roll the light."""
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; f = np.cross(b - a, c - a); N = np.zeros_like(V)
    ar = np.linalg.norm(f, axis=1, keepdims=True); f = f * ar
    for k in range(3): np.add.at(N, T[:, k], f)
    return N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-20)

def _from_bm(bm, wear_faces=None):
    bm.verts.index_update(); bm.faces.index_update(); V = np.array([v.co[:] for v in bm.verts], np.float32); W = np.zeros(len(V), np.float32)
    N = np.zeros((len(V), 3)); T = []
    for f in bm.faces:
        n = np.array(f.normal[:]); a = f.calc_area(); wf = wear_faces is not None and f in wear_faces
        for v in f.verts:
            N[v.index] += n * a * a
            if wf: W[v.index] += 1
    cnt = np.array([len(v.link_faces) for v in bm.verts]); inner = (W >= cnt - .01) & (cnt > 0); W = np.where(inner, 1.0, 0.0) if inner.any() else np.full(len(V), .0)  # wear lives on the bevel only, never on the flats
    for t in bm.calc_loop_triangles(): T.append([l.vert.index for l in t])
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-20; return Piece(V, T, N, W)

def _bevelled(bm, b, seg):
    old = set(bm.faces); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if b > 0:
        ed = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > .2]
        r = bmesh.ops.bevel(bm, geom=ed, offset=b, offset_type='OFFSET', segments=seg, profile=.5, affect='EDGES', clamp_overlap=True, miter_outer='SHARP')
        new = set(r['faces'])
    else: new = set()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); p = _from_bm(bm, new); bm.free(); return p

@lru_cache(maxsize=4000)
def _rbox(x, y, z, b, seg):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co.x *= x; v.co.y *= y; v.co.z *= z
    return _bevelled(bm, min(b, min(x, y, z) * .45), seg)
def rbox(x, y, z, b=.012, seg=2):
    """A block with rounded edges, centred."""
    return _rbox(round(x, 3), round(y, 3), round(z, 3), round(b, 4), seg)

@lru_cache(maxsize=4000)
def _prism(poly, d, b, seg):
    bm = bmesh.new(); lo = [bm.verts.new((x, y, -d / 2)) for x, y in poly]; hi = [bm.verts.new((x, y, d / 2)) for x, y in poly]; n = len(poly)
    bm.faces.new(lo[::-1]); bm.faces.new(hi)
    for i in range(n): bm.faces.new((lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]))
    return _bevelled(bm, b, seg)
def prism(poly, depth, b=.012, seg=2):
    """Any outline in x,y pushed out along z, centred on z, every edge bevelled."""
    return _prism(tuple((round(float(x), 4), round(float(y), 4)) for x, y in poly), round(float(depth), 4), round(b, 4), seg)
def octo(w, h, c=None):
    """Outline of a plate with cut corners. c is one number or four (bottom-left, bottom-right, top-right, top-left)."""
    c = min(w, h) * .2 if c is None else c; a = [c] * 4 if np.isscalar(c) else list(c); x, y = w / 2, h / 2; P = []
    for (sx, sy), k, (d1, d2) in zip([(-1, -1), (1, -1), (1, 1), (-1, 1)], a, [((0, 1), (1, 0)), ((-1, 0), (0, 1)), ((0, -1), (-1, 0)), ((1, 0), (0, -1))]):
        P += [(sx * x, sy * y)] if k <= 0 else [(sx * x + d1[0] * k, sy * y + d1[1] * k), (sx * x + d2[0] * k, sy * y + d2[1] * k)]
    return P
def plate(w, h, t, c=None, b=.008, seg=2): return prism(octo(w, h, c), t, b, seg)

def fillet(P, r, n=3, closed=False):
    """Round the corners of a 2D or 3D polyline. Returns points and a mask of points that lie on a corner."""
    P = [np.asarray(p, float) for p in P]; m = len(P); out, w = [], []
    for i, p in enumerate(P):
        if not closed and i in (0, m - 1): out.append(p); w.append(0.); continue
        a, c = P[i - 1], P[(i + 1) % m]; u, v = a - p, c - p; lu, lv = np.linalg.norm(u), np.linalg.norm(v)
        if lu < 1e-9 or lv < 1e-9: continue
        u, v = u / lu, v / lv; cs = np.clip(u @ v, -1, 1); an = math.acos(cs)
        if r <= 0 or an > math.pi - .02: out.append(p); w.append(0.); continue
        k = min(r / math.tan(an / 2), lu * .48, lv * .48); q0, q1 = p + u * k, p + v * k
        for t in np.linspace(0, 1, n + 1): out.append((1 - t) ** 2 * q0 + 2 * t * (1 - t) * p + t * t * q1); w.append(1. if 0 < t < 1 else 0.)
    return np.array(out), np.array(w)

def lathe(prof, seg=32, b=.006, arc=360.0, n=2):
    """Turned part: a profile of (radius, height) from bottom to top, spun about +Y. Corners are rounded by b."""
    P, w = fillet(prof, b, n); full = arc >= 359.9; k = seg if full else seg + 1; A = np.linspace(0, math.radians(arc), seg + 1)[:k]
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); R = P[:, 0]; Y = P[:, 1]; m = len(P)
    V = np.stack([np.outer(R, np.sin(A)), np.repeat(Y[:, None], k, 1), np.outer(R, np.cos(A))], -1).reshape(-1, 3); W = np.repeat(w, k); U = np.stack([np.outer(R, A), np.repeat(L[:, None], k, 1)], -1).reshape(-1, 2)
    i, j = np.meshgrid(np.arange(m - 1), np.arange(seg), indexing='ij'); i, j = i.ravel(), j.ravel(); q = (j + 1) % k if full else j + 1; a, bb, c, d = i * k + j, i * k + q, (i + 1) * k + q, (i + 1) * k + j
    T = np.vstack([np.stack([a, bb, c], 1), np.stack([a, c, d], 1)]); ar = np.linalg.norm(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]), axis=1); T = T[ar > 1e-10]
    t = np.gradient(P, axis=0) if m > 2 else np.repeat((P[1] - P[0])[None], m, 0)
    seglen = np.linalg.norm(np.diff(P, axis=0), axis=1); d = np.diff(P, axis=0) / (seglen[:, None] + 1e-12); fn = np.stack([d[:, 1], -d[:, 0]], 1); vn = np.zeros((m, 2)); vn[:-1] += fn * seglen[:, None] ** 2; vn[1:] += fn * seglen[:, None] ** 2
    vn /= np.linalg.norm(vn, axis=1, keepdims=True) + 1e-12; N = np.stack([np.outer(vn[:, 0], np.sin(A)), np.repeat(vn[:, 1][:, None], k, 1), np.outer(vn[:, 0], np.cos(A))], -1).reshape(-1, 3)
    return Piece(V, T, N, W * .9, U)
def loop_lathe(prof, seg=64, b=.01, arc=360.0, n=2):
    """A ring: a closed cross-section of (radius, height) points, anticlockwise when seen with radius to the right."""
    P, w = fillet(prof, b, n, True); P = np.vstack([P, P[:1]]); return _loop(P, np.append(w, w[0]), seg, arc)
def _loop(P, w, seg, arc):
    full = arc >= 359.9; k = seg if full else seg + 1; A = np.linspace(0, math.radians(arc), seg + 1)[:k]; m = len(P); R, Y = P[:, 0], P[:, 1]; L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    V = np.stack([np.outer(R, np.sin(A)), np.repeat(Y[:, None], k, 1), np.outer(R, np.cos(A))], -1).reshape(-1, 3); i, j = np.meshgrid(np.arange(m - 1), np.arange(seg), indexing='ij'); i, j = i.ravel(), j.ravel(); q = (j + 1) % k if full else j + 1
    a, bb, c, d = i * k + j, i * k + q, (i + 1) * k + q, (i + 1) * k + j; T = np.vstack([np.stack([a, bb, c], 1), np.stack([a, c, d], 1)])
    D = np.diff(P, axis=0); sl = np.linalg.norm(D, axis=1); D = D / (sl[:, None] + 1e-12); fn = np.stack([D[:, 1], -D[:, 0]], 1); vn = np.zeros((m, 2)); vn[:-1] += fn * sl[:, None] ** 2; vn[1:] += fn * sl[:, None] ** 2; vn[0] = vn[-1] = vn[0] + vn[-1]; vn /= np.linalg.norm(vn, axis=1, keepdims=True) + 1e-12
    N = np.stack([np.outer(vn[:, 0], np.sin(A)), np.repeat(vn[:, 1][:, None], k, 1), np.outer(vn[:, 0], np.cos(A))], -1).reshape(-1, 3); U = np.stack([np.outer(R, A), np.repeat(L[:, None], k, 1)], -1).reshape(-1, 2)
    return Piece(V, T, N, np.repeat(w, k) * .9, U)
def band(R, w, h, seg=72, b=.012, arc=360.0):
    """Flat ring: outer radius R, radial width w, height h."""
    return loop_lathe([(R - w, -h / 2), (R, -h / 2), (R, h / 2), (R - w, h / 2)], seg, b, arc)

def frames(P, closed=False):
    P = np.asarray(P, float); d = (np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-12
    n = np.zeros_like(P); u = np.array([0, 1., 0]) if abs(d[0][1]) < .9 else np.array([1., 0, 0]); n[0] = unit(u - d[0] * (u @ d[0]))
    for i in range(1, len(P)): v = n[i - 1] - d[i] * (n[i - 1] @ d[i]); n[i] = unit(v) if np.linalg.norm(v) > 1e-6 else n[i - 1]
    return d, n, np.cross(n, d)
def sweep(prof, path, closed=False, prof_w=None, cap=True, twist=0.0):
    """Push a closed 2D outline along a 3D path. Outline x goes along the path's side, y along its up."""
    Q = np.asarray(prof, float); P = np.asarray(path, float); d, n, s = frames(P, closed); k, m = len(Q), len(P)
    if twist: a = np.linspace(0, math.radians(twist), m)[:, None]; n, s = n * np.cos(a) - s * np.sin(a), s * np.cos(a) + n * np.sin(a)
    V = (P[:, None, :] + s[:, None, :] * Q[None, :, 0, None] + n[:, None, :] * Q[None, :, 1, None]).reshape(-1, 3); r = m if closed else m - 1
    i, j = np.meshgrid(np.arange(r), np.arange(k), indexing='ij'); i, j = i.ravel(), j.ravel(); i2, j2 = (i + 1) % m, (j + 1) % k; a, b, c, e = i * k + j, i * k + j2, i2 * k + j2, i2 * k + j
    T = np.vstack([np.stack([a, b, c], 1), np.stack([a, c, e], 1)]); ar = .5 * np.sum(Q[:, 0] * np.roll(Q[:, 1], -1) - np.roll(Q[:, 0], -1) * Q[:, 1])
    if ar < 0: T = T[:, ::-1]
    N = weighted(V, T); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); U = np.stack([np.tile(np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]), m), np.repeat(L, k)], 1)
    W = np.zeros(m * k) if prof_w is None else np.tile(prof_w, m); p = Piece(V, T, N, W, U)
    if cap and not closed:
        ends = []
        for e, sg in ((0, -1), (m - 1, 1)):
            C = V[e * k:(e + 1) * k]; o = C.mean(0); t = [[k, a, (a + 1) % k] for a in range(k)]; t = np.array(t); fl = (sg < 0) != (ar < 0); ends.append(Piece(np.vstack([C, o]), t[:, ::-1] if fl else t, np.repeat((d[e] * sg)[None], k + 1, 0)))
        p = join(p, *ends)
    return p
def circle(r, k): a = np.linspace(0, tau, k, endpoint=False); return np.stack([np.cos(a) * r, np.sin(a) * r], 1)
def tube(path, r=.03, sides=14, bend=.12, n=6, closed=False, cap=True):
    """Round pipe through the points, with rounded bends."""
    P, _ = fillet(path, bend, n, closed) if bend > 0 and len(path) > 2 else (np.asarray(path, float), 0); return sweep(circle(r, sides), P, closed, cap=cap)
def rail(path, w, h, b=.01, bend=.15, n=6, closed=False):
    """Rounded rectangular bar through the points."""
    P, _ = fillet(path, bend, n, closed) if bend > 0 and len(path) > 2 else (np.asarray(path, float), 0); Q, qw = fillet([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], b, 2, True); return sweep(Q, P, closed, qw)
def hang(p0, p1, sag=.2, n=16): t = np.linspace(0, 1, n)[:, None]; P = (1 - t) * np.asarray(p0, float) + t * np.asarray(p1, float); P[:, 1] -= sag * 4 * (t * (1 - t))[:, 0]; return P
def arc_pts(c, r, a0, a1, n=24, axis='z'):
    a = np.radians(np.linspace(a0, a1, n)); x, y = np.cos(a) * r, np.sin(a) * r; z = np.zeros(n); return np.asarray(c, float) + np.stack({'z': [x, y, z], 'x': [z, y, x], 'y': [x, z, y]}[axis], 1)
def coil(R, r, turns, pitch, sides=10, per=22): a = np.linspace(0, tau * turns, int(per * turns) + 1); return sweep(circle(r, sides), np.stack([np.cos(a) * R, a / tau * pitch, np.sin(a) * R], 1))
def crumple(p, amp=.012, f=6.0, seed=0):
    """Dent a mesh with noise (foil, scrap)."""
    from mathutils import noise as nz, Vector as Ve
    d = np.array([nz.noise(Ve((v * f + seed).tolist())) + .5 * nz.noise(Ve((v * f * 2.3 + seed + 9).tolist())) for v in p.V]); V = p.V + p.N * (d * amp)[:, None].astype(np.float32); return Piece(V, p.T, weighted(V, p.T), np.clip(p.W + np.maximum(d, 0) * .6, 0, 1), p.U)
def subdivide(p, times=1):
    for _ in range(times):
        E = {}; V = list(p.V); W = list(p.W); T = []
        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in E: E[k] = len(V); V.append((V[a] + V[b]) / 2); W.append((W[a] + W[b]) / 2)
            return E[k]
        for a, b, c in p.T.tolist(): x, y, z = mid(a, b), mid(b, c), mid(c, a); T += [[a, x, z], [x, b, y], [z, y, c], [x, y, z]]
        p = Piece(np.array(V), T, None, W)
    return p

@lru_cache(None)
def _bolt(r, h, kind):
    head = lathe([(0, 0), (r, 0), (r, h * .7), (r * .86, h), (r * .52, h), (r * .50, h * .45), (0, h * .45)], 14, r * .06, n=1); return head
def bolt(r=.012, h=.008, kind='socket'): return _bolt(round(r, 4), round(h, 4), kind)

# ---------------------------------------------------------------- a model
class Part:
    def __init__(s, pivot=(0, 0, 0), rot=(0, 0, 0), parent=None): s.p, s.R, s.parent, s.by = np.asarray(pivot, float), rotm(*rot), parent, {}
class Mod:
    """One GLB. Parts other than 'body' keep their own pivot, so the game can turn and slide them."""
    def __init__(s, id, length=0, seed=95, folder='ark'):
        s.id, s.L, s.rng, s.folder = id, length, np.random.default_rng(seed), folder; s.parts = {'body': Part()}; s.marks = []; s.cur = 'body'; s.t0 = time.time()
    # ---- parts
    def part(s, name, pivot=(0, 0, 0), rot=(0, 0, 0), parent=None):
        """Start or switch to a moving part. Positions given to add() stay in model space; the pivot is taken off when saving."""
        if name not in s.parts: s.parts[name] = Part(pivot, rot, parent)
        s.cur = name; return s
    def body(s): s.cur = 'body'; return s
    def add(s, piece, mat, at=(0, 0, 0), rot=None, R=None, scale=1.0, part=None, rnd=None, wear=1.0, mirror=False):
        """Place a piece. rot is Godot degrees; R is a matrix (see look()). mirror also places it at -x."""
        R = rotm(*rot) if rot is not None else R; q = piece.moved(at, R, scale); r = s.rng.random() if rnd is None else rnd
        s.parts[part or s.cur].by.setdefault(mat, []).append((q, r, wear))
        if mirror: s.parts[part or s.cur].by.setdefault(mat, []).append((q.moved(scale=(-1, 1, 1)), s.rng.random(), wear))
        return q
    # ---- markers
    def mark(s, name, at, rot=(0, 0, 0), **props): s.marks.append(dict(name=name, pos=[round(float(v), 4) for v in at], rot=[round(float(v), 3) for v in rot], props=props)); return s
    # ---- small fittings
    def bolts(s, pts, normal=(0, 0, 1), r=.012, h=.008, mat='steel', part=None):
        R = look(normal)
        for p in pts: s.add(bolt(r, h), mat, at=p, R=R @ rotm(0, s.rng.uniform(0, 60), 0), part=part, wear=.6)
    def panel(s, w, h, at, R=None, rot=None, t=.03, c=None, mat='pale', bolts=True, inset=.0, amber=0.0, seam=True, b=.007, br=None, part=None):
        """An armoured cover: cut corners, a shadow gap behind, bolts near the corners, optional raised field and amber dash. Faces +z."""
        R = rotm(*rot) if rot is not None else np.eye(3) if R is None else R; at = np.asarray(at, float); put = lambda p: at + R @ np.asarray(p, float); c = min(w, h) * .16 if c is None else c
        if seam: s.add(plate(w + .022, h + .022, .02, c, .004, 1), 'dark', put((0, 0, -.006)), R=R, part=part)
        s.add(plate(w, h, t, c, b), mat, put((0, 0, t / 2)), R=R, part=part)
        if inset > 0 and w > .25 and h > .2: s.add(plate(w - inset * 2, h - inset * 2, .014, max(0, (c if np.isscalar(c) else c[0]) - inset * .4), .005), mat, put((0, 0, t + .004)), R=R, part=part)
        if bolts:
            k = br or max(.007, min(.013, min(w, h) * .035)); e = max(.026, k * 2.6); cc = c if np.isscalar(c) else max(c); xs, ys = w / 2 - e, h / 2 - e; q = [(sx * xs, sy * (ys - cc * .75)) for sx in (-1, 1) for sy in (-1, 1)] if cc > .03 and h > w else [(sx * (xs - cc * .75), sy * ys) for sx in (-1, 1) for sy in (-1, 1)]
            s.bolts([put((x, y, t)) for x, y in q], R @ [0, 0, 1], k, k * .7, 'steel', part)
        if amber > 0: a = amber * min(w, h); x = s.rng.choice([-1, 1]) * (w / 2 - a * .75 - .03); s.add(plate(a * .22, a, .003, 0, .001, 1), 'amber', put((x, 0, t + .0025)), R=R, part=part)
    def vent(s, w, h, at, R=None, rot=None, n=None, mat='dark', frame='graphite', part=None):
        R = rotm(*rot) if rot is not None else np.eye(3) if R is None else R; at = np.asarray(at, float); put = lambda p: at + R @ np.asarray(p, float); n = n or max(3, int(h / .035))
        s.add(plate(w + .05, h + .05, .03, .012, .006), frame, put((0, 0, .0)), R=R, part=part); s.add(rbox(w, h, .012, .002, 1), 'black', put((0, 0, .012)), R=R, part=part)
        for i in range(n): s.add(rbox(w - .012, .010, h / n * .9, .003, 1), mat, put((0, (i + .5) / n * h - h / 2, .022)), R=R @ rotm(38, 0, 0), part=part)
    def flange(s, at, d, r, mat='steel', bolts=8, w=.03, part=None):
        R = look(d); s.add(lathe([(r * .9, -w / 2), (r * 1.55, -w / 2), (r * 1.55, w / 2), (r * .9, w / 2)], 28, .004), mat, at, R=R, part=part)
        for i in range(bolts): a = i / bolts * tau; s.add(bolt(r * .13, r * .12), 'steel', np.asarray(at, float) + R @ np.array([math.cos(a) * r * 1.28, w / 2, math.sin(a) * r * 1.28]), R=R, part=part)
    def pipe(s, path, r=.03, mat='steel', bend=None, clamps=0, ends=True, fit='brass', sides=14, part=None):
        """A pipe with couplings at its ends and clamps along it."""
        bend = r * 3.2 if bend is None else bend; P = [np.asarray(p, float) for p in path]; s.add(tube(P, r, sides, bend), mat, part=part)
        if ends:
            for a, b in ((P[0], P[1]), (P[-1], P[-2])): d = unit(b - a); s.add(lathe([(r * .9, 0), (r * 1.5, 0), (r * 1.5, r * .8), (r * 1.28, r * .95), (r * 1.28, r * 1.7), (r * .9, r * 1.75)], 16, r * .1), fit, a, R=look(d), part=part)
        if clamps:
            seg = [(np.linalg.norm(b - a), a, b) for a, b in zip(P[:-1], P[1:])]; tot = sum(x[0] for x in seg)
            for i in range(clamps):
                g = (i + .5) / clamps * tot
                for l, a, b in seg:
                    if g <= l:
                        d = unit(b - a); q = a + d * g; s.add(lathe([(r, -r * .55), (r * 1.42, -r * .55), (r * 1.42, r * .55), (r, r * .55)], 14, r * .12), 'graphite', q, R=look(d), part=part); break
                    g -= l
    def piston(s, a, b, r=.06, ratio=.55, rod='steel', body='graphite', part=None):
        a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; L = np.linalg.norm(d); R = look(d); k = L * ratio
        s.add(lathe([(0, 0), (r * .8, 0), (r, r * .25), (r, k - r * .5), (r * 1.18, k - r * .4), (r * 1.18, k), (r * .8, k + r * .12), (0, k + r * .12)], 28, r * .06), body, a, R=R, part=part)
        s.add(lathe([(r * 1.02, k * .16), (r * 1.2, k * .16), (r * 1.2, k * .16 + r * .5), (r * 1.02, k * .16 + r * .5)], 28, r * .08), 'brass', a, R=R, part=part); s.add(lathe([(r * .55, k), (r * .55, L - r * .7)], 22, 0), rod, a, R=R, part=part)
        for q in (a, b): s.add(lathe([(0, -r * .7), (r * .75, -r * .7), (r * .75, r * .7), (0, r * .7)], 20, r * .12), 'steel', q, R=look(np.cross(d, [0, 1, 0]) if abs(unit(d)[1]) < .95 else [1, 0, 0]), part=part)
    def lamp(s, at, yaw, n=None, energy=1.0, w=.17, h=.085):
        """The low floor lamp. Faces its local -z; yaw 90 faces -x, -90 faces +x."""
        n = n if n is not None else sum(1 for k in s.marks if k['name'].startswith('lamp_')) + 1; name = f'lamp_{n:02d}'; R = rotm(0, yaw, 0); at = np.asarray(at, float); put = lambda p: at + R @ np.asarray(p, float)
        s.add(plate(w + .09, h + .085, .05, .022, .008), 'graphite', put((0, 0, .02)), R=R); s.add(prism([(-w / 2 - .02, -h / 2 - .018), (w / 2 + .02, -h / 2 - .018), (w / 2 + .02, h / 2 + .03), (-w / 2 - .02, h / 2 + .03)], .02, .006), 'steel', put((0, .0, -.008)), R=R)
        s.add(rbox(w, .012, .055, .004), 'graphite', put((0, h / 2 + .018, -.03)), R=R @ rotm(-12, 0, 0)); old = s.cur; s.part('glow_' + name, at); s.add(rbox(w, h, .008, .003, 1), 'glow_lamp', put((0, 0, -.018)), R=R)
        for i in (-1, 1): s.add(rbox(.006, h, .006, .002, 1), 'dark', put((i * w / 6, 0, -.024)), R=R, part='body')
        s.cur = old; s.mark(name, put((0, 0, -.045)), (0, yaw, 0), energy=energy)
    def solid(s, piece, at=(0, 0, 0), rot=None, R=None):
        """Something Noah bumps into. Not drawn."""
        R = rotm(*rot) if rot is not None else R; s.parts.setdefault('walls-colonly', Part()); s.parts['walls-colonly'].by.setdefault('black', []).append((piece.moved(at, R), 0, 0))
    def path(s, pts, w=1.5, rails=True):
        """The walkable strip: a floor collider along the points and invisible walls at its edges."""
        P, _ = fillet([(x, 0, z) for x, z in pts], .8, 8); d, _, _ = frames(P); sd = np.stack([d[:, 2], np.zeros(len(d)), -d[:, 0]], 1); ww = np.interp(np.linspace(0, 1, len(P)), np.linspace(0, 1, len(np.atleast_1d(w))), np.atleast_1d(w)) if not np.isscalar(w) else np.full(len(P), w); A, B = P + sd * ww[:, None] / 2, P - sd * ww[:, None] / 2; k = len(P)
        def strip(a, b): V = np.vstack([a, b]); T = []; [T.extend(([i, i + 1, i + k], [i + 1, i + k + 1, i + k], [i, i + k, i + 1], [i + 1, i + k, i + k + 1])) for i in range(k - 1)]; return Piece(V, T)
        s.solid(strip(A, B)); up = np.array([0, 2.4, 0])
        if rails: s.solid(strip(A, A + up)); s.solid(strip(B, B + up))
        s.walk = P, sd, ww; return s
    # ---- saving
    def _bake(s, parts, rays=28, dist=.75):
        """Shade in the corners, by casting rays from every vertex."""
        from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
        VV, TT, o = [], [], 0
        for n, (V, T, N, C, U, G) in parts.items():
            if n.endswith('-colonly') or n.startswith('glow_'): continue
            keep = np.concatenate([t for m, t in G if not m.startswith(('glass', 'glow'))]) if any(not m.startswith(('glass', 'glow')) for m, _ in G) else None
            if keep is None: continue
            VV.append(V); TT.append(keep + o); o += len(V)
        if not VV: return
        sc = rs.EmbreeScene(); A = np.vstack(VV).astype(np.float32); TriangleMesh(sc, A[np.vstack(TT)].astype(np.float32)); g = np.random.default_rng(1); i = np.arange(rays) + .5; ph = i * 2.399963; z = np.sqrt(1 - i / rays); rr = np.sqrt(i / rays); D0 = np.stack([np.cos(ph) * rr, np.sin(ph) * rr, z], 1)
        for n, (V, T, N, C, U, G) in parts.items():
            if n.endswith('-colonly') or n.startswith('glow_'): continue
            hit = np.zeros(len(V), np.float32); up = np.where(np.abs(N[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]); X = np.cross(up, N); X /= np.linalg.norm(X, axis=1, keepdims=True) + 1e-9; Y = np.cross(N, X); O = (V + N * .006).astype(np.float32); turn = g.random(len(V)) * tau
            for d in D0:
                a, b = d[0] * np.cos(turn) - d[1] * np.sin(turn), d[0] * np.sin(turn) + d[1] * np.cos(turn); Dr = (X * a[:, None] + Y * b[:, None] + N * d[2]).astype(np.float32); t = sc.run(O, Dr, query='DISTANCE', dists=np.full(len(V), dist, np.float32)); hit += np.where(t < dist, 1 - (t / dist) ** 1.4 * .6, 0)
            C[:, 0] = np.clip(1 - hit / rays * 1.12, .02, 1) ** 1.05
    def save(s, bake=True, rays=28):
        parts = {}
        for n, p in s.parts.items():
            if not p.by: continue
            V, T, N, C, U, G, o = [], [], [], [], [], [], 0
            for m, lst in p.by.items():
                ts = []
                for q, r, w in lst: V.append(q.V); N.append(q.N); U.append(q.U); C.append(np.stack([np.ones(len(q.V)), q.W * w, np.full(len(q.V), r), np.ones(len(q.V))], 1)); ts.append(q.T + o); o += len(q.V)
                G.append((m, np.vstack(ts)))
            parts[n] = (np.vstack(V), None, np.vstack(N), np.vstack(C).astype(np.float32), np.vstack(U), G)
        if bake: s._bake(parts, rays)
        d = os.path.join(OUT, s.folder); os.makedirs(d, exist_ok=True); tris = write_glb(os.path.join(d, s.id + '.glb'), parts, s.parts); json.dump(dict(id=s.id, length=s.L, markers=s.marks), open(os.path.join(d, s.id + '.json'), 'w'))
        print(f'{s.id}: {tris:,} triangles, {len(parts)} parts, {len(s.marks)} markers, {os.path.getsize(os.path.join(d, s.id + ".glb")) / 1e6:.1f} MB, {time.time() - s.t0:.1f}s', flush=True); return tris

def write_glb(path, parts, info):
    """A small, exact glTF writer: positions, normals, wear colours, uv, material names and pivots."""
    buf, views, acc, meshes, nodes, mats, mi = [], [], [], [], [], [], {}; off = 0; tris = 0
    def put(a, target, ctype, typ, mm=False, normd=False):
        nonlocal off
        b = a.tobytes(); b += b'\0' * (-len(b) % 4); views.append(dict(buffer=0, byteOffset=off, byteLength=len(b), target=target)); buf.append(b); off += len(b); e = dict(bufferView=len(views) - 1, componentType=ctype, count=len(a), type=typ)
        if mm: e['min'], e['max'] = a.min(0).tolist(), a.max(0).tolist()
        if normd: e['normalized'] = True
        acc.append(e); return len(acc) - 1
    order = list(parts); idx = {n: i for i, n in enumerate(order)}
    for n in order:
        V, _, N, C, U, G = parts[n]; p = info[n]; Rw, pw = p.R, p.p; V2 = ((V - pw) @ Rw).astype(np.float32); N2 = (N @ Rw).astype(np.float32); N2 /= np.linalg.norm(N2, axis=1, keepdims=True) + 1e-9; pr = []
        for m, T in G:
            if m not in mi: mi[m] = len(mats); mats.append(dict(name=m, pbrMetallicRoughness=dict(metallicFactor=0, roughnessFactor=.5)))
            u, inv = np.unique(T, return_inverse=True); inv = inv.reshape(-1).astype(np.uint32); tris += len(T)
            at = dict(POSITION=put(V2[u], 34962, 5126, 'VEC3', True), NORMAL=put(N2[u], 34962, 5126, 'VEC3')); at['TEXCOORD_0'] = put(U[u].astype(np.float32), 34962, 5126, 'VEC2')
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
def quat(R):
    w = math.sqrt(max(0, 1 + R[0, 0] + R[1, 1] + R[2, 2])) / 2; x = math.sqrt(max(0, 1 + R[0, 0] - R[1, 1] - R[2, 2])) / 2; y = math.sqrt(max(0, 1 - R[0, 0] + R[1, 1] - R[2, 2])) / 2; z = math.sqrt(max(0, 1 - R[0, 0] - R[1, 1] + R[2, 2])) / 2
    return [float(math.copysign(x, R[2, 1] - R[1, 2])), float(math.copysign(y, R[0, 2] - R[2, 0])), float(math.copysign(z, R[1, 0] - R[0, 1])), float(w)]

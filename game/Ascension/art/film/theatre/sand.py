"""Pictures made of grains. Shapes are clouds of grains with a normal, a colour and a size; grains.c lights them and draws them through a real shutter and lens."""
import numpy as np, ctypes, os, cv2, time
os.environ.setdefault('OMP_NUM_THREADS', '2')
HERE = os.path.dirname(os.path.abspath(__file__)); L = ctypes.CDLL(os.path.join(HERE, 'grains.so')); F32 = np.float32
fp = lambda a: None if a is None else a.ctypes.data_as(ctypes.c_void_p)
i64, i32, f32 = ctypes.c_int64, ctypes.c_int, ctypes.c_float
unit = lambda v: np.asarray(v, float) / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
def ss(a, b, x): p = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return p * p * (3 - 2 * p)
def lerp(a, b, k): return a + (b - a) * k
def srgb(*c): c = np.array(c, float); return np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)

class Sand:
    """p place, n normal, a colour, r radius, u one die per grain, e light of its own"""
    def __init__(s, p, n, a=(1, 1, 1), r=.004, u=None, e=None, **more):
        m = len(p); s.p = np.ascontiguousarray(p, F32); s.n = np.ascontiguousarray(n, F32)
        s.a = np.ascontiguousarray(np.broadcast_to(np.asarray(a, F32), (m, 3)), F32).copy(); s.r = np.ascontiguousarray(np.broadcast_to(np.asarray(r, F32), (m,)), F32).copy()
        s.u = np.random.default_rng(m).random(m, F32) if u is None else np.ascontiguousarray(u, F32); s.e = None if e is None else np.ascontiguousarray(np.broadcast_to(np.asarray(e, F32), (m, 3)), F32).copy(); s.x = {k: np.ascontiguousarray(v) for k, v in more.items()}
    def __len__(s): return len(s.p)
    def pick(s, i): return Sand(s.p[i], s.n[i], s.a[i], s.r[i], s.u[i], None if s.e is None else s.e[i], **{k: v[i] for k, v in s.x.items()})
    def move(s, R=None, T=(0, 0, 0), k=1):
        p = s.p * k; n = s.n
        if R is not None: R = np.asarray(R, F32); p = p @ R.T; n = n @ R.T
        return Sand(p + np.asarray(T, F32), n, s.a, s.r * k, s.u, s.e, **s.x)
    def order(s):
        """Neighbours in space next to each other in memory: the drawing is much quicker."""
        q = s.p - s.p.min(0); q = (q / max(q.max(), 1e-9) * 1023).astype(np.uint32)
        def sp(x): x = (x | x << 16) & 0x30000FF; x = (x | x << 8) & 0x300F00F; x = (x | x << 4) & 0x30C30C3; return (x | x << 2) & 0x9249249
        return s.pick(np.argsort(sp(q[:, 0]) | sp(q[:, 1]) << 1 | sp(q[:, 2]) << 2, kind='stable'))
def join(*l):
    l = [x for x in l if len(x)]; ks = set.intersection(*[set(x.x) for x in l]); e = None if all(x.e is None for x in l) else np.concatenate([np.zeros_like(x.p) if x.e is None else x.e for x in l])
    return Sand(*[np.concatenate([getattr(x, k) for x in l]) for k in 'pnaru'], e, **{k: np.concatenate([x.x[k] for x in l]) for k in ks})

RG = np.random.default_rng(95)
def mesh(V, F, m, jit=0., **k):
    """m grains spread evenly over triangles (or quads); normals are smoothed over the corners."""
    V = np.asarray(V, float); F = np.asarray(F); T = np.vstack([F[:, [0, 1, 2]], F[:, [0, 2, 3]]]) if F.shape[1] == 4 else F
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; fn = np.cross(b - a, c - a); ar = np.linalg.norm(fn, axis=1) * .5; N = np.zeros_like(V)
    for i in range(3): np.add.at(N, T[:, i], fn)
    N = unit(N); w = ar / ar.sum(); t = RG.choice(len(T), m, p=w); r1, r2 = np.sqrt(RG.random(m)), RG.random(m); A, B, C = (1 - r1)[:, None], (r1 * (1 - r2))[:, None], (r1 * r2)[:, None]
    p = A * a[t] + B * b[t] + C * c[t]; ph = k.pop('phong', 0.)
    if ph: p = p - ph * sum(w_ * ((p - V[T[t, i]]) * N[T[t, i]]).sum(1, keepdims=True) * N[T[t, i]] for i, w_ in enumerate((A, B, C)))
    n = unit(A * N[T[t, 0]] + B * N[T[t, 1]] + C * N[T[t, 2]]) if k.pop('smooth', True) else unit(fn[t]); s = Sand(p + n * (RG.random((m, 1)) - .7) * jit, n, **k); s.t = t; s.w = np.hstack([A, B, C]); s.T = T; return s
def lathe(rad, y, m, jit=0., cap=False, **k):
    """A turned shape: radii along heights."""
    rad, y = np.asarray(rad, float), np.asarray(y, float); d = np.hypot(np.diff(rad), np.diff(y)) * (rad[1:] + rad[:-1]) * .5; i = RG.choice(len(d), m, p=d / d.sum()); f = RG.random(m); th = RG.random(m) * 2 * np.pi
    q = rad[i] + (rad[i + 1] - rad[i]) * f; h = y[i] + (y[i + 1] - y[i]) * f; dr, dy = rad[i + 1] - rad[i], y[i + 1] - y[i]; l = np.hypot(dr, dy) + 1e-12; c, s_ = np.cos(th), np.sin(th); n = np.stack([dy / l * c, -dr / l, dy / l * s_], 1)
    return Sand(np.stack([q * c, h, q * s_], 1) + n * (RG.random((m, 1)) - .7) * jit, n, **k)
def tube(P, R, m, jit=0., **k):
    """Along a line of points with a radius each."""
    P = np.asarray(P, float); R = np.broadcast_to(np.asarray(R, float), (len(P),)); d = np.linalg.norm(np.diff(P, axis=0), axis=1); w = d * (R[1:] + R[:-1]); i = RG.choice(len(d), m, p=w / w.sum()); f = RG.random((m, 1)); t = unit(P[1:] - P[:-1])[i]
    up = np.where(np.abs(t[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]); a = unit(np.cross(t, up)); b = np.cross(t, a); th = RG.random((m, 1)) * 2 * np.pi; n = a * np.cos(th) + b * np.sin(th); r = (R[i] + (R[i + 1] - R[i]) * f[:, 0])[:, None]
    return Sand(P[i] + (P[i + 1] - P[i]) * f + n * (r + (RG.random((m, 1)) - .7) * jit), n, **k)
BOXV = np.array([[x, y, z] for x in (-.5, .5) for y in (0, 1) for z in (-.5, .5)], float); BOXF = np.array([[0, 1, 3, 2], [4, 6, 7, 5], [0, 4, 5, 1], [2, 3, 7, 6], [0, 2, 6, 4], [1, 5, 7, 3]])
def boxes(at, size, m, jit=0., bottom=False, **k):
    """Many boxes at once. at: middle of the foot, size: x y z. Gives which box each grain belongs to (.x['b']) and where on it (.x['uvw'], 0..1)."""
    at, size = np.asarray(at, float).reshape(-1, 3), np.asarray(size, float).reshape(-1, 3); sx, sy, sz = size.T; ar = np.stack([sy * sz, sy * sz, sx * sz * bottom, sx * sz, sx * sy, sx * sy], 1); w = ar.ravel() / ar.sum(); c = RG.choice(len(w), m, p=w); b, f = c // 6, c % 6; q = RG.random((m, 3)); n = np.zeros((m, 3))
    for i, (ax, v) in enumerate(((0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1))): j = f == i; q[j, ax] = v; n[j, ax] = 2 * v - 1
    p = at[b] + (q - [.5, 0, .5]) * size[b] + n * (RG.random((m, 1)) - .7) * jit; return Sand(p, n, b=b.astype(np.int32), uvw=q.astype(F32), f=f.astype(np.int8), **k)
def noise3(p, f, seed=0, oct=3):
    """Smooth, cheap, never quite repeating: -1..1"""
    r = np.random.default_rng(seed); p = np.asarray(p, float); o = np.zeros(len(p)); a = 1.; t = 0
    for _ in range(oct):
        for _ in range(3): k = r.normal(size=p.shape[1]) * f * 1.4; o += a * np.sin(p @ k + r.random() * 7 + 1.3 * np.sin(p @ (r.normal(size=p.shape[1]) * f) + r.random() * 7)); t += a
        f *= 2.1; a *= .5
    return o / t * 1.6

class Cam:
    """lens in mm on a 24.9 mm wide picture, as in the game's film; focus in world units; stop: how wide the lens is open"""
    def __init__(s, at, to, lens=35, focus=None, stop=0., roll=0., up=(0, 1, 0)): s.at, s.to, s.lens, s.stop, s.roll, s.up = np.asarray(at, float), np.asarray(to, float), lens, stop, roll, up; s.focus = np.linalg.norm(s.to - s.at) if focus is None else focus
    def arr(s, W, H):
        f = unit(s.to - s.at); r = unit(np.cross(f, s.up)); u = np.cross(r, f); a = np.radians(s.roll); r, u = r * np.cos(a) + u * np.sin(a), u * np.cos(a) - r * np.sin(a)
        return np.array([*r, *u, *f, *s.at, W * s.lens / 24.9, W / 2, H / 2], F32)
class Light:
    def __init__(s, key=(-.6, .5, .6), kc=(3, 2.3, 1.5), rim=(.7, .2, -.6), rc=(.1, .2, .35), up=(.03, .035, .05), down=(.02, .012, .008), rough=.35, gloss=.12, spark=2.5, reach=.05, wrap=.05, ao=2.2, bias=None, pen=1.6): s.__dict__.update({k: v for k, v in locals().items() if k != 's'}); s.key, s.rim = unit(key), unit(rim)

_lens = {}
def lens(S):
    if S not in _lens:
        i = np.arange(S) + .5; r = np.sqrt(i / S); a = i * 2.399963; h = lambda b: np.array([sum(((k // b ** j) % b) / b ** (j + 1) for j in range(8)) for k in range(1, S + 1)])
        q = np.random.default_rng(3).permutation(S); _lens[S] = np.stack([r * np.cos(a), r * np.sin(a)], 1)[q].astype(F32).copy(), np.stack([h(2) - .5, h(3) - .5], 1).astype(F32).copy()
    return _lens[S]
def draw(s, cam0, cam1=None, p1=None, light=None, W=1920, H=804, S=12, box=None, t=0., loose=None, dust=None, res=2048, cells=150, near=.05, cast=None, tell=False):
    """One frame, in light (not yet a picture). box: (lowest corner, highest corner) of what throws shadows. cast: 0 for grains that throw none."""
    T0 = time.time(); light = light or Light(); cam1 = cam1 or cam0; n = len(s); p1 = s.p if p1 is None else p1; c0, c1 = cam0.arr(W, H), cam1.arr(W, H); cen = [w / 2 for w in (W, H)]
    lo, hi = (np.asarray(box[0], float), np.asarray(box[1], float)) if box is not None else (np.percentile(s.p[::97], .5, 0) - .05, np.percentile(s.p[::97], 99.5, 0) + .05)
    f = -light.key; r = unit(np.cross(f, (0, 1, 0.01))); u = np.cross(r, f); mid = (lo + hi) / 2; ext = np.linalg.norm(hi - lo) / 2; M = np.array([*r, *u, *f, *mid], F32); sm = np.empty((res, res), F32); sr = s.r if cast is None else np.ascontiguousarray(s.r * cast, F32); L.shadowmap(i64(n), fp(s.p), fp(sr), fp(M), f32(ext), i32(res), fp(sm))
    cell = float((hi - lo).max() / cells); d = np.maximum(np.ceil((hi - lo) / cell).astype(int), 2); g = np.empty(int(d.prod()), F32); L.density(i64(n), fp(s.p), fp(sr), fp(lo.astype(F32)), f32(cell), *map(i32, d), i32(max(1, int(light.reach / cell * .8))), fp(g))
    bias = light.bias if light.bias is not None else 2.2 * 2 * ext / res + float(np.median(s.r[::101])) * 2
    P = np.array([*light.key, *light.kc, *light.rim, *light.rc, *light.up, *light.down, *cam0.at, light.rough, light.gloss, light.spark, light.reach, light.wrap, light.pen], F32); col = np.empty((n, 3), F32)
    L.shade(i64(n), fp(s.p), fp(s.n), fp(s.a), fp(s.u), fp(s.e), fp(loose), fp(P), fp(M), f32(ext), i32(res), fp(sm), f32(bias), fp(lo.astype(F32)), f32(cell), *map(i32, d), fp(g), f32(light.ao), f32(t), fp(col)); T1 = time.time()
    acc, cov, zav = np.empty((H, W, 3), F32), np.empty((H, W), F32), np.empty((H, W), F32); le, ji = lens(S)
    L.splat(i64(n), fp(s.p), fp(p1), fp(col), fp(s.r), fp(s.u), fp(c0), fp(c1), i32(W), i32(H), i32(S), fp(le), fp(ji), f32(cam0.stop), f32(cam0.focus), f32(near), fp(acc), fp(cov), fp(zav))
    if dust is not None: L.bokeh(i32(len(dust)), fp(np.ascontiguousarray(dust, F32)), fp(c0), i32(W), i32(H), f32(cam0.stop), f32(cam0.focus), fp(zav), fp(acc))
    if tell: print(f'{n / 1e6:.2f}M grains, light {T1 - T0:.2f}s, draw {time.time() - T1:.2f}s')
    return acc, cov, zav
def swirl(p, amp, freq, t, oct=3): L.swirl(i64(len(p)), fp(p), fp(np.ascontiguousarray(amp, F32)), f32(freq), f32(t), i32(oct))

def film(x, glow=.35, haze=None, expo=1., vign=.35, grain=.02, seed=0, sat=1.05, contrast=1.12, raw=False):
    """Light to picture: glow round what is bright, a soft shoulder, a little vignette. BGR 8 bit comes out."""
    H, W = x.shape[:2]; x = x * expo
    if haze is not None: x = x + haze
    if glow:
        b = np.maximum(x - .35, 0); b = b / (1 + b * .22); s = cv2.resize(b, (W // 4, H // 4), interpolation=cv2.INTER_AREA); k = W / 1920; g = np.zeros_like(s)
        for sg, w in ((2.2 * k, .5), (7 * k, .3), (24 * k, .2)): g += w * cv2.GaussianBlur(s, (0, 0), sg)
        x = x + glow * cv2.resize(g, (W, H), interpolation=cv2.INTER_LINEAR)
    l = x @ np.array([.2126, .7152, .0722], F32); x = np.maximum(l[..., None] + (x - l[..., None]) * sat, 0)
    l = np.maximum(x @ np.array([.2126, .7152, .0722], F32), 0)[..., None]; k = l / (l + .9) * .42; x = x * (1 - k) + l * k; a, b, c, d, e = 2.51, .03, 2.43, .59, .14; x = x * .72; x = np.clip((x * (a * x + b)) / (x * (c * x + d) + e), 0, 1) # filmic shoulder
    x = np.where(x > .0031308, 1.055 * np.power(np.maximum(x, 1e-9), 1 / 2.4) - .055, x * 12.92); x = x + (x * x * (3 - 2 * x) - x) * (contrast - 1) * 2
    if vign: Y, X = np.mgrid[0:H, 0:W]; r = ((X / W - .5) * 2) ** 2 * .62 + ((Y / H - .5) * 2) ** 2 * .38; x = x * (1 - vign * np.clip(r, 0, 1.4) ** 1.3)[..., None].astype(F32)
    if raw: return np.clip(x, 0, 1).astype(F32)
    if grain: x = x + np.random.default_rng(seed).normal(0, grain, (H, W, 1)).astype(F32) * (.25 + .75 * np.sqrt(np.clip(x.mean(2, keepdims=True), 0, 1)))
    return (np.clip(x, 0, 1)[..., ::-1] * 255 + .5).astype(np.uint8)
def lamps(s, l): 
    q = np.ascontiguousarray(l, F32); s.e = np.zeros_like(s.p) if s.e is None else s.e; L.lamps(i64(len(s)), fp(s.p), fp(s.n), fp(s.a), i32(len(q)), fp(q), fp(s.e)); return s

from scipy.interpolate import PchipInterpolator, CubicSpline
class Path:
    """Values at moments, joined by a smooth line that never overshoots: Path((t, (x, y, z)), ...)"""
    def __init__(s, *k, soft=True): t = np.array([q[0] for q in k], float); v = np.array([np.atleast_1d(np.asarray(q[1], float)) for q in k]); s.t, s.v = t, v; s.f = (CubicSpline(t, v, bc_type='clamped') if soft and len(t) > 2 else PchipInterpolator(t, v)) if len(t) > 1 else None
    def __call__(s, t): x = s.v[0] if s.f is None else s.f(np.clip(t, s.t[0], s.t[-1])); return x if len(x) > 1 else float(x[0])
class Copies:
    """Many copies of a few shapes, each with only as many grains as its distance deserves."""
    def __init__(s, shapes, cap=11000000):
        s.sh = shapes; s.off = np.cumsum([0] + [len(x) for x in shapes]); a = join(*shapes); s.p, s.n, s.a, s.r, s.u = a.p, a.n, a.a, a.r, a.u; s.e = np.zeros_like(a.p) if a.e is None else a.e; s.cap = cap; s.P, s.N, s.A, s.E = (np.empty((cap, 3), F32) for _ in range(4)); s.R, s.U = np.empty(cap, F32), np.empty(cap, F32)
    def put(s, which, T, k):
        """T: per copy x y z sin cos sx sy sz grow floor dim. k: grains per copy. Gives the sand of all copies."""
        which = np.asarray(which); k = np.minimum(np.asarray(k, int), np.array([len(x) for x in s.sh])[which]).astype(np.int32); to = np.concatenate([[0], np.cumsum(k)]).astype(np.int64); n = int(to[-1]); assert n <= s.cap, n
        L.copies(i32(len(which)), fp(s.off[which].astype(np.int64)), fp(k), fp(to[:-1].copy()), fp(np.ascontiguousarray(T, F32)), fp(s.p), fp(s.n), fp(s.a), fp(s.r), fp(s.u), fp(s.e), fp(s.P), fp(s.N), fp(s.A), fp(s.R), fp(s.U), fp(s.E)); o = object.__new__(Sand); o.p, o.n, o.a, o.r, o.u, o.e, o.x = s.P[:n], s.N[:n], s.A[:n], s.R[:n], s.U[:n], s.E[:n], {}; return o
SHUT = 1 / 48.
def hash01(*k): h = np.sin(np.dot(np.stack(np.broadcast_arrays(*k), -1).astype(float), [12.9898, 78.233, 37.719, 4.581][:len(k)])) * 43758.5453; return h - np.floor(h)

"""Clothes for the film's people. A garment starts as a loose copy of the body's own pattern pieces, is sewn a little too long and too wide, and is then
dropped onto the moving body by prologue_cloth.c: arms sink from the pattern pose to the resting pose, and the folds are the ones that makes."""
import os, ctypes, subprocess, tempfile, numpy as np
from prologue_body import *
_here = os.path.dirname(os.path.abspath(__file__)); _so = os.path.join(tempfile.gettempdir(), 'prologue_cloth.so'); _c = os.path.join(_here, 'prologue_cloth.c')
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(_c): subprocess.run(['gcc', '-O3', '-march=native', '-fopenmp', '-shared', '-fPIC', '-o', _so, _c, '-lm'], check=True)
_L = ctypes.CDLL(_so); _f = lambda a: a.ctypes.data_as(ctypes.POINTER(ctypes.c_float)) if a is not None else None; _i = lambda a: a.ctypes.data_as(ctypes.POINTER(ctypes.c_int)) if a is not None else None
F32 = lambda a: np.ascontiguousarray(a, np.float32); I32 = lambda a: np.ascontiguousarray(a, np.int32)

# ---- meshes of quads: v (n,3), f (m,4) ----
def compact(v, f, *more):
    u, i = np.unique(f, return_inverse=True); return (v[u], i.reshape(f.shape).astype(np.int32)) + tuple(m[u] for m in more)
def edges(f): e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]); e = np.sort(e, 1); return e[e[:, 0] != e[:, 1]]
def rim(f):
    """Loops of open edges, each a list of points in order."""
    d = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]); d = d[d[:, 0] != d[:, 1]]; s = np.sort(d, 1); _, inv, c = np.unique(s, axis=0, return_inverse=True, return_counts=True); b = d[c[inv.ravel()] == 1]; nx = {int(a): int(q) for a, q in b}; out = []
    while nx:
        a = next(iter(nx)); l = [a]; q = nx.pop(a)
        while q != a and q in nx: l.append(q); q = nx.pop(q)
        out.append(np.array(l))
    return sorted(out, key=len, reverse=True)
def spread(v, f, n, k=.5, keep=None, fixed=None):
    """Even a surface out: n rounds of averaging with the neighbours."""
    e = np.unique(edges(f), axis=0); e = np.vstack([e, e[:, ::-1]]); c = np.maximum(np.bincount(e[:, 0], minlength=len(v)), 1).reshape((-1,) + (1,) * (v.ndim - 1)); m = 1 if fixed is None else (~fixed).reshape((-1,) + (1,) * (v.ndim - 1))
    for _ in range(n): a = np.zeros_like(v); np.add.at(a, e[:, 0], v[e[:, 1]]); v = v + (a / c - v) * k * m
    return v
def facing(v, f):
    n = np.cross(v[f[:, 2]] - v[f[:, 0]], v[f[:, 3]] - v[f[:, 1]]); o = np.zeros_like(v); [np.add.at(o, f[:, k], n) for k in range(4)]; return unit(o)
def finer(v, f, *more):
    """One step of Catmull-Clark. more: values per point, carried along."""
    n = len(v); fc = v[f].mean(1); d = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]); s = np.sort(d, 1); u, inv, c = np.unique(s, axis=0, return_inverse=True, return_counts=True); inv = inv.ravel(); m = len(f); fi = np.tile(np.arange(m), 4)
    acc = np.zeros((len(u), 3)); np.add.at(acc, inv, fc[fi]); mid = v[u].mean(1); inner = c == 2; ev = np.where(inner[:, None], (acc / np.maximum(c, 1)[:, None] + mid) / 2, mid)
    val = np.bincount(u.ravel(), minlength=n)[:, None]; F = np.zeros((n, 3)); [np.add.at(F, f[:, k], fc) for k in range(4)]; nf = np.maximum(np.bincount(f.ravel(), minlength=n), 1)[:, None]; F /= nf; R = np.zeros((n, 3)); [np.add.at(R, u[:, k], mid) for k in range(2)]; R /= np.maximum(val, 1); nv = (F + 2 * R + (val - 3) * v) / np.maximum(val, 1)
    bd = u[~inner]; ob = np.zeros(n, bool); ob[bd.ravel()] = True; B = np.zeros((n, 3)); bc = np.zeros(n); [np.add.at(B, bd[:, k], v[bd[:, 1 - k]]) for k in range(2)]; [np.add.at(bc, bd[:, k], 1) for k in range(2)]; nv[ob] = v[ob] * .75 + B[ob] / np.maximum(bc[ob], 1)[:, None] * .25
    E = [n + m + inv[k * m:(k + 1) * m] for k in range(4)]; C = n + np.arange(m); g = np.vstack([np.stack([f[:, k], E[k], C, E[(k - 1) % 4]], 1) for k in range(4)]).astype(np.int32); out = [np.vstack([nv, fc, ev]), g]
    for q in more: q2 = q.reshape(len(q), -1).astype(float); out.append(np.vstack([q2, q2[f].mean(1), q2[u].mean(1)]).reshape((-1,) + q.shape[1:]))
    return tuple(out)

def drop(v, f, im, L, soft, h_from, h_to, body_f, thick, move=1.0, rest=1.6, fps=60, sub=14, friction=.5, self=.007, damp=1.2, pin=None, under=(), gravity=9.81, path=None):
    """Let the garment fall while the body goes from one pose to the other. under: more cloth (points before and after, faces, thickness) that lies beneath."""
    nm, nr = int(move * fps), int(rest * fps); k = np.concatenate([np.linspace(0, 1, nm + 1) ** 2 * (3 - 2 * np.linspace(0, 1, nm + 1)), np.ones(nr)]); A = [h_from]; B = [h_to]; T = [tri(body_f)]; th = [np.full(len(T[0]), thick)]; o = len(h_from)
    for a, b, q, t in under: A.append(a); B.append(b); T.append(tri(q) + o); th.append(np.full(len(T[-1]), t)); o += len(a)
    A, B, T, th = np.vstack(A), np.vstack(B), I32(np.vstack(T)), F32(np.concatenate(th)); P = F32(np.stack([(path(q) if path else A * (1 - q) + B * q) for q in k])); x = F32(v.copy()); c, L, a = springs(v, f, L, soft)
    _L.cloth(len(x), _f(x), _f(F32(im)), _f(F32(v)), len(c), _i(c), _f(L), _f(a), P.shape[1], len(P), _f(P), len(T), _i(T), _f(th), ctypes.c_float(1 / fps), sub, ctypes.c_float(friction), ctypes.c_float(self), ctypes.c_float(damp), ctypes.c_float(gravity), None, _i(I32(pin)) if pin is not None else None, None); return x.astype(float)
def tri(f): return I32(f) if f.shape[1] == 3 else I32(np.vstack([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]))
def springs(v, f, stretch, soft):
    """stretch(a, b, kind) gives the length of each spring; soft: how much threads, weave and folds give (stiff is 0)."""
    e = np.unique(edges(f), axis=0); d = np.vstack([f[:, [0, 2]], f[:, [1, 3]]]); m = {}
    for q in f:
        for k in range(4): a, b = int(q[k]), int(q[(k + 1) % 4]); m.setdefault((min(a, b), max(a, b)), []).append((a, b, int(q[(k - 1) % 4]), int(q[(k + 2) % 4])))
    s = []
    for (lo, hi), l in m.items():
        if len(l) == 2:
            (a, _, a1, b1), (c, _, c1, d1) = l
            s += [(a1, d1), (b1, c1)] if a != c else [(a1, c1), (b1, d1)]
    s = np.array(s, np.int32); s = s[s[:, 0] != s[:, 1]]; c = np.vstack([e, d, s]); L = np.concatenate([stretch(e[:, 0], e[:, 1], 0), stretch(d[:, 0], d[:, 1], 1), stretch(s[:, 0], s[:, 1], 2)]); a = np.concatenate([np.full(len(e), soft[0]), np.full(len(d), soft[1]), np.broadcast_to(soft[2] if np.isscalar(soft[2]) else np.maximum(soft[2][s[:, 0]], soft[2][s[:, 1]]), len(s))]); r = np.random.default_rng(1).permutation(len(c)); return I32(c[r]), F32(L[r]), F32(a[r])

ARM = [i for i, j in enumerate(JOINTS) if j[0][:3] in ('arm', 'for', 'han')]; LEG = [i for i, j in enumerate(JOINTS) if j[0][:3] in ('thi', 'shi', 'foo', 'toe')]
class Wear:
    """One garment on one body. h: the body in the pattern pose, n: the same body at ease."""
    def __init__(s, h, n): s.h, s.n = h, n; s.J = h.J
    def limb(s, p, side):   # how far along the forearm a point is: 0 elbow, 1 wrist
        a, b = s.J[JI['fore_' + side]], s.J[JI['hand_' + side]]; return ((p - a) @ (b - a)) / ((b - a) @ (b - a))
    def top(s, hem=.96, cuff=.95, neck=(.012, .25), wide=0, ease=(.034, .030), even=14, off=.010, fine=1, slack=(.05, .09), round=(0, 0), tail=0, flare=.0, sleeves=True, rib=(0, 0, 0), collar=None, drop_front=0, close=.25):
        """hem, cuff (0 elbow, 1 wrist), neck (height above the neck joint, how much it falls towards the front), wide: opens the neck towards the shoulders; ease (body, arm) in metres; slack: extra length;
        round: extra width; tail: how far below the hem a coat goes on; rib: how much cuffs, hem and collar draw in."""
        h = s.h; V = h.V; f = GROUP['helper-tights']; c = V[f].mean(1); J = s.J; nk = J[JI['neck']]; am = WJ[:, ARM].sum(1)
        line = lambda p: p[:, 1] - nk[1] - neck[1] * (nk[2] - p[:, 2]) - neck[0] + wide * np.exp(-(p[:, 0] / .2) ** 2) + drop_front * np.clip((p[:, 2] - nk[2]) / .08, 0, 1) * np.exp(-(p[:, 0] / .09) ** 2)
        lk = lambda p: np.where(p[:, 0] > 0, s.limb(p, 'L'), s.limb(p, 'R')); fa = am[f].mean(1) > .5; keep = (c[:, 1] > hem) & (line(c) < 0); keep &= ~(fa & (lk(c) > cuff)); keep &= ~((c[:, 1] < hem) & ~fa)
        v, g, w = compact(V, f[keep], WJ); a = w[:, ARM].sum(1); L = rim(g); part = {}
        for l in L:   # square the raw edges
            m = v[l].mean(0)
            if len(l) < 8: continue
            if abs(m[0]) > .3: sd = 'L' if m[0] > 0 else 'R'; A, B = J[JI['fore_' + sd]], J[JI['hand_' + sd]]; d = unit(B - A); t = cuff * np.linalg.norm(B - A); v[l] += np.outer(t - (v[l] - A) @ d, d); part['cuff_' + sd] = l
            elif m[1] < hem + .06: v[l, 1] = hem; part['hem'] = l
            else: v[l, 1] -= line(v[l]) * .9; part['neck'] = l
        if tail:   # a coat goes on below the hips as one tube
            l = part['hem']; ctr = v[l].mean(0); r = v[l] - ctr; r[:, 1] = 0; k = max(1, int(round_(tail / .034))); base = len(v); rows = [l]; add = []; aw = []
            for q in range(1, k + 1): y = tail * q / k; add.append(ctr + r * (1 + flare * y / .6) + [0, -y, 0]); aw.append(w[l]); rows.append(np.arange(len(l)) + base + (q - 1) * len(l))
            v = np.vstack([v] + add); w = np.vstack([w] + aw); a = np.concatenate([a, np.zeros(k * len(l))]); fs = []
            for p, q in zip(rows[:-1], rows[1:]): fs.append(np.stack([p, q, np.roll(q, -1), np.roll(p, -1)], 1))
            nf = np.vstack(fs).astype(np.int32); u = np.sort(np.stack([l, np.roll(l, -1)], 1), 1)[0]; q0 = next(q for q in g if u[0] in q and u[1] in q); i0 = list(q0).index(l[0]); same = q0[(i0 + 1) % 4] == l[1]; nf = nf[:, ::-1] if same == (nf[0][1] != l[1]) and False else nf; g = np.vstack([g, nf])
        for _ in range(fine): v, g, w = finer(v, g, w)
        s.w = w; a = w[:, ARM].sum(1); s.arm = a; nn = facing(v, g); nn *= np.sign(((v - np.where((a > .5)[:, None], v, v.mean(0))) * nn).sum(1).mean() or 1); e = ease[0] * (1 - a) + ease[1] * a; nr = next((l for l in rim(g) if v[l].mean(0)[1] > h.height * .7 and abs(v[l].mean(0)[0]) < .1), None)
        if nr is not None: z = np.clip(_near(v, v[nr]) / .10, 0, 1); e = e * (close + (1 - close) * z * z * (3 - 2 * z))
        q = spread(v + nn * e[:, None], g, even, .5, fixed=None); d = ((q - v) * nn).sum(1); q += nn * np.maximum(off - d, 0)[:, None]
        for l in rim(g):   # the openings are cut clean
            nk_ = q[l].mean(0)[1] > h.height * .7 and abs(q[l].mean(0)[0]) < .1
            for _ in range(22 if nk_ else 6): q[l] = q[l] * .5 + (np.roll(q[l], 1, 0) + np.roll(q[l], -1, 0)) * .25
            if nk_:   # and the cloth beside a neck follows it
                m = _near(q, q[l]); m = np.clip(1.2 - m / .05, 0, 1)[:, None] * 1.; m[l] = 0
                for _ in range(10): q = q + (spread(q, g, 1) - q) * m
        s.v, s.f = q, g; s.edge = {}
        for l in rim(g):
            m = q[l].mean(0); s.edge['cuff_L' if m[0] > .3 else 'cuff_R' if m[0] < -.3 else 'neck' if m[1] > 1.2 * h.height / 1.8 else 'hem'] = l
        s.slack, s.round, s.rib = slack, round, rib; s.near = {k: _near(q, q[l]) for k, l in s.edge.items()}; return s
    def lengths(s, a, b, kind):
        q, J = s.v, s.J; e = q[a] - q[b]; l = np.linalg.norm(e, axis=1); m = s.arm[a] > .5; ax = np.where(m[:, None], unit(np.where(q[a][:, :1] > 0, J[JI['hand_L']] - J[JI['arm_L']], J[JI['hand_R']] - J[JI['arm_R']])), [0, 1., 0]); c = ((e * ax).sum(1) / np.maximum(l, 1e-9)) ** 2
        r = 1 + c * np.where(m, s.slack[1], s.slack[0]) + (1 - c) * np.where(m, s.round[1], s.round[0])
        for k, d in s.near.items():
            t = s.rib[{'c': 0, 'h': 1, 'n': 2}[k[0]]]
            if t: x = np.exp(-(d[a] / .03) ** 2); r *= 1 - t * x * (1 - c)
        return l * r
    def fall(s, soft=(1e-8, 2e-5, 6e-4), thick=.004, stiff_edge=0, **kw):
        b = np.full(len(s.v), soft[2]); 
        if stiff_edge:
            for k, d in s.near.items(): b = b * (1 - np.exp(-(d / .025) ** 2) * stiff_edge)
        s.x = drop(s.v, s.f, kw.pop('im', np.ones(len(s.v))), s.lengths, (soft[0], soft[1], b), s.h.V, s.n.V, GROUP['body'], thick, **kw); return s
def round_(x): return np.floor(x + .5)
def _near(q, l):
    d = np.full(len(q), 1e9)
    for i in range(0, len(l)): d = np.minimum(d, ((q - l[i]) ** 2).sum(1))
    return np.sqrt(d)
def rays(o, d, far, v, t, cell=.02):
    o, d, v, t = F32(o), F32(d), F32(v), tri(t); r = np.zeros(len(o), np.float32); _L.rays(len(o), _f(o), _f(d), ctypes.c_float(far), _f(v), len(t), _i(t), ctypes.c_float(cell), _f(r)); return r
def closest(p, v, t, cell=.02, reach=.5):
    p, v, t = F32(p), F32(v), tri(t); i = np.zeros(len(p), np.int32); u = np.zeros((len(p), 2), np.float32); d = np.zeros(len(p), np.float32); _L.closest_all(len(p), _f(p), _f(v), len(t), _i(t), ctypes.c_float(cell), ctypes.c_float(reach), _i(i), _f(u), _f(d)); return t[i], np.stack([1 - u.sum(1), u[:, 0], u[:, 1]], 1), d
def sample(val, idx, bary): return np.einsum('nk,nk...->n...', bary, val[idx])

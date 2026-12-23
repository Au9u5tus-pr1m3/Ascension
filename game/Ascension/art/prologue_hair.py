"""Hair for the film's people. A few hundred guide hairs grow from the scalp in the direction they are combed, fall under their own weight onto the
head and shoulders (prologue_cloth.c again), and thousands of fine ribbons follow them in locks, with some that will not."""
import numpy as np, ctypes
from prologue_wear import *; from prologue_wear import _L, _f, _i
def tangent(d, n): return unit(d - n * (d * n).sum(-1, keepdims=True))
class Scalp:
    def __init__(s, n):
        """n: the body as it stands."""
        s.h = n; hw = WJ[:, JI['head']] > .9; b = np.zeros(len(V0), bool); b[BODY] = True; p = n.V[hw & b]; ear = np.zeros(len(V0), bool); ear[_ear()] = True; e = n.V[ear & (n.V[:, 0] > 0)]; s.ear = e.mean(0)
        s.c = np.array([0, s.ear[1] + .020, s.ear[2] + .012]); s.r = np.array([p[:, 0].max() - .012, p[:, 1].max() - s.c[1], (p[:, 2].max() - .03 - p[:, 2].min()) / 2]); f = GROUP['body']; k = WJ[f, JI['head']].min(1) > .5; k &= ~ear[f].all(1); s.t = tri(f[k]); s.V = n.V; s.t = s.t[s.line(s.V[s.t].mean(1)) > -.012]
    def line(s, p, front=.046, temple=.030, over=-.004, nape=-.056, burn=-.030):
        """Metres above the hairline, measured up the head. Points round the head: forehead, temples, sideburns, over and behind the ear, nape."""
        d = p - s.c; a = np.degrees(np.arctan2(np.abs(d[..., 0]), d[..., 2])); k = np.array([[0, front], [22, front + .001], [44, temple + .012], [56, temple - .004], [66, .000], [73, burn], [82, burn], [88, over], [104, over + .004], [116, -.022], [132, nape + .012], [150, nape], [180, nape - .003]]); return d[..., 1] - np.interp(a, k[:, 0], k[:, 1])
    def roots(s, n, seed=0, soft=.006, **kw):
        r = np.random.default_rng(seed); q = s.V[s.t]; w = np.linalg.norm(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]), axis=1); i = r.choice(len(q), n * 3, p=w / w.sum()); u = r.random((n * 3, 2)); u = np.where(u.sum(1, keepdims=True) > 1, 1 - u, u); p = q[i, 0] + (q[i, 1] - q[i, 0]) * u[:, :1] + (q[i, 2] - q[i, 0]) * u[:, 1:]
        k = r.random(n * 3) < np.clip(s.line(p, **kw) / soft + .5, 0, 1); return p[k][:n]
    def out(s, p): return unit((p - s.c) / np.maximum(s.r, .01) ** 2)
def _ear():
    """The points that make up the ears themselves, without the skin around them."""
    o = []
    for a in 'lr': d = np.abs(target(f'ears/{a}-ear-scale-incr')).sum(1); q = np.nonzero(d > .30 * d.max())[0]; x = np.abs(V0[q, 0]); fl = np.nonzero(np.abs(target(f'ears/{a}-ear-flap-incr')).sum(1) > 1e-4)[0]; o.append(q[(x > np.percentile(x, 40)) & (V0[q, 1] < V0[fl, 1].max() + .003)])
    return np.unique(np.concatenate(o))
def guides(sc, root, first, length, steps, body_v, body_f, bend=3e-7, seconds=1.4, friction=.35, gap=.0022, thick=None, gravity=9.81, damp=3.0, curl=0, seed=3):
    """first: unit direction in which each hair leaves the head. Hairs fall from there."""
    n = len(root); r = np.random.default_rng(seed); s = np.linspace(0, 1, steps + 1); L = np.asarray(length)[:, None]; x = root[:, None] + first[:, None] * (s[None, :, None] * L[..., None])
    if curl: x += curl * np.sin(s[None, :, None] * np.pi * 2 * r.uniform(.6, 1.4, (n, 1, 1)) + r.uniform(0, 6.3, (n, 1, 3))) * s[None, :, None]
    P = x.reshape(-1, 3); idx = np.arange(n * (steps + 1)).reshape(n, -1); e = np.stack([idx[:, :-1].ravel(), idx[:, 1:].ravel()], 1); b = np.stack([idx[:, :-2].ravel(), idx[:, 2:].ravel()], 1); seg = np.linalg.norm(P[e[:, 0]] - P[e[:, 1]], axis=1); l2 = np.linalg.norm(P[b[:, 0]] - P[b[:, 1]], axis=1)
    c = I32(np.vstack([e, b])); LL = F32(np.concatenate([seg, l2])); a = F32(np.concatenate([np.full(len(e), 1e-9), np.full(len(b), bend)])); im = np.ones(len(P)); im[idx[:, :2].ravel()] = 0; nf = int(seconds * 60); T = I32(tri(body_f)); B = F32(np.repeat(body_v[None], nf, 0)); X = F32(P.copy()); th = F32(np.full(len(T), .0035) if thick is None else thick)
    _L.cloth(len(X), _f(X), _f(F32(im)), _f(F32(P)), len(c), _i(c), _f(LL), _f(a), B.shape[1], nf, _f(B), len(T), _i(T), _f(th), ctypes.c_float(1 / 60), 12, ctypes.c_float(friction), ctypes.c_float(gap), ctypes.c_float(damp), ctypes.c_float(gravity), None, None, None); return X.reshape(n, steps + 1, 3).astype(float)
def follow(g_root, g, root, side_g=None, side=None, steps=None, k=3, lock=.55, locks=None, frizz=.0025, stray=.04, vary=.12, seed=5, thin=1.0):
    """Many hairs from few: each takes the shape of the guides beside it, leans into its lock towards the tip, and a few go their own way."""
    r = np.random.default_rng(seed); n, S = len(root), g.shape[1]; o = np.zeros((n, S, 3)); rel = g - g[:, :1]; tot = np.zeros(n); D = ((root[:, None] - g_root[None]) ** 2).sum(2)
    if side is not None: D = D + 9. * (side[:, None] * side_g[None] < 0)
    I = np.argsort(D, 1)[:, :k]
    for j in range(k): w = 1 / (np.take_along_axis(D, I[:, j:j + 1], 1)[:, 0] + 2e-5) ** 1.2; o += rel[I[:, j]] * w[:, None, None]; tot += w
    c = o / tot[:, None, None]; T = np.linspace(0, 1, S)[None, :, None]; c *= (1 + r.normal(0, vary, (n, 1, 1)) * T); c += root[:, None]
    if lock:
        m = locks or max(20, n // 26); ctr = r.choice(n, m, replace=False); DD = ((root[:, None] - root[ctr][None]) ** 2).sum(2)
        if side is not None: DD = DD + 9. * (side[:, None] * side[ctr][None] < 0)
        w = ctr[np.argmin(DD, 1)]; sh = lock * r.uniform(.45, 1.15, (n, 1, 1)); c = c + (c[w] - c) * np.clip(sh, 0, .95) * T ** 1.3
    ph = r.uniform(0, 6.283, (n, 1, 3)); fr = r.uniform(2, 7, (n, 1, 3)); c += frizz * np.sin(T * fr + ph) * T * r.uniform(.3, 1.6, (n, 1, 1)); odd = r.random(n) < stray; c[odd] += (r.normal(0, 1, (odd.sum(), 1, 3)) * frizz * 5.5) * T ** 1.6
    if steps and steps + 1 != S: t = np.linspace(0, S - 1, steps + 1); i = np.minimum(t.astype(int), S - 2); f = (t - i)[None, :, None]; c = c[:, i] * (1 - f) + c[:, i + 1] * f
    return c
def ribbons(c, width=.0006, seed=8, tip=.25):
    """Flat ribbons, each turned at random: points, faces, uv (across, along)."""
    r = np.random.default_rng(seed); n, S = c.shape[:2]; t = unit(np.gradient(c, axis=1)); a = unit(np.cross(t, r.normal(size=(n, 1, 3)))); T = np.linspace(0, 1, S); w = width * (1 - (1 - tip) * T ** 2.2)[None, :, None] * r.uniform(.65, 1.35, (n, 1, 1)); v = np.stack([c - a * w / 2, c + a * w / 2], 2).reshape(-1, 3)
    i = np.arange(n)[:, None] * 2 * S + 2 * np.arange(S - 1)[None]; f = np.stack([i, i + 1, i + 3, i + 2], -1).reshape(-1, 4).astype(np.int32); uv = np.stack([np.tile([0., 1.], n * S), np.repeat(np.tile(T, n), 2)], 1); nn = np.repeat(unit(np.cross(a, t)).reshape(-1, 3), 2, 0); return v, f, uv, np.repeat(r.random(n), 2 * S), np.repeat(t.reshape(-1, 3), 2, 0)

def spin(d, ax, deg): a = np.radians(deg)[..., None] if np.ndim(deg) else np.radians(deg); return d * np.cos(a) + np.cross(ax, d) * np.sin(a) + ax * (ax * d).sum(-1, keepdims=True) * (1 - np.cos(a))
def messy(sc, body_v, body_f, n=13000, top=.060, side=.026, back=.017, seed=4, lift=(1.0, .22), sweep=(-.62, .10, -.30), locks=430, hold=2.5e-9, steps=None):
    """A man's hair a few weeks after the barber: short at the neck and round the ears, longer and pushed over to one side on top."""
    r = np.random.default_rng(seed); g = sc.roots(700, seed); whorl = sc.c + sc.r * [.16, .93, -.50]
    u = sc.out(g); h = np.clip((g[:, 1] - sc.c[1]) / sc.r[1], -.6, 1); t = np.clip((h - .22) / .46, 0, 1); fw = np.clip((g[:, 2] - sc.c[2]) / sc.r[2], -1, 1); d = tangent(tangent(g - whorl, u) + [0, -.5, -.25], u)
    d = tangent(d * (1 - t * np.clip(fw + .75, 0, 1))[:, None] + (t * np.clip(fw + .75, 0, 1) * 1.6)[:, None] * tangent(np.broadcast_to(sweep, g.shape), u), u); d = tangent(spin(d, u, r.normal(0, 14 + 16 * t)), u)
    L = (back + (side - back) * np.clip((g[:, 1] - sc.c[1] + .055) / .06, 0, 1) + (top - side) * t) * r.uniform(.70, 1.12, len(g)) * (1 + .30 * t * np.clip(fw, 0, 1)); k = lift[1] + (lift[0] - lift[1]) * t
    G = guides(sc, g, unit(d + u * (k * r.uniform(.55, 1.4, len(g)))[:, None]), L, 8, body_v, body_f, bend=hold, seconds=.6, gap=.004, gravity=9.8, curl=.004); return follow(g, G, sc.roots(n, seed + 1), steps=steps, k=3, lock=.66, locks=locks, frizz=.0024, stray=.05, vary=.14, seed=seed)
def shield(sc, V, f, half=.050):
    """An egg before the face that only hair can feel: it falls to both sides of it."""
    n, m = 26, 15; a = np.linspace(0, 2 * np.pi, n, endpoint=False); b = np.linspace(-1.5, 1.5, m); P = np.stack([np.outer(np.cos(b), np.cos(a)), np.outer(np.sin(b), np.ones(n)), np.outer(np.cos(b), np.sin(a))], -1).reshape(-1, 3); c = sc.c + [0, -.060, sc.r[2] * .62]; i = np.arange(n * m).reshape(m, n); q = np.stack([i[:-1], np.roll(i, -1, 1)[:-1], np.roll(i, -1, 1)[1:], i[1:]], -1).reshape(-1, 4).astype(np.int32)
    v = c + P * [half, .108, .072]; q = q[:, ::-1] if (facing(v, q) * P).sum() < 0 else q; return np.vstack([V, v]), np.vstack([f, q + len(V)]).astype(np.int32)
def bob(sc, body_v, body_f, n=15000, jaw=-.092, nape=-.066, part=.016, seed=6, lift=.50, wave=.006, tuck=-1, locks=420, clear=.050, steps=None, soft=9e-8):
    """Hair to just under the ear, parted a little to one side and shorter at the neck. tuck: the side on which it is pushed back behind the ear (1 her left, -1 her right, 0 neither)."""
    r = np.random.default_rng(seed); g = sc.roots(900, seed); crown = sc.c + sc.r * [.14, .97, -.34]; sidef = lambda p: np.where(p[:, 0] > part, 1., -1.); sg = sidef(g)
    u = sc.out(g); fw = np.clip((g[:, 2] - crown[2]) / .05, 0, 1); back = np.where(sg == tuck, -1.15, -.30); a = tangent(np.stack([sg, np.zeros(len(g)), back], 1), u); b = tangent(g - crown, u); d = tangent(a * fw[:, None] + b * (1 - fw)[:, None], u); d = tangent(spin(d, u, r.normal(0, 7, len(g))), u)
    hi = np.clip((g[:, 1] - sc.c[1]) / sc.r[1], -.7, 1); z = np.clip((g[:, 2] - sc.c[2]) / sc.r[2] * .8 + .55, 0, 1); end = nape + (jaw - nape) * z; L = np.where(hi > 0, -end + .150 * np.arcsin(np.clip(hi, 0, 1)) / 1.57, np.maximum(g[:, 1] - sc.c[1] - end, .022)) * r.uniform(.80, 1.05, len(g)) + .010
    if clear: body_v, body_f = shield(sc, body_v, body_f, clear)
    G = guides(sc, g, unit(d + u * (lift * r.uniform(.5, 1.5, len(g)))[:, None]), L, 14, body_v, body_f, bend=soft, seconds=2.0, gap=.0044, friction=.15, damp=2.4, curl=wave)
    d = (G - sc.c) * [1, 0, 1]; e = sc.r[[0, 2]] + [.020, .018]; rho = np.sqrt((d[..., 0] / e[0]) ** 2 + (d[..., 2] / e[1]) ** 2); low = np.clip((sc.c[1] - G[..., 1]) / .10, 0, 1.4); top = 1.10 - .13 * low ** 1.5; over_ = np.maximum(rho - top, 0); k = (top + over_ * .22) / np.maximum(rho, 1e-6); k = np.where(rho > top, k, 1); G = np.where((np.arange(G.shape[1])[None, :, None] > 1), G + d * (k - 1)[..., None], G)   # the ends turn in towards the neck
    q = sc.roots(n, seed + 1); m = sc.roots(26000, seed + 2); m = m[(np.abs(m[:, 0] - part) < .009) & (m[:, 2] > crown[2] - .01)][:1400]; q = np.vstack([q, m]); return follow(g, G, q, sg, sidef(q), steps, k=3, lock=.58, locks=locks, frizz=.0042, stray=.06, vary=.075, seed=seed)

"""
Where the crawlers live. One command, run again whenever a stop changes:

    python3 art/ext_crawl_fit.py --changed       every stop that is not the one that was measured last time
    python3 art/ext_crawl_fit.py gyroscope node  only these (the rest of the file is kept)
    python3 art/ext_crawl_fit.py                 all of them, from the start (about ten minutes on four cores)
    ... --minutes 2                              stop after that long; run the same command again until it says ALL MEASURED

It reads every assets/models/ark/<id>.glb and .json and writes assets/models/props/crawler_ways.json. It also drills the holes for the crawl
ports into the .glb and notes them in the .json ("bored"). A stop that is built again has no holes until this has been run again; until then
the game leaves its ports out. How to run it on Praj's PC: docs/build/MODULES.md, last section.

How it works. A ball of 0.45 m is rolled round the inside of the stop. Where it cannot go, no robot goes; the skin it leaves is
smooth, bridges narrow gaps and rounds every corner, and a body riding on that skin cannot touch anything. On the skin it picks
places to stand, joins them with routes over floor, wall and ceiling, and then walks every route in numbers: each footfall is a
real spot of metal found by rays, flat enough for the round foot, with the whole leg clear of everything for as long as it stands
there and on its way there. A route with one step that touches is thrown away. What is left is written down, footfalls and all,
and the game only plays it. Needs numpy, scipy and gcc.
"""
try: import scipy
except ImportError: import os, sys; os.execvp('python3', ['python3'] + sys.argv)      # Blender's own Python has no scipy
from crawl_robot import *; from crawl_bore import clip_all, bored, bore, BORE
import time, glob, collections
from scipy import ndimage as nd, sparse as sp
from scipy.sparse.csgraph import dijkstra, connected_components
from scipy.spatial import cKDTree
WAYS = os.path.join(PROPS, 'crawler_ways.json'); QUIET = {'glass_bridge', 'crown', 'cabin', 'approach', 'chair', 'door', 'grove_life', 'waking_pod', 'stacks', 'lab_windows_craft', 'lab_windows_table', 'well_aft', 'well_fore'}
RC, H, CELL = .45, .04, .075; MARGIN = .010                # ball, grid, spacing of the net; air left round every part
STEP = .14; HEAD = 8                                       # body travel per half stride on the flat; headings at a standing place
rng = np.random.default_rng(7)

SWEEPS = {}
def sweeps():
    """Where moving parts were seen to go in two minutes of play (src/Test/CrawlDay.cs --sweep), if somebody has asked."""
    if not SWEEPS and os.path.exists(f := os.path.join(HERE, 'crawl_sweeps.json')): SWEEPS.update(json.load(open(f)))
    return SWEEPS
class Stop:
    """One stop's metal: what can be stood on, what is glass, what moves, and where Noah walks."""
    def __init__(s, id, ark=None):
        ark = ark or ARK; s.id = id; s.J = json.load(open(f'{ark}/{id}.json')); s.L = float(s.J['length']); st, gl, mv, s.part = [], [], [], {}
        for m in read(f'{ark}/{id}.glb'):
            if any(c.endswith('-colonly') for c in m['chain']): continue
            n = [c for c in m['chain'] if c.startswith('mv_')]
            if n: s.part.setdefault(n[-1], []).append((m['tri'] - m['t']) @ m['R'])
            (mv if n else gl if m['mat'].startswith('glass') and not m['mat'].startswith('glass_floor') else st).append(m['tri'])
        none = np.zeros((0, 3, 3), F); s.solid = np.concatenate(st or [none]); s.glass = np.concatenate(gl or [none]); s.moving = np.concatenate(mv or [none]); s.build(); pt = [m for m in s.J['markers'] if m['name'] == 'path']; pr = pt[0]['props'] if pt else {}; s.path = np.array(pr['pts'], float) if 'pts' in pr else np.array([[0, z] for z in np.arange(0, s.L + .01, .5)]); s.ys = np.array(pr.get('ys', np.zeros(len(s.path))), float)
        if id == 'node': s.path = np.array([[0, z] for z in np.arange(-2, 2.01, .5)] + [[x, 0] for x in np.arange(-2, 2.01, .5)]); s.ys = np.zeros(len(s.path))
        s.far = 2.7; s.clear = np.concatenate([s.solid, s.moving]); s.V = Tris(s.clear)
    def build(s): s.all = np.concatenate([s.solid, s.glass, s.moving]); s.B = Tris(s.all); s.nsolid = len(s.solid)
    def M_near(s, T):
        """Does anything that moves, or glass, reach into the hole a port would need?"""
        o = [x for x in (s.moving, s.glass) if len(x)]
        if not o: return False
        q = (np.concatenate(o).reshape(-1, 3) - T[:3, 3]); h = q @ T[:3, 1]; r = np.linalg.norm(q - h[:, None] * T[:3, 1], axis=1); return bool(((r < .46) & (h > -.45) & (h < .3)).any())
    def drilled(s, Ts):
        """The same stop with round holes in it."""
        import copy; q = copy.copy(s); q.solid = clip_all(s.solid, Ts); q.build(); return q
    def part_at(s, c, r):
        """Only what is within r of a point: quick to drill and to try things in."""
        import copy; q = copy.copy(s); cut = lambda t: t[((t.min(1) < c + r) & (t.max(1) > c - r)).all(1)] if len(t) else t; q.solid, q.glass, q.moving = cut(s.solid), cut(s.glass), cut(s.moving); q.build(); return q
    def plus(s, solid, other=None):
        """The same stop with more metal in it."""
        import copy; q = copy.copy(s); q.solid = np.concatenate([s.solid, f32(solid)]); q.glass = s.glass if other is None else np.concatenate([s.glass, f32(other)]); q.build(); return q
    def noah(s, p):
        """How far a point is from the room Noah's body needs on his way through."""
        a, b = s.path[:-1], s.path[1:]; q = p[..., None, [0, 2]] - a; d = b - a; dd = (d * d).sum(-1); t = np.clip((q * d).sum(-1) / np.maximum(dd, 1e-9), 0, 1); r = np.linalg.norm(q - t[..., None] * d, axis=-1); r = np.where(dd > 1, 9, r) if s.id == 'node' else r; h = s.ys[:-1] * (1 - t) + s.ys[1:] * t; y = p[..., 1, None] - h; return np.hypot(np.maximum(r - .27, 0), np.maximum(np.maximum(y - 1.92, -y), 0)).min(-1)

# ------------------------------------------------------------------ the skin and the net on it
def skin(S):
    z0, z1 = (-2., 2.) if S.id == 'node' else (0., S.L); lo = np.array([-5.4, min(-2.5, S.ys.min() - 1.2), z0 - .2]); hi = np.array([5.4, 4.95, z1 + .2]); g = Grid(lo, hi, H); g.mark(S.all); zc = g.o[2] + (np.arange(g.n[2]) + .5) * H; g.g[zc < z0 + .02] = 1; g.g[zc > z1 - .02] = 1
    if S.id == 'node': xc = g.o[0] + (np.arange(g.n[0]) + .5) * H; g.g[:, :, np.abs(xc) > 1.98] = 1
    D = g.field(g.g); lab, nl = nd.label(D >= RC); del D; seeds = np.column_stack([S.path[:, 0], S.ys + 1.15, S.path[:, 1]]); c = np.clip(g.cell(seeds), 0, np.array(g.g.shape) - 1); ids = np.unique(lab[tuple(c.T)]); ids = ids[ids > 0]
    if not len(ids): return None
    in_ = np.zeros(nl + 1, np.uint8); in_[ids] = 1; room = in_[lab]; del lab; D2 = g.field(room); del room; lev = RC - RIDE; i = np.argwhere((D2 > lev - H * .55) & (D2 < lev + H * .55)); p = g.centre(i); up = unit(-g.slope(D2, p, H * 1.5)); p = p + up * (g.at(D2, p) - lev)[:, None]
    end = .55 if S.id != 'node' else .75; ok = (p[:, 2] > z0 + end) & (p[:, 2] < z1 - end) & (np.abs(p[:, 0]) < 5.2)
    if S.id == 'node': ok &= np.abs(p[:, 0]) < 1.25
    p, up = p[ok], up[ok]
    if len(p) < 50: return None
    k = np.floor(p / CELL).astype(np.int64); off = np.linalg.norm(p / CELL - k - .5, axis=1); o = np.argsort(off); _, u = np.unique(k[o] @ [73856093, 19349663, 83492791], return_index=True); p, up = p[o[u]], up[o[u]]
    # thin out neighbours that are nearly on top of each other
    t = cKDTree(p); drop = np.zeros(len(p), bool)
    for a, b in sorted(t.query_pairs(.05)): drop[b] |= not drop[a]
    S.g, S.D2, S.lev = g, D2, lev; S.Dm = None
    if len(S.moving):
        m = Grid(lo, hi, H); m.mark(S.moving)
        for n, places in sweeps().get(S.id, {}).items():
            if n not in S.part or len(places) < 2: continue
            t = np.concatenate(S.part[n]).reshape(-1, 3, 3); c = np.unique(np.round(np.concatenate([t.reshape(-1, 3), t.mean(1), (t[:, 0] + t[:, 1]) / 2, (t[:, 1] + t[:, 2]) / 2]) / .03).astype(int), axis=0) * .03
            for M in np.array(places).reshape(-1, 3, 4): q = m.cell(c @ M[:, :3].T + M[:, 3]); q = q[((q >= 0) & (q < m.g.shape)).all(1)]; m.g[tuple(q.T)] = 1
        S.Dm = m.field(m.g)
    return p[~drop], up[~drop]
def ride(S, p, it=3):
    """Put points back on the skin; returns them and which way is up there."""
    for _ in range(it): u = unit(-S.g.slope(S.D2, p, H * 1.6)); p = p + u * (S.g.at(S.D2, p) - S.lev)[:, None]
    return p, unit(-S.g.slope(S.D2, p, H * 1.6))
def off_path(S, p):
    """How far a robot is from where Noah's body is, on the nearest stretch of his way."""
    a, b = S.path[:-1], S.path[1:]; q = p[:, None, [0, 2]] - a; d = b - a; t = np.clip((q * d).sum(-1) / np.maximum((d * d).sum(-1), 1e-9), 0, 1); r = np.linalg.norm(q - t[..., None] * d, axis=-1); h = S.ys[:-1] * (1 - t) + S.ys[1:] * t; y = p[:, 1, None] - h; return np.hypot(r, np.maximum(np.maximum(y - 2.1, .3 - y), 0)).min(1)
def near_him(S, p, up):
    """Keep what he can see from the path, through glass too, and not too far off."""
    k = off_path(S, p) < S.far; p, up = p[k], up[k]; st = max(1, int(.9 / max(.05, np.linalg.norm(S.path[1] - S.path[0])))); seen = np.zeros(len(p))
    for (x, z), h in zip(S.path[::st], S.ys[::st]): e = np.array([x, h + 1.6, z]); d = p - e; r = np.linalg.norm(d, axis=1); k = np.where(r < 6.5)[0]; t, i = S.V.rays(np.broadcast_to(e, p[k].shape), d[k] / r[k, None], r[k]); seen[k] += t > r[k] - .24
    q = np.where(seen > 0)[0]; ok = np.zeros(len(p), bool)
    if len(q): ok = cKDTree(p[q]).query(p, distance_upper_bound=.35)[0] < .35
    return p[ok], up[ok], seen[ok]
TILT = np.array([0, .5, 1.])
def feel(S, p, up, seen):
    """For each point: share of good metal the feet would find round it, whether it is out of Noah's way, clear of moving parts."""
    if len(p) > 30000: q = [feel(S, p[k:k + 30000], up[k:k + 30000], seen[k:k + 30000]) for k in range(0, len(p), 30000)]; return {k: np.concatenate([v[k] for v in q]) for k in q[0]}
    n = len(p); x = unit(np.cross(up, np.where(np.abs(up[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]))); y = np.cross(up, x); A = np.linspace(0, 2 * np.pi, 12, endpoint=False); ring = np.stack([np.cos(A), np.sin(A)], 1); out = ring[:, 0, None] * x[:, None] + ring[:, 1, None] * y[:, None]; o = (p - up * RIDE)[:, None] + out * .28; d = -unit(up[:, None, None] + TILT[:, None] * out[:, :, None]); O = o[:, :, None] - d * .13
    t, i = S.B.rays(O, d, .34); N = S.B.n[np.maximum(i, 0)]; good = (i >= 0) & (i < S.nsolid) & (np.abs((N * d).sum(-1)) > .45) & (np.abs((N * up[:, None, None]).sum(-1)) > .30); f = dict(hold=good.any(2).mean(1), seen=seen); q = np.concatenate([p[:, None] + up[:, None] * .1, p[:, None] - up[:, None] * .08 + out * .30], 1); f['way'] = S.noah(q).min(1); f['mv'] = S.g.at(S.Dm, p) if S.Dm is not None else np.full(n, 9.); return f
def net(S, p, up, f):
    ok = (f['hold'] > .64) & (f['mv'] > .42); T = cKDTree(p); pr = T.query_pairs(CELL * 1.75, output_type='ndarray'); a, b = pr.T; d = p[b] - p[a]; l = np.linalg.norm(d, axis=1); k = ok[a] & ok[b] & ((up[a] * up[b]).sum(1) > .80) & (np.abs((d * unit(up[a] + up[b])).sum(1)) < .55 * l); a, b, l = a[k], b[k], l[k]
    c = 1 + 6. * (1 - f['hold']) + 3. * (f['way'] < .10) + 1.2 * (up[:, 1] > .7) + .5 * (f['seen'] == 0); w = l * (c[a] + c[b]) / 2; G = sp.csr_matrix((np.concatenate([w, w]), (np.concatenate([a, b]), np.concatenate([b, a]))), shape=(len(p),) * 2); n, lab = connected_components(G); return G, ok, lab
def main_part(S, p, up, f):
    """The points that hang together with most of the others."""
    G, ok, lab = net(S, p, up, f); return ok & (lab == np.bincount(lab[ok]).argmax()) if ok.any() else ok
def places(S, p, up, f, G, ok, lab, want, first=()):
    """Standing places, spread out over what he can see: walls and ceilings first. `first` are places that must be there."""
    T = cKDTree(p); flat = np.array([(up[j] @ up[i]).min() for i, j in enumerate(T.query_ball_point(p, .27))]); big = np.bincount(lab[ok]).argmax() if ok.any() else -1; can = ok & np.isin(lab, [c for c in np.argsort(-np.bincount(lab[ok]))[:6] if (lab[ok] == c).sum() > 260]) & (f['hold'] > .9) & (f['way'] > .12) & (f['seen'] >= 2) & (flat > .955) & (f['mv'] > .5); i = np.where(can)[0]
    if not len(i): return []
    pull = np.where(up[i, 1] > .7, .62, np.where(up[i, 1] < -.7, 1.05, 1.)) * (1 + .04 * np.minimum(f['seen'][i], 6)); near = np.full(len(i), 1e9); out = list(first); mid = p[i].mean(0); k = np.argmax(pull * 1. - .05 * np.linalg.norm(p[i] - mid, axis=1))
    for j in out: near = np.minimum(near, np.minimum(dijkstra(G, indices=j)[i], 1.6 * np.linalg.norm(p[i] - p[j], axis=1)))
    if len(out): k = int(np.argmax(near * pull))
    while len(out) < want:
        out.append(i[k]); d = dijkstra(G, indices=i[k])[i]; near = np.minimum(near, np.minimum(d, 1.6 * np.linalg.norm(p[i] - p[i[k]], axis=1))); s = near * pull; k = int(np.argmax(s))
        if near[k] < .85: break
    return out

# ------------------------------------------------------------------ walking in numbers (the work is done in crawl_geo.c)
TUCK = np.array([[.86, .055], [.80, .10], [.72, .07], [.95, .09], [.70, .13]])      # where a leg is held that has nothing to stand on: how far out, how high
_k = f32([RIDE, COXA, FEMUR, TIBIA, BALL, R_COXA, R_THIGH, R_SHIN, .0165]); _rb = [f32(HIP), f32(OUT), f32(SIDE), f32(HOME), _k, f32(SA), f32(SB), f32(SR), f32(TUCK)]
L.robot(*[P(a) for a in _rb[:5]], ct.c_int32(len(SR)), *[P(a) for a in _rb[5:8]], ct.c_int32(len(TUCK)), P(_rb[8])); L.lay.restype = L.stand.restype = ct.c_int32; L.crouch.restype = L.sway.restype = ct.c_float; L.taps.restype = ct.c_int32; _i, _p, _f = ct.c_int32, ct.c_void_p, ct.c_float
def frames(R): return f32(R).reshape(-1, 9)
def shell_free(S, R, p): R, p = frames(R), f32(p).reshape(-1, 3); d = np.empty(len(p), F); L.shell_airs(_p(S.B.h), ct.c_int64(len(p)), P(R), P(p), P(d)); return d
def stance(S, R, p, ride=RIDE, wide=1.):
    """Six feet (contact, normal) for a body that stands still, or None."""
    o = np.empty((6, 6), F); S.leg = L.stand(_p(S.B.h), _i(S.nsolid), P(S.B.n), P(frames(R)), P(f32(p)), _f(ride), _f(wide), _f(MARGIN), P(o)); return None if S.leg else o
class Way:
    """One route: samples of where the body is, its up and its front, and how far along each is."""
    def __init__(s, p, u, f, t, low=None): s.p, s.u, s.f, s.s = f32(p), f32(u), f32(f), f32(t); s.low = None if low is None else f32(low); s.ev = s.w = s.air = None
    def head(s): return _i(len(s.s)), P(s.p), P(s.u), P(s.f), P(s.s), P(s.low)
    def lay(s, S, ev, A, B):
        """Find every footfall. True when it can be walked."""
        ev = s.ev0 = f32(ev); K = len(ev) - 1; o = np.empty((K, 3, 9), F); s.bad = L.lay(_p(S.B.h), _i(S.nsolid), P(S.B.n), *s.head(), _i(K), P(ev), P(f32(A)), P(f32(B)), ct.c_float(MARGIN), P(o))
        if s.bad: return False
        s.ev, s.w, s.A, s.B = ev, o, f32(A), f32(B); return True
    def prove(s, S, step=.008, pose=False):
        """Walk it once more in small steps and measure the air round every part."""
        m = max(5, int(s.s[-1] / step)); air = np.empty(3, F); q = np.empty((m, 84), F) if pose else None; L.prove(_p(S.B.h if S else 0), *s.head(), _i(len(s.ev) - 1), P(s.ev), P(s.A), P(s.w), _i(m), P(air), P(q)); s.air = air[:2]; return q if pose else float(min(air[0], air[1], air[2] + .007))

def lerpR(R, p, s, q):
    """Body at travel q along samples s."""
    i = np.clip(np.searchsorted(s, q) - 1, 0, len(s) - 2); t = np.clip((q - s[i]) / (s[i + 1] - s[i] + 1e-9), 0, 1)[..., None]; return R[i], p[i] * (1 - t) + p[i + 1] * t
def smooth(S, P_, n=70):
    """A line over the net, eased until it runs like something that thinks ahead. The ends stay."""
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P_, axis=0), axis=1))]; m = max(6, int(L[-1] / .05) + 1); q = np.linspace(0, L[-1], m); p = np.stack([np.interp(q, L, P_[:, k]) for k in range(3)], 1)
    for i in range(n):
        d = np.zeros_like(p); d[1:-1] = (p[:-2] + p[2:]) / 2 - p[1:-1]; d2 = np.zeros_like(p); d2[1:-1] = (d[:-2] + d[2:]) / 2 - d[1:-1]; p[1:-1] += .5 * d[1:-1] - .25 * d2[1:-1]
        if i % 6 == 5 or i == n - 1: e = p[[0, -1]].copy(); p, u = ride(S, p, 2); p[[0, -1]] = e
    e0, e1 = p[0].copy(), p[-1].copy(); _, u0 = ride(S, p, 1); best = None
    for sg in (.16, .12, .08, .05, .02):
        q, u = gauss(p, sg * .7), unit(gauss(u0, sg * 1.2)); w = np.minimum(np.arange(len(p)), np.arange(len(p))[::-1]) * .05 / .15; w = np.clip(w, 0, 1)[:, None]; q = q * w + p * (1 - w); u = unit(u * w + u0 * (1 - w)); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]; t = unit(gauss(np.gradient(q, s + np.arange(len(s)) * 1e-9, axis=0), .06)); best = (q, u, unit(t - u * (t * u).sum(1, keepdims=True)), s)
        if shell_free(S, frame(u, t), q).min() > .03: break
    return best
def gauss(v, sg, ds=.05):
    k = max(1, int(3 * sg / ds)); w = np.exp(-.5 * (np.arange(-k, k + 1) * ds / sg) ** 2); w /= w.sum(); a = np.concatenate([2 * v[:1] - v[1:k + 1][::-1], v, 2 * v[-1:] - v[-k - 1:-1][::-1]]) if len(v) > k + 1 else np.pad(v, ((k, k), (0, 0)), 'edge'); return np.stack([np.convolve(a[:, c], w, 'valid') for c in range(3)], 1)
def turn(f, u, a): return f * np.cos(a)[..., None] + np.cross(u, f) * np.sin(a)[..., None]
def angle(f, g, u): return np.arctan2((np.cross(f, g) * u).sum(-1), (f * g).sum(-1))
def events(s, u, f):
    """Half strides: long on the flat, short where the ground turns. The first and the last are half as long, since the feet start and end in the middle."""
    du = np.linalg.norm(np.diff(u, axis=0), axis=1) + .5 * np.linalg.norm(np.diff(f, axis=0), axis=1); w = np.r_[0, np.cumsum((np.diff(s) / STEP) + du / .42)]; return w
def strides(w, s, more=0):
    K = max(2, int(np.ceil(w[-1] - .05)) + 1 + more); return np.interp(np.r_[0, (np.arange(K - 1) + .5) / (K - 1), 1] * w[-1], w, s)

# ------------------------------------------------------------------ a stop's whole network
def compass(u):
    """Two directions on the ground at a place, the first level where it can be."""
    x = unit(np.cross(u, [0, 1., 0])) if abs(u[1]) < .92 else unit(np.array([1., 0, 0]) - u * u[0]); return x, np.cross(u, x)
def heading(u, h): x, y = compass(u); a = 2 * np.pi * h / HEAD; return x * np.cos(a) + y * np.sin(a)
def route(S, p, i, j, Pr):
    """Points of the net from i to j."""
    k = [j]
    while k[-1] != i:
        k.append(Pr[k[-1]]);
        if k[-1] < 0: return None
    return p[k[::-1]]
def body(R0u, t, s, a0, a1):
    """Which way the body faces along a route: as it walks, eased into the headings at both ends."""
    L = s[-1]; w = min(.40, L * .5); q = lambda v: np.clip(v, 0, 1) ** 2 * (3 - 2 * np.clip(v, 0, 1)); return turn(t, R0u, a0 * (1 - q(s / w)) + a1 * q((s - (L - w)) / w))
def tread(S, w, A, B):
    """Lay the footfalls of one route and walk it once in small steps. Tries other strides when the first do not work: '' when it is good, else what was wrong."""
    g = events(w.s, w.u, w.f); why = 'feet'
    for more in (0, 1, 2, 3, 5, 7):
        if w.lay(S, strides(g, w.s, more), A, B):
            if w.prove(S) >= .003: return ''
            why = 'proof'
    return why

# ------------------------------------------------------------------ crawl ports: a round burrow with a lid, sunk into empty space behind the skin
PORT_R, PORT_DEEP, LID_UP = .365, .405, 102; HINGE = np.array([0, .030, .391]); _port = {}
def port_mesh():
    if not _port: M = read(PROPS + '/crawler_port.glb'); _port['lid'] = np.concatenate([m['tri'] for m in M if 'mv_lid' in m['chain']]).astype(float); _port['box'] = np.concatenate([m['tri'] for m in M if 'mv_lid' not in m['chain']]).astype(float)
    return _port['box'], _port['lid']
def set_in(T, tri): return tri @ T[:3, :3].T + T[:3, 3]
def lid_at(deg): return (port_mesh()[1] - HINGE) @ rot(deg, 0, 0).T + HINGE
# ways of climbing out that work in a bare wall, found by trying some thousands: z, y, pitch, ride, spread at four moments
CLIMB = np.array([[[.008, -.154, 3.8, -.037, .95], [-.03, -.044, 47.5, .032, 1.], [-.181, .069, 30.2, .152, 1.], [-.403, .23, -7., .205, 1.]], [[-.004, -.203, 13.2, -.052, .95], [-.005, -.093, 36.5, .051, 1.], [-.15, .066, 38.6, .108, 1.], [-.405, .221, 20., .205, 1.]], [[-.014, -.089, -3.8, -.054, .95], [.004, -.064, 39.1, .01, 1.], [-.17, .151, 32.6, .156, 1.], [-.402, .205, 6.9, .205, 1.]],
    [[-.008, -.175, 20.7, .037, .95], [-.002, -.079, 41., .037, 1.], [-.188, .096, 33.1, .121, 1.], [-.396, .246, 11.5, .205, 1.]], [[-.002, -.22, 15.4, -.011, .95], [-.025, -.07, 53.1, .019, 1.], [-.241, .098, 28.8, .192, 1.], [-.417, .246, -10., .205, 1.]], [[.016, -.169, .9, .03, .95], [-.036, -.11, 50.4, .067, 1.], [-.152, .108, 33.2, .04, 1.], [-.405, .2, 2.5, .205, 1.]], [[.004, -.187, 7.7, -.013, .95], [-.016, -.064, 45.4, .076, 1.], [-.16, .075, 40.2, .128, 1.], [-.399, .198, 24.7, .205, 1.]],
    [[.003, -.169, -6.9, .046, .95], [-.016, -.003, 38.6, .034, 1.], [-.203, .113, 39.6, .156, 1.], [-.381, .228, 24.2, .205, 1.]], [[.015, -.163, -2.6, .043, .95], [-.034, -.048, 44.1, .034, 1.], [-.177, .103, 19.5, .131, 1.], [-.437, .155, 2.4, .205, 1.]], [[.004, -.182, 18.5, .017, .95], [-.063, .016, 47.5, .112, 1.], [-.189, .065, 38.4, .103, 1.], [-.435, .219, 15.3, .205, 1.]], [[-.013, -.188, -8.3, -.011, .95], [-.005, -.043, 30.5, .082, 1.], [-.192, .075, 39.1, .128, 1.], [-.445, .193, 11.1, .205, 1.]], [[-.009, -.16, 1.9, .022, .95], [.003, -.079, 45.9, .082, 1.], [-.16, .121, 38.2, .151, 1.], [-.37, .185, -4.5, .205, 1.]]])
def climb_out(T, K, end, up, n=50):
    """The way of a body out of a port that sits at T, ending at a standing place (its middle and its up)."""
    from scipy.interpolate import PchipInterpolator as PI
    K = np.concatenate([[[.012, -.235, 0, -.03, .95]], K, [[-.60, .205, 0, .205, 1.], [-.70, .205, 0, .205, 1.]]]); d = np.r_[0, np.cumsum(np.hypot(*np.diff(K[:, :2], axis=0).T) + np.abs(np.diff(K[:, 2])) * .0015)]; q = np.linspace(0, d[-1], n); Z, Y, A, Rd, Wd = [PI(d, K[:, i])(q) for i in range(5)]; g = gauss(np.stack([Z, Y, A], 1), .03, d[-1] / (n - 1)); g[0], g[-1] = [Z[0], Y[0], A[0]], [Z[-1], Y[-1], A[-1]]; Z, Y, A = g.T; A = np.radians(A)
    p = np.stack([0 * Z, Y, Z], 1); f = np.stack([0 * A, np.sin(A), -np.cos(A)], 1); u = np.stack([0 * A, np.cos(A), np.sin(A)], 1); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1) + np.abs(np.diff(A)) * .10)]; p = set_in(T, p); f, u = f @ T[:3, :3].T, u @ T[:3, :3].T
    w = np.clip((-.28 - Z) / .42, 0, 1); w = (w * w * (3 - 2 * w))[:, None]; p = p + w * (end - p[-1]); u = unit(u + w * (up - u[-1])); f = unit(f - u * (f * u).sum(1, keepdims=True)); return Way(p, u, f, s, np.stack([Rd, Wd], 1))
_A = np.linspace(0, 2 * np.pi, 16, endpoint=False); RING = np.concatenate([[[0, 0]], np.stack([np.cos(_A), np.sin(_A)], 1) * PORT_R, np.stack([np.cos(_A[::2]), np.sin(_A[::2])], 1) * .19])
def front(S, T, n):
    """The heading of a port and the place in front of it where a robot comes to stand: the best of eight. None when there is no room."""
    a = np.linspace(0, 2 * np.pi, 20, endpoint=False); rim = np.stack([np.cos(a) * .345, 0 * a + .012, np.sin(a) * .345], 1); best = None; g = T[:3, 3]
    for h in range(HEAD) if T.shape[0] == 4 and not np.any(T[:3, 2]) else (None,):
        z = -heading(n, h) if h is not None else T[:3, 2]; M = np.eye(4); M[:3, :3] = np.stack([np.cross(n, z), n, z], 1); M[:3, 3] = g; e = g + n * RIDE - z * .70; q, u = ride(S, e[None]); q, u = q[0], u[0]
        if u @ n < .8 or np.linalg.norm(q - e) > .16 or S.noah(q[None])[0] < .02 or (S.Dm is not None and S.g.at(S.Dm, q[None])[0] < .45): continue
        air = min(S.B.near(set_in(M, (rim - HINGE) @ rot(v, 0, 0).T + HINGE), .05)[0].min() for v in (25, 45, 70, 90, LID_UP)); tip = min(S.noah(set_in(M, (rim - HINGE) @ rot(v, 0, 0).T + HINGE)).min() for v in (45, LID_UP))
        if air < .015 or tip <= .02: continue
        v = float(air + .3 * min(tip, .4) + .2 * (u @ n))
        if best is None or v > best[0]: best = (v, M, q, u, h)
    return best
def burrows(S, p, up, f, want, good=None):
    """Places for ports: a plain piece of wall, ceiling or machine that he can see, out of his way, with room for the lid and for a robot in front."""
    out = []
    for T in bored(S.J):                                                # holes this stop already has
        b = front(S, T, T[:3, 1]); w = climbing(S.part_at(T[:3, 3], 1.5), b) if b else None; out.append(dict(T=T, had=True, **(w or {})))
    if out: return out
    T_ = cKDTree(p); i = np.where((f['seen'] >= 2) & (f['way'] > .03) & (f['mv'] > .75) & (f['hold'] > .9) & (True if good is None else good))[0]; i = i[rng.permutation(len(i))[:24000]]; near = T_.query_ball_point(p[i], .40); i = i[[len(j) > 25 and (up[j] @ up[k]).min() > .955 for j, k in zip(near, i)]]
    if not len(i): return []
    n = unit(np.array([up[T_.query_ball_point(p[k], .30)].mean(0) for k in i])); x = unit(np.cross(n, np.where(np.abs(n[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]))); y = np.cross(n, x); g = p[i] - n * RIDE; wr = lambda q: q[:, 0, None] * x[:, None] + q[:, 1, None] * y[:, None]
    # the flange lies on the highest metal under it; how much of the ring touches, how plain the face is, nothing that moves or shines in the way
    fl = np.concatenate([np.stack([np.cos(_A), np.sin(_A)], 1) * r for r in (.37, .40, .43)]); t, h = S.B.rays(g[:, None] + wr(fl) + n[:, None] * .12, -n[:, None], .30); top = (.12 - t).max(1); on = (h >= 0) & (h < S.nsolid) & (np.abs(.12 - t - top[:, None]) < .032); quarter = np.stack([on[:, [q + k + r for k in range(4) for r in (0, 16, 32)]].any(1) for q in (0, 4, 8, 12)], 1).sum(1); inn = np.stack([np.cos(_A), np.sin(_A)], 1); inn = np.concatenate([inn * .1, inn * .2, inn * .3]); t2, h2 = S.B.rays(g[:, None] + wr(inn) + n[:, None] * .16, -n[:, None], .45); odd = (h2 >= S.nsolid).any(1); over = (.16 - t2).max(1) - top; plain = np.abs(.16 - t2 - np.median(.16 - t2, 1)[:, None]).mean(1); g = g + n * top[:, None]
    ok = (quarter == 4) & (on.mean(1) > .55) & ~odd & (np.abs(top) < .06) & (over < .05); c = np.where(ok)[0]; sc = np.minimum(f['seen'][i], 8) * .10 + on.mean(1) - 4 * np.minimum(plain, .15) + .2 * (np.abs(n[:, 1]) < .7) - .8 * (n[:, 1] > .7); c = c[np.argsort(-sc[c])]
    tried = 0; bad = []
    for k in c[:900]:
        if len(out) >= want or tried > 18: break
        if any(np.linalg.norm(g[k] - o['T'][:3, 3]) < 2.4 for o in out) or any(np.linalg.norm(g[k] - o) < .5 for o in bad): continue
        T = np.eye(4); T[:3, :3] = 0; T[:3, 1] = n[k]; T[:3, 3] = g[k]
        if S.M_near(T): continue
        b = front(S, T, n[k])
        if not b or (good is not None and not good[T_.query(b[2])[1]]): continue
        tried += 1; w = climbing(S.part_at(g[k], 1.5).drilled([b[1]]), b)
        if w: out.append(dict(T=b[1], had=False, **w))
        else: bad.append(g[k])
    return out
def climbing(base, b):
    """Can a robot climb out of this port and stand in front of it, and will the lid close behind it? The route, or None."""
    _, T, q, u, _ = b; box, _l = port_mesh(); So = base.plus(set_in(T, box), set_in(T, lid_at(LID_UP))); Sc = base.plus(np.concatenate([set_in(T, box), set_in(T, lid_at(0))])); hs = sorted((abs(angle(-T[:3, 2], heading(u, h), u)), h) for h in range(HEAD)); got = None
    for off, h in hs[:2]:
        if off > .5: break
        R1 = frame(u, heading(u, h)); Z = stance(So, R1, q)
        if Z is None or shell_free(Sc, R1, q)[0] < MARGIN: continue
        # the same feet must be good with the lid shut
        if L.crouch(_p(Sc.B.h), P(frames(R1)), P(f32(q)), P(f32(Z)), _f(0)) < .003: continue
        L.climb(1)
        for K in CLIMB:
            w = climb_out(T, K, q, u); d = float(angle(w.f[-1], heading(u, h), u)); w.f = f32(np.stack([unit(turn(v, z, np.float64(d * c))) for v, z, c in zip(w.f, w.u, np.clip((np.linspace(0, 1, len(w.s)) - .55) / .45, 0, 1))])); R = frame(w.u, w.f)
            if shell_free(So, R, w.p).min() < .006: continue
            A = stance(So, R[0], w.p[0], w.low[0, 0], .86)
            if A is None: continue
            for n in (9, 12, 11, 10, 8, 13, 15):
                if w.lay(So, strides(np.linspace(0, n - 1, len(w.s)), w.s), A, Z) and w.prove(So, .01) >= .003:
                    held = int((w.w[:, :, 1] > 0).sum())
                    if got is None or held < got['held']: import copy; got = dict(q=q, u=u, h=h, feet=Z, way=copy.copy(w), held=held)
            if got and got['held'] <= 5: break
        L.climb(0)
        if got: return got
    return got
ARM = np.array([.044, -.046, -.128]), .130, .112, .024, .014                    # its shoulder in body space, upper and lower arm, how thick they are
def arm_air(S, R, p, tips):
    """Air round the tool arm with its tip at each of these points; the last bit of it is allowed to touch. -1 where it cannot reach."""
    o, a1, a2, r1, r2 = ARM; q = (np.asarray(tips) - p) @ R - o; r = np.hypot(q[:, 0], q[:, 2]); d = np.hypot(r, q[:, 1]); yaw = np.arctan2(-q[:, 0], -q[:, 2]); a = np.arctan2(q[:, 1], r) + np.arccos(np.clip((a1 ** 2 + d * d - a2 ** 2) / (2 * a1 * np.maximum(d, .02)), -1, 1)); e = o + np.stack([-np.sin(yaw) * np.cos(a), np.sin(a), -np.cos(yaw) * np.cos(a)], 1) * a1; E, W, B_ = p + e @ R.T, p + (q + o) @ R.T, np.broadcast_to(p + R @ o, e.shape)
    air = np.minimum(S.B.bars(B_, E, r1 + .03)[0] - r1, S.B.bars(E, E + (W - E) * .72, r2 + .03)[0] - r2); return np.where((d > .06) & (d < a1 + a2 - .004) & (np.abs(yaw) < 1.25), air, -1)
def arm_fold(S, R, p, tip):
    """Air round the arm on its way between folded and this point, as Crawler.cs moves it: all joints together."""
    o, a1, a2, r1, r2 = ARM; q = R.T @ (tip - p) - o; r = np.hypot(q[0], q[2]); d = np.hypot(r, q[1]); y1, a = np.arctan2(-q[0], -q[2]), np.arctan2(q[1], r) + np.arccos(np.clip((a1 ** 2 + d * d - a2 ** 2) / (2 * a1 * d), -1, 1)); e1 = np.arccos(np.clip((a1 ** 2 + a2 ** 2 - d * d) / (2 * a1 * a2), -1, 1)) - np.pi; k = np.array([.12, .25, .38, .5, .62, .75, .88]); y, b = y1 * k, -.35 + (a + .35) * k; c = b + 2.10 + (e1 - 2.10) * k
    way = lambda g: np.stack([-np.sin(y) * np.cos(g), np.sin(g), -np.cos(y) * np.cos(g)], 1); E = o + way(b) * a1; W = E + way(c) * a2; E, W, B_ = p + E @ R.T, p + W @ R.T, np.broadcast_to(p + R @ o, E.shape); return min((S.B.bars(B_, E, r1 + .03)[0] - r1).min(), (S.B.bars(E, W, r2 + .03)[0] - r2).min())
def work(S, R, p, h):
    """A spot of metal in front of a standing robot that its tool can reach: contact, normal and the way a seam would run. None when there is none."""
    p = p - R[:, 1] * .03; best = None
    for x, z in ((0, -.29), (.04, -.30), (-.04, -.29), (.0, -.26), (.08, -.28), (0, -.33), (-.08, -.27), (.05, -.24)):
        o = p + R @ [x, -.05, z]; t, i = S.B.rays(o[None], -R[None, :, 1], .24)
        if i[0] < 0 or i[0] >= S.nsolid: continue
        c = o - R[:, 1] * t[0]; n = S.B.n[i[0]].astype(float); n = n * np.sign(n @ R[:, 1])
        if n @ R[:, 1] < .6: continue
        for al in (R[:, 0], -R[:, 2]):
            al = unit(al - n * (al @ n)); q = c + al * np.linspace(-.055, .055, 7)[:, None] + n * .03; t2 = S.B.rays(q, np.repeat(-n[None], 7, 0), .06)[0]; rough = np.abs(t2 - .03).max()
            # drawn along the seam, and swept over it from 5 cm up: the arm may not touch anything on the way
            if rough > .012 or arm_air(S, R, p, np.concatenate([c + al * np.linspace(-.057, .057, 5)[:, None] + n * .012, c + al * np.linspace(-.10, .10, 5)[:, None] + n * .05])).min() < .004 or min(arm_fold(S, R, p, c + al * f + n * g) for f, g in ((-.055, .012), (.055, .012), (0, .05))) < .003: continue
            if best is None or rough < best[0] - .001: best = (rough, c, n, al)
        if best and best[0] < .004: break
    return None if best is None else best[1:]

# ------------------------------------------------------------------ lanes for the carriers: low runners that keep to the edge of the way
LANES = {'mind_archive', 'fibre_arch', 'seed_vault', 'fabrication', 'lab_windows', 'scrap_recovery'}; CART = np.array([[[-.045, .058, -.19], [-.045, .058, .17], [.036, 0, 0]], [[.045, .058, -.19], [.045, .058, .17], [.036, 0, 0]], [[-.03, .108, -.075], [-.03, .108, .075], [.031, 0, 0]], [[.03, .108, -.075], [.03, .108, .075], [.031, 0, 0]]])
def lanes(S):
    """The longest stretch beside his way on each side where a runner touches nothing and has flat floor under its wheels."""
    P_ = np.stack([S.path[:, 0], S.ys, S.path[:, 1]], 1); L_ = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P_, axis=0), axis=1))]; q = np.arange(.5, L_[-1] - .5, .05); mid = np.stack([np.interp(q, L_, P_[:, k]) for k in range(3)], 1); mid = gauss(mid, .35) if len(mid) > 60 else mid; t = unit(np.gradient(mid, axis=0)); x = unit(np.cross(t, [0, 1., 0])); out = []
    for sd in (-1, 1):
        best = None
        for off in np.arange(.50, 1.05, .05):
            p = mid + x * sd * off; ok = np.ones(len(p), bool); w = np.stack([p + x * a + t * b for a in (-.055, .055) for b in (-.112, .112)], 1); d, i = S.B.rays(w + [0, .12, 0], np.broadcast_to([0, -1., 0], w.shape), .25); y = .12 - d; ok &= (i >= 0).all(1) & (i < S.nsolid).all(1) & (np.ptp(y, 1) < .006) & (np.abs(y).max(1) < .05); g = gauss(np.repeat(np.where(i >= 0, y, 0).mean(1)[:, None], 3, 1), .10)[:, 0]; ok &= np.abs(g - np.where(i >= 0, y, 0).mean(1)) < .006; p = p + [0, 1, 0] * g[:, None]
            for a, b, r in CART: A, B = (p + x * v[0] + t * -v[2] + [0, v[1], 0] for v in (a, b)); ok &= S.B.bars(A, B, r[0] + .03)[0] > r[0] + .004
            if S.Dm is not None: ok &= S.g.at(S.Dm, p + [0, .1, 0]) > .22
            r = np.flatnonzero(np.diff(np.r_[0, ok.astype(int), 0])); 
            for i0, i1 in zip(r[::2], r[1::2]):
                v = (i1 - i0) * .05 - 1.5 * abs(off - .62)
                if (i1 - i0) * .05 > 4 and (best is None or v > best[0]): best = (v, p[i0:i1], off)
        if best: out.append(best[1])
    return out
def lid_reach(E, nodes, ports):
    """For every port: which routes and which stands the lid would touch, standing open or on its way."""
    class Bit: pass
    for h in ports:
        T = h['at']; op, sw = Bit(), Bit(); op.B = Tris(f32(set_in(T, lid_at(LID_UP)))); sw.B = Tris(f32(np.concatenate([set_in(T, lid_at(a)) for a in np.arange(0, LID_UP + 1, 6.)]))); c = T[:3, 3] + T[:3, 1] * .4 + T[:3, 2] * .2; h['open'], h['sweep'], h['sopen'], h['ssweep'] = [], [], [], []
        for k, e in enumerate(E):
            w = e['way']; air = w.air
            if np.linalg.norm(w.p - c, axis=1).min() > 1.3: continue
            if w.prove(sw) < .012: h['sweep'].append(k); w.prove(op) < .012 and h['open'].append(k)
            w.air = air
        for k, n in enumerate(nodes):
            if np.linalg.norm(n['at'] - c) > 1.3: continue
            for d in n['use']:
                a = (P(frames(frame(n['up'], heading(n['up'], d)))), P(f32(n['at'])), P(f32(n['feet'][d])))
                if L.crouch(_p(sw.B.h), *a, _f(0)) < .012: h['ssweep'].append([k, d]); L.crouch(_p(op.B.h), *a, _f(0)) < .012 and h['sopen'].append([k, d])
# ------------------------------------------------------------------ a stop's whole network
def build(S, want=None, ports=2, say=print, again=None):
    t0 = time.time(); S0 = S; r = skin(S)
    if r is None: return None
    p, up, seen = near_him(S, *r)
    if len(p) < 200: return None
    f = feel(S, p, up, seen); base = S; box, lid = port_mesh(); hole = again if again is not None else burrows(S, p, up, f, ports, main_part(S, p, up, f)) if ports else []
    if hole: base = S.drilled([h['T'] for h in hole if not h['had']]); S = base.plus(np.concatenate([set_in(h['T'], np.concatenate([box, lid_at(0)])) for h in hole])); f = feel(S, p, up, seen)
    S.lanes = lanes(S) if S.id in LANES else []; G, ok, lab = net(S, p, up, f); T = cKDTree(p); first = []
    if S.lanes: f['way'] = np.where(cKDTree(np.concatenate(S.lanes)).query(p)[0] < .62, np.minimum(f['way'], .05), f['way'])
    for h in hole: k = T.query(h['q'])[1] if 'q' in h else -1; first.append(int(k) if k >= 0 and ok[k] and k not in first else -1)
    # places the makers of the stop have marked: seams to weld, places to rest
    for m in S.J['markers']:
        if m['name'].startswith(('weld_', 'perch_')) and 'hull' not in m['name']:
            k = [j for j in T.query_ball_point(m['pos'], .55) if ok[j] and f['hold'][j] > .85 and f['way'][j] > .06]
            if k: k = min(k, key=lambda j: np.linalg.norm(p[j] - m['pos'])); first.append(int(k)) if all(np.linalg.norm(p[k] - p[j]) > .5 for j in first if j >= 0) else None
    want = want or int(np.clip(round(S.L * 1.5), 6, 34)); N = places(S, p, up, f, G, ok, lab, want, [j for j in first if j >= 0]); t1 = time.time(); nodes = []
    for i in N:
        q, u = ride(S, p[i][None]); q, u = q[0], u[0]
        mine = hole[first.index(i)] if i in first[:len(hole)] else None; hs = {}
        if mine: q, u = mine['q'], mine['u']
        for h in range(HEAD):
            st = stance(S, frame(u, heading(u, h)), q)
            if st is not None: hs[h] = st
        if mine: hs[mine['h']] = mine['feet']
        nodes.append(dict(at=q, up=u, i=i, feet=hs, seen=float(f['seen'][i]), way=float(f['way'][i]), low={}, loose={}, tap={}, work={}))
    t2 = time.time(); live = [k for k, n in enumerate(nodes) if len(n['feet']) >= 2]; D, Pr = dijkstra(G, indices=[nodes[k]['i'] for k in live], return_predecessors=True); E = []; why = collections.Counter(); g = G.tocoo(); toll = np.ones(len(p)); tried = set()
    def join(a, b, tries):
        """Lay routes both ways between two places. Goes round whatever made trouble and tries again."""
        k, m = live[a], live[b]
        if (min(k, m), max(k, m)) in tried: return False
        tried.add((min(k, m), max(k, m))); i, j = nodes[k], nodes[m]; P_ = route(S, p, i['i'], j['i'], Pr[a]); left = {0, 1}
        for again in range(tries):
            if P_ is None or len(P_) < 3: break
            q, u, t, s = smooth(S, np.concatenate([[i['at']], P_[1:-1], [j['at']]])); trouble = []
            for back in sorted(left):
                x, y = (k, m) if not back else (m, k); Q, U, T_, s_ = (q, u, t, s) if not back else (q[::-1], u[::-1], -t[::-1], s[-1] - s[::-1]); A, B = nodes[x], nodes[y]; pick = lambda n, tt: min(((abs(angle(tt, heading(n['up'], h), n['up'])), h) for h in n['feet']), default=(9, 0)); d0, h0 = pick(A, T_[0]); d1, h1 = pick(B, T_[-1])
                if d0 > .95 or d1 > .95: why['turned'] += 1; trouble.append(Q[0] if d0 > .95 else Q[-1]); continue
                U = U.copy(); U[0], U[-1] = A['up'], B['up']; fw = body(U, T_, s_, angle(T_[0], heading(A['up'], h0), A['up']), angle(T_[-1], heading(B['up'], h1), B['up'])); R = frame(U, fw); sf = shell_free(S, R, Q)
                if sf.min() < MARGIN: why['shell'] += 1; trouble.append(Q[sf.argmin()]); continue
                w = Way(Q, U, fw, s_)
                no = tread(S, w, A['feet'][h0], B['feet'][h1])
                if no: why[no] += 1; trouble += [lerpR(R, Q, s_, np.array([w.ev0[min(len(w.ev0) - 1, w.bad // 10)]]))[1][0]] if no == 'feet' else []; continue
                E.append(dict(a=x, h0=h0, b=y, h1=h1, way=w)); left.discard(back); why['good'] += 1
            if not left or again == tries - 1: break
            for z in trouble: toll[T.query_ball_point(z, .22)] *= 3
            P_ = route(S, p, i['i'], j['i'], dijkstra(sp.csr_matrix((g.data * (toll[g.row] + toll[g.col]) / 2, (g.row, g.col)), shape=G.shape), indices=i['i'], return_predecessors=True, limit=60)[1])
        return len(left) < 2
    C = np.array([[D[a, nodes[m]['i']] for m in live] for a in range(len(live))]) if live else np.zeros((0, 0))
    for a, k in enumerate(live):
        got = 0
        for b in [b for b in np.argsort(C[a]) if b != a and C[a, b] < 7]:
            if got >= 4: break
            P_ = route(S, p, nodes[k]['i'], nodes[live[b]]['i'], Pr[a]); o2 = [nodes[x]['at'] for x in live if x not in (k, live[b])]
            if P_ is None or len(P_) < 3 or (got and o2 and cKDTree(P_).query(np.array(o2))[0].min() < .30): continue
            got += 1; join(a, b, 4)
    # islands: try to bridge them
    for _ in range(14):
        m = sp.csr_matrix((np.ones(len(E)), ([e['a'] for e in E], [e['b'] for e in E])), shape=(len(nodes),) * 2); c, l = connected_components(m, directed=False); q = [(C[a, b], a, b) for a in range(len(live)) for b in range(a) if l[live[a]] != l[live[b]] and C[a, b] < 12 and (min(live[a], live[b]), max(live[a], live[b])) not in tried]
        if not q: break
        _, a, b = min(q); join(a, b, 3)
    t3 = time.time(); holes = [dict(at=h['T'], node=N.index(first[n]) if first[n] >= 0 else -1, h=h.get('h', -1), way=h.get('way'), had=h['had']) for n, h in enumerate(hole)]
    # turning on the spot, an eighth at a time; then what can be worked on from each place, and how low a robot can sit there
    for k in live:
        n = nodes[k]
        for h in n['feet']:
            R = frame(n['up'], heading(n['up'], h)); n['work'][h] = work(S, R, n['at'], h); n['low'][h] = next((c for c in (.10, .075, .05, .03) if L.crouch(_p(S.B.h), P(frames(R)), P(f32(n['at'])), P(f32(n['feet'][h])), _f(c)) > .003), 0.); n['loose'][h] = next((c for c in (1., .75, .5, .25) if L.sway(_p(S.B.h), P(frames(R)), P(f32(n['at'])), P(f32(n['feet'][h])), _f(c)) > .002), 0.)
            n['tap'][h] = int(L.taps(_p(S.B.h), P(frames(R)), P(f32(n['at'])), P(f32(n['feet'][h]))))
            for d in (1, -1):
                g_ = (h + d) % HEAD
                if g_ not in n['feet']: continue
                m = 7; v = np.linspace(0, 1, m); U = np.repeat(n['up'][None], m, 0); fw = turn(np.repeat(heading(n['up'], h)[None], m, 0), U, v * d * 2 * np.pi / HEAD); w = Way(np.repeat(n['at'][None], m, 0), U, fw, v * .24)
                if any(w.lay(S, strides(w.s * (K - 1) / .24, w.s), n['feet'][h], n['feet'][g_]) for K in (4, 5, 3)) and w.prove(S) >= .003: E.append(dict(a=k, h0=h, b=k, h1=g_, way=w))
    W = prune(S, nodes, E, holes)
    if '--why' in sys.argv:
        for h in holes:
            k = h['node']; say('   port at', np.round(h['at'][:3, 3], 2), 'front', None if k < 0 else np.round(nodes[k]['at'], 2), 'heading', h['h'], 'stands', None if k < 0 else sorted(nodes[k]['feet']), 'ways', [(e['a'], e['h0'], e['b'], e['h1']) for e in E if k in (e['a'], e['b'])], 'in use' if any(h['at'] is q['at'] for q in W['ports']) else 'SHUT')
    if any(not h['had'] for h in W['shut']) and again is None: return build(S0, want, ports, say, [h for h, o in zip(hole, holes) if h['had'] or any(o['at'] is q['at'] for q in W['ports'])])
    W['docks'] = docks(S); lid_reach(W['edges'], W['nodes'], W['ports']); mv = [e for e in W['edges'] if e['a'] != e['b']]; say(f"{S.id:15s} net {len(p):6d}  places {len(W['nodes']):2d} of {len(N)}  routes {len(mv):3d}  turns {len(W['edges']) - len(mv):3d}  ports {len(W['ports'])}+{len(W['shut'])}  lanes {'/'.join(f'{len(l) * .05:.0f}' for l in S.lanes) or '-'}  work {sum(any(v is not None for v in n['work'].values()) for n in W['nodes']):2d}  least air {min([e['way'].air.min() for e in W['edges']], default=0) * 1000:.0f} mm  {dict(why)}  {time.time() - t0:.0f}s", flush=True); W['S'] = S; W['base'] = base; return W
def docks(S):
    """Six good feet and a height for every perch_* marker, as near to the mark as can be: for robots that are put there and stay."""
    out = {}
    for m in S.J['markers']:
        if not m['name'].startswith('perch_'): continue
        R = rot(*m['rot']); at = np.array(m['pos'], float); best = None
        for dz in (0, .04, -.04, .08, -.08, .12):
            for dx in (0, .04, -.04):
                for wide in (.86, .74, 1.):
                    p = at + R @ [dx, RIDE, dz]; st = stance(S, R, p, RIDE, wide)
                    if st is None: continue
                    low = next((c for c in (.105, .09, .075, .05, .03, 0) if L.crouch(_p(S.B.h), P(frames(R)), P(f32(p)), P(f32(st)), _f(c)) > .003), None)
                    if low is not None and (best is None or low > best[0] + .01): best = (low, p, st)
            if best and best[0] >= .09: break
        if best: out[m['name']] = (best[1], R, best[2], best[0])
    return out
def prune(S, nodes, E, holes):
    """Keep what can be walked for ever: poses that can be left again. Drop headings nobody uses and turns that lead nowhere."""
    key = {}; ix = lambda k, h: key.setdefault((k, h), len(key)); r = [(ix(e['a'], e['h0']), ix(e['b'], e['h1'])) for e in E]
    if not r: return dict(nodes=[], edges=[], ports=[], shut=holes)
    c, l = connected_components(sp.csr_matrix((np.ones(len(r)), np.array(r).T), shape=(len(key),) * 2), connection='strong'); place = {}; [place.setdefault(l[i], set()).add(k) for (k, h), i in key.items()]; good = {q for q, v in place.items() if len(v) >= 3}; E = [e for e, (a, b) in zip(E, r) if l[a] == l[b] and l[a] in good]; shut = [h for h in holes if not (h['node'] >= 0 and (h['node'], h['h']) in key and l[key[(h['node'], h['h'])]] in good)]; holes = [h for h in holes if not any(h is x for x in shut)]
    used = {}
    for e in E:
        if e['a'] != e['b']: used.setdefault(e['a'], set()).add(e['h0']); used.setdefault(e['b'], set()).add(e['h1'])
    for h in holes: used.setdefault(h['node'], set()).add(h['h'])
    keep = []
    for k, u in used.items():
        w = [h for h, v in nodes[k]['work'].items() if v is not None]; near = min(w, key=lambda h: min(min((h - g) % HEAD, (g - h) % HEAD) for g in u)) if w else None
        if near is not None: u.add(near)
        t = {(e['h0'], e['h1']): e for e in E if e['a'] == k and e['b'] == k}; hs = set(u); on = set()
        for a in u:       # shortest turn from every heading in use to every other
            pv = {a: None}; q = [a]
            while q: x = q.pop(0); [(pv.__setitem__(y, x), q.append(y)) for y in ((x + 1) % HEAD, (x - 1) % HEAD) if (x, y) in t and y not in pv]
            for b in u:
                while b in pv and pv[b] is not None: on.add((pv[b], b)); hs |= {pv[b], b}; b = pv[b]
        keep += [t[q] for q in on]; nodes[k]['use'] = hs
    E = [e for e in E if e['a'] != e['b']] + keep; ks = sorted(used); new = {k: i for i, k in enumerate(ks)}; E = [dict(e, a=new[e['a']], b=new[e['b']]) for e in E if e['a'] in new and e['b'] in new]; key2 = {(e['a'], e['b']) for e in E}; part = connected_components(sp.csr_matrix((np.ones(len(E)), ([e['a'] for e in E], [e['b'] for e in E])), shape=(len(ks),) * 2), directed=False)[1]
    return dict(nodes=[dict(nodes[k], part=int(part[i])) for i, k in enumerate(ks)], edges=E, ports=[dict(h, node=new[h['node']]) for h in holes], shut=shut)

# ------------------------------------------------------------------ writing it down: tenths of a millimetre and thousandths
def pack(W):
    mm = lambda v: np.round(np.asarray(v, float).ravel() * 1e4).astype(int).tolist(); th = lambda v: np.round(np.asarray(v, float).ravel() * 1e3).astype(int).tolist(); feet = lambda a: [int(v) for r in np.asarray(a, float).reshape(6, 6) for v in np.r_[np.round(r[:3] * 1e4), np.round(r[3:] * 1e3)]]; S = W['S']
    def way(w, low=False):
        k = np.unique(np.r_[np.arange(0, len(w.s), 2), len(w.s) - 1]) if len(w.s) > 9 else np.arange(len(w.s)); st = [[int(o[0]), int(o[1]), int(round(float(o[2]) * 1e3)), *np.round(o[3:6].astype(float) * 1e4).astype(int).tolist(), *np.round(o[6:9].astype(float) * 1e3).astype(int).tolist()] if o[1] == 0 else [int(o[0]), int(o[1]), int(round(float(o[2]) * 1e3))] for j in w.w for o in j]; d = dict(s=mm(w.s[k]), p=mm(w.p[k]), u=th(w.u[k]), f=th(w.f[k]), e=mm(w.ev), t=[v for o in st for v in o])
        if low: d['l'] = th(w.low[k]); d['a'] = feet(w.A)
        return d
    N = [dict(p=mm(n['at']), u=th(n['up']), c=n['part'], v=int(n['seen']), y=int(round(n['way'] * 1e3)), h={str(h): dict(f=th(heading(n['up'], h)), t=feet(n['feet'][h]), l=int(round(n['low'][h] * 1e3)), g=int(round(n['loose'][h] * 100)), k=n['tap'][h], **({'w': mm(n['work'][h][0]) + th(n['work'][h][1]) + th(n['work'][h][2])} if n['work'][h] is not None and n['low'][h] >= .03 else {})) for h in sorted(n['use'])}) for n in W['nodes']]
    return dict(d={k: dict(p=mm(v[0]), u=th(v[1][:, 1]), f=th(-v[1][:, 2]), t=feet(v[2]), l=int(round(v[3] * 1e3))) for k, v in W['docks'].items()}, n=N, e=[dict(a=e['a'], g=e['h0'], b=e['b'], h=e['h1'], y=int(round(float(S.noah(e['way'].p - e['way'].u * .06).min() - .14) * 1e3)), r=int(e['way'].air.min() * 1e4), **way(e['way'])) for e in W['edges']], r=[mm(l[::4]) for l in S.lanes], q=[dict(n=h['node'], h=h['h'], ko=h['open'], ks=h['sweep'], so=h['sopen'], ss=h['ssweep'], o=mm(h['at'][:3, 3]), x=th(h['at'][:3, :3].T), **way(h['way'], True)) for h in W['ports']], z=[dict(o=mm(h['at'][:3, 3]), x=th(h['at'][:3, :3].T)) for h in W['shut'] if h['had'] or 1])

def mark_of(j):
    """What a stop was when it was measured: its model and its markers."""
    import hashlib; J = json.load(open(j)); return hashlib.md5(open(j[:-5] + '.glb', 'rb').read()).hexdigest() + hashlib.md5(json.dumps(J.get('markers')).encode()).hexdigest()[:8]
if __name__ == '__main__':
    v = sys.argv[1:]; most = float(v[v.index('--minutes') + 1]) if '--minutes' in v else 1e9; ids = [a for i, a in enumerate(v) if not a.startswith('-') and (i == 0 or v[i - 1] != '--minutes')]; out = next((a[6:] for a in v if a.startswith('--out=')), WAYS); new = '--changed' in v; R = json.load(open(out)) if (ids or new) and os.path.exists(out) else {}; t0 = time.time(); left = []
    if 'v' not in R: R = {'v': 2, 'stops': {}}
    here = [j for j in sorted(glob.glob(os.path.join(ARK, '*.json'))) if os.path.exists(j[:-5] + '.glb') and 'markers' in json.load(open(j))]
    for id in [k for k in R['stops'] if k not in {os.path.basename(j)[:-5] for j in here}]: R['stops'].pop(id)
    for j in here:
        id = os.path.basename(j)[:-5]
        if (ids and id not in ids) or (not ids and id in QUIET) or (new and R['stops'].get(id, {}).get('m') == mark_of(j)): continue
        t1 = time.time(); need = R['stops'].get(id, {}).get('sec', 60) * 1.35 + 4
        if t1 - t0 + need > most * 60 and t1 - t0 > 3: left.append(id); continue
        try: W = build(Stop(id), ports=0 if id in ('node', 'hull_bridge', 'stack_walk', 'gallery') else 2 if json.load(open(j))['length'] < 18 else 3)
        except Exception as e: import traceback; print(id, 'FAILED', repr(e)[:200], traceback.format_exc()[-400:]); continue
        if W is None or not (W['nodes'] or W['docks']): print(f'{id:15s} no robots here'); R['stops'][id] = dict(m=mark_of(j)); continue
        fresh = [h['at'] for h in W['ports'] + W['shut'] if not h['had']]
        if fresh and '--dry' not in v: print(f'{"":15s} drilled {len(fresh)} holes, {bore(j[:-5] + ".glb", fresh)} triangles cut')
        R['stops'][id] = dict(m=mark_of(j), sec=round(time.time() - t1), **pack(W)); tmp = out + '.new'; json.dump(R, open(tmp, 'w'), separators=(',', ':')); os.replace(tmp, out)      # after every stop, so that nothing is lost when time runs out
    tmp = out + '.new'; json.dump(R, open(tmp, 'w'), separators=(',', ':')); os.replace(tmp, out); print('NOT YET MEASURED, run it again: ' + ' '.join(left) if left else 'ALL MEASURED', f'({os.path.getsize(out) / 1e6:.1f} MB in {out})')

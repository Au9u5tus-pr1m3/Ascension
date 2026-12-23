"""
Where the crawlers live. One command, run again whenever a stop changes:

    python3 art/ext_crawl_fit.py                 every stop, then the check, then the table
    python3 art/ext_crawl_fit.py gyroscope node  only these (the rest of the file is kept)
    python3 art/ext_crawl_fit.py --check         only the check

It reads every assets/models/ark/<id>.glb and .json and writes assets/models/props/crawler_ways.json.

How it works. A ball of 0.45 m is rolled round the inside of the stop. Where it cannot go, no robot goes; the skin it leaves is
smooth, bridges narrow gaps and rounds every corner, and a body riding on that skin cannot touch anything. On the skin it picks
places to stand, joins them with routes over floor, wall and ceiling, and then walks every route in numbers: each footfall is a
real spot of metal found by rays, flat enough for the round foot, with the whole leg clear of everything for as long as it stands
there and on its way there. A route with one step that touches is thrown away. What is left is written down, footfalls and all,
and the game only plays it. Needs numpy, scipy and gcc.
"""
from crawl_robot import *
import time, glob
from scipy import ndimage as nd, sparse as sp
from scipy.sparse.csgraph import dijkstra, connected_components
from scipy.spatial import cKDTree
WAYS = os.path.join(PROPS, 'crawler_ways.json'); QUIET = {'glass_bridge', 'crown', 'cabin', 'approach', 'chair', 'door', 'grove_life', 'waking_pod'}
RC, H, CELL = .45, .04, .075; MARGIN = .010                # ball, grid, spacing of the net; air left round every part
STEP = .14; HEAD = 8                                       # body travel per half stride on the flat; headings at a standing place
rng = np.random.default_rng(7)

class Stop:
    """One stop's metal: what can be stood on, what is glass, what moves."""
    def __init__(s, id, ark=ARK):
        s.id = id; s.J = json.load(open(f'{ark}/{id}.json')); s.L = float(s.J['length']); st, gl, mv = [], [], []
        for m in read(f'{ark}/{id}.glb'):
            if any(c.endswith('-colonly') for c in m['chain']): continue
            (mv if any(c.startswith('mv_') for c in m['chain']) else gl if m['mat'].startswith('glass') and not m['mat'].startswith('glass_floor') else st).append(m['tri'])
        none = np.zeros((0, 3, 3), F); s.solid = np.concatenate(st or [none]); s.glass = np.concatenate(gl or [none]); s.moving = np.concatenate(mv or [none]); s.all = np.concatenate([s.solid, s.glass, s.moving]); s.B = Tris(s.all); s.nsolid = len(s.solid)
        s.M = Tris(s.moving) if len(s.moving) else None; pt = [m for m in s.J['markers'] if m['name'] == 'path']; s.path = np.array(pt[0]['props']['pts'], float) if pt and 'pts' in pt[0]['props'] else np.array([[0, z] for z in np.arange(0, s.L + .01, .5)])
        if id == 'node': s.path = np.array([[0, z] for z in np.arange(-2, 2.01, .5)] + [[x, 0] for x in np.arange(-2, 2.01, .5)])
        s.far = 2.7
    def noah(s, p):
        """How far a point is from the room Noah's body needs on his way through."""
        a, b = s.path[:-1], s.path[1:]; q = p[..., None, [0, 2]] - a; d = b - a; t = np.clip((q * d).sum(-1) / np.maximum((d * d).sum(-1), 1e-9), 0, 1); r = np.linalg.norm(q - t[..., None] * d, axis=-1); r = np.where((d * d).sum(-1) > 1, 9, r).min(-1); y = np.maximum(p[..., 1] - 1.92, -p[..., 1]); return np.hypot(np.maximum(r - .27, 0), np.maximum(y, 0))

# ------------------------------------------------------------------ the skin and the net on it
def skin(S):
    z0, z1 = (-2., 2.) if S.id == 'node' else (0., S.L); lo = np.array([-5.4, -2.5, z0 - .2]); hi = np.array([5.4, 4.95, z1 + .2]); g = Grid(lo, hi, H); g.mark(S.all); zc = g.o[2] + (np.arange(g.n[2]) + .5) * H; g.g[zc < z0 + .02] = 1; g.g[zc > z1 - .02] = 1
    if S.id == 'node': xc = g.o[0] + (np.arange(g.n[0]) + .5) * H; g.g[:, :, np.abs(xc) > 1.98] = 1
    D = g.field(g.g); lab, _ = nd.label(D >= RC); seeds = np.column_stack([S.path[:, 0], np.full(len(S.path), 1.15), S.path[:, 1]]); c = np.clip(g.cell(seeds), 0, np.array(g.g.shape) - 1); ids = np.unique(lab[tuple(c.T)]); ids = ids[ids > 0]
    if not len(ids): return None
    D2 = g.field(np.isin(lab, ids).astype(np.uint8)); lev = RC - RIDE; i = np.argwhere(np.abs(D2 - lev) < H * .55); p = g.centre(i); up = unit(-g.slope(D2, p, H * 1.5)); p = p + up * (g.at(D2, p) - lev)[:, None]
    end = .55 if S.id != 'node' else .75; ok = (p[:, 2] > z0 + end) & (p[:, 2] < z1 - end) & (np.abs(p[:, 0]) < 5.2)
    if S.id == 'node': ok &= np.abs(p[:, 0]) < 1.25
    p, up = p[ok], up[ok]
    if len(p) < 50: return None
    k = np.floor(p / CELL).astype(np.int64); off = np.linalg.norm(p / CELL - k - .5, axis=1); o = np.argsort(off); _, u = np.unique(k[o] @ [73856093, 19349663, 83492791], return_index=True); p, up = p[o[u]], up[o[u]]
    # thin out neighbours that are nearly on top of each other
    t = cKDTree(p); drop = np.zeros(len(p), bool)
    for a, b in sorted(t.query_pairs(.05)): drop[b] |= not drop[a]
    S.g, S.D2, S.lev = g, D2, lev; return p[~drop], up[~drop]
def ride(S, p, it=3):
    """Put points back on the skin; returns them and which way is up there."""
    for _ in range(it): u = unit(-S.g.slope(S.D2, p, H * 1.6)); p = p + u * (S.g.at(S.D2, p) - S.lev)[:, None]
    return p, unit(-S.g.slope(S.D2, p, H * 1.6))
def off_path(S, p):
    """Distance from the middle of the path, seen from the end of the stop: how far a robot is from where Noah walks."""
    a, b = S.path[:-1], S.path[1:]; q = p[:, None, [0, 2]] - a; d = b - a; t = np.clip((q * d).sum(-1) / np.maximum((d * d).sum(-1), 1e-9), 0, 1); r = np.linalg.norm(q - t[..., None] * d, axis=-1).min(1); return np.hypot(r, np.maximum(np.maximum(p[:, 1] - 2.1, .3 - p[:, 1]), 0))
def near_him(S, p, up):
    """Keep what he can see from the path, not too far off."""
    k = off_path(S, p) < S.far; p, up = p[k], up[k]; st = max(1, int(.9 / max(.05, np.linalg.norm(S.path[1] - S.path[0])))); seen = np.zeros(len(p))
    for x, z in S.path[::st]: e = np.array([x, 1.6, z]); d = p - e; r = np.linalg.norm(d, axis=1); k = np.where(r < 6.5)[0]; t, i = S.B.rays(np.broadcast_to(e, p[k].shape), d[k] / r[k, None], r[k]); seen[k] += t > r[k] - .24
    T = cKDTree(p); q = np.where(seen > 0)[0]; ok = np.zeros(len(p), bool)
    if len(q): ok = cKDTree(p[q]).query(p, distance_upper_bound=.35)[0] < .35
    return p[ok], up[ok], seen[ok]
TILT = np.array([0, .5, 1.])
def feel(S, p, up, seen):
    """For each point: share of good metal the feet would find round it, whether it is out of Noah's way, clear of moving parts."""
    n = len(p); x = unit(np.cross(up, np.where(np.abs(up[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]))); y = np.cross(up, x); A = np.linspace(0, 2 * np.pi, 12, endpoint=False); ring = np.stack([np.cos(A), np.sin(A)], 1); out = ring[:, 0, None] * x[:, None] + ring[:, 1, None] * y[:, None]; o = (p - up * RIDE)[:, None] + out * .28; d = -unit(up[:, None, None] + TILT[:, None] * out[:, :, None]); O = o[:, :, None] - d * .13
    t, i = S.B.rays(O, d, .34); N = S.B.n[np.maximum(i, 0)]; good = (i >= 0) & (i < S.nsolid) & (np.abs((N * d).sum(-1)) > .45) & (np.abs((N * up[:, None, None]).sum(-1)) > .30); f = dict(hold=good.any(2).mean(1), seen=seen); q = np.concatenate([p[:, None] + up[:, None] * .1, p[:, None] - up[:, None] * .08 + out * .30], 1); f['way'] = S.noah(q).min(1); f['mv'] = S.M.near(p, .6)[0] if S.M else np.full(n, .6); return f
def net(S, p, up, f):
    ok = (f['hold'] > .64) & (f['mv'] > .42); T = cKDTree(p); pr = T.query_pairs(CELL * 1.75, output_type='ndarray'); a, b = pr.T; d = p[b] - p[a]; l = np.linalg.norm(d, axis=1); k = ok[a] & ok[b] & ((up[a] * up[b]).sum(1) > .80) & (np.abs((d * unit(up[a] + up[b])).sum(1)) < .55 * l); a, b, l = a[k], b[k], l[k]
    c = 1 + 6. * (1 - f['hold']) + 3. * (f['way'] < .10) + 1.2 * (up[:, 1] > .7) + .5 * (f['seen'] == 0); w = l * (c[a] + c[b]) / 2; G = sp.csr_matrix((np.concatenate([w, w]), (np.concatenate([a, b]), np.concatenate([b, a]))), shape=(len(p),) * 2); n, lab = connected_components(G); return G, ok, lab
def places(S, p, up, f, G, ok, lab, want):
    """Standing places, spread out over what he can see: walls and ceilings first."""
    T = cKDTree(p); flat = np.array([(up[j] @ up[i]).min() for i, j in enumerate(T.query_ball_point(p, .27))]); big = np.bincount(lab[ok]).argmax() if ok.any() else -1; can = ok & (lab == big) & (f['hold'] > .9) & (f['way'] > .12) & (f['seen'] >= 2) & (flat > .955) & (f['mv'] > .5); i = np.where(can)[0]
    if not len(i): return []
    pull = np.where(up[i, 1] > .7, .62, np.where(up[i, 1] < -.7, 1.05, 1.)) * (1 + .04 * np.minimum(f['seen'][i], 6)); near = np.full(len(i), 1e9); out = []; mid = p[i].mean(0); k = np.argmax(pull * 1. - .05 * np.linalg.norm(p[i] - mid, axis=1))
    while len(out) < want:
        out.append(i[k]); d = dijkstra(G, indices=i[k])[i]; near = np.minimum(near, np.minimum(d, 1.6 * np.linalg.norm(p[i] - p[i[k]], axis=1))); s = near * pull; k = int(np.argmax(s))
        if near[k] < .85: break
    return out

# ------------------------------------------------------------------ walking in numbers (the work is done in crawl_geo.c)
TUCK = np.array([[.86, .055], [.80, .10], [.72, .07], [.95, .09], [.70, .13]])      # where a leg is held that has nothing to stand on: how far out, how high
_k = f32([RIDE, COXA, FEMUR, TIBIA, BALL, R_COXA, R_THIGH, R_SHIN, .0165]); _rb = [f32(HIP), f32(OUT), f32(SIDE), f32(HOME), _k, f32(SA), f32(SB), f32(SR), f32(TUCK)]
L.robot(*[P(a) for a in _rb[:5]], ct.c_int32(len(SR)), *[P(a) for a in _rb[5:8]], ct.c_int32(len(TUCK)), P(_rb[8])); L.lay.restype = L.stand.restype = ct.c_int32; L.crouch.restype = ct.c_float; _i, _p, _f = ct.c_int32, ct.c_void_p, ct.c_float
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
    def prove(s, S, step=.02, pose=False):
        """Walk it once more in small steps and measure the air round every part."""
        m = max(5, int(s.s[-1] / step)); air = np.empty(2, F); q = np.empty((m, 84), F) if pose else None; L.prove(_p(S.B.h if S else 0), *s.head(), _i(len(s.ev) - 1), P(s.ev), P(s.A), P(s.w), _i(m), P(air), P(q)); s.air = air; return q if pose else float(air.min())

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
    """Lay the footfalls of one route. Tries other strides when the first do not work."""
    g = events(w.s, w.u, w.f)
    for more in (0, 1, 2, 3, 5):
        if w.lay(S, strides(g, w.s, more), A, B): return True
    return False

def build(S, want=None, say=print):
    t0 = time.time(); r = skin(S)
    if r is None: return None
    p, up = r; p, up, seen = near_him(S, p, up)
    if len(p) < 200: return None
    f = feel(S, p, up, seen); G, ok, lab = net(S, p, up, f); want = want or int(np.clip(round(S.L * 1.5), 6, 34)); N = places(S, p, up, f, G, ok, lab, want); t1 = time.time(); nodes = []
    for i in N:
        q, u = ride(S, p[i][None]); q, u = q[0], u[0]; hs = {}
        for h in range(HEAD):
            st = stance(S, frame(u, heading(u, h)), q)
            if st is not None: hs[h] = st
        nodes.append(dict(at=q, up=u, i=i, feet=hs, seen=float(f['seen'][i]), way=float(f['way'][i])))
    t2 = time.time(); live = [k for k, n in enumerate(nodes) if len(n['feet']) >= 2]; D, Pr = dijkstra(G, indices=[nodes[k]['i'] for k in live], return_predecessors=True); E = []; tried = 0; pairs = []; why = dict(turned=0, shell=0, feet=0, proof=0)
    for a, k in enumerate(live):
        d = np.array([D[a, nodes[m]['i']] for m in live]); o = [m for m in np.argsort(d) if m != a and d[m] < 7]; got = 0
        for m in o:
            if got >= 4: break
            P_ = route(S, p, nodes[k]['i'], nodes[live[m]]['i'], Pr[a])
            if P_ is None or len(P_) < 3: continue
            o2 = [nodes[x]['at'] for x in live if x not in (k, live[m])]; near = cKDTree(P_).query(np.array(o2))[0].min() if o2 else 9
            if near < .30 and got >= 1: continue
            got += 1; pairs.append((min(k, live[m]), max(k, live[m]), a, m))
    done = set(); T = cKDTree(p); toll = np.ones(len(p))
    for k, m, a, b in pairs:
        if (k, m) in done: continue
        done.add((k, m)); i, j = nodes[live[a]], nodes[live[b]]; P_ = route(S, p, i['i'], j['i'], Pr[a]); open_ = {0, 1}
        for again in range(5):
            P_ = np.concatenate([[i['at']], P_[1:-1], [j['at']]]); q, u, t, s = smooth(S, P_); trouble = []
            for back in sorted(open_):
                tried += 1; x, y = (live[a], live[b]) if not back else (live[b], live[a]); Q, U, T_, s_ = (q, u, t, s) if not back else (q[::-1], u[::-1], -t[::-1], s[-1] - s[::-1]); A = nodes[x]; B = nodes[y]
                pick = lambda n, tt: min(((abs(angle(tt, heading(n['up'], h), n['up'])), h) for h in n['feet']), default=(9, 0)); d0, h0 = pick(A, T_[0]); d1, h1 = pick(B, T_[-1])
                if d0 > .95 or d1 > .95: why['turned'] += 1; trouble.append(Q[0] if d0 > .95 else Q[-1]); continue
                U = U.copy(); U[0], U[-1] = A['up'], B['up']; fw = body(U, T_, s_, angle(T_[0], heading(A['up'], h0), A['up']), angle(T_[-1], heading(B['up'], h1), B['up'])); R = frame(U, fw); sf = shell_free(S, R, Q)
                if sf.min() < MARGIN: why['shell'] += 1; trouble.append(Q[sf.argmin()]); continue
                w = Way(Q, U, fw, s_)
                if not tread(S, w, A['feet'][h0], B['feet'][h1]): why['feet'] += 1; trouble.append(lerpR(R, Q, s_, np.array([w.ev0[min(len(w.ev0) - 1, w.bad // 10)]]))[1][0]); continue
                if w.prove(S) < .003: why['proof'] += 1; trouble.append(None); continue
                E.append(dict(a=x, h0=h0, b=y, h1=h1, way=w)); open_.discard(back)
            if not open_ or again == 4: break
            # go round the place that made trouble
            for z in trouble:
                if z is not None: toll[T.query_ball_point(z, .22)] *= 3
            g = G.tocoo(); G2 = sp.csr_matrix((g.data * (toll[g.row] + toll[g.col]) / 2, (g.row, g.col)), shape=G.shape); _, pr2 = dijkstra(G2, indices=i['i'], return_predecessors=True, limit=60); P2 = route(S, p, i['i'], j['i'], pr2)
            if P2 is None or len(P2) < 3: break
            P_ = P2
    t3 = time.time()
    # turning on the spot, an eighth at a time
    for k in live:
        n = nodes[k]
        for h in n['feet']:
            for d in (1, -1):
                g = (h + d) % HEAD
                if g not in n['feet']: continue
                m = 7; v = np.linspace(0, 1, m); U = np.repeat(n['up'][None], m, 0); fw = turn(np.repeat(heading(n['up'], h)[None], m, 0), U, v * d * 2 * np.pi / HEAD); w = Way(np.repeat(n['at'][None], m, 0), U, fw, v * .24)
                if any(w.lay(S, strides(w.s * (K - 1) / .24, w.s), n['feet'][h], n['feet'][g]) for K in (4, 5, 3)) and w.prove(S) >= .003: E.append(dict(a=k, h0=h, b=k, h1=g, way=w))
    say(f'{S.id}: net {len(p)} ({t1 - t0:.0f}s), {len(N)} places, {sum(len(n["feet"]) for n in nodes)} stances ({t2 - t1:.0f}s), routes {sum(e["a"] != e["b"] for e in E)} of {tried} {why} ({t3 - t2:.0f}s), turns {sum(e["a"] == e["b"] for e in E)} ({time.time() - t3:.0f}s)', flush=True); return dict(nodes=nodes, edges=E, net=(p, up, f, ok))

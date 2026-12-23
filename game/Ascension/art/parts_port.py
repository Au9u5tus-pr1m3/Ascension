"""
Pieces shared by the port side: soft things, framed holes, deep windows onto space, wound cable, and paths whose side walls can have gaps.
Written for the Grove, the cabin, the airlock, the lab windows and the seed vault.
"""
from kit import *; from dress import *
from parts_shell import hull, tidy, burn, kept, plating
from mathutils import noise as _nz, Vector as _Ve

import kit as _kit
X, Y, Z = np.eye(3)
@lru_cache(None)
def _light_bolt(r, h, kind):
    """The kit's bolt with a fifth of the triangles. These stops have thousands of them."""
    p = lathe([(r, 0), (r, h * .74), (r * .80, h), (r * .50, h), (r * .45, h * .42), (0, h * .42)], 10, 0); k = len(p.V) // 6; W = np.zeros(len(p.V), np.float32); W[k:3 * k] = .9; p.W = W; return p
_kit._bolt = _light_bolt
def noise3(P, f=1.0, seed=0.0, oct=3):
    """Smooth noise at each point, about -1 to 1."""
    P = np.asarray(P, float).reshape(-1, 3) * f + seed; return np.array([sum(_nz.noise(_Ve((p * 2.03 ** o + o * 7.1).tolist())) * .55 ** o for o in range(oct)) for p in P])
def aim(m, name, at, to, **k):
    """A light or camera marker at one point, looking at another."""
    at = np.asarray(at, float); d = unit(np.asarray(to, float) - at); m.mark(name, at, (math.degrees(math.asin(np.clip(d[1], -1, 1))), math.degrees(math.atan2(-d[0], -d[2])), 0), **k)
def facing(d, up=(0, 1, 0)):
    """Rotation whose +z points along d and whose y stays as near up as it can (for panels, which face +z)."""
    z = unit(d); u = np.asarray(up, float); u = np.array([1., 0, 0]) if abs(z @ unit(u)) > .97 else u; x = unit(np.cross(u, z)); return np.column_stack([x, np.cross(z, x), z])

# ---------------------------------------------------------------- surfaces
def grid(V, wrap_u=False, wrap_v=False, W=None, flip=False, U=None):
    """A sheet from a (rows, cols, 3) block of points, with smooth normals."""
    V = np.asarray(V, float); m, k = V.shape[:2]; i, j = np.meshgrid(np.arange(m if wrap_u else m - 1), np.arange(k if wrap_v else k - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); i2, j2 = (i + 1) % m, (j + 1) % k
    a, b, c, d = i * k + j, i * k + j2, i2 * k + j2, i2 * k + j; T = np.vstack([np.stack([a, b, c], 1), np.stack([a, c, d], 1)]); T = T[:, ::-1] if flip else T; P = V.reshape(-1, 3)
    ar = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1); T = T[ar > 1e-12]
    if U is None: u, v = np.meshgrid(np.linspace(0, 1, m), np.linspace(0, 1, k), indexing='ij'); U = np.stack([v.ravel(), u.ravel()], 1)
    return Piece(P, T, weighted(P.astype(np.float32), T), None if W is None else np.asarray(W, float).ravel(), U)
def warp(p, f, wear=None):
    """Bend a finished piece with a function of its points, and shade it again."""
    V = np.asarray(f(np.asarray(p.V, float)), np.float32); return Piece(V, p.T, weighted(V, p.T), p.W if wear is None else wear, p.U)
def toward(p, c):
    """The same sheet, turned so that it faces a point."""
    return p if ((np.asarray(c, float) - p.V) * p.N).sum(1).mean() > 0 else Piece(p.V, p.T[:, ::-1], -p.N, p.W, p.U)
def face(r, k=32): """A flat round face looking along +Y."""; return lathe([(r, 0), (0, 0)], k, 0)
def resample(Q, k, closed=True):
    Q = np.asarray(Q, float); R = np.vstack([Q, Q[:1]]) if closed else Q; L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(R, axis=0), axis=1))]); u = np.linspace(0, L[-1], k, endpoint=not closed); return np.stack([np.interp(u, L, R[:, i]) for i in range(R.shape[1])], 1)
def ccw(Q): Q = np.asarray(Q, float); return Q if np.sum(Q[:, 0] * np.roll(Q[:, 1], -1) - np.roll(Q[:, 0], -1) * Q[:, 1]) > 0 else Q[::-1]
def outw(Q):
    d = np.roll(Q, -1, 0) - np.roll(Q, 1, 0); n = np.stack([d[:, 1], -d[:, 0]], 1); return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
def soft_rect(w, h, r=.2, k=72):
    """A rectangle with round corners, anticlockwise. The corners keep their own points; what is left of k is spread along the sides."""
    r = min(r, w * .499, h * .499); n = max(5, min(9, k // 8)); C = [(w / 2 - r, -h / 2 + r, -90), (w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180)]; A = [np.array([(cx + r * math.cos(t), cy + r * math.sin(t)) for t in np.radians(np.linspace(a0, a0 + 90, n))]) for cx, cy, a0 in C]; S = [w - 2 * r, h - 2 * r]; rest = max(0, k - 4 * n); P = []
    for i, c in enumerate(A):
        q = A[(i + 1) % 4][0]; ln = S[1 - i % 2]; m_ = int(round(rest * ln / (2 * sum(S) + 1e-9))); P += list(c) + [c[-1] + (q - c[-1]) * (j + 1) / (m_ + 1) for j in range(m_)]
    return np.array(P)
def superell(w, h, n=3.2, k=72):
    a = np.linspace(0, tau, k, endpoint=False); c, s = np.cos(a), np.sin(a); return np.stack([np.sign(c) * np.abs(c) ** (2 / n) * w / 2, np.sign(s) * np.abs(s) ** (2 / n) * h / 2], 1)
def oct_soft(w, h, c, r=.04, k=None):
    """A cut-corner outline with its corners eased."""
    P, _ = fillet(ccw(octo(w, h, c)), r, 3, True); return P if k is None else resample(P, k)
def polar(Q, k=96, c=(0, 0), extra=()):
    """The outline met by k rays from a middle point, so two outlines can be joined."""
    Q = ccw(np.asarray(Q, float) - c); a = np.unwrap(np.arctan2(Q[:, 1], Q[:, 0])); a -= tau * math.floor(a[0] / tau); o = np.argsort(a % tau); an, rr = (a % tau)[o], np.linalg.norm(Q, axis=1)[o]; A = np.linspace(0, tau, k, endpoint=False); A = np.sort(np.concatenate([A, np.asarray(extra, float) % tau])) if len(extra) else A
    S = Q[o]; out = []
    for t in A:
        i = np.searchsorted(an, t) % len(S); p, q = S[i - 1], S[i]; d = np.array([math.cos(t), math.sin(t)]); e = q - p; den = d[0] * e[1] - d[1] * e[0]; s = (p[0] * e[1] - p[1] * e[0]) / den if abs(den) > 1e-9 else np.linalg.norm(p); out.append(d * s)
    return np.array(out) + c, A
def rings(L, wear=None, closed=False, flip=False):
    """Join a list of closed loops of equal length into one skin."""
    V = np.stack([np.asarray(r, float) for r in L]); w = np.zeros(len(L)) if wear is None else np.asarray(wear, float)
    if closed: V = np.concatenate([V, V[:1]]); w = np.append(w, w[0])
    return grid(V, False, True, np.repeat(w[:, None], V.shape[1], 1), flip)
def framed(Q, prof, b=.01, n=2, closed=True):
    """A rail of any section run round a closed outline in x,y. prof is (outwards, z) points, anticlockwise with outwards to the right."""
    Q = ccw(Q); P, w = fillet(prof, b, n, closed); N = outw(Q); return rings([np.column_stack([Q + N * o, np.full(len(Q), z)]) for o, z in P], w * .9, closed)
def holed(outer, inner, t, b=.012, k=96, c=(0, 0), back=False):
    """A plate with a hole of any shape. Front at z = t, back at z = 0. Edges rounded."""
    cs = [math.atan2(y, x) for x, y in np.asarray(outer) - c] if len(outer) < 14 else []; O, A = polar(outer, k, c, cs); I, _ = polar(inner, k, c, cs); no, ni = outw(O), outw(I); at = lambda q, z: np.column_stack([q, np.full(len(q), z)])
    L = [at(O, 0), at(O, t - b), at(O - no * b * .3, t - b * .3), at(O - no * b, t), at(I + ni * b, t), at(I + ni * b * .3, t - b * .3), at(I, t - b), at(I, 0)]; w = [0, 0, 1, 0, 0, 1, 0, 0]
    return rings(L, w, back)
def disc(Q, z=0, up=1):
    """A flat fill of an outline (star shaped)."""
    Q = ccw(Q); k = len(Q); V = np.vstack([np.column_stack([Q, np.full(k, z)]), [[*Q.mean(0), z]]]); T = np.array([[k, i, (i + 1) % k] for i in range(k)]); return Piece(V, T if up > 0 else T[:, ::-1])

# ---------------------------------------------------------------- soft things
def cushion(w, h, t=.07, r=.09, nu=22, nv=22, tuft=None, sag=0.0, seed=0, lump=.004, pinch=.55):
    """A stuffed pad facing +z with round corners of radius r and a pinched edge. tuft is a list of (x, y) buttons."""
    e_ = lambda n: np.sign(q := np.linspace(-1, 1, n)) * (1 - (1 - np.abs(q)) ** 1.7); A, B = np.meshgrid(e_(nv), e_(nu), indexing='ij'); r = min(r, w * .49, h * .49); x, y = B * w / 2, A * h / 2; dx, dy = np.clip((np.abs(x) - w / 2 + r) / r, 0, 1), np.clip((np.abs(y) - h / 2 + r) / r, 0, 1); ln = np.hypot(dx, dy) + 1e-9; k = np.maximum(dx, dy) / ln; c = (dx > 0) & (dy > 0); dx, dy = np.where(c, dx * k, dx), np.where(c, dy * k, dy)
    x = np.where(dx > 0, np.sign(x) * (w / 2 - r + dx * r), x); y = np.where(dy > 0, np.sign(y) * (h / 2 - r + dy * r), y); edge = np.minimum(np.where(c, r - np.hypot(dx, dy) * r, 9), np.minimum(w / 2 - np.abs(x), h / 2 - np.abs(y))).clip(0); f = np.clip(1 - (1 - np.clip(edge / (min(w, h) * .5 * pinch), 0, 1)) ** 2.4, 0, 1) ** .55; z = f * t
    for px, py in tuft or []: d = np.hypot(x - px, y - py); z = z - np.exp(-(d / .055) ** 2) * t * .62 - np.exp(-(d / .16) ** 2) * t * .16
    P = np.stack([x, y, z], -1); P[..., 2] += noise3(P, 5, seed).reshape(z.shape) * lump * f; P[..., 1] -= sag * (1 - (2 * x / w) ** 2) * (y / h + .5); return grid(P, W=np.clip(1 - edge / .014, 0, 1) * .5)
def piping(w, h, r=.09, rad=.006, z=.0): return tube(np.column_stack([soft_rect(w, h, r, 48), np.full(48, z)]), rad, 7, 0, closed=True)
def drape(P0, W, D, drop, folds=9, amp=.022, seed=0, nu=60, nv=46, lean=.03):
    """A cloth laid flat (x across W, z towards +D) whose front hangs over an edge by drop."""
    u = np.linspace(-.5, .5, nu); s = np.linspace(0, D + drop, nv); S, U = np.meshgrid(s, u, indexing='ij'); over = np.clip(S - D, 0, None); r = .035; bend = np.clip(over / (r * 1.57), 0, 1); z = np.where(S < D, S, D + r * np.sin(bend * 1.57)) + lean * (over / max(drop, .01)) ** 1.5; y = np.where(S < D, 0, -r * (1 - np.cos(bend * 1.57)) - np.clip(over - r * 1.57, 0, None))
    P = np.stack([U * W, y, z], -1); q = noise3(np.stack([U * W * 1.0, S * .35, np.zeros_like(U)], -1), 3.2, seed).reshape(U.shape); fo = np.sin(U * tau * folds + q * 3.2) * amp * np.clip(over / max(drop, .01), 0, 1) ** .7; P[..., 2] += fo + np.abs(fo) * .4; P[..., 1] += noise3(P, 4.2, seed + 3).reshape(U.shape) * .009 + .004
    P[..., 0] *= 1 - .06 * (over / max(drop, .01)); return warp(grid(P, flip=True), lambda V: V + np.asarray(P0, float))
def wound(R, r, turns, w, rows=1, sides=9, per=30, wob=.0, seed=1):
    """Cable wound on a drum lying along +y, back and forth in rows."""
    n = int(turns * per * rows) + 1; q = np.linspace(0, rows, n); f = q % 1; k = np.floor(q).astype(int) % 2; y = np.where(k == 0, f, 1 - f) * w - w / 2; a = q * turns * tau; rad = R + np.minimum(np.floor(q), rows - 1) * r * 1.74; g = np.random.default_rng(seed); wv = np.interp(a, np.linspace(0, a[-1], 40), g.uniform(-1, 1, 40)) * wob
    return sweep(circle(r, sides), np.stack([np.cos(a) * rad, y + wv, np.sin(a) * rad], 1))
def curve(P, n=40):
    """A smooth line through the points (Catmull-Rom)."""
    P = np.asarray(P, float); Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []; m = len(P) - 1; per = max(2, n // m)
    for i in range(m):
        a, b, c, d = Q[i:i + 4]; t = np.linspace(0, 1, per, endpoint=False)[:, None]; out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out + [P[-1:]])
def hose(P, r=.02, n=40, sides=10): return sweep(circle(r, sides), curve(P, n))
def ball(r, seg=20, rings_=12, sx=1, sy=1, sz=1):
    p = lathe([(math.sin(t) * r, -math.cos(t) * r) for t in np.linspace(.0, math.pi, rings_)], seg, 0); return p.moved(scale=(sx, sy, sz))
def handle(L=.22, d=.05, r=.011, b=.03): return tube([(-L / 2, 0, 0), (-L / 2, 0, d), (L / 2, 0, d), (L / 2, 0, 0)], r, 10, b)

# ---------------------------------------------------------------- walls you can walk round
def wallrun(m, pts, h=2.4):
    """An unseen wall along points in x,z."""
    A = np.array([[x, 0, z] for x, z in pts], float); k = len(A); V = np.vstack([A, A + [0, h, 0]]); T = []
    for i in range(k - 1): T += [[i, i + 1, i + k], [i + 1, i + k + 1, i + k], [i, i + k, i + 1], [i + 1, i + k, i + k + 1]]
    m.solid(Piece(V, T))
def ground(m, x0, x1, z0, z1, y=0): m.solid(Piece([(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], [[0, 2, 1], [0, 3, 2], [0, 1, 2], [0, 2, 3]]))
class Way(Route):
    """A Route whose unseen side walls can be left open: gaps is a list of (side, z0, z1)."""
    def __init__(s, m, pts, w=1.45, gaps=()):
        keep = m.path; m.path = lambda *a, **k: None
        try: Route.__init__(s, m, pts, w)
        finally: m.path = keep
        A, B = s.P + s.X * w / 2, s.P - s.X * w / 2; k = len(A); V = np.vstack([A, B]); T = []
        for i in range(k - 1): T += [[i, i + 1, i + k], [i + 1, i + k + 1, i + k], [i, i + k, i + 1], [i + 1, i + k, i + k + 1]]
        m.solid(Piece(V, T))
        for side, E in ((1, A), (-1, B)):
            run = []
            for p in E:
                if any(g[0] == side and g[1] < p[2] < g[2] for g in gaps):
                    if len(run) > 1: wallrun(m, run)
                    run = []
                else: run.append((p[0], p[2]))
            if len(run) > 1: wallrun(m, run)
    def edge(s, side, z): q = s.z_to_s(z); return s.at(q, side * s.w / 2)

# ---------------------------------------------------------------- deep windows onto space
def port(m, at, d, r=.3, depth=1.4, flare=.12, frame='steel', liner='graphite', bolts=12, glass='glass', part=None, back='dark', rim='brass'):
    """A round window: bolted ring, stepped throat, two panes, and a tunnel through the hull that ends in open space. d points into the room."""
    R = look(d); at = np.asarray(at, float); put = lambda y: at + R @ np.array([0, y, 0])
    m.add(loop_lathe([(r, -.05), (r * 1.52, -.05), (r * 1.52, .012), (r * 1.42, .035), (r * 1.16, .05), (r * 1.05, .02), (r, .02)], 72, .006), frame, at, R=R, part=part)
    m.add(loop_lathe([(r * .985, -.09), (r * 1.06, -.09), (r * 1.06, .034), (r * .985, .034)], 72, .005), rim, at, R=R, part=part)
    m.add(loop_lathe([(r * .90, -.20), (r * 1.1, -.20), (r * 1.1, -.075), (r * .95, -.075)], 72, .006), 'gun', at, R=R, part=part)
    for y in (-.12, -.30): m.add(lathe([(0, 0), (r * .97, 0)], 72, 0), glass, put(y), R=R, part=part)
    # the tunnel: rings of insulation, then bare hull
    P = [(r * .93, -.18), (r * .96, -.32), (r * .98, -.34), (r * .98, -.40), (r * 1.02, -.42), (r * (1 + flare), -depth), (r * (1.3 + flare), -depth), (r * 1.3, -.1)]; m.add(loop_lathe(P[::-1], 64, .008), liner, at, R=R, part=part)
    for y in np.arange(-.5, -depth + .05, -.22): m.add(band(r * (1.03 + flare * (-y - .4) / depth), .018, .03, 64, .004), 'steel', put(y), R=R, part=part)
    for i in range(bolts): a = (i + .5) / bolts * tau; m.add(bolt(.0135, .009), 'steel', at + R @ [math.cos(a) * r * 1.30, .043, math.sin(a) * r * 1.30], R=R, part=part)
def shaft(m, at, d, depth, h0, h1, end, mat='dark'):
    """The recess outside a deep window: a flared square well from the tunnel's mouth to the outer skin, closed so no light leaks in. end is its length."""
    R = look(d) @ rotm(-90, 0, 0); at = np.asarray(at, float); sq = lambda h, y: np.array([(x * h, z * h, y) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))], float)
    L = [sq(h0, -depth), sq(h1, -depth - end), sq(h1 + .08, -depth - end), sq(h0 + .08, -depth + .08)]; V = np.vstack(L); T = []
    for k in range(4):
        for i in range(4): a, b, c, e = k * 4 + i, k * 4 + (i + 1) % 4, ((k + 1) % 4) * 4 + (i + 1) % 4, ((k + 1) % 4) * 4 + i; T += [[a, c, b], [a, e, c]]
    F = V[np.array(T)].reshape(-1, 3); m.add(Piece(F, np.arange(len(F)).reshape(-1, 3)), mat, at, R=R); F2 = V[np.array(T)[:, ::-1]].reshape(-1, 3); m.add(Piece(F2, np.arange(len(F2)).reshape(-1, 3)), mat, at, R=R, rnd=.5)          # solid from outside as well
    return R
def mouth(m, at, d, depth, h, r, mat='dark'):
    """The plate that joins a round tunnel to its square well."""
    R = look(d) @ rotm(-90, 0, 0); m.add(holed([(-h - .06, -h - .06), (h + .06, -h - .06), (h + .06, h + .06), (-h - .06, h + .06)], circle(r, 64), .06, .004, 64, back=True), mat, np.asarray(at, float) - unit(d) * depth, R=R)
def sealwall(m, side, z0, z1, x=4.6, y0=-2.5, y1=4.6, holes=(), mat='dark', t=.1):
    """Closes one side of the shell with dark plates. holes are (z, y, half width) squares to leave open for windows."""
    zs = sorted({z0, z1, *[h[0] - h[2] for h in holes], *[h[0] + h[2] for h in holes], *np.arange(z0, z1, 1.0)}); zs = [a for i, a in enumerate(zs) if i == 0 or a - zs[i - 1] > .02 or True]
    for a, b in zip(zs, zs[1:]):
        if b - a < .005: continue
        c = (a + b) / 2; cut = [h for h in holes if h[0] - h[2] < c < h[0] + h[2]]; spans = [(y0, y1)]
        for h in cut: spans = [s for u, v in spans for s in ((u, min(v, h[1] - h[2])), (max(u, h[1] + h[2]), v)) if s[1] - s[0] > .02]
        for u, v in spans: m.add(rbox(t, v - u + .01, b - a + .01, .008, 1), mat, (side * x, (u + v) / 2, c))
    for h in holes:                                               # the joint with the well of a window, covered from inside
        q = h[2] + .08; [m.add(rbox(.05, ly, lz, .006, 1), mat, (side * (x - t / 2 - .02), h[1] + dy, h[0] + dz), rnd=.4) for dz, dy, lz, ly in ((-q, 0, .2, 2 * q + .2), (q, 0, .2, 2 * q + .2), (0, -q, 2 * q + .2, .2), (0, q, 2 * q + .2, .2))]
def lid(m, z0, z1, y=4.3, w=10, mat='dark'):
    """Closes the shell above and below."""
    m.add(rbox(w, .1, z1 - z0, .02, 1), mat, (0, y, (z0 + z1) / 2)); burn(m, 1); hull(m, z1, w / 2 + .1, -2.45, y, z0, sides=(), roof=False, seed=int(z1 * 10) + len(m.id)); tidy(m, z1)
def crawlways(m, P, prefix='way_', kind='floor'):
    """A linked run of crawler points."""
    n0 = sum(1 for k in m.marks if k['name'].startswith(prefix)); N = [f'{prefix}{n0 + i + 1:02d}' for i in range(len(P))]
    for i, p in enumerate(P):
        k = p[3] if len(p) > 3 else kind; m.mark(N[i], p[:3], kind=k, next=[N[j] for j in (i - 1, i + 1) if 0 <= j < len(P)])
    return N
def status(m, at, R, name=None, w=.05, h=.014, mat='glow_amber'):
    """A small lit bar in a dark socket. Named bars can be turned up and down by the game."""
    at = np.asarray(at, float); m.add(rbox(w + .02, h + .02, .012, .003, 1), 'dark', at, R=R); old = m.cur
    if name: m.part('glow_' + name, at)
    m.add(rbox(w, h, .006, .0015, 1), mat, at + R @ [0, 0, .006], R=R); m.cur = old

"""
Pieces for the starboard stops: local frames, ports onto space, curved shells, foil ducts, hoses, hand wheels,
gauges, jointed arms, a mechanical hand, torn hull scrap and pressed cubes.
"""
from kit import *
from parts_shell import hull, tidy, burn, kept, plating
from dress import Route
X, Y, Z = np.eye(3)
LZ, LX = rotm(90, 0, 0), look(X)          # turned parts that face +z, or lie along x
SIDE = rotm(0, -90, 0)                    # an outline drawn as (z, y) and pushed out along x

# ---------------------------------------------------------------- frames
class F:
    """A machine's own space. f(x,y,z) is a world point; every call places things relative to it."""
    def __init__(s, m, at=(0, 0, 0), rot=None, R=None, part=None):
        s.m, s.p, s.R, s.k = m, np.asarray(at, float), s._r(rot, R), part
        if part and part not in m.parts: m.parts[part] = Part(s.p, euler(s.R))
    @staticmethod
    def _r(rot, R): return rotm(*rot) if rot is not None else np.eye(3) if R is None else np.asarray(R, float)
    def __call__(s, *p): return s.p + s.R @ np.asarray(p[0] if len(p) == 1 else p, float)
    def sub(s, at=(0, 0, 0), rot=None, R=None, part=None): return F(s.m, s(at), R=s.R @ s._r(rot, R), part=part or s.k)
    def mover(s, name, at=(0, 0, 0), rot=None, R=None, parent=None):
        """A moving part whose pivot and axes are this frame."""
        f = s.sub(at, rot, R, name); s.m.parts[name] = Part(f.p, euler(f.R), parent); return f
    def add(s, pc, mat, at=(0, 0, 0), rot=None, R=None, **k): k.setdefault('part', s.k); return s.m.add(pc, mat, s(at), R=s.R @ s._r(rot, R), **k)
    def panel(s, w, h, at, rot=None, R=None, **k): k.setdefault('part', s.k); s.m.panel(w, h, s(at), R=s.R @ s._r(rot, R), **k)
    def vent(s, w, h, at, rot=None, R=None, **k): k.setdefault('part', s.k); s.m.vent(w, h, s(at), R=s.R @ s._r(rot, R), **k)
    def bolts(s, pts, n=(0, 0, 1), r=.012, h=.008, mat='steel'): s.m.bolts([s(p) for p in pts], s.R @ np.asarray(n, float), r, h, mat, part=s.k or 'body')
    def flange(s, at, d, r, *a, **k): k.setdefault('part', s.k); s.m.flange(s(at), s.R @ np.asarray(d, float), r, *a, **k)
    def pipe(s, path, r=.03, mat='steel', bend=None, clamps=0, **k): k.setdefault('part', s.k); s.m.pipe([s(p) for p in path], r, mat, bend, clamps, **k)
    def piston(s, a, b, *r, **k): k.setdefault('part', s.k); s.m.piston(s(a), s(b), *r, **k)
    def mark(s, name, at=(0, 0, 0), rot=None, R=None, **props): s.m.mark(name, s(at), euler(s.R @ s._r(rot, R)), **props)
def aim(m, name, at, to, **k):
    """A light or camera marker that looks from one point to another."""
    at = np.asarray(at, float); d = unit(np.asarray(to, float) - at); m.mark(name, at, (math.degrees(math.asin(np.clip(d[1], -1, 1))), math.degrees(math.atan2(-d[0], -d[2])), 0), **k)
def hand(m, name, at, fingers, back, **k):
    """Where a hand rests: fingers point one way, the back of the hand faces the other."""
    z = -unit(fingers); y = np.asarray(back, float); y = unit(y - z * (y @ z)); m.mark(name, at, euler(np.column_stack([np.cross(y, z), y, z])), **k)
def ways(m, tag, pts, kind='floor', normal=(0, 1, 0), loop=False, links=None):
    n = len(pts); nm = [f'way_{tag}{i + 1}' for i in range(n)]
    for i, p in enumerate(pts):
        nx = [nm[j] for j in (i - 1, i + 1) if 0 <= j < n] + ([nm[(i - 1) % n]] if loop and i == 0 else []) + ([nm[0]] if loop and i == n - 1 else []) + (links or {}).get(i, [])
        m.mark(nm[i], p, euler(look(normal[i] if np.ndim(normal) == 2 else normal)), next=nx, kind=kind[i] if isinstance(kind, (list, tuple)) else kind)

# ---------------------------------------------------------------- shapes
def oriented(V, T):
    V = np.asarray(V, float); T = np.asarray(T, int); c0 = V.mean(0); a, b, c = V[T[:, 0]] - c0, V[T[:, 1]] - c0, V[T[:, 2]] - c0; ar = np.linalg.norm(np.cross(b - a, c - a), axis=1); T = T[ar > 1e-11]; a, b, c = V[T[:, 0]] - c0, V[T[:, 1]] - c0, V[T[:, 2]] - c0
    return T if np.einsum('ij,ij->', a, np.cross(b, c)) > 0 else T[:, ::-1]
def _quads(rows, n, close_rows=False, close_n=True):
    i, j = np.meshgrid(np.arange(rows if close_rows else rows - 1), np.arange(n if close_n else n - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); i2, j2 = (i + 1) % rows, (j + 1) % n
    return np.vstack([np.stack([i * n + j, i * n + j2, i2 * n + j2], 1), np.stack([i * n + j, i2 * n + j2, i2 * n + j], 1)])
def ell(w, h, p=2.0, n=96, c=(0, 0), taper=0.0, even=None):
    """A soft oval (p=2 ellipse, 4 squarish). taper narrows the bottom. even=(kx, ky) spaces the points equally, with x and y weighed like that."""
    if even: P = ell(w, h, p, n * 24, (0, 0), taper); Q = np.vstack([P, P[:1]]); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(Q * even, axis=0), axis=1))]); u = np.linspace(0, L[-1], n, endpoint=False); return np.stack([np.interp(u, L, Q[:, 0]), np.interp(u, L, Q[:, 1])], 1) + np.asarray(c, float)
    a = np.linspace(0, tau, n, endpoint=False); x = np.sign(np.cos(a)) * np.abs(np.cos(a)) ** (2 / p) * w / 2; y = np.sign(np.sin(a)) * np.abs(np.sin(a)) ** (2 / p) * h / 2
    return np.stack([x * (1 + taper * y / h * 2) + c[0], y + c[1]], 1)
def ring_rect(w, h, n=96, c=(0, 0), cut=0.0):
    """A rectangle, corners kept, sampled by angle so it can surround a round hole."""
    a = np.linspace(0, tau, n, endpoint=False); s = np.minimum(w / 2 / np.maximum(np.abs(np.cos(a)), 1e-9), h / 2 / np.maximum(np.abs(np.sin(a)), 1e-9)); P = np.stack([np.cos(a) * s, np.sin(a) * s], 1)
    if cut > 0: k = (w / 2 + h / 2 - cut) / np.maximum(np.abs(np.cos(a)) + np.abs(np.sin(a)), 1e-9); s = np.minimum(s, k); P = np.stack([np.cos(a) * s, np.sin(a) * s], 1)
    else:
        for q in ((w / 2, h / 2), (-w / 2, h / 2), (-w / 2, -h / 2), (w / 2, -h / 2)): P[np.argmin(np.linalg.norm(P - q, axis=1))] = q
    return P + np.asarray(c, float)
def flat(u, v): return np.stack([u, v, np.zeros_like(u)], -1)
def skin(outer, S=flat, inner=None, t=.02, rows=8, lip=.005):
    """A plate that follows any surface S(u,v), with real thickness, rounded worn rims and, if asked, a hole."""
    O = np.asarray(outer, float); n = len(O); hole = inner is not None; I = np.asarray(inner, float) if hole else np.repeat(O.mean(0)[None], n, 0); d = I - O; u = d / (np.linalg.norm(d, axis=1, keepdims=True) + 1e-9); a, b = I - u * (lip if hole else 0), O + u * lip
    seq = [(I, -(t - lip), 1), (I, -lip, 1)] if hole else []
    seq += [(a + (b - a) * q, 0, 0) for q in np.linspace(0, 1, rows + 1)] + [(O, -lip, 1), (O, -(t - lip), 1)] + [(b + (a - b) * q, -t, 0) for q in np.linspace(0, 1, rows + 1)]
    V, W = [], []
    for uv, off, w in seq:
        x, y = uv[:, 0], uv[:, 1]; e = 1e-3; N = np.cross(S(x + e, y) - S(x - e, y), S(x, y + e) - S(x, y - e)); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12; V.append(S(x, y) + N * off); W.append(np.full(n, float(w)))
    V = np.vstack(V); T = oriented(V, _quads(len(seq), n, hole)); return Piece(V, T, None, np.concatenate(W), np.vstack([s[0] for s in seq]))
def seam(P, S=flat, w=.006, h=.004, off=.0005):
    """A thin dark line laid over a surface, along points in its own u,v."""
    P = np.asarray(P, float); Q = [P[0]]
    for a, b in zip(P, P[1:]): k = max(1, int(np.linalg.norm(b - a) / .03)); Q += [a + (b - a) * (i + 1) / k for i in range(k)]
    Q = np.array(Q); x, y = Q[:, 0], Q[:, 1]; e = 1e-3; N = np.cross(S(x + e, y) - S(x - e, y), S(x, y + e) - S(x, y - e)); N /= np.linalg.norm(N, axis=1, keepdims=True); C = S(x, y); d = np.gradient(C, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-12; s = np.cross(d, N)
    prof = [(-w / 2, -.002), (w / 2, -.002), (w / 2, h), (-w / 2, h)]; V = np.stack([C + s * a + N * (b + off) for a, b in prof], 1).reshape(-1, 3); return Piece(V, oriented(V, _quads(len(Q), 4, False)))
def spot_on(S, u, v, e=1e-3): N = unit(np.cross(S(u + e, v) - S(u - e, v), S(u, v + e) - S(u, v - e))); return S(np.float64(u), np.float64(v)), N
def resample(path, step=.05, bend=0.0, n=10):
    P = fillet(path, bend, n)[0] if bend > 0 and len(path) > 2 else np.asarray(path, float); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); k = max(2, int(L[-1] / step) + 1); u = np.linspace(0, L[-1], k); return np.stack([np.interp(u, L, P[:, i]) for i in range(3)], 1)
def vtube(path, rad, sides=14, cap=True, flatten=1.0):
    """A tube whose radius changes along the way."""
    P = np.asarray(path, float); d, nn, s = frames(P); r = np.broadcast_to(np.asarray(rad, float), len(P)); a = np.linspace(0, tau, sides, endpoint=False); V = (P[:, None] + s[:, None] * (np.cos(a) * r[:, None])[..., None] + nn[:, None] * (np.sin(a) * r[:, None] * flatten)[..., None]).reshape(-1, 3); T = _quads(len(P), sides)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); U = np.stack([np.tile(a, len(P)), np.repeat(L, sides)], 1)
    if cap: k = len(V); V = np.vstack([V, P[0], P[-1]]); U = np.vstack([U, [0, 0], [0, L[-1]]]); j = np.arange(sides); j2 = (j + 1) % sides; o = (len(P) - 1) * sides; T = np.vstack([T, np.stack([np.full(sides, k), j2, j], 1), np.stack([np.full(sides, k + 1), o + j, o + j2], 1)])
    return Piece(V, oriented(V, T), None, None, U)
def hose(path, r=.03, pitch=.018, amp=.12, bend=.12, sides=None):
    """Corrugated hose."""
    P = resample(path, pitch / 3, bend); return vtube(P, r * (1 + amp * np.sin(np.arange(len(P)) * tau / 3)), sides or (8 if r < .02 else 10))
@lru_cache(None)
def _pin(r, h): return lathe([(0, 0), (r, 0), (r, h * .7), (r * .7, h), (0, h * .8)], 9, 0)
def pin(r=.008, h=.005): return _pin(round(r, 4), round(h, 4))
def torus(R, r, n=72, k=12, lobes=0, depth=.16):
    """A ring in the x,y plane; lobes give a hand wheel its finger grips."""
    a, b = np.linspace(0, tau, n, endpoint=False), np.linspace(0, tau, k, endpoint=False); q = r * (1 + depth * np.cos(a * lobes) * (lobes > 0)); A, B = np.meshgrid(a, b, indexing='ij'); q = q[:, None]; V = np.stack([(R + q * np.cos(B)) * np.cos(A), (R + q * np.cos(B)) * np.sin(A), q * np.sin(B)], -1).reshape(-1, 3); return Piece(V, oriented(V, _quads(n, k, True)))
def ball(r, seg=32, squash=1.0, a0=0.0, a1=180.0): t = np.radians(np.linspace(a0, a1, max(8, seg // 2))); return lathe([(math.sin(q) * r, -math.cos(q) * r * squash) for q in t], seg, 0)
def hexa(r, h, b=.002): return prism([(math.cos(a) * r, math.sin(a) * r) for a in np.linspace(0, tau, 6, endpoint=False)], h, b)
def disc(r, h, seg=40, b=.004): return lathe([(0, -h / 2), (r, -h / 2), (r, h / 2), (0, h / 2)], seg, b)
def pinned(r, h, seg=36, dish=.35, b=.004):
    """A round joint cap with a recessed face."""
    return lathe([(0, 0), (r, 0), (r, h * .7), (r * .9, h), (r * .74, h), (r * .70, h * .62), (r * .32, h * .62), (r * .28, h * .9), (0, h * .9)], seg, b)

# ---------------------------------------------------------------- fittings
def union(f, at, d, r, mat='brass', L=2.6):
    """Brass pipe union: collar, hexagon, collar."""
    Rm = look(d); at = np.asarray(at, float); f.add(lathe([(r * .9, 0), (r * 1.42, 0), (r * 1.42, r * .5), (r * 1.2, r * .6), (r * 1.2, r * (L - .6)), (r * 1.42, r * (L - .5)), (r * 1.42, r * L), (r * .9, r * L)], 20, r * .08), mat, at, R=Rm); f.add(hexa(r * 1.62, r * (L * .42), r * .1), mat, at + Rm @ [0, r * L * .5, 0], R=Rm @ rotm(90, 0, 0))
def band_clamp(f, at, d, r, w=.06, mat='steel', lug=True):
    """Strap round a duct, with its screw block."""
    Rm = look(d); at = np.asarray(at, float); f.add(lathe([(r * .97, -w / 2), (r + .012, -w / 2), (r + .012, w / 2), (r * .97, w / 2)], 40, .004), mat, at, R=Rm)
    for y in (-w * .36, w * .36): f.add(lathe([(r + .008, -.005), (r + .018, -.005), (r + .018, .005), (r + .008, .005)], 40, .002), mat, at + Rm @ [0, y, 0], R=Rm)
    if lug: a = f.m.rng.uniform(0, tau); q = Rm @ [math.cos(a) * (r + .03), 0, math.sin(a) * (r + .03)]; R2 = np.column_stack([np.cross(unit(d), unit(q)), unit(d), unit(q)]); f.add(rbox(.09, w * .8, .045, .008), 'graphite', at + q, R=R2); f.add(bolt(.011, .008), 'steel', at + q + R2 @ [.02, 0, .022], R=R2 @ LZ)
def duct(f, path, r, mat='foil', bend=None, bands=.8, ties=.2, dent=.010, ends=True, sides=40, part=None, bmat='steel'):
    """A fat lagged duct: dented foil, wire ties, steel straps, bolted ends."""
    f = f.sub(part=part) if part else f; P = resample(path, .045, r * 1.9 if bend is None else bend, 14); p = vtube(P, r, sides); f.add(crumple(p, dent, 3.2 / max(r, .08) * .32, f.m.rng.integers(99)), mat); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); d, _, _ = frames(P); at = lambda s: (np.array([np.interp(s, L, P[:, i]) for i in range(3)]), unit([np.interp(s, L, d[:, i]) for i in range(3)]))
    if ties:
        for s in np.arange(ties * .6, L[-1] - .03, ties): q, v = at(s); f.add(loop_lathe([(r - .003, -.004), (r + .007, -.003), (r + .007, .003), (r - .003, .004)], 24, 0), 'steel', q, R=look(v), wear=.3)
    if bands:
        k = max(1, int(round(L[-1] / bands)))
        for i in range(k): q, v = at((i + .5) / k * L[-1]); band_clamp(f, q, v, r, min(.10, r * .34), bmat)
    if ends:
        for s, g in ((.0, 1), (L[-1], -1)):
            q, v = at(s); v = v * g; f.add(lathe([(r * .7, -.012), (r + .055, -.012), (r + .055, .022), (r + .012, .03), (r + .012, .09), (r * .96, .1), (r * .7, .1)], 44, .005), bmat, q, R=look(v))
            for a in np.linspace(0, tau, max(8, int(r * 60)), endpoint=False): f.add(bolt(.011, .009), 'steel', q + look(v) @ [math.cos(a) * (r + .036), .022, math.sin(a) * (r + .036)], R=look(v))
    return P
def wheel(f, r=.14, mat='steel', spokes=5, lobes=10, dish=.22, hub='brass'):
    """A hand wheel facing +z, pivot at the hub."""
    f.add(torus(r, r * .115, 80, 12, lobes), mat, (0, 0, r * dish))
    for i in range(spokes): a = i / spokes * tau + .3; c, s = math.cos(a), math.sin(a); f.add(vtube(resample([(c * r * .16, s * r * .16, 0), (c * r * .5, s * r * .5, r * dish * .25), (c * r * .98, s * r * .98, r * dish)], .012, .05), np.linspace(r * .085, r * .06, 1), 10, True, .7), mat)
    f.add(lathe([(0, -r * .2), (r * .22, -r * .2), (r * .26, -r * .1), (r * .26, r * .12), (r * .2, r * .2), (0, r * .2)], 28, r * .02), mat, R=LZ); f.add(hexa(r * .13, r * .16, r * .015), hub, (0, 0, r * .24)); f.add(disc(r * .07, r * .1, 16), 'steel', (0, 0, r * .34), R=LZ); f.add(rbox(r * .12, r * .16, r * .02, .002), 'amber', (0, r * 1.0, r * (dish + .115)))
def gauge(f, r, needle, sweep_deg=250, hot=.72, case='brass', back=True, angle=0.0):
    """A dial facing +z. The needle is its own part: turn it about its z. 0 is the low end."""
    f.add(lathe([(0, -.05), (r * .98, -.05), (r * 1.13, -.035), (r * 1.13, .02), (r * 1.06, .036), (r * .97, .036), (r * .94, .008), (0, .008)], 44, .004), case, R=LZ); f.add(disc(r * .94, .004, 44, .001), 'ceramic', (0, 0, .009), R=LZ, wear=0)
    for i in range(31):
        a = math.radians(90 + sweep_deg / 2 - i / 30 * sweep_deg); L = r * (.17 if i % 5 == 0 else .09); mt = 'black' if i / 30 < hot else 'amber'; f.add(rbox(L, r * (.035 if i % 5 == 0 else .02), .002, .0004, 1), mt, (math.cos(a) * (r * .86 - L / 2), math.sin(a) * (r * .86 - L / 2), .012), rot=(0, 0, math.degrees(a)))
    n = f.mover(needle, (0, 0, .016), rot=(0, 0, sweep_deg / 2 + angle)); n.add(prism([(-r * .035, -r * .2), (r * .035, -r * .2), (r * .012, r * .76), (-r * .012, r * .76)], .003, .0008, 1), 'black'); n.add(disc(r * .09, .008, 20, .001), 'brass', R=LZ)
    g = f.sub(part='glass_' + needle); g.add(lathe([(0, .030), (r * .5, .029), (r * .96, .024)], 36, 0), 'glass', R=LZ)
def port(f, r=.42, depth=.42, mat='pale', lid=True, name='port', bolts=16, sides=1):
    """A thick round window onto space. +z faces the room; the hole must be left open behind it."""
    f.add(loop_lathe([(r, -depth), (r + .05, -depth), (r + .05, .03), (r + .015, .045), (r, .02)], 72, .006), 'gun', R=LZ)
    f.add(loop_lathe([(r + .03, -.03), (r + .19, -.03), (r + .19, .035), (r + .15, .075), (r + .07, .075), (r + .03, .05)], 72, .009, n=3), mat, R=LZ); f.add(loop_lathe([(r + .002, .0), (r + .04, .0), (r + .04, .062), (r + .02, .07), (r + .002, .055)], 72, .006), 'steel', R=LZ)
    for i in range(bolts): a = (i + .5) / bolts * tau; f.add(bolt(.016, .012), 'steel', (math.cos(a) * (r + .11), math.sin(a) * (r + .11), .075), R=LZ)
    for i in range(4): a = (i + .5) / 4 * tau; f.add(prism(octo(.13, .10, .02), .06, .008), 'graphite', (math.cos(a) * (r + .205), math.sin(a) * (r + .205), .03), rot=(0, 0, math.degrees(a) - 90)); f.bolts([(math.cos(a + d) * (r + .21), math.sin(a + d) * (r + .21), .06) for d in (-.07, .07)], r=.009)
    for z, th in ((-.09, .016), (-.27, .016)): f.add(loop_lathe([(r - .035, -th), (r + .004, -th), (r + .004, th), (r - .035, th * .8)], 72, .004), 'rubber', (0, 0, z), R=LZ)
    for i in range(24): a = i / 24 * tau; f.add(rbox(.014, .03, .10, .003, 1), 'dark', (math.cos(a) * (r + .004), math.sin(a) * (r + .004), -.18), rot=(0, 0, math.degrees(a) - 90))
    g = f.sub(part='glass_' + name); g.add(lathe([(0, .02), (r * .5, .015), (r - .02, 0)], 64, 0), 'glass', (0, 0, -.09), R=LZ); g.add(lathe([(0, 0), (r - .02, 0)], 64, 0), 'glass', (0, 0, -.27), R=LZ)
    if lid:
        h = f.sub((sides * (r + .27), 0, .07)); h.add(rbox(.07, .34, .07, .012), 'graphite', (0, 0, -.02)); [h.add(disc(.034, .10, 20), 'steel', (0, y, .02)) for y in (-.13, 0, .13)]; q = h.sub((0, 0, .03), rot=(0, -sides * 14, 0)).sub((sides * (r + .06), 0, 0))
        q.add(lathe([(0, 0), (r + .05, 0), (r + .05, .03), (r - .02, .06), (r * .55, .085), (0, .09)], 56, .008), mat, R=LZ); q.add(lathe([(r * .6, .078), (r * .66, .092), (r * .72, .072)], 48, .003), 'steel', R=LZ); q.add(loop_lathe([(r - .04, -.022), (r + .01, -.022), (r + .01, .004), (r - .04, .004)], 56, .005), 'rubber', R=LZ); q.add(rbox(.05, .30, .02, .006), 'steel', (-sides * (r * .2), 0, .10)); q.add(rail([(-sides * (r + .03), -.09, .03), (-sides * (r + .11), -.09, .05), (-sides * (r + .11), .09, .05), (-sides * (r + .03), .09, .03)], .022, .022, .006, .03), 'brass'); q.add(rbox(.03, r * .42, .004, .001, 1), 'amber', (sides * r * .55, 0, .083), rot=(0, sides * 14, 0))
def window_bay(m, r, z, side=1, L=2.5, rad=.42, y=1.6, name='port', mat='pale'):
    """A stretch of wall with a port: columns, a sloped sill, a header and the round window. Leave r.keepout over the same stretch, and no seal behind."""
    q = r.z_to_s(z); f = F(m, r.at(q, side * (r.w / 2 + .06)), R=rotm(0, r.yaw(q) + (-90 if side > 0 else 90), 0)); g = m.rng   # +z faces the path, +x runs along it
    f.add(skin(ring_rect(L, 7.5, 96, (0, 1.22 - y)), flat, circle(rad + .04, 96), .07, 4, .008), 'graphite', (0, y, -.52)); port(f.sub((0, y, -.44)), rad, .5, mat, False, name)
    w = rad * 2 + .46; f.add(prism([(-w / 2, 0), (w / 2, 0), (w / 2, .62), (-w / 2, .62)], .05, .014, 3), 'steel', (0, y + rad + .20, -.33)); f.panel(w * .7, .2, (0, y + rad + .36, -.305), mat='graphite', amber=.5); f.add(rail([(-w * .3, y + rad + .235, -.29), (-w * .3, y + rad + .235, -.25), (w * .3, y + rad + .235, -.25), (w * .3, y + rad + .235, -.29)], .024, .024, .006, .02), 'brass')
    for sx in (-1, 1): f.add(rail([(sx * (w / 2 + .03), .98, -.34), (sx * (w / 2 + .03), 2.6, -.34)], .05, .06, .008), 'gun'); f.bolts([(sx * (w / 2 + .03), v, -.31) for v in (1.1, 1.5, 1.9, 2.25)], r=.009)
    f.add(prism([(0, .3), (0, .66), (-.10, .84), (-.46, .98), (-.46, .3)], L - .06, .018, 3), mat, R=SIDE); f.panel(L * .5, .24, (-L * .18, .49, .001), mat='graphite', amber=.5); f.vent(L * .24, .2, (L * .3, .49, .001)); f.add(rail([(-L / 2 + .15, .90, -.14), (L / 2 - .15, .90, -.14)], .03, .03, .008), 'steel')
    for i in range(3): f.pipe([(-L / 2 + .2 + i * .07, 1.0, -.36), (-L / 2 + .2 + i * .07, 1.12 + i * .05, -.36), (-L / 2 + .2 + i * .07, 2.3, -.38)], .02, 'brass' if i == 1 else 'steel', clamps=2)
    for sx in (-1, 1):
        f.add(prism([(-.13, .28), (-.13, 2.45), (-.05, 2.62), (.13, 2.62), (.13, .28)], .52, .022, 3), 'graphite', (sx * (L / 2 - .02), 0, -.24), scale=(sx, 1, 1)); f.panel(.17, .9, (sx * (L / 2 - .02), 1.55, .021), mat='pale' if mat != 'pale' else 'steel', amber=.3 if sx > 0 else 0); f.bolts([(sx * (L / 2 - .02), v, .02) for v in (.55, .75, 2.3)], r=.014)
    f.add(prism([(.02, 2.30), (.06, 2.46), (.06, 2.80), (-.12, 3.05), (-.55, 3.05), (-.55, 2.30)], L + .1, .018, 3), 'graphite', R=SIDE); f.panel(L * .62, .22, (.1, 2.63, .062), mat=mat, inset=.03, amber=.4)
    return f
def seal(m, L, x=5.45, y0=-2.48, y1=4.95, open_=(), z0=0.0, sides=(-1, 1), mat='dark', ribs=True, top=True, floor=True, flare=2.3):
    """Closes the stop off from space. open_ lists (side, z0, z1, x) stretches where a window wall stands instead; the hull flares away from it so the view is wide."""
    gaps = [(o[0], max(z0 + .1, o[1] - flare), min(L - .1, o[2] + flare)) for o in open_]
    for sd in sides:
        z = z0
        while z < L - .01:
            e = min(z + 2.0, L); hit = [o for o in gaps if o[0] == sd and o[1] < e - .01 and o[2] > z + .01]
            if hit: e = max(z + .02, min(e, hit[0][1])) if hit[0][1] > z + .01 else min(L, hit[0][2])
            if hit and hit[0][1] <= z + .01: z = e; continue
            m.add(rbox(.08, y1 - y0, e - z - .012, .012, 1), mat, (sd * x, (y0 + y1) / 2, (z + e) / 2))
            if ribs: m.add(rbox(.14, y1 - y0, .14, .02), mat, (sd * (x - .06), (y0 + y1) / 2, min(e, L - .07)))
            z = e
    for o, gp in zip(open_, gaps):
        for za, zb in ((o[1], gp[1]), (o[2], gp[2])): dx, dz = x - o[3], zb - za; m.add(rbox(math.hypot(dx, dz) + .16, y1 - y0, .06, .01, 1), mat, (o[0] * (x + o[3]) / 2, (y0 + y1) / 2, (za + zb) / 2), rot=(0, math.degrees(math.atan2(-dz, dx * o[0])), 0))
    if top: m.add(rbox(2 * x + .24, .08, L - z0, .01, 1), mat, (0, y1, (z0 + L) / 2)); [m.add(rbox(2 * x - .2, .16, .16, .02), mat, (0, y1 - .1, zz)) for zz in np.arange(z0 + 1, L, 2)]
    if floor: burn(m, 1); hull(m, L, x, y0, y1, z0, sides=(), roof=False, seed=int(L * 10) + len(m.id))
def bulkhead(m, L, x=0.0, w=2.36, h=3.40, mat='graphite'):
    """An arch round the door at each end of a stop. The wall itself comes with the door (art/mod_doors.py)."""
    tidy(m, L)
    with kept(m): _arches(m, L, x, w, h, mat)
def _arches(m, L, x, w, h, mat):
    for z, sg in ((.045, 1), (L - .045, -1)):
        f = F(m, (x, 0, z), rot=(0, 0 if sg > 0 else 180, 0)); c = 2.80 - h / 2; burn(m, 1); f.add(skin(ring_rect(w + .30, h + .30, 128, (0, 0), .62), flat, ring_rect(w - .03, h - .03, 128, (0, 0), .51), .07, 2, .014), mat, (0, c, .065))
        o = ring_rect(w + .14, h + .14, 128, (0, 0), .57); [f.add(bolt(.015, .010), 'steel', (o[k][0], o[k][1] + c, .065), R=LZ) for k in range(4, 128, 8) if o[k][1] + c > .1]
def husk_box(m, x0, x1, y0, y1, z0, z1): m.add(flip(rbox(x1 - x0, y1 - y0, z1 - z0, 0, 1)), 'black', ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))

# ---------------------------------------------------------------- jointed arms
def barrel(f, r, w, mat='graphite', cap='steel', ring='brass', bolts=8):
    """A powered joint: axis along x, with turned caps."""
    f.add(lathe([(0, -w / 2), (r * .94, -w / 2), (r, -w / 2 + r * .1), (r, w / 2 - r * .1), (r * .94, w / 2), (0, w / 2)], 44, r * .04), mat, R=LX)
    for s in (-1, 1):
        f.add(pinned(r * .86, r * .3, 40), cap, (s * w / 2, 0, 0), R=look(X * s)); f.add(loop_lathe([(r * .88, 0), (r * 1.03, 0), (r * 1.03, r * .12), (r * .88, r * .12)], 44, r * .025), ring, (s * (w / 2 - r * .02), 0, 0), R=look(X * s))
        for i in range(bolts): a = i / bolts * tau; f.add(bolt(r * .065, r * .05), 'steel', (s * (w / 2 + r * .295), math.cos(a) * r * .8, math.sin(a) * r * .8), R=look(X * s))
def girder(f, L, w, d0, d1, mat='pale', y0=0.0, inset='graphite', lean=0.0):
    """The box of an arm between two joints: runs along +y, hinge along x, deeper at one end."""
    o = [(-d0 / 2, y0), (d0 / 2, y0), (d0 / 2, y0 + (L - y0) * .32), (d1 / 2 + lean, L), (-d1 / 2 + lean, L), (-d0 / 2, y0 + (L - y0) * .55)]; f.add(prism(o, w, min(.02, w * .14), 3), mat, R=SIDE)
    for s in (-1, 1): f.panel(d1 * .62, (L - y0) * .5, (s * w / 2, y0 + (L - y0) * .42, lean * .3), R=rotm(0, 90 * s, 0), t=.012, mat=inset, amber=.5 if s > 0 else 0, br=.006)
def tool(f, L, r=.018, tip='steel', body='brass'):
    """A tool that points along +y from the frame."""
    f.add(lathe([(0, 0), (r * 1.5, 0), (r * 1.5, L * .22), (r * 1.15, L * .26), (r * 1.15, L * .5), (r * .7, L * .56), (r * .7, L * .74), (0, L * .74)], 18, r * .1), body); f.add(lathe([(r * .5, L * .7), (r * .5, L * .82), (r * .16, L * .97), (0, L)], 14, r * .04), tip); f.add(lathe([(r * 1.2, L * .3), (r * 1.7, L * .32), (r * 1.7, L * .42), (r * 1.2, L * .44)], 18, r * .1), 'steel')

def finger(f, name, k=1.0, curl=(18, 26, 20), parent=None, thumb=False):
    """Three pale segments over dark joints. +y along the finger, back of the finger to +z. Returns the knuckle frame."""
    n = f.mover(name, parent=parent); q = n; Ls = (.048 * k, .032 * k, .026 * k)
    for i, L in enumerate(Ls):
        q = q.sub((0, 0, 0), rot=(-curl[i], 0, 0)); r = (.0105 - i * .0012) * k; q.add(disc(r * .92, r * 2.1, 18, .001), 'graphite', R=LX); q.add(disc(r * .55, r * 2.5, 14, .001), 'steel', R=LX); q.add(vtube([(0, r * .5, -r * .2), (0, L * .5, -r * .3), (0, L - r * .4, -r * .2)], [r * .75, r * .62, r * .66], 10), 'rubber')
        S = lambda u, v, r=r: np.stack([np.sin(u) * r * 1.12, v, np.cos(u) * r * 1.12 - r * .12], -1); q.add(skin(np.stack([ell(2.7, 1, 5, 40)[:, 0], ell(1, L * .78, 5, 40)[:, 1] + L * .5], 1), S, None, .0022 * k, 5, .0008), 'pale')
        if i == 2: q.add(ball(r * .92, 18, 1.15), 'rubber', (0, L - r * .1, -r * .15))
        q = q.sub((0, L, 0))
    return n
def mech_hand(f, prefix, k=1.0, side=1):
    """A bare mechanical hand, palm down, wrist at the origin, fingers along +y, back of the hand to +z."""
    f.add(prism([(-.036 * k, .012 * k), (.036 * k, .012 * k), (.046 * k, .055 * k), (.044 * k, .098 * k), (-.040 * k, .102 * k), (-.042 * k, .05 * k)], .026 * k, .005 * k, 3), 'graphite')
    S = lambda u, v: np.stack([u, v, .017 * k + .010 * k * np.sqrt(np.maximum(0, 1 - (u / (.06 * k)) ** 2)) - .4 * np.maximum(0, v - .085 * k) ** 1.2], -1)
    f.add(skin(ell(.082 * k, .078 * k, 4.5, 64, (0, .058 * k), .12), S, None, .004 * k, 8, .0014), 'pale'); f.add(skin(ell(.056 * k, .022 * k, 4, 48, (0, .006 * k)), S, None, .004 * k, 5, .0012), 'pale')
    for x in (-.026, .026): f.add(bolt(.0036 * k, .002 * k), 'steel', S(np.float64(x * k), np.float64(.03 * k)), R=LZ)
    f.add(seam([(-.03 * k, .074 * k), (0, .066 * k), (.034 * k, .074 * k)], S, .0016 * k, .001), 'black'); f.add(lathe([(0, -.055 * k), (.022 * k, -.055 * k), (.026 * k, -.04 * k), (.026 * k, -.012 * k), (.020 * k, .012 * k), (0, .012 * k)], 28, .002), 'dark'); f.add(lathe([(.0262 * k, -.040 * k), (.030 * k, -.038 * k), (.030 * k, -.024 * k), (.0262 * k, -.022 * k)], 28, .001), 'brass')
    for i in range(4): x = (-.0305 + i * .0205) * k * side; y = (.103 + (.004, .009, .007, -.002)[i]) * k; finger(f.sub((x, y, .002 * k), rot=(0, 0, -side * (-6 + i * 4))), f'{prefix}_{i + 1}', k * (1.0, 1.1, 1.03, .84)[i], ((7, 13, 11), (4, 11, 10), (8, 15, 12), (13, 20, 15))[i])
    finger(f.sub((-side * .040 * k, .038 * k, -.004 * k), rot=(-8, -side * 35, side * 46)), f'{prefix}_5', k * 1.02, (16, 20, 16))
    for i in range(4): x = (-.024 + i * .016) * k; f.add(tube([(x, -.05 * k, .012 * k), (x * 1.1, -.02 * k, .020 * k), (x * 1.2, .01 * k, .014 * k)], .0022 * k, 6, .01), 'steel')

# ---------------------------------------------------------------- scrap
def torn(w, h, bend=.6, seed=0, rough=.16, t=.007, hole=False, n=88, rows=9):
    """A torn piece of hull plate: curved, dented, with a ragged edge and buckled corners."""
    from mathutils import noise as nz, Vector as Ve
    a = np.linspace(0, tau, n, endpoint=False); O = ring_rect(w, h, n) * .92; rag = np.array([nz.noise(Ve((math.cos(q) * 2.3 + seed, math.sin(q) * 2.3, seed * .7))) + .55 * nz.noise(Ve((math.cos(q) * 9 + seed, math.sin(q) * 9, 3.1))) + .35 * nz.noise(Ve((math.cos(q) * 23, math.sin(q) * 23 + seed, 1.7))) for q in a]); O = O * (1 + rough * rag)[:, None]
    def S(u, v):
        u, v = np.asarray(u, float), np.asarray(v, float); th = u / w * bend * 2; R = w / max(bend * 2, 1e-3); D = np.array([nz.noise(Ve((x * 3.1 + seed, y * 3.1, seed * 1.3))) * .5 + nz.noise(Ve((x * 8 + seed, y * 8, 5))) * .22 for x, y in zip(np.ravel(u), np.ravel(v))]).reshape(np.shape(u)); e = np.clip((np.hypot(u / w, v / h) - .3) / .3, 0, 1); z = D * (.05 + .11 * e) * min(w, h); return np.stack([np.sin(th) * (R + z), v + z * .3, (np.cos(th) - 1) * R + z], -1)
    I = ell(w * .34, h * .22, 4, n, (w * .06, h * .08)) if hole else None; p = skin(O, S, I, t, rows, min(.002, t * .3)); return Piece(p.V, p.T, None, np.clip(p.W + .35, 0, 1), p.U)
def cube(s, seed=0, n=12):
    """The dark, creased core of a pressed block."""
    from mathutils import noise as nz, Vector as Ve
    g = np.linspace(-.5, .5, n + 1); P = []
    for ax in range(3):
        for sg in (-1, 1): A, B = np.meshgrid(g, g, indexing='ij'); C = np.full_like(A, sg * .5); Q = [None] * 3; Q[ax] = C; Q[(ax + 1) % 3] = A; Q[(ax + 2) % 3] = B; P.append((np.stack(Q, -1).reshape(-1, 3), sg))
    V = np.vstack([p for p, _ in P]); T = np.vstack([_quads(n + 1, n + 1, False, False)[:, ::1 if sg > 0 else -1] + i * (n + 1) ** 2 for i, (_, sg) in enumerate(P)]); K = np.round(V * 4096).astype(int); _, first, inv = np.unique(K, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1); V, T = V[first], inv[T]; r = V / np.maximum(np.linalg.norm(V, axis=1, keepdims=True), 1e-9); out = []
    for v, d in zip(V * .88 + r * .07, r): q = Ve((v * 3.4 + seed * 3.7).tolist()); vd, _ = nz.voronoi(q); out.append(v + d * .06 * (min(vd[1] - vd[0], .5) * 2 - .6) + np.array(nz.noise_vector(q * 1.6)) * .02)
    V = np.array(out) * s; return Piece(V, oriented(V, T))
_FLAPS = {}
def flap(i):
    """One of forty scraps, cut once and used many times."""
    if i not in _FLAPS: g = np.random.default_rng(900 + i); _FLAPS[i] = torn(g.uniform(.26, .56), g.uniform(.18, .46), g.uniform(.25, 1.5), 500 + i * 7, g.uniform(.14, .30), .007, g.random() < .22, 26, 2)
    return _FLAPS[i]
def scrap_cube(f, s, seed, at=(0, 0, 0), rot=(0, 0, 0), mats=('steel', 'steel', 'gun', 'pale', 'foil', 'steel')):
    """A pressed cube: torn sheet folded into every face, then flattened by the platens."""
    g = np.random.default_rng(seed); q = f.sub(at, rot); q.add(cube(s * .95, seed), 'dark', wear=.4); lim = s * .515
    for ax, k in ((Z, 4), (X, 3), (-X, 3), (Y, 2)):
        R0 = look(ax) @ rotm(-90, 0, 0)
        for i in range(k):
            for j in range(k):
                R = R0 @ rotm(g.uniform(-26, 26), g.uniform(-26, 26), g.uniform(0, 360)); o = R0 @ np.array([((i + .5) / k - .5) * .92 + g.uniform(-.08, .08), ((j + .5) / k - .5) * .92 + g.uniform(-.08, .08), g.uniform(.46, .53)]) * s; pc = flap(int(g.integers(40))).moved(o, R, s * g.uniform(.85, 1.15)); V = np.clip(pc.V, -lim * g.uniform(.97, 1.03), lim * g.uniform(.97, 1.03)); q.add(Piece(V, pc.T, None, np.clip(pc.W * .8 + .1, 0, 1)), mats[int(g.integers(len(mats)))])
def flank(f, x, sg, y0, y1, z0, z1, mat='graphite', amber=.4, lines=True):
    """Dress the side of a column that faces someone walking towards it: covers, a vent, a pipe, fasteners."""
    w, h, zc = z1 - z0, y1 - y0, (z0 + z1) / 2; R = rotm(0, 90 * sg, 0); alt = 'pale' if mat != 'pale' else 'graphite'
    if h > 1.6:
        f.panel(w * .74, h * .34, (x, y0 + h * .24, zc), R=R, mat=mat, t=.016, inset=.04 if w > .4 else 0, amber=0); f.panel(w * .74, h * .26, (x, y0 + h * .60, zc), R=R, mat=alt, t=.014, amber=amber, inset=.04 if w > .5 else 0); f.vent(w * .58, h * .09, (x, y0 + h * .84, zc), R=R, n=3)
    else: f.panel(w * .74, h * .62, (x, y0 + h * .5, zc), R=R, mat=mat, t=.016, amber=amber, inset=.04 if w > .4 else 0)
    f.bolts([(x, y, z) for y in (y0 + .05, y0 + h * .43, y1 - .05) for z in (z0 + .04, z1 - .04)], (sg, 0, 0), r=.012)
    if lines and w > .3: f.pipe([(x + sg * .02, y0 + h * .02, z0 + w * .06), (x + sg * .02, y1 - h * .02, z0 + w * .06)], .013, 'brass', clamps=3, ends=False)

# ---------------------------------------------------------------- lofts and room helpers
def loft(loops, inward=False, W=None):
    """Skin over a run of closed 3D loops with the same number of points."""
    V = np.vstack(loops); n = len(loops[0]); T = oriented(V, _quads(len(loops), n)); T = T[:, ::-1] if inward else T; return Piece(V, T, None, None if W is None else np.repeat(np.asarray(W, float), n))
def flip(p): return Piece(p.V, p.T[:, ::-1], -p.N, p.W, p.U)
def ik(S, T, L1, L2, up=True):
    """Two-link reach. Returns yaw, a1, a2 in degrees: links run along their own +y, tilted about x towards +z of the yawed frame."""
    d = np.asarray(T, float) - S; h, v = math.hypot(d[0], d[2]), d[1]; D = min(math.hypot(h, v), L1 + L2 - 1e-4); f = math.atan2(h, v); b = math.acos(np.clip((L1 * L1 + D * D - L2 * L2) / (2 * L1 * D), -1, 1)); c = math.acos(np.clip((D * D - L1 * L1 - L2 * L2) / (2 * L1 * L2), -1, 1)); s = 1 if up else -1
    return math.degrees(math.atan2(d[0], d[2])), math.degrees(f - b * s), math.degrees(c * s)

def chunk(m, step=4.4, long=5.0, zones=()):
    """Cut the still part of a stop into slices, so far slices drop detail, unseen ones are skipped and each lamp only shades what it reaches.
    zones: (name, test on a centre point) for places that should keep to themselves. Call just before m.save()."""
    b = m.parts['body']; keep = {}
    for mat, lst in b.by.items():
        for q, r, w in lst:
            lo, hi = q.V.min(0), q.V.max(0); c = (lo + hi) / 2; name = next((n for n, t in zones if t(c)), 'body'); sl = 'long' if (hi - lo).max() > long else f'{int((c[2] + 1000) // step - 1000 // step):02d}'
            if name + '_' + sl not in m.parts: m.parts[f'{name}_{sl}'] = Part()
            m.parts[f'{name}_{sl}'].by.setdefault(mat, []).append((q, r, w))
    b.by = {}; return m

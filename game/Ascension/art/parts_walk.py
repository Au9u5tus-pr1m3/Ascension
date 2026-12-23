"""
Walkways through the Stacks, after Praj's picture of Noah on the stairs: treads with a raised grid, fat worn handrails with joints,
flat posts, lamp blocks on the edge of the deck and in the risers, box girders, and trusses that deepen where they meet their support.
Work in a frame W (parts_spine.Frame): x to the side, y up, z along the walk. Dressed in the game by Stacks.Hazed.
"""
from parts_stacks import *
from parts_stacks import _head

class Walk(Mod):
    """A stop in the open. As it is saved, the light of its own lamps is baked into the surfaces, for when it is seen from far away with the real lamps off."""
    def __init__(s, *a, **k): super().__init__(*a, **k); s.dots = []; s.either = None
    def _bake(s, parts, rays=28, dist=.75):
        """A model that is used in two places can have ends made twice: either = (names used in the one, names used in the other). Each is shaded without the other in its way."""
        if not s.either: return s._shade(parts, rays)
        A, B = s.either; s._shade({n: v for n, v in parts.items() if n not in B}, rays, 'a'); had = {n: parts[n][3].copy() for n in parts if n not in B}; s._shade({n: v for n, v in parts.items() if n not in A}, rays, 'b')
        for n, c in had.items(): parts[n][3][:] = c
    def _shade(s, parts, rays, way=''):
        super()._bake(parts, rays, .9); V, N, T, o = [], [], [], 0; todo = [n for n in parts if not n.endswith('-colonly') and not n.startswith('glow_')]
        lamps = [(np.array(k['pos']), rotm(*k['rot']) @ np.array([0, -.42, -.9]), .055 * k['props'].get('energy', 1)) for k in s.marks if k['name'].startswith('lamp_')] + [d[:3] for d in s.dots if len(d) < 4 or d[3] == way]
        for n in todo:
            for m, t in parts[n][5]:
                if not m.startswith(('glass', 'glow')): T.append(parts[n][0][t])
            parts[n][3][:, 3] = 0
        if not lamps or not T: return
        from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
        sc = rs.EmbreeScene(); TriangleMesh(sc, np.concatenate(T).astype(np.float32))
        for n in todo:
            v, nn = parts[n][0], parts[n][2]; e = np.zeros(len(v), np.float32)
            for p, d, pw in lamps:
                to = p - v; L = np.linalg.norm(to, axis=1) + 1e-6; k = np.flatnonzero(L < 5.5)
                if not len(k): continue
                u = to[k] / L[k, None]; f = np.maximum(0, (u * nn[k]).sum(1)) * np.clip((-(u @ unit(d)) + .35) / 1.35, 0, 1) ** 1.3 / (L[k] ** 2 + .03) * pw; j = f > 2e-4
                if j.any(): i = k[j]; t = sc.run((v[i] + nn[i] * .012).astype(np.float32), u[j].astype(np.float32), query='DISTANCE', dists=np.full(j.sum(), 9, np.float32)); e[i] += f[j] * (t > L[i] - .06)
            parts[n][3][:, 3] = np.sqrt(np.clip(e, 0, 1))
def heading(a, b):
    """Frame whose z runs from a to b on the level, standing at a. x is to starboard of the bow... to the left of someone who walks from a to b."""
    a, b = np.asarray(a, float), np.asarray(b, float); return math.degrees(math.atan2(b[0] - a[0], b[2] - a[2]))
def tread(w, l, t=.036, b=.006, cut=1): return subdivide(rbox(w, t, l, b, 1), cut)

def _p(W, q): q = np.asarray(q, float); return W.p(q) if callable(W.p) else np.asarray(W.p, float) + W.R @ q          # a point, in either kind of frame
def _d(W, v): return W.R @ np.asarray(v, float)
# ---------------------------------------------------------------- floor
def girder(W, sd, L, w, z0=0.0, rows=1.2, kick=True):
    """The box girder along one side of a deck, in lengths with cover plates at the joints."""
    n = max(1, round(L / rows)); s = L / n; X = sd * (w / 2 + .065)
    for i in range(n):
        W.add(rbox(.12, .31, s - .012, .014, 2), 'graphite', (X, -.135, z0 + (i + .5) * s)); W.add(rbox(.145, .335, .11, .010, 1), 'dark', (X, -.135, z0 + i * s)); W.add(rbox(.05, .012, s - .03, .003, 1), 'gun', (X, .024, z0 + (i + .5) * s))
        [W.add(_head(.014), 'steel', (X + sd * .073, y, z0 + i * s + d), R=look((sd, 0, 0))) for y in (-.04, -.23) for d in (-.03, .03)]
        if kick: W.add(rbox(.010, .085, s - .03, .003, 1), 'gun', (sd * (w / 2 - .004), .046, z0 + (i + .5) * s))
def deck(W, L, w, z0=0.0, edge=True, rows=1.2, under=True, hatch=True):
    """Level floor from z0 to z0 + L, w wide between the girders. Its surface is y = 0."""
    m, g = W.m, W.m.rng; n = max(1, round(L / rows)); s = L / n; cols = 2 if w > 1.3 else 1
    for i in range(n):
        for c in range(cols):
            x = ((c + .5) / cols - .5) * w; plain = hatch and g.random() < .10; W.add(tread(w / cols - .012, s - .012, cut=2 if plain else 1), 'deck' if plain else 'deck_rib', (x, -.018, z0 + (i + .5) * s))
            [W.add(_head(.011), 'steel', (x + a * (w / cols / 2 - .05), -.002, z0 + (i + .5) * s + b * (s / 2 - .05))) for a in (-1, 1) for b in (-1, 1)]
            if plain: zg = z0 + (i + .5 + .375) * s; [W.add(tube([(x + a * .06, .0, zg), (x + a * .06, .012, zg), (x + a * .06 + .10, .012, zg), (x + a * .06 + .10, 0, zg)], .006, 7, .01), 'steel') for a in (-1.6, .6)]          # grips near the edge, clear of the plate's own points: right over one they would darken the whole plate
        if under: W.add(rbox(w + .06, .15, .09, .012, 1), 'graphite', (0, -.125, z0 + i * s + .05)); [W.add(rbox(.07, .12, s, .010, 1), 'dark', (x, -.10, z0 + (i + .5) * s)) for x in (-w * .22, w * .22)]
    if edge: [girder(W, sd, L, w, z0, rows) for sd in (-1, 1)]
def block_lamp(W, at, yaw, w=.21, h=.062, energy=.9):
    """The lamp of his picture: a small block of light in a dark socket. Faces its own -z, like Mod.lamp, and carries a real lamp in the game."""
    W.m.lamp(_p(W, at), math.degrees(math.atan2(W.R[0, 2], W.R[2, 2])) + yaw, None, energy, w, h)
def glowblock(W, at, yaw, w=.21, h=.062, power=.045):
    """The same block of light without a real lamp behind it: its light is baked into what stands round it. Faces its own -z."""
    r = rotm(0, yaw, 0); W.add(plate(w + .055, h + .05, .05, .014, .006), 'graphite', np.asarray(at, float) + r @ [0, 0, .020], R=r); W.add(rbox(w + .02, .010, .030, .003, 1), 'gun', np.asarray(at, float) + r @ [0, h / 2 + .012, -.012], R=r); W.add(quad(w, h), 'glow_lamp', np.asarray(at, float) + r @ [0, 0, -.0065], R=r @ rotm(0, 180, 0)); [W.add(rbox(.005, h, .005, .0015, 1), 'dark', np.asarray(at, float) + r @ [x * w / 6, 0, -.009], R=r) for x in (-1, 1)]
    W.m.dots.append((_p(W, np.asarray(at, float) + r @ np.array([0, 0, -.03])), _d(W, r @ np.array([0, -.42, -.9])), power))
def brick(W, at, yaw=0, w=.23, h=.070, d=.075, power=.050):
    """The lamp on the edge of a deck in his picture: a block of light in an iron frame, lit on all sides. yaw: which way its long side faces."""
    F_ = Frame(W.m, _p(W, at), R=W.R @ rotm(0, yaw, 0)); F_.add(rbox(w + .05, .022, d + .05, .006, 1), 'graphite', (0, .011, 0)); F_.add(rbox(w + .035, .014, d + .035, .005, 1), 'graphite', (0, h + .030, 0)); F_.add(block(w, h, d), 'glow_lamp', (0, .022 + h / 2, 0))
    for x in (-w / 2, -w / 6, w / 6, w / 2): [F_.add(rbox(.009, h + .01, .009, .002, 1), 'graphite', (x, .022 + h / 2, z)) for z in (-d / 2, d / 2)]
    for sd in (-1, 1): F_.add(_head(.008), 'steel', (sd * (w / 2 + .012), .022, 0))
    for v in ((0, .15, 1), (0, .15, -1), (1, .15, 0), (-1, .15, 0)): W.m.dots.append((F_.p(np.array([0, .03 + h / 2, 0]) + np.array(v) * [w / 2 + .02, 0, d / 2 + .02]), F_.d(np.array(v, float)), power * (.5 if abs(v[2]) else .25)))
def ember(W, at, yaw=0, w=.13, h=.045, power=.012, R=None):
    """A small light that only glows."""
    r = rotm(0, yaw, 0) if R is None else R; W.add(rbox(w + .035, h + .03, .034, .007, 1), 'graphite', at, R=r); q = np.asarray(at, float) + r @ [0, 0, .0185]; W.add(quad(w, h), 'glow_amber', q, R=r); W.m.dots.append((_p(W, q), _d(W, r @ np.array([0, -.3, 1.])), power))

# ---------------------------------------------------------------- rails
def handrail(W, P, r=.043, step=.62, mat='brass'):
    """A fat round rail through the points, with a joint ring every step or so."""
    P = [np.asarray(p, float) for p in P]; Q, _ = fillet(P, .16, 6) if len(P) > 2 else (np.array(P), 0); W.add(sweep(circle(r, 16), Q), mat); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]); n = max(2, int(L[-1] / step))
    for i in range(n + 1):
        s = np.clip(i / n * L[-1], .02, L[-1] - .02); k = int(np.clip(np.searchsorted(L, s) - 1, 0, len(Q) - 2)); d = unit(Q[k + 1] - Q[k]); W.add(spin([(r * .98, -.015), (r + .0065, -.012), (r + .0065, .012), (r * .98, .015)], 16, 0), 'gun', Q[k] + d * (s - L[k]), R=look(d))
    for p, q in ((Q[0], Q[1]), (Q[-1], Q[-2])): W.add(lathe([(r + .006, .02), (r + .006, -.004), (r * .7, -.018), (0, -.022)][::-1], 16, .003), 'gun', p, R=look(q - p))
def stanchion(W, at, H=1.04, out=1, yaw=0, foot=True, r=.043, mids=(), rise=0.0):
    """One post: a flat bar bolted to the girder, and a saddle that holds the rail. rise: how steeply the rail climbs along the post's own z."""
    F_ = Frame(W.m, W.p(at), R=W.R @ rotm(0, yaw, 0)); lean = look(unit((0, rise, 1.))); top = H - .064 - .040 * abs(rise)          # as high as it can go without coming through a sloping rail
    F_.add(rbox(.060, top + .10, .078, .010, 2), 'graphite', (0, (top - .10) / 2, 0)); F_.add(rbox(.076, .24, .094, .008, 1), 'dark', (0, .02, 0))
    F_.add(spin([(r, -.036), (r + .010, -.032), (r + .010, .032), (r, .036)], 18, .003), 'graphite', (0, H, 0), R=lean); F_.add(rbox(.044, H - top + .004, .056, .006, 1), 'graphite', (0, (H - .022 + top - .026) / 2, 0))
    [F_.add(_head(.011), 'steel', (s * .038, y, 0), R=look((s, 0, 0))) for s in (-1, 1) for y in (-.03, .075)]
def railing(W, P, H=1.04, step=1.2, mids=(.66, .33), lamps=0, start=True, end=True, toe=False, mat='brass', post0=.0, inner=-1):
    """Posts and rails along points at floor level (slopes allowed). inner = -1 if the walk lies on the -x side, for the lamps."""
    P = [np.asarray(p, float) for p in P]; seg = [np.linalg.norm(b - a) for a, b in zip(P, P[1:])]; up = np.array([0, 1., 0])
    ext = [p + up * H for p in P]; handrail(W, ext, mat=mat)
    for h in mids: W.add(tube([p + up * h for p in P], .019, 10, .10, 4), 'gun')
    for i, (a, b, l) in enumerate(zip(P, P[1:], seg)):
        n = max(1, round(l / step)); d = (b - a) / l; yaw = math.degrees(math.atan2(d[0], d[2])); lv = math.hypot(d[0], d[2]); ks = [k for k in range(n + 1) if not (k == 0 and (i > 0 or not start)) and not (k == n and i == len(seg) - 1 and not end)]
        for k in ks: q = a + d * (l * k / n if 0 < k < n else (.05 if k == 0 else l - .05)); stanchion(W, q, H, yaw=yaw, rise=d[1] / max(lv, .05))
        for h in mids:
            for k in ks: q = a + d * np.clip(l * k / n, .05, l - .05); W.add(spin([(.019, -.052), (.029, -.047), (.029, .047), (.019, .052)], 10, 0), 'gun', q + up * h, R=look(d))
def guard_wall(m, P, h=1.7, name='walls-colonly'):
    """What keeps him from falling: an unseen wall along points in the stop's own space."""
    V, T = [], []
    for a, b in zip(P, P[1:]): o = len(V); a, b = np.asarray(a, float), np.asarray(b, float); V += [a - [0, .3, 0], b - [0, .3, 0], b + [0, h, 0], a + [0, h, 0]]; T += [(o, o + 1, o + 2), (o, o + 2, o + 3), (o, o + 2, o + 1), (o, o + 3, o + 2)]
    m.parts.setdefault(name, Part()).by.setdefault('black', []).append((Piece(V, T), 0, 0))
def floor_solid(m, P, name='walls-colonly'):
    """A flat or sloping piece of floor to stand on, given by its corners in order."""
    P = np.asarray(P, float); T = [(0, i, i + 1) for i in range(1, len(P) - 1)]; m.parts.setdefault(name, Part()).by.setdefault('black', []).append((Piece(P, T + [t[::-1] for t in T]), 0, 0))

# ---------------------------------------------------------------- what carries it
def truss(W, L, w, z0=0.0, deep=(2.1, 1.0, 2.1), bay=1.25, y=-.30, ends=True):
    """Two lattice girders under a deck, deeper at the supports, tied across below."""
    n = max(2, round(L / bay)); n += n % 2; s = L / n; f = lambda t: float(np.interp(abs(t - .5) * 2, [0, .45, 1], [deep[1], deep[1] * 1.08, deep[0] if t < .5 else deep[2]])); D = [f(i / n) for i in range(n + 1)]
    for sd in (-1, 1):
        x = sd * (w / 2 + .03); X = lambda i, low: np.array([x * (.94 if low else 1), y - (D[i] if low else 0), z0 + i * s])
        for i in range(n):
            W.add(strut(X(i, 1), X(i + 1, 1), .10, .13, bev=.014), 'graphite'); a, b = (X(i, 0), X(i + 1, 1)) if (i < n / 2) == (i % 2 == 0) or i % 2 == 0 else (X(i, 1), X(i + 1, 0)); W.add(strut(a, b, .06, .10, bev=.010), 'graphite'); W.add(strut(a, b, .085, .028, bev=.004), 'dark')
        for i in range(n + 1):
            if 0 < i < n or ends: W.add(strut(X(i, 0) + [0, .02, 0], X(i, 1), .055, .085, (0, 0, 1), .009), 'dark')
            for low in (0, 1): c = X(i, low); W.add(plate(.30, .24, .018, .05, .004, 1), 'gun', c + [sd * .058, .06 if low else -.09, 0], rot=(0, 90 * sd, 0)); [W.add(_head(.013), 'steel', c + [sd * .068, (.06 if low else -.09) + b, a], R=look((sd, 0, 0))) for a in (-.09, .09) for b in (-.05, .05)]
    for i in range(n + 1): zc = z0 + i * s; yy = y - D[i]; W.add(rod((-w / 2 * .94, yy, zc), (w / 2 * .94, yy, zc), .035, 8), 'dark'); (W.add(rod((-w / 2 * .94, yy, zc), (w / 2 * .94, y - D[i + 1], zc + s), .018, 6), 'gun') if i < n else None)
def runs(W, L, w, z0=0.0, y=-.30, rows=1.2, ext=(0, 0), boxes=False):
    """Pipes and cables on trays slung under a deck of the same length; the hangers are let into the deck's own cross beams. ext: how far the pipes go on beyond each end. boxes: they end in a box under the deck."""
    n = max(1, round(L / rows)); s = L / n; bed = y - .1865; Lp = L + sum(ext)
    for x, r, mt in ((-.42, .055, 'copper'), (-.28, .032, 'gun'), (.10, .075, 'dark'), (.30, .028, 'copper'), (.44, .040, 'graphite')): W.add(pole(r, Lp, 11, max(2, int(Lp / 1.5))), mt, (x * w / 2 * 1.5, bed + r, z0 - ext[0]), R=look((0, 0, 1)))
    for i in [i for i in range(n) if i % 2 == 0 or i == n - 1]: z = z0 + i * s + .05; W.add(rbox(w * .86, .035, .05, .006, 1), 'gun', (0, y - .20, z)); [W.add(rod((x, y - .21, z), (x, -.10, z), .009, 6), 'steel') for x in (-w * .40, w * .40)]
    for z, sd in ((z0, -1), (z0 + L, 1)) if boxes else (): W.add(rbox(w * .94, .52, .32, .016, 2), 'graphite', (0, -.30, z)); [W.add(rbox(w * .27, .36, .02, .006, 1), 'dark', (x * w * .305, -.31, z + sd * .165)) for x in (-1, 0, 1)]; [W.add(_head(.014), 'steel', (x * w * .44, y_, z + sd * .162), R=look((0, 0, sd))) for x in (-1, 1) for y_ in (-.50, -.10)]
# ---------------------------------------------------------------- steps
def steps(W, n, rise=1 / 6, run=.30, w=2.1, lamps=2, side=-1, first=1, real=()):
    """A flight going down along +z from the edge of a floor at z = 0, y = 0. side = -1 puts the lamps on the left of someone climbing; those in 'real' are real lamps, the others only glow. Returns the foot (y, z)."""
    m = W.m; g = m.rng; Lz = n * run - run; yb = -n * rise
    for i in range(n - 1):                                  # treads
        y, z = -(i + 1) * rise, i * run; W.add(tread(w - .012, run + .022, .034, .006), 'deck_rib', (0, y - .017, z + run / 2)); W.add(rbox(w - .02, .030, .034, .007, 1), 'gun', (0, y - .012, z + run - .004)); [W.add(_head(.009), 'steel', (x * w / 2 * .93, y, z + run - .06)) for x in (-1, -.34, .34, 1)]
    for i in range(n):                                      # risers, closed
        y, z = -i * rise, i * run - .012; W.add(subdivide(rbox(w - .006, rise - .022, .014, .003, 1), 1), 'deck_rib', (0, y - rise / 2 - .017, z))
        if (i + first) % lamps == 0: (block_lamp if i in real else glowblock)(W, (side * (w / 2 - .20), y - rise / 2 - .010, z + .034), 180, .20, .062)
    a = np.array([0, .02, -.02]); b = np.array([0, yb + .02, Lz + .02]); d = unit(b - a); ang = math.degrees(math.atan2(-(b - a)[1], (b - a)[2]))
    for sd in (-1, 1):                                      # strings and skirts
        x = sd * (w / 2 + .055); L = np.linalg.norm(b - a) + .1; c = (a + b) / 2 + [x, -.17, 0]; W.add(rbox(.10, .40, L, .014, 2), 'graphite', c, rot=(ang, 0, 0)); W.add(rbox(.035, .20, L, .008, 1), 'dark', c + [-sd * .045, .24, 0], rot=(ang, 0, 0)); W.add(rbox(.125, .03, L, .006, 1), 'gun', c + rotm(ang, 0, 0) @ [0, .205, 0], rot=(ang, 0, 0))
        [W.add(_head(.016), 'steel', c + rotm(ang, 0, 0) @ np.array([sd * .052, .1 * q, t * L]), R=look((sd, 0, 0))) for t in np.linspace(-.46, .46, max(3, int(L / .7))) for q in (-1, 1)]
    for i in range(0, n, 3): W.add(rbox(w + .05, .10, .06, .010, 1), 'dark', (0, -(i + 1) * rise - .13, i * run + .12))
    return yb, Lz
def step_solids(m, W, n, rise=1 / 6, run=.30, w=2.1):
    """For the capsule a plain ramp; for his feet the real steps, in a body of their own called 'footing'."""
    p = lambda x, y, z: W.p((x, y, z)); yb, Lz = -n * rise, (n - 1) * run; h = w / 2 + .02; floor_solid(m, [p(-h, 0, -.05), p(h, 0, -.05), p(h, 0, 0), p(-h, 0, 0)]); floor_solid(m, [p(-h, 0, 0), p(h, 0, 0), p(h, yb, n * run), p(-h, yb, n * run)])
    for i in range(n - 1): y, z = -(i + 1) * rise, i * run; floor_solid(m, [p(-h, y, z), p(h, y, z), p(h, y, z + run), p(-h, y, z + run)], 'footing-colonly')

# ---------------------------------------------------------------- floors of any outline
def clip(P, a, b):
    """Cut a convex outline (x, z) by the line through a and b, keeping its left side."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; f = lambda p: d[0] * (p[1] - a[1]) - d[1] * (p[0] - a[0]); Q = []
    for p, q in zip(P, P[1:] + P[:1]):
        fp, fq = f(p), f(q)
        if fp >= 0: Q.append(p)
        if fp * fq < 0: t = fp / (fp - fq); Q.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return Q
def polyfloor(m, P, y=0.0, yaw=0.0, cell=1.2, mat='deck_rib', skip=None):
    """Plates with seams that fill a convex outline of (x, z) points. yaw turns the seams."""
    P = [tuple(p) for p in P]; ar = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(P, P[1:] + P[:1])); P = P if ar > 0 else P[::-1]; c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)); X, Z_ = np.array([c, -s]), np.array([s, c]); o = np.mean(P, 0); R_ = max(np.linalg.norm(np.array(p) - o) for p in P); k = int(R_ / cell) + 2
    for i in range(-k, k):
        for j in range(-k, k):
            q = [tuple(o + X * (i + a) * cell + Z_ * (j + b) * cell) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))]; q = q if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1])) > 0 else q[::-1]
            for a, b in zip(P, P[1:] + P[:1]): q = clip(q, a, b) if len(q) > 2 else []
            q = [p for n, p in enumerate(q) if np.linalg.norm(np.subtract(p, q[n - 1])) > .02]
            if len(q) < 3: continue
            A = abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1]))) / 2
            if A < .02: continue
            cc = np.mean(q, 0); q = [tuple(cc + (np.array(p) - cc) * (1 - .007 / max(.06, np.linalg.norm(np.array(p) - cc)))) for p in q]; pl = [(p[0], -p[1]) for p in q]; pl = pl if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pl, pl[1:] + pl[:1])) > 0 else pl[::-1]; pc = prism(pl, .036, .005, 1); m.add(subdivide(pc, 2 if A > .5 else 1), mat, (0, y - .018, 0), rot=(-90, 0, 0))
def edge_run(m, P, y=0.0, inner=-1, kick=True, width=0.0):
    """Box girders along a line of (x, z) points. inner = the side (-1 left, +1 right of the way it runs) where the floor lies."""
    for a, b in zip(P, P[1:]):
        L = np.linalg.norm(np.subtract(b, a)); W = Frame(m, (a[0], y, a[1]), math.degrees(math.atan2(b[0] - a[0], b[1] - a[1]))); n = max(1, round(L / 1.2)); s = L / n
        for i in range(n):
            W.add(rbox(.12, .31, s - .012, .014, 2), 'graphite', (0, -.135, (i + .5) * s)); W.add(rbox(.05, .012, s - .03, .003, 1), 'gun', (0, .024, (i + .5) * s)); W.add(rbox(.145, .335, .11, .010, 1), 'dark', (0, -.135, i * s))
            for sd in (-1, 1): [W.add(_head(.014), 'steel', (sd * .073, yy, i * s + d), R=look((sd, 0, 0))) for yy in (-.04, -.23) for d in (-.03, .03)]
            if kick: W.add(rbox(.010, .085, s - .03, .003, 1), 'gun', (inner * -.062, .046, (i + .5) * s))
def slab_solid(m, P, y=0.0): floor_solid(m, [(x, y, z) for x, z in P])
# ---------------------------------------------------------------- the thickness of the hull
def flare(m, a0, a1, b0, b1, nu, nv, mats=('hull', 'hull', 'graphite', 'hull_pale'), p=(.5, .2, .2, .1), mid=(0, 1.4, 7)):
    """Plates over the slanting face a0-a1 (near the glass) to b0-b1 (at the skin). mid: a point inside, which they face."""
    a0, a1, b0, b1 = (np.asarray(v, float) for v in (a0, a1, b0, b1)); g = m.rng; mid = np.asarray(mid, float)
    for i in range(nu):
        for j in range(nv):
            u0, u1, v0, v1 = i / nu, (i + 1) / nu, j / nv, (j + 1) / nv; q = lambda u, v: (a0 + (a1 - a0) * u) * (1 - v) + (b0 + (b1 - b0) * u) * v; V = [q(u0, v0), q(u1, v0), q(u1, v1), q(u0, v1)]; c = np.mean(V, 0); n = unit(np.cross(V[1] - V[0], V[3] - V[0])); n = n if n @ (mid - c) > 0 else -n; x = unit(V[1] - V[0]); y = np.cross(n, x); R_ = np.column_stack([x, y, n]); O = [((v - c) @ x, (v - c) @ y) for v in V]; O = O if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(O, O[1:] + O[:1])) > 0 else O[::-1]; O = [tuple(np.array(o) * (1 - .03 / max(.3, np.linalg.norm(o)))) for o in O]; off = g.uniform(-.035, .035); m.add(prism(O, .25, .025, 2), g.choice(mats, p=p), c + n * off, R=R_)
            if g.random() < .35: [m.add(_head(.03), 'steel', c + n * (off + .126) + (x * o[0] + y * o[1]) * .80, R=look(n)) for o in O]
            if g.random() < .16: m.vent(.7, .4, c + n * (off + .126), R=R_, n=6)
    ov = [a0, a1, b1, b0]; k = np.cross(a1 - a0, b0 - a0); k = unit(k) * (1 if k @ (mid - a0) > 0 else -1); m.add(Piece([v - k * .078 for v in ov] * 2, [(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6)], [k] * 4 + [-k] * 4), 'dark')

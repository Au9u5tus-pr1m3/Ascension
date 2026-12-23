"""
Pieces shared by the five stops of the spine: mind archive, switchgear, fibre arch, magnetic spine, reactor shield.
    F = Frame(m, at, yaw)      # work as if standing in front of a wall: x right, y up, z towards you
"""
import kit; from kit import *; from dress import *; from parts_shell import hull, tidy, burn, kept, plating
X, Y, Z = np.eye(3)

@lru_cache(None)
def _lite(r, h): return lathe([(r, 0), (r, h * .7), (r * .86, h), (r * .52, h), (r * .50, h * .45), (0, h * .45)], 10, 0)
def bolt(r=.012, h=.008, kind='socket'): return _lite(round(r, 4), round(h, 4))
kit.bolt = bolt   # these stops hold thousands of fasteners: same outline as the kit's, a third of the triangles

def turn(ax, deg):
    """Rotation matrix about any axis."""
    x, y, z = unit(ax); a = math.radians(deg); c, s, k = math.cos(a), math.sin(a), 1 - math.cos(a)
    return np.array([[c + x * x * k, x * y * k - z * s, x * z * k + y * s], [y * x * k + z * s, c + y * y * k, y * z * k - x * s], [z * x * k - y * s, z * y * k + x * s, c + z * z * k]])

class Frame:
    """A local place to build in. Everything is given in its own x, y, z."""
    def __init__(s, m, at=(0, 0, 0), yaw=0, R=None): s.m, s.o, s.R = m, np.asarray(at, float), rotm(0, yaw, 0) if R is None else R
    def p(s, q): return s.o + s.R @ np.asarray(q, float)
    def ps(s, Q): return [s.p(q) for q in Q]
    def d(s, v): return s.R @ np.asarray(v, float)
    def _r(s, rot, R): return s.R @ (rotm(*rot) if rot is not None else np.eye(3) if R is None else R)
    def add(s, piece, mat, at=(0, 0, 0), rot=None, R=None, **k): return s.m.add(piece, mat, s.p(at), R=s._r(rot, R), **k)
    def pipe(s, path, r=.03, mat='steel', **k): s.m.pipe(s.ps(path), r, mat, **k)
    def piston(s, a, b, r=.06, **k): s.m.piston(s.p(a), s.p(b), r, **k)
    def panel(s, w, h, at, rot=None, R=None, **k): s.m.panel(w, h, s.p(at), R=s._r(rot, R), **k)
    def vent(s, w, h, at, rot=None, R=None, **k): s.m.vent(w, h, s.p(at), R=s._r(rot, R), **k)
    def bolts(s, pts, n=(0, 0, 1), r=.012, h=.008, **k): s.m.bolts(s.ps(pts), s.d(n), r, h, **k)
    def socks(s, pts, n=(0, 0, 1), r=.016, **k): [sock(s.m, s.p(q), s.d(n), r, **k) for q in pts]
    def flange(s, at, d, r, **k): s.m.flange(s.p(at), s.d(d), r, **k)
    def part(s, name, pivot=(0, 0, 0), rot=None, parent=None):
        """A moving part whose own axes match this frame."""
        if name not in s.m.parts: pt = Part(s.p(pivot), (0, 0, 0), parent); pt.R = s._r(rot, None); s.m.parts[name] = pt
        s.m.cur = name; return s
    def body(s): s.m.cur = 'body'; return s
    def mark(s, name, at, rot=(0, 0, 0), **k): s.m.mark(name, s.p(at), euler(s._r(rot, None)), **k)
    def aim(s, name, at, to, **k): aim(s.m, name, s.p(at), s.p(to), **k)

def aim(m, name, at, to, **k):
    d = unit(np.asarray(to, float) - np.asarray(at, float)); m.mark(name, at, (math.degrees(math.asin(d[1])), math.degrees(math.atan2(-d[0], -d[2])), 0), **k)

# ---------------------------------------------------------------- small pieces
@lru_cache(None)
def slab(w, h, d, b=.003, ends=True):
    """A block only ever seen from the front (+z, at z = 0): face, four worn bevels, sides. 18 triangles, or 14 without its short ends."""
    x, y = w / 2, h / 2; V, N, W, T = [], [], [], []
    def quad(p, n, k): o = len(V); V.extend(p); N.extend(n); W.extend([k] * 4); T.extend([[o, o + 1, o + 2], [o, o + 2, o + 3]])
    c = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; F = [(i * (x - b), j * (y - b), 0) for i, j in c]; O = [(i * x, j * y, -b) for i, j in c]; B = [(i * x, j * y, -d) for i, j in c]; z = (0, 0, 1); quad(F, [z] * 4, 0)
    for i, n in enumerate([(0, -1, 0), (1, 0, 0), (0, 1, 0), (-1, 0, 0)]):
        j = (i + 1) % 4; quad([O[i], O[j], F[j], F[i]], [n, n, z, z], 1)
        if ends or i % 2 == 0: quad([B[i], B[j], O[j], O[i]], [n] * 4, 0)
    return Piece(V, T, N, W)
@lru_cache(None)
def dot(w, h): return Piece([(-w / 2, -h / 2, 0), (w / 2, -h / 2, 0), (w / 2, h / 2, 0), (-w / 2, h / 2, 0)], [[0, 1, 2], [0, 2, 3]], [(0, 0, 1)] * 4)
@lru_cache(None)
def _head(r): return lathe([(r, 0), (r, r * .60), (r * .95, r * .70), (r * .84, r * .78), (r * .58, r * .78), (r * .54, r * .28), (0, r * .28)], 14, 0)
@lru_cache(None)
def _wash(r): return lathe([(r * 1.6, 0), (r * 1.6, r * .14), (r * 1.46, r * .26), (r * .8, r * .26)], 18, 0)
@lru_cache(None)
def _hex(r): return lathe([(0, 0), (r, 0), (r, r * 1.1), (r * .88, r * 1.25), (0, r * 1.25)], 6, r * .06, n=1)
def sock(m, at, n, r=.016, mat='gun', washer='brass', part=None):
    """A big socket screw on a brass washer."""
    R = look(n) @ rotm(0, m.rng.uniform(0, 60), 0)
    if washer: m.add(_wash(r), washer, at, R=R, part=part)
    m.add(_head(r), mat, np.asarray(at, float) + unit(n) * r * (.24 if washer else 0), R=R, part=part)
def nut(m, at, n, r=.016, mat='steel', washer='brass', part=None):
    R = look(n) @ rotm(0, m.rng.uniform(0, 60), 0)
    if washer: m.add(_wash(r), washer, at, R=R, part=part)
    m.add(_hex(r), mat, np.asarray(at, float) + unit(n) * r * .24, R=R, part=part); m.add(lathe([(0, 0), (r * .5, 0), (r * .5, r * .5), (r * .38, r * .62), (0, r * .62)], 12, r * .05), 'gun', np.asarray(at, float) + unit(n) * r * 1.45, R=R, part=part)
def scale_uv(p, u=1., v=1.): return Piece(p.V, p.T, p.N, p.W, p.U * np.array([u, v], np.float32))
@lru_cache(None)
def shed(r, h, n):
    """A stacked white insulator, standing along +Y."""
    P = [(0, 0), (r * .60, 0)]; k = h / n
    for i in range(n): y = i * k; P += [(r * .60, y + k * .14), (r * .96, y + k * .30), (r, y + k * .46), (r * .94, y + k * .60), (r * .60, y + k * .74)]
    return lathe(P + [(r * .60, h), (0, h)], 28, r * .07, n=1)
def insulator(F, at, d=(0, 1, 0), r=.07, h=.26, n=4, base='gun', cap='brass'):
    """Insulator with its metal foot and cap. Returns the point at its top."""
    at = np.asarray(at, float); d = unit(d); R = look(d); F.add(lathe([(0, 0), (r * 1.12, 0), (r * 1.12, r * .22), (r * .92, r * .42), (0, r * .42)], 32, r * .06), base, at, R=R)
    for i in range(6): a = i / 6 * tau; F.add(bolt(r * .10, r * .09), 'steel', at + R @ [math.cos(a) * r * .99, r * .24, math.sin(a) * r * .99], R=R)
    F.add(shed(r, h, n), 'ceramic', at + d * r * .40, R=R); t = at + d * (r * .38 + h); F.add(lathe([(0, 0), (r * .70, 0), (r * .70, r * .26), (r * .52, r * .40), (0, r * .40)], 28, r * .05), cap, t, R=R); return t + d * r * .4
@lru_cache(None)
def _crown(t, h, b, sag):
    """Outline of a bus bar: rounded edges and faces that swell by a hair, so light runs along them."""
    y = np.linspace(-1, 1, 7) * (h / 2 - b); f = lambda v: t / 2 + sag * (1 - (v / (h / 2)) ** 2); a = [(f(v), v) for v in y]; c = [(t / 2 - b * .3, h / 2 - b * .3), (t / 2 - b, h / 2)]; P = a + c + [(-x, v) for x, v in c[::-1]] + [(-x, v) for x, v in a[::-1]]; P += [(-t / 2 + b, -h / 2), (t / 2 - b, -h / 2)]; P.insert(len(a) * 2 + 4, (-t / 2 + b * .3, -h / 2 + b * .3)); P.append((t / 2 - b * .3, -h / 2 + b * .3))
    return np.array(P), np.array([1. if abs(v) > h / 2 - b * .8 else 0. for _, v in P])
def bar(F, path, h=.13, t=.048, bend=.11, mat='copper', n=9, b=.008, sag=.0045, **k): Q, w = _crown(t, h, b, sag); P, _ = fillet(path, bend, n) if bend > 0 and len(path) > 2 else (np.asarray(path, float), 0); F.add(sweep(Q, P, prof_w=w), mat, **k)
def splice(F, at, w=.17, h=.12, t=.02, rot=None, R=None, mat='copper', r=.012):
    """A bolted joint over a bar."""
    G = Frame(F.m, F.p(at), R=F._r(rot, R)); G.add(plate(w, h, t, .014, .004), mat, (0, 0, t / 2)); G.socks([(x * (w / 2 - .035), y * (h / 2 - .030), t) for x in (-1, 1) for y in (-1, 1)], r=r)
def flat(poly, t=.004, b=.0012): return prism(poly, t, b, 1)
def stripe(w, h, skew=.5): return flat([(-w / 2 - h * skew / 2, -h / 2), (w / 2 - h * skew / 2, -h / 2), (w / 2 + h * skew / 2, h / 2), (-w / 2 + h * skew / 2, h / 2)])
def sector(r0, r1, a0, a1, n=10):
    """Outline of a slice of a ring, for prism()."""
    a = np.radians(np.linspace(a0, a1, n)); return [(math.cos(t) * r1, math.sin(t) * r1) for t in a] + [(math.cos(t) * r0, math.sin(t) * r0) for t in a[::-1]]
def chain(F, x, y0, y1, z, pitch=.026, mat='brass', w=.016):
    """Roller chain hanging straight down."""
    a = rbox(.004, pitch * .92, .012, .0015, 1); b = lathe([(0, -w * .34), (.0052, -w * .34), (.0052, w * .34), (0, w * .34)], 8, 0)
    for i, y in enumerate(np.arange(y0, y1, pitch / 2)):
        if i % 2 == 0: k = .5 if (i // 2) % 2 else .34; [F.add(a, mat, (x + s * w * k, y + pitch / 2, z), wear=.4) for s in (-1, 1)]
        else: F.add(b, 'steel', (x, y, z), rot=(0, 0, 90))
def foil(p, amp=.02, f=8., seed=3):
    """Crush a smooth mesh into creased foil."""
    from mathutils import noise as nz, Vector as Ve
    def g(v, k, s): return nz.noise(Ve((v * f * k + s).tolist()))
    d = np.array([1 - 2 * abs(g(v, 1, seed)) + .55 * (1 - 2 * abs(g(v, 2.1, seed + 7))) + .25 * g(v, 4.6, seed + 3) for v in p.V], np.float32); V = p.V + p.N * ((d - .6) * amp)[:, None]
    return Piece(V, p.T, weighted(V, p.T), np.clip((d - .9) * 1.6, 0, 1), p.U)

# ---------------------------------------------------------------- the shell of a stop
def shell(m, L, hw=5.42, lo=-2.46, hi=4.94, mouth=((-1.42, 1.42), 2.86), ends=(1, 1)):
    """The hull round a stop of the spine. Its ends are closed by the bulkheads that come with the doors (art/mod_doors.py); an end marked 2 has no door and gets a wall here."""
    burn(m, 4 + sum({1: 4, 2: 1}.get(e, 0) for e in ends)); hull(m, L, hw + .10, lo, hi - .02, seed=int(L * 10) + len(m.id)); tidy(m, L, both=(ends[0] == 1, ends[1] == 1))
    for z, on in ((.03, ends[0]), (L - .03, ends[1])):
        if on == 2: m.add(rbox(hw * 2 + .2, hi - lo, .06, .006, 1), 'dark', (0, (lo + hi) / 2, z), rnd=.5)
def portal(m, z, face, pale=True, w=1.20, top=2.72):
    """The bulkhead frame between two stops. face is +1 if the stop lies towards +z of it."""
    with kept(m): _portal(m, z, face, pale, w, top)
def _portal(m, z, face, pale, w, top):
    F = Frame(m, (0, 0, z), 0 if face > 0 else 180); P = [(-w, -.08, 0), (-w, 1.92, 0), (-w + .48, top, 0), (w - .48, top, 0), (w, 1.92, 0), (w, -.08, 0)]
    F.add(rail([np.array(p) + [0, 0, .13] for p in P], .24, .22, .022, .07, 4), 'graphite'); k = [np.array(p) * [.905, 1, 1] - [0, .085 if p[1] > 2 else 0, -.13] for p in P]; F.add(rail(k, .12, .035, .010, .06, 4), 'steel'); F.add(rail([np.array(p) * [1.18, 1.055, 1] + [0, 0, .07] for p in P], .13, .26, .02, .07, 4), 'dark')
    for s in (-1, 1):
        F.panel(.15, .62, (s * w, 1.38, .25), mat='pale' if pale else 'graphite', amber=.35 if s > 0 else 0, c=.03); F.panel(.15, .40, (s * w, .62, .25), mat='graphite', c=.03); F.socks([(s * (w - .24), 2.32 - .05, .25)], r=.022)
        F.add(plate(.30, .13, .05, .03, .01), 'gun', (s * (w - .235), 2.33, .25), rot=(0, 0, -s * 59)); F.socks([(s * (w - .235) + s * k2 * .5, 2.33 - k2 * .85, .276) for k2 in (-.09, .09)], r=.014)
    F.panel(.85, .15, (0, top, .25), mat='pale' if pale else 'graphite', c=.035, amber=.5)

# ---------------------------------------------------------------- side machinery: what stands on the low housings, instead of boxes
def wheel(F, at, r=.05, R=None, rot=None, mat='gun'):
    """A small handwheel facing +z."""
    G = Frame(F.m, F.p(at), R=F._r(rot, R)); G.add(loop_lathe(circle(r * .13, 8) + [r, 0], 26, 0), mat, (0, 0, r * .55), rot=(90, 0, 0)); G.add(lathe([(0, 0), (r * .26, 0), (r * .26, r * .62), (r * .16, r * .74), (0, r * .74)], 14, .001), 'brass', rot=(90, 0, 0))
    for a in range(0, 360, 72): G.add(rbox(r * .92, r * .15, r * .11, .0015, 1), mat, turn(Z, a) @ [r * .52, 0, r * .52], rot=(0, 0, a))
def valve(F, at, r=.022, mat='brass', wh=True):
    """A globe valve on a pipe that runs up and down."""
    F.add(lathe([(r, -r * 3.2), (r * 1.7, -r * 3.1), (r * 1.7, -r * 2.5), (r * 1.15, -r * 2.3), (r * 1.9, -r * 1.0), (r * 1.9, r * 1.0), (r * 1.15, r * 2.3), (r * 1.7, r * 2.5), (r * 1.7, r * 3.1), (r, r * 3.2)], 20, r * .1), mat, at); F.add(lathe([(0, 0), (r * 1.2, 0), (r * 1.2, r * 2.0), (r * .7, r * 2.3), (r * .7, r * 3.4), (0, r * 3.4)], 16, r * .1), mat, at, rot=(90, 0, 0)); (wheel(F, np.asarray(at, float) + [0, 0, r * 3.2], r * 2.3) if wh else None)
def b_manifold(F, w, y0=1.02, y1=1.94):
    g = F.m.rng; n = max(3, int(w / .19)); F.add(tube([(-w / 2 - .09, y1, -.44), (w / 2 + .09, y1, -.44)], .058, 20, 0), g.choice(['steel', 'graphite', 'foil'])); [F.flange((x, y1, -.44), (1, 0, 0), .058, mat='gun', w=.05) for x in (-w / 2 + .05, w / 2 - .05)]
    for i in range(n):
        x = (i + .5) / n * w - w / 2; zf = -.30 - .07 * (i % 2); mt = g.choice(['brass', 'copper', 'steel']); r = g.choice([.017, .021, .026]); yv = y0 + .26 + .13 * (i % 3); F.add(lathe([(0, 0), (r * 1.9, 0), (r * 1.9, .03), (r * 1.3, .045), (0, .045)], 16, .003), 'gun', (x, y1 - .045, -.44), R=look((0, -1, 0))); F.add(tube([(x, y1 - .06, -.44), (x, y1 - .25, -.44), (x, y1 - .36, zf), (x, y0 - .02, zf)], r, 12, .07), mt); valve(F, (x, yv, zf), r, 'brass' if mt != 'brass' else 'gun'); F.add(lathe([(r, 0), (r * 2.1, 0), (r * 2.1, .016), (r * 1.3, .030), (r, .030)], 18, .002), 'gun', (x, y0, zf))
def b_bottles(F, w, y0=1.02, y1=1.96):
    g = F.m.rng; n = max(2, int(w / .33)); R = min(.150, w / n * .44); h = g.uniform(.52, .66); mt = g.choice(['pale', 'graphite', 'steel'])
    for i in range(n):
        x = (i + .5) / n * w - w / 2; F.add(lathe([(0, 0), (R * .6, 0), (R * .92, R * .28), (R, R * .6), (R, h - R * .8), (R * .90, h - R * .40), (R * .55, h - R * .10), (R * .26, h), (R * .26, h + .05), (0, h + .05)], 40, .012, n=3), mt, (x, y0 + .02, -.40)); F.add(lathe([(.030, 0), (.044, 0), (.044, .035), (.030, .045), (.022, .09), (0, .09)], 6 if i % 2 else 18, .002), 'brass', (x, y0 + h + .06, -.40)); F.add(tube([(x, y0 + h + .13, -.40), (x, y1, -.40), (x + .001, y1 + .10, -.52), (x + .001, y1 + .10, -.80)], .015, 10, .05), 'brass')
        for y in (.17, h - .16): F.add(band(R + .007, .010, .034, 40, .003), 'steel', (x, y0 + y, -.40)); F.add(rbox(.030, .040, .034, .005), 'gun', (x, y0 + y, -.40 + R + .012)); F.bolts([(x, y0 + y, -.40 + R + .029)], r=.008)
        F.add(band(R + .001, .004, .022, 40, .001), 'amber', (x, y0 + h * .62, -.40))
    F.add(prism(octo(w * .96, .07, .02), .34, .010), 'gun', (0, y0 + .015, -.42)); F.add(rail([(-w / 2, y0 + .33, -.40 - R * .8), (w / 2, y0 + .33, -.40 - R * .8)], .05, .09, .008, 0), 'graphite'); F.add(tube([(-w / 2 - .09, y1 + .02, -.52), (w / 2 + .09, y1 + .02, -.52)], .026, 12, 0), 'copper')
def b_loom(F, w, y0=1.02, y1=1.96):
    g = F.m.rng; n = 13; e = w / 2
    for i in range(n): a, b = y0 + .14 + i * .058, y0 + .14 + ((i * 5) % n) * .058; F.add(tube([(-e, a, -.36), (-e + .12, a, -.36), (-e * .3, a - g.uniform(.02, .10), -.30 - .06 * (i % 3)), (e * .3, b - g.uniform(.02, .10), -.30 - .06 * ((i + 1) % 3)), (e - .12, b, -.36), (e, b, -.36)], g.choice([.010, .013, .017]), 8, .14, 5), g.choice(['rubber', 'rubber', 'rubber', 'copper', 'brass', 'graphite']))
    for x in (-e + .06, e - .06):
        F.add(prism(octo(.075, .84, .02), .09, .009), 'pale', (x, y0 + .49, -.385)); [F.add(rbox(.08, .008, .095, .002, 1), 'gun', (x, y0 + .11 + i * .058, -.383)) for i in range(n + 1)]; F.socks([(x, y0 + .055, -.34), (x, y0 + .925, -.34)], r=.011)
def b_fins(F, w, y0=1.02, y1=1.96):
    g = F.m.rng; n = int(w * .82 / .026); fin = plate(.30, .56, .0045, .05, .0012, 1); hy = y0 + .42
    for i in range(n): F.add(fin, 'steel' if i % 5 else 'gun', ((i - (n - 1) / 2) * .026, hy, -.40), rot=(0, 90, 0))
    e = n * .013 + .02
    for j, z in enumerate((-.32, -.40, -.48)): P = [(-e, hy - .20, z)] + sum([[(e * (1 if k % 2 == 0 else -1) + .03 * (1 if k % 2 == 0 else -1), hy - .20 + k * .10, z), (e * (1 if k % 2 == 0 else -1) + .03 * (1 if k % 2 == 0 else -1), hy - .10 + k * .10, z)] for k in range(4)], []) + [(-e, hy + .20, z)]; F.add(tube(P, .012, 9, .045, 4), 'copper')
    for x in (-1, 1): F.add(prism(octo(.34, .64, .085), .05, .012, 3), 'graphite', (x * (e + .10), hy, -.40), rot=(0, 90, 0)); F.panel(.20, .36, (x * (e + .125), hy, -.40), rot=(0, 90 * x, 0), mat='pale' if g.random() < .5 else 'graphite', c=.05, t=.014, inset=.03, amber=.35 if x > 0 else 0); F.socks([(x * (e + .10), hy + y, -.23) for y in (-.20, .20)], r=.012)
    F.add(rail([(-e - .1, hy + .36, -.40), (e + .1, hy + .36, -.40)], .30, .035, .008, 0), 'graphite'); F.add(tube([(0, hy + .37, -.40), (0, y1 + .02, -.40), (.12, y1 + .10, -.52), (.12, y1 + .10, -.80)], .036, 14, .08), 'brass')
def b_drum(F, w, y0=1.02, y1=1.96):
    g = F.m.rng; R = .175; l = w * .60; P = [(0, -l / 2 - .06), (R * .55, -l / 2 - .06), (R * .92, -l / 2)]; k = int(l / .034)
    for i in range(k): y = -l / 2 + (i + .5) * l / k; P += [(R * .92, y - .010), (R * 1.06, y - .007), (R * 1.06, y + .007), (R * .92, y + .010)]
    P += [(R * .92, l / 2), (R * .55, l / 2 + .06), (0, l / 2 + .06)]; c = (0, y0 + .30, -.42); F.add(lathe(P, 40, .002, n=1), g.choice(['graphite', 'gun']), c, rot=(0, 0, 90))
    for x in (-1, 1): F.add(band(R * 1.16, R * .26, .035, 40, .005), 'pale', np.array(c) + [x * (l / 2 - .004), 0, 0], rot=(0, 0, 90)); F.add(prism([(-.045, -.29), (.045, -.29), (.03, -.13), (-.03, -.13)], .30, .008), 'graphite', np.array(c) + [x * l * .33, 0, 0]); F.add(lathe([(0, 0), (.05, 0), (.05, .05), (.034, .06), (.034, .12), (0, .12)], 24, .003), 'brass', np.array(c) + [x * (l / 2 + .055), 0, 0], rot=(0, 0, -90 * x))
    F.add(prism(octo(.20, .11, .02), .13, .010), 'pale', np.array(c) + [0, R + .05, .03]); F.socks([np.array(c) + [x, R + .05, .097] for x in (-.07, .07)], r=.010); F.add(tube([np.array(c) + [.05, R + .10, 0], np.array(c) + [.05, R + .25, 0], np.array(c) + [.20, R + .42, -.06], np.array(c) + [.24, y1 - c[1] + .05, -.10], np.array(c) + [.24, y1 - c[1] + .05, -.38]], .020, 10, .09), 'rubber'); F.add(tube([np.array(c) + [-.06, R + .10, 0], np.array(c) + [-.06, R + .33, 0], np.array(c) + [-.22, R + .40, -.05], np.array(c) + [-w / 2 - .09, R + .40, -.05]], .014, 9, .08), 'copper')
def b_relays(F, w, y0=1.02, y1=1.96):
    """Rows of small sealed relays, a few of them faintly awake."""
    g = F.m.rng; n = int(w * .86 / .064); F.add(prism(octo(w * .94, .80, .05), .05, .010), 'dark', (0, y0 + .46, -.50)); cup = lathe([(.017, 0), (.017, .014), (.014, .018), (.014, .026), (0, .026)], 12, 0); bulb = lathe([(.0125, 0), (.0125, .044), (.0105, .053), (.005, .058), (0, .058)], 12, 0)
    for j in range(6):
        y = y0 + .11 + j * .137; F.add(rail([(-w * .45, y - .02, -.44), (w * .45, y - .02, -.44)], .085, .022, .004, 0), 'steel' if j % 2 else 'gun')
        for i in range(n):
            x = (i - (n - 1) / 2) * .064; k = g.random(); F.add(cup, 'brass' if k < .7 else 'steel', (x, y - .008, -.43))
            if k < .12: continue
            if k < .30: cur = F.m.cur; F.m.part('glow_relays'); F.add(bulb.moved(scale=.80), 'glow_amber', (x, y + .022, -.43)); F.m.cur = cur
            F.add(bulb, 'ceramic' if .3 < k < .62 else 'glass_warm', (x, y + .020, -.43))
    for x in (-1, 1): F.add(prism(octo(.05, .88, .015), .13, .008), 'pale', (x * w * .47, y0 + .46, -.45)); F.socks([(x * w * .47, y0 + .46 + y, -.385) for y in (-.38, 0, .38)], r=.010)
BANKS = [b_manifold, b_bottles, b_loom, b_fins, b_drum, b_relays]
def lining(r, side, s0, s1, cowl=True, order=None, mats=('graphite', 'graphite', 'dark', 'pale')):
    """A whole side of a stop: low housings with covers, something worth looking at above each, and a round duct over the top."""
    m, g = r.m, r.m.rng; n = max(1, round((s1 - s0) / 1.32)); L = (s1 - s0) / n; order = order or list(g.permutation(6)) * 4
    for i in range(n):
        q = s0 + (i + .5) * L; r.housing(side, q, L - .024, r.LOW[(i + int(q)) % 3], mats[int(g.integers(len(mats)))]); F = Frame(m, r.at(q, side * (r.w / 2 + .06)), r.yaw(q) - 90 * side); BANKS[order[i % len(order)]](F, L - .14)
        F.add(plate(L + .02, 2.2, .06, .06, .012), 'dark', (0, 1.55, -.82)); [F.add(rbox(.035, 2.1, .10, .008), 'graphite', (x, 1.55, -.77)) for x in (-L / 2, 0)]
        if i: F.add(prism([(-.045, 1.0), (.045, 1.0), (.045, 1.90), (.075, 2.02), (.075, 2.2), (-.075, 2.2), (-.075, 2.02), (-.045, 1.90)], .30, .010), 'graphite', (-L / 2 if side > 0 else L / 2, 0, -.40)); F.socks([(-L / 2 if side > 0 else L / 2, y, -.25) for y in (1.12, 1.55, 2.08)], r=.013)
    if cowl: duct(r, side, s0, s1)
def duct(r, side, s0, s1, x=1.33, y=2.60, a=.52, b=.40):
    """A fat rounded duct with straps, pale covers bent to its curve, and pipes tucked under it."""
    m, g = r.m, r.m.rng; t = np.linspace(0, tau, 40, endpoint=False); sq = lambda ka, kb, tt=t: np.stack([np.sign(np.cos(tt)) * np.abs(np.cos(tt)) ** .72 * ka, np.sign(np.sin(tt)) * np.abs(np.sin(tt)) ** .72 * kb], 1); ln = lambda q0, q1: r.line(q0, q1, side * x, y, .16); q = s0
    while q < s1 - .05:
        e = min(q + g.uniform(1.6, 2.6), s1); e = s1 if s1 - e < .7 else e; k = g.choice([1., .93]); mt = g.choice(['graphite', 'graphite', 'dark']); m.add(sweep(sq(a * k, b * k), ln(q + .006, e - .006)), mt)
        for c in ([q + .05, e - .05] if e - q < 1.2 else [q + .05, (q + e) / 2, e - .05]): m.add(sweep(sq(a * k + .022, b * k + .022), ln(c - .032, c + .032)[:1] + ln(c - .032, c + .032)[-1:]), 'gun')
        for c in np.arange(q + .35, e - .3, .62):
            if g.random() < .62: tt = np.linspace(math.pi * (.80), math.pi * 1.32, 12); o, i_ = sq(a * k + .016, b * k + .016, tt), sq(a * k - .004, b * k - .004, tt[::-1]); pr = np.vstack([o, i_]) * [1 if side > 0 else -1, 1]; w_ = np.zeros(len(pr)); w_[0] = w_[len(tt) - 1] = 1; m.add(sweep(pr, ln(c - .20, c + .20), prof_w=w_), 'pale' if g.random() < .6 else 'graphite')
        q = e
    for i, (dx, yy, rr, mt) in enumerate(((-.36, 2.215, .024, 'brass'), (-.30, 2.21, .018, 'copper'), (-.10, 2.17, .035, 'steel'), (.12, 2.16, .05, 'dark'))): m.add(tube(r.line(s0, s1, side * (x + dx + .12), yy, .3), rr, 11, 0), mt)
    for c in np.arange(s0 + .4, s1 - .2, 1.05): F = Frame(m, r.at(c, side * (x - .20), 2.205), r.yaw(c)); F.add(prism(octo(.24, .085, .02), .045, .008), 'pale' if g.random() < .5 else 'gun'); F.bolts([(q2, -.03, -.0225) for q2 in (-.09, .09)], (0, 0, -1), .008)

QUIET = set()
def quiet(q): QUIET.add(id(q)); return q   # this piece lies on something bigger: it needs no shadow of its own
def finish(m, step=3.7):
    """Cut the still parts into lengths, so lamps and the camera only draw what is near them, then save.
    Small fittings and thin covers go into parts called fine_glass_n: the ship gives nothing with 'glass' in its name a shadow, so the lamps skip them."""
    n = max(1, round(m.L / step)); B = m.parts.pop('body'); old = m.parts; m.parts = {}
    for i in range(n): m.parts[f'body_{i + 1}'] = Part()
    for i in range(n): m.parts[f'fine_glass_{i + 1}'] = Part()
    for mt, lst in B.by.items():
        for t in lst:
            V = t[0].V; lo, hi = V.min(0), V.max(0); d = np.sort(hi - lo); a, b = lo[2], hi[2]; tag = 'fine_glass' if mt != 'black' and (id(t[0]) in QUIET or len(t[0].T) <= 18 or d[2] < .075 or (d[1] < .042 and d[2] < .5) or (d[0] < .031 and mt != 'dark')) else 'body'
            if b - a > step * 1.6 and len(t[0].T) > 60:   # long pipes and rails are cut where they cross
                c = np.clip((V[t[0].T, 2].mean(1) / m.L * n).astype(int), 0, n - 1)
                for i in np.unique(c): T = t[0].T[c == i]; u, inv = np.unique(T, return_inverse=True); q = t[0]; m.parts[f'{tag}_{i + 1}'].by.setdefault(mt, []).append((Piece(q.V[u], inv.reshape(-1, 3), q.N[u], q.W[u], q.U[u]), t[1], t[2]))
            else: m.parts[f'{tag}_{int(np.clip((a + b) / 2 / m.L * n, 0, n - 1)) + 1}'].by.setdefault(mt, []).append(t)
    m.parts.update(old); k = lambda s_: sum(len(q.T) for nm, p in m.parts.items() if nm.startswith(s_) for l in p.by.values() for q, _, _ in l); print(f'  shadow casters {k("body"):,}, small fittings {k("fine"):,}'); return m.save()

def ways(m, tag, pts, kind='floor', up=(0, 1, 0), loop=False):
    """Crawler path points in a chain. Their own +y is the surface normal and -z the way ahead."""
    n = len(pts); nm = [f'way_{tag}{i + 1}' for i in range(n)]; P = [np.asarray(p, float) for p in pts]
    for i in range(n):
        j = (i + 1) % n if loop or i < n - 1 else i - 1; d = (P[j] - P[i]) * (1 if j != i - 1 else -1); u = np.asarray(up[i] if np.ndim(up) == 2 else up, float); y = unit(u); z = -unit(d - y * (d @ y)); R = np.column_stack([np.cross(y, z), y, z])
        nx = [nm[k % n] for k in (i - 1, i + 1) if loop or 0 <= k < n]; m.mark(nm[i], P[i], euler(R), next=nx, kind=kind)

"""Big-scale modelling for ships: armour plates by the thousand, scattered fittings, windows, trusses. Metres, ship space (bow -Z)."""
from kit import *; from parts_ext import *

def slabs(Q, h=.25, b=.07, down=.12):
    """Many bevelled plates at once. Q is (n, 4, 3): corners in order seen from outside. h may differ per plate. Returns a Piece and how many points each plate has."""
    Q = np.asarray(Q, float); n = len(Q); h = np.broadcast_to(np.asarray(h, float), (n,)); b = np.broadcast_to(np.asarray(b, float), (n,)); N = norm(np.cross(Q[:, 2] - Q[:, 0], Q[:, 3] - Q[:, 1])); pv, nx = np.roll(Q, 1, 1), np.roll(Q, -1, 1); e0, e1 = norm(Q - pv), norm(nx - Q)
    inw = norm(np.cross(N[:, None], e0)) + norm(np.cross(N[:, None], e1)); c = np.clip((norm(inw) * norm(np.cross(N[:, None], e0))).sum(-1), .35, 1); inw = norm(inw) / c[..., None]; up = N[:, None] * h[:, None, None]
    A = Q + inw * b[:, None, None] + up; B = Q + up - N[:, None] * b[:, None, None]; C = Q - N[:, None] * down; V = np.concatenate([A, B, C], 1).reshape(-1, 3); W = np.tile(np.r_[np.full(4, .55), np.full(4, 1.), np.zeros(4)], n); o = np.arange(n)[:, None, None] * 12
    t = [[0, 1, 2], [0, 2, 3]] + [x for i in range(4) for x in ([i + 4, (i + 1) % 4 + 4, (i + 1) % 4], [i + 4, (i + 1) % 4, i], [i + 8, (i + 1) % 4 + 8, (i + 1) % 4 + 4], [i + 8, (i + 1) % 4 + 4, i + 4])]; T = (np.array(t)[None] + o).reshape(-1, 3)
    return Piece(V, T, weighted(V, T), W), 12
def many(m, mat, Q, h=.25, b=.07, down=.12, part=None, wear=1.0):
    if len(Q) == 0: return
    p, k = slabs(Q, h, b, down); m.add(p, mat, rnd=np.repeat(m.rng.random(len(Q)), k), part=part, wear=wear)
def quads(m, mat, Q, part=None, rnd=None, big=False):
    """Flat faces: windows, light strips. Q (n, 4, 3). big marks panes large enough to show the room behind."""
    if len(Q) == 0: return
    Q = np.asarray(Q, float); n = len(Q); N = norm(np.cross(Q[:, 2] - Q[:, 0], Q[:, 3] - Q[:, 1])); T = (np.array([[0, 1, 2], [0, 2, 3]])[None] + np.arange(n)[:, None, None] * 4).reshape(-1, 3); uv = np.tile(np.array([[0, 0], [1, 0], [1, 1], [0, 1]], float), (n, 1, 1)); down = Q[:, 0, 1] + Q[:, 1, 1] > Q[:, 2, 1] + Q[:, 3, 1] + 1e-6; uv[down, :, 1] = 1 - uv[down, :, 1]; m.add(Piece(Q.reshape(-1, 3), T, np.repeat(N, 4, 0), np.full(4 * n, 1. if big else 0.), uv.reshape(-1, 2)), mat, rnd=np.repeat(m.rng.random(n) if rnd is None else rnd, 4), part=part)
def scatter(m, piece, mat, P, R, S=1.0, part=None, wear=1.0):
    """The same fitting in many places. P (n, 3), R (n, 3, 3), S (n,) or (n, 3)."""
    P = np.asarray(P, float); n = len(P)
    if n == 0: return
    S = np.asarray(S, float); S = np.broadcast_to(S[:, None] if S.ndim == 1 else S, (n, 3)); V = np.einsum('nij,nkj->nki', R, piece.V[None] * S[:, None]) + P[:, None]; N = norm(np.einsum('nij,nkj->nki', R, piece.N[None] / S[:, None])); k = len(piece.V); T = (piece.T[None] + np.arange(n)[:, None, None] * k).reshape(-1, 3)
    m.add(Piece(V.reshape(-1, 3), T, N.reshape(-1, 3), np.tile(piece.W, n)), mat, rnd=np.repeat(m.rng.random(n), k), part=part, wear=wear)
def frame_of(n, along):
    """Turn whose +y is n and +z lies along the given direction."""
    n = norm(n); a = np.broadcast_to(np.asarray(along, float), n.shape); z = norm(a - n * (a * n).sum(-1, keepdims=True)); return np.stack([np.cross(n, z), n, z], -1)

def fittings():
    """Small ship machinery, one metre or so, standing on y = 0. (piece, material) lists."""
    bx = lambda x, y, z, b=.05, at=(0, 0, 0): rbox(x, y, z, b, 1).moved((at[0], at[1] + y / 2, at[2])); F = {}
    F['hatch'] = [(bx(1.5, .16, 1.1), 'hull'), (bx(1.1, .10, .7, .03, (0, .14, 0)), 'graphite')]
    F['vent'] = [(bx(1.6, .22, 1.0), 'graphite')] + [(rbox(1.4, .05, .12, .015, 1).moved((0, .24, -.36 + i * .18), rotm(30, 0, 0)), 'dark') for i in range(5)]
    F['box'] = [(bx(1.1, .75, 1.7, .08), 'hull'), (bx(.8, .2, .9, .04, (0, .72, .2)), 'graphite'), (bx(.3, .5, .3, .04, (.5, 0, -.9)), 'steel')]
    F['tank'] = [(lathe([(0, -1.2), (.34, -1.15), (.48, -.9), (.48, .9), (.34, 1.15), (0, 1.2)], 14, 0).moved((0, .5, 0), rotm(90, 0, 0)), 'steel'), (bx(.9, .3, .25, .04, (0, 0, -.7)), 'graphite'), (bx(.9, .3, .25, .04, (0, 0, .7)), 'graphite')]
    F['dome'] = [(lathe([(.75, 0), (.75, .18), (.6, .42), (.34, .58), (0, .63)], 18, 0), 'hull'), (lathe([(.95, 0), (.95, .10), (.78, .12)], 18, 0), 'graphite')]
    F['pipes'] = [(tube([(-.5 + i * .3, 0, -1.3), (-.5 + i * .3, .35 + i * .06, -1.3), (-.5 + i * .3, .35 + i * .06, 1.3), (-.5 + i * .3, 0, 1.3)], .10, 7, .25, 2), 'steel' if i % 2 else 'graphite') for i in range(4)]
    F['mast'] = [(lathe([(.16, 0), (.12, .5), (.05, .6), (.035, 4.2), (0, 4.25)], 7, 0), 'steel'), (bx(.5, .3, .5, .05), 'graphite'), (rbox(.9, .05, .05, .01, 1).moved((0, 2.8, 0)), 'steel'), (rbox(.6, .05, .05, .01, 1).moved((0, 3.5, 0), rotm(0, 90, 0)), 'steel')]
    F['dish'] = [(lathe([(.12, 0), (.10, .8), (0, .82)], 8, 0), 'graphite'), (lathe([(0, 0), (.35, .05), (.7, .22), (.86, .42), (.84, .44), (.66, .27), (.3, .10), (0, .06)], 20, 0).moved((0, .8, 0), rotm(38, 0, 0)), 'hull_pale'), (lathe([(.03, 0), (.02, .5), (0, .52)], 6, 0).moved((0, .84, 0), rotm(38, 0, 0)), 'steel')]
    F['duct'] = [(rail([(0, .3, -1.7), (0, .3, 1.7)], .5, .5, .06, 0), 'graphite'), (bx(.7, .62, .2, .04, (0, 0, -.8)), 'steel'), (bx(.7, .62, .2, .04, (0, 0, .8)), 'steel')]
    F['fins'] = [(bx(1.3, .12, 1.3, .03), 'graphite')] + [(bx(1.1, .42, .05, .012, (0, .1, -.5 + i * .2)), 'dark') for i in range(6)]
    F['step'] = [(prism([(-.8, 0), (.8, 0), (.8, .25), (.4, .62), (-.4, .62), (-.8, .25)], 1.5, .05, 1), 'hull'), (bx(.5, .1, 1.0, .02, (0, .6, 0)), 'dark')]
    F['valve'] = [(lathe([(.3, 0), (.3, .3), (.42, .34), (.42, .46), (.3, .5), (.3, .75), (.12, .82), (.12, 1.1), (0, 1.1)], 12, 0), 'steel'), (lathe([(.34, 1.02), (.34, 1.1), (0, 1.1)], 12, 0), 'amber')]
    return F
FIT = None
def dress_up(m, P, N, along, kinds, size=(.6, 1.3), part=None):
    """Scatter random fittings over points P with normals N."""
    global FIT; FIT = FIT or fittings(); P, N = np.asarray(P, float), np.asarray(N, float)
    if len(P) == 0: return
    k = m.rng.integers(0, len(kinds), len(P)); s = m.rng.uniform(*size, len(P)); R = frame_of(N, along); q = m.rng.integers(0, 2, len(P)); R = np.where(q[:, None, None] == 1, R @ rotm(0, 180, 0), R)
    for i, name in enumerate(kinds):
        w = k == i
        for piece, mat in FIT[name]: scatter(m, piece, mat, P[w], R[w], s[w], part)
def truss(m, a, b, w=1.4, bays=8, r=.09, mat='graphite', part=None, up=(0, 1, 0)):
    """A square lattice girder between two points."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = unit(b - a); u = unit(np.asarray(up, float) - d * (d @ up)); s = np.cross(d, u); L = np.linalg.norm(b - a); c = [(s * i + u * j) * w / 2 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for q in c: m.add(tube([a + q, b + q], r * 1.35, 7, 0, cap=False), mat, part=part)
    P0, P1 = [], []
    for k in range(bays):
        t0, t1 = k / bays * L, (k + 1) / bays * L
        for i in range(4): j = (i + 1) % 4; P0 += [a + d * t0 + c[i], a + d * t0 + c[i if k % 2 else j]]; P1 += [a + d * t0 + c[j], a + d * t1 + c[j if k % 2 else i]]
    P0, P1 = np.array(P0), np.array(P1); D = P1 - P0; ln = np.linalg.norm(D, axis=1); y = D / ln[:, None]; ref = np.where(np.abs(y[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]); x = norm(np.cross(ref, y)); R = np.stack([x, y, np.cross(x, y)], -1); rod = lathe([(1, 0), (1, 1)], 6, 0); scatter(m, rod, mat, P0, R, np.stack([np.full(len(ln), r), ln, np.full(len(ln), r)], 1), part)
def rows_of_windows(o, x, y, n, rows, cols, w=.42, h=.2, gx=.62, gy=.55, keep=.7, rng=None, lift=.02):
    """Corner points for a block of small windows. o is the block's middle, x and y its directions, n outwards."""
    o, x, y, n = (np.asarray(v, float) for v in (o, x, y, n)); Q = []
    for i in range(rows):
        for j in range(cols):
            if rng is not None and rng.random() > keep: continue
            c = o + x * (j - (cols - 1) / 2) * gx + y * (i - (rows - 1) / 2) * gy + n * lift; Q.append([c - x * w / 2 - y * h / 2, c + x * w / 2 - y * h / 2, c + x * w / 2 + y * h / 2, c - x * w / 2 + y * h / 2])
    return Q

"""
Pipes, hoses and cables that end in the air, as somebody on the path would see them. Finds them and runs each one on into the nearest wall or machine,
with a rosette where it goes in; where nothing is near it gets a blind cap. The bare ends of the machine housings, where a row of them stops or a tall one
stands beside a low one, get a screwed cover with a vent, a hatch or a set of conduits on it, the plain blocks in the walls get a face, and slots in a wall where nothing was put at all are filled. What is added goes into a small model of its own beside the stop,
assets/models/ark/<id>_ends.glb, which ArkModule hangs into the stop. The stop itself is not touched: its crawler ports and measured ways stay good.
    $BPY art/pipe_ends.py mod_switchgear.py [arguments of the model script]     --look : only list them     --reach 1.8 : how far it may run on
"""
import sys, os, runpy, json, math, numpy as np, kit
from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
A = sys.argv[1:]; REACH = float(A.pop(A.index('--reach') + 1)) if '--reach' in A else 1.8; LOOK = '--look' in A; A = [a for a in A if a not in ('--reach', '--look')]
unit = kit.unit
# what ends in the open on purpose: the sockets the fibres grow out of
SKIP = {'fibre_arch': lambda e, d, r, mat: r <= .0125}

# every piece remembers where the pipes in it end, whatever is done to it afterwards
class Piece(kit.Piece):
    __slots__ = ('E', 'box')
    def __init__(s, *a, **k): super().__init__(*a, **k); s.E = []
    def moved(s, at=(0, 0, 0), R=None, scale=1.0):
        q = super().moved(at, R, scale); sc = np.asarray(scale, float) * np.ones(3); M = np.eye(3) if R is None else np.asarray(R, float); k = float(np.abs(sc).mean())
        q.E = [(M @ (e * sc) + np.asarray(at, float), unit(M @ (d * sc)), r * k) for e, d, r in s.E]; return q
kit.Piece = Piece; _join, _tube, _pipe, _save = kit.join, kit.tube, kit.Mod.pipe, kit.Mod.save
def join(*ps): q = _join(*ps); q.E = [e for p in ps if p is not None for e in getattr(p, 'E', [])]; return q
def tube(path, r=.03, sides=14, bend=.12, n=6, closed=False, cap=True):
    q = _tube(path, r, sides, bend, n, closed, cap); P = np.asarray([np.asarray(p, float) for p in path]); q.E = [] if closed or len(P) < 2 else [(P[0], unit(P[0] - P[1]), r), (P[-1], unit(P[-1] - P[-2]), r)]; return q
# a coupling at the end of a pipe belongs to the pipe
def pipe(s, *a, **k):
    lst = s.parts[k.get('part') or s.cur].by; before = {m: len(l) for m, l in lst.items()}; _pipe(s, *a, **k); g = s.__dict__.setdefault('_grp', []); g.append([l[i][0] for m, l in lst.items() for i in range(before.get(m, 0), len(l))])
kit.join, kit.tube, kit.Mod.pipe = join, tube, pipe
# every housing in the walls, to find the ends of it that nothing stands against
import dress; _housing = dress.Route.housing; BOX = []
def housing(s, side, q, L, prof, mat, x=0, b=.018, front=True):
    p, R = _housing(s, side, q, L, prof, mat, x, b, front); BOX.append((s.m, side, L, [tuple(v) for v in prof], mat, np.array(p, float), np.array(R, float))); return p, R
dress.Route.housing = housing
_wall = dress.Route.wall; WALLS = []
def wall(s, side, s0=0, s1=None, dens=1.0, mats=('graphite', 'graphite', 'pale', 'pale', 'dark'), high=True, deep=True): WALLS.append((s, side, s0, s1 or s.L, high)); return _wall(s, side, s0, s1, dens, mats, high, deep)
dress.Route.wall = wall
# and the plain blocks that stand on the low ones with a pipe out of their tops
_nook, _flat, _add = dress.Route._nook, dress.prism, kit.Mod.add; BLOCK = []
def nook(s, side, a, b, top):
    def marked(poly, depth, b=.012, seg=2):
        q = _flat(poly, depth, b, seg)
        if depth == .26: q = q.moved(); q.box = 2 * max(p[0] for p in poly), 2 * max(p[1] for p in poly)
        return q
    dress.prism = marked
    try: return _nook(s, side, a, b, top)
    finally: dress.prism = _flat
def add(s, piece, mat, at=(0, 0, 0), rot=None, R=None, *a, **k):
    if getattr(piece, 'box', None): BLOCK.append((s, mat, np.array(at, float), kit.rotm(*rot) if rot is not None else np.eye(3) if R is None else np.array(R, float), piece.box))
    return _add(s, piece, mat, at, rot, R, *a, **k)
dress.Route._nook, kit.Mod.add = nook, add

def shrink(P, d):
    """A convex outline, anticlockwise, moved in by d."""
    P = np.asarray(P, float); n = len(P); out = []
    for i in range(n):
        a, b, c = P[i - 1], P[i], P[(i + 1) % n]; e, f = unit(b - a), unit(c - b); ne, nf = np.array([-e[1], e[0]]), np.array([-f[1], f[0]]); k = 1 + ne @ nf; out.append(b + (ne + nf) * d / max(k, .2))
    return np.array(out)
def above(P, y):
    """The part of an outline over a height."""
    out = []
    for a, b in zip(P, np.roll(P, -1, 0)):
        if a[1] >= y: out.append(a)
        if (a[1] - y) * (b[1] - y) < 0: t = (y - a[1]) / (b[1] - a[1]); out.append(a + (b - a) * t)
    return np.array(out)
def inside(P, q): return np.all([(b[0] - a[0]) * (q[:, 1] - a[1]) - (b[1] - a[1]) * (q[:, 0] - a[0]) > 0 for a, b in zip(P, np.roll(P, -1, 0))], axis=0)
def room(P):
    """The largest upright rectangle that fits in an outline: middle, width, height."""
    ys = np.linspace(P[:, 1].min(), P[:, 1].max(), 25)
    def span(y): c = [a[0] + (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) for a, b in zip(P, np.roll(P, -1, 0)) if (a[1] - y) * (b[1] - y) <= 0 and abs(a[1] - b[1]) > 1e-6]; return (min(c), max(c)) if c else (0, 0)
    sp = [span(np.clip(y, ys[0] + 1e-4, ys[-1] - 1e-4)) for y in ys]; best = (0, 0, 0, 0, 0)
    for i in range(25):
        for j in range(i + 4, 25):
            l, r = max(sp[i][0], sp[j][0], *(q[0] for q in sp[i:j])), min(sp[i][1], sp[j][1], *(q[1] for q in sp[i:j])); w, h = r - l, ys[j] - ys[i]
            if w > 0 and w * h > best[0]: best = w * h, (l + r) / 2, (ys[i] + ys[j]) / 2, w, h
    return best[1:]
def bare(m, cast, pts, V):
    """The ends of housings that somebody on the path looks at and that carry nothing."""
    out = []; eyes = np.array([[x, y + 1.66, z] for x, y, z in pts]) if len(pts) else np.zeros((0, 3))
    for mm, side, L, prof, mat, p, R in BOX:
        if mm.id not in (m.id, m.id + '_ends') or L < .2: continue
        for e in (-1, 1):
            n = R @ np.array([0, 0, e]); X = np.cross([0, 1, 0], n); o = p + n * L / 2; sx = side * float(X @ (R @ np.array([1, 0, 0]))); P = np.array([(x * sx, y) for x, y in prof]); P = P if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(P, np.roll(P, -1, 0))) > 0 else P[::-1]
            if m.L and (o[2] < .12 or o[2] > m.L - .12): continue      # against the door
            put = lambda q, d=0: o + q[:, :1] * X + q[:, 1:2] * np.array([0, 1, 0]) + n * d
            if mm.id == m.id and V is not None and not (np.linalg.norm(V[(np.abs(V - put(P)[0]) < .06).all(1)] - put(P)[0], axis=1) < .05).any(): continue
            Q = shrink(P, .035); g = np.stack(np.meshgrid(np.arange(Q[:, 0].min(), Q[:, 0].max(), .06), np.arange(Q[:, 1].min(), Q[:, 1].max(), .05)), -1).reshape(-1, 2); g = g[inside(Q, g)]
            if len(g) < 12: continue
            t, _ = cast(put(g, .004), np.repeat(n[None], len(g), 0), .13, -999); open_ = t == np.inf; ys = np.unique(g[:, 1]); y0 = None
            for y in ys:
                if open_[g[:, 1] >= y - 1e-6].mean() > .9: y0 = y; break
            if y0 is None or ys[-1] - y0 < .22: continue
            top = above(Q, y0 - (.0 if y0 == ys[0] else -.015)); g = g[(g[:, 1] >= y0) & open_]; seen = 0; pt = put(g[:: max(1, len(g) // 14)], .02)
            for w in eyes[np.linalg.norm(eyes - o - [0, P[:, 1].mean(), 0], axis=1) < 6.5]:
                to = w - pt; l = np.linalg.norm(to, axis=1); c = (to @ n) / l
                if (c > .2).any(): t, _ = cast(pt[c > .2], to[c > .2] / l[c > .2, None], l[c > .2] - .02, -999); seen = max(seen, int((t == np.inf).sum()) / len(pt))
            if seen > .3: out.append(dict(o=o, n=n, X=X, sx=sx, P=top, mat=mat, back=max(q[0] for q in prof), seen=seen))
    return out
def cover(x, m, f, cast):
    """One screwed cover on a bare end, with something on it that has a reason to be there."""
    F = np.column_stack([f['X'], [0, 1, 0], f['n']]); at = lambda u, v, d=0: f['o'] + F @ np.array([u, v, d]); g = np.random.default_rng(int(abs(f['o'] @ [131.7, 17.3, 71.9]) * 100)); pale = f['mat'] == 'pale'; mt = g.choice(['pale', 'graphite'] if pale else ['graphite', 'graphite', 'pale'])
    A, B = shrink(f['P'], .008), shrink(f['P'], .018)
    if min(np.ptp(B[:, 0]), np.ptp(B[:, 1])) < .16: return 0
    x.add(kit.prism([tuple(q) for q in A], .010, .003, 1), 'dark', at(0, 0, .003), R=F); x.add(kit.prism([tuple(q) for q in B], .018, .006, 2), mt, at(0, 0, .012), R=F, rnd=float(g.uniform(.2, .8))); C = shrink(f['P'], .046)
    far = [C[0]]
    for q in C[1:]:
        if min(np.linalg.norm(q - z) for z in far) > .10: far.append(q)
    x.bolts([at(q[0], q[1], .021) for q in far], f['n'], .0095, .007); u, v, w, h = room(shrink(f['P'], .07)); other = 'graphite' if mt == 'pale' else 'pale'; kind = g.integers(0, 3); d = f['sx']      # d: which way the hull lies
    if w < .2 or h < .16: return 1
    if h > .5:            # tall enough for two things
        if kind == 0: x.vent(w * .74, h * .30, at(u, v + h * .28, .024), R=F); x.panel(w * .86, h * .46, at(u, v - h * .20, .021), R=F, t=.016, mat=other, inset=.045, amber=.34, seam=True)
        elif kind == 1: x.panel(w * .92, h * .62, at(u, v + h * .16, .021), R=F, t=.018, mat=other, inset=.05); hatch(x, at, F, u, v + h * .16, w * .92, h * .62, d); x.vent(w * .6, h * .16, at(u, v - h * .36, .024), R=F)
        else: conduits(x, at, F, u, v + h * .24, w, d, f, g, cast); x.panel(w * .8, h * .44, at(u, v - h * .22, .021), R=F, t=.016, mat=other, amber=.3)
    elif kind == 0 and h > .2: x.vent(w * .7, h * .66, at(u, v, .024), R=F)
    elif kind == 1: x.panel(w * .86, h * .84, at(u, v, .021), R=F, t=.016, mat=other, inset=.04, amber=.36)
    else: conduits(x, at, F, u, v, w, d, f, g, cast)
    return 1
def hatch(x, at, F, u, v, w, h, d):
    """Two hinges at the back edge, a handle at the front one."""
    for s in (-.3, .3): x.add(kit.lathe([(0, -.045), (.013, -.045), (.015, -.040), (.015, .040), (.013, .045), (0, .045)], 16, .003), 'steel', at(u + d * (w / 2 - .004), v + s * h, .040))
    a, b = at(u - d * (w / 2 - .075), v - .085, .036), at(u - d * (w / 2 - .075), v + .085, .036); o = F @ np.array([0, 0, .045]); x.add(kit._tube_plain([a, a + o, b + o, b], .0085, 12, .018), 'steel'); [x.add(kit.lathe([(0, 0), (.019, 0), (.019, .006), (.012, .010), (0, .010)], 16, .002), 'gun', q, R=kit.look(F[:, 2])) for q in (a, b)]
def conduits(x, at, F, u, v, w, d, f, g, cast):
    """A junction block, and three lines out of it round the back edge into the hull."""
    bw, bh = min(.26, w * .56), .15; c = u - d * (w / 2 - bw / 2 - .02); x.add(kit.prism(kit.octo(bw, bh, .022), .066, .008, 3), 'gun', at(c, v, .054), R=F, rnd=.5); x.panel(bw * .7, bh * .56, at(c, v, .087), R=F, t=.007, mat='pale', amber=.4, seam=False, br=.0055)
    for i, mt in enumerate(g.permutation(['steel', 'copper', 'brass'])):
        y = v - .042 + i * .042; a = at(c + d * (bw / 2 - .004), y, .050 + .002 * i); edge = at(d * (f['back'] + .05 + .03 * i), y, .050 + .002 * i); t, n = cast(edge, F[:, 0] * d, 1.4, -999); L = t[0] if t[0] < np.inf else .55; path = [a, edge, edge + F[:, 0] * d * (L + .01)]
        x.add(kit._tube_plain(path, .0125, 12, .02), mt, rnd=.5); x.add(kit.lathe([(.011, 0), (.021, 0), (.021, .012), (.017, .015), (.017, .026), (.011, .027)], 12, .002), 'steel', a, R=kit.look(F[:, 0] * d))
        if t[0] < np.inf: x.add(kit.lathe([(.011, -.004), (.022, -.004), (.022, .005), (.016, .009), (.011, .009)], 14, .0015), 'steel', edge + F[:, 0] * d * L, R=kit.look(n[0]))
    e = at(d * (f['back'] - .06), v, .030); x.add(kit.rbox(.028, .15, .055, .006), 'graphite', e + F[:, 2] * .010, R=F)      # the clip that holds them to the edge

def ends_of(m):
    P = [(n, mat, q) for n, p in m.parts.items() if not n.endswith('-colonly') for mat, l in p.by.items() for q, *_ in l if len(q.T)]; own = {}; k = 0
    for g in m.__dict__.get('_grp', []):
        k -= 1
        for q in g: own[id(q)] = k
    V = np.vstack([q.V for *_, q in P]).astype(np.float32); o = np.cumsum([0] + [len(q.V) for *_, q in P]); T = np.vstack([q.T + c for (*_, q), c in zip(P, o)]); who = np.array([own.get(id(q), i) for i, (*_, q) in enumerate(P)]); tw = np.repeat(who, [len(q.T) for *_, q in P]); fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12
    sc = rs.EmbreeScene(); TriangleMesh(sc, V[T]); clear = np.array([mat.startswith(('glass', 'glow')) for _, mat, _ in P]); tc = np.repeat(clear, [len(q.T) for *_, q in P])
    def cast(O, D, L, me):
        """First thing hit that is not the pipe itself: how far, which way it faces."""
        O, D = np.atleast_2d(O).astype(np.float32), np.atleast_2d(D).astype(np.float32); L = np.broadcast_to(np.asarray(L, np.float32), len(O)).copy(); at = np.full(len(O), 1e-4, np.float32); out = np.full(len(O), np.inf); nr = np.zeros((len(O), 3)); live = np.arange(len(O))
        for _ in range(14):
            if not len(live): break
            r = sc.run(O[live] + D[live] * at[live, None], D[live], dists=np.maximum(L[live] - at[live], 1e-5), output=1); h = r['primID'] >= 0; live, t, f = live[h], r['tfar'][h], r['primID'][h]; mine = tw[f] == me; at[live] += t
            hit = live[~mine]; out[hit] = at[hit]; nr[hit] = fn[f[~mine]]; live = live[mine]; at[live] += 3e-4; live = live[at[live] < L[live]]
        return out, nr
    pts, w = path_of(m); eyes = np.array([[x, y + 1.66, z] for x, y, z in pts]) if len(pts) else np.zeros((0, 3)); free = []
    for i, (n, mat, q) in enumerate(P):
        if n.startswith(('mv_', 'glow')) or mat.startswith(('glass', 'glow')): continue
        for e, d, r in q.E:
            if r < .009 or r > .2: continue
            if m.L and (e[2] < .16 and d[2] < -.5 or e[2] > m.L - .16 and d[2] > .5): continue      # it leans on the bulkhead at the end of the stop, which comes with the door
            if m.id in SKIP and SKIP[m.id](e, d, r, mat): continue
            u = unit(np.cross(d, [0, 1, 0] if abs(d[1]) < .9 else [1, 0, 0])); v = np.cross(d, u); a = np.arange(8) * math.pi / 4; ring = np.vstack([e[None], e + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v) * r * .8]); back = min(.03, r)
            t, _ = cast(ring - d * back, np.repeat(d[None], 9, 0), back + .014, who[i])
            if (t < np.inf).sum() >= 2: continue
            t, _ = cast(ring + d * .001, np.repeat(-d[None], 9, 0), .07, who[i])
            if (t < np.inf).sum() >= 3: continue      # it has just come through something and shows no more than a stub
            t, _ = cast(np.repeat((e - d * min(.012, r))[None], 8, 0), np.cos(a)[:, None] * u + np.sin(a)[:, None] * v, r + (.055 if mat == 'steel' and abs(r - .016) < 1e-4 else .018), who[i])
            if (t < np.inf).any(): continue      # it lies against something, like the handles on the covers
            fan = np.vstack([d, u, -u, v, -v, unit(d + u), unit(d - u), unit(d + v), unit(d - v)]); t, nr = cast(np.repeat((e - d * .002)[None], 9, 0), fan, 6, who[i]); h = t < np.inf
            if h.any() and ((nr * fan).sum(1)[h] > 0).mean() > .6: continue      # it ends inside something
            see = np.linalg.norm(eyes - e, axis=1) if len(eyes) else np.zeros(0); near = np.flatnonzero(see < 7)
            if not len(near): continue
            to = eyes[near] - (e + d * .006); L = np.linalg.norm(to, axis=1); t, _ = cast(np.repeat((e + d * .006)[None], len(near), 0), to / L[:, None], L - .02, who[i]); c = near[t == np.inf]
            if len(c): free.append(dict(at=e, d=d, r=r, mat=mat, me=int(who[i]), near=float(see[c].min()), eye=eyes[c[np.argmin(see[c])]]))
    # the two halves of a pipe that was laid in two pieces meet at the same point: neither is loose
    keep = []
    for a in free:
        if not any(b is not a and np.linalg.norm(a['at'] - b['at']) < .02 for b in free): keep.append(a)
    return keep, cast, pts, w
def path_of(m):
    k = next((k for k in m.marks if k['name'] == 'path'), None)
    if not k or 'pts' not in k['props']: return np.array([[0, 0, z] for z in np.arange(.3, max(m.L, 3), .4)]), 1.45
    p = np.array(k['props']['pts'], float); ys = np.array(k['props'].get('ys', np.zeros(len(p))), float); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); q = np.arange(0, s[-1] + .01, .35); return np.stack([np.interp(q, s, p[:, 0]), np.interp(q, s, ys), np.interp(q, s, p[:, 1])], 1), 1.45

def mend(m, free, cast, pts, w, x):
    """A run into the nearest solid thing for each, bent as little as may be, never across the way he walks."""
    done = 0; caps = 0
    for f in free:
        e, d, r = f['at'], f['d'], f['r']; u = unit(np.cross(d, [0, 1, 0] if abs(d[1]) < .9 else [1, 0, 0])); v = np.cross(d, u); leg = max(.045, r * 2.6); best = None; D = [d] + [unit(d * math.cos(t) + (u * math.cos(b) + v * math.sin(b)) * math.sin(t)) for t in np.radians([25, 50, 75, 90]) for b in np.linspace(0, math.tau, 12, False)]
        ahead, _ = cast(e, d, leg + r, f['me']); start = e if ahead[0] < np.inf else e + d * leg; t, nr = cast(np.repeat(start[None], len(D), 0), D, REACH, f['me'])
        for k, (L, n) in enumerate(zip(t, nr)):
            if L == np.inf or -(n @ D[k]) < .45 or (k and start is e): continue
            P = start + np.linspace(0, 1, 12)[:, None] * D[k] * L; bad = False
            if len(pts):
                dd = np.linalg.norm(P[:, None, [0, 2]] - pts[None][:, :, [0, 2]], axis=2); j = dd.argmin(1); low = P[:, 1] - pts[j, 1]; bad = bool(((dd.min(1) < w / 2 + .05 + r) & (low > -.05) & (low < 2.2)).any())
            if bad: continue
            to = unit(f['eye'] - start); cost = L * (1 + .9 * (1 - D[k] @ d)) + .35 * max(0, D[k] @ to)      # rather away from him than towards him
            if best is None or cost < best[0]: best = cost, k, L, n
        soft = f['mat'] in ('rubber', 'cloth')
        if best is None:
            caps += 1; R = kit.look(d); x.add(kit.lathe([(0, 0), (r * 1.75, 0), (r * 1.75, r * .55), (r * 1.2, r * .75), (r * .5, r * .75), (r * .5, r * 1.2), (0, r * 1.2)], 20, r * .1), 'steel', e - d * r * .25, R=R, rnd=.5)
            if r > .018: [x.add(kit.bolt(r * .17, r * .14), 'steel', e + R @ np.array([math.cos(a) * r * 1.45, r * .3, math.sin(a) * r * 1.45]), R=R, rnd=.5) for a in np.arange(6) * math.tau / 6]
            continue
        _, k, L, n = best; hit = start + D[k] * L; path = [e - d * min(.02, r), hit + D[k] * .02] if k == 0 or start is e else [e - d * min(.02, r), start, hit + D[k] * .02]; x.add(kit._tube_plain(path, r, 14, min(leg * .9, r * 3)), f['mat'], rnd=.5); done += 1
        x.add(kit.lathe([(r * .9, -.004), (r * 1.7, -.004), (r * 1.7, r * .35), (r * 1.3, r * .7), (r * .9, r * .75)], 18, r * .1), 'graphite' if soft else 'steel', hit, R=kit.look(n), rnd=.5)
    return x, done, caps

def gaps(m):
    """Stretches of a wall where nothing at all was put: a housing that would have reached into a place kept free was left out, and a black slot stayed behind."""
    P = [q for n, p in m.parts.items() if not n.endswith('-colonly') and not n.startswith('mv_') for l in p.by.values() for q, *_ in l if len(q.T)]; V = np.vstack([q.V for q in P]).astype(np.float32); o = np.cumsum([0] + [len(q.V) for q in P]); T = np.vstack([q.T + c for q, c in zip(P, o)]); sc = rs.EmbreeScene(); TriangleMesh(sc, V[T]); out = []
    for r, side, s0, s1, high in WALLS:
        if r.m is not m: continue
        q = np.arange(max(s0, .12) + .025, min(s1, r.L - .12), .05); empty = np.ones(len(q), bool)
        for y in (.75, 1.0, 1.4, 1.8, 2.2, 2.5):
            O = np.array([r.at(v, side * .2, y) for v in q], np.float32); D = np.array([r.at(v, side * 1.2, y) - r.at(v, side * .2, y) for v in q], np.float32); t = sc.run(O, D, output=1); d = np.where(t['primID'] >= 0, t['tfar'], 99) - (r.w / 2 - .2); empty &= d > 1.12
        kept = np.array([r.blocked(side, v - .02, v + .02, .5, 2.4) for v in q]); i = 0
        while i < len(q):
            j = i
            while j < len(q) and empty[j]: j += 1
            f = np.flatnonzero(~kept[i:j]) + i
            if len(f) >= 7:
                a, b = f[0], f[-1]
                if a - i <= 20: a = i           # the last bit of a place kept free, when nothing came of it; a real opening is left alone
                if j - 1 - b <= 20: b = j - 1
                if b - a < 40: out.append((r, side, float(q[a] - .025), float(q[b] + .025), high))
            elif 7 <= j - i <= 20 and i > 0 and j < len(q): out.append((r, side, float(q[i] - .025), float(q[j - 1] + .025), high))      # a slot between two things that stand in a place kept free
            i = max(j, i + 1)
    return out
def fill(x, m, hole):
    """The wall as it is everywhere else, cut to the width of the slot."""
    r, side, a, b, high = hole; g = x.rng; keep, was = r.keep, r.m; r.keep, r.m = [], x; mid, L = (a + b) / 2, b - a; k = max(1, round(L / 1.35)); W = L / k; mats = ('graphite', 'pale', 'graphite', 'dark')
    for i in range(k):
        q = a + (i + .5) * W; prof = r.LOW[g.integers(3)]; top = max(p[1] for p in prof); r.housing(side, q, W - .03, prof, mats[g.integers(3)], x=g.uniform(.0, .05)); r._nook(side, a + i * W, a + (i + 1) * W, top)
        x.add(kit.plate(W + .12, 4.1, .1, .06, .012), 'dark', r.at(q, side * (r.w / 2 + 1.45), 1.75), rot=(0, r.yaw(q) + (-90 if side > 0 else 90), 0))
    if high: r.housing(side, mid, L - .05, r.HIGH[g.integers(2)], mats[g.integers(4)], x=g.uniform(-.02, .10)); [x.add(kit.rail([r.at(a + L * e, side * (r.w / 2 + .85), 2.62), r.at(a + L * e, side * (r.w / 2 + 1.44), 2.62)], .09, .16, .014, 0), 'graphite', rnd=.5) for e in (.2, .8)]
    for i in range(3): e = a + L * (.2 + .3 * i); x.add(kit._tube_plain([r.at(e, side * (r.w / 2 + 1.08 + .08 * (i % 2)), -.3), r.at(e, side * (r.w / 2 + 1.08 + .08 * (i % 2)), 4.0)], (.05, .028, .065)[i], 14, 0), ('steel', 'copper', 'graphite')[i], rnd=.5)
    r.keep, r.m = keep, was

def block(x, V, f):
    """A face for a plain block: a foot, a strap, covers on three sides, and a dial, a grille or two valves over the front one."""
    _, mat, o, R, (w, h) = f; at = lambda u, v, d=0: o + R @ np.array([u, v, d])
    if f[0] is not x and not (np.linalg.norm(V[(np.abs(V - at(w / 2, h / 2 - .06, .11)) < .06).all(1)] - at(w / 2, h / 2 - .06, .11), axis=1) < .05).any(): return 0
    g = np.random.default_rng(int(abs(o @ [131.7, 17.3, 71.9]) * 100)); pale = mat == 'pale'; other = 'graphite' if pale else 'pale'; kind = g.integers(0, 3); up = R @ np.array([0, 1, 0]); n = R @ np.array([0, 0, 1])
    x.add(kit.plate(w + .07, .33, .022, .03, .006), 'gun', at(0, -h / 2 + .008, 0), R=R @ kit.rotm(-90, 0, 0), rnd=.5); x.bolts([at(a * (w / 2 + .018), -h / 2 + .019, b * .125) for a in (-1, 1) for b in (-1, 1)], up, .010, .008)
    x.add(kit.rbox(w + .012, .024, .272, .004), 'steel', at(0, -h / 2 + .078, 0), R=R, rnd=.4); x.add(kit.rbox(.05, .036, .012, .003), 'gun', at(w * .22, -h / 2 + .078, .140), R=R)
    x.panel(w * .82, h * .36, at(0, -h * .10, .129), R=R, t=.012, mat=other, inset=.026, amber=.40, br=.0075)
    for e in (-1, 1): x.panel(.18, h * .52, at(e * (w / 2 - .001), h * .06, 0), R=R @ kit.rotm(0, 90 * e, 0), t=.010, mat=mat if g.random() < .5 else other, br=.007)
    y = h * .29; r = min(.056, h * .145)
    if kind == 0:
        D = kit.look(n); x.add(kit.lathe([(0, 0), (r * 1.22, 0), (r * 1.22, .018), (r * 1.12, .026), (r * 1.0, .026), (r * .98, .014), (0, .014)], 28, .0015), 'brass', at(0, y, .129), R=D); x.add(kit.lathe([(0, 0), (r * .97, 0), (r * .97, .003), (0, .003)], 28, 0), 'pale', at(0, y, .1435), R=D)
        for i in range(9): t = math.radians(-125 + i * 31.25); x.add(kit.rbox(.0035, r * (.26 if i % 2 == 0 else .16), .002, .0005, 1), 'black', at(math.sin(t) * r * .78, y + math.cos(t) * r * .78, .1475), R=R @ kit.rotm(0, 0, -math.degrees(t)))
        t = math.radians(g.uniform(-90, 30)); x.add(kit.rbox(.004, r * .82, .002, .0006, 1), 'amber', at(math.sin(t) * r * .30, y + math.cos(t) * r * .30, .1495), R=R @ kit.rotm(0, 0, -math.degrees(t))); x.add(kit.lathe([(0, 0), (.007, 0), (.006, .005), (0, .005)], 12, 0), 'gun', at(0, y, .1475), R=D)
    elif kind == 1: x.vent(w * .62, h * .17, at(0, y, .131), R=R)
    else:
        for e in (-1, 1): x.add(kit.lathe([(0, 0), (r * .86, 0), (r * .86, .010), (r * .52, .016), (r * .52, .030), (r * .62, .034), (r * .62, .052), (r * .54, .057), (0, .057)], 20, .0015), 'steel', at(e * w * .2, y, .129), R=kit.look(n)); x.add(kit.rbox(.007, r * .95, .004, .001, 1), 'amber', at(e * w * .2, y, .187), R=R @ kit.rotm(0, 0, float(g.choice([0, 0, 90, 45]))))
    return 1

def drawn(id):
    """Every corner of the model as the game has it now: a script that was changed since the stop was built must not mend pipes that are not there."""
    import struct; f = os.path.join(kit.OUT, 'ark', id + '.glb'); b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + n]); bb = b[20 + n + 8:]; out = []
    for nd in g['nodes']:
        if 'mesh' not in nd or 'rotation' in nd or nd['name'].endswith('-colonly'): continue
        for p in g['meshes'][nd['mesh']]['primitives']: a = g['accessors'][p['attributes']['POSITION']]; v = g['bufferViews'][a['bufferView']]; out.append(np.frombuffer(bb, np.float32, a['count'] * 3, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, 3) + np.array(nd.get('translation', [0, 0, 0]), np.float32))
    return np.concatenate(out)
def save(m, *a, **k):
    if m.folder != 'ark': return 0
    V = drawn(m.id); x = kit.Mod(m.id + '_ends', m.L); kit.bolt = lambda r=.012, h=.008, kind='': kit.lathe([(0, 0), (r, 0), (r, h * .7), (r * .8, h), (r * .45, h), (r * .42, h * .4), (0, h * .4)], 9, 0)      # a lighter screw: there are hundreds of them here
    hole = gaps(m); [fill(x, m, h) for h in hole]; print(f'{m.id}: {len(hole)} empty slots in the walls: ' + ', '.join(f"{'+x' if h[1] > 0 else '-x'} {h[2]:.1f} to {h[3]:.1f}" for h in hole)); m.parts['_fill'] = x.parts['body']; free, cast, pts, w = ends_of(m)
    if free:
        was = len(free); free = [f for f in free if (np.linalg.norm(V[(np.abs(V - f['at']) < f['r'] + .01).all(1)] - f['at'], axis=1) < f['r'] + .004).sum() >= 5]
        if was != len(free): print(f'{m.id}: {was - len(free)} of {was} are not in the model the game has')
    face = bare(m, cast, pts, V); print(f'{m.id}: {len(free)} pipe ends in the air and {len(face)} bare ends of housings that can be seen from the path')
    if LOOK:
        for f in sorted(free, key=lambda f: f['near'])[:40]: e, d = f['at'], f['d']; print(f"   {f['mat']:9s} r {f['r'] * 1000:3.0f} mm at ({e[0]:.2f}, {e[1]:.2f}, {e[2]:.2f}) towards ({d[0]:.1f}, {d[1]:.1f}, {d[2]:.1f}), {f['near']:.1f} m from his eyes")
        for f in sorted(face, key=lambda f: -f['seen'])[:40]: e = f['o'] + f['X'] * f['P'][:, 0].mean() + np.array([0, f['P'][:, 1].mean(), 0]); print(f"   {f['mat']:9s} end at ({e[0]:.2f}, {e[1]:.2f}, {e[2]:.2f}) facing ({f['n'][0]:.1f}, {f['n'][2]:.1f}), {np.ptp(f['P'][:, 0]):.2f} x {np.ptp(f['P'][:, 1]):.2f} m, seen {f['seen']:.0%}")
    if LOOK or not (free or face or hole or any(f[0] is m for f in BLOCK)): return 0
    done, caps = mend(m, free, cast, pts, w, x)[1:]; lids = sum(cover(x, m, f, cast) for f in face); lids += sum(block(x, V, f) for f in BLOCK if f[0] in (m, x)); x.marks = []; tris = _save(x, bake=False); os.remove(os.path.join(kit.OUT, 'ark', x.id + '.json')); print(f'{x.id}: {done} run on into something, {caps} capped, {lids} bare ends and blocks covered'); return tris
kit._tube_plain = _tube; kit.Mod.save = save
if __name__ == '__main__':
    sys.argv = A; sys.path.insert(0, os.path.dirname(os.path.abspath(A[0]))); runpy.run_path(A[0], run_name='__main__')

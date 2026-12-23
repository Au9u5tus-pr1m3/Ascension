"""
The bedding in Noah's room, dropped and settled by Blender's cloth solver, then kept in cabin_cloth.npz for mod_cabin.py.
Bed space: x across, y from head (-) to foot (+), z up from the floor; written out as the ship's x, y up, z.
Run: bl.sh cabin_drape.py [name ...]    names: pillows, linen, wool
"""
import bpy, numpy as np, math, os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'cabin_cloth.npz'); W, L, TOP, RAIL = 1.485, 2.175, .530, .345
def clear(): bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.gravity = (0, 0, -9.81); s.render.fps = 25; return s
def obj(name, V, F):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(map(float, v)) for v in V], [], [tuple(map(int, f)) for f in F]); me.update(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def box(name, x0, x1, y0, y1, z0, z1, r=.05, n=14):
    """A block with well rounded edges, for things to fall on."""
    import bmesh; bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); [setattr(v, 'co', ((v.co.x + .5) * (x1 - x0) + x0, (v.co.y + .5) * (y1 - y0) + y0, (v.co.z + .5) * (z1 - z0) + z0)) for v in bm.verts]; bmesh.ops.bevel(bm, geom=list(bm.edges), offset=r, segments=5, profile=.5, affect='EDGES'); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def hard(o, thick=.004, fr=60): c = o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = thick; o.collision.cloth_friction = fr; return o
def sheet(nx, ny, f):
    """A cloth from a function of (u, v) in 0..1; returns points, quads, uv in metres."""
    u, v = np.meshgrid(np.linspace(0, 1, nx), np.linspace(0, 1, ny)); P = f(u, v).reshape(-1, 3); F = [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(ny - 1) for i in range(nx - 1)]; return P, F, u.ravel(), v.ravel()
def cloth(o, mass=.4, stiff=15, bend=1.0, damp=5, gap=.006, selfc=True, quality=8, pressure=None, shrink=0, air=1.5):
    m = o.modifiers.new('cloth', 'CLOTH'); s = m.settings; s.quality = quality; s.mass = mass; s.tension_stiffness = s.compression_stiffness = stiff; s.shear_stiffness = stiff * .5; s.bending_stiffness = bend; s.tension_damping = s.compression_damping = damp; s.shear_damping = damp; s.bending_damping = .5; s.air_damping = air; s.shrink_min = shrink
    if pressure: s.use_pressure = True; s.uniform_pressure_force = pressure
    c = m.collision_settings; c.collision_quality = 4; c.distance_min = gap; c.use_self_collision = selfc; c.self_distance_min = gap; c.self_friction = 8; return m
def run(s, frames, o, tick=None):
    s.frame_start, s.frame_end = 1, frames
    for md in o.modifiers:
        if md.type == 'CLOTH': md.point_cache.frame_start, md.point_cache.frame_end = 1, frames
    for f in range(1, frames + 1):
        s.frame_set(f)
        if tick: tick(f)
    d = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(d); me = e.to_mesh(); V = np.array([v.co[:] for v in me.vertices]); e.to_mesh_clear(); return V
def quads(F): F = np.array(F); return np.vstack([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])
def smooth(V, T, k=2, a=.5):
    E = np.unique(np.sort(np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1), axis=0); n = np.bincount(E.ravel(), minlength=len(V))[:, None]
    for _ in range(k): S = np.stack([np.bincount(E[:, 0], V[E[:, 1], c], len(V)) + np.bincount(E[:, 1], V[E[:, 0], c], len(V)) for c in range(3)], 1) / np.maximum(n, 1); V = V + (S - V) * a
    return V
def normals(V, T): f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); N = np.zeros_like(V); [np.add.at(N, T[:, k], f) for k in range(3)]; return N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-12)
def solid(V, T, U, t):
    """Give a cloth its thickness and a rounded hem."""
    N = normals(V, T); n = len(V); E = np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); key = np.sort(E, 1); q, idx, cnt = np.unique(key, axis=0, return_index=True, return_counts=True); B = E[idx[cnt == 1]]; edge = np.zeros(n, bool); edge[B.ravel()] = True; k = np.where(edge, .55, 1.)[:, None]; A = V + N * t * .5 * k; C = V - N * t * .5 * k; out = np.zeros((n, 3)); d = V[B[:, 1]] - V[B[:, 0]]; o = np.cross(d, N[B[:, 0]]); [np.add.at(out, B[:, i], o) for i in (0, 1)]; out /= np.linalg.norm(out, axis=1, keepdims=True) + 1e-12; M = V + out * t * .55
    TT = [T, T[:, ::-1] + n]; b = B; m = 2 * n; TT += [np.stack([b[:, 1], b[:, 0], b[:, 0] + m], 1), np.stack([b[:, 1], b[:, 0] + m, b[:, 1] + m], 1), np.stack([b[:, 0] + n, b[:, 1] + n, b[:, 1] + m], 1), np.stack([b[:, 0] + n, b[:, 1] + m, b[:, 0] + m], 1)]; return np.vstack([A, C, M]), np.vstack(TT), np.vstack([U, U, U + .003])
def out(V, T, U, up=True):
    """Bed space to ship space, facing outwards."""
    V = np.stack([V[:, 0], V[:, 2], V[:, 1]], 1); T = T[:, ::-1]; return V.astype(np.float32), T.astype(np.int32), U.astype(np.float32)
def save(**k): d = dict(np.load(OUT)) if os.path.exists(OUT) else {}; d.update(k); np.savez_compressed(OUT, **d); print('kept', sorted(k), flush=True)

def pillows():
    s = clear(); hard(box('mat', -W / 2, W / 2, -L / 2, L / 2, .28, TOP, .07), .003, 80); hard(box('head', -1.2, 1.2, -L / 2 - .30, -L / 2 + .012, .2, 1.6, .02), .003, 40); nx, ny = 44, 30; P = []; F = []
    def one(name, w, h, y, z, tilt, x=0, yaw=0, puff=5.0, mass=.25, frames=70, others=()):
        u, v = np.meshgrid(np.linspace(-1, 1, nx), np.linspace(-1, 1, ny)); e = np.clip(1 - np.maximum(np.abs(u), np.abs(v)) ** 6, 0, 1); top = np.stack([u * w / 2, v * h / 2, .012 + .03 * e], -1).reshape(-1, 3); bot = top * [1, 1, -1]; n = nx * ny; q = np.array([(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(ny - 1) for i in range(nx - 1)]); ring = [i for i in range(nx)] + [(j + 1) * nx - 1 for j in range(1, ny)] + [(ny - 1) * nx + i for i in range(nx - 2, -1, -1)] + [j * nx for j in range(ny - 2, 0, -1)]; side = [(ring[k], ring[(k + 1) % len(ring)], ring[(k + 1) % len(ring)] + n, ring[k] + n) for k in range(len(ring))]
        V = np.vstack([top, bot]); FF = [tuple(a) for a in q] + [tuple(a[::-1] + n) for a in q] + [t[::-1] for t in side]; a, c = math.radians(tilt), math.radians(yaw); R = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]]) @ np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]]); V = V @ R.T + [x, y, z]; o = obj(name, V, FF); cloth(o, mass, 9, .35, 4, .004, True, 7, puff, .02, 2.0); r = run(s, frames, o); T = quads(FF); r = smooth(r, T, 1, .3); U = np.vstack([np.stack([u.ravel() * w / 2, v.ravel() * h / 2], 1)] * 2); [setattr(o.modifiers['cloth'], 'show_viewport', False)]; me = o.data; me.vertices.foreach_set('co', r.ravel()); me.update(); o.modifiers.clear(); hard(o, .003, 80); return r, T, U
    a = one('p2', .78, .50, -L / 2 + .16, TOP + .255, 68, -.16, 2.0, 9.0, .22, 24); b = one('p1', .80, .52, -L / 2 + .355, TOP + .225, 41, .10, -4, 10.0, .22, 30)
    for n, (V, T, U) in (('pillow2', a), ('pillow1', b)):
        c = V.mean(0); N = normals(V, T); T = T if ((V - c) * N).sum(1).mean() > 0 else T[:, ::-1]; v, t, u = out(V, T, U); save(**{n + '_V': v, n + '_T': t, n + '_U': u}); print(n, V.min(0).round(3), V.max(0).round(3), flush=True)

def frame(): 
    m = hard(box('mat', -W / 2, W / 2, -L / 2, L / 2, .25, TOP, .075), .005, 60); [hard(box(f'r{i}', *b, .012), .004, 40) for i, b in enumerate(((-W / 2 - .092, -W / 2 - .018, -L / 2, L / 2 + .09, .10, RAIL), (W / 2 + .018, W / 2 + .092, -L / 2, L / 2 + .09, .10, RAIL), (-W / 2 - .09, W / 2 + .09, L / 2 + .012, L / 2 + .092, .10, RAIL)))]; return m
def pil():
    d = np.load(OUT)
    for n in ('pillow1', 'pillow2'): V, T = d[n + '_V'], d[n + '_T']; hard(obj(n, np.stack([V[:, 0], V[:, 2], V[:, 1]], 1), T[:, ::-1]), .004, 60)
def finish(n, V, T, U, t):
    N = normals(V, T); T = T if N[:, 2].mean() > 0 else T[:, ::-1]; V, T, U = solid(V, T, U, t); vv, tt, uu = out(V, T, U); save(**{n + '_V': vv, n + '_T': tt, n + '_U': uu}); print(n, len(tt), V.min(0).round(3), V.max(0).round(3), flush=True)
def linen():
    """Lies from under the pillows to the foot, a little too big for the bed, so that it creases."""
    r = np.random.default_rng(7); s = clear(); frame(); wd, ln = W + .50, 1.66; nx, ny = 132, 110
    K = [(r.uniform(9, 34), r.uniform(0, 6.3), r.uniform(0, 6.3)) for _ in range(9)]                                # long creases in every direction, none of them sharp
    def f(u, v): x = (u - .5) * wd; y = L / 2 + .02 - v * ln; z = TOP + .05 + sum(.0045 * np.sin(k * (x * math.cos(a) + y * math.sin(a)) + p) for k, a, p in K) + np.clip(np.abs(x) - W / 2, 0, 1) * -.2; return np.stack([x + .012 * np.sin(v * 11), y + .010 * np.sin(u * 14 + 1), z], -1)
    P, F, u, v = sheet(nx, ny, f); o = obj('linen', P, F); m = cloth(o, .22, 12, .55, 4, .005, False, 6); m.settings.shrink_min = -.030; V = run(s, 50, o); T = quads(F); U = np.stack([u * wd, v * ln], 1); V = smooth(V, T, 1, .35)
    save(raw_V=V, raw_F=np.array(F), sheet_n=np.array([nx, ny])); finish('sheet', V, T, U, .004)
def wool():
    """Heavier: thrown over the lower two thirds, slipping off towards the room, its top edge folded back."""
    d = np.load(OUT); r = np.random.default_rng(7); s = clear(); frame(); lf = d['raw_F']; lf = lf if normals(d['raw_V'], quads(lf))[:, 2].mean() > 0 else lf[:, ::-1]; q = obj('linen', d['raw_V'], lf); hard(q, .009, 70)        # the solver pushes cloth out the way a collider faces: up
    wd, ln, back = W + .64, 1.76, .30; nx, ny = 100, 88
    def g(u, v):
        x = (u - .5) * wd + .05 + .05 * (v - .5); w = v * ln; flat = ln - back; y = np.where(w < flat, L / 2 + .20 - w, L / 2 + .20 - flat + (w - flat)); up = np.where(w < flat, 0, .030 + .012 * np.clip((w - flat) / .05, 0, 1)); th = .10 * (u - .5); fade = 1 - np.clip((v - .42) / .30, 0, 1) ** 2 * (3 - 2 * np.clip((v - .42) / .30, 0, 1)); fold = lambda c, k, q, h: h * fade * np.exp(-((u - c - k * v) / q) ** 2)
        return np.stack([x + th * (y - .2) * .8, y + th * x * .3, TOP + .085 + up + .016 * np.sin(u * 7 + v * 3) * np.sin(v * 6) + fold(.30, .24, .030, .050) + fold(.46, .10, .026, .040) + fold(.66, -.16, .032, .055) + fold(.83, .05, .028, .035) + .006 * r.random(u.shape)], -1)
    P, F, u, v = sheet(nx, ny, g); o = obj('wool', P, F); m = cloth(o, .55, 14, 1.8, 6, .009, True, 5); m.settings.shrink_min = -.032; t0 = time.time(); V = run(s, 48, o, lambda f: print(f, f'{time.time() - t0:.0f}s', flush=True) if f % 10 == 0 else None); T = quads(F); U = np.stack([u * wd, v * ln], 1); V = smooth(V, T, 1, .3); V, T, U = finer(V, nx, ny, U); save(blanket_n=np.array([2 * nx - 1, 2 * ny - 1]), blanket_fold=np.array([(ln - back) / ln])); finish('blanket', V, T, U, .013)
def finer(V, nx, ny, U):
    """Twice as many points, on smooth curves through the old ones."""
    def up(A, ax):
        A = np.moveaxis(A, ax, 0); n = len(A); a = np.concatenate([2 * A[:1] - A[1:2], A, 2 * A[-1:] - A[-2:-1]]); mid = (-a[:n - 1] + 9 * a[1:n] + 9 * a[2:n + 1] - a[3:n + 2]) / 16; out = np.empty((2 * n - 1,) + A.shape[1:]); out[::2] = A; out[1::2] = mid; return np.moveaxis(out, 0, ax)
    G = up(up(V.reshape(ny, nx, 3), 0), 1); H = up(up(U.reshape(ny, nx, 2), 0), 1); ny2, nx2 = G.shape[:2]; F = [(j * nx2 + i, j * nx2 + i + 1, (j + 1) * nx2 + i + 1, (j + 1) * nx2 + i) for j in range(ny2 - 1) for i in range(nx2 - 1)]; T = quads(F); return smooth(G.reshape(-1, 3), T, 1, .3), T, H.reshape(-1, 2)

if __name__ == '__main__':
    t = time.time(); J = dict(pillows=pillows, linen=linen, wool=wool)
    for n in [a for a in sys.argv[1:] if a in J] or J: J[n](); print(n, f'{time.time() - t:.0f}s', flush=True)

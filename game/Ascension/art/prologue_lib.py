"""Small modelling kit for the prologue. Everything is in Godot space (Y up, metres); it is turned on export.
Vertex colour follows the ship's metal shader: r = shade, g = wear on bevels, b = random per part."""
import bpy, bmesh, numpy as np, os, math
from mathutils import Vector
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
OUT = os.path.join(ROOT, 'assets', 'models', 'prologue'); os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(95)
TAU = math.tau

def rot(x=0, y=0, z=0):
    x, y, z = np.radians([x, y, z]); cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z)
    X = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]); Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); Z = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return Y @ X @ Z
def norm(v): v = np.asarray(v, float); return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)

class P:
    """A part: vertices, faces, wear per vertex, uv per vertex."""
    def __init__(s, v, f, w=None, uv=None): s.v = np.asarray(v, float); s.f = f; s.w = np.zeros(len(s.v)) if w is None else np.asarray(w, float); s.uv = np.zeros((len(s.v), 2)) if uv is None else np.asarray(uv, float)
    def at(s, x=0, y=0, z=0, r=None, sc=1):
        v = s.v * sc
        if r is not None: v = v @ (rot(*r) if not isinstance(r, np.ndarray) else r).T
        return P(v + [x, y, z], s.f, s.w, s.uv)
    def __add__(s, o): n = len(s.v); return P(np.vstack([s.v, o.v]), list(s.f) + [tuple(i + n for i in f) for f in o.f], np.concatenate([s.w, o.w]), np.vstack([s.uv, o.uv]))

_box = {}
def box(x, y, z, b=0.01, seg=2):
    b = min(b, 0.49 * min(x, y, z)); k = (round(x, 4), round(y, 4), round(z, 4), round(b, 4), seg)
    if k not in _box:
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts: v.co = (v.co.x * x, v.co.y * y, v.co.z * z)
        r = bmesh.ops.bevel(bm, geom=list(bm.edges), offset=b, segments=seg, profile=0.5, affect='EDGES', clamp_overlap=True)
        new = set(r['faces']); bm.verts.ensure_lookup_table(); bm.verts.index_update()
        v = [tuple(q.co) for q in bm.verts]; w = [1.0 if all(f in new for f in q.link_faces) else 0.0 for q in bm.verts]
        f = [tuple(q.index for q in fc.verts) for fc in bm.faces]; bm.free(); _box[k] = P(v, f, w)
    return _box[k]

def lathe(prof, n=24, arc=1.0, wear=None, cap=True):
    """Spin (radius, height) pairs round Y. Repeat a point for a hard edge."""
    prof = np.asarray(prof, float); m = len(prof); a = np.linspace(0, TAU * arc, n + (arc < 1), endpoint=arc < 1); k = len(a); v = []; uv = []; w = []
    ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(prof, axis=0), axis=1))])
    for i, (r, h) in enumerate(prof):
        v.append(np.stack([np.cos(a) * r, np.full(k, h), np.sin(a) * r], 1)); uv.append(np.stack([a / TAU, np.full(k, ln[i])], 1)); w += [0.0 if wear is None else wear[i]] * k
    f = []
    for i in range(m - 1):
        for j in range(k if arc >= 1 else k - 1):
            q = (j + 1) % k; f.append((i * k + j, (i + 1) * k + j, (i + 1) * k + q, i * k + q))
    if cap and arc >= 1:
        if prof[0][0] > 1e-5: f.append(tuple(range(k)))
        if prof[-1][0] > 1e-5: f.append(tuple((m - 1) * k + j for j in reversed(range(k))))
    return P(np.vstack(v), f, w, np.vstack(uv))
def cyl(r, h, n=20, b=0.006, r2=None):
    r2 = r if r2 is None else r2; b = min(b, h * .3, r * .5, max(r2, .001) * .5); c = 0.707
    return lathe([(r - b, 0), (r - b * (1 - c), b * (1 - c)), (r, b), (r2, h - b), (r2 - b * (1 - c), h - b * (1 - c)), (r2 - b, h)], n, wear=[0, 1, 0, 0, 1, 0])
def ring(r, t, n=32, m=10):
    a = np.linspace(0, TAU, m, endpoint=False); p = [(r + t * np.cos(q), t * np.sin(q)) for q in a]; p.append(p[0]); return lathe(p, n, cap=False)

def curve(pts, step=0.05):
    """Catmull-Rom through points, evenly sampled."""
    p = np.asarray(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); o = []
    for i in range(1, len(p) - 2):
        n = max(2, int(np.linalg.norm(p[i + 1] - p[i]) / step)); t = np.linspace(0, 1, n, endpoint=False)[:, None]
        o.append(0.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t ** 2 + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    return np.vstack(o + [p[-2][None]])
def tube(pts, r, n=8, step=0.05, smooth=True, cap=True):
    p = curve(pts, step) if smooth else np.asarray(pts, float); m = len(p); t = norm(np.gradient(p, axis=0)); rr = np.broadcast_to(np.asarray(r, float), (m,)) if np.ndim(r) else np.full(m, r)
    u = norm(np.cross(t[0], [0.13, 0.98, 0.17] if abs(t[0][1]) < 0.9 else [1, 0, 0])); v = []; uv = []; a = np.linspace(0, TAU, n, endpoint=False); L = 0
    for i in range(m):
        u = norm(u - t[i] * (u @ t[i])); w = np.cross(t[i], u); v.append(p[i] + rr[i] * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * w))
        if i: L += np.linalg.norm(p[i] - p[i - 1])
        uv.append(np.stack([a / TAU, np.full(n, L)], 1))
    f = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)]
    if cap: f += [tuple(reversed(range(n))), tuple((m - 1) * n + j for j in range(n))]
    return P(np.vstack(v), f, None, np.vstack(uv))
def prism(poly, h, b=0.01):
    """Extrude an XZ outline up Y with small bevels."""
    bm = bmesh.new(); vs = [bm.verts.new((x, 0, z)) for x, z in poly]; fc = bm.faces.new(vs); bmesh.ops.recalc_face_normals(bm, faces=[fc])
    r = bmesh.ops.extrude_face_region(bm, geom=[fc]); [setattr(q, 'co', q.co + Vector((0, h, 0))) for q in r['geom'] if isinstance(q, bmesh.types.BMVert)]
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces)); bv = bmesh.ops.bevel(bm, geom=list(bm.edges), offset=b, segments=2, profile=0.5, affect='EDGES', clamp_overlap=True); new = set(bv['faces']); bm.verts.index_update()
    p = P([tuple(q.co) for q in bm.verts], [tuple(q.index for q in g.verts) for g in bm.faces], [1.0 if all(g in new for g in q.link_faces) else 0.0 for q in bm.verts]); bm.free(); return p
def grid(w, d, nx, nz, fn=None):
    x, z = np.meshgrid(np.linspace(-w / 2, w / 2, nx + 1), np.linspace(-d / 2, d / 2, nz + 1)); y = np.zeros_like(x) if fn is None else fn(x, z); v = np.stack([x, y, z], -1).reshape(-1, 3)
    f = [(j * (nx + 1) + i, (j + 1) * (nx + 1) + i, (j + 1) * (nx + 1) + i + 1, j * (nx + 1) + i + 1) for j in range(nz) for i in range(nx)]
    return P(v, f, None, np.stack([x / w + .5, z / d + .5], -1).reshape(-1, 2))

_g = {}
def vnoise(x, y, seed=0):
    """Smooth value noise on arrays."""
    if seed not in _g: _g[seed] = np.random.default_rng(seed).random((256, 256))
    g = _g[seed]; xi, yi = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = x - xi, y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); a = lambda i, j: g[(xi + i) % 256, (yi + j) % 256]
    return (a(0, 0) * (1 - fx) + a(1, 0) * fx) * (1 - fy) + (a(0, 1) * (1 - fx) + a(1, 1) * fx) * fy
def fbm(x, y, o=5, seed=0, g=.5):
    a, t, w = 0, 1, 0
    for i in range(o): a = a + t * vnoise(x * 2 ** i + i * 17.3, y * 2 ** i - i * 9.1, seed); w += t; t *= g
    return a / w

class Model:
    """Collects parts into objects, one mesh each, split by material name."""
    def __init__(s, name): s.name = name; s.obj = {}
    def add(s, part, mat, obj='main', shade=1.0, rnd=None):
        s.obj.setdefault(obj, []).append((part, mat, shade, rng.random() if rnd is None else rnd))
    def save(s, extra=()):
        bpy.ops.wm.read_factory_settings(use_empty=True); tot = 0
        for name, parts in s.obj.items():
            mats = sorted({p[1] for p in parts}); V, F, C, U, M = [], [], [], [], []; n = 0
            for part, mat, shade, rnd in parts:
                V.append(part.v); U.append(part.uv); k = len(part.v); sh = np.broadcast_to(shade, (k,)); C.append(np.stack([sh, part.w, np.full(k, rnd), np.ones(k)], 1)); mi = mats.index(mat)
                for f in part.f: F.append([i + n for i in f]); M.append(mi)
                n += k
            V = np.vstack(V); C = np.vstack(C); U = np.vstack(U); me = bpy.data.meshes.new(name)
            me.from_pydata(np.stack([V[:, 0], -V[:, 2], V[:, 1]], 1).tolist(), [], F); 
            for m in mats: me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
            me.polygons.foreach_set('material_index', M); me.polygons.foreach_set('use_smooth', np.ones(len(F), bool))
            ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); ca.data.foreach_set('color', C.astype(np.float32).ravel()); me.color_attributes.active_color = ca
            li = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); uv = me.uv_layers.new(name='UV'); uv.data.foreach_set('uv', U[li].astype(np.float32).ravel())
            # area weighted normals keep the flats flat and let the bevels roll
            nrm = np.zeros((len(me.polygons), 3), np.float32); me.polygons.foreach_get('normal', nrm.ravel()) if False else None
            fn = np.array([p.normal[:] for p in me.polygons]) * np.array([p.area for p in me.polygons])[:, None]; ls = np.zeros(len(me.polygons), np.int32); me.polygons.foreach_get('loop_total', ls); acc = np.zeros((len(V), 3)); np.add.at(acc, li, np.repeat(fn, ls, 0))
            me.normals_split_custom_set_from_vertices(norm(acc).tolist()); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); tot += sum(len(f) - 2 for f in F)
        for fn in extra: fn()
        export(s.name); print(f'[{s.name}] {len(s.obj)} objects, {tot} tris', flush=True)

def export(name, **kw):
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, name + '.glb'), export_format='GLB', export_yup=True, export_apply=False, export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='EXPORT', export_animations=False, export_morph=False, **kw)

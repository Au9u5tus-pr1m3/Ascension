"""People for the prologue. Bodies: MakeHuman base mesh (CC0). Clothes, hair, hoods and helmets are built here.
Faces are smoothed away on purpose: nobody in this film has one. Run: bl.sh prologue_people.py <folder with base.obj> [names]"""
import sys, json, gzip, os, bpy, bmesh, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prologue_lib import *
from mathutils import kdtree
SRC = sys.argv[1]; ONLY = sys.argv[2:]
V0, G = [], {}; g = None
for l in open(os.path.join(SRC, 'base.obj')):
    if l.startswith('v '): V0.append([float(x) for x in l.split()[1:4]])
    elif l.startswith('g '): g = l.split()[1]; G.setdefault(g, [])
    elif l.startswith('f '): G[g].append(tuple(int(x.split('/')[0]) - 1 for x in l.split()[1:]))
V0 = np.array(V0) * 0.1
def target(name):
    d = np.zeros_like(V0)
    for l in gzip.open(os.path.join(SRC, name + '.target.gz'), 'rt'):
        p = l.split()
        if len(p) == 4: d[int(p[0])] = [float(x) * 0.1 for x in p[1:]]
    return d
BONES = [('hips', None, 'joint-pelvis'), ('spine', 'hips', 'joint-spine-3'), ('chest', 'spine', 'joint-spine-2'), ('neck', 'chest', 'joint-neck'), ('head', 'neck', 'joint-head')]
for s, l in (('L', 'l'), ('R', 'r')):
    BONES += [(f'clav_{s}', 'chest', f'joint-{l}-clavicle'), (f'arm_{s}', f'clav_{s}', f'joint-{l}-shoulder'), (f'fore_{s}', f'arm_{s}', f'joint-{l}-elbow'), (f'hand_{s}', f'fore_{s}', f'joint-{l}-hand'),
              (f'thigh_{s}', 'hips', f'joint-{l}-upper-leg'), (f'shin_{s}', f'thigh_{s}', f'joint-{l}-knee'), (f'foot_{s}', f'shin_{s}', f'joint-{l}-ankle'), (f'toe_{s}', f'foot_{s}', f'joint-{l}-foot-1')]
BI = {b[0]: i for i, b in enumerate(BONES)}
def merge(n):
    s = '_L' if n.endswith('.L') else '_R' if n.endswith('.R') else ''
    if n.startswith(('root', 'pelvis', 'spine05')): return 'hips'
    if n.startswith(('spine04', 'spine03')): return 'spine'
    if n.startswith(('spine0', 'breast')): return 'chest'
    if n.startswith('neck'): return 'neck'
    for a, b in (('clavicle', 'clav'), ('shoulder', 'clav'), ('upperarm', 'arm'), ('lowerarm', 'fore'), ('wrist', 'hand'), ('finger', 'hand'), ('metacarpal', 'hand'), ('upperleg', 'thigh'), ('lowerleg', 'shin'), ('foot', 'foot'), ('toe', 'toe')):
        if n.startswith(a): return b + s
    return 'head'
W = np.zeros((len(V0), len(BONES)))
for b, l in json.load(open(os.path.join(SRC, 'weights.default.json')))['weights'].items():
    if l: a = np.array(l); W[a[:, 0].astype(int), BI[merge(b)]] += a[:, 1]
W /= np.maximum(W.sum(1, keepdims=True), 1e-6)
class Body:
    def __init__(s, sex, tall=1.0, bulk=0.0):
        s.V = V0 + target(f'caucasian-{sex}-young') + (target('universal-male-young-maxmuscle-averageweight') * bulk if bulk else 0); s.V = s.V * tall
        s.V[:, 1] -= s.V[[i for f in G['body'] for i in f], 1].min()
        s.J = np.array([s.V[list({i for f in G[b[2]] for i in f})].mean(0) for b in BONES]); s.h = s.V[[i for f in G['body'] for i in f], 1].max()
        hv = [i for i in {i for f in G['body'] for i in f} if W[i, BI['head']] > .9]; h = s.V[hv]; s.hc = np.array([0, (h[:, 1].max() * .52 + h[:, 1].min() * .48), (h[:, 2].max() - .03 + h[:, 2].min()) / 2]); s.hr = np.array([(h[:, 0].max() - h[:, 0].min()) / 2 - .012, (h[:, 1].max() - h[:, 1].min()) / 2, (h[:, 2].max() - .03 - h[:, 2].min()) / 2])
    def piece(s, group, keep=None):
        f = G[group]; u = sorted({i for q in f for i in q}); 
        if keep is not None: ks = {i for i in u if keep[i]}; f = [q for q in f if all(i in ks for i in q)]; u = sorted({i for q in f for i in q})
        m = {a: b for b, a in enumerate(u)}; return s.V[u].copy(), [tuple(m[i] for i in q) for q in f], W[u].copy()
def fill(v, f, sub=0):
    bm = bmesh.new(); vs = [bm.verts.new(p) for p in v]; [bm.faces.new([vs[i] for i in q]) for q in f if len(set(q)) > 2]
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0); bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if sub: bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=1, use_grid_fill=True, smooth=0.7)
    bm.verts.index_update(); bm.normal_update(); r = np.array([q.co[:] for q in bm.verts]), [tuple(q.index for q in c.verts) for c in bm.faces], np.array([q.normal[:] for q in bm.verts]); bm.free(); return r
def near(src, w, dst, k=6):
    t = kdtree.KDTree(len(src)); [t.insert(p, i) for i, p in enumerate(src)]; t.balance(); o = np.zeros((len(dst), w.shape[1]))
    for j, p in enumerate(dst):
        for _, i, d in t.find_n(p, k): o[j] += w[i] / (d + 1e-3) ** 2
    return o / np.maximum(o.sum(1, keepdims=True), 1e-9)
def one(n, b): w = np.zeros((n, len(BONES))); w[:, BI[b]] = 1; return w
def egg(c, r, n=26, shape=None):
    p = [(np.sin(a), -np.cos(a)) for a in np.linspace(0, np.pi, n // 2 + 1)]; q = lathe([(max(x, 1e-4), y) for x, y in p], n, cap=False); d = norm(q.v); v = d * r
    if shape: v = shape(d, v)
    return v + c, q.f
def remesh(pieces, vox, tris, smooth=2, disp=None):
    v, f = [], []; n = 0
    for a, b in pieces: v.append(a); f += [tuple(i + n for i in q) for q in b]; n += len(a)
    me = bpy.data.meshes.new('r'); me.from_pydata(np.vstack(v).tolist(), [], f); o = bpy.data.objects.new('r', me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    me.remesh_voxel_size = vox; me.remesh_voxel_adaptivity = 0; bpy.ops.object.voxel_remesh(); me = o.data
    if smooth: m = o.modifiers.new('s', 'SMOOTH'); m.iterations = smooth; m.factor = .5; bpy.ops.object.modifier_apply(modifier='s')
    me = o.data
    if disp is not None:
        p = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', p); p = p.reshape(-1, 3); nn = np.array([q.normal[:] for q in me.vertices]); me.vertices.foreach_set('co', (p + nn * disp(p)[:, None]).ravel()); me.update()
    t = sum(len(p.vertices) - 2 for p in me.polygons); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, tris / t); bpy.ops.object.modifier_apply(modifier='d'); me = o.data
    p = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', p); r = p.reshape(-1, 3), [tuple(q.vertices) for q in me.polygons]; bpy.data.objects.remove(o); return r
def noise3(p, s, seed): q = p * s; return (fbm(q[:, 0] + 40, q[:, 1] + 40, 3, seed) + fbm(q[:, 1] + 40, q[:, 2] + 40, 3, seed + 1) + fbm(q[:, 2] + 40, q[:, 0] + 40, 3, seed + 2)) / 1.5 - 1
def folds(amp):
    def d(p): return amp * (1.0 * (1 - 2 * np.abs(noise3(p, np.array([9, 5, 9.]), 31))) - .5 + .8 * noise3(p, np.array([14, 26, 14.]), 41) + .35 * noise3(p, np.array([40, 60, 40.]), 51))
    return d

def cloth(b, torso, arm, leg, skirt=0, skirt_y=0, flare=0, cuff=0.012, puff=0, sleeve=1, drape=1.0):
    """Inflated tights, plus a closed skirt for coats and dresses."""
    v, f, w = b.piece('helper-tights'); v2, f2, n = fill(v, f); w2 = near(v, w, v2, 1) if len(v2) != len(v) else w
    A = sum(w2[:, BI[x + s]] for x in ('arm', 'fore', 'hand') for s in ('_L', '_R')); L = sum(w2[:, BI[x + s]] for x in ('thigh', 'shin', 'foot', 'toe') for s in ('_L', '_R')); T = np.clip(1 - A - L, 0, 1); y = v2[:, 1] / b.h
    t = T * torso + A * arm + L * (leg + cuff * np.clip((.26 - y) / .2, 0, 1))
    if puff: t += (T + A) * puff * (0.5 + 0.5 * np.sin(np.where(A > .5, np.abs(v2[:, 0]) * 62 + v2[:, 1] * 30, v2[:, 1] * 78)))
    P1 = v2 + n * t[:, None]; e = np.array([(q[i], q[(i + 1) % len(q)]) for q in f2 if len(q) < 9 for i in range(len(q))]); e = np.vstack([e, e[:, ::-1]]); cnt = np.maximum(np.bincount(e[:, 0], minlength=len(v2)), 1)[:, None]; tm = np.maximum(t * .45, .006)
    k = (drape * np.clip(T + L * .75 + A * .45, 0, 1))[:, None]; n0 = n
    for _ in range(34 if drape else 0):
        a = np.zeros_like(P1); np.add.at(a, e[:, 0], P1[e[:, 1]]); P1 = P1 * (1 - k * .8) + a / cnt * k * .8; d = ((P1 - v2) * n0).sum(1); P1 += n0 * np.maximum(tm - d, 0)[:, None]
    o = [(P1, f2, w2, np.where(L > .5, .25, 0.0))]
    if skirt:
        keep = np.ones(len(V0), bool); keep[:] = b.V[:, 1] > skirt_y * b.h; v, f, w = b.piece('helper-skirt', keep); c = v[:, [0, 2]].mean(0); d = v[:, [0, 2]] - c; k = np.clip((b.h * .6 - v[:, 1]) / (b.h * .5), 0, 1)
        v[:, [0, 2]] = c + d * (1 + flare * k)[:, None] + norm(d) * (skirt + .018 * k * np.sin(np.arctan2(d[:, 1], d[:, 0]) * 9 + 1.3))[:, None]; v2, f2, n = fill(v, f); w2 = near(v, w, v2, 1) if len(v2) != len(v) else w
        o.append((v2, f2, w2, np.zeros(len(v2))))
    return o
def head_piece(b, hands=True, sub=0, blur=0, soft=0):
    H = W[:, BI['head']] + W[:, BI['neck']]; N = W[:, BI['hand_L']] + W[:, BI['hand_R']]; o = []
    v, f, w = b.piece('body', H > .35); v, f, n = fill(v, f, sub)
    if blur:
        d = (v - b.hc) / b.hr; m = np.linalg.norm(d, axis=1, keepdims=True); fr = np.clip((d[:, 2:3] / np.maximum(m, .01) - .1) / .4, 0, 1) * np.clip((d[:, 1:2] + 1.40) / .25, 0, 1); v = v + ((b.hc + d / np.maximum(m, .01) * b.hr * np.array([.97, 1, 1.07])) - v) * fr * blur
    if soft:   # keep the profile, lose the eyes and mouth
        e = np.array([(q[i], q[(i + 1) % len(q)]) for q in f for i in range(len(q))]); e = np.vstack([e, e[:, ::-1]]); cnt = np.maximum(np.bincount(e[:, 0], minlength=len(v)), 1)[:, None]; d = (v - b.hc) / b.hr; k = (np.clip((d[:, 2] - .25) / .35, 0, 1) * np.clip((d[:, 1] + .95) / .3, 0, 1) * np.clip((.75 - d[:, 1]) / .3, 0, 1) * (1 - .55 * np.exp(-(d[:, 0] / .16) ** 2)))[:, None]
        for _ in range(soft): a = np.zeros_like(v); np.add.at(a, e[:, 0], v[e[:, 1]]); v = v * (1 - k) + a / cnt * k
    o.append((v, f, None, np.full(len(v), .5)))
    for s in ('L', 'R'):
        if hands: v, f, w = b.piece('body', W[:, BI['hand_' + s]] > .3); v, f, n = fill(v, f); o.append((v, f, None, np.full(len(v), .5)))
    return [(a, q, near(b.V[BODY], W[BODY], a, 2), p) for a, q, _, p in o]
BODY = np.array(sorted({i for f in G['body'] for i in f}))

def strands(b, style, count, seed=1, width=.00058):
    """Hair as fine ribbons, so the outline breaks up against the light."""
    r = np.random.default_rng(seed); c, R = b.hc + [0, .004, -.004], b.hr; S = 11; T = np.linspace(0, 1, S + 1); vs, fs, uv = [], [], []
    for n in range(count):
        k = r.random()
        if style == 'bob':
            # from a side parting down over the skull, then straight down to the jaw, tucked in at the tips
            ph = r.uniform(-np.pi, np.pi); fr = max(0, 1 - abs(ph) / 1.15); side = 1 if ph > -.25 else -1; th0 = r.uniform(.05, .75) * (1 if fr == 0 else .8); lay = 1.045 + .075 * k; end = r.normal(0, .010)
            phi = ph + side * fr * (1.25 - abs(ph) * .8) * np.clip(T * 1.5, 0, 1) ** 1.2; low = c[1] - R[1] * (.86 + .10 * max(0, -np.cos(ph))) + end; th = th0 + (np.pi / 2 - th0) * np.clip(T / .5, 0, 1); rr = np.sin(th) * lay; y = np.where(T < .5, c[1] + np.cos(th) * R[1] * lay, c[1] + (low - c[1]) * (T - .5) / .5); tuck = 1 - .13 * np.clip((T - .72) / .28, 0, 1) ** 2 + .05 * np.sin(np.clip((T - .45) / .4, 0, 1) * np.pi)
            wob = .0035 * np.sin(T * r.uniform(3, 8) + r.uniform(0, 6)) * T; pts = np.stack([c[0] + np.sin(phi) * R[0] * rr * tuck * 1.05 + wob, y, c[2] + np.cos(phi) * R[2] * rr * tuck + wob * .7], 1)
            if r.random() < .03: pts += (r.normal(0, 1, 3) * .016)[None] * T[:, None] ** 2
        else:
            while True:
                d = norm(r.normal(size=3))
                if d[1] > (.52 if d[2] > .45 else .12 if d[2] > .05 else -.42): break
            sweep = norm(np.array([.55, .12, .45 if d[2] > 0 else -.15]) - d * .55 * d[1]); L = (.020 + .030 * max(0, d[1]) + .014 * max(0, d[2])) * (.65 + .7 * k); v = norm(d * .75 + sweep * .75 + r.normal(size=3) * .20); bend = r.normal(size=3) * .05 + sweep * .10 - np.array([0, .05, 0]); pts = [c + d * R * .985]
            for i in range(S): v = norm(v + bend); q = pts[-1] + v * L / S; e = np.linalg.norm((q - c) / R); q = c + (q - c) * max(1, 1.0 / max(e, .2)); pts.append(q)
            pts = np.array(pts)
        t = norm(np.gradient(pts, axis=0)); sd = norm(np.cross(t, r.normal(size=3))); wd = width * (1 - .85 * T ** 2) * (.7 + .9 * r.random()); o = n * 2 * (S + 1); vs.append(np.stack([pts - sd * wd[:, None], pts + sd * wd[:, None]], 1).reshape(-1, 3)); uv.append(np.stack([np.tile([0, 1], S + 1), np.repeat(T, 2)], 1)); fs += [(o + 2 * i, o + 2 * i + 1, o + 2 * i + 3, o + 2 * i + 2) for i in range(S)]
    return np.vstack(vs), fs, np.vstack(uv)

def emit(name, b, meshes):
    """meshes: list of (object name, verts, faces, weights, part id, uv)."""
    bpy.ops.wm.read_factory_settings(use_empty=True) if False else None
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    z = lambda p: (float(p[0]), float(-p[2]), float(p[1])); arm = bpy.data.armatures.new('rig'); ao = bpy.data.objects.new('Rig', arm); bpy.context.collection.objects.link(ao); bpy.context.view_layer.objects.active = ao; bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    for i, (n, p, _) in enumerate(BONES): e = arm.edit_bones.new(n); e.head = z(b.J[i]); e.tail = z(b.J[i] + [0, .06, 0]); e.roll = 0; eb[n] = e
    for n, p, _ in BONES:
        if p: eb[n].parent = eb[p]
    bpy.ops.object.mode_set(mode='OBJECT'); tot = 0
    for n, v, f, w, part, uv in meshes:
        me = bpy.data.meshes.new(n); me.from_pydata([z(p) for p in v], [], f); me.polygons.foreach_set('use_smooth', np.ones(len(f), bool)); me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n)); tot += sum(len(q) - 2 for q in f)
        ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); y = v[:, 1] / b.h; ca.data.foreach_set('color', np.stack([np.ones(len(v)), part, y, np.ones(len(v))], 1).astype(np.float32).ravel()); me.color_attributes.active_color = ca
        li = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); ul = me.uv_layers.new(name='UV'); U = uv if uv is not None else np.stack([np.arctan2(v[:, 0], v[:, 2]) / TAU + .5, v[:, 1]], 1); ul.data.foreach_set('uv', U[li].astype(np.float32).ravel())
        o = bpy.data.objects.new(n, me); bpy.context.collection.objects.link(o); o.parent = ao; o.modifiers.new('a', 'ARMATURE').object = ao
        top = np.argsort(-w, 1)[:, :4]; tw = np.take_along_axis(w, top, 1); tw /= tw.sum(1, keepdims=True)
        gs = [o.vertex_groups.new(name=q[0]) for q in BONES]
        for i in range(len(v)):
            for a, q in zip(top[i], tw[i]):
                if q > .004: gs[a].add([i], float(q), 'REPLACE')
    export(name, export_skins=True); print(f'[{name}] {tot} tris', flush=True)

def join(ps): 
    v, f, w, q = [], [], [], []; n = 0
    for a, b, c, d in ps: v.append(a); f += [tuple(i + n for i in x) for x in b]; w.append(c); q.append(d); n += len(a)
    return np.vstack(v), f, np.vstack(w), np.concatenate(q)
def build(b, pieces, vox, tris, smooth=2, disp=None):
    v, f = remesh([(p[0], p[1]) for p in pieces], vox, tris, smooth, disp); sv = np.vstack([p[0] for p in pieces]); sw = np.vstack([p[2] for p in pieces]); sp = np.concatenate([p[3] for p in pieces])
    w = near(sv, sw, v, 6); t = kdtree.KDTree(len(sv)); [t.insert(p, i) for i, p in enumerate(sv)]; t.balance(); part = np.array([sp[t.find(p)[1]] for p in v]); return v, f, w, part

def hood(b, up=True):
    def sh(d, v):
        v = v.copy(); fr = np.clip((d[:, 2] - .55) / .3, 0, 1); v[:, 2] -= fr * .085; v[:, 1] += np.where(d[:, 1] < -.3, -.03, 0) + .012 * np.clip(d[:, 1], 0, 1); v[:, 2] -= .02 * np.clip(-d[:, 2], 0, 1); return v
    v, f = egg(b.hc + [0, .0, .008], b.hr + [.030, .032, .034], 30, sh); r = [(v, f, one(len(v), 'head'), np.zeros(len(v)))]
    v, f = egg((b.hc + b.J[BI['neck']]) / 2 + [0, -.055, -.012], np.array([.095, .10, .095]), 20); r.append((v, f, one(len(v), 'neck'), np.zeros(len(v)))); return r
def cap(b, r=.012, back=0, low=.25, part=.75, rough=0.0):
    def sh(d, v): v = v.copy(); fr = np.clip((d[:, 2] - .3) / .3, 0, 1); v[:, 1] = np.where((v[:, 1] < low * b.hr[1]) & (fr > 0), v[:, 1] * (1 - fr) + low * b.hr[1] * fr, v[:, 1]); v[:, 1] -= back * np.clip(-d[:, 1], 0, 1); return v
    v, f = egg(b.hc + [0, .006, -.008], b.hr + r, 34, sh); v = v + norm(v - b.hc) * (rough * noise3(v, np.array([34, 30, 34.]), 61))[:, None]; return (v, f, one(len(v), 'head'), np.full(len(v), part))
def bobcap(b):
    def sh(d, v): v = v.copy(); fr = np.clip((d[:, 2] - .30) / .25, 0, 1) * (d[:, 1] < .62); v[:, 1] = np.where(fr > 0, np.maximum(v[:, 1], .60 * b.hr[1] * fr + v[:, 1] * (1 - fr)), v[:, 1]); v[:, 2] -= fr * .012; k = np.clip(-d[:, 1], 0, 1); v[:, [0, 2]] *= (1 + .22 * k * (1 - k))[:, None]; return v
    v, f = egg(b.hc + [0, .004, -.006], b.hr * [1.03, 1.02, 1.03], 34, sh); return (v, f, one(len(v), 'head'), np.full(len(v), .75))
def longhair(b, L=.18):
    def sh(d, v): v = v.copy(); fr = np.clip((d[:, 2] - .25) / .3, 0, 1); v[:, 1] = np.where((v[:, 1] < .3 * b.hr[1]) & (fr > 0), v[:, 1] * (1 - fr) + .3 * b.hr[1] * fr, v[:, 1]); k = np.clip(-d[:, 1], 0, 1) * (1 - fr); v[:, 1] -= L * k; v[:, 0] *= 1 + .12 * k; return v
    v, f = egg(b.hc + [0, .004, -.012], b.hr + .02, 30, sh); w = one(len(v), 'head'); k = np.clip((b.hc[1] - .10 - v[:, 1]) / .12, 0, 1); w *= (1 - .6 * k)[:, None]; w[:, BI['chest']] += .6 * k; return (v, f, w, np.full(len(v), .75))
def collar(b, r=.074, h=.050, th=.014, tilt=-.004):
    n = b.J[BI['neck']] + [0, .012, .004]; q = lathe([(r - th * .4, 0), (r + th, 0), (r + th * 1.1, h * .5), (r + th * .7, h), (r - th * .1, h), (r - th * .5, h * .5), (r - th * .4, 0)], 26, cap=False); v = q.v.copy(); v[:, 1] += v[:, 2] * -.14; v = v * [1, 1, 1.08] + n + [0, 0, tilt]; w = one(len(v), 'neck') * .5; w[:, BI['chest']] = .5; return (v, q.f, w, np.zeros(len(v)))
def boots(b): return [(p[0], p[1], p[2], np.full(len(p[0]), .9)) for p in [(lambda v, f, w: (lambda q: (q[0] + q[2] * .012, q[1], near(b.V[BODY], W[BODY], q[0], 2)))(fill(v, f)))(*b.piece('body', W[:, BI['foot_' + s]] + W[:, BI['toe_' + s]] > .4)) for s in 'LR']]
def pad(c, r, bone, part=1.0, n=16): v, f = egg(np.asarray(c), np.asarray(r), n); return (v, f, one(len(v), bone), np.full(len(v), part))

man, woman = Body('male', 1.04, .25), Body('female', 1.0)
print('heights', man.h, woman.h, 'skirt y', V0[[i for f in G['helper-skirt'] for i in f], 1].min(), V0[[i for f in G['helper-skirt'] for i in f], 1].max(), 'hc', man.hc, man.hr)
want = lambda n: not ONLY or n in ONLY
if want('noah'):
    b = man; c = build(b, cloth(b, .024, .018, .018, skirt=.012, skirt_y=.455, flare=.02, cuff=.016) + boots(b) + [(lambda e: (e[0], e[1], one(len(e[0]), 'neck'), np.zeros(len(e[0]))))(egg(b.J[BI['neck']] + [0, .035, .006], np.array([.073, .035, .078]), 24))], .008, 34000, 2, folds(.0065))
    h = join(head_piece(b, True, 1, 0, 40)); hc = cap(b, .005, 0, .52); v, f, uv = strands(b, 'short', 11000); emit('noah', b, [('cloth', *c, None), ('skin', *h, None), ('hair', *hc, None), ('hair', v, f, one(len(v), 'head'), np.full(len(v), .75), uv)])
if want('mira'):
    b = woman; c = build(b, cloth(b, .026, .030, .008, skirt=.014, skirt_y=.25, flare=.14, cuff=0) + boots(b), .008, 34000, 2, folds(.007))
    h = join(head_piece(b, True, 1, 0, 40)); hc = bobcap(b); v, f, uv = strands(b, 'bob', 12000); emit('mira', b, [('cloth', *c, None), ('skin', *h, None), ('hair', *hc, None), ('hair', v, f, one(len(v), 'head'), np.full(len(v), .75), uv)])
if want('mira_white'):
    b = woman; sp = [pad(b.J[BI['arm_' + s]] + [0, .020, 0], [.066, .034, .064], 'clav_' + s, 0) for s in 'LR'] + [collar(b, .074, .062, .015)]
    for m in (-1, 1):
        nk = b.J[BI['neck']]; q = tube([nk + [m * .072, .030, .050], nk + [m * .080, -.05, .105], nk + [m * .052, -.17, .135], nk + [m * .012, -.31, .130], nk + [m * .010, -.50, .125]], [.021] * 60 if False else .019, 8, .03); sp.append((q.v * [1, 1, 1], q.f, one(len(q.v), 'chest'), np.zeros(len(q.v))))
    c = build(b, cloth(b, .030, .024, .020, skirt=.026, skirt_y=.235, flare=.20, cuff=.020) + sp + boots(b), .008, 30000, 3, folds(.004)); h = join(head_piece(b, True, 1, .97, 60)); hc = bobcap(b); v, f, uv = strands(b, 'bob', 5000, 1, .0008)
    emit('mira_white', b, [('cloth', *c, None), ('skin', *h, None), ('hair', *hc, None), ('hair', v, f, one(len(v), 'head'), np.full(len(v), .75), uv)])
CV, CT = .0125, 3400
def crowd(name, b, ps, tris=CT, vox=CV, d=.006): emit(name, b, [('body', *build(b, ps, vox, tris, 2, folds(d)), None)]) if want(name) else None
b = man; crowd('p_hood', b, cloth(b, .034, .027, .024) + head_piece(b)[1:] + hood(b) + boots(b))
b = Body('male', 1.0); crowd('p_coat', b, cloth(b, .030, .025, .018, skirt=.03, skirt_y=.29, flare=.16) + head_piece(b, True, 0, .93) + [cap(b, .013, 0, .42, .75, .010), collar(b, .080, .060, .018)] + boots(b))
b = woman; crowd('p_fem', b, cloth(b, .028, .022, .014, skirt=.02, skirt_y=.42, flare=.1) + head_piece(b, True, 0, .93) + [longhair(b)] + boots(b))
b = Body('male', .97, .1); crowd('p_puff', b, cloth(b, .055, .042, .022, puff=.012) + head_piece(b, True, 0, .93) + [cap(b, .018, .01, .2, 0.0)] + boots(b) + [pad(b.J[BI['neck']] + [0, .02, -.02], [.12, .05, .11], 'chest', 0, 20)])
b = Body('male', 1.07, .6)
arm = [pad(b.J[BI['arm_' + s]] + [(.03 if s == 'L' else -.03), .03, 0], [.085, .055, .085], 'clav_' + s) for s in 'LR'] + [pad(b.J[BI['shin_' + s]] + [0, -.02, .055], [.065, .10, .045], 'shin_' + s) for s in 'LR'] + [pad(b.J[BI['fore_' + s]] + [0, 0, -.02], [.055, .055, .055], 'fore_' + s) for s in 'LR']
def helm(b):
    def sh(d, v): v = v.copy(); v[:, 1] += np.where(d[:, 1] < -.45, .035, 0); v[:, 2] -= .02 * np.clip(-d[:, 1], 0, 1) * np.clip(d[:, 2], 0, 1); return v
    v, f = egg(b.hc + [0, .016, -.006], b.hr + [.056, .010, .050], 34, sh); r = [(v, f, one(len(v), 'head'), np.full(len(v), 1.0))]
    v, f = egg(b.hc + [0, -.03, .035], b.hr + [.034, -.01, .035], 26); r.append((v, f, one(len(v), 'head'), np.full(len(v), .6))); v, f = egg((b.hc + b.J[BI['neck']]) / 2 + [0, -.05, -.02], np.array([.09, .10, .09]), 18); r.append((v, f, one(len(v), 'neck'), np.zeros(len(v))))
    q = tube([b.hc + [np.sin(a) * (b.hr[0] + .052), -.075 - .02 * abs(np.cos(a)), np.cos(a) * (b.hr[2] + .052)] for a in np.linspace(.9, TAU - .9, 14)], .020, 8, 1, False); r.append((q.v, q.f, one(len(q.v), 'head'), np.full(len(q.v), .9))); q = tube([b.hc + [np.sin(a) * (b.hr[0] + .050), .030 + .01 * np.cos(a), np.cos(a) * (b.hr[2] + .058)] for a in np.linspace(-1.35, 1.35, 12)], .009, 8, 1, False); r.append((q.v, q.f, one(len(q.v), 'head'), np.full(len(q.v), 1.0))); return r
vest = [(p[0], p[1], p[2], np.full(len(p[0]), 1.0)) for p in cloth(b, .058, .004, .004)[:1]] + [collar(b, .090, .055, .024)] + [pad(b.J[BI['spine']] + [x, -.10, z], [.05, .055, .035], 'hips', .9) for x, z in ((.17, .05), (-.17, .05), (.12, -.13), (-.12, -.13), (.19, -.04))] + [pad(b.J[BI['shin_' + s]] + [0, -.22, .045], [.055, .17, .035], 'shin_' + s) for s in 'LR'] + [pad(b.J[BI['thigh_' + s]] + [.05 if s == 'L' else -.05, -.20, .03], [.06, .13, .075], 'thigh_' + s, .25) for s in 'LR']
crowd('p_riot', b, cloth(b, .036, .030, .030) + head_piece(b)[1:] + helm(b) + arm + vest + boots(b), 5200, .0115, .003)

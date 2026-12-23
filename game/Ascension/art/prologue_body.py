"""Bodies for the film's people: the MakeHuman base mesh and its shapes (CC0), stood in a natural pose. Godot space: metres, Y up, facing +Z, +X is their left.
Used by prologue_people.py. MH is a folder with base.obj, rig.default.json, weights.default.json and targets.npz (from the makehuman package on PyPI)."""
import os, json, numpy as np
MH = os.environ.get('MH', '/home/claude/w_pro/mh')
_V, _G, g = [], {}, None
for l in open(os.path.join(MH, 'base.obj')):
    if l.startswith('v '): _V.append([float(x) for x in l.split()[1:4]])
    elif l.startswith('g '): g = l.split()[1]; _G.setdefault(g, [])
    elif l.startswith('f '): _G[g].append(tuple(int(x.split('/')[0]) - 1 for x in l.split()[1:]))
V0 = np.array(_V) * 0.1; GROUP = {k: np.array([q if len(q) == 4 else (*q, q[2]) for q in f], np.int32) for k, f in _G.items() if f}
_T = np.load(os.path.join(MH, 'targets.npz'), allow_pickle=True)
def target(n):
    d = np.zeros_like(V0); d[_T[f'targets/{n}.index'].astype(int)] = _T[f'targets/{n}.vector'].astype(float) * 1e-4; return d
RIG = json.load(open(os.path.join(MH, 'rig.default.json'))); RIG = RIG.get('bones', RIG)
ORDER = []
def _add(b):
    if b in ORDER: return
    p = RIG[b]['parent']
    if p: _add(p)
    ORDER.append(b)
for b in RIG: _add(b)
BI = {b: i for i, b in enumerate(ORDER)}; PARENT = [BI[RIG[b]['parent']] if RIG[b]['parent'] else -1 for b in ORDER]
W = np.zeros((len(V0), len(ORDER)), np.float32)
for b, l in json.load(open(os.path.join(MH, 'weights.default.json')))['weights'].items():
    if l: a = np.array(l); W[a[:, 0].astype(int), BI[b]] += a[:, 1]
W /= np.maximum(W.sum(1, keepdims=True), 1e-6)
BODY = np.unique(GROUP['body'])

# the joints the game moves. *_t are the halves of upper and lower arm that share the twist, so that sleeves and wrists do not wring
JOINTS = [('hips', None, 'joint-pelvis'), ('spine', 'hips', 'joint-spine-3'), ('chest', 'spine', 'joint-spine-2'), ('neck', 'chest', 'joint-neck'), ('head', 'neck', 'joint-head')]
for s, l in (('L', 'l'), ('R', 'r')):
    JOINTS += [(f'clav_{s}', 'chest', f'joint-{l}-clavicle'), (f'arm_{s}', f'clav_{s}', f'joint-{l}-shoulder'), (f'fore_{s}', f'arm_{s}', f'joint-{l}-elbow'), (f'hand_{s}', f'fore_{s}', f'joint-{l}-hand'),
               (f'thigh_{s}', 'hips', f'joint-{l}-upper-leg'), (f'shin_{s}', f'thigh_{s}', f'joint-{l}-knee'), (f'foot_{s}', f'shin_{s}', f'joint-{l}-ankle'), (f'toe_{s}', f'foot_{s}', f'joint-{l}-foot-1')]
for s, l in (('L', 'l'), ('R', 'r')): JOINTS += [(f'armt_{s}', f'clav_{s}', f'joint-{l}-shoulder'), (f'foret_{s}', f'fore_{s}', f'joint-{l}-elbow')]
JI = {j[0]: i for i, j in enumerate(JOINTS)}
def _merge(n):
    s = '_L' if n.endswith('.L') else '_R' if n.endswith('.R') else ''
    if n.startswith(('root', 'pelvis', 'spine05')): return 'hips'
    if n.startswith(('spine04', 'spine03')): return 'spine'
    if n.startswith(('spine0', 'breast')): return 'chest'
    if n.startswith('neck'): return 'neck'
    for a, b in (('clavicle', 'clav'), ('shoulder', 'clav'), ('upperarm01', 'armt'), ('upperarm02', 'arm'), ('lowerarm01', 'fore'), ('lowerarm02', 'foret'), ('wrist', 'hand'), ('finger', 'hand'), ('metacarpal', 'hand'), ('upperleg', 'thigh'), ('lowerleg', 'shin'), ('foot', 'foot'), ('toe', 'toe')):
        if n.startswith(a): return b + s
    return 'head'
WJ = np.zeros((len(V0), len(JOINTS)), np.float32)
for b in ORDER: WJ[:, JI[_merge(b)]] += W[:, BI[b]]

def rot(x=0, y=0, z=0):
    """Degrees; turned about Z, then X, then Y, as the game does it."""
    x, y, z = np.radians([x, y, z]); cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z)
    return np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
def about(axis, deg):
    a = np.asarray(axis, float); a = a / np.linalg.norm(a); t = np.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K
unit = lambda v: np.asarray(v, float) / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)

class Human:
    """shape: {'macrodetails/caucasian-male-young': 1, ...}. V: every vertex, helpers for clothes included."""
    def __init__(s, shape, height):
        V = V0.copy()
        for n, k in shape.items(): V += target(n) * k
        b = V[BODY]; V *= height / (b[:, 1].max() - b[:, 1].min()); V[:, 1] -= V[BODY, 1].min(); s.V = V; s.height = height; s._joints()
    def _joints(s):
        cube = lambda n: s.V[np.unique(GROUP[n])].mean(0)
        s.head = np.zeros((len(ORDER), 3)); s.tail = np.zeros((len(ORDER), 3))
        for i, b in enumerate(ORDER):
            for k, o in (('head', s.head), ('tail', s.tail)):
                r = RIG[b][k]; o[i] = cube(r['cube_name']) if r['strategy'] == 'CUBE' else s.V[r['vertex_index']] if r['strategy'] == 'VERTEX' else np.mean([s.V[v] for v in r.get('vertex_indices', [0])], 0)
        s.J = np.array([cube(j[2]) for j in JOINTS])
    def solve(s, turns):
        """turns: {bone: 3x3 in world axes, relative to the parent}. Gives a 3x4 matrix per bone."""
        R = np.zeros((len(ORDER), 3, 3)); T = np.zeros((len(ORDER), 3))
        for i, b in enumerate(ORDER):
            r = turns.get(b, np.eye(3)); p = PARENT[i]; R0, T0 = (np.eye(3), np.zeros(3)) if p < 0 else (R[p], T[p]); at = R0 @ s.head[i] + T0; R[i] = R0 @ r; T[i] = at - R[i] @ s.head[i]
        return R, T
    def bend(s, turns, soft=6):
        """Pose the whole mesh, helpers and joint markers too; the flesh at the joints is smoothed so that it does not fold."""
        R, T = s.solve(turns); out = np.einsum('vb,bij,vj->vi', W, R, s.V, optimize=True) + W @ T
        if soft:   # what the rest pose loses by smoothing is put back in the frame each vertex has now
            f = np.vstack([GROUP['body'], GROUP['helper-tights']]); e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]); e = np.vstack([e, e[:, ::-1]]); e = np.unique(e[e[:, 0] != e[:, 1]], axis=0); n = np.maximum(np.bincount(e[:, 0], minlength=len(V0)), 1)[:, None]
            def sm(x):
                for _ in range(soft): a = np.zeros_like(x); np.add.at(a, e[:, 0], x[e[:, 1]]); x = np.where(a.any(1, keepdims=True), .5 * x + .5 * a / n, x)
                return x
            B = np.einsum('vb,bij->vij', W, R, optimize=True); u, _, vt = np.linalg.svd(B); B = u @ vt; d = s.V - sm(s.V); m = np.zeros(len(V0)); m[np.unique(f)] = 1; k = W[:, [i for i, b in enumerate(ORDER) if b.startswith(('finger', 'toe', 'metacarpal'))]].sum(1); m *= 1 - np.clip(k * 2, 0, 1); out = np.where(m[:, None] > 0, out * (1 - m[:, None]) + m[:, None] * (sm(out) + np.einsum('vij,vj->vi', B, d)), out)
        h = object.__new__(Human); h.V = out; h.height = s.height; h._joints(); h.turned = R; return h
    # ---- hands ----
    def fingers(s, side, curl=(6, 11, 15, 19), pip=1.7, dip=.8, spread=-1.5, thumb=(9, 12, 14), fan=(0, 0, 0, 0)):
        """Turns that curl the fingers of one hand. curl: the first joint of index to little finger, in degrees."""
        l = side.lower(); K = lambda f, k: s.V[np.unique(GROUP[f'joint-{l}-finger-{f}-{k}'])].mean(0); w = s.J[JI['hand_' + side]]; palm = unit(np.cross(K(2, 1) - w, K(5, 1) - w)) * (1 if side == 'L' else -1); t = {}   # palm: out of the back of the hand
        for f in range(2, 6):
            d = unit(K(f, 4) - K(f, 1)); ax = unit(np.cross(palm, d)); c = curl[f - 2]
            t[f'finger{f}-1.{side}'] = about(palm, (fan[f - 2] + spread * (f - 3.5)) * (1 if side == 'L' else -1)) @ about(ax, c); t[f'finger{f}-2.{side}'] = about(ax, c * pip); t[f'finger{f}-3.{side}'] = about(ax, c * dip)
        d = unit(K(1, 4) - K(1, 1)); side_ax = unit(np.cross(palm, d)); a2 = unit(np.cross(d, unit(np.cross(d, palm)) )) if False else palm
        t[f'finger1-1.{side}'] = about(side_ax, thumb[0]) @ about(palm, -thumb[0] * .6 * (1 if side == 'L' else -1)); ax = unit(np.cross(d, unit(K(2, 1) - K(1, 2)))); ax = ax if ax @ palm * (1 if side == 'L' else -1) > 0 or True else -ax
        t[f'finger1-2.{side}'] = about(ax, thumb[1]); t[f'finger1-3.{side}'] = about(ax, thumb[2]); return t
def align(a, b):
    """The smallest turn that brings direction a to direction b."""
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b
    return np.eye(3) if np.linalg.norm(v) < 1e-8 else about(v, np.degrees(np.arctan2(np.linalg.norm(v), c)))
def aim(h, s, upper, lower, back, t=None, bend=(0, 0)):
    """Point one arm: directions of the upper arm and forearm, and where the back of the hand looks. The turn of the hand is shared along the forearm, as the bones do it.
    bend: the hand against the forearm, degrees towards the palm and towards the thumb."""
    t = {} if t is None else t; S = '.' + s; k = 1 if s == 'L' else -1; l = s.lower(); sh, el, wr = h.J[JI['arm_' + s]], h.J[JI['fore_' + s]], h.J[JI['hand_' + s]]; c = t.get('clavicle' + S, np.eye(3))
    G1 = align(c @ (el - sh), upper) @ c; t['upperarm01' + S] = c.T @ G1; d2 = wr - el; G2 = align(G1 @ d2, lower) @ G1; t['lowerarm01' + S] = G1.T @ G2
    K = lambda f, q: h.V[np.unique(GROUP[f'joint-{l}-finger-{f}-{q}'])].mean(0); n = unit(np.cross(K(2, 1) - wr, K(5, 1) - wr)) * k; ax = unit(lower); n1 = G2 @ n; n1 = unit(n1 - ax * (n1 @ ax)); b = unit(np.asarray(back, float) - ax * (np.asarray(back, float) @ ax)); a = np.degrees(np.arctan2(np.cross(n1, b) @ ax, n1 @ b)); d2 = unit(d2)
    t['lowerarm02' + S] = about(d2, a * .58); w = about(d2, a * .42); th = unit(np.cross(n, d2)) * k; t['wrist' + S] = w @ about(th, bend[0] * k) @ about(n, bend[1] * k); return t
def natural(h, out=9, back=2, fore=(5, 12), palm=25, toes=8, close=5.5, shoulders=0, hands=None):
    """Standing at ease: arms hanging a little away from the body, elbows not quite straight, palms towards the thighs, fingers loose, feet under the hips."""
    t = {}; r = np.radians
    for s, k in (('L', 1), ('R', -1)):
        t['clavicle.' + s] = rot(0, 0, k * shoulders); up = [k * np.sin(r(out)), -1, -np.sin(r(back))]; lo = [k * np.sin(r(fore[0])), -1, np.sin(r(fore[1]))]
        aim(h, s, up, lo, [k * np.cos(r(palm)), 0, np.sin(r(palm))], t, (4, 0)); t['upperleg01.' + s] = rot(0, k * toes, -k * close); t['foot.' + s] = rot(0, 0, k * close); t.update(hands[s] if hands else h.fingers(s))
    return t

"""The film's people, second version. Bodies: MakeHuman (CC0), stood at ease. Clothes are sewn loose and dropped onto them (prologue_wear.py), hair is grown and
falls (prologue_hair.py), and for the shots that stay close the clothes fall a second time, onto the body as it stands in that scene ("cloth_hold", "cloth_talk").
Nobody shows a clear face: they are seen from behind, in profile against the light, hooded or in the dark.
   python3 prologue_people.py <folder for the .glb files> [names]        needs numpy and gcc
The leads (lead_he, lead_she, she_white, lead_coat) can be made in two sittings: PASS=1 dresses them, PASS=2 adds the scenes. patient lies on recliner.glb."""
import sys, os, time, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prologue_hair import *; from prologue_hair import _ear
import prologue_glb as glb
CLOTH, LEGS, SKIN, VISOR, HAIR, BOOT, HARD = 0., .25, .5, .6, .75, .9, 1.
YM, YF = 'macrodetails/caucasian-male-young', 'macrodetails/caucasian-female-young'; LIDS = {f'expression/units/caucasian/eye-{s}-closure': 1. for s in ('left', 'right')}
def body(sex, tall, muscle=0, weight=0, old=0, lids=True, **more):
    m = 'male' if sex == 'm' else 'female'; d = {f'macrodetails/caucasian-{m}-young': 1 - old, f'macrodetails/caucasian-{m}-old': old}
    if muscle: d[f'macrodetails/universal-{m}-young-maxmuscle-averageweight'] = muscle
    if weight: d[f'macrodetails/universal-{m}-young-averagemuscle-{"max" if weight > 0 else "min"}weight'] = abs(weight)
    if lids: d.update(LIDS)
    d.update({k.replace('__', '/').replace('_', '-'): v for k, v in more.items()}); return calm(Human({k: v for k, v in d.items() if v}, tall))
def calm(h):
    """The chest as it is beneath a garment: nothing shows through."""
    y = h.J[JI['neck']][1]; am = WJ[:, ARM].sum(1)
    for g in ('body', 'helper-tights'):
        f = GROUP[g]; on = np.zeros(len(h.V), bool); on[np.unique(f)] = True; S = None
        for sg in (-1, 1):
            V = h.V; q = np.nonzero(on & (V[:, 0] * sg > .03) & (V[:, 0] * sg < .17) & (V[:, 1] < y - .10) & (V[:, 1] > y - .34) & (am < .3))[0]; tip = V[q[np.argmax(V[q, 2])]]; k = np.clip(1.5 - np.linalg.norm(V - tip, axis=1) / .028, 0, 1) * on; h.V = V + (spread(V, f, 30, .5) - V) * k[:, None]
    return h

class Person:
    def __init__(s, name, h, pose=None): s.name, s.h = name, h; s.n = h.bend(pose or natural(h)); s.bits = []; s.solid = []; s.t0 = time.time()
    def weights(s, v, even=0, f=None):
        i, b, _ = closest(v, s.n.V, GROUP['body']); w = sample(WJ, i, b); return spread(w, f, even) if even and f is not None else w
    def add(s, mat, v, f, part, w=None, uv=None, wear=None, even=0, n=None, tan=None, solid=True, thin=None, shade=1.0):
        """f: faces of four. solid: it throws shade on the rest."""
        w = s.weights(v, even, f) if w is None else w; s.bits.append(dict(mat=mat, v=v, f=f, part=np.broadcast_to(part, len(v)).astype(float), w=w, uv=uv, a=np.zeros(len(v)) if wear is None else wear, n=n, tan=tan, shade=np.broadcast_to(shade, len(v)).astype(float)))
        if solid: s.solid.append((v, f))
        return s
    def wear(s, mat, g, part=CLOTH, lip=(.0045, .016), smooth=0, even=26, tail=0):
        """Put a fallen garment on: smoothed, with a turned edge at every opening."""
        v, f, w = g.x, g.f, g.w / np.maximum(g.w.sum(1, keepdims=True), 1e-9)   # a garment moves with the limb it was cut for, not with whatever hangs beside it
        if tail: k = np.clip((s.n.J[0][1] - .06 - v[:, 1]) / .22, 0, 1)[:, None] * tail; hip = np.zeros_like(w); hip[:, JI['hips']] = 1; w = w * (1 - k) + hip * k
        for _ in range(smooth): v, f, w = finer(v, f, w)
        w = spread(w, f, even * (1 + smooth)); fold = cavity(v, f)
        if lip:
            for l in rim(f):
                v, f, (w, fold) = turn_in(v, f, l, lip, (w, fold))
        for v0, f0 in getattr(s, 'cover', []):   # what this piece hides of the ones beneath is not drawn
            for b in s.bits:
                if b['v'] is v0:
                    h = rays(b['v'] + facing(b['v'], b['f']) * .0005, facing(b['v'], b['f']), .10, v, f) < .099; bare = ~h
                    for _ in range(3): on = np.zeros(len(h), bool); on[b['f'][bare[b['f']].any(1)].ravel()] = True; bare = on
                    b['f'] = b['f'][bare[b['f']].all(1)]
        s.cover = getattr(s, 'cover', []) + [(v, f)]; s.add(mat, v, f, part, w, wear=np.clip(.5 + fold, 0, 1)); g.bit = s.bits[-1]; g.how = (smooth, lip); return s
    def flesh(s, fine=0, soft=0, keep=None, mat='skin', scalp=True, hide=True, teeth=False):
        """What the clothes leave bare."""
        V = s.n.V; f = GROUP['body']; nn = facing(V, f); on = np.zeros(len(V), bool)
        if hide and getattr(s, 'cover', None):
            o = 0; cv, cf = [], []
            for v, q in s.cover: cv.append(v); cf.append(q + o); o += len(v)
            d = rays(V[BODY] + nn[BODY] * .0005, nn[BODY], .10, np.vstack(cv), np.vstack(cf)); bare = np.zeros(len(V), bool); bare[BODY] = d > .099
        else: bare = np.ones(len(V), bool)
        if keep is not None: bare &= keep
        for _ in range(2): on[:] = False; on[f[bare[f].any(1)].ravel()] = True; bare = on.copy()
        g = f[bare[f].all(1)]; sc = Scalp(s.n); line = sc.line(V); hd = WJ[:, JI['head']] > .5; ear = np.zeros(len(V)); ear[_ear()] = 1; fing = W[:, [i for i, b in enumerate(ORDER) if b.startswith('finger')]].sum(1); thin = np.clip(ear + fing, 0, 1); dark = np.clip(line / .008 + .5, 0, 1) * hd * (1 - ear) if scalp else np.zeros(len(V))
        P = V
        if soft: k = face_mask(sc, V) * hd; P = V.copy(); q = spread(P, f, soft, .5); P = V + (q - V) * k[:, None]
        v, g, w, th, dk = compact(P, g, WJ, thin, dark)
        for _ in range(fine): v, g, w, th, dk = finer(v, g, w, th, dk)
        return s.add(mat, v, g, SKIN, w, wear=th, shade=1 - .9 * dk)
    def hair(s, c, width=.0007, tip=.25, mat='hair', solid=False):
        v, f, uv, r, t = ribbons(c, width, tip=tip); w = np.zeros((len(v), len(JOINTS))); w[:, JI['head']] = 1; n = unit(v - Scalp(s.n).c); n = unit(n - t * (n * t).sum(1, keepdims=True)); return s.add(mat, v, f, HAIR, w, uv, r, n=n, tan=t, solid=solid)
    # ---- clothes for one scene: the same garment, fallen again onto the body as it stands in that scene, and carried back to the resting pose ----
    def scene(s, g, name, clip, t0, t1, collars=(), under=(), seconds=1.0, **kw):
        """name: what the mesh is called after its garment ("cloth_talk"). The body goes from standing at ease into the clip at t0 and on to t1, and the cloth follows."""
        n, J = s.n, s.n.J; trs = lambda q, pts, w: carry(pts, w, *stand(J, clip, t0 + (t1 - t0) * max(0, (q - .5) / .5), min(1, q / .5) ** 2 * (3 - 2 * min(1, q / .5)))); lay = [(u.x, u.w, u.f, .005) for u in under]; B = GROUP['body']; bw = WJ
        path = lambda q: np.vstack([trs(q, n.V, bw)] + [trs(q, x, w) for x, w, _, _ in lay]); soft, stiff = kw.pop('soft', (1e-8, 2e-5, 6e-4)), kw.pop('stiff_edge', 0); b = np.full(len(g.v), soft[2])
        if stiff:
            for k, d in g.near.items(): b = b * (1 - np.exp(-(d / .025) ** 2) * stiff)
        X = drop(g.x, g.f, np.ones(len(g.x)), lambda a_, b_, kind: g.lengths(a_, b_, kind), (soft[0], soft[1], b), n.V, n.V, B, .004, move=seconds, rest=.25, under=[(x, x, f, t) for x, _, f, t in lay], path=path, **kw); GP = stand(J, clip, t1, 1)
        smooth, lip = g.how; v, f = X, g.f
        for _ in range(smooth): v, f = finer(v, f)
        fold = cavity(v, f)
        for l in rim(f) if lip else (): v, f, (fold,) = turn_in(v, f, l, lip, (fold,))
        b0 = g.bit; assert len(v) == len(b0['v']); R = back(v, b0['w'], *GP); s.bits.append(dict(b0, base=b0, mat=b0['mat'] + '_' + name, v=R, a=np.clip(.5 + fold, 0, 1), posed=GP, solid=False))
        keep = g.x; g.x = X
        for bit, how in collars: V = band(g, n, *how)[0]; s.bits.append(dict(bit, base=bit, mat=bit['mat'] + '_' + name, v=back(V, bit['w'], *GP), posed=GP))
        g.x = keep; return s
    def write(s, out, rays_n=40, one=None):
        """one: put everything under a single material, for crowds."""
        o = 0; sv, sf = [], []
        for v, f in s.solid: sv.append(v); sf.append(tri(f) + o); o += len(v)
        sv, sf = np.vstack(sv), np.vstack(sf); D = fib(rays_n); ms = {}; hgt = s.h.height
        for b in s.bits:
            v, f = b['v'], b['f']; n = b['n'] if b['n'] is not None else facing(v, f)
            if b.get('posed'): Vp = carry(v, b['w'], *b['posed']); alt = {id(x['base']): x for x in s.bits if x.get('posed') is b['posed']}; Sp = np.vstack([carry(alt.get(id(q), q)['v'], q['w'], *b['posed']) for q in s.bits if any(q['v'] is x for x, _ in s.solid)]); a = shut_in(Vp, facing(Vp, f), Sp, sf, D)
            elif b['part'][0] != HAIR and rays_n: a = shut_in(v, n, sv, sf, D)
            else: a = np.ones(len(v))
            col = np.stack([a * b['shade'], b['part'], np.clip(v[:, 1] / hgt, 0, 1), b['a']], 1); k = one or b['mat']; ms.setdefault(k, []).append(dict(v=v, f=glb.quads_ccw(v, f), n=n, col=col, uv=b['uv'] if b['uv'] is not None else np.stack([v[:, 0] + v[:, 2], v[:, 1]], 1), w=b['w'], tan=b['tan']))
        L = []
        for k, l in ms.items():
            o = 0; F = []
            for m in l: F.append(m['f'] + o); o += len(m['v'])
            L.append(dict(name=k, f=np.vstack(F), **{q: np.concatenate([m[q] for m in l]) for q in ('v', 'n', 'col', 'uv', 'w')}, tan=np.concatenate([m['tan'] for m in l]) if all(m['tan'] is not None for m in l) else None))
        t, b = glb.write(os.path.join(out, s.name + '.glb'), s.n.J, L); print(f'[{s.name}] {t} triangles, {b / 1e6:.1f} MB, {time.time() - s.t0:.0f} s, height {s.n.V[BODY, 1].max():.2f}', flush=True); np.savez_compressed(os.path.join(out, s.name + '_look.npz'), **{f'{i}_{q}': m[q] for i, m in enumerate(L) for q in ('v', 'f', 'col')}); return s
def fib(n): i = np.arange(n) + .5; p = np.arccos(np.sqrt(1 - i / n)); t = np.pi * (1 + 5 ** .5) * i; return np.stack([np.sin(p) * np.cos(t), np.sin(p) * np.sin(t), np.cos(p)], 1)
def shut_in(v, n, sv, sf, D, far=.22):
    t = unit(np.cross(n, [.31, .92, .23])); b = np.cross(n, t); a = np.zeros(len(v))
    for d in D: a += np.minimum(rays(v + n * .0025, t * d[0] + b * d[1] + n * d[2], far, sv, sf, .03) / far, 1) ** .7
    return a / len(D)
def cavity(v, f, k=5): n = facing(v, f); q = spread(v, f, k); return np.clip(((v - q) * n).sum(1) / .004, -1, 1) * .5
def turn_in(v, f, l, lip, more):
    n = facing(v, f); e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]); e = np.vstack([e, e[:, ::-1]]); on = np.zeros(len(v), bool); on[l] = True; q = e[on[e[:, 0]] & ~on[e[:, 1]]]; inn = np.zeros((len(v), 3)); c = np.zeros(len(v)); np.add.at(inn, q[:, 0], v[q[:, 1]] - v[q[:, 0]]); np.add.at(c, q[:, 0], 1); d = unit(inn[l] / np.maximum(c[l], 1)[:, None]); d = unit(d + np.roll(d, 1, 0) + np.roll(d, -1, 0)); nl = unit(n[l] + np.roll(n[l], 1, 0) + np.roll(n[l], -1, 0))
    r1 = v[l] - nl * lip[0] - d * .001; r2 = r1 + d * lip[1]; o = len(v); m = len(l); v = np.vstack([v, r1, r2]); i = np.arange(m); j = (i + 1) % m; g = np.vstack([np.stack([l[j], l[i], o + i, o + j], 1), np.stack([o + j, o + i, o + m + i, o + m + j], 1)]); return v, np.vstack([f, g]).astype(np.int32), tuple(np.concatenate([x, x[l], x[l]]) for x in more)
def face_mask(sc, V): d = (V - sc.c) / sc.r; return np.clip((d[:, 2] - .30) / .35, 0, 1) * np.clip((d[:, 1] + 1.15) / .3, 0, 1) * np.clip((.62 - d[:, 1]) / .3, 0, 1)

def trousers(p, ease=(.016, .032), waist=1.06, hem=.070, slack=.045, fine=1, soft=(1e-8, 2e-5, 3e-4), **kw):
    """Legs and seat, held at the waist."""
    h = p.h; k = h.height / 1.8; V = h.V; f = GROUP['helper-tights']; c = V[f].mean(1); am = WJ[:, ARM].sum(1)[f].mean(1); keep = (c[:, 1] < waist * k) & (c[:, 1] > hem * k) & (am < .3); v, g, w = compact(V, f[keep], WJ); L = rim(g)
    for l in L: m = v[l].mean(0); v[l, 1] = waist * k if m[1] > .6 else hem * k
    for _ in range(fine): v, g, w = finer(v, g, w)
    y = v[:, 1] / k; e = np.interp(y, [.08, .45, .8, 1.05], [ease[1], ease[1] * .9, ease[0], .010]); n = facing(v, g); q = spread(v + n * e[:, None], g, 8); d = ((q - v) * n).sum(1); q += n * np.maximum(.006 - d, 0)[:, None]; gl = Wear(p.h, p.n); gl.v, gl.f, gl.w = q, g, w; gl.arm = np.zeros(len(q)); im = np.ones(len(q)); top = q[:, 1] > (waist - .035) * k; im[top] = 0
    def L_(a, b, kind): e = q[a] - q[b]; l = np.linalg.norm(e, axis=1); c = (e[:, 1] / np.maximum(l, 1e-9)) ** 2; return l * (1 + slack * c)
    gl.x = drop(q, g, im, L_, soft, h.V, p.n.V, GROUP['body'], .004, pin=top.astype(np.int32), under=getattr(p, 'under', []), **kw); return gl
def over(*g): return [(q.v, q.x, q.f, .005) for q in g]
def boots(p, up=.13, sole=.022):
    """Plain ankle boots: the feet in a thick skin, with a sole and a small heel."""
    f = GROUP['helper-tights']; c = p.n.V[f].mean(1); k = f[(c[:, 1] < up) & (WJ[:, LEG].sum(1)[f].mean(1) > .8)]
    def shell(V):
        v, g, w = compact(V, k, WJ); v, g, w = finer(v, g, w); n = facing(v, g); q = spread(v + n * .009, g, 7); q[:, 1] = np.where(q[:, 1] < .02, .0, q[:, 1]); low = np.clip((.035 - v[:, 1]) / .03, 0, 1); q += n * [1, 0, 1] * (low * .004)[:, None]; q[:, 1] = np.maximum(q[:, 1], .004) - sole * low; return q, g, w
    q, g, w = shell(p.n.V); p.under = [(shell(p.h.V)[0], q, g, .003)]; p.add('boots', q, g, BOOT, w); p.cover = getattr(p, 'cover', []) + [(q, g)]; return p
def collar(p, g, rows, front=.35, mat='cloth', part=CLOTH, open_=.4, even=0):
    """Turn the neck of a garment into a collar. rows: (up, out) from the seam. front: how far it stays open in front, in radians."""
    V, q = band(g, p.n, rows, front, open_, even); p.add(mat, V, q, part, p.weights(V), wear=np.full(len(V), .5)); return p.bits[-1], (rows, front, open_, even)
def band(g, n, rows, front, open_, even):
    v, f = g.x, g.f; l = next(l for l in rim(f) if v[l].mean(0)[1] > n.height * .7 and abs(v[l].mean(0)[0]) < .12); r = v[l]; c = r.mean(0); o = r - c; o[:, 1] = 0; o = unit(o); [o := unit(o + np.roll(o, 1, 0) + np.roll(o, -1, 0)) for _ in range(4)]; r = r.copy()
    for _ in range(8): r = r * .5 + (np.roll(r, 1, 0) + np.roll(r, -1, 0)) * .25
    a = np.arctan2(o[:, 0], o[:, 2]); k = np.clip((np.abs(a) - front) / .5, 0, 1); k = (k * k * (3 - 2 * k))[:, None]; R = [r - [0, .024, 0] - o * .002, r - [0, .005, 0] + o * .0006]
    for up, out in rows: R.append(r + [0, 1, 0] * (up * (open_ + (1 - open_) * k)) + o * out)
    m = len(l); V = np.vstack(R); i = np.arange(m); j = (i + 1) % m; q = np.vstack([np.stack([b * m + j, b * m + i, (b + 1) * m + i, (b + 1) * m + j], 1) for b in range(len(R) - 1)]).astype(np.int32)
    if (facing(V, q)[2 * m:3 * m] * o).sum() < 0: q = q[:, ::-1]
    return (spread(V, q, even) if even else V), q
# ---- the game's own way of moving a body, for scenes ----
MOVES = None
def stand(J, clip, t, k=1.0):
    """How every joint is turned and where it is, at a moment of a clip (moves.json), k of the way from standing at ease. Hips stay in place."""
    global MOVES
    if MOVES is None:
        import json; MOVES = json.load(open(os.environ.get('MOVES') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '../assets/models/prologue/moves.json')))
    import base64; c = MOVES['clips'][clip]; N = len(JOINTS); q = np.frombuffer(base64.b64decode(c['q']), '<i2').reshape(c['n'], N, 4) / 32767.; f = np.clip(t * c['fps'], 0, c['n'] - 1.001); i = int(f); u = q[i] * (1 - f + i) + q[i + 1] * (f - i) * np.where((q[i] * q[i + 1]).sum(1) < 0, -1, 1)[:, None]; u = u * np.where(u[:, 3] < 0, -1, 1)[:, None]; u = u * k + np.array([0, 0, 0, 1.]) * (1 - k); x, y, z, w = (u / np.linalg.norm(u, axis=1, keepdims=True)).T
    L = np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], 1).reshape(N, 3, 3); G = np.zeros((N, 3, 3)); P = np.zeros((N, 3)); par = [JI[j[1]] if j[1] else -1 for j in JOINTS]; done = set()
    while len(done) < N:
        for i in range(N):
            if i in done or (par[i] >= 0 and par[i] not in done): continue
            if par[i] < 0: G[i], P[i] = L[i], J[i]
            else: G[i] = G[par[i]] @ L[i]; P[i] = P[par[i]] + G[par[i]] @ (J[i] - J[par[i]])
            done.add(i)
    return G, P - np.einsum('jab,jb->ja', G, J)
def four(w): t = np.argsort(-w, 1)[:, :4]; q = np.zeros_like(w); np.put_along_axis(q, t, np.take_along_axis(w, t, 1), 1); return q / np.maximum(q.sum(1, keepdims=True), 1e-9)
def carry(v, w, G, T): w = four(w); return np.einsum('vab,vb->va', np.einsum('vj,jab->vab', w, G, optimize=True), v) + w @ T
def back(v, w, G, T): w = four(w); M = np.einsum('vj,jab->vab', w, G, optimize=True); return np.linalg.solve(M, (v - w @ T)[..., None])[..., 0]
def neck_rim(p, v, f): return next(l for l in rim(f) if v[l].mean(0)[1] > p.h.height * .7 and abs(v[l].mean(0)[0]) < .1)
def hood(p, g, ease=.022, mat='cloth', lean=212):
    """A hood, up: arches that start at the neck of the garment and lean further back one after the other, over the head and down to the nape. Then let go."""
    v, f = g.x, g.f; l = neck_rim(p, v, f); r = v[l]; c = r.mean(0); a = np.arctan2(r[:, 0] - c[0], r[:, 2] - c[2]); sc = Scalp(p.n); m, K = 27, 14; order = lambda q: r[q][np.argsort(np.abs(a[q]))]; at = lambda q, u: np.stack([np.interp(u, np.linspace(0, 1, len(q)), q[:, i]) for i in range(3)], 1); u = np.linspace(.10, 1, m); s_ = np.linspace(0, 1, m); L, R = at(order(a >= 0), u), at(order(a < 0), u); L, R = (L, R) if L[m // 2, 0] > R[m // 2, 0] else (R, L)
    t = np.radians(60 + (lean - 60) * s_); rr = sc.r + [0, .030, .034]; ap = np.stack([np.zeros(m), sc.c[1] + rr[1] * np.sin(t), sc.c[2] + rr[2] * np.cos(t)], 1); ap[:, 1] = np.maximum(ap[:, 1], c[1] + .012 + .02 * (1 - s_)); wide = (sc.r[0] + .036) * np.interp(s_, [0, .5, .8, 1], [1, 1, .72, 0]); k = np.linspace(0, 1, K)[:, None]; half = lambda P, sg: np.stack([(1 - k) ** 3 * P[i] + 3 * (1 - k) ** 2 * k * (P[i] + [sg * .030, max(.01, ap[i, 1] - P[i, 1]) * .55, 0]) + 3 * (1 - k) * k ** 2 * (ap[i] + [sg * wide[i] * 1.12, -.004, 0]) + k ** 3 * ap[i] for i in range(m)]); G = np.concatenate([half(L, 1), half(R, -1)[:, -2::-1]], 1); K = G.shape[1]
    V = G.reshape(-1, 3); ix = np.arange(m * K).reshape(m, K); q = np.stack([ix[:-1, :-1], ix[:-1, 1:], ix[1:, 1:], ix[1:, :-1]], -1).reshape(-1, 4).astype(np.int32); q = q[:, ::-1] if (facing(V, q) * (V - sc.c)).sum() < 0 else q; edge = np.zeros(len(V), bool); edge[ix[:, 0]] = edge[ix[:, -1]] = True; h_ = K // 2; V[ix[-1, :h_]] = (V[ix[-1, :h_]] + V[ix[-1, :h_:-1]]) / 2; to = np.arange(len(V)); to[ix[-1, :h_:-1]] = ix[-1, :h_]; V, q, edge = compact(V, to[q].astype(np.int32), edge)   # the seam from the crown to the neck
    for _ in range(4): i, b, d = closest(V, p.n.V, GROUP['body']); n = unit(V - sample(p.n.V, i, b)); V = np.where(((d < ease) & ~edge)[:, None], V + n * (ease - d)[:, None], V); V = np.where(edge[:, None], V, V * .6 + spread(V, q, 1) * .4)
    im = np.where(edge, 0., 1.); L0 = lambda a, b, k: np.linalg.norm(V[a] - V[b], axis=1) * 1.02; X = drop(V, q, im, L0, (1e-8, 1e-5, 1.5e-4), p.n.V, p.n.V, GROUP['body'], .012, move=.05, rest=1.0, sub=12, friction=.5, self=.005)
    X, q = finer(X, q); i, b, _ = closest(X, p.n.V, GROUP['body']); w = spread(sample(WJ, i, b), q, 24); up = np.clip((X[:, 1] - c[1] - .02) / .10, 0, 1)[:, None]; hd = np.zeros_like(w); hd[:, JI['head']] = 1; w = w * (1 - up) + hd * up; fold = cavity(X, q)
    for o in rim(q): X, q, (w, fold) = turn_in(X, q, o, (.006, .012), (w, fold))
    return p.add(mat, X, q, CLOTH, w, wear=np.clip(.5 + fold, 0, 1))
def slip(p, front=1.292, back=1.185, waist=1.02, tail=.50, flare=.42, ease=(.006, .020), fine=2, strap=.074):
    """A plain evening dress on two thin straps: bare shoulders and back."""
    k = p.h.height / 1.68; V = p.h.V; f = GROUP['helper-tights']; c = V[f].mean(1); am = WJ[:, ARM].sum(1); zc = p.h.J[JI['chest']][2]; line = lambda q: (back + (front - back) * np.clip((q[:, 2] - zc) / .09 + .35, 0, 1) - .06 * np.exp(-(q[:, 0] / .05) ** 2) * (q[:, 2] > zc)) * k; hem = waist * k
    keep = (c[:, 1] > hem) & (c[:, 1] < line(c)) & (am[f].mean(1) < .45); v, g, w = compact(V, f[keep], WJ); g = biggest(v, g); v, g, w = compact(v, g, w)
    for l in rim(g): m = v[l].mean(0); v[l, 1] = hem if m[1] < hem + .05 else line(v[l])
    l = min(rim(g), key=lambda l: v[l].mean(0)[1]); ctr = v[l].mean(0); r = (v[l] - ctr) * [1, 0, 1]; n = int(round_(tail / .032)); rows = [l]; base = len(v); add = []
    for q in range(1, n + 1): y = tail * q / n; hipw = 1 + flare * min(1, y / .26) * .75 + flare * .4 * max(0, y - .26); add.append(ctr + r * hipw - [0, y, 0]); rows.append(np.arange(len(l)) + base + (q - 1) * len(l))
    v = np.vstack([v] + add); w = np.vstack([w] + [w[l]] * n); g = np.vstack([g] + [np.stack([a, b, np.roll(b, -1), np.roll(a, -1)], 1) for a, b in zip(rows[:-1], rows[1:])]).astype(np.int32)
    for _ in range(fine): v, g, w = finer(v, g, w)
    n = facing(v, g); up = np.clip((v[:, 1] - hem) / .16, 0, 1); e = ease[1] * (1 - up) + ease[0] * up; q = spread(v + n * e[:, None], g, 6); d = ((q - v) * n).sum(1); q += n * np.maximum(.003 - d, 0)[:, None]; top = np.zeros(len(q), bool); tl = max(rim(g), key=lambda l: q[l].mean(0)[1]); top[tl] = True; near = _near(q, q[tl]); im = np.where(near < .012, 0., 1.); gl = Wear(p.h, p.n); gl.v, gl.f, gl.w = q, g, w; gl.arm = np.zeros(len(q))
    def L_(a, b, kind): x = q[a] - q[b]; l = np.linalg.norm(x, axis=1); c = (x[:, 1] / np.maximum(l, 1e-9)) ** 2; return l * (1 + .012 * c)
    gl.x = drop(q, g, im, L_, (1e-8, 3e-5, 2.5e-3), p.h.V, p.n.V, GROUP['body'], .003, pin=(im == 0).astype(np.int32), rest=2.0, sub=18, friction=.25, self=.006, damp=.8); p.wear('cloth', gl, lip=(.002, .008), even=14, tail=.5)
    for s in (-1, 1):   # straps, laid over the shoulders by feeling for the skin from outside
        x0 = s * strap * k; o = np.array([x0, p.n.J[JI['arm_L']][1] - .075, p.n.J[JI['chest']][2] + .004]); t = np.linspace(-.12, np.pi + .30, 46); D = np.stack([np.zeros(46), np.sin(t), np.cos(t)], 1); far = .35; dist = rays(o + D * far, -D, far, p.n.V, GROUP['body']); P = o + D * (far - dist + .0022)[:, None]; top_y = lambda z: np.interp(z, [-.2, o[2] - .02, o[2] + .02, .3], [back * k - .012, back * k, front * k, front * k - .012]); ok = P[:, 1] > np.where(P[:, 2] > o[2], front * k - .022, back * k - .022); P = P[ok]; P[:, 0] += s * .010 * np.sin(np.linspace(0, np.pi, len(P))); wd = np.array([-.0042, 0, .0042]); VV = (P[:, None] + np.stack([wd, np.zeros(3), np.zeros(3)], 1)[None]).reshape(-1, 3); ix = np.arange(len(P) * 3).reshape(-1, 3); q = np.vstack([np.stack([ix[:-1, i], ix[:-1, i + 1], ix[1:, i + 1], ix[1:, i]], 1) for i in range(2)]).astype(np.int32); p.add('cloth', VV, q if (facing(VV, q) * (VV - o)).sum() > 0 else q[:, ::-1], CLOTH, wear=np.full(len(VV), .5))
    return p
def biggest(v, f):
    """Only the largest connected piece."""
    lab = np.arange(len(v)); e = edges(f)
    while True:
        n = lab.copy(); np.minimum.at(n, e[:, 0], lab[e[:, 1]]); np.minimum.at(n, e[:, 1], lab[e[:, 0]])
        if (n == lab).all(): break
        lab = n
    k = np.bincount(lab[f[:, 0]]).argmax(); return f[lab[f[:, 0]] == k]
from prologue_wear import _near
def cap_on(p, r=.010, low=.012, part=HAIR, rough=.004, seed=2, mat='hair', shift=(0, 0, 0)):
    """A close cover for the skull: hair as one mass, or a knitted hat."""
    sc = Scalp(p.n); V = p.n.V; f = GROUP['body']; hd = WJ[:, JI['head']] > .5; k = f[(sc.line(V)[f].mean(1) > -low) & hd[f].all(1)]; v, g, w = compact(V, k, WJ); v, g, w = finer(v, g, w); v = spread(v, g, 6); n = sc.out(v); rn = np.random.default_rng(seed); z = sum(np.sin(v @ rn.normal(0, 60 * 1.7 ** i, 3) + rn.uniform(0, 6)) * .5 ** i for i in range(4)); v = v + n * (r + rough * z)[:, None] + shift; p.cover = getattr(p, 'cover', []); return p.add(mat, v, g, part, w)

ALL = {}
def person(f): ALL[f.__name__] = f; return f
def crowd(p, out): return p.write(out, 28, 'body')
def upper(p): f = GROUP['body']; return f[p.n.V[f].mean(1)[:, 1] > p.h.height * .72]
class Later(Exception): pass
def kept(out, name, make):
    """Heavy people are made in two sittings: PASS=1 stops when the clothes hang, PASS=2 goes on from there with the scenes."""
    import pickle; f = os.path.join(out, name + '.pkl')
    if os.environ.get('PASS') == '2': r = pickle.load(open(f, 'rb')); r[0].t0 = time.time(); return r
    r = make(); pickle.dump(r, open(f, 'wb'))
    if os.environ.get('PASS') == '1': print(f'[{name}] dressed, {time.time() - r[0].t0:.0f} s', flush=True); raise Later
    return r
def tops(p, g, t, bit, scenes, **kw):
    for name, clip, a, b in scenes: p.scene(g, name, clip, a, b, [bit], [t], **kw)
@person
def lead_he(out):
    def make():
        p = Person('lead_he', body('m', 1.82, .30)); boots(p); t = trousers(p); p.wear('legs', t, LEGS); g = Wear(p.h, p.n).top(hem=.95, cuff=1.0, neck=(.030, .40), ease=(.030, .019), slack=(.06, .08), rib=(.30, .10, .10)).fall(stiff_edge=.7, self=.009, under=over(t)); p.wear('cloth', g, smooth=1); c = collar(p, g, [(.004, .0035), (.012, .0045), (.020, .0035), (.024, .000), (.020, -.003), (.004, -.004)], front=-1, open_=1); p.flesh(1); p.hair(messy(Scalp(p.n), p.n.V, upper(p))); return p, t, g, c
    p, t, g, c = kept(out, 'lead_he', make); tops(p, g, t, c, [('talk', 'talk_he', 4.9, 5.9), ('touch', 'touch_he', .1, .9), ('hold', 'hold_he', .1, 1.2)], stiff_edge=.7, self=.009); return p.write(out)
@person
def lead_she(out):
    def make():
        p = Person('lead_she', body('f', 1.68, 0, -.35)); t = trousers(p, ease=(.014, .028), hem=.088, slack=.03); p.wear('legs', t, LEGS, smooth=1); g = Wear(p.h, p.n).top(hem=.86, cuff=1.05, neck=(.020, .40), ease=(.042, .024), slack=(.035, .085), rib=(.30, .16, .04), close=.35).fall(soft=(1e-8, 1.2e-5, 1.2e-4), stiff_edge=.6, self=.009, under=over(t)); p.wear('cloth', g, smooth=1, lip=(.006, .018))
        c = collar(p, g, [(.005, .0040), (.016, .0055), (.027, .0045), (.031, .000), (.026, -.0045), (.006, -.006)], front=-1, open_=1, even=1); p.flesh(1); p.hair(bob(Scalp(p.n), p.n.V, upper(p), n=9500, clear=.040, steps=9, lift=.22, wave=.004, soft=2.2e-8), .00095); return p, t, g, c
    p, t, g, c = kept(out, 'lead_she', make); tops(p, g, t, c, [('talk', 'talk_she', 4.9, 5.9), ('hold', 'hold_she', .1, 1.2)], soft=(1e-8, 1.2e-5, 1.2e-4), stiff_edge=.6, self=.009); return p.write(out)
@person
def she_white(out):
    """The same woman on the stage: a plain white coat, buttoned to the neck."""
    def make():
        p = Person('she_white', body('f', 1.68, 0, -.35)); boots(p, up=.11, sole=.020); t = trousers(p, ease=(.012, .020), hem=.066, slack=.03, soft=(1e-8, 1e-5, 6e-5)); p.wear('legs', t, LEGS, smooth=1); g = Wear(p.h, p.n).top(hem=.90, cuff=1.0, neck=(.032, .40), ease=(.024, .017), slack=(.008, .035), tail=.34, flare=.30, even=18).fall(soft=(1e-8, 5e-6, 3e-5), stiff_edge=.5, friction=.6, self=.008, under=over(t)); p.wear('cloth', g, smooth=1, tail=.6)
        c = collar(p, g, [(.008, .0030), (.020, .0036), (.032, .0036), (.040, .0030), (.0425, .0010), (.040, -.0014), (.020, -.0020)], front=.02, open_=.93); p.flesh(1); p.hair(bob(Scalp(p.n), p.n.V, upper(p), n=9500, clear=.046, steps=9, lift=.22, wave=.003, soft=2.2e-8), .00095); return p, t, g, c
    p, t, g, c = kept(out, 'she_white', make); tops(p, g, t, c, [('desk', 'desk', .5, 1.6)], soft=(1e-8, 5e-6, 3e-5), stiff_edge=.5, friction=.6, self=.008); return p.write(out)
@person
def lead_coat(out):
    """The one in the long coat, for the shots that stay with him: the megaphone, the torch in the hall, the round in the ward."""
    def make():
        p = Person('lead_coat', body('m', 1.80, .1, .1)); boots(p); t = trousers(p); p.wear('legs', t, LEGS, smooth=1); g = Wear(p.h, p.n).top(hem=.96, cuff=1.02, neck=(.038, .42), ease=(.040, .026), slack=(.02, .05), tail=.42, flare=.24, even=18).fall(soft=(1e-8, 1e-5, 5e-5), friction=.6, self=.009, under=over(t)); p.wear('cloth', g, smooth=1, tail=.5)
        c = collar(p, g, [(.014, .004), (.030, .004), (.040, .008), (.040, .016), (.028, .026), (.006, .034), (-.014, .040)], even=2); p.flesh(1); p.hair(messy(Scalp(p.n), p.n.V, upper(p), n=9000), .0008); return p, t, g, c
    p, t, g, c = kept(out, 'lead_coat', make); tops(p, g, t, c, [('horn', 'horn', .3, 1.2), ('torch', 'torch', .2, .7), ('walk', 'walk_b', .2, .7)], soft=(1e-8, 1e-5, 5e-5), friction=.6, self=.009); return p.write(out)
@person
def p_coat(out):
    p = Person('p_coat', body('m', 1.80, .1, .1)); boots(p); t = trousers(p); p.wear('legs', t, LEGS); g = Wear(p.h, p.n).top(hem=.96, cuff=1.02, neck=(.038, .42), ease=(.042, .034), slack=(.02, .06), tail=.40, flare=.22, even=18).fall(soft=(1e-8, 1e-5, 6e-5), friction=.6, self=.009, under=over(t)); p.wear('cloth', g, tail=.5); collar(p, g, [(.014, .004), (.030, .004), (.040, .008), (.040, .016), (.028, .026), (.006, .034), (-.014, .040)], even=2); p.flesh(0, 14); p.hair(messy(Scalp(p.n), p.n.V, upper(p), n=1300, locks=140, steps=5), .0034); return crowd(p, out)
@person
def p_hood(out):
    p = Person('p_hood', body('m', 1.84, .35)); boots(p); t = trousers(p); p.wear('legs', t, LEGS); g = Wear(p.h, p.n).top(hem=.94, cuff=1.03, neck=(.034, .42), ease=(.046, .036), slack=(.05, .12), rib=(.28, .16, .0)).fall(soft=(1e-8, 1.5e-5, 2.5e-4), stiff_edge=.6, self=.009, under=over(t)); p.wear('cloth', g); hood(p, g); p.flesh(0, 14); return crowd(p, out)
@person
def p_fem(out):
    p = Person('p_fem', body('f', 1.69)); boots(p); t = trousers(p, ease=(.010, .014)); p.wear('legs', t, LEGS); g = Wear(p.h, p.n).top(hem=.94, cuff=1.02, neck=(.034, .40), ease=(.040, .032), slack=(.03, .08), tail=.20, flare=.20, rib=(.12, 0, 0)).fall(soft=(1e-8, 1e-5, 1e-4), self=.009, under=over(t)); p.wear('cloth', g, tail=.45); collar(p, g, [(.012, .012), (.030, .020), (.048, .020), (.056, .010), (.050, .000), (.030, -.004)], front=-1, open_=1, even=3); p.flesh(0, 14); p.hair(bob(Scalp(p.n), p.n.V, upper(p), n=1100, locks=120, jaw=-.112, nape=-.100, tuck=0, clear=.066, steps=6, lift=.24, soft=2.5e-8), .0040); return crowd(p, out)
@person
def p_puff(out):
    p = Person('p_puff', body('m', 1.75, 0, .3)); boots(p); t = trousers(p, ease=(.020, .034)); p.wear('legs', t, LEGS); g = Wear(p.h, p.n).top(hem=.95, cuff=1.0, neck=(.040, .36), ease=(.052, .042), slack=(.03, .05), rib=(.34, .22, .0), close=.5).fall(soft=(1e-8, 1e-5, 5e-5), stiff_edge=.6, self=.012, under=over(t)); y = np.where(g.arm > .5, g.v[:, 1] * 1.25 + np.abs(g.v[:, 0]) * .6, g.v[:, 1]); g.x = g.x + facing(g.x, g.f) * (.017 * np.abs(np.sin(y * np.pi / .088)) ** .55 - .004)[:, None]; p.wear('cloth', g); collar(p, g, [(.012, .012), (.034, .018), (.052, .016), (.058, .004), (.050, -.006), (.020, -.008)], front=-1, open_=1, even=2); p.flesh(0, 14); cap_on(p, .009, .030, CLOTH, .0012, mat='cloth'); return crowd(p, out)
def lying(J):
    """On the couch of the ward: back raised, legs down along it, forearms on the rests. Turns of the game's joints, as stand() gives them."""
    R = rot; T = {'hips': R(54) @ R(0, 180), 'spine': R(4), 'chest': R(3), 'neck': R(-6), 'head': R(-7)}
    for s, k in (('L', 1), ('R', -1)): T['thigh_' + s] = R(-46, 0, k * 3); T['shin_' + s] = R(25); T['foot_' + s] = R(30); T['arm_' + s] = T['armt_' + s] = R(-3, 0, k * 27); T['fore_' + s] = R(-15, 0, -k * 4)
    N = len(JOINTS); G = np.zeros((N, 3, 3)); P = np.zeros((N, 3)); par = [JI[j[1]] if j[1] else -1 for j in JOINTS]; done = set()
    while len(done) < N:
        for i in range(N):
            if i in done or (par[i] >= 0 and par[i] not in done): continue
            L = T.get(JOINTS[i][0], np.eye(3))
            if par[i] < 0: G[i], P[i] = L, [0, .665, .075]
            else: G[i] = G[par[i]] @ L; P[i] = P[par[i]] + G[par[i]] @ (J[i] - J[par[i]])
            done.add(i)
    return G, P - np.einsum('jab,jb->ja', G, J)
def model(name, obj='main', skip=()):
    """The points and triangles of one of our own finished models, as faces of four."""
    import json, struct; d = open(os.environ.get('MODELS', os.path.join(os.path.dirname(os.path.abspath(__file__)), '../assets/models/prologue')) + f'/{name}.glb', 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20 + n]); b = d[28 + n:]; V, F, o = [], [], 0
    def get(i): a = j['accessors'][i]; w = j['bufferViews'][a['bufferView']]; t = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]; c = {'SCALAR': 1, 'VEC3': 3}[a['type']]; q = w.get('byteOffset', 0) + a.get('byteOffset', 0); return np.frombuffer(b, t, a['count'] * c, q).reshape(-1, c)
    for nd in j['nodes']:
        if 'mesh' not in nd or nd['name'] != obj: continue
        for p in j['meshes'][nd['mesh']]['primitives']:
            if j['materials'][p['material']]['name'] in skip: continue
            v = get(p['attributes']['POSITION']); f = get(p['indices']).reshape(-1, 3).astype(np.int64); V.append(v); F.append(np.concatenate([f, f[:, 2:]], 1) + o); o += len(v)
    return np.vstack(V).astype(float), np.vstack(F).astype(np.int32)
@person
def patient(out):
    """Somebody in the ward: a thin shirt, a band over the eyes, a sheet that has fallen over the legs and the couch. Not moved by joints: they do not move."""
    p = Person('patient', body('m', 1.76, 0, -.25)); J = p.n.J; k = p.h.height / 1.8; g = Wear(p.h, p.n).top(hem=.90, cuff=.30, neck=(.012, .34), ease=(.030, .026), slack=(.02, .03), rib=(0, 0, 0), close=.5).fall(soft=(1e-8, 1e-5, 6e-5), stiff_edge=.3, self=.009); p.wear('body', g, CLOTH, smooth=0); collar(p, g, [(.003, .003), (.008, .003), (.010, .0), (.004, -.003)], front=-1, open_=1, mat='body')
    sc = Scalp(p.n); cap_on(p, .004, .012, CLOTH, .0006, mat='body'); V = p.n.V; f = GROUP['body']; c = V[f].mean(1); hd = WJ[f, JI['head']].min(1) > .5; y = c[:, 1] - sc.c[1]; q = f[hd & (y > -.014) & (y < .030) & (np.abs(c[:, 0]) < sc.r[0] + .02)]; v, q, w = compact(V, q, WJ); q = biggest(v, q); v, q, w = compact(v, q, w); v = spread(v + facing(v, q) * .006, q, 6)
    for l in rim(q): v, q, (w,) = turn_in(v, q, l, (.004, .004), (w,))
    p.add('body', v, q, LEGS, w, wear=np.full(len(v), .5)); p.cover.append((v, q)); p.flesh(1, scalp=False, mat='body'); GP = lying(J)
    cv, cf = model('recliner', 'main', ('rubber', 'dark')); lv, lf = model('recliner', 'main', ('rubber', 'dark', 'steel')); trunk = WJ[:, ARM + LEG].sum(1) < .3; q = carry(V, WJ, *GP)[trunk & np.isin(np.arange(len(V)), BODY)]; gap = rays(q, np.tile([0, -1., 0], (len(q), 1)), .5, lv, lf); gap = np.percentile(gap[gap < .49], 4) - .012; GP = (GP[0], GP[1] - [0, gap, 0]); print(f'let down by {gap:.3f}')   # nobody floats
    for b in p.bits: b['v'] = carry(b['v'], b['w'], *GP); b['n'] = None
    body_ = carry(V, WJ, *GP); shirt = carry(g.x, g.w, *GP); limb = lambda f, w: f[w[:, ARM].sum(1)[f].mean(1) < .4]; n = 2.3e-2; X, Z = np.meshgrid(np.linspace(-.70, .70, int(1.40 / n)), np.linspace(-1.42, .10, int(1.52 / n))); r = np.random.default_rng(3); S = np.stack([X + .04 * Z, .90 + .035 * np.sin(X * 5 + 1) * np.sin(Z * 4) + .006 * r.normal(size=X.shape), Z + .04 * np.sin(X * 6)], -1).reshape(-1, 3); m, K = X.shape; ix = np.arange(m * K).reshape(m, K); sf = np.stack([ix[:-1, :-1], ix[1:, :-1], ix[1:, 1:], ix[:-1, 1:]], -1).reshape(-1, 4).astype(np.int32)
    # the arms lie on the sheet, not under it
    flat = np.stack([X, 0 * X, Z], -1).reshape(-1, 3); L0 = lambda a, b, kind: np.linalg.norm(flat[a] - flat[b], axis=1); S = drop(S, sf, np.ones(len(S)), L0, (1e-8, 2e-5, 1.2e-4), body_, body_, limb(GROUP['body'], WJ), .007, move=.05, rest=2.3, sub=16, friction=.55, self=.010, damp=1.4, under=[(cv, cv, cf, .006), (shirt, shirt, limb(g.f, g.w), .006)]); fold = cavity(S, sf); S, sf, fold = finer(S, sf, fold)
    for l in rim(sf): S, sf, (fold,) = turn_in(S, sf, l, (.006, .022), (fold,))
    w = np.zeros((len(S), len(JOINTS))); w[:, 0] = 1
    for b in p.bits:   # what the sheet hides is not drawn
        nn = facing(b['v'], b['f']); bare = rays(b['v'] + nn * .001, nn, .05, S, sf) > .049
        for _ in range(3): on = np.zeros(len(bare), bool); on[b['f'][bare[b['f']].any(1)].ravel()] = True; bare = on
        b['f'] = b['f'][bare[b['f']].all(1)]; b['w'] = np.eye(len(JOINTS))[np.zeros(len(b['v']), int)]
    p.solid = [(b['v'], b['f']) for b in p.bits] + [(cv, cf)]; p.add('sheet', S, sf, CLOTH, w, wear=np.clip(.5 + fold, 0, 1)); p.bits = [b for b in p.bits if len(b['f'])]
    for b in p.bits: b['mat'] = 'person' if b['mat'] == 'body' else b['mat']; b['uv'] = None
    return p.write(out, 40)
def egg(c, r, n=30, m=20):
    b = np.linspace(np.pi / 2 - .02, -np.pi / 2 + .02, m); a = np.linspace(0, 2 * np.pi, n, endpoint=False); P = np.stack([np.outer(np.cos(b), np.sin(a)), np.outer(np.sin(b), np.ones(n)), np.outer(np.cos(b), np.cos(a))], -1).reshape(-1, 3); i = np.arange(n * m).reshape(m, n); q = np.stack([i[:-1], np.roll(i, -1, 1)[:-1], np.roll(i, -1, 1)[1:], i[1:]], -1).reshape(-1, 4).astype(np.int32); v = P * r; q = q[:, ::-1] if (facing(v, q) * P).sum() < 0 else q; return v + c, q, P
def hard(p, v, q, joint, part=HARD, lip=(.004, .010), w=None, turn=None):
    """A stiff piece, carried by one joint."""
    v = v if turn is None else (v - v.mean(0)) @ turn.T + v.mean(0); v, q = compact(v, q); fold = np.zeros(len(v))
    if lip:
        for l in rim(q): v, q, (fold,) = turn_in(v, q, l, lip, (fold,))
    if w is None: w = np.zeros((len(v), len(JOINTS))); w[:, JI[joint]] = 1
    return p.add('hard', v, q, part, w, wear=np.full(len(v), .5))
@person
def p_riot(out):
    """Police: a thick overall, a stiff vest, pads and a closed helmet."""
    p = Person('p_riot', body('m', 1.86, .45, .1)); boots(p, sole=.026); t = trousers(p, ease=(.020, .030), slack=.05); p.wear('legs', t, LEGS); g = Wear(p.h, p.n).top(hem=.96, cuff=1.0, neck=(.040, .40), ease=(.026, .032), slack=(.03, .10), rib=(.34, .10, 0), close=.6).fall(soft=(1e-8, 1.5e-5, 1.2e-4), stiff_edge=.6, self=.009, under=over(t)); p.wear('cloth', g, LEGS); collar(p, g, [(.012, .012), (.040, .016), (.072, .016), (.080, .006), (.070, -.004)], front=-1, open_=1, even=2, part=LEGS)
    def clear(v, q, by):   # nothing beneath may come through
        for _ in range(3): i, b, d = closest(v, g.x, g.f); o = sample(g.x, i, b); n = sample(facing(g.x, g.f), i, b); k = ((v - o) * n).sum(1); v = v + n * np.maximum(by - k, 0)[:, None]; v = spread(v, q, 2)
        return v
    V, J = p.n.V, p.n.J; k = p.h.height / 1.8; f = GROUP['helper-tights']; c = V[f].mean(1); am = WJ[:, ARM].sum(1)[f].mean(1); sc = Scalp(p.n)
    v, q, w = compact(V, f[(c[:, 1] > 1.00 * k) & (c[:, 1] < 1.45 * k - .25 * np.maximum(0, np.abs(c[:, 0]) - .10)) & (am < .42)], WJ); q = biggest(v, q); v, q, w = compact(v, q, w); v = spread(v + facing(v, q) * .040, q, 26); v, q, w = finer(v, q, w); v = clear(v, q, .016); fold = np.zeros(len(v))
    for l in rim(q): v, q, (w, fold) = turn_in(v, q, l, (.014, .020), (w, fold))
    p.add('hard', v, q, HARD, spread(w, q, 30), wear=np.full(len(v), .5))
    e, q, P = egg(sc.c + [0, .012, -.010], sc.r + [.031, .026, .031], 72, 48); m = P[q].mean(1); lo = np.interp(np.arctan2(np.abs(m[:, 0]), m[:, 2]), [0, .9, 1.3, 1.9, 2.5, 3.2], [.34, .34, -.80, -.84, -.66, -.62]); hard(p, e, q[m[:, 1] > lo], 'head', lip=(.010, .016))
    e, q, P = egg(sc.c + [0, .000, -.002], sc.r + [.037, .036, .042], 72, 52); m = P[q].mean(1); a = np.arctan2(np.abs(m[:, 0]), m[:, 2]); hard(p, e, q[(a < 1.22 + .10 * m[:, 1]) & (m[:, 1] < .42) & (m[:, 1] > -.95 + .10 * a)], 'head', VISOR, lip=(.003, .006))
    for sd, x in (('L', 1), ('R', -1)):
        a, b, h_ = (J[JI[n + '_' + sd]] for n in ('arm', 'fore', 'hand')); e, q, P = egg(a + [x * .018, .006, 0], [.082, .078, .086], 26, 18); m = P[q].mean(1); hard(p, e, q[(m[:, 1] > -.35) & (m[:, 0] * x > -.45)], 'arm_' + sd, lip=(.006, .012)); kn = J[JI['shin_' + sd]]; ank = J[JI['foot_' + sd]]
        e, q, P = egg(b + [0, 0, -.020], [.070, .090, .074], 22, 16); m = P[q].mean(1); hard(p, e, q[m[:, 2] < .10], 'fore_' + sd, lip=(.005, .010)); e, q, P = egg(kn + [0, .0, .030], [.082, .105, .092], 22, 16); m = P[q].mean(1); hard(p, e, q[m[:, 2] > .15], 'shin_' + sd, lip=(.005, .010))
        s0 = kn * .5 + ank * .5; e, q, P = egg(s0 + [0, -.01, .012], [.080, .19, .096], 22, 18); m = P[q].mean(1); hard(p, e, q[(m[:, 2] > .10) & (np.abs(m[:, 1]) < .86)], 'shin_' + sd, lip=(.005, .010))
    hd = WJ[:, [JI['hand_L'], JI['hand_R']]].sum(1) > .30; f = GROUP['body']; v, q, w = compact(V, f[hd[f].all(1)], WJ); v = spread(v + facing(v, q) * .0045, q, 1); p.add('body', v, q, BOOT, w, wear=np.full(len(v), .5)); p.cover += [(v, q)]; p.flesh(0, 14); return crowd(p, out)
if __name__ == '__main__':
    OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
    for n in sys.argv[2:] or ALL:
        try: ALL[n](OUT)
        except Later: pass

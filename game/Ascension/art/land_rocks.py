"""
The rocks of the landing sites: the great arch, the stacks in the sea, lengths of cliff, columns, a hollow to shelter in, and boulders of every size.
    python3 art/land_rocks.py [name ...] [--look out.jpg]
Shapes come from land_rock.c. Vertex colour: red how open the place is, green how much it sticks out (0.5 flat), blue a number of its own.
"""
import ctypes, numpy as np, os, subprocess, sys, struct, json, time
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', 'assets', 'models', 'land'); SO = '/tmp/land_rock.so'
def lib():
    s = os.path.join(HERE, 'land_rock.c')
    if not os.path.exists(SO) or os.path.getmtime(SO) < os.path.getmtime(s): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', '-o', SO, s, '-lm'], check=True)
    return ctypes.CDLL(SO)
L = lib(); F = ctypes.POINTER(ctypes.c_float); I = ctypes.POINTER(ctypes.c_int)
def make(kind, seed, size, sc, lo, hi, h, maxv=900_000, only=False):
    lo, hi = np.array(lo, np.float32), np.array(hi, np.float32); n = np.ceil((hi - lo) / h).astype(np.int32) + 1; V = np.zeros((maxv, 3), np.float32); N = np.zeros_like(V); S = np.zeros((maxv, 2), np.float32); T = np.zeros(maxv * 6, np.int32); k = ctypes.c_int(); s = np.array(sc, np.float32)
    nv = L.build(kind, ctypes.c_uint32(seed), ctypes.c_float(size), s.ctypes.data_as(F), lo.ctypes.data_as(F), n.ctypes.data_as(I), ctypes.c_float(h), V.ctypes.data_as(F), N.ctypes.data_as(F), S.ctypes.data_as(F), T.ctypes.data_as(I), maxv, maxv * 6, ctypes.byref(k)); V, N, S, T = V[:nv], N[:nv], S[:nv], T[:k.value].reshape(-1, 3)
    c = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); flip = (c * N[T[:, 0]]).sum() < 0; T = T[:, ::-1] if flip else T; a = np.linalg.norm(c, axis=1); T = T[a > 1e-9]
    # keep the main body: crumbs left hanging in the air are no use
    lab = np.arange(nv)
    for _ in range(400):
        m = lab.copy(); q = lab[T].min(1); np.minimum.at(m, T.ravel(), np.repeat(q, 3)); m = m[m]
        if (m == lab).all(): break
        lab = m
    if len(T):
        u, cnt = np.unique(lab[T[:, 0]], return_counts=True); ok = u[cnt >= (cnt.max() if only else max(60, cnt.max() * .02))]; T = T[np.isin(lab[T[:, 0]], ok)]; use = np.unique(T); re = np.full(nv, -1); re[use] = np.arange(len(use)); V, N, S, T = V[use], N[use], S[use], re[T]
    return V, N, S, T.astype(np.uint32)
def glb(path, parts):
    """parts: name -> (V, N, S, T). One plain mesh each."""
    buf = bytearray(); views, acc, meshes, nodes = [], [], [], []
    def put(a, target, ct, ty, norm=False, mm=False):
        while len(buf) % 4: buf.append(0)
        views.append({'buffer': 0, 'byteOffset': len(buf), 'byteLength': a.nbytes, 'target': target}); buf.extend(a.tobytes()); d = {'bufferView': len(views) - 1, 'componentType': ct, 'count': len(a), 'type': ty}
        if norm: d['normalized'] = True
        if mm: d['min'], d['max'] = a.min(0).tolist(), a.max(0).tolist()
        acc.append(d); return len(acc) - 1
    r = np.random.default_rng(1)
    for name, (V, N, S, T) in parts.items():
        C = np.column_stack([np.clip(S[:, 0], 0, 1), np.clip(S[:, 1], 0, 1), np.full(len(V), r.random()), np.ones(len(V))]); C = (C * 255 + .5).astype(np.uint8); i = put(T.ravel().astype(np.uint32), 34963, 5125, 'SCALAR')
        meshes.append({'name': name, 'primitives': [{'attributes': {'POSITION': put(V.astype(np.float32), 34962, 5126, 'VEC3', mm=True), 'NORMAL': put(N.astype(np.float32), 34962, 5126, 'VEC3'), 'COLOR_0': put(C, 34962, 5121, 'VEC4', True)}, 'indices': i}]}); nodes.append({'name': name, 'mesh': len(meshes) - 1})
    js = json.dumps({'asset': {'version': '2.0', 'generator': 'ascension land'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}], 'nodes': nodes, 'meshes': meshes, 'accessors': acc, 'bufferViews': views, 'buffers': [{'byteLength': len(buf)}]}, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
    while len(buf) % 4: buf.append(0)
    os.makedirs(os.path.dirname(path), exist_ok=True); open(path, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(buf)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(buf), 0x004E4942) + bytes(buf)); print(f'  {os.path.basename(path)}: ' + ', '.join(f'{k} {len(v[3]) // 1000}k' for k, v in parts.items()), round(os.path.getsize(path) / 1e6, 1), 'MB')
def look(parts, W=900, H=700, yaw=25, pitch=14, light=(-.55, .45, .55)):
    """A quick picture of each part, by dots."""
    import cv2; rows = []
    for name, (V, N, S, T) in parts.items():
        P = np.concatenate([V, V[T].mean(1), (V[T[:, 0]] + V[T[:, 1]]) / 2, (V[T[:, 1]] + V[T[:, 2]]) / 2]); M = np.concatenate([N, N[T].mean(1), (N[T[:, 0]] + N[T[:, 1]]) / 2, (N[T[:, 1]] + N[T[:, 2]]) / 2]); A = np.concatenate([S, S[T].mean(1), (S[T[:, 0]] + S[T[:, 1]]) / 2, (S[T[:, 1]] + S[T[:, 2]]) / 2]); a, b = np.radians([yaw, pitch]); c = (V.min(0) + V.max(0)) / 2; q = P - c; x = q[:, 0] * np.cos(a) - q[:, 2] * np.sin(a); z = q[:, 0] * np.sin(a) + q[:, 2] * np.cos(a); y = q[:, 1] * np.cos(b) - z * np.sin(b); z = q[:, 1] * np.sin(b) + z * np.cos(b); s = min(W / (np.ptp(x) * 1.08), H / (np.ptp(y) * 1.08)); u = (W / 2 + x * s).astype(int).clip(0, W - 1); v = (H / 2 - (y - (y.min() + y.max()) / 2) * s).astype(int).clip(0, H - 1); l = np.array(light) / np.linalg.norm(light); sh = np.clip(M @ l, 0, 1) * .85 + .18 * A[:, 0] + .10 * M[:, 1]; sh = sh * (.45 + .55 * A[:, 0]) * (.7 + .6 * A[:, 1]); front = (M @ np.array([np.sin(a) * np.cos(b), np.sin(b), np.cos(a) * np.cos(b)])) > -.1; o = np.argsort(z[front]); im = np.zeros((H, W), np.float32) + .12; im[v[front][o], u[front][o]] = sh[front][o]; im = np.clip(im, 0, 1) ** .75; im = cv2.medianBlur((im * 255).astype(np.uint8), 3); cv2.putText(im, name, (12, 28), 0, .8, 255, 1); rows.append(im)
    while len(rows) % 3: rows.append(np.zeros((H, W), np.uint8))
    return cv2.vconcat([cv2.hconcat(rows[i:i + 3]) for i in range(0, len(rows), 3)])
def boulder(seed, size, sc, res): r = size * 1.45; return make(0, seed, size, sc, (-r * sc[0], -r * sc[1], -r * sc[2]), (r * sc[0], r * sc[1], r * sc[2]), size * 2.6 / res)
SETS = {
    'arch': lambda: {'arch': make(1, 11, 1, (1, 1, 1), (-42, -14, -17), (42, 50, 17), .36, only=True), 'arch_col': make(1, 11, 1, (1, 1, 1), (-42, -14, -17), (42, 50, 17), 1.3, only=True)},
    'stacks': lambda: {f'stack_{i + 1}{n}': make(2, s, h, sc, (-h * .52, -13, -h * .52), (h * .52, h + 1, h * .52), h / q, only=True) for n, q in (('', 118), ('_col', 26)) for i, (s, h, sc) in enumerate(((21, 46, (1, 1, 1.25)), (35, 38, (1.2, 1, .9)), (48, 27, (.95, 1, 1.1))))},
    'walls': lambda: {f'wall_{i + 1}{n}': make(3, s, 1, sc, (-sc[0] * 1.2, -sc[1] * .3, -sc[2]), (sc[0] * 1.2, sc[1] * 1.15, sc[2] * .9), h, only=True) for n, h in (('', .30), ('_col', 1.25)) for i, (s, sc) in enumerate(((3, (15, 21, 9)), (4, (11, 15, 8)), (5, (19, 13, 8))))},
    'grotto': lambda: {'grotto': make(5, 5, 1, (1, 1, 1), (-34, -7, -31), (34, 21, 31), .34, only=True), 'grotto_col': make(5, 5, 1, (1, 1, 1), (-34, -7, -31), (34, 21, 31), 1.1, only=True)},
    'boulders': lambda: {**{f'big_{i + 1}': boulder(s, 1.0, sc, 74) for i, (s, sc) in enumerate(((101, (1.2, .85, 1)), (102, (1, 1.15, .9)), (103, (1.5, .55, 1.1)), (104, (.9, .8, 1.35)), (105, (1.1, 1.0, 1.1)), (106, (1.7, .42, 1.3))))}, **{f'mid_{i + 1}': boulder(s, 1.0, sc, 34) for i, (s, sc) in enumerate(((111, (1.2, .8, 1)), (112, (1, .95, 1.1)), (113, (1.35, .55, 1)), (114, (.9, .7, 1.2))))}, **{f'small_{i + 1}': boulder(s, 1.0, sc, 9) for i, (s, sc) in enumerate(((121, (1.15, .7, 1)), (122, (1, .8, 1.2)), (123, (1.3, .5, 1)), (124, (1, .9, 1))))}, **{f'pebble_{i + 1}': boulder(s, 1.0, sc, 5.6) for i, (s, sc) in enumerate(((131, (1.2, .6, 1)), (132, (1, .7, 1.15)), (133, (1.1, .8, .9))))}},
    'ice': lambda: {**{f'big_{i + 1}': box(6, s, 1.0, sc, 1.42, 66) for i, (s, sc) in enumerate(((201, (1.25, .8, 1)), (202, (1, 1.1, .85)), (203, (1.55, .5, 1.1)), (204, (.9, .75, 1.3)), (205, (1.1, .9, 1.05))))}, **{f'mid_{i + 1}': box(6, s, 1.0, sc, 1.42, 30) for i, (s, sc) in enumerate(((211, (1.2, .8, 1)), (212, (1, 1, .8)), (213, (1.4, .55, 1.1)), (214, (.9, .85, 1.2))))}, **{f'small_{i + 1}': box(6, s, 1.0, sc, 1.42, 13) for i, (s, sc) in enumerate(((221, (1.2, .8, 1)), (222, (1, 1, .8)), (223, (1.4, .55, 1.1)), (224, (.9, .85, 1.2))))}, **{f'pebble_{i + 1}': box(6, s, 1.0, sc, 1.42, 8) for i, (s, sc) in enumerate(((231, (1.2, .8, 1)), (232, (1, 1, .8)), (233, (1.4, .55, 1.1))))},
        **{f'plate_{i + 1}{n}': make(7, s, 1.0, sc, (-sc[0] * 1.25, -sc[1] * 1.6, -sc[2] * 1.25), (sc[0] * 1.25, sc[1] * 1.6, sc[2] * 1.25), h, only=True) for n, h in (('', .024), ('_col', .10)) for i, (s, sc) in enumerate(((241, (1.0, .13, .72)), (242, (.8, .16, .9)), (243, (1.1, .10, .6))))},
        **{f'tooth_{i + 1}': make(9, s, 1.0, (w, 1, n), (-1.0, -.14, -.55), (1.0, 1.12, .75), .017, only=True) for i, (s, w, n) in enumerate(((251, .30, 1), (252, .5, 3), (253, .6, 4), (254, .4, 2)))}, **{f'choir_{i + 1}': make(10, s, 1.0, (1, 1, n), (-.8, -.12, -.8), (.8, 1.16, .8), .0125, only=True) for i, (s, n) in enumerate(((261, 13), (262, 9), (263, 6)))}},
    'shards': lambda: {f'shard_{i + 1}': make(11, s, 1.0, (w, 1, n), (-.75, -.14, -.42), (.75, 1.06, .42), .0105, only=True) for i, (s, w, n) in enumerate(((277, .25, 4), (272, .26, 4), (281, .22, 4), (278, .28, 5), (275, .30, 3)))},
    'floe': lambda: {'floe': make(8, 5, 1, (1, 1, 1), (-42, -3.4, -36), (42, 34, 32), .33, only=False), 'floe_col': make(8, 5, 1, (1, 1, 1), (-42, -3.4, -36), (42, 34, 32), 1.05, only=False)},
}
def box(kind, seed, size, sc, r, res): return make(kind, seed, size, sc, (-r * sc[0], -r * sc[1], -r * sc[2]), (r * sc[0], r * sc[1], r * sc[2]), size * 2.6 / res)
def hang():
    """Places under the arch and under the hollow's roof where bells can hang: x, y, z and how open it is, in the model's own metres."""
    out = {}; r = np.random.default_rng(4)
    for name, args, ok, n in (('arch', (1, 11, 1, (1, 1, 1), (-42, -14, -17), (42, 50, 17), .8), lambda P: (P[:, 1] > 13) & (np.abs(P[:, 0]) < 24), 620), ('grotto', (5, 5, 1, (1, 1, 1), (-34, -7, -31), (34, 21, 31), .7), lambda P: (P[:, 1] > 3.6) & (np.hypot(P[:, 0], P[:, 2] - 3) < 17), 420)):
        V, N, S, T = make(*args); P = V[T].mean(1); M = N[T].mean(1); k = ok(P) & (M[:, 1] < -.55) & (S[T].mean(1)[:, 0] > .30); P = P[k]; q = r.permutation(len(P)); keep = []
        for i in q:
            if len(keep) >= n: break
            if all(np.abs(P[i] - P[j]).sum() > .55 for j in keep[-160:]): keep.append(i)
        out[name] = [[round(float(x), 2) for x in P[i]] for i in keep]; print('  hang', name, len(keep), 'of', k.sum())
    json.dump(out, open(f'{OUT}/hang.json', 'w'), separators=(',', ':'))
if __name__ == '__main__':
    a = sys.argv[1:]; pic = None
    if '--look' in a: i = a.index('--look'); pic = a[i + 1]; del a[i:i + 2]
    pics = []
    if a == ['hang']: hang(); sys.exit()
    for k in a or [x for x in SETS]:
        t = time.time(); p = SETS[k](); glb(f'{OUT}/{k}.glb', p); print(f'  {k} {time.time() - t:.0f}s', flush=True)
        if pic: pics.append(look({n: v for n, v in p.items() if not n.endswith('_col')}))
    if pic: import cv2; w = max(x.shape[1] for x in pics); cv2.imwrite(pic, cv2.vconcat([np.pad(x, ((0, 0), (0, w - x.shape[1]))) for x in pics]), [1, 85])

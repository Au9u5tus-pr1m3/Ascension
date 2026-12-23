"""Bores clean round holes for the crawl ports through whatever a stop is made of, in the model file itself.
The edge of the cut lies inside the wall of the port's drum, so it is never seen. A bored stop says so in its .json ("bored": twelve numbers a hole);
when a stop is built again the holes are gone, and ext_crawl_fit.py bores them again at the same places."""
from crawl_geo import *
BORE, FROM, TO, SIDES = .355, -.396, .055, 40          # radius, how deep, how far in front, corners of the cut
_a = (np.arange(SIDES) + .5) / SIDES * 2 * np.pi; PLANES = np.concatenate([np.stack([np.cos(_a), 0 * _a, np.sin(_a), np.full(SIDES, BORE)], 1), [[0, 1, 0, TO], [0, -1, 0, -FROM]]])       # inside: n . x <= d
def clip(P, A, T):
    """Triangles P (m, 3, 3) with whatever they carry A (m, 3, k), less the round hole at T. Returns which stay as they are, and the new pieces."""
    q = (np.asarray(P, float) - T[:3, 3]) @ T[:3, :3]; lo, hi = q.min(1), q.max(1); near = (lo[:, 0] < BORE) & (hi[:, 0] > -BORE) & (lo[:, 2] < BORE) & (hi[:, 2] > -BORE) & (lo[:, 1] < TO) & (hi[:, 1] > FROM); keep = np.ones(len(P), bool); np_, na = [], []
    for i in np.where(near)[0]:
        rem = np.concatenate([q[i], np.asarray(P[i], float), np.asarray(A[i], float)], 1); out = []
        for n in PLANES:
            d = rem[:, :3] @ n[:3] - n[3]; o = d > 1e-7
            if not o.any(): continue
            if o.all(): out.append(rem); rem = None; break
            a, b = [], []; m = len(rem)
            for k in range(m):
                j = (k + 1) % m; (a if o[k] else b).append(rem[k])
                if o[k] != o[j]: x = rem[k] + (rem[j] - rem[k]) * (d[k] / (d[k] - d[j])); a.append(x); b.append(x)
            if len(a) > 2: out.append(np.array(a))
            rem = np.array(b)
            if len(rem) < 3: rem = None; break
        if rem is None and len(out) == 1 and len(out[0]) == 3: continue           # it only came near
        keep[i] = False
        for g in out:
            for k in range(1, len(g) - 1):
                t = g[[0, k, k + 1]]
                if np.linalg.norm(np.cross(t[1, 3:6] - t[0, 3:6], t[2, 3:6] - t[0, 3:6])) > 2e-8: np_.append(t[:, 3:6]); na.append(t[:, 6:])
    return keep, np.array(np_, float).reshape(len(np_), 3, 3), np.array(na, float).reshape(len(na), 3, A.shape[2])
def clip_all(P, Ts):
    P = np.asarray(P, F)
    for T in Ts: k, p, _ = clip(P, np.zeros((len(P), 3, 0)), T); P = np.concatenate([P[k], p.astype(F)])
    return P
def flat12(T): return [round(float(v), 5) for v in np.asarray(T)[:3].ravel()]
def bored(J): return [np.concatenate([np.array(v, float).reshape(3, 4), [[0, 0, 0, 1]]]) for v in J.get('bored', [])]
def bore(glb, Ts):
    """Cut the holes into the file and note them in the .json beside it. Returns how many triangles were touched."""
    b = open(glb, 'rb').read(); jl = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + jl]); bn = memoryview(b)[28 + jl:]; new = {}; hit = 0; up = {c: i for i, n in enumerate(g['nodes']) for c in n.get('children', [])}; often = {}; [often.__setitem__(n['mesh'], often.get(n['mesh'], 0) + 1) for n in g['nodes'] if 'mesh' in n]
    def raw(i): a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]; n = {'VEC3': 3, 'SCALAR': 1, 'VEC2': 2, 'VEC4': 4}[a['type']]; return np.frombuffer(bn, {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a['componentType']], a['count'] * n, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], n)
    for i, n in enumerate(g['nodes']):
        chain = [i]
        while chain[-1] in up: chain.append(up[chain[-1]])
        names = [g['nodes'][k].get('name', '') for k in chain]
        if 'mesh' not in n or any(x.startswith('mv_') or x.endswith('-colonly') for x in names) or any('rotation' in g['nodes'][k] for k in chain): continue
        at = sum((np.array(g['nodes'][k].get('translation', [0, 0, 0]), float) for k in chain), np.zeros(3))
        for p in g['meshes'][n['mesh']]['primitives']:
            if g['materials'][p['material']]['name'].startswith('glass'): continue
            keys = list(p['attributes']); arr = [raw(p['attributes'][k]) for k in keys]; ix = raw(p['indices']).reshape(-1, 3); ip = keys.index('POSITION'); P = arr[ip][ix].astype(float) + at; A = np.concatenate([x[ix].astype(float) for x in arr], 2); w = [x.shape[1] for x in arr]; cut = False
            for T in Ts:
                k, np_, na = clip(P, A, T)
                if not k.all(): cut = True; hit += int((~k).sum()); P, A = np.concatenate([P[k], np_]), np.concatenate([A[k], na])
            if not cut: continue
            if often[n['mesh']] > 1: raise RuntimeError('a mesh that is used twice cannot be drilled: ' + n.get('name', ''))
            v = A.reshape(-1, A.shape[2]).astype(np.float32); v, inv = np.unique(v, axis=0, return_inverse=True); c = np.cumsum([0] + w)
            for q, k in enumerate(keys):
                x = v[:, c[q]:c[q + 1]]; dt = arr[q].dtype
                if k == 'NORMAL': x = unit(x)
                new[p['attributes'][k]] = np.clip(np.round(x), 0, 255).astype(np.uint8) if dt == np.uint8 else x.astype(dt)
            new[p['indices']] = inv.reshape(-1, 1).astype(np.uint32)
    buf = []; off = 0; views = []
    for i, a in enumerate(g['accessors']):
        x = new.get(i); 
        if x is not None:
            a['count'] = len(x); a['componentType'] = {np.dtype(np.float32): 5126, np.dtype(np.uint32): 5125, np.dtype(np.uint16): 5123, np.dtype(np.uint8): 5121}[x.dtype]
            if 'min' in a: a['min'], a['max'] = x.min(0).tolist(), x.max(0).tolist()
        else: x = raw(i)
        t = g['bufferViews'][a['bufferView']].get('target'); d = x.tobytes(); d += b'\0' * (-len(d) % 4); views.append(dict(buffer=0, byteOffset=off, byteLength=len(d), **({'target': t} if t else {}))); buf.append(d); off += len(d); a['bufferView'] = i; a.pop('byteOffset', None)
    g['bufferViews'] = views; g['buffers'] = [dict(byteLength=off)]; js = json.dumps(g, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4); bb = b''.join(buf); tmp = glb + '.new'
    if os.path.islink(glb): os.unlink(glb)
    with open(tmp, 'wb') as f: f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(bb))); f.write(struct.pack('<II', len(js), 0x4E4F534A)); f.write(js); f.write(struct.pack('<II', len(bb), 0x004E4942)); f.write(bb)
    os.replace(tmp, glb); jp = glb[:-4] + '.json'; J = json.load(open(jp)); J['bored'] = J.get('bored', []) + [flat12(T) for T in Ts]; import hashlib; J['bored_from'] = J.get('bored_from', []) + [hashlib.md5(b).hexdigest()]
    if os.path.islink(jp): os.unlink(jp)
    json.dump(J, open(jp, 'w')); return hit

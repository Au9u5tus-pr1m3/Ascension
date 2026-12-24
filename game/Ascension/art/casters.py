"""casters.py [file ...]: a light twin for everything that throws a shadow.

Lamps, the Sun and his own chest lamp draw whatever stands in their light again, a dozen times a frame. A stop of the ship is up to a million triangles of bolts
and bevels that no shadow can show, so the game draws these twins into the shadows instead: the same shapes to within a few millimetres, a fifth of the
triangles, and one piece per part where the model has a dozen surfaces. src/Ship/Casters.cs hangs them on.

    python3 art/casters.py                 every model whose twin is missing or older than the model (a second or two each)
    python3 art/casters.py ark/gyroscope   this one, whatever its age          --all   every one again

Writes assets/models/casters/<folder>_<name>.glb and .json. The .json says what each twin was made from: when a model is built again and this is forgotten,
the game sees that they no longer belong together and draws the shadows of that part from the model itself, as before. So: run it after the last change to a model.
Needs numpy and g++ (art/meshopt is the mesh simplifier of the meshoptimizer library, MIT licence)."""
import sys, os, json, struct, ctypes as ct, subprocess, hashlib, tempfile, time, numpy as np
A = os.path.dirname(os.path.abspath(__file__)); M = os.path.join(A, '..', 'assets', 'models'); OUT = os.path.join(M, 'casters')
# how far a twin may be from the thing itself, in metres
FILES = {**{f'ark/{n}': .004 for n in 'airlock approach cabin cabin_passage chair core_bridge crawler_bay crown door fabrication fibre_arch fuel_tanks gallery glass_bridge grove gyroscope hangar heat_exchange hull_bridge lab_windows lab_windows_craft lab_windows_table magnetic_spine mind_archive node reactor_shield scrap_recovery seed_vault stack_walk switchgear waking_pod well_aft well_fore'.split()},
         'props/crawler': .003, 'props/carrier': .003, 'props/descender': .006, 'ext/ark_prows': .03, 'ext/ark_trench': .03, 'ext/ark_bay': .012, 'ext/ark_port': .02}
# surfaces light goes through, and those that a shader bends (the thing and its shadow must bend alike)
CLEAR = ('glass',); BENT = ('life', 'fibre_', 'soil.life', 'pool', 'crystal', 'store')
LEAST = 500      # smaller things keep their own shape
def lib():
    src = [os.path.join(A, 'meshopt', f) for f in ('simplifier.cpp', 'vcacheoptimizer.cpp', 'vfetchoptimizer.cpp', 'indexgenerator.cpp', 'allocator.cpp')]; so = os.path.join(tempfile.gettempdir(), 'casters_' + hashlib.md5(b''.join(open(s, 'rb').read() for s in src)).hexdigest()[:10] + '.so')
    if not os.path.exists(so): subprocess.run(['g++', '-O3', '-shared', '-fPIC', '-o', so + '.new', *src], check=True); os.replace(so + '.new', so)
    L = ct.CDLL(so); L.meshopt_simplify.restype = ct.c_size_t; L.meshopt_simplify.argtypes = [ct.c_void_p, ct.c_void_p, ct.c_size_t, ct.c_void_p, ct.c_size_t, ct.c_size_t, ct.c_size_t, ct.c_float, ct.c_uint, ct.c_void_p]; L.meshopt_optimizeVertexCache.argtypes = [ct.c_void_p, ct.c_void_p, ct.c_size_t, ct.c_size_t]; return L
def load(f):
    d = open(f, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20 + n]); b = memoryview(d)[28 + n:]
    def acc(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = {5126: '<f4', 5123: '<u2', 5125: '<u4', 5121: 'u1'}[a['componentType']]; c = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); s = np.dtype(t).itemsize * c; st = v.get('byteStride', 0) or s
        return np.frombuffer(b, t, a['count'] * c, o).reshape(-1, c) if st == s else np.stack([np.frombuffer(b, t, c, o + k * st) for k in range(a['count'])])
    return j, acc
def weld(P, I):
    """One point where the surfaces of a part meet, so that it is simplified as one piece and no slit opens between two materials."""
    k = np.ascontiguousarray(np.round(P * 2e5).astype(np.int64)).view(np.dtype((np.void, 24))).ravel(); _, first, inv = np.unique(k, return_index=True, return_inverse=True); I = inv.ravel()[I].reshape(-1, 3); ok = (I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2]); return P[first].astype(np.float32).copy(), I[ok].astype(np.uint32).copy()
def lighten(L, P, I, err):
    """Absolute error, loose bits smaller than it left out, and open edges kept where they are: two parts that met still meet."""
    out = np.empty(I.size, np.uint32); n = L.meshopt_simplify(out.ctypes.data, I.ctypes.data, I.size, P.ctypes.data, len(P), 12, 0, err, 1 | 4 | 8, None); I = out[:n].copy()
    if n == 0: return P[:0], I.reshape(-1, 3)
    c = np.empty(n, np.uint32); L.meshopt_optimizeVertexCache(c.ctypes.data, I.ctypes.data, n, len(P)); u, first, inv = np.unique(c, return_index=True, return_inverse=True); o = np.argsort(first); r = np.empty(len(o), np.uint32); r[o] = np.arange(len(o), dtype=np.uint32); return P[u[o]], r[inv.ravel()].reshape(-1, 3)      # points in the order they are met
def write(f, parts):
    j = {'asset': {'version': '2.0', 'generator': 'casters.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(parts)))}], 'nodes': [], 'meshes': [], 'accessors': [], 'bufferViews': [], 'buffers': []}; b = bytearray()
    def put(a, target, typ, comp, **k): j['bufferViews'].append({'buffer': 0, 'byteOffset': len(b), 'byteLength': a.nbytes, 'target': target}); b.extend(a.tobytes()); b.extend(b'\0' * (-len(b) % 4)); j['accessors'].append({'bufferView': len(j['bufferViews']) - 1, 'componentType': comp, 'count': len(a), 'type': typ, **k}); return len(j['accessors']) - 1
    for i, (n, surf) in enumerate(parts):
        pr = []
        for P, I in surf: small = len(P) < 65536; pr.append({'attributes': {'POSITION': put(P.astype('<f4'), 34962, 'VEC3', 5126, min=P.min(0).tolist(), max=P.max(0).tolist())}, 'indices': put(I.ravel().astype('<u2' if small else '<u4'), 34963, 'SCALAR', 5123 if small else 5125)})
        j['meshes'].append({'name': n, 'primitives': pr}); j['nodes'].append({'name': n, 'mesh': i})
    j['buffers'] = [{'byteLength': len(b)}]; h = json.dumps(j, separators=(',', ':')).encode(); h += b' ' * (-len(h) % 4); open(f + '.new', 'wb').write(struct.pack('<4sIIII', b'glTF', 2, 28 + len(h) + len(b), len(h), 0x4E4F534A) + h + struct.pack('<II', len(b), 0x004E4942) + bytes(b)); os.replace(f + '.new', f)
def make(L, name, err):
    src = os.path.join(M, name + '.glb'); j, acc = load(src); parts = []; notes = {}; a = z = 0; apart = name in ('props/crawler', 'props/carrier')      # robots: surface for surface, the engine swaps their shapes itself
    for nd in j['nodes']:
        n = nd.get('name', ''); own = n.startswith('glow_') or 'glass' in n or n.endswith('-colonly') or n.endswith('-col')
        if 'mesh' not in nd or own or 'skin' in nd: continue
        S = []; tri = 0; bent = False
        for p in j['meshes'][nd['mesh']]['primitives']:
            m = j['materials'][p['material']]['name'] if 'material' in p else ''; v = acc(p['attributes']['POSITION']); ix = acc(p['indices']).ravel().astype(np.int64) if 'indices' in p else np.arange(len(v)); tri += ix.size // 3; bent |= m.startswith(BENT)
            if apart or not m.startswith(CLEAR): S.append((v, ix))
        if bent or not S or tri < (60 if apart else LEAST): continue
        if apart: surf = [lighten(L, *weld(v, ix.reshape(-1, 3)), err) for v, ix in S]
        else: o = np.cumsum([0] + [len(v) for v, _ in S]); surf = [lighten(L, *weld(np.concatenate([v for v, _ in S]), np.concatenate([ix + k for (_, ix), k in zip(S, o)]).reshape(-1, 3)), err)]
        if any(len(I) == 0 for _, I in surf): continue
        parts.append((n, surf)); t = sum(len(I) for _, I in surf); notes[n] = [tri, t]; a += tri; z += t
    os.makedirs(OUT, exist_ok=True); o = os.path.join(OUT, name.replace('/', '_'))
    if parts: write(o + '.glb', parts)
    json.dump({'of': hashlib.md5(open(src, 'rb').read()).hexdigest(), 'error': err, 'parts': notes}, open(o + '.json', 'w'), separators=(',', ':')); return a, z, len(parts)
if __name__ == '__main__':
    v = [x for x in sys.argv[1:] if not x.startswith('-')]; L = lib(); A0 = Z0 = 0
    for n in v or FILES:
        src = os.path.join(M, n + '.glb'); o = os.path.join(OUT, n.replace('/', '_') + '.json')
        if not os.path.exists(src): print(n, 'is not there'); continue
        if not v and '--all' not in sys.argv and os.path.exists(o) and json.load(open(o)).get('of') == hashlib.md5(open(src, 'rb').read()).hexdigest() and json.load(open(o)).get('error') == FILES[n]: continue
        t = time.time(); a, z, k = make(L, n, FILES.get(n, .004)); A0 += a; Z0 += z; print(f'{n:26s} {a / 1000:6.0f}k -> {z / 1000:5.0f}k triangles in {k:3d} parts  {time.time() - t:4.1f}s')
    print(f'all together {A0 / 1000:.0f}k -> {Z0 / 1000:.0f}k' if A0 else 'every twin is up to date')

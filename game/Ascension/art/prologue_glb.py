"""Writes dressed, skinned people straight to .glb. Vertex colour: r = how open to the light, g = what it is made of (see dress.gdshaderinc), b = height, a = wear or thinness."""
import json, struct, numpy as np
from prologue_body import JOINTS, JI
def quads_ccw(v, f):
    t = np.vstack([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]); t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]; return t
def write(path, J, meshes):
    """J: joint positions at rest. meshes: [dict(name, v, f (m,3), n, col (n,4), uv or None, w (n,joints))]."""
    buf = bytearray(); views, acc = [], []
    def put(a, comp, typ, target=None, mm=False):
        while len(buf) % 4: buf.append(0)
        o = len(buf); b = a.tobytes(); buf.extend(b); v = {'buffer': 0, 'byteOffset': o, 'byteLength': len(b)}
        if target: v['target'] = target
        views.append(v); x = {'bufferView': len(views) - 1, 'componentType': comp, 'count': len(a), 'type': typ}
        if comp in (5121,) and typ == 'VEC4' and target and not mm: pass
        if mm: x['min'] = [float(q) for q in a.min(0)]; x['max'] = [float(q) for q in a.max(0)]
        acc.append(x); return len(acc) - 1
    nodes = []; N = len(JOINTS); par = [JI[j[1]] if j[1] else -1 for j in JOINTS]
    for i, j in enumerate(JOINTS): p = J[i] - (J[par[i]] if par[i] >= 0 else 0); n = {'name': j[0], 'translation': [float(q) for q in p]}; ch = [k for k in range(N) if par[k] == i]; n.update({'children': ch} if ch else {}); nodes.append(n)
    ib = np.tile(np.eye(4, dtype=np.float32), (N, 1, 1)); ib[:, 3, :3] = -J.astype(np.float32); skin = {'inverseBindMatrices': put(ib, 5126, 'MAT4'), 'joints': list(range(N)), 'skeleton': 0, 'name': 'Rig'}
    mats, ms, top = [], [], [0]; tris = 0
    for m in meshes:
        v = m['v'].astype(np.float32); at = {'POSITION': put(v, 5126, 'VEC3', 34962, True), 'NORMAL': put(m['n'].astype(np.float32), 5126, 'VEC3', 34962), 'COLOR_0': put(np.clip(m['col'], 0, 1).astype(np.float32), 5126, 'VEC4', 34962)}
        if m.get('uv') is not None: at['TEXCOORD_0'] = put(m['uv'].astype(np.float32), 5126, 'VEC2', 34962)
        if m.get('tan') is not None: at['TANGENT'] = put(np.concatenate([m['tan'], np.ones((len(v), 1))], 1).astype(np.float32), 5126, 'VEC4', 34962)
        w = m['w']; t = np.argsort(-w, 1)[:, :4]; q = np.take_along_axis(w, t, 1); q = q / np.maximum(q.sum(1, keepdims=True), 1e-9); at['JOINTS_0'] = put(np.where(q > 0, t, 0).astype(np.uint8), 5121, 'VEC4', 34962); at['WEIGHTS_0'] = put(q.astype(np.float32), 5126, 'VEC4', 34962)
        if m['name'] not in mats: mats.append(m['name'])
        ms.append({'name': m['name'], 'primitives': [{'attributes': at, 'indices': put(m['f'].astype(np.uint32).reshape(-1, 1), 5125, 'SCALAR', 34963), 'material': mats.index(m['name'])}]}); nodes.append({'name': m['name'], 'mesh': len(ms) - 1, 'skin': 0}); top.append(len(nodes) - 1); tris += len(m['f'])
    g = {'asset': {'version': '2.0', 'generator': 'prologue_glb.py'}, 'scene': 0, 'scenes': [{'nodes': top}], 'nodes': nodes, 'meshes': ms, 'materials': [{'name': k, 'doubleSided': True} for k in mats], 'skins': [skin], 'buffers': [{'byteLength': 0}], 'bufferViews': views, 'accessors': acc}
    while len(buf) % 4: buf.append(0)
    g['buffers'][0]['byteLength'] = len(buf); j = json.dumps(g, separators=(',', ':')).encode(); j += b' ' * (-len(j) % 4)
    open(path, 'wb').write(struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(j) + 8 + len(buf)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(buf), 0x004E4942) + bytes(buf)); return tris, len(buf)

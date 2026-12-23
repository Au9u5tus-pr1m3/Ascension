"""
Finds holes in the ship without starting the game.
Stands every metre along every path at Noah's eye height, looks all round, up and down, and counts what can see open space other than through a real window.
"void" is the share of the view that ends on a pure black plate more than 1.2 m away: no hole, but it looks like one.
    $BPY art/leak_test.py                      every stop, with all doors shut, as the game draws it
    $BPY art/leak_test.py gyroscope J2         only these
    options: --old (no doors: a stop, its neighbours and theirs, as before the doors), --rays 12000, --pics DIR (a picture of the worst hole of each stop, holes in magenta), --step 1.0
The same test with the graphics card, on the real scene: --scene scenes/test_shell.tscn --shell leaks (src/Test/ShellTest.cs).
"""
import json, struct, numpy as np, math, re, os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.join(HERE, '..'); ARK = os.path.join(GAME, 'assets', 'models', 'ark') + '/'; EYE = 1.74
INNER = ('glass_fibres', 'mv_glass_lift', 'mv_pod_glass', 'fine_glass', 'hull_glass')         # glass that does not look out of the ship

# ---------------------------------------------------------------- the ship, as the game puts it together
def load(path):
    """Everything drawn in one of the kit's GLB files: (part, material, V, T, N, C)."""
    d = open(path, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20 + n]); b = memoryview(d)[28 + n:]; acc, bv, nodes, out = j['accessors'], j['bufferViews'], j['nodes'], []
    TY = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}; NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
    def get(i): a = acc[i]; v = bv[a['bufferView']]; k = NC[a['type']]; r = np.frombuffer(b, TY[a['componentType']], a['count'] * k, v.get('byteOffset', 0) + a.get('byteOffset', 0)); return r.reshape(-1, k) if k > 1 else r
    def quat(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    def walk(i, R, t):
        nd = nodes[i]; r = quat(nd['rotation']) if 'rotation' in nd else np.eye(3); t2 = R @ np.array(nd.get('translation', [0, 0, 0.])) + t; R2 = R @ r @ np.diag(np.array(nd.get('scale', [1, 1, 1.])))
        if 'mesh' in nd and not nd['name'].endswith('-colonly'):
            for pr in j['meshes'][nd['mesh']]['primitives']:
                a = pr['attributes']; V = get(a['POSITION']); C = get(a['COLOR_0']) if 'COLOR_0' in a else np.full((len(V), 4), 255, np.uint8); out.append((nd['name'], j['materials'][pr['material']]['name'], (V @ R2.T + t2).astype(np.float32), get(pr['indices']).reshape(-1, 3).astype(np.int32), (get(a['NORMAL']) @ R2.T).astype(np.float32), C))
        for c in nd.get('children', []): walk(c, R2, t2)
    for r in j['scenes'][0]['nodes']: walk(r, np.eye(3), np.zeros(3))
    return out
def ship_map():
    s = open(os.path.join(GAME, 'src', 'Ship', 'Ark.cs')).read(); M = {}
    for m in re.finditer(r'new\("(\w+)", "(\w+)", new\(([^)]*)\), (-?[\d.]+)f?, ([\d.]+)f?, \[([^\]]*)\]\)', s): M[m[1]] = dict(id=m[2], at=np.array([float(x.strip().rstrip('f')) for x in m[3].split(',')]), yaw=float(m[4]), len=float(m[5]), next=re.findall(r'"(\w+)"', m[6]))
    return M
def junction_plan(): return {m[1]: (m[2], m[3]) for m in re.finditer(r'\["(\w\d)"\] = \("(\w*)", "(\w*)"\)', open(os.path.join(GAME, 'src', 'Ship', 'Modules', 'Junction.cs')).read())}
def yawm(d): a = math.radians(d); return np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
M, PLAN, _C = ship_map(), junction_plan(), {}
if '--old' in sys.argv: PLAN.update(P2=('nse', 'w'), S2=('nsw', 'e'))          # before the viewing rooms
def model(id):
    if id not in _C:
        if len(_C) > 14: _C.pop(next(iter(_C)))
        p = ARK + id + '.glb'; _C[id] = load(p) if os.path.exists(p) else []
    return _C[id]
def placed(parts, R, t, tag): R = R.astype(np.float32); t = np.asarray(t, np.float32); return [(tag + '/' + n, mt, V @ R.T + t, T, N @ R.T, C) for n, mt, V, T, N, C in parts]
def shown(key, part):
    if key in PLAN and part.startswith(('mv_blank_', 'mv_window_')): o, w = PLAN[key]; s = part[-1]; return s not in o and (s in w) == ('window' in part)
    return not (key == 'waking_pod' and part.startswith('mv_room_door') and HAVE_DOORS)
HAVE_DOORS = os.path.exists(ARK + 'door.glb') and '--old' not in sys.argv
def stop(key): m = M[key]; return placed([p for p in model(m['id']) if shown(key, p[0])], yawm(m['yaw']), m['at'], key)
def ports(m):
    R = yawm(m['yaw']); P = lambda x, z, ox, oz: (m['at'] + R @ [x, 0, z], R @ [ox, 0, oz]); i, L = m['id'], m['len']
    if i == 'node': return [P(2, 0, 1, 0), P(-2, 0, -1, 0), P(0, 2, 0, 1), P(0, -2, 0, -1)]
    if i in ('glass_bridge', 'waking_pod'): return [P(0, 0, 0, 1)]
    if i == 'cabin': return [P(-1.7, 7, 1, 0)]
    if i == 'crown': return []
    return [P(0, 0, 0, -1), P(0, L, 0, 1)] + ([P(-1.7, 7, -1, 0)] if i == 'cabin_passage' else []) + ([P(2, 11, 1, 0), P(-2, 11, -1, 0)] if i == 'hull_bridge' else [])
def gates():
    """The same list as Ark.Gates: (a, b, place, yaw, what stands on the -z face, what on the +z face)."""
    def round_(i, beyond): return 'node' if i in ('node', 'waking_pod') else '' if i == 'glass_bridge' or beyond == 'glass_bridge' else 'frame' if i in ('hull_bridge', 'core_bridge', 'stack_walk', 'gallery', 'cabin') or beyond == 'cabin' else 'frame wall'
    out = []
    for k, s in M.items():
        for q in s['next']:
            t = M[q]
            if k > q and k in t['next']: continue
            a, b = (q, k) if t['id'] == 'node' else (k, q); A, B = M[a], M[b]
            for p, o in ports(A):
                for p2, o2 in ports(B):
                    if np.linalg.norm(p - p2) > .3 or o @ o2 > -.9: continue
                    out.append((a, b, p - (o * .06 if A['id'] == 'node' else 0), math.degrees(math.atan2(o[0], o[2])), round_(A['id'], B['id']), round_(B['id'], A['id'])))
    return out
def door(g, a_seen=True, b_seen=True, opened=0.):
    """One door with the faces it shows, shut unless told otherwise."""
    a, b, at, yaw, minus, plus = g; own = 'glass_bridge' not in (a, b); D = model('door'); P = []; R, back = yawm(yaw), yawm(yaw + 180); tag = f'door {a}|{b}'
    if not own: return []
    for p in D:
        n = p[0]; s = -1 if n in ('mv_leaf_l', 'line_l', 'mv_pins') else 1 if n in ('mv_leaf_r', 'line_r') else 0
        if s or n == 'sill': P += placed([(n, p[1], p[2] + np.array([s * .892 * opened, 0, 0], np.float32), p[3], p[4], p[5])], R, at, tag)
        else: w = n if n in ('wall', 'node') else 'frame'; P += (placed([p], R, at, tag) if w in plus and b_seen else []) + (placed([p], back, at, tag) if w in minus and a_seen else [])
    return P
GATES = gates() if HAVE_DOORS else []
GLASS = dict(glass_bridge=['approach'], approach=['glass_bridge', 'crown'], crown=['approach'], stacks_p=['core_p2'], core_p2=['stacks_p'], stacks_s=['core_s2'], core_s2=['stacks_s'])
def scene(key):
    """What the game draws when he stands in this stop and every door is shut."""
    if not HAVE_DOORS: near = {key, *M[key]['next']}; see = near | {q for n in near for q in M[n]['next']}; return [p for k in see for p in stop(k)]
    see = {key, *GLASS.get(key, [])}; return [p for k in see for p in stop(k)] + [p for g in GATES if g[0] in see or g[1] in see for p in door(g, g[0] in see, g[1] in see)]

class Rays:
    def __init__(s, parts):
        from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
        o = np.cumsum([0] + [len(p[2]) for p in parts]); s.parts = parts; s.V = np.vstack([p[2] for p in parts]); s.T = np.vstack([p[3] + k for p, k in zip(parts, o)]).astype(np.int32); s.P = np.concatenate([np.full(len(p[3]), i, np.int32) for i, p in enumerate(parts)]); a, b, c = (s.V[s.T[:, k]] for k in range(3)); s.F = np.cross(b - a, c - a)
        g = np.array([p[1].startswith('glass') for p in parts]); w = np.array([p[1].startswith('glass') and not any(x in p[0] for x in INNER) for p in parts]); s.glass = g[s.P]; ar = np.linalg.norm(s.F, axis=1); big = np.array([p[1] == 'glass' and 'fine_glass' in p[0] for p in parts]); s.window = w[s.P] & (ar > .0004) | big[s.P] & (ar > .004); s.sc = rs.EmbreeScene(); s.tm = TriangleMesh(s.sc, s.V, s.T)
    def twins(s):
        """Triangles that have another one on the same three corners facing the other way: a sheet without thickness is seen from both sides."""
        if not hasattr(s, 'tw'):
            q = np.round(s.V * 2000).astype(np.int64); k = (q[:, 0] * 73856093) ^ (q[:, 1] * 19349663) ^ (q[:, 2] * 83492791); e = np.sort(k[s.T], 1); e = (e[:, 0] * 1000003) ^ (e[:, 1] * 10007) ^ e[:, 2]; o = np.argsort(e, kind='stable'); f = e[o]; n = s.F[o]; same = (f[1:] == f[:-1]) & (np.einsum('ij,ij->i', n[1:], n[:-1]) < 0); s.tw = np.zeros(len(e), bool); s.tw[o[1:][same]] = True; s.tw[o[:-1][same]] = True
        return s.tw
    def go(s, O, D, far=600., most=80, past=.0006):
        """What each ray meets first, looking from the front only as the game draws it: triangle or -1, distance, and whether a window was on the way."""
        n = len(O); O0 = np.array(O, np.float32); O = O0.copy(); D = np.asarray(D, np.float32); idx = np.arange(n); tri = np.full(n, -1); dist = np.full(n, far, np.float32); out = np.zeros(n, bool); base = np.zeros(n, np.float32)
        for _ in range(most):
            r = s.sc.run(O[idx], D[idx], dists=np.full(len(idx), far, np.float32), output=1); h = r['primID'].astype(np.int64); t = r['tfar']; k = h >= 0; idx, h, t = idx[k], h[k], t[k]
            if not len(idx): break
            ok = ((np.einsum('ij,ij->i', s.F[h], D[idx]) < 0) | (s.twins()[h] if past < 1e-4 else False)) & ~s.glass[h]; tri[idx[ok]] = h[ok]; dist[idx[ok]] = base[idx[ok]] + t[ok]; out[idx[s.window[h]]] = True; idx, t = idx[~ok], t[~ok] + past; O[idx] += D[idx] * t[:, None]; base[idx] += t
            if not len(idx): break
        if past > 1e-4 and len(D):          # what still leaks is looked at again in finer steps: a front face lying on a back face is no hole
            k = np.flatnonzero((tri < 0) & ~out)
            if len(k): tri[k], dist[k], out[k] = s.go(O0[k], D[k], far, 600, 1.5e-5)
        return tri, dist, out

def stands(key, step=1.0):
    """Places to stand: every metre along the path, or a few in a room."""
    m = M[key]; R = yawm(m['yaw']); i = m['id']; J = json.load(open(ARK + i + '.json')) if os.path.exists(ARK + i + '.json') else dict(markers=[]); pts = next((k['props']['pts'] for k in J['markers'] if k['name'] == 'path'), None)
    if i == 'node': L = [(0, 0)] + [(x * r, z * r) for x, z, s in ((0, -1, 'n'), (0, 1, 's'), (1, 0, 'e'), (-1, 0, 'w')) for r in (.8, 1.6) if s in PLAN[key][0] or r < 1]
    elif i == 'glass_bridge': L = [(0, -.7)] + [(x, z) for z in range(-2, -25, -3) for x in (-1.6, 0, 1.6)]
    elif i == 'crown': L = [(.35, 0), (.9, .9), (.9, -.9), (0, 1.4), (0, -1.4), (-.4, 1.2)]
    elif i == 'waking_pod': L = [(0, -.4), (0, -1.4), (0, -2.4), (0, -3.4), (.8, -2.6), (-.8, -2.6)]
    elif i == 'cabin': L = [(-2.6, 7), (-3.6, 7), (-4.6, 6.4), (-5.6, 6.2), (-4.4, 5), (-5.4, 8.4), (-6.4, 7), (-3.6, 8.6)]
    elif pts:
        P = np.array(pts); q = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); u = np.arange(.4, q[-1], step); L = list(zip(np.interp(u, q, P[:, 0]), np.interp(u, q, P[:, 1])))
    else: L = [(0, z) for z in np.arange(.5, m['len'], step)]
    return [m['at'] + R @ [x, EYE, z] for x, z in L]
def ball(n): i = np.arange(n) + .5; z = 1 - 2 * i / n; r = np.sqrt(1 - z * z); a = i * 2.399963; return np.stack([np.cos(a) * r, z, np.sin(a) * r], 1)

COL = dict(pale=(.62, .59, .54), graphite=(.21, .205, .21), steel=(.47, .45, .43), chrome=(.66, .64, .6), chrome_in=(.66, .64, .6), dark=(.11, .11, .112), brass=(.53, .39, .23), copper=(.63, .34, .18), winding=(.58, .38, .18), amber=(.69, .45, .06), rubber=(.065, .065, .067), foil=(.66, .65, .63), deck=(.18, .17, .165), deck_rib=(.14, .125, .125), gun=(.23, .22, .21), black=(0, 0, 0), ceramic=(.8, .77, .7), fibre=(.11, .1, .09), wood=(.35, .23, .13), cloth=(.23, .2, .17), leather=(.29, .21, .14))
def picture(S, v, w=800, h=450):
    """A plain shaded picture from x,y,z,pitch,yaw,roll,fov. Holes are magenta, what is seen through a window is blue where it is space, pure black surfaces are dark red."""
    p, y, r = np.radians(v[3:6]); X = np.array([[1, 0, 0], [0, math.cos(p), -math.sin(p)], [0, math.sin(p), math.cos(p)]]); Z = np.array([[math.cos(r), -math.sin(r), 0], [math.sin(r), math.cos(r), 0], [0, 0, 1]]); R = yawm(math.degrees(y)) @ X @ Z; f = math.tan(math.radians(v[6]) / 2); a, b = np.meshgrid((np.arange(w) + .5) / w * 2 - 1, 1 - (np.arange(h) + .5) / h * 2); D = np.stack([a * f * w / h, b * f, -np.ones_like(a)], -1).reshape(-1, 3) @ R.T; D /= np.linalg.norm(D, axis=1, keepdims=True); O = np.repeat(np.array([v[:3]], float), len(D), 0)
    tri, dist, win = S.go(O, D); im = np.zeros((len(D), 3)); hit = tri >= 0; t = tri[hit]; P = O[hit] + D[hit] * dist[hit][:, None]; A, B, C = (S.V[S.T[t, k]] for k in range(3)); e0, e1, e2 = B - A, C - A, P - A; d00, d01, d11, d20, d21 = (e0 * e0).sum(1), (e0 * e1).sum(1), (e1 * e1).sum(1), (e2 * e0).sum(1), (e2 * e1).sum(1); dn = d00 * d11 - d01 * d01 + 1e-20; bv, bw = (d11 * d20 - d01 * d21) / dn, (d00 * d21 - d01 * d20) / dn; W = np.stack([1 - bv - bw, bv, bw], 1).clip(0, 1)
    NN = np.vstack([p[4] for p in S.parts]); CC = np.vstack([p[5] for p in S.parts]); N = sum(NN[S.T[t, k]] * W[:, k:k + 1] for k in range(3)); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9; sh = sum(CC[S.T[t, k]].astype(float) * W[:, k:k + 1] for k in range(3)) / 255; nm = [p[1].split('.')[0] for p in S.parts]; mc = np.array([(1., .62, .25) if q.startswith('glow') else (.05, .12, .1) if q.startswith('scr') or q == 'screen' else (.12, 0, 0) if q == 'black' else COL.get(q, (.3, .3, .3)) for q in nm]); lit = np.array([q.startswith('glow') or q == 'black' for q in nm]); k = S.P[t]
    lp = O[0] + R @ np.array([.25, .4, .1]); l = lp - P; ld = np.linalg.norm(l, axis=1, keepdims=True); l /= ld; di = np.clip((N * l).sum(1), 0, 1) * np.clip(7 / (ld[:, 0] ** 1.3 + 1.5), 0, 2.2); hv = l - D[hit]; hv /= np.linalg.norm(hv, axis=1, keepdims=True); sp = np.clip((N * hv).sum(1), 0, 1) ** 40; we = sh[:, 1:2] * .5; base = mc[k] * (1 - we) + np.array([.6, .57, .52]) * we; e = base * (di[:, None] * .95 + .16 * (.6 + .4 * N[:, 1:2])) * (sh[:, :1] * .75 + .25) + sp[:, None] * .12 * np.clip(5 / (ld + 1), 0, 1); e[lit[k]] = mc[k][lit[k]]; im[hit] = e
    im[~hit & ~win] = (1, 0, 1); im[~hit & win] = (.1, .3, .9); return ((np.clip(im, 0, 1) ** .5).reshape(h, w, 3) * 255).astype(np.uint8)

def test(keys, rays=12000, step=1.0, pics=None):
    D = ball(rays); tot = [0, 0, 0., 0.]; rows = []; print(f'{"stop":<16}{"stands":>7}{"leaking":>9}{"open space":>12}{"worst":>9}{"void":>8}   where the worst is', flush=True)
    for key in keys:
        parts = scene(key)
        if not any(p[0].startswith(key + '/') for p in parts): print(f'{key:<16}  no model yet'); continue
        S = Rays(parts); w = []; st = stands(key, step); inky = np.array([p[1] == 'black' for p in parts])[S.P]; void = 0.
        for o in st:
            tri, dist, win = S.go(np.repeat(o[None], rays, 0), D); b = (tri < 0) & ~win; void += ((tri >= 0) & inky[np.maximum(tri, 0)] & (dist > 1.2)).mean() / len(st); w.append((b.mean(), o, D[b]))
        lk = [x for x in w if x[0] > 0]; top = max(w, key=lambda x: x[0]); at = ''
        if top[0] > 0:
            d = top[2]; near = (d @ d.T > .97).sum(1); c = d[d @ d[near.argmax()] > .97].mean(0); c /= np.linalg.norm(c); v = [*np.round(top[1], 2), round(math.degrees(math.asin(np.clip(c[1], -1, 1)))), round(math.degrees(math.atan2(-c[0], -c[2]))), 0, 80]; at = ','.join(f'{q:g}' for q in v)
            if pics: from PIL import Image; os.makedirs(pics, exist_ok=True); Image.fromarray(picture(S, v)).save(f'{pics}/{key}.png')
        rows.append((key, len(st), len(lk), np.mean([x[0] for x in w]), top[0], at)); tot = [tot[0] + len(st), tot[1] + len(lk), tot[2] + sum(x[0] for x in w), tot[3] + void * len(st)]; print(f'{key:<16}{len(st):>7}{len(lk):>9}{rows[-1][3] * 100:>11.3f}%{top[0] * 100:>8.2f}%{void * 100:>7.1f}%   {at}', flush=True)
    print(f'{"ALL":<16}{tot[0]:>7}{tot[1]:>9}{tot[2] / max(1, tot[0]) * 100:>11.3f}%{"":>9}{tot[3] / max(1, tot[0]) * 100:>7.1f}%', flush=True); return rows
if __name__ == '__main__':
    a = sys.argv[1:]; opt = {}
    for k in ('--rays', '--pics', '--step'):
        if k in a: i = a.index(k); opt[k[2:]] = a[i + 1]; del a[i:i + 2]
    keys = [x for x in a if not x.startswith('--')] or list(M); t = time.time(); test(keys, int(opt.get('rays', 12000)), float(opt.get('step', 1)), opt.get('pics')); print(f'{time.time() - t:.0f} s')

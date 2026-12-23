"""
Where the robots that work outside can walk: on the prows beside the glass bridge, on the ledge under the lab's windows, and in the well before a viewing room.
  python3 art/ext_crawl_out.py [--look DIR]      writes assets/models/props/crawler_out.json; with --look also a picture of every map with its line
Run it again when ext_ark.py, mod_lab_windows.py or mod_gallery.py have changed the outer skin. Needs numpy, scipy and Pillow, takes half a minute.
The skin is drawn square on as a map of heights, the smoothest way between two points is looked for on it, and that way is laid down as a line of places with their normals.
src/Ship/CrawlersOut.cs reads it. Nobody comes nearer to these robots than four metres, so a foot may be two fingers off.
"""
import json, struct, heapq, sys, os, numpy as np
from scipy.ndimage import maximum_filter, minimum_filter, gaussian_filter, gaussian_filter1d, median_filter
G = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); RES = .04

def load(f):
    d = open(f, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20 + n]); b = d[28 + n:]; W = {}
    def acc(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = {5126: '<f4', 5123: '<u2', 5125: '<u4', 5121: 'u1'}[a['componentType']]; c = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); st = v.get('byteStride', 0); sz = np.dtype(t).itemsize * c
        if st and st != sz: return np.stack([np.frombuffer(b, t, c, o + k * st) for k in range(a['count'])])
        return np.frombuffer(b, t, a['count'] * c, o).reshape(-1, c)
    def walk(i, m):
        nd = j['nodes'][i]; l = np.eye(4)
        if 'matrix' in nd: l = np.array(nd['matrix']).reshape(4, 4).T
        else: x, y, z, w = nd.get('rotation', [0, 0, 0, 1]); R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]); l[:3, :3] = R * np.array(nd.get('scale', [1, 1, 1])); l[:3, 3] = nd.get('translation', [0, 0, 0])
        W[i] = m @ l
        for c in nd.get('children', []): walk(c, W[i])
    for r in j['scenes'][0]['nodes']: walk(r, np.eye(4))
    T = []; M = []
    for i, m in W.items():
        nd = j['nodes'][i]; name = nd.get('name', '')
        if 'mesh' not in nd or name.startswith('walls') or name.startswith('glow'): continue
        for p in j['meshes'][nd['mesh']]['primitives']:
            mat = j['materials'][p['material']]['name'] if 'material' in p else ''
            if mat.startswith('glass'): continue
            v = acc(p['attributes']['POSITION']) @ m[:3, :3].T + m[:3, 3]; ix = acc(p['indices']).ravel() if 'indices' in p else np.arange(len(v)); T.append(v[ix].reshape(-1, 3, 3))
    return np.concatenate(T).astype(np.float32)

class Map:
    """Heights of a skin over a plane: o a point on it, u and v its two directions, n towards the one who looks. far: how much behind the plane still counts, near: how much before it."""
    def __init__(s, T, o, u, v, n, U, V, far=3., near=2., where=None):
        s.o, s.u, s.v, s.n = (np.array(q, float) for q in (o, u, v, n)); P = T - s.o; X, Y, Z = P @ s.u, P @ s.v, P @ s.n
        if where is not None: ok = where(P @ np.stack([s.u, s.v, s.n], 1)); X, Y, Z = X[ok], Y[ok], Z[ok]
        s.U, s.V = U, V; W, H = int((U[1] - U[0]) / RES), int((V[1] - V[0]) / RES); s.h = np.full((H, W), -np.inf); x = (X - U[0]) / RES; y = (Y - V[0]) / RES
        ok = (x.max(1) > 0) & (x.min(1) < W) & (y.max(1) > 0) & (y.min(1) < H) & (Z.max(1) > -far) & (Z.min(1) < near)
        for k in np.nonzero(ok)[0]:
            a, b = max(int(np.floor(x[k].min())), 0), min(int(np.ceil(x[k].max())) + 1, W); c, d = max(int(np.floor(y[k].min())), 0), min(int(np.ceil(y[k].max())) + 1, H)
            if a >= b or c >= d: continue
            p = np.arange(a, b) + .5; q = (np.arange(c, d) + .5)[:, None]; (x0, x1, x2), (y0, y1, y2) = x[k], y[k]; det = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
            if abs(det) < 1e-9: continue
            l0 = ((y1 - y2) * (p - x2) + (x2 - x1) * (q - y2)) / det; l1 = ((y2 - y0) * (p - x2) + (x0 - x2) * (q - y2)) / det; m = (l0 >= -1e-6) & (l1 >= -1e-6) & (l0 + l1 <= 1 + 1e-6)
            if not m.any(): continue
            z = l0 * Z[k, 0] + l1 * Z[k, 1] + (1 - l0 - l1) * Z[k, 2]; S = s.h[c:d, a:b]; m &= (z > S) & (z < near) & (z > -far); S[m] = z[m]
        s.ok = np.isfinite(s.h); s.f = np.where(s.ok, s.h, -far); r = int(round(.52 / RES)) | 1; s.rough = maximum_filter(s.f, r) - minimum_filter(s.f, r); s.rough[~s.ok] = 9
    def cell(s, p): return int(np.clip((p[1] - s.V[0]) / RES, 0, s.h.shape[0] - 1)), int(np.clip((p[0] - s.U[0]) / RES, 0, s.h.shape[1] - 1))
    def way(s, *pts):
        """The smoothest line through these points (u, v), a place every 8 cm: position, normal, and how high the skin really stands over that plane from 0.36 m to port to 0.36 m to starboard, every 12 cm: there go the feet."""
        cost = 1 + (s.rough / .07) ** 2; line = []
        for a, b in zip(pts, pts[1:]):
            A, B = s.cell(a), s.cell(b); D = {A: 0.}; prev = {}; heap = [(0., A)]
            while heap:
                d, c = heapq.heappop(heap)
                if c == B: break
                if d > D[c]: continue
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        e = (c[0] + dy, c[1] + dx)
                        if e == c or not (0 <= e[0] < s.h.shape[0] and 0 <= e[1] < s.h.shape[1]): continue
                        w = d + (cost[c] + cost[e]) / 2 * (1.41421 if dx and dy else 1)
                        if w < D.get(e, 1e18): D[e] = w; prev[e] = c; heapq.heappush(heap, (w, e))
            q = [B]
            while q[-1] != A: q.append(prev[q[-1]])
            line += q[::-1][1 if line else 0:]
        L = np.array(line, float); y, x = gaussian_filter1d(L[:, 0], 9, mode='nearest'), gaussian_filter1d(L[:, 1], 9, mode='nearest'); ds = np.hypot(np.diff(x), np.diff(y)) * RES; S = np.concatenate([[0], np.cumsum(ds)]); k = np.arange(0, S[-1], .04); x, y = np.interp(k, S, x), np.interp(k, S, y)
        F = median_filter(s.f, 7); F = gaussian_filter(F, 1.6); at = lambda px, py: F[np.clip(np.round(py - .5).astype(int), 0, F.shape[0] - 1), np.clip(np.round(px - .5).astype(int), 0, F.shape[1] - 1)]
        tx, ty = np.gradient(x), np.gradient(y); l = np.hypot(tx, ty) + 1e-9; tx, ty = tx / l, ty / l; w = .3 / RES; h = gaussian_filter1d(at(x, y), 5, mode='nearest'); left, right = at(x + ty * -w, y + tx * w), at(x + ty * w, y - tx * w)      # left of the way it goes, seen from the front (u right, v up)
        slope = gaussian_filter1d(np.clip((left - right) / .6, -.6, .6), 8, mode='nearest'); climb = gaussian_filter1d(np.gradient(h) / .04, 6, mode='nearest'); T = tx[:, None] * s.u + ty[:, None] * s.v; Lft = -ty[:, None] * s.u + tx[:, None] * s.v
        n = s.n - climb[:, None] * T - slope[:, None] * Lft; n /= np.linalg.norm(n, axis=1)[:, None]; P = s.o + ((x * RES + s.U[0])[:, None] * s.u + (y * RES + s.V[0])[:, None] * s.v + h[:, None] * s.n)
        real = maximum_filter(s.f, 3); step = []
        for k in range(0, len(P), 2):
            w = np.cross(T[k], n[k]); w /= np.linalg.norm(w); row = []
            for side in np.arange(-3, 4) * .12: q = P[k] + w * side - s.o; a, b = (q @ s.u - s.U[0]) / RES, (q @ s.v - s.V[0]) / RES; row.append((real[int(np.clip(b, 0, real.shape[0] - 1)), int(np.clip(a, 0, real.shape[1] - 1))] - q @ s.n) / (n[k] @ s.n))
            step.append(np.clip(row, -.24, .20))
        step = np.array(step); s.last = (x, y); print(f'   {S[-1]:.1f} m, bumps under it {np.median(s.rough[np.clip(y.astype(int),0,None), np.clip(x.astype(int),0,None)]):.2f} m, worst {s.rough[y.astype(int), x.astype(int)].max():.2f}, height {h.min():.2f} to {h.max():.2f}')
        print(f'   under the feet: nine of ten within {np.percentile(np.abs(step), 90):.2f} m of the plane, most {np.abs(step).max():.2f}'); return np.concatenate([P[::2], n[::2], step], 1)      # every 8 cm is enough
    def draw(s, f, lines):
        from PIL import Image, ImageDraw
        g = np.gradient(s.f); sh = np.clip(.55 + .9 * np.clip(-g[1] * 6, -.5, .5) - .6 * np.clip(-g[0] * 6, -.5, .5), 0, 1); im = Image.fromarray((np.where(s.ok, sh, 0) * 255).astype(np.uint8)[::-1]).convert('RGB').resize((s.h.shape[1] * 2, s.h.shape[0] * 2)); d = ImageDraw.Draw(im)
        for x, y in lines: d.line([(a * 2, (s.h.shape[0] - b) * 2) for a, b in zip(x, y)], fill=(255, 140, 40), width=3)
        im.save(f)

if __name__ == '__main__':
    look = sys.argv[sys.argv.index('--look') + 1] if '--look' in sys.argv else None; out = {}
    def site(name, m, *ways):
        L = []; print(name); out[name] = []
        for w in ways: q = m.way(*w); out[name].append([[round(float(c), 3) for c in r] for r in q]); L.append(m.last)
        if look: m.draw(f'{look}/out_{name}.png', L)
    # the starboard prow from the bridge; the port one is its mirror. u runs aft, v up, n towards the bridge
    T = load(f'{G}/assets/models/ext/ark_prows.glb'); site('prow', Map(T, (12, 0, 0), (0, 0, 1), (0, 1, 0), (-1, 0, 0), (-53.4, -5), (-8, 8), 3, 2.6), [(-48., -1.3), (-45.3, -1.25)], [(-33.8, 4.72), (-31.2, 4.8), (-28.7, 4.98)], [(-20.2, 5.8), (-18.9, 5.75)], [(-10.9, 3.1), (-9.6, 3.9)])
    # the ledge under the windows of the lab, from above, in the lab's own space: u along the ship, v to starboard
    T = load(f'{G}/assets/models/ark/lab_windows.glb'); site('ledge', Map(T, (0, .4, 0), (0, 0, 1), (1, 0, 0), (0, 1, 0), (-.5, 16.5), (-12.6, -3.), 2.2, .5), [(2.2, -7.2), (4.3, -9.35), (8., -10.25), (11.7, -9.35), (13.8, -7.2)])
    # the well before a viewing room, its wall at +X, square on: u outwards along the wall, v up, n towards the window
    T = load(f'{G}/assets/models/ark/gallery.glb'); a = np.array([.445, 0, .8955]); n = np.array([-.8955, 0, .445]); site('well', Map(T, n * -2.489, a, (0, 1, 0), n, (6., 15.5), (-5.5, 6.), 1.2, .5), [(10.75, 4.5), (11.55, 2.6), (12.45, .35), (13.3, -1.9)], [(8.5, 3.9), (8.9, 2.6), (9.3, 1.), (9.75, -.6)])
    json.dump(out, open(f'{G}/assets/models/props/crawler_out.json', 'w'), separators=(',', ':')); print('written', os.path.getsize(f'{G}/assets/models/props/crawler_out.json'), 'bytes')

"""
Measures the real surfaces under the crawlers' way points, so their feet land on metal and not in the air or inside a housing.
Reads every assets/models/ark/<id>.glb and .json, writes assets/models/props/crawler_ways.json. Run it again when a stop changes: takes a few seconds each.
For each stretch between two way points: samples of x, y, z, up x, up y, up z, and how much higher the surface is 0.3 m to port and to starboard of the walker.
"""
from kit import *; import glob
from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
A = os.path.join(OUT, 'ark'); QUIET = {'glass_bridge', 'crown', 'cabin', 'approach', 'waking_pod', 'grove'}
def solid(path):
    b = open(path, 'rb').read(); jl = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + jl]); bn = b[28 + jl:]; V, T, o = [], [], 0
    def acc(i): a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]; dt = {5126: np.float32, 5125: np.uint32, 5121: np.uint8, 5123: np.uint16}[a['componentType']]; n = {'VEC3': 3, 'SCALAR': 1}[a['type']]; return np.frombuffer(bn, dt, a['count'] * n, v['byteOffset'] + a.get('byteOffset', 0)).reshape(a['count'], n)
    def qm(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    def walk(i, R, t):
        nonlocal o
        n = g['nodes'][i]; R2 = R @ (qm(n['rotation']) if 'rotation' in n else np.eye(3)); t2 = t + R @ np.array(n.get('translation', [0, 0, 0]), float); nm = n['name']
        if 'mesh' in n and not nm.endswith('-colonly') and not nm.startswith(('mv_', 'glow_')):
            for p in g['meshes'][n['mesh']]['primitives']:
                if (mn := g['materials'][p['material']]['name']).startswith(('glass', 'glow')) and not mn.startswith('glass_floor'): continue
                v = acc(p['attributes']['POSITION']) @ R2.T + t2; V.append(v); T.append(acc(p['indices']).reshape(-1, 3).astype(np.int64) + o); o += len(v)
        for c in n.get('children', []): walk(c, R2, t2)
    for r in g['scenes'][0]['nodes']: walk(r, np.eye(3), np.zeros(3))
    V, T = np.vstack(V).astype(np.float32), np.vstack(T); s = rs.EmbreeScene(); TriangleMesh(s, V[T]); return s
def cast(s, O, D, far): return s.run(np.asarray(O, np.float32), np.asarray(D, np.float32), query='DISTANCE', dists=np.full(len(O), far, np.float32))
def smooth(a, k): w = np.hanning(k + 2)[1:-1]; w /= w.sum(); return np.convolve(np.pad(a, k // 2, 'edge'), w, 'valid')[:len(a)]
def high(a, k): p = np.pad(a, k, 'edge'); return np.max([p[i:i + len(a)] for i in range(2 * k + 1)], 0)

def lanes(P, S, L):
    """Two lanes on the floor, one each side of the middle of the path."""
    for sd, tag in ((-1, 'p'), (1, 's')):
        last, run = None, 9.
        for i in range(len(P)):
            if i: run += np.linalg.norm(P[i] - P[i - 1])
            if run < 1.25 and i < len(P) - 1: continue
            run = 0; t = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]; t = t / np.linalg.norm(t); x = np.array([t[1], 0, -t[0]]) * sd; n = f'lane{tag}_{i}'; S[n] = (np.array([P[i, 0], 0, P[i, 1]]) + x * .40, np.array([0, 1., 0]), 'floor', False)
            if last: L.add((last, n))
            last = n
def stops(id, d):
    """The same way points CrawlerLife makes: markers, or two lanes beside the middle of the path."""
    M = {m['name']: m for m in d['markers']}; P = np.array(M['path']['props']['pts'], float) if 'path' in M and 'pts' in M['path']['props'] else np.zeros((0, 2)); S, L = {}, set()
    for n, m in M.items():
        if not n.startswith('way_'): continue
        at = np.array(m['pos'], float); k = m['props'].get('kind', 'floor'); mid = P[np.argmin(((P - at[[0, 2]]) ** 2).sum(1))] if len(P) else np.array([0, at[2]]); side = np.array([at[0] - mid[0], 0, at[2] - mid[1]])
        if len(P) < 3 and id in ('waking_pod', 'cabin'): side = np.array([at[0], 0, at[2] + 2.8])
        side = np.array([1., 0, 0]) if side @ side < 1e-4 else unit(side); y = rotm(*m['rot'])[:, 1]; S[n] = (at, np.array([0, 1., 0]) if k == 'floor' else np.array([0, -1., 0]) if k == 'ceiling' else y if abs(y[1]) < .5 else -side, k, 'hull' in n)
    for n in S:
        for q in M[n]['props'].get('next', []):
            if q in S and (q, n) not in L: L.add((n, q))
    return S, L, P
def settle(s, S):
    """Wall markers seldom say which way the wall faces: try the likely ways and keep the one with metal closest behind the point and room in front."""
    bad = []
    for n, (p, up, k, hull) in list(S.items()):
        if k != 'wall': C = [(up, 0.)]
        else: C = [(up, 0.), (-up, .16)] + [(np.array(v, float), .08) for v in ((1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1))]
        best = None
        for v, pen in C:
            v = unit(v)
            for o in (.5, .3, .15):
                t = float(cast(s, [p + v * o], [-v], o + .7)[0]); room = float(cast(s, [p + v * o], [v], .5)[0])
                if t < o + .699 and room > .15:
                    a1 = unit(np.cross(v, (0, 1., 0)) if abs(v[1]) < .9 else (1., 0, 0)); a2 = np.cross(v, a1); G_ = np.array([p + v * (o + .02) + a1 * i * .24 + a2 * j * .24 for i in (-1, 0, 1) for j in (-1, 0, 1)]); q = o + .02 - cast(s, G_, np.repeat(-v[None], 9, 0), 1.2); good = np.abs(q - (o - t)) < .14; sc = abs(o - t) + pen + (1 - good.mean()) * .9; best = (sc, v, o - t, good.mean()) if best is None or sc < best[0] - .02 else best; break
        if best and (best[3] >= .64 or k == 'floor' or hull): S[n] = (p + best[1] * float(np.clip(best[2], -.46, .36)), best[1], k, hull)
        elif k != 'floor' and not hull: bad.append(n)
    for n in bad: S.pop(n)
    return bad
def footing(s, P, N, d):
    """Share of the six feet that find metal, at each of these places."""
    P, N, d = (np.atleast_2d(np.asarray(v, float)) for v in (P, N, d)); X = np.cross(d, N); X /= np.linalg.norm(X, axis=1, keepdims=True) + 1e-9; d = np.cross(N, X)
    return np.array([cast(s, P + X * x + d * z + N * .30, -N, .56) < .559 for x in (-.31, .31) for z in (-.25, 0, .25)]).mean(0)
def loose(s, d, S):
    """Work spots from markers whose standing place hangs in the air. The place is worked out as CrawlerLife.AddSpot does."""
    out = []; ids = [v for v in S.values()]
    for m in d['markers']:
        if not m['name'].startswith('weld_') or not ids: continue
        at = np.array(m['pos'], float); p, up, k, hull = min(ids, key=lambda v: np.linalg.norm(v[0] - at)); f = at - p; f = f - up * (f @ up); L = np.linalg.norm(f)
        if hull or k == 'floor' or L < .32: continue
        if footing(s, p + f / L * (L - .31), up, f / L)[0] < .6: out.append(m['name'])
    return out
def line(a, na, b, nb):
    """Straight run, by way of the corner where two surfaces meet. As Track.To in Crawler.cs."""
    P = [(a, na)]
    if -.9 < na @ nb < .94:
        ab = b - a; d = ab - na * (ab @ na); dn = d @ nb
        if abs(dn) > 1e-4:
            k = (ab @ nb) / dn
            if .02 < k < 1.6: c = a + d * k; P += [(c, na), (c, nb)]
    P.append((b, nb)); return P
def fit(s, a, b):
    out = []; Q = line(a[0], a[1], b[0], b[1])
    for (p0, n0), (p1, n1) in zip(Q, Q[1:]):
        L = np.linalg.norm(p1 - p0)
        if L < .02: continue
        k = max(2, int(L / .07) + 1); t = np.linspace(0, 1, k)[:, None]; P = p0 + (p1 - p0) * t; N = n0 + (n1 - n0) * t; N /= np.linalg.norm(N, axis=1, keepdims=True); d = unit(p1 - p0); X = np.cross(d, N); X /= np.linalg.norm(X, axis=1, keepdims=True) + 1e-9; H = {}
        for x in (-.26, 0., .26):
            # look from open space towards the surface; if the start is already buried, start from closer
            best = np.full(k, np.nan)
            for up in (.55, .34, .20, .10):
                O = P + X * x + N * up; D = cast(s, O, -N, up + .60); hit = D < up + .599; h = up - D; back = cast(s, O, N, .5); free = back > .12; use = hit & free & np.isnan(best) & (h < .40); best[use] = h[use]
            i = np.where(~np.isnan(best))[0]; H[x] = np.interp(np.arange(k), i, best[i]) if len(i) else np.zeros(k)
        c = np.clip(H[0.], -.46, .36); c = smooth(high(c, 2), min(7, k | 1) if k > 3 else 1) if k > 3 else c; lo, hi = np.clip(H[-.26] - c, -.10, .22), np.clip(H[.26] - c, -.10, .22); lo, hi = (smooth(lo, 3), smooth(hi, 3)) if k > 3 else (lo, hi); tilt = np.clip((hi - lo) / .52, -.4, .4) * .7; N2 = N - X * tilt[:, None]; N2 /= np.linalg.norm(N2, axis=1, keepdims=True); P2 = P + N * c[:, None]
        for q, n, l, r, ti in zip(P2, N2, lo, hi, tilt): out.append([round(float(v), 3) for v in (*q, *n, l + ti * .26, r - ti * .26)])
    return out
if __name__ == '__main__':
    f = os.path.join(OUT, 'props', 'crawler_ways.json'); R = json.load(open(f)) if os.path.exists(f) and sys.argv[1:] else {}
    for j in sorted(glob.glob(os.path.join(A, '*.json'))):
        id = os.path.basename(j)[:-5]; glb = j[:-5] + '.glb'
        if (sys.argv[1:] and id not in sys.argv[1:]) or not os.path.exists(glb): continue
        t = time.time(); S, L, P = stops(id, json.load(open(j)))
        if not L and (len(P) < 3 or id in QUIET): continue
        s = solid(glb); bad = settle(s, S); L = {(a, b) for a, b in L if a in S and b in S and S[a][1] @ S[b][1] > -.3 and np.linalg.norm(S[a][0] - S[b][0]) < 6.5}
        for a, b in sorted(L):
            if S[a][3] or min(S[a][1][1], S[b][1][1]) > .7: continue
            q = np.array([v[:6] for v in fit(s, S[a], S[b])], float)
            if len(q) > 1 and footing(s, q[:, :3], q[:, 3:], np.gradient(q[:, :3], axis=0)).mean() < .58: L.discard((a, b))
        if sum(not S[a][3] for a, b in L) < 6 and len(P) >= 3 and id not in QUIET: lanes(P, S, L)
        used = {n for l in L for n in l}; bad += [n for n in S if n not in used]; S = {n: v for n, v in S.items() if n in used}; R[id] = {f'{a}>{b}': fit(s, S[a], S[b]) for a, b in sorted(L)}; h = [q for v in R[id].values() for q in v]; R[id].update({'@' + n: [round(float(x), 3) for x in (*v[0], *v[1])] for n, v in S.items()}); air = loose(s, json.load(open(j)), S); R[id].update({'loose': air} if air else {}); print(f'{id}: {len(S)} way points ({len(bad)} left out: nothing to stand on; work spots in the air: {len(air)}), {len(L)} stretches, {len(h)} samples, {time.time() - t:.1f}s', flush=True)
    json.dump(R, open(f, 'w'), separators=(',', ':')); print(round(os.path.getsize(f) / 1e3), 'KB')

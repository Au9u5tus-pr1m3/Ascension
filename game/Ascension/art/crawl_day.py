"""
Holds a day in the life of the crawlers against the metal of the ship, and against each other.

    python3 art/crawl_day.py day1.bin [day2.bin ...] [--exact 400] [--worst 6] [--ways file.json]

The files come from the game itself (src/Test/CrawlDay.cs): every robot Noah could see, five times a second, as the game posed it.
Each pose is a frame. It counts as touching when any part of the robot reaches into any triangle of the stop, of a port or its lid, of a carrier or
of another robot: shell, thighs and shins by the bars that enclose them, feet when they sink in. A foot that stands still with no metal under it is
counted as floating. --exact also takes a sample of the touching frames and tries the robot's real triangles, edge by edge.
"""
from ext_crawl_fit import *
import collections
REC = np.dtype([('t', '<f4'), ('place', '<i2'), ('mode', '<i2'), ('who', '<f4'), ('b', '<f4', (4, 3)), ('j', '<f4', (6, 4, 3)), ('arm', '<f4', (3, 3))]); OLD = np.dtype(REC.descr[:-1])
def load(path):
    n = os.path.getsize(path); a = np.fromfile(path, REC if os.path.exists(path + '.lids') else OLD); lids, carts, him = {}, {}, {}
    if os.path.exists(path + '.lids'):
        b = open(path + '.lids', 'rb').read(); i = 0
        while i < len(b):
            t, pl, k, o = struct.unpack_from('<fhhf', b, i); i += 12
            if k == -2: him[round(t, 2)] = np.frombuffer(b, '<f4', 3, i); i += 12
            elif k < 0: carts.setdefault((round(t, 2), pl), []).append(np.frombuffer(b, '<f4', 12, i).reshape(4, 3)); i += 48
            else: lids[round(t, 2), pl, k] = o
    return a, json.load(open(path + '.json')), lids, carts, him
def to_local(slot, v): y = np.radians(slot['Yaw']); R = np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]]); return v @ R, R
def edges_cross(S, R, p, J, parts):
    """Do the robot's own triangles cross the stop's?"""
    t = mesh(R, p, J); a = t.reshape(-1, 3); b = np.roll(t, -1, 1).reshape(-1, 3); k = np.linalg.norm(a - b, axis=1) > .003; d, i = S.B.bars(a[k], b[k], .0004); return int((d <= 1e-6).sum())
def seg_seg(p1, q1, p2, q2):
    """Distance between straight bars; shapes are broadcast."""
    d1, d2, r = q1 - p1, q2 - p2, p1 - p2; a, e, b, c, f = (np.einsum('...i,...i->...', x, y) for x, y in ((d1, d1), (d2, d2), (d1, d2), (d1, r), (d2, r))); den = a * e - b * b; s = np.clip(np.where(den > 1e-9, (b * f - c * e) / np.maximum(den, 1e-9), 0), 0, 1); t = np.clip((b * s + f) / np.maximum(e, 1e-9), 0, 1); s = np.clip((b * t - c) / np.maximum(a, 1e-9), 0, 1); return np.linalg.norm(r + d1 * s[..., None] - d2 * t[..., None], axis=-1)
_ports = {}
def dressed(id, ways):
    """The stop as the game shows it: with its ports in it. Drills the holes first when that has not been done yet."""
    S = Stop(id); w = ways.get('stops', {}).get(id) if ways.get('v') == 2 else None; T = []
    for q in (w or {}).get('q', []) + (w or {}).get('z', []): M = np.eye(4); M[:3, :3] = np.array(q['x'], float).reshape(3, 3).T / 1000; M[:3, 3] = np.array(q['o'], float) / 1e4; T.append(M)
    if T:
        if not bored(S.J): S = S.drilled(T)
        S = S.plus(np.concatenate([set_in(M, port_mesh()[0]) for M in T]))
    S.ports = T; S.lids = {}; return S
def lid(S, k, a):
    a = round(a * LID_UP / 2) * 2; key = (k, a)
    if key not in S.lids: S.lids[key] = Tris(f32(set_in(S.ports[k], lid_at(a))))
    return S.lids[key]
def check(path, exact=0, worst=0, say=print, stops=None, ways=None, keep_=False):
    a, M, lids, carts, him = load(path); tot = collections.Counter(); per = {}; stops = stops if stops is not None else {}; low = []; ways = ways or json.load(open(WAYS)); arm_ = 'arm' in a.dtype.names
    for pl in np.unique(a['place']):
        slot = M[pl]; q = a[a['place'] == pl]; id = slot['Id']
        if not os.path.exists(f'{ARK}/{id}.glb'): continue
        S = stops.get(id) or dressed(id, ways)
        if keep_: stops[id] = S
        R0 = to_local(slot, np.zeros(3))[1]; at = np.array(slot['At']); X = np.einsum('nki,ij->nkj', q['b'][:, :3], R0); R = np.stack([X[:, 0], X[:, 1], X[:, 2]], -1); p = (q['b'][:, 3] - at) @ R0; J = (q['j'] - at) @ R0; n = len(q)
        A, B, r = shell_bars(R, p); a2, b2, r2 = leg_bars(J); a2, b2 = a2.reshape(n, 24, 3), b2.reshape(n, 24, 3); r2 = np.tile(r2, 6); hold = np.tile([0, 0, 0, .009], 6)
        if arm_: C = (q['arm'] - at) @ R0; A = np.concatenate([A, C[:, :1], C[:, 1:2]], 1); B = np.concatenate([B, C[:, 1:2], C[:, 1:2] + (C[:, 2:3] - C[:, 1:2]) * .72], 1); r = np.r_[r, .022, .013]; fold = [k for k in range(len(SHELL)) if abs(SHELL[k][0][0] - .044) < 1e-6 and SHELL[k][0][2] < -.12]; keep = [k for k in range(len(r)) if k not in fold]; A, B, r = A[:, keep], B[:, keep], r[keep]
        d, _ = S.B.bars(A, B, np.broadcast_to(r + .03, A.shape[:-1])); sh = (d - r).min(1); d, _ = S.B.bars(a2, b2, np.broadcast_to(r2 + .02, a2.shape[:-1])); lg = (d - r2 + hold).min(1); ft = S.B.near(J[:, :, 3], .4)[0]; ts = np.round(q['t'].astype(float), 2); lift = np.zeros(n, bool); cart = np.zeros(n, bool); mates = np.zeros(n, bool); him_ = np.zeros(n, bool)
        for k, T in enumerate(S.ports):
            for z in np.where(np.linalg.norm(p - T[:3, 3], axis=1) < 1.5)[0]:
                b = lid(S, k, lids.get((ts[z], pl, k), 0)); m = min(float((b.bars(A[z], B[z], r + .03)[0] - r).min()), float((b.bars(a2[z], b2[z], r2 + .02)[0] - r2 + hold).min())); ft[z] = np.minimum(ft[z], b.near(J[z, :, 3], .4)[0]); lift[z] = m < -.004
                if m < -.004: low.append((m, slot['Key'], float(ts[z]), np.round(p[z], 2).tolist(), int(q['mode'][z]), 'lid'))
        # each other: every pair within a metre at the same moment
        aa, bb, rr = np.concatenate([A, a2], 1), np.concatenate([B, b2], 1), np.r_[r, r2]; T_ = cKDTree(np.column_stack([p[:, 0] + ts * 1000, p[:, 1:]])); pr = T_.query_pairs(1., output_type='ndarray')
        for k in range(0, len(pr), 400):
            i, j = pr[k:k + 400].T; m = (seg_seg(aa[i][:, :, None], bb[i][:, :, None], aa[j][:, None], bb[j][:, None]) - rr[:, None] - rr[None]).min((1, 2)); h = m < -.004; mates[i[h]] = mates[j[h]] = True; low += [(float(m[z]), slot['Key'], float(ts[i[z]]), np.round(p[i[z]], 2).tolist(), int(q['mode'][i[z]]), 'mate at', np.round(p[j[z]], 2).tolist()) for z in np.where(h)[0][:20]]
        # Noah: a body 40 cm across
        h = np.array([him.get(t, (0, 99, 0)) for t in ts], float); h = (h - at) @ R0; i = np.where(np.linalg.norm((p - h)[:, [0, 2]], axis=1) < 1.3)[0]
        if len(i): m = (seg_seg(aa[i], bb[i], (h[i] + [0, .25, 0])[:, None], (h[i] + [0, 1.66, 0])[:, None]) - rr).min(1) - .20; tot['nearest him'] = min(tot.get('nearest him', 9.), float(m.min())); him_[i[m < 0]] = True; low += [(float(m[z]), slot['Key'], float(ts[i[z]]), np.round(p[i[z]], 2).tolist(), int(q['mode'][i[z]]), 'Noah at', np.round(h[i[z]], 2).tolist()) for z in np.where(m < 0)[0][:20]]
        for t in {t for t, k in carts if k == pl}:
            g = np.where(ts == t)[0]
            for c in carts[t, pl]:
                c = np.vstack([c[:3] @ R0, (c[3] - at) @ R0]); ca = np.array([v[0] @ c[:3] + c[3] for v in CART]); cb = np.array([v[1] @ c[:3] + c[3] for v in CART]); cr = CART[:, 2, 0]; tot['carts'] += 1; tot['cart touch'] += int((S.B.bars(ca, cb, cr + .02)[0] < cr - .004).any())
                for i in g:
                    if np.linalg.norm(p[i] - c[3]) < 1. and (seg_seg(aa[i][:, None], bb[i][:, None], ca[None], cb[None]) - rr[:, None] - cr[None]).min() < -.004: cart[i] = True
        # planted: the same foot of the same robot in the same place a moment ago or a moment later
        still = np.zeros((n, 6), bool)
        for w in np.unique(q['who']):
            i = np.where(q['who'] == w)[0]
            if len(i) > 1: m = (np.linalg.norm(np.diff(J[i][:, :, 3], axis=0), axis=2) < .0008) & (np.diff(q['t'][i]) < .4)[:, None]; still[i[1:]] |= m; still[i[:-1]] |= m
        t_shell = sh < -.004; t_leg = lg < -.004; t_foot = (ft < BALL - .004).any(1); up = still & (ft > BALL + .008); fl = up.sum(1) > 1; touch = t_shell | t_leg | t_foot | lift | mates | cart | him_
        c = dict(frames=n, touch=int(touch.sum()), shell=int(t_shell.sum()), leg=int(t_leg.sum()), foot=int(t_foot.sum()), floating=int(fl.sum()), held=int((up.sum(1) == 1).sum()), lid=int(lift.sum()), mate=int(mates.sum()), cart=int(cart.sum()), noah=int(him_.sum())); near_ = tot.pop('nearest him', 9.); tot.update(c); tot['nearest him'] = near_; e = per.setdefault(slot['Key'], collections.Counter()); e.update(c)
        if exact and touch.any():
            i = np.random.default_rng(3).permutation(np.where(touch)[0])[:max(1, exact // 20)]; k = sum(edges_cross(S, R[z], p[z], J[z], None) > 0 for z in i); tot['tried'] += len(i); tot['real'] += k
        for z in np.where(t_foot)[0][:6]: i = int(np.argmin(ft[z])); low.append((float(ft[z, i] - BALL), slot['Key'], float(ts[z]), np.round(p[z], 2).tolist(), int(q['mode'][z]), 'foot', i, np.round(J[z, i, 3], 3).tolist()))
        for z in np.argsort(np.minimum(sh, lg))[:2]: low.append((float(min(sh[z], lg[z])), slot['Key'], float(q['t'][z]), np.round(p[z], 2).tolist(), int(q['mode'][z]), 'shell' if sh[z] < lg[z] else 'leg'))
    f = max(1, tot['frames']); say(f"{os.path.basename(path)}: {tot['frames']} frames, touching {tot['touch']} ({100 * tot['touch'] / f:.2f}%): shell {tot['shell']}, legs {tot['leg']}, feet sunk in {tot['foot']}, lids {tot['lid']}, each other {tot['mate']}, carriers {tot['cart']}, Noah {tot['noah']} (nearest {tot['nearest him']:.2f} m); standing on nothing {tot['floating']} ({100 * tot['floating'] / f:.2f}%), one leg held up {tot['held']}; carriers seen {tot['carts']}, touching {tot['cart touch']}" + (f"; real triangles crossed in {tot['real']} of {tot['tried']} tried" if tot['tried'] else ''))
    if worst:
        for v in sorted(low, key=lambda v: v[0])[:worst]: say('   ', *v)
    return tot, per
if __name__ == '__main__':
    v = sys.argv[1:]; opt = lambda k, d: v[v.index(k) + 1] if k in v else d; ex, wo, wy = int(opt('--exact', 0)), int(opt('--worst', 0)), opt('--ways', None); files = [x for i, x in enumerate(v) if not x.startswith('--') and (i == 0 or not v[i - 1].startswith('--'))]; T = collections.Counter(); P_ = {}; st = {}; wy = json.load(open(wy)) if wy else None
    for x in files:
        t, p = check(x, ex, wo, stops=st, ways=wy); T.update(t); [P_.setdefault(k, collections.Counter()).update(c) for k, c in p.items()]
    K = ('frames', 'touch', 'shell', 'leg', 'foot', 'lid', 'mate', 'cart', 'noah', 'floating'); print(f"{'stop':16s}" + ''.join(f'{k:>9s}' for k in K))
    for k, c in sorted(P_.items(), key=lambda x: -x[1]['touch']): print(f'{k:16s}' + ''.join(f'{c[q]:9d}' for q in K))
    print(f"{'ALL':16s}" + ''.join(f'{T[q]:9d}' for q in K))

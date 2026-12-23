"""
Holds a day in the life of the crawlers against the metal of the ship.

    python3 art/crawl_day.py day1.bin [day2.bin ...] [--exact 400] [--worst 6]

The files come from the game itself (src/Test/CrawlDay.cs): every robot Noah could see, five times a second, as the game posed it.
Each pose is a frame. It counts as touching when any part of the robot reaches into any triangle of the stop: shell, thighs and shins by the
bars that enclose them, feet when they sink in. A foot that stands still with no metal under it is counted as floating.
--exact also takes a sample of the touching frames and tries the robot's real triangles, edge by edge.
"""
from ext_crawl_fit import *
import collections
REC = np.dtype([('t', '<f4'), ('place', '<i2'), ('mode', '<i2'), ('who', '<f4'), ('b', '<f4', (4, 3)), ('j', '<f4', (6, 4, 3))])
def load(path):
    a = np.fromfile(path, REC); m = json.load(open(path + '.json')); return a, m
def to_local(slot, v): y = np.radians(slot['Yaw']); R = np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]]); return v @ R, R
def edges_cross(S, R, p, J, parts):
    """Do the robot's own triangles cross the stop's? parts: which of shell and legs to try."""
    t = mesh(R, p, J); a = t.reshape(-1, 3); b = np.roll(t, -1, 1).reshape(-1, 3); k = np.linalg.norm(a - b, axis=1) > .003; d, i = S.B.bars(a[k], b[k], .0004); return int((d <= 1e-6).sum())
def check(path, exact=0, worst=0, say=print, stops=None):
    a, M = load(path); tot = collections.Counter(); per = {}; stops = stops if stops is not None else {}; low = []
    for pl in np.unique(a['place']):
        slot = M[pl]; q = a[a['place'] == pl]; id = slot['Id']
        if not os.path.exists(f'{ARK}/{id}.glb'): continue
        S = stops.get(id) or stops.setdefault(id, Stop(id)); R0 = to_local(slot, np.zeros(3))[1]; at = np.array(slot['At']); X = np.einsum('nki,ij->nkj', q['b'][:, :3], R0); R = np.stack([X[:, 0], X[:, 1], X[:, 2]], -1); p = (q['b'][:, 3] - at) @ R0; J = (q['j'] - at) @ R0; n = len(q)
        A, B, r = shell_bars(R, p); d, _ = S.B.bars(A, B, np.broadcast_to(r + .03, A.shape[:-1])); sh = (d - r).min(1); a2, b2, r2 = leg_bars(J); d, _ = S.B.bars(a2, b2, r2 + .02); lg = (d - r2); an = lg[:, :, 3].min(1); lg = lg[:, :, :3].min((1, 2)); ft = S.B.near(J[:, :, 3], .4)[0]
        # planted: the same foot of the same robot in the same place a moment ago or a moment later
        still = np.zeros((n, 6), bool)
        for w in np.unique(q['who']):
            i = np.where(q['who'] == w)[0]
            if len(i) > 1: m = (np.linalg.norm(np.diff(J[i][:, :, 3], axis=0), axis=2) < .0008) & (np.diff(q['t'][i]) < .4)[:, None]; still[i[1:]] |= m; still[i[:-1]] |= m
        t_shell = sh < -.004; t_leg = (lg < -.004) | (an < -.004); t_foot = (ft < BALL - .004).any(1); fl = (still & (ft > BALL + .008)).any(1); touch = t_shell | t_leg | t_foot; c = dict(frames=n, touch=int(touch.sum()), shell=int(t_shell.sum()), leg=int(t_leg.sum()), foot=int(t_foot.sum()), floating=int(fl.sum())); tot.update(c); e = per.setdefault(slot['Key'], collections.Counter()); e.update(c)
        if exact and touch.any():
            i = np.random.default_rng(3).permutation(np.where(touch)[0])[:max(1, exact // 20)]; k = sum(edges_cross(S, R[z], p[z], J[z], None) > 0 for z in i); tot['tried'] += len(i); tot['real'] += k
        for z in np.argsort(np.minimum(sh, lg))[:2]: low.append((float(min(sh[z], lg[z], an[z])), slot['Key'], float(q['t'][z]), np.round(p[z], 2).tolist(), int(q['mode'][z]), 'shell' if sh[z] < lg[z] else 'leg'))
    f = max(1, tot['frames']); say(f"{os.path.basename(path)}: {tot['frames']} frames, touching {tot['touch']} ({100 * tot['touch'] / f:.2f}%): shell {tot['shell']}, legs {tot['leg']}, feet sunk in {tot['foot']}; standing on nothing {tot['floating']} ({100 * tot['floating'] / f:.2f}%)" + (f"; real triangles crossed in {tot['real']} of {tot['tried']} tried" if tot['tried'] else ''))
    if worst:
        for v in sorted(low)[:worst]: say('   ', *v)
    return tot, per
if __name__ == '__main__':
    v = sys.argv[1:]; ex = int(v[v.index('--exact') + 1]) if '--exact' in v else 0; wo = int(v[v.index('--worst') + 1]) if '--worst' in v else 0; files = [x for i, x in enumerate(v) if not x.startswith('--') and (i == 0 or v[i - 1] not in ('--exact', '--worst'))]; T = collections.Counter(); P_ = {}; st = {}
    for x in files:
        t, p = check(x, ex, wo, stops=st); T.update(t); [P_.setdefault(k, collections.Counter()).update(c) for k, c in p.items()]
    print(f"{'stop':16s} {'frames':>8s} {'touching':>9s} {'shell':>7s} {'legs':>7s} {'sunk':>7s} {'floating':>9s}")
    for k, c in sorted(P_.items(), key=lambda x: -x[1]['touch']): print(f"{k:16s} {c['frames']:8d} {c['touch']:9d} {c['shell']:7d} {c['leg']:7d} {c['foot']:7d} {c['floating']:9d}")
    print(f"{'ALL':16s} {T['frames']:8d} {T['touch']:9d} {T['shell']:7d} {T['leg']:7d} {T['foot']:7d} {T['floating']:9d}")

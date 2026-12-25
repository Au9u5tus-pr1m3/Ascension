from shapes import *; from scipy.spatial import cKDTree
def grow(seed=7, crown=(0, .92, 0), size=(.62, .56, .62), points=4200, step=.022, reach=.20, kill=.040, trunk=.30):
    """A tree that grows towards free space."""
    r = np.random.default_rng(seed); B = np.array([[0, .10, 0, .52], [-.62, -.12, .10, .40], [.60, -.05, -.12, .42], [-.28, .34, -.30, .40], [.30, .40, .22, .38], [.10, -.10, .62, .38], [-.14, -.06, -.62, .36], [-.92, -.30, -.20, .24], [.95, -.26, .16, .25], [.42, .12, -.50, .32], [-.40, .16, .46, .32]]); j = r.integers(0, len(B), points); q = r.normal(size=(points, 3)); q = q / np.linalg.norm(q, axis=1, keepdims=True) * r.random((points, 1)) ** (1 / 2.6) * B[j, 3:] * [1, .74, 1] + B[j, :3]; q = q * size + crown
    P = [np.array([0, 0, 0.])]; par = [-1]; d = np.array([0.03, 1, .02])
    while P[-1][1] < trunk: d = unit(d + r.normal(size=3) * [.12, 0, .12]); P.append(P[-1] + d * step); par.append(len(P) - 2)
    for _ in range(400):
        T = cKDTree(np.array(P)); di, ix = T.query(q); near = di < reach
        if not near.any(): near = di < di.min() * 1.2
        ix, v = ix[near], unit(q[near] - np.array(P)[ix[near]]); acc = {}
        for i, w in zip(ix, v): acc.setdefault(int(i), []).append(w)
        new = []
        for i, w in acc.items():
            s = np.sum(w, 0); s = unit(s + r.normal(size=3) * .25 + [0, .1, 0]); p = P[i] + s * step
            if len(new) and np.min(np.linalg.norm(np.array([x[0] for x in new]) - p, axis=1)) < step * .3: continue
            new.append((p, i))
        if not new: break
        for p, i in new: P.append(p); par.append(i)
        T = cKDTree(np.array(P)); q = q[T.query(q)[0] > kill]
        if len(q) < 5: break
    P, par = np.array(P), np.array(par); kids = np.zeros(len(P), int); np.add.at(kids, par[1:], 1); R = np.zeros(len(P)); e = 2.35; tip = .0024
    for i in range(len(P) - 1, -1, -1):
        if kids[i] == 0: R[i] = tip ** e
        if par[i] >= 0: R[par[i]] += R[i]
    R = R ** (1 / e); return P, par, R, kids == 0
def tree(wood=420000, leaves=900000, seed=7, **k):
    P, par, R, tips = grow(seed, **k); i = np.arange(1, len(P)); a, b = P[par[i]], P[i]; ra, rb = np.minimum(R[par[i]], R[i] * 1.6), R[i]; d = np.linalg.norm(b - a, axis=1); w = d * (ra + rb + .004); c = RG.choice(len(i), wood, p=w / w.sum()); f = RG.random((wood, 1)); t = unit(b - a)[c]
    u = unit(np.cross(t, np.where(np.abs(t[:, 1:2]) < .9, [[0, 1., 0]], [[1., 0, 0]]))); v = np.cross(t, u); th = RG.random((wood, 1)) * 2 * np.pi; n = u * np.cos(th) + v * np.sin(th); y = a[c] + (b - a)[c] * f; fl = 1 + .9 * np.exp(-y[:, 1] / .05) * (.6 + .4 * np.cos(5 * th[:, 0] + 1)); rr = (ra[c] + (rb - ra)[c] * f[:, 0]) * fl * (1 + .10 * np.sin(th[:, 0] * 7 + y[:, 1] * 30))
    W = Sand(y + n * rr[:, None], n, a=lerp(srgb(.36, .25, .17), srgb(.52, .38, .25), RG.random((wood, 1))), r=.0026)
    # leaves hang in bunches round the ends of the twigs
    ends = np.nonzero(tips | (R < .0042))[0]; m = 22000; c = P[ends[RG.integers(0, len(ends), m)]] + RG.normal(size=(m, 3)) * .016; nn = unit(RG.normal(size=(m, 3)) + [0, 1.3, 0] + unit(c - [0, 1.0, 0]) * .9); j = RG.integers(0, m, leaves); q = RG.normal(size=(leaves, 3)); q -= nn[j] * (q * nn[j]).sum(1, keepdims=True); q = unit(q) * np.sqrt(RG.random((leaves, 1))) * .0125
    l = Sand(c[j] + q + nn[j] * RG.normal(size=(leaves, 1)) * .0015, nn[j], a=lerp(srgb(.15, .30, .10), srgb(.44, .56, .21), np.clip(RG.random((m, 1))[j] * .8 + RG.random((leaves, 1)) * .3, 0, 1)), r=.0021)
    W.x['leaf'] = np.zeros(wood, np.int8); l.x['leaf'] = np.ones(leaves, np.int8); return W, l
if __name__ == '__main__':
    t = time.time(); w, l = tree(); s = join(w, l).order(); print(len(s), time.time() - t)
    c = Cam((-.2, .9, 3.1), (0, .78, 0), 34, stop=.012); x, _, _ = draw(s, c, light=Light(key=(-.65, .55, .45), kc=(3.4, 2.7, 1.8), rim=(.6, .3, -.7), rc=(.5, .75, 1.1), up=(.05, .07, .09), reach=.06, ao=1.6), S=16, tell=True); cv2.imwrite('/home/claude/work/tree.jpg', film(x), [1, 92])

"""82.8 - 90.9  They found things for us. Faster than we could look. Then faster than we could ask."""
from shapes import *
WARM, ICE = np.array([3.2, 1.75, .65]), np.array([1.5, 2.3, 3.4])
def rack(w, d, h, m, seed, side=1):
    """A tower of shelves: slabs with dark gaps, posts, a crown. Only what the street sees gets grains. side: the street lies at -x (1) or +x (-1)."""
    r = np.random.default_rng(seed); at, sz, y = [], [], .10; at.append((0, 0, 0)); sz.append((w * 1.10, .10, d * 1.10)); n = 0
    while y < h - .12:
        hh = r.choice([.085, .085, .12, .17]); k = r.choice([1, 1, 1, .94, .90]); hh = min(hh, h - y); at.append((0, y, 0)); sz.append((w * k, hh * .80, d * k)); y += hh; n += 1
        if r.random() < .10 and y > .8: at.append((0, y, 0)); sz.append((w * 1.06, .035, d * 1.06)); y += .06
    for a in (-1, 1):
        for b in (-1, 1): at.append((a * w * .5, 0, b * d * .5)); sz.append((.05, h, .05))
    for i in range(r.integers(1, 4)): k = .75 - .2 * i; at.append((0, h + i * .09, 0)); sz.append((w * k, .09, d * k))
    if r.random() < .6: at.append((r.uniform(-.2, .2) * w, h, r.uniform(-.2, .2) * d)); sz.append((.018, r.uniform(.4, .9), .018))
    s = boxes(at, sz, int(m * 1.9), .004, a=SAND, r=.0052); keep = (s.x['f'] == (0 if side > 0 else 1)) | (s.x['f'] == 4) | (s.x['f'] == 3) | ((s.x['f'] == 5) & (RG.random(len(s)) < .25)); s = s.pick(keep); s = s.pick(RG.permutation(len(s))[:m]); b = s.x['b']; tone = r.random(len(at)); s.a = (lerp(BRASS * .75, SAND, tone[b][:, None]) * (.85 + .25 * RG.random((len(s), 1)))).astype(F32)
    # slots and small lamps on the fronts
    uvw, f = s.x['uvw'], s.x['f']; along = np.where(f == 4, uvw[:, 0], uvw[:, 2]); slab = (np.array(sz)[b][:, 1] > .05) & (np.array(sz)[b][:, 1] < .2) & ((f == 0) | (f == 1) | (f == 4)); slot = slab & (((along * 26) % 1) < .30) & (np.abs(uvw[:, 1] - .5) < .30); s.a[slot] *= .22
    cell = np.floor(along * 26) + 100 * b; lit = slab & (((along * 26) % 1) > .55) & (np.abs(uvw[:, 1] - .5) < .22) & (hash01(cell, seed) < .10); s.e = np.zeros_like(s.p); s.e[lit] = np.where((hash01(cell[lit], seed + 3) < .82)[:, None], WARM, ICE) * (.4 + 1.2 * hash01(cell[lit], seed + 7))[:, None]; s.x = {}; return s
def tile(m, L): 
    x, z = (RG.random((2, m)) - .5) * L; e = .02; f = lambda x, z: .010 * np.sin(x * 2 * np.pi / L * 5 + 1.2 * np.sin(z * 2 * np.pi / L * 2)) + .006 * np.sin(z * 2 * np.pi / L * 7 + np.sin(x * 2 * np.pi / L * 3)); y = f(x, z); n = unit(np.stack([-(f(x + e, z) - y) / e, np.ones(m), -(f(x, z + e) - y) / e], 1)); return Sand(np.stack([x, y, z], 1), n, a=SAND * .62, r=.0036, e=np.zeros((m, 3)))
class City:
    t0, t1, ROW = 82.75, 91.1, 1.75; expo = 1.0
    def __init__(s, k=1.):
        s.h = [2.6, 3.4, 4.2, 5.2]; s.T = [rack(1.25, 1.3, h, int(300000 * k), 10 + i, side) for side in (1, -1) for i, h in enumerate(s.h)] + [tile(int(260000 * k), s.ROW)]; s.cp = Copies(s.T, 12000000); s.k = k
        z = Path((82.7, 0), (84.6, 5.2), (86.0, 13.5), (87.6, 32.), (89.0, 62.), (90.3, 104.), (91.2, 134.)); s.z = z
        s.xy = Path((82.7, (.10, .55)), (84.6, (-.18, .85)), (86.4, (.22, 1.05)), (88.0, (-.12, 1.30)), (89.4, (.05, 1.5)), (91.2, (0, 2.2))); s.up = Path((82.7, .10), (85.5, .16), (88.5, .22), (89.6, .30), (91.2, 1.10)); s.le = Path((82.7, 24), (86, 21), (90, 17), (91.2, 16)); s.ro = Path((82.7, -3), (85, 2.5), (87.4, -3), (89.4, 1.5), (91.2, 0))
        g = np.random.default_rng(5); n = 420; s.sx = np.where(g.random(n) < .5, g.uniform(-.86, .86, n), np.sign(g.random(n) - .5) * g.uniform(.86, .94, n)); s.sy = g.uniform(.10, 2.9, n) ** 1.0; s.sv = g.uniform(14, 34, n) * np.where(g.random(n) < .78, 1, -1); s.sz = g.uniform(0, 1, n); s.sc = np.where(g.random((n, 1)) < .62, ICE, WARM) * g.uniform(.5, 1.5, (n, 1))
    def cam(s, t): x, y = s.xy(t); z = s.z(t); u = s.up(t); return Cam((x, y, z), (x * .4, y + u * 3, z + 6), s.le(t), stop=.010, focus=5.5, roll=s.ro(t))
    def frame(s, t, W, H, S):
        cz = s.z(t); R = s.ROW; F = W * s.le(t) / 24.9; k0 = int(np.floor(cz / R)) - 1; ks = np.arange(k0, k0 + 34); W_, T_, K_ = [], [], []
        for side in (-1, 1):
            for l in range(4):
                h = hash01(ks, l, side); v = (h * 4).astype(int) if l == 0 else np.minimum((h * 3).astype(int) + 1, 3); x = side * (.98 + .625 + l * 1.62) + (hash01(ks, l, side + 9) - .5) * .10; z = ks * R; dz = z - cz; di = np.hypot(np.hypot(x, np.maximum(dz, 0)), .4); reach = 17 + 9 * hash01(ks, l, side + 4) + l * 3 + 14 * ss(86, 89, t); e = np.clip((reach - dz) / (8 + 9 * ss(86, 89, t)), 0, 1); e = 1 - (1 - e) ** 3; sy = 1 + .30 * l + .25 * hash01(ks, l, side + 2); yaw = np.radians((1 - e) * 34 * side); hi = np.array(s.h)[v] * sy + .9
                a = np.stack([x, -(1 - e) * hi, z, np.sin(yaw), np.cos(yaw), np.ones(34), sy, np.ones(34), np.ones(34), np.full(34, -.02), np.ones(34)], 1); q = np.clip((s.T[0].r[0] * F / (di * 1.15)) ** 2, 0, 1) * (1. if l == 0 else .30 if l == 1 else .14); q = np.maximum(q, .012); a[:, 8] = np.minimum(1 / np.sqrt(np.maximum(q, 1e-4)), 5.5) * (1. if l == 0 else .8); on = e > .01; W_.append((v + (0 if side > 0 else 4))[on]); T_.append(a[on]); K_.append((q * len(s.T[0]))[on])
        for i in range(-5, 6):
            z = ks * R; di = np.hypot(np.hypot(i * R, z - cz), s.xy(t)[1]); q = np.clip((s.T[-1].r[0] * F / (di * 1.1)) ** 2, .010, 1) * (1 if abs(i) < 2 else .5); a = np.stack([np.full(34, i * R), np.zeros(34), z, np.zeros(34), np.ones(34), np.ones(34), np.ones(34), np.ones(34), np.minimum(1 / np.sqrt(q), 9), np.full(34, -9.), np.ones(34)], 1); W_.append(np.full(34, 8)); T_.append(a); K_.append(q * len(s.T[-1]))
        c = s.cp.put(np.concatenate(W_), np.concatenate(T_), np.concatenate(K_)); n = len(c)
        # threads of light, faster and faster
        m = 700; sp = 1 + 2.2 * ss(85.4, 88.4, t) + 1.2 * ss(88.4, 90, t); lng = .25 + 1.1 * ss(85.0, 89, t); vis = ss(83.4, 84.6, t); L_ = 62.; tt = (t - 82) + 1.6 * np.maximum(t - 85.4, 0) ** 1.6; z0 = cz - 3 + ((s.sz * L_ + s.sv * tt - cz * .0) % L_); u = RG.random((len(s.sx), m)); z = z0[:, None] - np.sign(s.sv)[:, None] * u * lng * (.6 + np.abs(s.sv)[:, None] / 26); q = np.zeros((len(s.sx), m, 3), F32); g = RG.normal(size=(2, len(s.sx), m)) * .0035; q[..., 0] = s.sx[:, None] + g[0]; q[..., 1] = s.sy[:, None] + g[1]; q[..., 2] = z; e = (s.sc[:, None, :] * ((1 - u) ** 1.5)[..., None] * 2.6 * vis).astype(F32); st = Sand(q.reshape(-1, 3), np.tile(np.array([[0, 1, 0]], F32), (len(s.sx) * m, 1)), a=(0, 0, 0), r=.0034, e=e.reshape(-1, 3))
        st.r = np.where(np.abs(st.p[:, 2] - cz) > .3, .0034 * np.maximum(1, (st.p[:, 2] - cz) / 7), 0).astype(F32); a = join(c, st); ca, cb = s.cam(t), s.cam(t + SHUT); lo, hi = np.array([-7.5, -.1, cz - 1.]), np.array([7.5, 6.5, cz + 26.])
        li = Light(key=(-.42, .74, -.52), kc=KEY * .95, rim=(.55, .20, .82), rc=COLD * 1.2, up=(.05, .065, .10), down=(.05, .032, .018), reach=.16, ao=1.7, rough=.25, spark=1.6); x, cov, zv = draw(a, ca, cb, None, li, W, H, S, (lo, hi), t, res=3072, cells=190)
        fog = np.exp(-np.maximum(np.where(zv > 1e8, 60, zv) - 5, 0) / 17)[..., None]; x = x * fog + (1 - fog) * np.array([.050, .040, .034], F32) * (.55 + .6 * ss(83.5, 86, t)); return x * float(ss(82.8, 83.9, t))
if __name__ == '__main__':
    from shots import still; still(City(), sys.argv[1:], 's2')

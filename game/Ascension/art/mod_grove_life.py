"""
The six kinds of living thing that take root in the Grove. Small separate parts, made at rest; the shaders in shaders/ship/grove_*.gdshader
unroll, open, swim and sway them, and src/Ship/Modules/Grove.cs plants them. UV carries (how far along the part, where it joins), wear carries veins and edges.
"""
from parts_port import *
m = Mod('grove_life', 0, 3); g = m.rng
def sheet(P, U, W=None, flip=False): return grid(P, U=np.asarray(U, float).reshape(-1, 2), W=W, flip=flip)
def put(name, *ps, mat='life'):
    m.part(name, (0, 0, 0))
    for p, r in ps: m.add(p, mat, rnd=r)
    m.body()

# ---------------------------------------------------------------- 0 frond: a straight stem one long; the shader winds it up like a watch spring
def blade(L, w, n=11, k=5, cup=.18):
    """One leaflet along +x: a thin foot that widens into a cupped paddle, folded along a bright midrib."""
    t = np.linspace(0, 1, n); s = np.linspace(-1, 1, k); T, S = np.meshgrid(t, s, indexing='ij'); half = w * (.30 + .10 * np.sin(T * 9) * .3 + .95 * np.exp(-((T - .70) / .24) ** 2)) * np.clip((1 - T) * 7, 0, 1) ** .5 * np.clip(T * 9 + .25, 0, 1); x = T * L * (1 - .06 * S ** 2 * T); y = S * half + .16 * L * T ** 2 - .05 * L * np.sin(T * math.pi); z = cup * L * (S ** 2 * half / w * .55 - T ** 2.2 * .8 + .25 * np.sin(T * math.pi)) + .010 * L * np.sin(T * 21) * np.abs(S); return np.stack([x, y, z], -1), T, S
ps = []; ss = np.linspace(0, 1, 60); rad = .0085 * (1 - ss * .80) * (1 + .35 * np.exp(-ss * 14)); a = np.linspace(0, tau, 8, endpoint=False); P = np.stack([np.column_stack([np.cos(a) * r, np.full(8, s), np.sin(a) * r]) for s, r in zip(ss, rad)]); ps.append((grid(P, False, True, U=np.stack([np.zeros((60, 8)), np.repeat(ss[:, None], 8, 1)], -1).reshape(-1, 2), W=np.full((60, 8), .25), flip=True), .5))
N = 25
for i in range(N):
    s = .11 + .87 * (i / (N - 1)) ** .92; ln = .250 * math.sin(math.pi * min(1, (s * .93 + .07)) ** 1.25) ** .85 + .012; tw = math.radians(34 * math.sin(s * 5) * .5)
    for side in (-1, 1):
        V, T, S = blade(ln, ln * .105 + .0035); d = math.radians(62 - 34 * s); R = rotm(0, 0, 90 - math.degrees(d) - 18); q = V.reshape(-1, 3) @ R.T; q = q * [side, 1, 1]; c, sn = math.cos(tw * side), math.sin(tw * side); q = np.column_stack([q[:, 0] * c + q[:, 2] * sn, q[:, 1], -q[:, 0] * sn + q[:, 2] * c]) + [0, s, 0]
        ps.append((sheet(q.reshape(V.shape), np.stack([T, np.full_like(T, s)], -1), np.clip(1 - np.abs(S) * 2.2, 0, 1) * .8 + np.clip((np.abs(S) - .8) * 5, 0, 1) * .45, flip=side > 0), g.random())); e = q.reshape(V.shape)[-1, 2]
        b = ball(.0052 * (.5 + ln * 3), 8, 6); b.U = np.column_stack([np.full(len(b.V), 1.0), np.full(len(b.V), s)]); b = b.moved(e); b.W = np.ones(len(b.V), np.float32); ps.append((b, g.random()))
put('frond', *ps)

# ---------------------------------------------------------------- 1 moss: a whorl of tiny keeled leaves, and a hair-thin stalk with a light in its head
ps = []
for j in range(3):
    for i in range(6 - j):
        az = (i + j * .5) / (6 - j) * tau + g.uniform(-.2, .2); ln = .66 - j * .13; el = math.radians(20 + j * 21); t = np.linspace(0, 1, 4); s = np.array([-1, 0, 1.]); T, S = np.meshgrid(t, s, indexing='ij'); w = .19 * np.sin(np.clip(T * .94 + .06, 0, 1) * math.pi) ** .7; x = T * ln; out = x * math.cos(el); up = x * math.sin(el) + .16 * j - .22 * T ** 2 * ln + np.abs(S) * w * .5; q = np.stack([out * math.cos(az) - S * w * math.sin(az), up, out * math.sin(az) + S * w * math.cos(az)], -1); ps.append((sheet(q, np.stack([T, np.full_like(T, (.16 * j) / .7)], -1), T * .6 + (1 - np.abs(S)) * .3), g.random()))
put('tuft', *ps)
sp_ = curve([(0, 0, 0), (.02, .35, .01), (-.01, .72, 0), (.05, .97, .02), (.11, 1.0, .04)], 16); st = sweep(circle(.012, 5), sp_); st.U = np.column_stack([np.zeros(len(st.V)), np.clip(st.V[:, 1], 0, 1)]); hd = lathe([(0, -.10), (.020, -.085), (.042, -.03), (.046, .02), (.030, .07), (.010, .095), (0, .13)], 10, .004).moved((.115, 1.0, .042), look((.8, -.35, .3))); hd.U = np.ones((len(hd.V), 2)); hd.W = np.ones(len(hd.V), np.float32); put('spore', (st, .3), (hd, .7))

cb = crumple(ball(1, 7, 5, .010, .0065, .009), .003, 90, 4); put('crumb', (cb, .5))

# ---------------------------------------------------------------- 2 swimmer: a slip of clear body, two veils, three trailing threads. Swims along +z
nb, nw = 26, 9; u = np.linspace(0, 1, nb); prof = .085 * np.sin(np.clip(u * .96 + .03, 0, 1) ** .62 * math.pi) ** .9 * (1 - u * .35); a = np.linspace(0, tau, 12, endpoint=False); P = np.stack([np.column_stack([np.cos(a) * r, np.sin(a) * r * .72 + .01 * math.sin(s * 5), np.full(12, .5 - s)]) for s, r in zip(u, prof)]); body = toward(grid(P, False, True, U=np.stack([np.zeros((nb, 12)), np.repeat(u[:, None], 12, 1)], -1).reshape(-1, 2), W=np.repeat(np.exp(-((u - .30) / .13) ** 2)[:, None], 12, 1)), (0, 0, 0)); ps = [(Piece(body.V, body.T[:, ::-1], -body.N, body.W, body.U), .5)]
for side in (-1, 1):
    v = np.linspace(0, 1, nw); Uu, Vv = np.meshgrid(u, v, indexing='ij'); reach = .62 * np.sin(np.clip(Uu * 1.04, 0, 1) ** .8 * math.pi).clip(0) ** .75 * (1 + .30 * np.sin(Uu * 3.0)); x = side * (np.interp(Uu, u, prof) * .7 + Vv * reach); z = .5 - Uu - Vv ** 1.6 * reach * .55; y = .02 * np.sin(Uu * 21 + Vv * 3) * Vv; ps.append((sheet(np.stack([x, y, z], -1), np.stack([Vv, Uu], -1), np.clip(np.abs(np.sin(Uu * 30 + Vv * 2.2)) ** 8 * .7 + (Vv > .9) * .8, 0, 1), flip=side > 0), .2 + side * .1))
for k, (x0, ln) in enumerate(((-.05, .85), (0, 1.15), (.05, .8))): t = np.linspace(0, 1, 24); w = .010 * (1 - t * .8); ps.append((sheet(np.stack([np.stack([x0 * (1 + t * 1.6) - w, t * 0, -.46 - t * ln], -1), np.stack([x0 * (1 + t * 1.6) + w, t * 0, -.46 - t * ln], -1)], 1), np.stack([np.zeros((24, 2)), np.repeat((1 + t * ln)[:, None], 2, 1)], -1), np.ones((24, 2)) * .6), .1 * k))
put('swimmer', *ps)
put('globe', (lathe([(math.sin(t), -math.cos(t)) for t in np.linspace(0, math.pi, 40)], 64, 0), .5))
m.part('cradle', (0, 0, 0)); m.add(loop_lathe([(1.02, -.03), (1.10, -.03), (1.12, 0), (1.10, .03), (1.02, .03)], 80, .010), 'brass', (0, -.50, 0), scale=(.88, 1, .88))
for i in range(3): a = i / 3 * tau + .5; d = np.array([math.cos(a), 0, math.sin(a)]); m.add(tube([d * 1.22 + Y * -2.2, d * 1.30 + Y * -1.2, d * 1.18 + Y * -.45, d * 1.06 + Y * .12], .035, 12, .5), 'steel'); m.add(tube([d * 1.06 + Y * .12, d * .99 + Y * .20], .022, 10, 0), 'brass'); m.add(ball(.040, 12, 8), 'brass', d * .985 + Y * .21); m.add(lathe([(0, -.06), (.07, -.06), (.07, .06), (0, .06)], 16, .01), 'gun', d * 1.24 + Y * -.62, R=look(d))
m.body()

# ---------------------------------------------------------------- 3 seed: a boat-shaped scale with a clear keel and a warm tip. Stands along +y, hinge at the origin
t = np.linspace(0, 1, 12); s = np.linspace(-1, 1, 7); T, S = np.meshgrid(t, s, indexing='ij'); w = .30 * np.sin(np.clip(T * .93 + .05, 0, 1) ** .72 * math.pi) ** .8; x = S * w; z = -.30 * (1 - S ** 2) * np.sin(T * math.pi).clip(0) ** .8 * .55 - .22 * T ** 2.2; y = T * (1 - .06 * S ** 2); vein = np.clip(1 - np.abs(S) * 3, 0, 1) * .7 + np.clip((np.abs(S) - .82) * 6, 0, 1) * .6; ps = [(sheet(np.stack([x, y, z], -1), np.stack([T, np.zeros_like(T)], -1), vein), .4), (sheet(np.stack([x * 1.03, y, z - .075 * (1 - S ** 2) * np.sin(T * math.pi * .95) - .012], -1), np.stack([T, np.ones_like(T)], -1), vein, flip=True), .6)]
f = np.linspace(0, 1, 5); T2, F2 = np.meshgrid(t, f, indexing='ij'); ps.append((sheet(np.stack([np.zeros_like(T2), T2 * 1.05, -.165 * np.sin(T2 * math.pi).clip(0) ** .8 - .22 * T2 ** 2.2 - .08 - F2 * .26 * np.sin(np.clip(T2 * 1.05, 0, 1) * math.pi).clip(0) ** 1.2], -1), np.stack([T2, np.full_like(T2, 2.0)], -1), F2 * .8), .5)); put('seed', *ps)
sp_ = curve([(0, 0, 0), (.02, .30, .03), (-.02, .66, .02), (0, 1, 0)], 20); k = len(sp_); d_, n_, s_ = frames(sp_); tt = np.linspace(0, 1, k); rr = .055 - .018 * tt + .05 * np.exp(-(1 - tt) * 16) + .03 * np.exp(-tt * 14); a = np.linspace(0, tau, 10, endpoint=False); P = np.stack([sp_[i] + rr[i] * (np.cos(a)[:, None] * n_[i] + np.sin(a)[:, None] * s_[i]) for i in range(k)]); q = grid(P, False, True, U=np.stack([np.zeros((k, 10)), np.repeat(tt[:, None], 10, 1)], -1).reshape(-1, 2)); q = q if ((q.V - np.repeat(sp_, 10, 0)) * q.N).sum() > 0 else Piece(q.V, q.T[:, ::-1], -q.N, q.W, q.U); put('stem', (q, .5))

# ---------------------------------------------------------------- 4 vine leaf: three soft lobes, cupped, on a short stalk. Along +y, hinge at the origin
r_ = np.linspace(0, 1, 9); a = np.linspace(-math.pi, math.pi, 37); R_, A_ = np.meshgrid(r_, a, indexing='ij'); lob = (.42 + .16 * np.cos(A_ * 3) + .10 * np.cos(A_) + .05 * np.cos(A_ * 9)) * (1 - .55 * np.exp(-((np.abs(A_) - math.pi) / .32) ** 2)); x = np.sin(A_) * lob * R_; y = .52 + np.cos(A_) * lob * R_; z = .48 * x ** 2 - .12 * R_ ** 2 * np.cos(A_ * 1.5) ** 2 + .02 * np.sin(A_ * 9) * R_; vein = np.clip(1 - np.abs(np.sin(A_ * 1.5)) * 6, 0, 1) * .8 + np.clip((R_ - .9) * 8, 0, 1) * .5; ps = [(sheet(np.stack([x, y, z], -1), np.stack([np.clip(y, 0, 1), np.zeros_like(x)], -1), vein), .5)]; sk = tube([(0, 0, 0), (0, .10, .03), (0, .24, .01)], .018, 6, .05); sk.U = np.column_stack([np.clip(sk.V[:, 1], 0, 1), np.zeros(len(sk.V))]); ps.append((sk, .5)); put('leaf', *ps)

# ---------------------------------------------------------------- 5 bloom: cut-crystal sepals, soft petals inside them, a crown of lit threads
def flat(q, inside):
    """Give every face its own flat shading, turned away from a middle line."""
    F = q.V[q.T].reshape(-1, 3); n = np.repeat(np.cross(q.V[q.T[:, 1]] - q.V[q.T[:, 0]], q.V[q.T[:, 2]] - q.V[q.T[:, 0]]), 3, 0); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; c = np.repeat(F.reshape(-1, 3, 3).mean(1), 3, 0); o = np.where((n * (c - inside(c))).sum(1) < 0, -1., 1.); T_ = np.arange(len(F)).reshape(-1, 3); fl = o[::3] < 0; T_[fl] = T_[fl][:, ::-1]; return Piece(F, T_, n * o[:, None], np.zeros(len(F)), np.column_stack([F[:, 1], np.zeros(len(F))]))
for i, (h, r, k, tw, top) in enumerate(((1.0, .13, 6, .10, .80), (.8, .16, 5, .16, .72), (.6, .12, 7, .08, .78))):
    L_ = [np.column_stack([np.cos(np.linspace(0, tau, k, endpoint=False) + j * tw) * rr * .86, np.full(k, y), np.sin(np.linspace(0, tau, k, endpoint=False) + j * tw) * rr]) for j, (rr, y) in enumerate([(r * .72, 0), (r, .10 * h), (r * 1.02, top * h * .6), (r * .92, top * h), (r * .30, h * .95), (.004, h)])]; put(f'spar_{i + 1}', (flat(rings(L_), lambda c: c * [0, 1, 0]), .3 + i * .2), mat='crystal')
pts = []
for s_ in np.linspace(0, 1, 7): w = .20 * math.sin(min(1, s_ * .9 + .08) ** .7 * math.pi) ** .75; b = .30 * s_ ** 1.6; pts.append(np.array([(-w, s_, -b + .05 * w), (-w * .35, s_, -b - .10 * w - .035), (w * .35, s_, -b - .10 * w - .035), (w, s_, -b + .05 * w), (w * .30, s_, -b + .02 * w), (-w * .30, s_, -b + .02 * w)]))
put('sepal', (flat(rings(pts), lambda c: np.column_stack([np.zeros(len(c)), c[:, 1], -.30 * c[:, 1] ** 1.6 - .015])), .5), mat='crystal')
t = np.linspace(0, 1, 16); s = np.linspace(-1, 1, 11); T, S = np.meshgrid(t, s, indexing='ij'); w = .27 * np.sin(np.clip(T * .90 + .04, 0, 1) ** .85 * math.pi) ** .62; x = S * w * (1 + .06 * np.sin(T * 24) * np.abs(S) ** 3); y = T * (1 - .10 * np.abs(S) ** 2.4 * T); z = .20 * S ** 2 * w / .27 * (1 - T * .3) - .42 * T ** 2.4 + .035 * np.sin(S * 7 + T * 9) * T * np.abs(S); vein = np.clip(np.abs(np.sin(S * 8.5 * (1 - T * .25))) ** 14, 0, 1) * .8 * (1 - T * .5) + np.clip((np.abs(S) - .86) * 7, 0, 1) * .4; put('petal', (sheet(np.stack([x, y, z], -1), np.stack([T, np.abs(S)], -1), vein), .5))
sp_ = curve([(0, 0, 0), (.0, .4, -.02), (0, .8, -.09), (0, 1.0, -.17)], 14); st = sweep(circle(.010, 5), sp_); st.U = np.column_stack([np.zeros(len(st.V)), np.clip(st.V[:, 1], 0, 1)]); hd = lathe([(0, -.045), (.022, -.03), (.030, 0), (.022, .032), (0, .05)], 9, .004).moved((0, 1.01, -.175), look((0, .7, -.6))); hd.U = np.ones((len(hd.V), 2)); hd.W = np.ones(len(hd.V), np.float32); put('stamen', (st, .3), (hd, .7))
m.save(bake=False)

"""73.9 - 83.8  It started with thinking machines. At least, we thought they were thinking. / They never thought.
A head taller than a house gathers out of smoke. It is open at the side and there are only wheels in it. Small people stand and point."""
from shapes import *; from puppets import *
import lantern as LA
B, H = human({'macrodetails/caucasian-male-young': 1, 'macrodetails/universal-male-young-averagemuscle-minweight': .3, 'expression/units/caucasian/eye-left-closure': 1, 'expression/units/caucasian/eye-right-closure': 1})
OUT = (-.36, .64, .66, .62)      # the opening: z, y, radii
def bust():
    """The free head made longer and sharper, on a long thin neck. Units: ten to the metre, looking along +z."""
    W = (H.V - [0, 1.655, .045]) * 10; b = lambda v, c, s: np.exp(-((v - c) / s) ** 2); x, y, z = W.T.copy(); face = np.clip((z - .55) / .4, 0, 1); mid = b(x, 0, .20)
    ridge = np.where((y < .44) & (y > -.16), np.clip((.44 - y) / .46, 0, 1) * np.clip((y + .16) / .10, 0, 1), 0); z = z + .34 * ridge * mid * face - .07 * b(y, -.30, .10) * b(x, 0, .3) * face + .20 * b(y, -.68, .13) * b(x, 0, .30) * face + .06 * b(y, .58, .09) * b(x, 0, .5) * face - .05 * b(y, .95, .25) * face; y = y - .10 * b(y, -.74, .12) * b(x, 0, .35) * face - .05 * ridge * mid * face
    k = 1 - .34 * np.clip((-.95 - y) / .5, 0, 1); z = -.16 + (z + .16) * k; x = x * k * .92; y = np.where(y > -.2, -.2 + (y + .2) * 1.10, y); y = np.where(y < -1.0, -1.0 + (y + 1.0) * 1.7, y); return np.stack([x, y, z], 1)
WHEELS = [(0, .66, -.38, .42, 26, 5), (-.10, 1.12, -.72, .22, 14, 4), (.10, .20, -.74, .26, 16, 5), (-.10, .28, .10, .22, 14, 4), (.08, 1.12, .05, .21, 12, 3), (.12, .66, -.92, .24, 16, 4), (.22, .92, .30, .16, 10, 3), (.20, .52, -.10, .17, 11, 3)]
def head_grains(m=1500000):
    F = B.GROUP['body']; F = F[(H.V[F].mean(1)[:, 1] > 1.40) & (np.abs(H.V[F].mean(1)[:, 0]) < .16)]; W = bust(); s = mesh(W, F, m, .010, a=srgb(.55, .42, .30), r=.0068, phong=.8); o = np.hypot((s.p[:, 2] - OUT[0]) / OUT[2], (s.p[:, 1] - OUT[1]) / OUT[3]) + .05 * noise3(s.p[:, 1:], 4.5, 4); s = s.pick((o > 1) | ((np.abs(s.p[:, 0]) < .10) & (s.p[:, 1] > .4)))
    # small holes, as in cut card: along the jaw, over the brow, down the neck
    P = [(np.array([.62, -.18]) * (1 - k) + np.array([-.02, .05]) * k) for k in np.linspace(0, 1, 9)] + [(.80 - .055 * i, .80 + .036 * i) for i in range(9)] + [(-.32 + .10 * (i % 3), -1.0 - .13 * i) for i in range(12)]
    for z, y in P: s = s.pick(np.abs(s.p[:, 2] - z) / .021 + np.abs(s.p[:, 1] - y) / .034 > 1)
    return s
def clock(k=1.):
    G = []
    for j, (gx, gy, gz, r, te, sp) in enumerate(WHEELS): q = gear(r, te, .05, int(170000 * k * r / .4), sp, a=srgb(.60, .45, .30), r=.0052, jit=.004).move(ROT('y', -90)); q.x = {'w': np.full(len(q), j, np.int32)}; G.append(q)
    return join(*G)
C_ = np.array([w[:3] for w in WHEELS], F32); SPD = np.array([(1 if j % 2 else -1) * .34 / w[3] for j, w in enumerate(WHEELS)])
def turned(g, t, e=1., spin=1.):
    w = g.x['w']; a = SPD * (t - 74) * spin; e = np.broadcast_to(e, (len(WHEELS),)); a = a - (1 - e) * 4; c, n = np.cos(a), np.sin(a); R = np.zeros((len(a), 3, 3), F32); R[:, 0, 0] = 1; R[:, 1, 1] = R[:, 2, 2] = c; R[:, 1, 2] = -n; R[:, 2, 1] = n; return np.einsum('ijk,ik->ij', R[w], g.p) * e[w, None].astype(F32) + C_[w], np.einsum('ijk,ik->ij', R[w], g.n), g.r * e[w].astype(F32)
SOFT = lambda **k: Light(**{**dict(key=(.9, .30, .15), kc=np.array([.9, .56, .28]) * .35, rim=(-.5, .6, .5), rc=np.array([.040, .025, .013]), up=(.004, .003, .002), down=(.002, .0014, .001), reach=.10, ao=2.0, rough=.4, spark=.6, gloss=.05), **k})
FLOOR = -2.02
def folk():
    """The people who stand below. Each: puppet, scale, z along the picture, depth, looks right (1) or left (-1), a seed for the way it moves."""
    M, T, W = Puppet(man_parts(), 26000), Puppet(man_parts(1), 26000), Puppet(woman_parts(), 30000); return [(M, .56, 1.62, -1.5, -1, 1), (W, .53, 1.98, -1.62, -1, 2), (T, .58, 2.65, -1.4, -1, 3), (W, .33, 2.24, -1.66, -1, 4), (M, .55, 3.30, -1.5, -1, 5), (T, .57, -1.62, -1.5, 1, 6), (W, .53, -2.05, -1.55, 1, 7), (M, .33, -2.36, -1.6, 1, 8), (M, .57, -3.05, -1.5, 1, 9), (W, .52, -3.75, -1.5, 1, 10), (T, .56, 4.15, -1.5, -1, 11), (W, .53, 1.02, -1.6, -1, 12), (M, .54, -.98, -1.6, 1, 13)]
def stand(P, sc, z, x, way, sd, t, floor=FLOOR, up=1.):
    """Someone who looks up and points, never quite still."""
    a = np.sin(t * .9 + sd * 2.1); lift = up * (.5 + .5 * np.sin(sd * 5.3)) ; q = P.pose(legF=(.10 + .02 * a, .04), legB=(-.12, .05), armF=(.25 + 1.75 * lift + .10 * a, .35 + .2 * np.sin(sd)), armB=(.10 + .9 * lift * (sd % 3 == 0) - .05 * a, .4), lean=-.06 * up + .02 * a, head=-.30 * up - .05 * a); q = q * [way, 1, 1]; return flat(q.astype(F32), P.rr, sc, (x, floor + float(hill(z, 0)) - .012, z), -90)
def hill(z, k): return .05 * np.sin(z * .9 + k * 2) + .035 * np.sin(z * 2.3 + k) + .012 * np.sin(z * 7.1 + k * 3)
def ridge(x, y, k, m=240000, wide=9.): r = np.random.default_rng(9 + k); z = r.uniform(-wide, wide, m); d = r.random(m) * 1.9; return Sand(np.stack([np.full(m, x) + r.normal(size=m) * .01, y + hill(z, k) - d, z], 1), np.tile([-1., 0, 0], (m, 1)), a=(.02, .015, .01), r=np.sqrt(6 * 2 * wide * 1.9 / np.pi / m))
FLOOR = -2.02
class Head:
    t0, t1 = 73.9, 84.0
    def __init__(s, k=1.):
        s.a = head_grains(int(1500000 * k)); s.g = clock(k); s.fl = join(*[ground(lambda x, k=k, y=y: y + hill(x, k), -w, w, 0, 1.9, 130000, yaw=-90, seed=6 + k).move(None, (d, 0, 0)) for k, (d, y, w) in enumerate(((-1.45, FLOOR, 7), (3.4, FLOOR - .78, 9), (7.5, FLOOR - 1.30, 12)))]); s.pp = folk(); q = s.a.p; m = len(q); h = np.clip((q[:, 1] + 2.4) / 4.1, 0, 1); u = RG.random((5, m)).astype(F32); s.u = u; s.ts = (74.0 + 2.2 * h ** .85 + .45 * u[0] ** 2 + .12 * noise3(q, 1.5, 7)).astype(F32); s.td = (82.05 + 1.0 * np.clip((1.75 - q[:, 2]) / 2.6, 0, 1) + .16 * noise3(q, 2.2, 8) + .25 * u[1]).astype(F32); s.ph = np.arctan2(q[:, 2], q[:, 0]).astype(F32); s.ro = np.hypot(q[:, 0], q[:, 2]).astype(F32)
        s.at = Path((73.9, (-8.6, -1.45, 2.2)), (76.4, (-10.6, -.95, 1.5)), (79.0, (-11.4, -.45, .6)), (81.2, (-8.6, .20, -.1)), (82.8, (-4.4, .62, -.35)), (84.2, (-2.4, .66, -.38))); s.to = Path((73.9, (0, -.85, .5)), (76.4, (0, -.30, .30)), (79.0, (0, -.14, .22)), (81.2, (0, .20, -.05)), (82.8, (0, .62, -.34)), (84.2, (0, .66, -.38)))
        s.lamp = None
    def place(s, t):
        q = s.a.p; u = np.clip((t - s.ts) / 1.3, 0, 1); e = 1 - (1 - u) ** 3; k = 1 - e; ph = s.ph - k * (2.2 + 1.6 * s.u[2]); ro = s.ro * (1 + .3 * k) + k * (.4 + 1.7 * s.u[3]); p = np.stack([ro * np.cos(ph), q[:, 1] - k * (.8 + 1.2 * s.u[4]), ro * np.sin(ph)], 1).astype(F32); r = s.a.r * (u > 0) * (1 - .55 * k)
        if t > 82: b = np.clip((t - s.td) / 1.35, 0, 1); p += (np.array([-.05, .16, -1.], F32) * (3.4 * b[:, None] ** 2 * (.7 + .6 * s.u[2:3].T))).astype(F32); r = r * np.where(b > 0, (1 - b) ** .8 * .8, 1); swirl(p, .85 * b ** 1.3, 1.1, t * .9)
        swirl(p, .36 * k * (u > 0), 1.3, t * .8); return p, r.astype(F32), k.astype(F32)
    def cam(s, t): return Cam(s.at(t), s.to(t), 27, stop=.018, focus=np.linalg.norm(s.at(t) - s.to(t)) - .2)
    def layers(s, t, W, H, S):
        p, r, lo = s.place(t); p1 = s.place(t + SHUT)[0]; e = ss(0, 1, (t - 75.7 - .14 * np.arange(len(WHEELS))) / 1.0); e = e * (1 + .2 * np.sin(np.pi * e)); spin = 1.; q, n, qr = turned(s.g, t, e, spin); q1 = turned(s.g, t + SHUT, e, spin)[0]
        if t > 83.1: b = np.clip((t - 83.1 - .5 * s.g.u) / .6, 0, 1).astype(F32); w = s.g.x['w']; q = q + (q - C_[w]) * b[:, None] * 2.; q1 = q1 + (q1 - C_[w]) * b[:, None] * 2.; qr = qr * (1 - b)
        up = float(ss(77.0, 78.6, t)); P = [stand(*f, t, up=up) for f in s.pp]; P1 = [stand(*f, t + SHUT, up=up) for f in s.pp]; a = join(Sand(p, s.a.n, s.a.a, r, s.a.u), Sand(q, n, s.g.a, qr, s.g.u), *P, s.fl); p1 = np.concatenate([p1, q1] + [x.p for x in P1] + [s.fl.p]).astype(F32); lo = np.concatenate([lo, np.zeros(len(a) - len(lo), F32)])
        return draw(a, s.cam(t), s.cam(t + SHUT), p1, SOFT(), W, H, S, (np.array([-2.2, -2.4, -2.2]), np.array([2.2, 1.9, 2.2])), t, loose=lo, res=1536, cells=110)
if __name__ == '__main__':
    from shots import lit; lit(Head(), sys.argv[1:], 'n1', lambda t: dict(lamp=(.56, .38), size=.74, power=.80, near=8.0, thick=16))

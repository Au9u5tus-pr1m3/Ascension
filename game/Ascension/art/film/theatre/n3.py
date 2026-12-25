"""90.4 - 94.8  And still, it was never enough. A tower that goes on for ever, every window lit."""
import sys; from s3 import *; from n1 import SOFT; from puppets import *
def rot3z(a): c, s = np.cos(a), np.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
class Tower(Babel):
    def __init__(s, k=1.):
        super().__init__(k * .62); s.s.r *= 1.75; s.s.a = s.s.a * .45; e = s.s.e.max(1, keepdims=True) > .01; q = s.s.p; bay = np.floor(np.arctan2(q[:, 2], q[:, 0]) * BAY / 6.2832); s.s.e = (e * np.array([.95, .56, .235]) * (.35 + 1.1 * hash01(bay, np.floor(s.l), 3))[:, None] * (.85 + .3 * s.s.u[:, None])).astype(F32); s.e0 = s.s.e.copy(); s.st.a[:] = .02
        # who carries it up: small people with sacks on the way that winds round the tower
        s.w = Puppet(man_parts(), 5000); s.w1 = Puppet(man_parts(1), 5000); c = Card((-.14, -.10), (.14, .16)); c.add([(-.09, -.05), (.07, -.06), (.10, .02), (.05, .08), (.02, .10), (.0, .14), (-.03, .10), (-.09, .06)]); s.sack, s.sr, _ = c.grains(1500)
        s.top = Path((90.2, 6.0), (91.4, 9.4), (93.2, 15.2), (94.6, 19)); s.at = Path((90.3, (-6.6, .7, 8.6)), (91.6, (-8.6, 2.2, 8.4)), (93.0, (-9.2, 5.8, 7.0)), (94.3, (-8.6, 9.6, 5.8)), (95.2, (-7.4, 11.6, 5.0))); s.to = Path((90.3, (.3, 2.3, 0)), (91.6, (.1, 3.9, 0)), (93.0, (0, 7.2, 0)), (94.3, (0, 10.8, 0)), (95.2, (0, 12.2, 0)))
    @staticmethod
    def bend(p): h = p[:, 1].copy(); p[:, 0] += .42 * np.sin(h * .34) * np.clip(h / 3, 0, 1); p[:, 2] += .30 * np.sin(h * .23 + 1.2) * np.clip(h / 3, 0, 1); return p
    def place(s, t):
        """Whole pieces of wall slide up out of the wall below, one after the other; at the end everything runs down again."""
        if not hasattr(s, 'pc'): q = s.s.p; b = np.floor(s.th * BAY / 6.28318); lv = np.floor(s.l); s.pc = (1.5 * hash01(b, lv, 7) + .5 * hash01(np.floor(b / 3), lv, 5) - .4).astype(F32)
        d = (s.top(t) - s.l - s.pc) / .75; e = np.clip(d, 0, 1).astype(F32); e = 1 - (1 - e) ** 3 + .10 * np.sin(np.pi * e); k = 1 - e; p = s.s.p.copy(); p[:, 1] -= k * TH * 1.5; f = 1 - .05 * k; p[:, 0] *= f; p[:, 2] *= f; r = s.s.r * (d > 0); lo = np.clip(k * .6, 0, 1).astype(F32)
        if t > 93.5: b = np.clip((t - 93.50 - .40 * s.u[1] - .55 * np.clip(1 - s.l / 19, 0, 1) - .22 * hash01(np.floor(s.th * BAY / 6.28318), np.floor(s.l))) / 1.15, 0, 1).astype(F32); p[:, 1] -= 7.5 * b * b; q = 1 + .22 * b * (s.u[2] - .3); p[:, 0] *= q; p[:, 2] *= q; lo = np.maximum(lo, np.minimum(b * 4, 1)).astype(F32); swirl(p, .42 * b, .9, t); r = r * (1 - b) ** .45
        return p.astype(F32), r.astype(F32), lo
    def cranes(s, t):
        """Three wooden cranes ride up on the edge and swing."""
        if not hasattr(s, 'cr'):
            c = Card((-.75, -.35), (1.35, 1.45), 420); c.limb([(0, -.30), (0, 1.25)], [.040, .026]).limb([(-.55, .78), (1.20, 1.16)], [.030, .018]).limb([(0, 1.25), (1.16, 1.15)], [.009, .009]).limb([(0, 1.25), (-.52, .79)], [.009, .009]).limb([(0, .45), (.42, .98)], [.018, .016]).add([(-.62, .70), (-.44, .74), (-.45, .88), (-.61, .85)], False)
            for i in range(7): x = .1 + i * .15; c.limb([(x, .92 + .034 * i), (x + .075, 1.02 + .02 * i)], [.007, .007])
            s.cr = c.grains(16000); c = Card((-.12, -.9), (.12, .05), 700); c.limb([(0, .02), (0, -.66)], [.006, .006]).add([(-.075, -.66), (.075, -.66), (.075, -.80), (-.075, -.80)], False).limb([(0, -.58), (-.07, -.66)], [.005, .005]).limb([(0, -.58), (.07, -.66)], [.005, .005]); s.lo_ = c.grains(5000)
        P, R = [], []; gone = float(ss(93.5, 93.75, t)); l = s.top(t) - .9
        for i, (a, sw) in enumerate(((2.65, .0), (4.05, 2.1), (.55, 4.2), (5.4, 1.1))):
            rr = rad(l) - .12; at = np.array([rr * np.cos(a), l * TH - 6 * gone ** 2, rr * np.sin(a)]); yaw = 60 * np.sin(t * 1.35 + sw) + 50 * i + 20; M = ROTY(yaw); p, r, _ = s.cr; q = np.concatenate([p, np.zeros((len(p), 1))], 1) * 1.05; P.append(q @ M.T + at); R.append(np.full(len(q), r * 1.05 * 1.5)); p, r, _ = s.lo_; up = .5 + .5 * np.sin(t * 2.4 + sw); q = np.concatenate([p * [1, .45 + .55 * up], np.zeros((len(p), 1))], 1) @ rot3z(.10 * np.sin(t * 3 + sw)).T + [1.10, 1.13, 0]; P.append(q * 1.05 @ M.T + at); R.append(np.full(len(q), r * 1.6))
        return s.bend(np.concatenate(P)).astype(F32), np.concatenate(R).astype(F32) * (1 - gone)
    def porters(s, t):
        P, R = [], []
        for i in range(74):
            l = .3 + i * .235 + (t - 90) * .10
            if l > s.top(t) - .8: continue
            a = l * 2 * np.pi; r = rad(l) + .03; at = np.array([r * np.cos(a), l * TH + .02, r * np.sin(a)]); q = (s.w if i % 3 else s.w1).pose(**walk(t * 5 + i * 1.7, .9, .22)); b = np.concatenate([s.sack + [-.13, .86], np.zeros((len(s.sack), 1))], 1); q = np.concatenate([q, b]) * .43; ya = np.degrees(-a) - 90; P.append((q @ ROTY(ya).T + at).astype(F32)); R.append(np.concatenate([(s.w if i % 3 else s.w1).rr, np.full(len(b), s.sr)]) * .43)
        return s.bend(np.concatenate(P)), np.concatenate(R)
    def layers(s, t, W, H, S):
        p, r, lo = s.place(t); p1, _, _ = s.place(t + SHUT); s.bend(p); s.bend(p1); s.s.e = s.e0 * np.clip(1 - lo * 5, 0, 1)[:, None] * float(1 - ss(93.45, 93.9, t)); w, wr = s.porters(t); w1, _ = s.porters(t + SHUT); w1 = w1 if len(w1) == len(w) else w; k, kr = s.cranes(t); k1, _ = s.cranes(t + SHUT); fall = 6 * float(np.clip((t - 93.7) / 1., 0, 1)) ** 2; w[:, 1] -= fall; w1[:, 1] -= fall; w = np.concatenate([w, k]); w1 = np.concatenate([w1, k1]); pp = Sand(w, np.tile([0, 0, 1.], (len(w), 1)), a=(.02, .015, .01), r=np.concatenate([wr, kr])); s.gr.a[:] = .012; a = join(Sand(p, s.s.n, s.s.a, r, s.s.u, s.s.e), s.gr, pp); C = lambda x: Cam(s.at(x), s.to(x), 22, stop=.012, focus=7.4); hi = max(4., s.top(t) * TH + 1.5)
        return draw(a, C(t), C(t + SHUT), np.concatenate([p1, s.gr.p, w1]).astype(F32), SOFT(key=(.75, .3, -.6), reach=.16, ao=1.7), W, H, S, (s.box[0], np.array([4, hi, 4])), t, loose=np.concatenate([lo, np.zeros(len(a) - len(lo), F32)]), res=1024, cells=110)
if __name__ == '__main__':
    from shots import lit; lit(Tower(), sys.argv[1:], 'n3', lambda t: dict(lamp=(.62, .30), size=.74, power=.80, near=5.5, thick=17))

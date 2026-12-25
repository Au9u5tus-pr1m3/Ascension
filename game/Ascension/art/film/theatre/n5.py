"""99.4 - 107.2  So we found a way in. A way to join them. To think as fast as they could find.
Threads come down out of the smoke. One takes hold, and lifts. Then all of them."""
import sys; from n1 import *; from puppets import *
class Threads:
    t0, t1 = 99.35, 107.4
    def __init__(s, k=1.):
        g = np.random.default_rng(12); s.men = [Puppet(man_parts(i), int(52000 * k)) for i in (0, 1)] + [Puppet(woman_parts(), int(60000 * k))]; s.sm = [Puppet(man_parts(i), 3600) for i in (0, 1)] + [Puppet(woman_parts(), 4200)]
        a = head_grains(int(900000 * k)); c = clock(k * .8); s.hp, s.hr, s.hn = a.p, a.r * 1.35, len(a); s.cl = c; s.R = ROTY(-90.); s.H = np.array([3.05, 2.55, -4.2]); s.sc = 1.18; s.eye = s.R @ (np.array([0, .66, -.38]) * s.sc) + s.H
        # the people: x where they stand at 100.0, when the thread takes them
        s.p = [dict(k=[0, 2, 1, 2, 0, 1, 2, 0, 1, 2, 0][i], x=.10 - .56 * i, t=[101.35, 102.55, 103.05, 103.45, 103.8, 104.1, 104.35, 104.6, 104.8, 105.0, 105.2][i], sc=[.92, .86, .95, .84, .90, .94, .88, .91, .95, .86, .90][i], sd=i * 1.7) for i in range(11)]
        n = 150; s.far = [dict(k=int(g.integers(0, 3)), x=g.uniform(-6.5, 3.0), z=g.uniform(-7.5, -1.2), t=103.6 + 2.6 * g.random() ** .8, sc=g.uniform(.72, .95), sd=g.uniform(0, 9)) for _ in range(n)]; m = int(3600 * k); s.tm = m; s.ts = np.sort(g.random(m)); s.tn = g.normal(size=(2, m)); s.fm = 420
        s.fl = ground(lambda x: .03 * np.sin(x * 1.3) + .012 * np.sin(x * 4.1), -9, 9, .04, 1.5, 160000, seed=3); s.fl2 = ground(lambda x: .10 * np.sin(x * .7 + 1) + .02 * np.sin(x * 3.1) - .30, -14, 14, -4.6, 2.2, 120000, seed=4)
        s.at = Path((99.3, (-1.10, .72, 3.0)), (101.4, (-.62, .86, 3.5)), (103.0, (-.50, 1.15, 5.0)), (105.0, (.10, 1.75, 7.6)), (107.4, (.45, 2.15, 8.8))); s.to = Path((99.3, (-.55, .74, 0)), (101.4, (-.18, .86, 0)), (103.0, (-.05, 1.12, 0)), (105.0, (.40, 1.62, -.8)), (107.4, (.70, 1.95, -1.4)))
    def ground(s, x): return .03 * np.sin(x * 1.3) + .012 * np.sin(x * 4.1)
    def person(s, q, t, near=True):
        """Walks, stops, is taken by the thread, hangs, and is drawn up into the head. Gives place, size, limpness, how far gone."""
        P = (s.men if near else s.sm)[q['k']]; w = np.clip(t, 99, q['t'] - .75); x = q['x'] + (w - 100) * .235; z = q.get('z', 0.); stop = ss(q['t'] - .95, q['t'] - .55, t); u = np.maximum(t - q['t'], 0); lift = .035 * ss(0, .3, u) + .10 * u ** 1.6 + .16 * np.maximum(u - 1.2, 0) ** 2.1; to = s.eye - np.array([x, 0, z]); f = np.clip(lift / 5.2, 0, 1); limp = ss(.0, .55, u); y = s.ground(x) if near else -.30 + .10 * np.sin(x * .7 + 1) - .02
        W = walk(w * 4.4 * (1 if near else 1.1) + q['sd'], .72, .06); A = dict(legF=(.05, .10), legB=(-.06, .12), armF=(.10, .10), armB=(-.06, .08), lean=.05, head=.50, up=0.); g = np.sin(t * 1.7 + q['sd']) * .08 * limp; look = stop * (1 - limp)
        def mx(a, b, k): return tuple(np.array(a) * (1 - k) + np.array(b) * k)
        St = dict(legF=(.08, .04), legB=(-.10, .05), armF=(.10 + 1.55 * look, .3 + .35 * look), armB=(.02, .3), lean=-.05, head=-.32, up=-.004); K = {n: (mx(W[n], St[n], stop) if isinstance(W[n], tuple) else W[n] * (1 - stop) + St[n] * stop) for n in W}; K = {n: (mx(K[n], A[n], limp) if isinstance(K[n], tuple) else K[n] * (1 - limp) + A[n] * limp) for n in K}; K['legF'] = (K['legF'][0] + g, K['legF'][1]); K['legB'] = (K['legB'][0] + g * .7, K['legB'][1]); K['armF'] = (K['armF'][0] + g, K['armF'][1]); p = P.pose(**K); a = rot2(g * .5); top = np.array([.0, 1.03]); p[:, :2] = (p[:, :2] - top) @ a.T + top; sc = q['sc'] * (1 - .55 * f); at = np.array([x, y, z]) + to * f * np.array([1, 1, 1]) + [0, lift * .12, 0]; gone = ss(.80, .98, f); return p * sc + at, P.rr * sc * (1 - gone), at + np.array([0, 1.035 * sc, 0]), u, f
    def thread(s, a, b, born, u, t, fast, m, sd):
        """From the head down to a crown. born: how much of it is there. Light runs up it once it holds."""
        q = s.ts[:: max(1, s.tm // m)][:m] * born; n = s.tn[:, :len(q)]; sag = np.array([0, -.22, 0]) * np.linalg.norm(b - a) * .12; w = .05 * np.sin(q * 9 + t * 1.3 + sd) * np.sin(np.pi * q) * (1 - .8 * min(u * 2, 1)); p = a + (b - a) * q[:, None] + 4 * sag * (q * (1 - q))[:, None] + np.stack([w, np.zeros(len(q)), w * .4], 1) + np.stack([n[0], np.zeros(len(q)), n[1]], 1) * .0016; e = np.full(len(q), .55) + 2.6 * np.exp(-((born - q) / .02) ** 2) * (u <= 0)
        if u > 0:
            for i in range(3): c = 1 - ((t * fast + sd + i / 3.) % 1); e += 5.5 * np.exp(-((q - c) / .018) ** 2)
        return p, e
    def scene(s, t):
        P, R, E = [], [], []; add = lambda p, r, e=None: (P.append(np.asarray(p, F32)), R.append(np.broadcast_to(np.asarray(r, F32), (len(p),))), E.append(np.zeros((len(p), 3), F32) if e is None else np.asarray(e, F32))); W = np.array([1.0, .93, .80]); fast = .55 + 1.7 * ss(103.6, 106.4, t)
        for q in s.p + s.far:
            near = 'z' not in q; p, r, crown, u, f = s.person(q, t, near); add(p, r); b = ss(q['t'] - (1.55 if q is s.p[0] else 1.0), q['t'], t)
            if b > 0 and f < .97: tp, e = s.thread(s.eye, crown, b, u, t, fast * (1 if near else .8), s.tm if near else s.fm, q['sd']); add(tp, .0019 if near else .0036, e[:, None] * W)
            if 0 < u < .42: g = np.random.default_rng(int(q['sd'] * 10)); d = unit(g.normal(size=(900, 3))) * (g.random((900, 1)) ** 1.6) * (u * .40) ** .8 * (1 if near else .75); add(crown + d, (.0030 if near else .0036) * (1 - u / .42) ** .7, np.full((900, 1), 2.6 * (1 - u / .42)) * W)
        spin = 1 + 2.5 * ss(103.5, 106.5, t); tt = 74 + (t - 99) + 4 * np.maximum(t - 103.5, 0) ** 1.5; q, n, qr = turned(s.cl, tt); h = np.concatenate([s.hp, q]) * s.sc @ s.R.T + s.H; add(h, np.concatenate([s.hr, qr * 1.2]) * s.sc); m = 4000; g = np.random.default_rng(2); d = unit(g.normal(size=(m, 3))) * g.random((m, 1)) ** .5 * .16; k = ss(101.4, 105.5, t); add(s.eye + d, .010, np.full((m, 1), .4 + 3.4 * k * (1 + .2 * np.sin(t * 19))) * W); return P, R, E
    def layers(s, t, W, H, S):
        P, R, E = s.scene(t); P1, _, _ = s.scene(t + SHUT); P1 = [b if len(a) == len(b) else a for a, b in zip(P, P1)] if len(P) == len(P1) else P; p, r, e = np.concatenate(P), np.concatenate(R), np.concatenate(E); p1 = np.concatenate(P1); a = join(Sand(p, np.zeros_like(p), r=r, e=e), s.fl, s.fl2); C = lambda x: Cam(s.at(x), s.to(x), 28, stop=.016, focus=np.linalg.norm(s.at(x) - s.to(x))); return ink(a, C(t), C(t + SHUT), np.concatenate([p1, s.fl.p, s.fl2.p]), W, H, S)
if __name__ == '__main__':
    from shots import lit; lit(Threads(), sys.argv[1:], 'n5', lambda t: dict(lamp=(.46, .52), size=.84, power=.74, near=4.2, thick=9))

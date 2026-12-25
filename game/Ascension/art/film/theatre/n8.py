"""116.9 - 120.4  At least, that's what we thought.
Everybody hangs from the machine and goes round with it, very slowly. Then the light in the threads goes out, they fall, the head falls after them, and the lamp dies."""
import sys; from n1 import *
OFF = 118.72
class Last:
    t0, t1 = 116.85, 120.45
    def __init__(s, k=1.):
        s.a = head_grains(int(1300000 * k)); s.g = clock(k); g = np.random.default_rng(31); s.men = [Puppet(man_parts(i), int(9000 * k)) for i in (0, 1)] + [Puppet(woman_parts(), int(11000 * k))]; q = s.a.p; m = len(q); s.u = RG.random((3, m)).astype(F32); h = np.clip((q[:, 1] + 2.4) / 4.2, 0, 1); s.td = (119.05 + .62 * (1 - h) + .12 * noise3(q, 2.4, 8) + .16 * s.u[0]).astype(F32)
        n = 78; s.p = [dict(k=int(g.integers(0, 3)), R=g.uniform(2.1, 5.2), a=g.uniform(0, 6.283), y=g.uniform(-1.35, 1.15), sc=g.uniform(.42, .56), sd=g.uniform(0, 9), off=OFF + .75 * g.random() ** 1.3) for _ in range(n)]; s.p = [q for q in s.p if not any((np.cos(q['a'] + u) < .25 and .42 < q['R'] * np.sin(q['a'] + u) * (1 - .09 * q['R'] * -np.cos(q['a'] + u)) < 2.0 and -1.35 < q['y'] < 1.0) for u in np.linspace(-.03, .40, 9))]; s.p[0].update(R=2.6, a=2.55, y=-.15, off=OFF - .06); s.tq = (np.arange(1500) + g.random(1500)) / 1500; s.fl = join(*[ground(lambda x, k=k, y=y: y + hill(x, k), -w, w, 0, 1.9, 130000, yaw=-90, seed=6 + k).move(None, (d, 0, 0)) for k, (d, y, w) in enumerate(((-1.45, FLOOR, 7), (3.4, FLOOR - .78, 9), (7.5, FLOOR - 1.30, 12)))])
        s.at = Path((116.8, (-9.8, -.35, .9)), (118.6, (-11.0, -.30, .5)), (120.5, (-12.2, -.25, .2))); s.to = Path((116.8, (0, -.05, .25)), (120.5, (0, -.05, .15)))
    def head(s, t):
        q = s.a.p; b = np.clip((t - s.td) / .85, 0, 1).astype(F32); p = q.copy(); p[:, 1] -= 3.6 * b * b * (.7 + .6 * s.u[1]); p[:, 2] += .55 * b * (s.u[2] - .5) - .25 * b; swirl(p, .30 * b, 1.6, t); r = s.a.r * (1 - .35 * b) * (p[:, 1] > FLOOR - .1); return p, r.astype(F32)
    def wheels(s, t):
        tt = 74 + (t - 116) * 1.0 if t < OFF else 74 + (OFF - 116) + .55 * (1 - np.exp(-(t - OFF) * 2.2)); q, n, r = turned(s.g, tt); w = s.g.x['w']; f = np.maximum(t - 119.15 - .11 * np.array([5, 0, 7, 2, 4, 6, 1, 3])[w], 0); q = q.copy(); q[:, 1] -= 4.2 * f * f; q[:, 2] += (.6 * (w % 3 - 1) * f); return q, n, r * (q[:, 1] > FLOOR - .1)
    def scene(s, t):
        P, R, E = [], [], []; add = lambda p, r, e=None: (P.append(np.asarray(p, F32)), R.append(np.broadcast_to(np.asarray(r, F32), (len(p),))), E.append(np.zeros((len(p), 3), F32) if e is None else np.asarray(e, F32))); W = np.array([1.0, .93, .80])
        for q in s.p:
            a = q['a'] + (t - 117) * .17; x, z = q['R'] * np.cos(a), q['R'] * np.sin(a); f = max(t - q['off'] - .10, 0); y = q['y'] + .03 * np.sin(t * 1.3 + q['sd']) - 3.9 * f * f; fl = FLOOR + float(hill(z, 0)) - .05
            g = np.sin(t * 1.5 + q['sd']) * .10; M = s.men[q['k']]; p = M.pose(legF=(.05 + g + min(f * 2, .7), .12), legB=(-.06 + g * .7 - min(f, .4), .14), armF=(.10 + g + min(f * 5, 2.2), .10), armB=(-.06 + min(f * 4, 1.6), .08), lean=.05, head=.50 - min(f * 2, .7)); c = rot2(g * .6 + f * (1.6 if q['sd'] > 4.5 else -1.6)); p[:, :2] = (p[:, :2] - [0, .8]) @ c.T - [0, .24]; way = 1 if x < 0 else -1; p = p * [way, 1, 1] * q['sc']; p = p @ ROTY(-90).T + [x, y, z]
            if y > fl - .3: add(p, M.rr * q['sc'] * 1.25)
            live = 1 - ss(q['off'] - .10, q['off'], t); top = 4.4; m = len(s.tq); ys = y + (top - y) * s.tq if f == 0 else y + 3.9 * f * f + (top - y - 3.9 * f * f) * s.tq + 1.2 * f; e = (.20 + 3.2 * np.exp(-((s.tq - ((t * .5 + q['sd']) % 1)) / .012) ** 2)) * live; add(np.stack([np.full(m, x), ys, z + .012 * np.sin(ys * 5 + t) + (.25 * np.sin(ys * 3 + q['sd']) * f)], 1), .0036 * (1 - ss(0, .5, f)), e[:, None] * W * [1, .92, .80])
        return P, R, E
    def cam(s, t): return Cam(s.at(t), s.to(t), 27, stop=.016, focus=np.linalg.norm(s.at(t) - s.to(t)) - .2)
    def layers(s, t, W, H, S):
        P, R, E = s.scene(t); P1, _, _ = s.scene(t + SHUT); P1 = [b if len(a) == len(b) else a for a, b in zip(P, P1)] if len(P) == len(P1) else P; h, hr = s.head(t); h1, _ = s.head(t + SHUT); q, n, qr = s.wheels(t); q1 = s.wheels(t + SHUT)[0]; p = np.concatenate([h, q] + P).astype(F32); a = join(Sand(p, np.zeros_like(p), r=np.concatenate([hr, qr] + R), e=np.concatenate([np.zeros_like(h), np.zeros_like(q)] + E)), s.fl); return ink(a, s.cam(t), s.cam(t + SHUT), np.concatenate([h1, q1] + P1 + [s.fl.p]), W, H, S)
def lampdies(t): return float((1 - ss(119.55, 120.12, t)) * (1 - .35 * ss(118.7, 119.0, t) * (.5 + .5 * np.sin(t * 37) * np.sin(t * 23))))
if __name__ == '__main__':
    from shots import lit; lit(Last(), sys.argv[1:], 'n8', lambda t: dict(lamp=(.56, .38), size=.74, power=.80 * lampdies(t), near=8.0, thick=16, base=.16 * lampdies(t)))

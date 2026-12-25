"""106.6 - 112.5  We called it the first step of the next evolution.
Card figures on sticks rock along a ridge in front of a pale sun. The last one steps out of himself, off the edge, and is light."""
import sys; from s6 import cut; from puppets import *; from sand import *
class March:
    t0, t1 = 106.55, 112.7
    def __init__(s, k=1.):
        s.f = []; px = 1100
        for u, h, flip, m in (('7133ab', .62, False, 60000), ('6fcfb4', .70, True, 46000), ('491509', .82, True, 50000), ('f46f28', .97, True, 56000)):
            M = cut(u, flip, px); ys, xs = np.nonzero(M > 127); n = int(m * k); i = RG.integers(0, len(ys), n); q = np.stack([(xs[i] + RG.random(n) - .5 - M.shape[1] / 2) / px, (ys.max() - ys[i] + RG.random(n) - .5) / px], 1) * h; s.f.append((q.astype(F32), np.full(n, np.sqrt(7. * len(ys) / px ** 2 * h * h / np.pi / n), F32)))
        s.man = Puppet(man_parts(), int(110000 * k)); s.XE = 2.62; s.fl = ground(lambda x: s.top(x), -4.6, s.XE - .02, .03, 2.2, 260000, seed=1); g = np.random.default_rng(3); m = 120000; y = -g.random(m) ** 1.3 * 2.2; x = s.XE - .02 + np.where(y > -.10, 0, .0) - (.10 + .16 * np.sin(y * 5.) + .55 * np.clip(-y - .15, 0, 9) ** .8 * .6) * np.clip(-y * 7, 0, 1) - g.random(m) * .0; s.fl = s.fl.pick(s.fl.p[:, 0] < s.XE - .02 - (.10 + .16 * np.sin(s.fl.p[:, 1] * 5.) + .33 * np.clip(-s.fl.p[:, 1] - .15, 0, 9) ** .8) * np.clip(-(s.fl.p[:, 1] - s.top(s.fl.p[:, 0])) * 7, 0, 1)); s.fl2 = ground(lambda x: -.75 + .10 * np.sin(x * 1.1) + .03 * np.sin(x * 3.7), 3.2, 9.5, -2.6, 2.4, 90000, seed=2); s.u = RG.random((5, len(s.man.rr))).astype(F32); s.st = 108.25     # the step
        s.at = Path((106.5, (-1.75, .72, 3.7)), (108.0, (.55, .78, 4.1)), (109.4, (1.85, .92, 4.3)), (111.0, (2.55, 1.20, 4.9)), (112.8, (2.75, 1.55, 5.8))); s.to = Path((106.5, (-1.45, .55, 0)), (108.0, (.85, .60, 0)), (109.4, (2.15, .80, 0)), (111.0, (2.65, 1.10, 0)), (112.8, (2.75, 1.45, 0)))
    @staticmethod
    def top(x): return .035 * np.sin(x * 1.7) + .012 * np.sin(x * 5.3) - .010
    def scene(s, t):
        P, R, E = [], [], []; add = lambda p, r, e=None: (P.append(np.asarray(p, F32)), R.append(np.broadcast_to(np.asarray(r, F32), (len(p),))), E.append(np.zeros((len(p), 3), F32) if e is None else np.asarray(e, F32)))
        # the four before us: card on a stick, rocking from foot to foot
        for i, (q, r) in enumerate(s.f): x = -2.35 + i * .86 + (t - 106.5) * .20 * (1 - .0 * i); a = np.sin((t - 106) * 4.6 + i * 1.9); c = rot2(-.05 * a - .02); y = s.top(x) + .022 * abs(np.cos((t - 106) * 4.6 + i * 1.9)); p = q @ c.T + [x, y]; add(np.concatenate([p, np.full((len(p), 1), .012 * i - .02)], 1), r)
        # and us, to the edge
        w = min(t, 107.95); go = ss(107.75, 108.15, t); x = 1.38 + (w - 106.5) * .60; W = walk((w - 106.5) * 4.4 + .4, .85, .06); St = dict(legF=(.05, .03), legB=(-.07, .04), armF=(.05, .12), armB=(-.05, .12), lean=.0, head=-.12, up=0.); K = {n: (tuple(np.array(W[n]) * (1 - go) + np.array(St[n]) * go) if isinstance(W[n], tuple) else W[n] * (1 - go) + St[n] * go) for n in W}; q = s.man.pose(**K); b = q + np.array([x, s.top(x), .02]); u = t - s.st
        d = np.clip((t - 109.7 - .9 * (1 - q[:, 1] / 1.05) - .35 * s.u[0]) / 1.2, 0, 1).astype(F32); p = b.astype(F32).copy(); p[:, 1] -= .9 * d * d * (.4 + q[:, 1]); p[:, 0] -= .25 * d; swirl(p, .16 * d, 3.0, t); add(p, s.man.rr * (1 - d) ** .7)     # what stays behind comes apart
        if u > 0:
            # what leaves: the same shape, all light, walking on nothing
            f = ss(0, .35, u); W = walk((u) * 2.9 + 1.3, 1.0, .02); K2 = {n: (tuple(np.array(St[n]) * (1 - f) + np.array(W[n]) * f) if isinstance(W[n], tuple) else St[n] * (1 - f) + W[n] * f) for n in W}; q = s.man.pose(**K2); at = np.array([x + .40 * u * (.6 + .4 * f) + .05 * u * u, s.top(x) + .10 * u + .055 * u * u, .05]); p = (q + at).astype(F32); g = np.clip((u - 1.65 - 1.05 * s.u[1] - .45 * (1 - q[:, 1])) / 1.15, 0, 1).astype(F32); p[:, 1] += 1.5 * g ** 1.6 * (.5 + s.u[2]); p[:, 0] += .9 * g ** 1.5 * s.u[3]; swirl(p, .34 * g + .010, 2.2, t * 1.1); e = np.array([1.0, .95, .86]) * (3.4 * ss(0, .25, u) * (1 - .85 * g))[:, None] * (.7 + .6 * s.u[4])[:, None]; add(p, s.man.rr * (1 + .35 * g) * (1 - g) ** .45, e)
        return P, R, E
    def layers(s, t, W, H, S):
        global RG; import sand, puppets; st = np.random.default_rng(int(t * 24)); RG = st; P, R, E = s.scene(t); RG = np.random.default_rng(int(t * 24)); P1, _, _ = s.scene(t + SHUT); P1 = P1 if len(P1) == len(P) else P; p, r, e = np.concatenate(P), np.concatenate(R), np.concatenate(E); a = join(Sand(p, np.zeros_like(p), r=r, e=e), s.fl, s.fl2); C = lambda x: Cam(s.at(x), s.to(x), 29, stop=.014, focus=np.linalg.norm(s.at(x) - s.to(x))); return ink(a, C(t), C(t + SHUT), np.concatenate(P1 + [s.fl.p, s.fl2.p]), W, H, S)
if __name__ == '__main__':
    from shots import lit; lit(March(), sys.argv[1:], 'n6', lambda t: dict(lamp=(lerp(.56, .28, float(ss(107.4, 110, t))), .46), size=.66, power=.70, near=3.6, thick=9))

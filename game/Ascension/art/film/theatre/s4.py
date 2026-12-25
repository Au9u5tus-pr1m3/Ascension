"""We wanted time, so we took it from everything else: an hourglass with a living tree in the upper glass, and the machine city below."""
from tree import *; from scipy.interpolate import PchipInterpolator
YS = np.array([0, .10, .26, .52, .90, 1.32, 1.68, 1.90, 2.0]); RS = np.array([.050, .068, .18, .52, .98, 1.20, 1.17, 1.02, .90]); PROF = PchipInterpolator(YS, RS); inner = lambda y: PROF(np.minimum(np.abs(y), 2)) - .03
GROUND = .80          # where the little country begins
def country(x, z): r = np.hypot(x, z); return .17 * np.exp(-(r / .30) ** 2) + .035 * noise3(np.stack([x, z], 1), 3.2, 5) * np.clip(1 - r / .9, 0, 1) - .05 * np.clip(r / .8, 0, 1) ** 2
def pile(r, h): return h * np.maximum(1 - r / (h * 1.75 + .02), 0)
def build():
    g = lathe(PROF(np.abs(np.linspace(-2, 2, 200))), np.linspace(-2, 2, 200), 900000, a=(1, 1, 1), r=.0022); g.x['k'] = np.zeros(len(g), np.int8)
    P = []
    for s in (-1, 1):
        y = np.array([0, .0, .04, .055, .10, .13, .135, .17, .20, .20]) * 1.15; r = np.array([0, 1.10, 1.14, 1.10, 1.10, 1.16, 1.22, 1.24, 1.20, 0]) * 1.30; P.append(lathe(r, s * (2.0 + y), 330000, .004, a=BRASS, r=.0046))
        P[-1].n[:, 1] *= s * 1.; P[-1].n *= np.where((P[-1].n * np.stack([P[-1].p[:, 0], np.zeros(len(P[-1])), P[-1].p[:, 2]], 1)).sum(1, keepdims=True) < -1e-6, -1, 1) if s < 0 else 1
        P.append(lathe([.90, .96, 1.0, .96, .92], [s * 1.86, s * 1.88, s * 1.93, s * 1.98, s * 2.0], 60000, .003, a=BRASS, r=.004)); P[-1].n *= np.sign((P[-1].n * np.stack([P[-1].p[:, 0], np.zeros(len(P[-1])), P[-1].p[:, 2]], 1)).sum(1, keepdims=True) + 1e-9)
    h = np.linspace(-2, 2, 241); q = np.abs(h); col = .050 + .020 * np.cos(q * 9) * (q > .35) + .035 * np.exp(-((q - .0) / .07) ** 2) + .03 * np.exp(-((q - .24) / .03) ** 2) + .045 * np.exp(-((q - 1.90) / .05) ** 2) + .02 * np.exp(-((q - 1.70) / .03) ** 2)
    for i in range(4): a = np.radians(45 + 90 * i + 14); P.append(lathe(col, h, 170000, .003, a=BRASS, r=.0042).move(None, (1.40 * np.cos(a), 0, 1.40 * np.sin(a))))
    fr = join(*P); fr.x['k'] = np.ones(len(fr), np.int8)
    # the country: earth down to the neck, grass above
    m = 520000; r = np.sqrt(RG.random(m)) * .985; th = RG.random(m) * 2 * np.pi; x, z = r * inner(GROUND) * np.cos(th), r * inner(GROUND) * np.sin(th); e = .004; y0 = country(x, z); n = unit(np.stack([-(country(x + e, z) - y0) / e, np.ones(m), -(country(x, z + e) - y0) / e], 1)); grass = np.clip(1.15 - np.hypot(x, z) * .8 + .3 * noise3(np.stack([x, z], 1), 7, 9), 0, 1)
    top = Sand(np.stack([x, GROUND + y0 + RG.random(m) * .006, z], 1), unit(n + RG.normal(size=(m, 3)) * .35), a=lerp(srgb(.46, .38, .22), lerp(srgb(.16, .29, .10), srgb(.36, .47, .17), RG.random((m, 1))), grass[:, None]), r=.0034)
    ys = np.linspace(.0, GROUND - .03, 90); under = lathe(inner(ys) - .006, ys, 620000, .010, a=SAND * [.95, .84, .70], r=.0040); la = noise3(np.stack([under.p[:, 1] * 9, under.p[:, 0], under.p[:, 2]], 1), .9, 3); under.a *= (1 + .30 * la[:, None]).astype(F32)
    w, l = tree(560000, 900000, 11, crown=(0, .60, 0), size=(.68, .50, .68), trunk=.22); w.p[:, 1] += GROUND + .165; l.p[:, 1] += GROUND + .165; k = .98; w.p[:, 0] *= k; l.p[:, 0] *= k; w.p[:, 2] *= k; l.p[:, 2] *= k
    for s, i in ((top, 2), (under, 3), (w, 4), (l, 5)): s.x = {'k': np.full(len(s), i, np.int8)}
    return g, fr, top, under, w, l
def animals():
    """Deer and elephants, public-domain shapes, small as toys, on the hill."""
    from s6 import figure; L = []
    for u, h, x, z, yaw, flip, m, c in [('47a8b9', .30, -.52, .16, 12, False, 70000, (.50, .45, .40)), ('62398a', .16, -.735, .10, -8, True, 32000, (.52, .47, .42)), ('054cc2', .205, .50, .26, -14, False, 42000, (.56, .42, .28)), ('09e12c', .150, .66, .10, 20, True, 24000, (.60, .46, .31)), ('68ce0b', .135, .36, .42, -30, True, 24000, (.60, .45, .30))]:
        f = figure(u, h, m, thick=.55, round_=.14, a=srgb(*c), flip=flip, r=.0022, px=700).move(ROT('y', yaw)); y = GROUND + float(country(np.array([x]), np.array([z]))[0]); f = f.move(None, (x, y, z)); L.append(f)
    return L
def glass(g, eye, li):
    """What is seen of the glass: its edge, and a long highlight."""
    v = unit(np.asarray(eye) - g.p); f = 1 - np.abs((g.n * v).sum(1)); e = f ** 7 * 1.25; h = unit(v + li.key); s = np.maximum(np.abs((g.n * h).sum(1)), 0) ** 260; k = np.clip(e * .9 + s * .6 + .02, 0, 1); g.r = (.0023 * np.sqrt(k)).astype(F32); g.a[:] = 0; g.e = ((e[:, None] * srgb(.80, .88, .95) * .85 + s[:, None] * np.array([2.4, 2.1, 1.7]) * .12) * (.6 + .8 * g.u[:, None])).astype(F32); return g

from s2 import rack
class Hourglass:
    """93.8 - 99.9  We wanted time. So we took it from everything else."""
    t0, t1, expo = 93.75, 100.1, .92; box = (np.array([-1.75, -2.3, -1.75]), np.array([1.75, 2.3, 1.75]))
    def __init__(s, k=1.):
        g, fr, top, under, w, l = build(); s.g, s.fr, s.top, s.under = g, fr, top, under; an = animals(); s.li = Light(key=(-.55, .50, .55), kc=KEY * 1.15, rim=(.55, .25, -.80), rc=COLD, up=(.045, .06, .09), reach=.07, ao=1.9); l.n = unit(l.n + s.li.key * .75).astype(F32)
        A = join(*an); s.life = join(w, l, A); n = len(s.life); s.kind = np.concatenate([np.zeros(len(w)), np.ones(len(l)), np.full(len(A), 2)]).astype(np.int8); q = s.life.p; h = np.clip((q[:, 1] - GROUND) / 1.1, 0, 1); u = RG.random((4, n)).astype(F32); s.lu = u
        s.td = np.where(s.kind == 1, 96.30 + 1.55 * np.clip(.55 * (1 - h) + .30 * u[0] + .22 * noise3(q, 3, 6) + .1, 0, 1), np.where(s.kind == 0, 97.45 + 1.0 * (1 - h) + .30 * u[0], 96.45 + .55 * hash01(np.concatenate([np.zeros(n - len(A)), np.concatenate([np.full(len(a), i + 1.) for i, a in enumerate(an)])])) + .40 * u[0] + .5 * (1 - np.clip((q[:, 1] - GROUND) / .4, 0, 1)))).astype(F32)
        m = 700000; r = np.sqrt(RG.random(m)) * .98; a = RG.random(m) * 6.2832; s.pr, s.pa, s.pu = r * 1.02, a, RG.random(m); s.pile = Sand(np.zeros((m, 3)), np.tile([0, 1., 0], (m, 1)), a=SAND, r=.0040)
        m = 130000; s.fl = Sand(np.zeros((m, 3)), unit(RG.normal(size=(m, 3))), a=SAND * 1.05, r=.0034); s.fu = RG.random((4, m)); s.fg = RG.normal(size=(2, m))
        T = [rack(1.25, 1.3, h, 60000, 30 + i, 1) for i, h in enumerate((2.6, 3.4, 4.6))] + [rack(1.25, 1.3, h, 60000, 40 + i, -1) for i, h in enumerate((2.6, 3.4, 4.6))]; s.cp = Copies(T, 4200000); r = np.random.default_rng(3); P = []
        for _ in range(4000):
            q = r.uniform(-.92, .92, 2); d = np.hypot(*q)
            if d < .93 and d > .07 and all(np.hypot(*(q - b[:2])) > .125 for b in P): P.append((*q, r.integers(0, 6), r.uniform(.75, 1.5) * (1.55 - d * .9), r.random()))
            if len(P) > 95: break
        s.tw = np.array(P)
        s.at = Path((93.7, (-.42, 1.60, 2.75)), (96.1, (-.62, 1.52, 3.75)), (97.6, (-1.15, 1.05, 7.0)), (99.2, (-2.3, .55, 13.6)), (100.2, (-2.6, .45, 15.6))); s.to = Path((93.7, (.02, 1.40, 0)), (96.1, (.02, 1.26, 0)), (97.6, (0, .55, 0)), (99.2, (0, .02, 0)), (100.2, (0, .0, 0))); s.le = Path((93.7, 34), (97.6, 36), (100.2, 38))
    def lives(s, t):
        b = np.clip((t - s.td) / .95, 0, 1).astype(F32); p = s.life.p.copy(); i = b > 0; k = b * b; f = 1 - .72 * k; sink = s.sink(np.hypot(p[:, 0], p[:, 2]), t) * (s.kind != 1) * (b <= 0); p[:, 0] *= np.where(i, f, 1); p[:, 2] *= np.where(i, f, 1); p[:, 1] -= (np.where(i, (p[:, 1] - GROUND + .12) * k * (1.0 + .3 * s.lu[1]), 0) + sink).astype(F32); swirl(p, .20 * np.sqrt(b) * (1 - b) * 2.0, 3.2, t * 1.3); r = s.life.r * np.where(b >= 1, 0, 1 - .25 * b); return p, r.astype(F32), b
    @staticmethod
    def sink(r, t): q = ss(96.4, 99.7, t); return q * (.40 * np.exp(-(r / .42) ** 2) + .16)
    def falling(s, t):
        sp = 1.9; k = .25 + 1.0 * ss(96.3, 97.4, t); u = (s.fu[0] + t * sp * .62) % 1; T = 1.02; tau = u * T; y = -.02 - (.55 * tau + 1.35 * tau * tau); w = .010 + .016 * k + .010 * u; p = np.stack([s.fg[0] * w, y, s.fg[1] * w], 1).astype(F32); bot = -1.93 + s.pile_h(np.hypot(p[:, 0], p[:, 2]), t); r = np.where((p[:, 1] < bot) | (s.fu[1] > .35 + .65 * k), 0, .0034); return p, r.astype(F32), u
    @staticmethod
    def pile_h(r, t): h = lerp(.16, .52, ss(95.0, 99.6, t)); return h * np.maximum(1 - r / (h * 1.9 + .05), 0) + .02 * ss(95, 99, t)
    def frame(s, t, W, H, S):
        C = lambda x: Cam(s.at(x), s.to(x), s.le(x), stop=.013); cam = C(t); g = glass(s.g, cam.at, s.li); p, r, b = s.lives(t); p1, _, b1 = s.lives(t + SHUT); col = s.life.a * (1 - np.minimum(b * 1.5, 1))[:, None] + SAND.astype(F32) * np.minimum(b * 1.5, 1)[:, None]; life = Sand(p, s.life.n, col, r, s.life.u, None if getattr(s, 'glow', None) is None else s.glow * (s.kind == 1)[:, None] * (1 - np.minimum(b * 1.6, 1))[:, None]); p1 = np.where((b1 >= 1)[:, None], p, p1)
        q, fr, u = s.falling(t); q1, _, u1 = s.falling(t + SHUT); q1 = np.where((u1 < u)[:, None], q, q1); s.fl.p, s.fl.r = q, fr
        tp = s.top.p.copy(); rr = np.hypot(tp[:, 0], tp[:, 2]); tp[:, 1] -= s.sink(rr, t).astype(F32); die = ss(0, 1, (t - 96.7 - 1.1 * s.top.u - .5 * (1 - np.clip(rr / .9, 0, 1))) / .7)[:, None].astype(F32); top = Sand(tp, s.top.n, s.top.a * (1 - die) + SAND.astype(F32) * .95 * die, s.top.r, s.top.u); lim = GROUND - s.sink(np.hypot(s.under.p[:, 0], s.under.p[:, 2]), t) - .01; under = Sand(s.under.p, s.under.n, s.under.a, np.where(s.under.p[:, 1] > lim, 0, s.under.r), s.under.u)
        y = s.pile_h(s.pr, t); e = .01; dy = (s.pile_h(s.pr + e, t) - y) / e; s.pile.p = np.stack([s.pr * np.cos(s.pa), -1.93 + y + s.pu * .004, s.pr * np.sin(s.pa)], 1).astype(F32); s.pile.n = unit(np.stack([-dy * np.cos(s.pa), np.ones(len(y)), -dy * np.sin(s.pa)], 1)).astype(F32)
        L = [g, s.fr, top, under, life, s.pile, s.fl]; P1 = [g.p, s.fr.p, tp, s.under.p, p1.astype(F32), s.pile.p, q1.astype(F32)]; cast = [0, 0, 1, 1, 1, 1, 1]; up = ss(0, 1, (t - 96.9 - 1.5 * s.tw[:, 4]) / 1.0); on = up > .01
        if on.any(): tw, up = s.tw[on], up[on]; d = np.hypot(tw[:, 0], tw[:, 1]); k = .062; v = tw[:, 2].astype(int); hi = np.array([2.6, 3.4, 4.6] * 2)[v] * tw[:, 3] * k; m = len(tw); a = np.stack([tw[:, 0], -1.93 + s.pile_h(d, t) - (1 - up) * (hi + .06) - .02, tw[:, 1], np.zeros(m), np.ones(m), np.full(m, k), k * tw[:, 3], np.full(m, k), np.full(m, .40), np.full(m, -9.), np.ones(m)], 1); c = s.cp.put(v, a, np.full(m, 42000)); L.append(c); P1.append(c.p); cast.append(1)
        a = join(*L); ca = np.concatenate([np.full(len(x), c_, F32) for x, c_ in zip(L, cast)]); lo = np.zeros(len(a), F32); o = sum(len(x) for x in L[:4]); lo[o:o + len(b)] = np.minimum(b * 2, 1); o += len(b) + len(s.pile); lo[o:o + len(q)] = .8
        s.last = draw(a, cam, C(t + SHUT), np.concatenate(P1).astype(F32), s.li, W, H, S, s.box, t, loose=lo, cast=ca, res=2048); return s.last[0]
if __name__ == '__main__':
    from shots import still; still(Hourglass(), sys.argv[1:], 's4')

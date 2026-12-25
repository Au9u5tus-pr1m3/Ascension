"""112.1 - 117.3  The sea could wait. We had forever now.
Waves of cut card slide to and fro, as on a toy stage, with a small boat on them. Then somebody winds them down, and there is no sea."""
import sys; from puppets import *
def wave_card(L, A, px=700):
    """One length of sea with breaking crests; repeats."""
    c = Card((0, -.75), (L, A * 1.5), px); P = [(0, 0), (.16, .10), (.32, .34), (.47, .70), (.60, .97), (.74, 1.06), (.86, .98), (.90, .82), (.84, .72), (.76, .74), (.74, .80), (.70, .70), (.74, .46), (.84, .20), (1.0, 0)]; P = np.array(P) * [L, A]; c.add(np.concatenate([curve(P, 12, False), [[L, 0], [L, -.75], [0, -.75]]]), False)
    for i in range(3): q = np.array([(.20, -.10 - i * .20), (.42, .12 - i * .18), (.60, .34 - i * .20)]) * [L, A]; c.limb([tuple(v) for v in q], [.004, .012, .003], 0)
    c.holes([(L * u, A * (.05 - v)) for u, v in ((.86, .22), (.93, .35), (.12, .22), (.05, .38))], .010); return c
def boat():
    c = Card((-.62, -.16), (.62, 1.0), 1100); c.add([(-.44, .085), (-.40, .0), (-.30, -.085), (-.10, -.12), (.18, -.115), (.34, -.06), (.50, .115), (.36, .085), (.0, .060), (-.28, .072)]).add([(-.48, .10), (-.40, .082), (-.38, .065), (-.45, .062)], False)
    c.limb([(-.02, .05), (.0, .86)], [.018, .010]).limb([(-.36, .30), (.26, .74)], [.007, .006]).limb([(0, .84), (.47, .11)], [.004, .004]).limb([(0, .84), (-.43, .09)], [.004, .004]); c.add([(.012, .80), (.012, .29), (.16, .25), (.31, .28), (.19, .47), (.09, .66)]).add([(-.012, .74), (-.012, .31), (-.23, .29), (-.14, .47)]); c.holes([(.05 + .05 * i, .33) for i in range(5)], .008); c.holes([(-.30 + i * .09, -.02 + .01 * i % .02) for i in range(7)], .011)
    c.add([(-.26, .06), (-.26, .20), (-.13, .20), (-.13, .06)], False).cut([(-.225, .10), (-.225, .165), (-.165, .165), (-.165, .10)], False); return c
def ribs():
    """What lies at the bottom: a whale, long ago."""
    c = Card((-1.3, -.1), (1.5, .95), 620); c.limb([(-1.2, .10), (-.6, .30), (.1, .40), (.75, .30), (1.0, .20)], [.018, .040, .052, .044, .030])
    for i in range(11): x = -.62 + i * .125; y = .30 + .10 * np.sin((i + 1) / 12 * np.pi); h = .52 * np.sin((i + 1.6) / 13 * np.pi); c.limb([(x, y), (x - .05, y + h * .75), (x + .07, y + h * 1.02), (x + .20, y + h * .80)], [.026, .022, .015, .005])
    c.add([(.90, .22), (1.02, .40), (1.20, .42), (1.40, .20), (1.46, .02), (1.20, .06), (1.0, .02)]).cut([(1.10, .26), (1.15, .32), (1.21, .27), (1.16, .22)]); return c
def fish():
    c = Card((-.2, -.1), (.2, .1), 1500); c.limb([(-.13, 0), (.07, .004)], [.006, .008]).add([(.06, .0), (.09, .036), (.14, .020), (.165, .0), (.13, -.024), (.08, -.030)]).cut([(.118, .008), (.126, .014), (.134, .008), (.126, .002)]).add([(-.12, 0), (-.18, .045), (-.162, 0), (-.18, -.045)])
    for i in range(7): x = -.09 + i * .022; h = .016 + .026 * np.sin((i + 1) / 8 * np.pi); c.limb([(x, 0), (x - .012, h)], [.004, .002]).limb([(x, 0), (x - .012, -h)], [.004, .002])
    return c
ROWS = [(-3.0, 1.45, .30, .20, 3), (-1.7, 1.15, .27, .06, -4), (-.60, .92, .23, -.09, 5), (.25, .74, .20, -.21, -6), (.95, .60, .17, -.33, 7)]     # depth, length, height, level, way
class Sea:
    t0, t1 = 112.0, 117.5
    def __init__(s, k=1.):
        s.W = []
        for z, L, A, y, w in ROWS: p, r, _ = wave_card(L, A).grains(int(26000 * k * L / .6)); s.W.append((p, r * 1.5))
        L_ = Card((-.05, -.12), (.05, .02), 2600); L_.limb([(0, .0), (0, -.030)], [.003, .003]).add([(-.012, -.030), (.012, -.030), (.020, -.040), (-.020, -.040)], False).add([(-.020, -.092), (.020, -.092), (.020, -.100), (-.020, -.100)], False).limb([(-.017, -.04), (-.017, -.092)], [.0035, .0035]).limb([(.017, -.04), (.017, -.092)], [.0035, .0035]); s.ln = L_.grains(5000)[:2]; s.b, s.br, _ = boat().grains(int(90000 * k)); s.br *= 1.5; s.man = Puppet(man_parts(1), 9000); s.rb, s.rr, _ = ribs().grains(int(110000 * k)); s.f, s.fr, _ = fish().grains(5000)
        bed = lambda x: -.62 + .11 * np.sin(x * .9 + .6) + .035 * np.sin(x * 2.9) + .010 * np.sin(x * 9.3); s.bed = bed; s.fl = join(ground(bed, -7, 7, .10, 1.6, 160000, seed=8), ground(lambda x: -.50 + .16 * np.sin(x * .6 + 2) + .03 * np.sin(x * 3.3), -11, 11, -2.2, 1.8, 120000, seed=9), ground(lambda x: -.38 + .20 * np.sin(x * .33 + 1) + .03 * np.sin(x * 2.1), -17, 17, -5.5, 2.2, 120000, seed=10)); g = np.random.default_rng(6); s.fp = [(g.uniform(-3.2, 3.2), g.uniform(.6, 1.05), g.uniform(-40, 40), g.uniform(.12, .30)) for _ in range(11)]
        s.at = Path((112.0, (.30, .62, 3.6)), (113.6, (.20, .60, 3.9)), (115.4, (.10, .42, 4.6)), (117.6, (.05, .62, 6.4))); s.to = Path((112.0, (.12, .24, 0)), (113.6, (.10, .18, 0)), (115.4, (.22, -.02, 0)), (117.6, (.30, .10, 0)))
    def level(s, t): return -1.75 * ss(113.35, 115.75, t) ** 1.15
    def scene(s, t):
        P, R, E = [], [], []; add = lambda p, r, e=None: (P.append(np.asarray(p, F32)), R.append(np.broadcast_to(np.asarray(r, F32), (len(p),))), E.append(np.zeros((len(p), 3), F32) if e is None else np.asarray(e, F32))); lv = s.level(t); calm = 1 - .75 * ss(113.3, 115.0, t)
        for i, ((z, L, A, y, w), (p, r)) in enumerate(zip(ROWS, s.W)):
            sl = .16 * np.sin(t * 1.25 + i * 1.7) * np.sign(w) * calm + (t - 112) * .055 * np.sign(w); up = .030 * np.sin(t * 1.9 + i * 2.2) * calm; n = int(np.ceil((5.4 + abs(z) * 1.3) / L)); late = np.clip((lv * (1 + .10 * (4 - i))), -9, 0)
            for j in range(-n, n + 1): x = (j + .5) * L + (sl % L); q = p + np.array([x, y + up + late], F32); add(np.concatenate([q, np.full((len(q), 1), z, F32)], 1), r)
        # the boat rides, sinks with the water, touches ground and lies down
        bx = .10; wy = .11 + .035 * np.sin(t * 1.9 + 1.2) * calm + lv; gy = float(s.bed(np.array([bx]))[0]) + .115; on = float(ss(gy + .10, gy - .05, wy)); y = max(wy, gy); a = .075 * np.sin(t * 1.55 + .5) * calm * (1 - on) + (-.33) * float(ss(0, 1, (gy - wy) / .55)); c = rot2(a); add(np.concatenate([s.b @ c.T + [bx, y], np.full((len(s.b), 1), -.10)], 1), s.br)
        look = float(ss(114.6, 115.4, t)); aF = (1.75 - .35 * look + .06 * np.sin(t * 1.6), .25); q = s.man.pose(armF=aF, armB=(-.15, .4), legF=(.16, .12), legB=(-.14, .06), lean=.04 + .10 * look, head=.02 + .34 * look, up=0); K = .40; o = np.array([.345, .035]); q = q * K; q[:, :2] = (q[:, :2] + o) @ c.T + [bx, y]; q[:, 2] -= .02; add(q, s.man.rr * K); hd = (s.man.hand(aF, .04 + .10 * look) * K + o) @ c.T + [bx, y]; sw = .12 * np.sin(t * 2.2) - .0; ln, lr = s.ln; add(np.concatenate([ln @ rot2(sw).T + hd, np.full((len(ln), 1), -.015)], 1), lr)
        lamp = np.random.default_rng(1).normal(size=(2600, 2)) * .0062; k = 1 - ss(114.8, 116.6, t); add(np.concatenate([(lamp * [.7, 1.] + [0, -.066]) @ rot2(sw).T + hd, np.full((2600, 1), -.005)], 1), .0021, (3.6 * np.exp(-(lamp ** 2).sum(1) / .0105 ** 2) + .5)[:, None] * k * (1 + .12 * np.sin(t * 31)) * [1, .74, .42])
        add(np.concatenate([s.rb * 1.55 + [1.95, -.62 - 1.75 * (1 - float(ss(113.7, 115.9, t)))], np.full((len(s.rb), 1), -1.5)], 1), s.rr * 1.55 * 1.3)
        for x, d, an, sc in s.fp: c = rot2(np.radians(an)); add(np.concatenate([(s.f * (.7 + sc)) @ c.T + [x, float(s.bed(np.array([x]))[0]) + .022], np.full((len(s.f), 1), .12)], 1), s.fr * 1.4 * (.7 + sc))
        return P, R, E
    def layers(s, t, W, H, S):
        P, R, E = s.scene(t); P1, _, _ = s.scene(t + SHUT); P1 = P1 if len(P1) == len(P) else P; p, r, e = np.concatenate(P), np.concatenate(R), np.concatenate(E); a = join(Sand(p, np.zeros_like(p), r=r, e=e), s.fl); C = lambda x: Cam(s.at(x), s.to(x), 28, stop=.014, focus=np.linalg.norm(s.at(x) - s.to(x))); p1 = np.concatenate(P1); far = np.abs(p1 - p).max(1) > .3; p1[far] = p[far]; return ink(a, C(t), C(t + SHUT), np.concatenate([p1, s.fl.p]), W, H, S)
if __name__ == '__main__':
    from shots import lit; lit(Sea(), sys.argv[1:], 'n7', lambda t: dict(lamp=(.36, .36), size=.90, power=.80, near=3.3, thick=5.6))

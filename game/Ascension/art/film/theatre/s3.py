"""90.4 - 94.6  And still, it was never enough: a tower that never ends."""
from shapes import *
from s2 import WARM, ICE
R0, TH, BAY = 2.35, .62, 26
def rad(l): return R0 * np.maximum(1 - l / 34., .05) ** 1.05          # radius of the wall at a level
class Babel:
    t0, t1, expo = 90.35, 95.0, .95
    def __init__(s, k=1., top=19):
        m = int(4300000 * k); th = RG.random(m) * 2 * np.pi; l = RG.random(m) * (top + 1) - .5; keep = RG.random(m) < rad(l) / R0 * 1.0; th, l = th[keep], l[keep]; m = len(l); lv = np.floor(l); f = l - lv; h = (lv + f + th / (2 * np.pi)) * TH; R = rad(lv + th / (2 * np.pi)); bay = (th * BAY / (2 * np.pi)); bx = (bay % 1) - .5; bi = np.floor(bay)
        arch = (np.abs(bx) < .30) & (f < .34 + .34 * np.sqrt(np.maximum(1 - (bx / .30) ** 2, 0))) & (f > .06); band = (f > .86); pil = np.abs(np.abs(bx) - .42) < .05; deep = np.where(arch, -.20, np.where(band, .05, np.where(pil, .03, 0))); kind = RG.random(m); rr = R + deep; n = np.stack([np.cos(th), np.zeros(m), np.sin(th)], 1)
        led = kind < .17; q = RG.random(led.sum()); w = rad(lv + th / (2 * np.pi)) - rad(lv + 1 + th / (2 * np.pi)); rr[led] = R[led] + .05 - q * (w[led] + .10); h[led] = (lv[led] + 1 + th[led] / (2 * np.pi)) * TH; n[led] = [0, 1, 0]; arch &= ~led
        rev = arch & (RG.random(m) < .34); sd = np.sign(RG.random(m) - .5); bx2 = np.where(rev, sd * .30, bx); th2 = np.where(rev, (bi + .5 + bx2) * 2 * np.pi / BAY, th); rr = np.where(rev, R - RG.random(m) * .20, rr); tang = np.stack([-np.sin(th2), np.zeros(m), np.cos(th2)], 1); n = np.where(rev[:, None], -sd[:, None] * tang, n); f = np.where(rev & (f > .5), f * .8, f)
        p = np.stack([rr * np.cos(th2), h, rr * np.sin(th2)], 1); tone = hash01(np.floor(th2 * 90), np.floor(f * 6), lv); a = lerp(CLAY * .9, SAND, (.35 + .55 * tone)[:, None]); s.s = Sand(p, unit(n + RG.normal(size=(m, 3)) * .06), a=a, r=.0068); back = arch & ~rev; lamp = back & (((bx * 40) % 1) > .45) & (((f * 46) % 1) > .50) & (hash01(np.floor(bx * 40), np.floor(f * 46), bi + 50 * lv) < .34); warm = hash01(bi, lv) < .80; s.s.e = np.where(lamp[:, None], np.where(warm[:, None], WARM, ICE) * (.7 + .9 * hash01(bi, lv, 3))[:, None], np.where(back[:, None], np.array([.10, .05, .02]), 0.)).astype(F32); s.s.a[back] *= .3
        s.l = (h / TH).astype(F32); s.u = RG.random((3, m)).astype(F32); s.th = th2.astype(F32)
        n = int(420000 * k); s.hs = RG.random(n) * (top + 1); s.hu = RG.random((3, n)); s.st = Sand(np.zeros((n, 3)), np.tile([0, 1., 0], (n, 1)), a=SAND * 1.1, r=.0062)
        g = 700000; q = np.sqrt(RG.random(g)) * 13; a = RG.random(g) * 2 * np.pi; x, z = q * np.cos(a), q * np.sin(a); y = .16 * noise3(np.stack([x, z], 1), .35, 4) - .1; e = .02; f_ = lambda x, z: .16 * noise3(np.stack([x, z], 1), .35, 4); s.gr = Sand(np.stack([x, y, z], 1), unit(np.stack([-(f_(x + e, z) - y - .1) / e, np.ones(g), -(f_(x, z + e) - y - .1) / e], 1)), a=SAND * .8, r=.012)
        s.at = Path((90.3, (-5.6, .75, 6.6)), (91.6, (-7.2, 2.6, 6.6)), (93.0, (-7.6, 6.6, 5.0)), (94.3, (-6.6, 11.6, 3.6)), (95.2, (-5.0, 14.6, 2.6))); s.to = Path((90.3, (.2, 2.9, 0)), (91.6, (0, 4.6, 0)), (93.0, (0, 8.2, 0)), (94.3, (0, 12.8, 0)), (95.2, (0, 14.4, 0))); s.top = Path((90.2, 4.5), (91.4, 9), (93.2, 15.5), (94.6, 20)); s.box = (np.array([-4, -.3, -4]), np.array([4, 15., 4]))
    def place(s, t):
        top = s.top(t); d = top - s.l + 1.6 * (s.u[0] - .5); e = np.clip(d / 1.8, 0, 1); e = 1 - (1 - e) ** 2.4; k = 1 - e; p = s.s.p.copy(); c, n = np.cos(k * 1.1), np.sin(k * 1.1); x, z = p[:, 0] * (1 + k * .9), p[:, 2] * (1 + k * .9); p[:, 0], p[:, 2] = c * x - n * z, n * x + c * z; p[:, 1] -= k * 1.3; r = s.s.r * (d > 0); lo = k.astype(F32)
        if t > 93.5: b = np.clip((t - 93.55 - .55 * s.u[1] - .25 * np.clip(1 - s.l / 16, 0, 1)) / 1.2, 0, 1); p[:, 1] -= (5.5 * b * b).astype(F32); q = (1 - .55 * b).astype(F32); p[:, 0] *= q; p[:, 2] *= q; lo = np.maximum(lo, np.minimum(b * 4, 1)).astype(F32); swirl(p, .5 * b, .8, t); r = r * (1 - b) ** .4
        swirl(p, .5 * k * (d > 0), .9, t * .7); return p.astype(F32), r.astype(F32), lo
    def stream(s, t):
        l = (s.hs + (t - 90) * 3.4 * (.7 + .6 * s.hu[2])) % (s.top(t) + 1.2); a = l * 2 * np.pi + (s.hu[0] - .5) * .3; q = np.floor(l); R = rad(l) + .10 + .16 * s.hu[1] ** 2 + .05 * np.sin(l * 40 + s.hu[0] * 9); p = np.stack([R * np.cos(a), l * TH + .05 + .16 * s.hu[0] ** 2, R * np.sin(a)], 1).astype(F32); return p
    def frame(s, t, W, H, S):
        p, r, lo = s.place(t); p1, _, _ = s.place(t + SHUT); q, q1 = s.stream(t), s.stream(t + SHUT); jump = np.abs(q - q1).max(1) > .6; q1[jump] = q[jump]; b = Sand(p, s.s.n, s.s.a, r, s.s.u, s.s.e); s.st.p = q; s.st.e = np.full_like(q, .0); a = join(b, s.st, s.gr); C = lambda x: Cam(s.at(x), s.to(x), 21, stop=.012, focus=6.3); fade = float(ss(90.45, 91.0, t)); hi = max(4., s.top(t) * TH + 1.5)
        li = Light(key=(-.80, .42, .30), kc=KEY * 1.02, rim=(.62, .15, -.55), rc=COLD * 1.1, up=(.035, .045, .07), down=(.035, .022, .012), reach=.16, ao=1.7); x, cov, zv = draw(a, C(t), C(t + SHUT), np.concatenate([p1, q1, s.gr.p]).astype(F32), li, W, H, S, (s.box[0], np.array([4, hi, 4])), t, loose=np.concatenate([lo, np.full(len(q), .5, F32), np.zeros(len(s.gr), F32)]), res=3072)
        fog = np.exp(-np.maximum(np.where(zv > 1e8, 99, zv) - 7, 0) / 26)[..., None]; return (x * fog + (1 - fog) * np.array([.030, .025, .023], F32) * cov[..., None]) * fade
if __name__ == '__main__':
    from shots import still; still(Babel(), sys.argv[1:], 's3')

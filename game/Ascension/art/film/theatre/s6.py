"""The first step of the next evolution: figures of sand on a ridge; the last one takes a step and is light."""
from shapes import *; import glob
import os
PH = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'phylo', 'png', '')
def cut(u, flip=True, px=1100, soft=2.2):
    """A public-domain silhouette, clean at any size, looking right."""
    im = cv2.imread(glob.glob(PH + u + '*.png')[0], cv2.IMREAD_UNCHANGED); a = im[..., 3] if im.ndim == 3 and im.shape[2] == 4 else 255 - cv2.cvtColor(im, cv2.COLOR_BGR2GRAY); a = a[:, ::-1] if flip else a; k = px / a.shape[0]; a = cv2.resize(a, None, fx=k, fy=k, interpolation=cv2.INTER_CUBIC); a = cv2.copyMakeBorder(a, 30, 30, 30, 30, cv2.BORDER_CONSTANT); return ((cv2.GaussianBlur(a.astype(np.float32), (0, 0), soft) > 127) * 255).astype(np.uint8)
def figure(u, height, m, thick=.34, fur=0., round_=.16, a=SAND, flip=True, r=.0040, px=1100):
    M = cut(u, flip, px); H = M.shape[0]; s = plate(M, height * H / px, thick * height / 1.7, m, round_=round_ * height / 1.7, a=a, r=r, front=True); s.p[:, 1] -= s.p[:, 1].min()
    # the body is not a coin: shoulders and hips turn a little, muscle under the skin
    q = s.p * [3, 3, 0] / height; nx = noise3(q + 5, 1.6, 21); e = .01; gx = (noise3(q + [5 + e, 5, 5], 1.6, 21) - nx) / e; gy = (noise3(q + [5, 5 + e, 5], 1.6, 21) - nx) / e; s.n = unit(s.n + np.stack([-gx, -gy, np.zeros(len(gx))], 1) * .07).astype(F32)
    if fur: d = unit(s.n + RG.normal(size=(len(s), 3)) * .5 + [0, -.7, 0]); s.p += (d * (RG.random((len(s), 1)) ** 2 * fur)).astype(F32); s.n = unit(s.n + RG.normal(size=(len(s), 3)) * .5).astype(F32); s.a *= (.75 + .4 * RG.random((len(s), 1), F32))
    return s
LINE = [('7133ab', 1.05, .030, srgb(.52, .42, .34)), ('6fcfb4', 1.18, .024, srgb(.62, .49, .38)), ('491509', 1.36, .014, srgb(.70, .56, .43)), ('f46f28', 1.66, .003, srgb(.80, .65, .49)), ('30d162', 1.74, 0, srgb(.87, .73, .58))]
XS = [0, 1.25, 2.35, 3.55, 4.75, 5.95]
def ridge(x, z): return -.02 + .05 * noise3(np.stack([x, z], 1), 1.1, 31) - .20 * np.abs(z) ** 1.6
def ground(m=1500000, x0=-3, x1=9.5):
    x, z = RG.random(m) * (x1 - x0) + x0, (RG.random(m) - .5) * 5.0; e = .01; y = ridge(x, z); rp = .012 * np.sin((x * .8 + z * 2.2 + .5 * noise3(np.stack([x, z], 1), .9, 3)) * 26); n = unit(np.stack([-(ridge(x + e, z) - y) / e - .012 * 26 * .8 * np.cos((x * .8 + z * 2.2) * 26) * .5, np.ones(m), -(ridge(x, z + e) - y) / e - .012 * 26 * 2.2 * np.cos((x * .8 + z * 2.2 + .5 * noise3(np.stack([x, z], 1), .9, 3)) * 26) * .6], 1)); return Sand(np.stack([x, y + rp * .5, z], 1), n, a=SAND * .9, r=.0062)
if __name__ == '__main__':
    t = time.time(); F = [figure(u, h, 620000, fur=f, a=c).move(None, (XS[i], .02, 0)) for i, (u, h, f, c) in enumerate(LINE)]; L6 = figure('30d162', 1.76, 620000).move(None, (XS[5], .03, 0)); L6.e = (np.array([2.6, 2.9, 3.3]) * (.5 + .9 * L6.u[:, None])).astype(F32); g = ground(); s = join(*F, L6, g); print(len(s), time.time() - t)
    li = Light(key=(.80, .42, .34), kc=KEY * 1.0, rim=(-.55, .35, -.75), rc=COLD * 1.1, up=(.03, .04, .06), reach=.09, ao=1.8); lamps(s, [[XS[5] - .1, 1.0, .5, 1.6, 2.0, 2.6, 3.0]])
    for i, (at, to, le) in enumerate([((3.0, 1.05, 7.6), (3.0, .86, 0), 26), ((4.6, 1.15, 3.6), (4.9, 1.0, 0), 30)]):
        x, _, _ = draw(s, Cam(at, to, le, stop=.015), light=li, S=16, box=((-2, -.6, -2.5), (8, 2.1, 2.5)), tell=True); cv2.imwrite(f'/home/claude/work/s6_{i}.jpg', film(x, expo=.9), [1, 92])

"""What the sand is shaped into."""
import os, sys
from sand import *
GOLD, SAND, BRASS, DARK, CLAY = srgb(.84, .68, .47), srgb(.87, .73, .58), srgb(.77, .57, .37), srgb(.36, .30, .26), srgb(.68, .46, .33)
KEY = np.array([2.5, 2.02, 1.52]); COLD = np.array([.62, .85, 1.25])
def plate(mask, size, thick, m, round_=0., edge=.35, jit=0., **k):
    """A flat shape cut out of a picture (white is material). size: units across the picture's height. round_: how far the edges are rounded, as on a coin. Lies in x, y and looks along +z."""
    M = (mask > 127).astype(np.uint8); H, W = M.shape; u = size / H; D = cv2.distanceTransform(M, cv2.DIST_L2, 5) * u; me = int(m * edge * (0 if round_ else 1)); mf = m - me; ys, xs = np.nonzero(M); i = RG.integers(0, len(ys), mf); q = np.stack([xs[i] + RG.random(mf) - .5, ys[i] + RG.random(mf) - .5], 1); d = D[ys[i], xs[i]]
    g = cv2.GaussianBlur(D, (0, 0), 1.6 if not round_ else 2.5); gx, gy = cv2.Sobel(g, cv2.CV_64F, 1, 0, ksize=3) / 8 / u, cv2.Sobel(g, cv2.CV_64F, 0, 1, ksize=3) / 8 / u; s = np.where(RG.random(mf) < (1. if k.pop('front', False) else .5), 1., -1.); n = np.zeros((mf, 3)); n[:, 2] = s; h = np.full(mf, thick / 2)
    if round_: t = np.clip(d / round_, 0, 1); h = thick / 2 * np.sqrt(np.maximum(1 - (1 - t) ** 2, 0)); sl = thick / 2 / round_ * (1 - t) / np.maximum(np.sqrt(np.maximum(1 - (1 - t) ** 2, .02)), .14); n = unit(np.stack([-gx[ys[i], xs[i]] * sl, gy[ys[i], xs[i]] * sl, s], 1))
    P = [np.stack([(q[:, 0] - W / 2) * u, (H / 2 - q[:, 1]) * u, s * h], 1)]; N = [n]
    if me:
        B = M & (cv2.erode(M, np.ones((3, 3), np.uint8)) == 0); ys, xs = np.nonzero(B); i = RG.integers(0, len(ys), me); G = cv2.GaussianBlur(M.astype(np.float32), (0, 0), 2.2); ex, ey = cv2.Sobel(G, cv2.CV_32F, 1, 0), cv2.Sobel(G, cv2.CV_32F, 0, 1); n = unit(np.stack([-ex[ys[i], xs[i]], ey[ys[i], xs[i]], np.zeros(me)], 1)); P.append(np.stack([(xs[i] + RG.random(me) - W / 2) * u, (H / 2 - ys[i] + RG.random(me) - .5) * u, (RG.random(me) - .5) * thick], 1)); N.append(n)
    P, N = np.concatenate(P), np.concatenate(N); return Sand(P + N * (RG.random((len(P), 1)) - .7) * jit, N, **k)
def gear(R, teeth, thick, m, spokes=5, px=900, hole=.12, **k):
    """A wheel that looks along +z."""
    c = px / 2; s = px * .455 / R; Y, X = np.mgrid[0:px, 0:px]; r = np.hypot(X - c, Y - c) / s / R; a = np.arctan2(Y - c, X - c); w = np.abs(((a * teeth / (2 * np.pi)) % 1) - .5) * 2; out = .90 + .10 * np.clip((w - .38) / .22, 0, 1); M = r < out
    if spokes: sp = np.abs(((a * spokes / (2 * np.pi)) % 1) - .5) / spokes * 2 * np.pi * r; M &= ~((r > .30) & (r < .70) & (sp > .055))
    M &= r > hole; f = plate((M * 255).astype(np.uint8), px / s, thick, int(m * .8), **k); ring = lathe([R * .74, R * .74, R * .84, R * .84], [thick * .5, thick * .78, thick * .78, thick * .5], int(m * .12), **k); hub = lathe([R * hole, R * hole, R * .24, R * .24], [thick * .5, thick * 1.1, thick * 1.1, thick * .5], int(m * .08), **k)
    q = lambda s: s.move([[1, 0, 0], [0, 0, -1], [0, 1, 0]]); return join(f, q(ring), q(hub))
ROT = lambda ax, deg: _rot('xyz'.index(ax), np.radians(deg))
def _rot(i, a): c, s = np.cos(a), np.sin(a); R = np.eye(3); j, k = (i + 1) % 3, (i + 2) % 3; R[j, j] = R[k, k] = c; R[j, k] = -s; R[k, j] = s; return R
def human(shape=None, height=1.8):
    d = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'human.npz')); B = type('B', (), {})(); B.GROUP = {'body': d['body']}; H = type('H', (), {})(); H.V = d['V'].astype(float); return B, H

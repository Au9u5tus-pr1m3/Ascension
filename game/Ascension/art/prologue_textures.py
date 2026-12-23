"""Tileable noise for the prologue shaders, and the NASA Earth maps repacked. Run: python3 prologue_textures.py <maps folder>"""
import numpy as np, cv2, os, sys
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'textures', 'prologue'); os.makedirs(OUT, exist_ok=True); N = 1024
def noise(p, seed):
    g = np.random.default_rng(seed).random((p, p)).astype(np.float32); g = np.pad(g, ((2, 3), (2, 3)), 'wrap'); b = cv2.resize(g, None, fx=N / p, fy=N / p, interpolation=cv2.INTER_CUBIC); o = int(2 * N / p); return b[o:o + N, o:o + N]
def fbm(p, o, seed, g=.55, f=lambda x: x):
    a, t, w = np.zeros((N, N), np.float32), 1., 0.
    for i in range(o):
        if p * 2 ** i > N // 2: break
        a += t * f(noise(p * 2 ** i, seed + i)); w += t; t *= g
    return a / w
def n01(a, lo=.5, hi=99.5): x, y = np.percentile(a, [lo, hi]); return np.clip((a - x) / (y - x), 0, 1)
def worley(c, seed):
    r = np.random.default_rng(seed); gx, gy = np.meshgrid(np.arange(c), np.arange(c)); px = (gx + r.random((c, c))) * N / c; py = (gy + r.random((c, c))) * N / c; yy, xx = np.mgrid[0:N, 0:N].astype(np.float32); cx, cy = (xx * c / N).astype(int), (yy * c / N).astype(int); f1 = np.full((N, N), 1e9, np.float32); f2 = f1.copy(); idn = np.zeros((N, N), np.float32); ids = r.random((c, c)).astype(np.float32)
    for j in range(-2, 3):
        for i in range(-2, 3):
            a, b = (cx + i) % c, (cy + j) % c; dx = (px[b, a] - xx + N / 2) % N - N / 2; dy = (py[b, a] - yy + N / 2) % N - N / 2; d = np.sqrt(dx * dx + dy * dy); m = d < f1; f2 = np.where(m, f1, np.minimum(f2, d)); idn = np.where(m, ids[b, a], idn); f1 = np.where(m, d, f1)
    return f1 * c / N, f2 * c / N, idn
def save(n, *c): cv2.imwrite(os.path.join(OUT, n), (np.clip(np.dstack([c[2], c[1], c[0]] + list(c[3:])), 0, 1) * 255 + .5).astype(np.uint8))
f1, f2, _ = worley(12, 5); g1, _, _ = worley(28, 6); bill = 1 - n01(.65 * f1 + .35 * g1)
save('noise.png', n01(fbm(4, 7, 1)), n01(1 - fbm(5, 6, 30, .5, lambda x: np.abs(x * 2 - 1))), n01(bill * .7 + .3 * fbm(8, 5, 60)), n01(fbm(48, 4, 90, .7)))
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32); wx, wy = (fbm(6, 5, 200) - .5) * 60, (fbm(6, 5, 300) - .5) * 60
def warp(a): return cv2.remap(np.tile(a, (3, 3)), xx + N + wx, yy + N + wy, cv2.INTER_LINEAR)
a1, a2, i1 = worley(9, 11); b1, b2, i2 = worley(24, 12); e1, e2 = warp(a2 - a1), warp(b2 - b1); idm = warp(i1)
save('cracks.png', np.clip(e1 * 2.2, 0, 1), np.clip(e2 * 2.2, 0, 1), idm * .6 + warp(i2) * .4, n01(fbm(6, 7, 400)))
if len(sys.argv) > 1:
    import shutil
    M = sys.argv[1]; shutil.copy(M + '/surface.jpg', OUT + '/earth_surface.jpg'); c = cv2.imread(M + '/clouds.jpg', 0); h = cv2.imread(M + '/height.png', 0); b = cv2.imread(M + '/bath.png', 0); print(c.shape, h.shape, b.shape)
    cv2.imwrite(OUT + '/earth_clouds.jpg', c, [cv2.IMWRITE_JPEG_QUALITY, 90]); cv2.imwrite(OUT + '/earth_height.png', h); cv2.imwrite(OUT + '/earth_bath.png', b)
shutil.copy('/home/claude/astra/ProloguePreview/film/95.png', OUT + '/95.png') if len(sys.argv) > 1 else None
print('ok')

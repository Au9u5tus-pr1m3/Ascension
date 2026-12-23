"""Makes the tileable surface textures. No photographs: everything is generated. Run: python3 textures.py"""
import numpy as np, cv2, os
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'textures'); os.makedirs(OUT, exist_ok=True)
N = 1024; rng = np.random.default_rng(95)

def noise(period, seed, n=N):
    """Tileable smooth noise with the given number of cells per side."""
    r = np.random.default_rng(seed); g = r.random((period, period)).astype(np.float32)
    g = np.pad(g, ((2, 3), (2, 3)), 'wrap'); s = n / period
    big = cv2.resize(g, None, fx=s, fy=s, interpolation=cv2.INTER_CUBIC); o = int(2 * s); return big[o:o + n, o:o + n]
def fbm(p0, octs, seed, gain=0.55):
    a, t, w = np.zeros((N, N), np.float32), 1.0, 0.0
    for i in range(octs):
        p = p0 * 2 ** i
        if p > N // 2: break
        a += t * noise(p, seed + i, N); w += t; t *= gain
    return a / w
def norm(a, lo=1, hi=99): x, y = np.percentile(a, [lo, hi]); return np.clip((a - x) / (y - x), 0, 1)
def blur(a, s): p = int(s * 4) + 1; return cv2.GaussianBlur(np.pad(a, p, 'wrap'), (0, 0), s)[p:-p, p:-p]
def normal(h, k):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k
    l = np.sqrt(dx * dx + dy * dy + 1); return np.dstack([-dx / l, dy / l, 1 / l]) * 0.5 + 0.5
def save(name, rgb): cv2.imwrite(os.path.join(OUT, name), (np.clip(rgb, 0, 1)[..., ([2, 1, 0, 3] if rgb.shape[2] == 4 else [2, 1, 0])] * 255 + 0.5).astype(np.uint8))

def lines(count, seed, lmin, lmax, wmax=1.6, curve=0.15, angle=None):
    """Fine scratches drawn wrap-around, brighter = deeper."""
    r = np.random.default_rng(seed); S = 2; im = np.zeros((N * S, N * S), np.uint8)
    for _ in range(count):
        L = r.uniform(lmin, lmax) * S; a = r.uniform(0, np.pi) if angle is None else r.normal(angle, 0.06)
        x, y = r.uniform(0, N * S, 2); c = r.normal(0, curve); pts = []
        for t in np.linspace(0, 1, 14): pts.append([x, y]); x += np.cos(a) * L / 13; y += np.sin(a) * L / 13; a += c / 13
        pts = np.array(pts); v = int(255 * r.uniform(0.25, 1.0) ** 1.5); w = 1 if r.random() < 0.85 else int(np.ceil(r.uniform(1, wmax * S)))
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1):
                q = pts + [ox * N * S, oy * N * S]
                if q[:, 0].max() < 0 or q[:, 1].max() < 0 or q[:, 0].min() > N * S or q[:, 1].min() > N * S: continue
                cv2.polylines(im, [np.round(q * 8).astype(np.int32)], False, v, w, cv2.LINE_AA, 3)
    return cv2.resize(im, (N, N), interpolation=cv2.INTER_AREA).astype(np.float32) / 255

# masks: r = blotchy wear, g = fine scratches, b = pits and speckle, a = streaks along u
blot = norm(fbm(3, 7, 10) * 0.7 + fbm(9, 5, 40) * 0.5); blot = norm(blot + 0.25 * norm(np.abs(fbm(5, 6, 70) - 0.5)))
scr = np.clip(lines(900, 1, 20, 220) + 0.8 * lines(140, 2, 150, 620, 2.4, 0.3) + 0.6 * lines(2200, 3, 6, 46), 0, 1)
pits = np.zeros((N, N), np.float32); r = np.random.default_rng(5)
for _ in range(2600):
    x, y = r.integers(0, N, 2); s = r.choice([1, 1, 1, 2, 2, 3, 5]); v = r.uniform(0.3, 1)
    for ox in (-N, 0, N):
        for oy in (-N, 0, N): cv2.circle(pits, (int(x + ox), int(y + oy)), int(s), float(v), -1, cv2.LINE_AA)
spk = norm(0.55 * norm(fbm(32, 5, 90)) + 0.6 * blur(pits, 0.8))
row = np.random.default_rng(7).random(N).astype(np.float32); streak = np.zeros((N, N), np.float32)
for k, s in enumerate((0.6, 1.6, 5, 14)):
    base = np.random.default_rng(20 + k).random((N, 8)).astype(np.float32); b = cv2.resize(np.pad(base, ((0, 0), (1, 1)), 'wrap'), (N + N // 4, N), interpolation=cv2.INTER_CUBIC)[:, N // 8:N // 8 + N]
    streak += norm(blur(b, s) if s > 1 else b) * (0.5, 0.35, 0.3, 0.3)[k]
# These two are looked at from an arm's length on every machine of the ship, so they are twice as fine as the rest, and what is cut out of them by a threshold
# (chips, scratches) has soft slopes three points wide: the edge the threshold finds is then round at any distance, where a disc drawn point by point gave squares.
def chips(count, seed):
    """Flakes of paint: no two alike, longer than wide, each a smooth hill with a ragged outline."""
    r = np.random.default_rng(seed); im = np.zeros((N, N), np.float32)
    for _ in range(count):
        x, y = r.uniform(0, N, 2); s = r.choice([1, 1, 1, 2, 2, 3, 5]) * 2.0 * r.uniform(.75, 1.2); v = r.uniform(0.3, 1); k = int(s * 2.2) + 6; q = np.arange(-k, k + 1); i, j = int(x), int(y); X, Y = np.meshgrid(q - (x - i), q - (y - j)); t = r.uniform(0, np.pi); u, w = (X * np.cos(t) + Y * np.sin(t)) / r.uniform(1, 1.7), (Y * np.cos(t) - X * np.sin(t)) * r.uniform(1, 1.25)
        a = np.arctan2(w, u); R = s * 1.12 * (1 + sum(r.uniform(.3, 1) * e * np.cos(a * h + r.uniform(0, 7)) for h, e in ((2, .20), (3, .18), (5, .09), (8, .05)))); h = np.clip((R - np.hypot(u, w)) / 3.0 + 0.62, 0, 1); h = h * h * (3 - 2 * h) * v; ii, jj = np.ix_((j + q) % N, (i + q) % N); im[ii, jj] = np.maximum(im[ii, jj], h)
    return im
def hairs(count, seed, lmin, lmax, wmax=1.6, curve=0.15):
    """The same scratches as above, drawn four times as fine and let down softly."""
    r = np.random.default_rng(seed); S = 4; F = 1024 * S; im = np.zeros((F, F), np.uint8)
    for _ in range(count):
        L = r.uniform(lmin, lmax) * S; a = r.uniform(0, np.pi); x, y = r.uniform(0, F, 2); c = r.normal(0, curve); pts = []
        for t in np.linspace(0, 1, 14): pts.append([x, y]); x += np.cos(a) * L / 13; y += np.sin(a) * L / 13; a += c / 13
        pts = np.array(pts); v = int(255 * r.uniform(0.25, 1.0) ** 1.5); w = 2 if r.random() < 0.85 else int(np.ceil(r.uniform(2, wmax * S)))
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1):
                q = pts + [ox * F, oy * F]
                if q[:, 0].max() < 0 or q[:, 1].max() < 0 or q[:, 0].min() > F or q[:, 1].min() > F: continue
                cv2.polylines(im, [np.round(q * 8).astype(np.int32)], False, v, w, cv2.LINE_AA, 3)
    return cv2.resize(im, (N, N), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
coarse = scr; N = 2048
blot = norm(fbm(3, 7, 10) * 0.7 + fbm(9, 5, 40) * 0.5); blot = norm(blot + 0.25 * norm(np.abs(fbm(5, 6, 70) - 0.5)))
fine = np.clip(hairs(900, 1, 20, 220) + 0.8 * hairs(140, 2, 150, 620, 2.4, 0.3) + 0.6 * hairs(2200, 3, 6, 46), 0, 1); fine = blur(fine, 0.75)
for _ in range(4): fine = np.clip(fine * (np.percentile(coarse, 98.6) / max(1e-3, np.percentile(fine, 98.6))), 0, 1)       # as many of them stand out as before
flakes = blur(chips(2600, 5), 0.7); spk = norm(0.55 * norm(fbm(32, 5, 90)) + 0.6 * flakes); row = cv2.resize(np.pad(norm(streak), ((2, 2), (2, 2)), 'wrap'), None, fx=2, fy=2, interpolation=cv2.INTER_CUBIC)[4:-4, 4:-4]
save('tex_masks.png', np.dstack([blot, fine, spk, np.clip(row, 0, 1)]))
save('tex_scratch_n.png', normal(-fine * 0.55 - flakes * 0.8 + 0.55 * fbm(24, 5, 33) + 0.35 * fbm(6, 4, 35), 4.4))
N = 1024
save('pat_cast_n.png', normal(norm(fbm(40, 5, 120, 0.7)) + 0.5 * norm(fbm(12, 4, 140)), 2.6))

# crumpled foil: flat facets meeting at sharp creases
def facets(cells, seed):
    r = np.random.default_rng(seed); p = r.random((cells, 2)) * N; sl = r.normal(0, 1, (cells, 2)); off = r.random(cells)
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32); best = np.full((N, N), 1e9, np.float32); h = np.zeros((N, N), np.float32)
    for i in range(cells):
        dx = (xx - p[i, 0] + N / 2) % N - N / 2; dy = (yy - p[i, 1] + N / 2) % N - N / 2; d = np.abs(dx) * 0.9 + np.abs(dy) + 0.35 * np.sqrt(dx * dx + dy * dy); m = d < best
        best[m] = d[m]; h[m] = (sl[i, 0] * dx[m] + sl[i, 1] * dy[m]) * 0.02 + off[i] * 0.35
    return h
f = facets(150, 11) + 0.6 * facets(520, 12) + 0.35 * facets(1500, 13); save('pat_foil_n.png', normal(blur(f, 0.9) + 0.25 * fbm(6, 5, 160), 5.0))

# wound fibre: two families of crossing bands with fine threads
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N; h = np.zeros((N, N), np.float32)
for k, (a, b) in enumerate([(3, 8), (-3, 8), (7, 5), (-7, 5)]):
    ph = (xx * a + yy * b); band = 0.5 + 0.5 * np.sin(2 * np.pi * ph * 3 + k); thread = np.abs(np.sin(np.pi * ph * 22)); h = np.maximum(h * (1 - 0.35 * band), band * 0.7 + thread * 0.35)
save('pat_fibre_n.png', normal(blur(h, 0.7) + 0.5 * scr, 3.2))

# cloth weave
u, v = np.sin(2 * np.pi * xx * 32), np.sin(2 * np.pi * yy * 32); ck = (np.floor(xx * 32) + np.floor(yy * 32)) % 2
save('pat_cloth_n.png', normal(np.where(ck > 0, np.abs(u), np.abs(v)) * 0.8 + 0.4 * fbm(64, 3, 180), 2.4))
save('white.png', np.ones((8, 8, 3), np.float32)); print('textures written')

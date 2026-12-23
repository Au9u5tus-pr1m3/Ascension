"""
Pictures that everything in the landing uses: a looped sheet of sea, four tiling noises, and a block of cloud.
    python3 art/land_waves.py
waves_d.jpg: 8 by 8 moments of a 72 m square of sea, 12 s in all: sideways, up, sideways. waves_s.jpg: slope, slope, foam.
noise4.png: broad, broader, cells, fine. cloud3.jpg: a cube of 128, laid out 16 by 8: shape, cells, fine cells, finer.
"""
import numpy as np, cv2, os
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', 'assets', 'textures', 'land'); os.makedirs(OUT, exist_ok=True)
def waves(N=256, L=72., T=12., F=64, wind=(.45, .9), U=9.5, seed=5):
    r = np.random.default_rng(seed); k1 = np.fft.fftfreq(N, L / N) * 2 * np.pi; kx, kz = np.meshgrid(k1, k1, indexing='xy'); k = np.hypot(kx, kz); k[0, 0] = 1; g = 11.6; w = np.sqrt(g * k); wd = np.array(wind) / np.hypot(*wind)
    lp = U * U / g; c = (kx * wd[0] + kz * wd[1]) / k; P = np.exp(-1 / (k * lp) ** 2) / k ** 4 * np.where(c > 0, c ** 2.4, .10 * np.abs(c) ** 2) * np.exp(-(k * .16) ** 2); P[0, 0] = 0; w0 = 2 * np.pi / T; w = np.round(w / w0) * w0
    h0 = (r.normal(size=(N, N)) + 1j * r.normal(size=(N, N))) * np.sqrt(P / 2); h0m = np.conj(np.roll(h0[::-1, ::-1], (1, 1), (0, 1))); D, S = [], []; sc = None
    for f in range(F):
        t = f / F * T; h = h0 * np.exp(1j * w * t) + h0m * np.exp(-1j * w * t); ff = lambda a: np.real(np.fft.ifft2(a)) * N * N; y = ff(h)
        if sc is None: sc = .42 / y.std()
        y = y * sc; h = h * sc; x = ff(-1j * kx / k * h); z = ff(-1j * kz / k * h); sx = ff(1j * kx * h); sz = ff(1j * kz * h); lam = 1.05; Jxx = 1 + lam * ff(kx * kx / k * h); Jzz = 1 + lam * ff(kz * kz / k * h); Jxz = lam * ff(kx * kz / k * h); J = Jxx * Jzz - Jxz ** 2; D.append(np.stack([x * lam, y, z * lam], -1)); S.append(np.stack([sx, sz, J], -1))
    D, S = np.array(D), np.array(S); a = np.abs(D[..., [0, 2]]).max() * 2; b = np.abs(D[..., 1]).max() * 2; s = np.percentile(np.abs(S[..., :2]), 99.9) * 2; J = S[..., 2]; foam = np.clip((.62 - J) / .9, 0, 1); acc = np.zeros_like(foam); m = np.zeros((N, N))
    for q in range(2 * F): m = np.maximum(m * .93, foam[q % F]); acc[q % F] = m
    o = lambda A: np.concatenate([np.concatenate(list(A[i * 8:i * 8 + 8]), 1) for i in range(8)], 0); d8 = np.clip(np.stack([D[..., 0] / a, D[..., 1] / b, D[..., 2] / a], -1) + .5, 0, 1); s8 = np.stack([np.clip(S[..., 0] / s + .5, 0, 1), np.clip(S[..., 1] / s + .5, 0, 1), acc], -1)
    q = [1, 95, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]; cv2.imwrite(OUT + '/waves_d.jpg', (o(d8)[..., ::-1] * 255).astype(np.uint8), q); cv2.imwrite(OUT + '/waves_s.jpg', (o(s8)[..., ::-1] * 255).astype(np.uint8), q); print(f'waves: sideways {a:.3f}, up {b:.3f}, slope {s:.3f}, foam {acc.mean():.3f}')
def grad(n, p, r, d=2):
    """Tiling gradient noise, n across, p cells, in 2 or 3 dimensions."""
    a = np.arange(n) * p / n; i = np.floor(a).astype(int); f = a - i; q = f * f * f * (f * (f * 6 - 15) + 10)
    g = r.normal(size=(p,) * d + (d,)); g /= np.linalg.norm(g, axis=-1, keepdims=True); s = 0
    for c in np.ndindex(*(2,) * d):
        idx = np.ix_(*[(i + k) % p for k in c]); G = g[idx]; dot = sum(G[..., m] * (f - c[m]).reshape([-1 if e == m else 1 for e in range(d)]) for m in range(d)); w = 1
        for m in range(d): w = w * (q if c[m] else 1 - q).reshape([-1 if e == m else 1 for e in range(d)])
        s = s + dot * w
    return s.astype(np.float32)
def worley(n, p, r, d=2):
    pt = r.random((p,) * d + (d,)); a = (np.arange(n) + .5) * p / n; i = np.floor(a).astype(int); best = np.full((n,) * d, 9., np.float32)
    for c in np.ndindex(*(3,) * d):
        o = [k - 1 for k in c]; idx = np.ix_(*[(i + k) % p for k in o]); P = pt[idx]; dd = 0
        for m in range(d): dd = dd + (P[..., m] + (i + o[m]).reshape([-1 if e == m else 1 for e in range(d)]) - a.reshape([-1 if e == m else 1 for e in range(d)])) ** 2
        best = np.minimum(best, dd.astype(np.float32))
    return np.sqrt(best)
def even(a): o = np.argsort(np.argsort(a.ravel()[::1])) ; return (o / (a.size - 1)).reshape(a.shape).astype(np.float32)
def fbm(n, p, o, r, d=2, g=.5): return sum(grad(n, p * 2 ** k, r, d) * g ** k for k in range(o))
def noises(n=512):
    r = np.random.default_rng(9); A = fbm(n, 4, 6, r); B = fbm(n, 3, 5, r); C = 1 - np.minimum(1, worley(n, 9, r)) * .7 - worley(n, 22, r) * .3; D = fbm(n, 24, 4, r, g=.6); o = np.stack([even(A), even(B), even(C), even(D)], -1); o = o * .5 + .5 * np.clip((np.stack([A / A.std(), B / B.std(), (C - C.mean()) / C.std(), D / D.std()], -1) / 5) + .5, 0, 1); cv2.imwrite(OUT + '/noise4.png', (o[..., [2, 1, 0, 3]] * 255 + .5).astype(np.uint8)); print('noise4')
def cloud(n=128):
    r = np.random.default_rng(3); P = fbm(n, 4, 5, r, 3, .55); P = np.clip(P / P.std() / 5 + .5, 0, 1); w = [1 - np.clip(worley(n, p, r, 3), 0, 1) for p in (4, 8, 14, 22, 32)]; W0 = w[0] * .625 + w[1] * .25 + w[2] * .125; W1 = w[1] * .625 + w[2] * .25 + w[3] * .125; W2 = w[3] * .6 + w[4] * .4
    n01 = lambda a: np.clip((a - np.percentile(a, .5)) / (np.percentile(a, 99.5) - np.percentile(a, .5)), 0, 1); W0, W1, W2 = n01(W0), n01(W1), n01(W2); R = np.clip(P + (W0 - .45) * .55 * (1 - np.abs(P * 2 - 1) * .4), 0, 1); R = n01(R)
    o = np.stack([R, W0, W1], -1); s = np.concatenate([np.concatenate(list(o[i * 16:i * 16 + 16]), 1) for i in range(8)], 0); cv2.imwrite(OUT + '/cloud3.jpg', (s[..., ::-1] * 255).astype(np.uint8), [1, 95, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]); print('cloud3', s.shape)
if __name__ == '__main__': waves(); noises(); cloud()

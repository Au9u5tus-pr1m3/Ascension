"""
Surfaces for Noah's room, all generated: walnut, worn hide, slubbed wool cloth, the looped rug, and the backs of books.
Every picture tiles. Run: python3 tex_cabin.py [name ...]
"""
import numpy as np, cv2, os, sys
from numba import njit, prange
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'textures')

def noise(h, w, py, px, seed):
    """Smooth tiling noise, py x px cells, 0 to 1."""
    g = np.random.default_rng(seed).random((py, px)).astype(np.float32); g = np.pad(g, 3, 'wrap'); sy, sx = h / py, w / px
    y, x = (np.arange(h) + .5) / sy + 2.5, (np.arange(w) + .5) / sx + 2.5
    X, Y = np.meshgrid(x.astype(np.float32), y.astype(np.float32)); return cv2.remap(g, X, Y, cv2.INTER_CUBIC)
def fbm(h, w, py, px, octs, seed, gain=.55):
    a, t, s = np.zeros((h, w), np.float32), 1., 0.
    for i in range(octs):
        if py << i > h // 2 or px << i > w // 2: break
        a += t * noise(h, w, py << i, px << i, seed + i); s += t; t *= gain
    return a / s
def norm(a, lo=1, hi=99): x, y = np.percentile(a[::4, ::4], [lo, hi]); return np.clip((a - x) / (y - x), 0, 1)
def blur(a, sy, sx=None):
    sx = sy if sx is None else sx; p, q = int(sy * 4) + 1, int(sx * 4) + 1; return cv2.GaussianBlur(np.pad(a, ((p, p), (q, q)), 'wrap'), (0, 0), sigmaX=max(sx, 1e-3), sigmaY=max(sy, 1e-3))[p:-p, q:-q]
def normal(h, k): dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k; l = np.sqrt(dx * dx + dy * dy + 1); return np.dstack([-dx / l, dy / l, 1 / l]) * .5 + .5
def save(name, *ch):
    a = np.dstack(ch) if len(ch) > 1 else ch[0]; a = a[..., [2, 1, 0, 3] if a.shape[2] == 4 else [2, 1, 0]]; cv2.imwrite(os.path.join(OUT, name + '.png'), (np.clip(a, 0, 1) * 255 + np.random.default_rng(1).random(a.shape) * .999).astype(np.uint8)); print(name, a.shape, flush=True)
def remap(a, dy, dx): h, w = a.shape; Y, X = np.mgrid[0:h, 0:w].astype(np.float32); p = 64; return cv2.remap(np.pad(a, p, 'wrap'), (X + dx) % w + p, (Y + dy) % h + p, cv2.INTER_CUBIC)

def wood():
    """Walnut, the grain running along u. 1.6 m by 0.8 m: four boards cut from one trunk, so v picks a board. r ring, g pores, b slow colour, a fine fibre."""
    H, W = 1024, 2048; r = np.random.default_rng(4); ring = np.zeros((H, W), np.float32); slow = np.zeros((H, W), np.float32); B = 4; h = H // B; x = np.linspace(0, 2 * np.pi, W, endpoint=False)
    for b in range(B):
        v = (np.arange(h) + .5) / h - .5; off = r.uniform(-.22, .22) + sum(r.normal(0, .05 / k) * np.sin(k * x + r.uniform(0, 6)) for k in (1, 2, 3)); deep = r.uniform(.05, .20) + .10 * np.sin(x + r.uniform(0, 6)) + sum(r.normal(0, .02) * np.sin(k * x + r.uniform(0, 6)) for k in (2, 3, 5))
        q = np.sqrt((v[:, None] - off[None]) ** 2 + (deep[None] ** 2) + .0004); ring[b * h:(b + 1) * h] = q * r.uniform(12, 21); slow[b * h:(b + 1) * h] = r.uniform(.25, .75)
    wob = fbm(H, W, 6, 2, 5, 11); ring += (wob - .5) * 1.7 + (fbm(H, W, 40, 4, 4, 31) - .5) * .34; f = ring % 1
    late = np.clip(f / .74, 0, 1) ** 2.1 * np.clip((1 - f) / .10, 0, 1); late = blur(late, .8, 3)
    fib = norm(blur(np.random.default_rng(6).random((H, W)).astype(np.float32), .55, 60) - blur(np.random.default_rng(6).random((H, W)).astype(np.float32), 5, 60)); fib2 = norm(blur(np.random.default_rng(9).random((H, W)).astype(np.float32), 1.6, 160))
    por = np.zeros((H * 2, W), np.uint8); n = 11000; ys, xs, ln, va = r.integers(0, H * 2, n), r.integers(0, W, n), (r.gamma(2.2, 11, n) + 4).astype(int), r.uniform(80, 255, n)
    for y, xx, l, a in zip(ys, xs, ln, va):
        t = 1; dy = int(r.normal(0, .9))
        for o in (0, -W): cv2.line(por, (int(xx + o), int(y)), (int(xx + l + o), int(y + dy)), float(a), t, cv2.LINE_AA)
    por = cv2.resize(por, (W, H), interpolation=cv2.INTER_AREA).astype(np.float32) / 255; por *= .45 + .9 * np.clip(1 - np.abs(f - .25) * 2.2, 0, 1)
    slow = np.clip(blur(slow, .1, .1) * .5 + norm(fbm(H, W, 5, 1, 4, 50)) * .35 + norm(fbm(H, W, 24, 3, 3, 60)) * .22, 0, 1); curl = norm(fbm(H, W, 3, 14, 3, 77)) * norm(fbm(H, W, 2, 3, 2, 78))
    save('cabin_wood', late, np.clip(por * 1.3, 0, 1), slow, np.clip(fib * .7 + fib2 * .3, 0, 1)); save('cabin_wood_n', normal(-por * .55 + late * .16 + fib * .22 + curl * .7, 1.1))

@njit(parallel=True, cache=True)
def cells(n, k, px, py, jx, jy, st):
    """Distance to the nearest and second nearest point of a jittered tiling grid; also the nearest one's number."""
    a = np.empty((n, n), np.float32); b = np.empty((n, n), np.float32); c = np.empty((n, n), np.float32); s = n / k
    for y in prange(n):
        for x in range(n):
            u, v = (x + .5) / s, (y + .5) / s; i0, j0 = int(u), int(v); d1 = 9.; d2 = 9.; w = 0.
            for j in range(j0 - 1, j0 + 2):
                for i in range(i0 - 1, i0 + 2):
                    q = (j % k) * k + i % k; dx = i + jx[q] - u; dy = j + jy[q] - v; d = np.sqrt(dx * dx * st + dy * dy)
                    if d < d1: d2 = d1; d1 = d; w = px[q]
                    elif d < d2: d2 = d
            a[y, x] = d1; b[y, x] = d2; c[y, x] = w
    return a, b, c
def cell(n, k, seed, jit=.85, st=1.0): r = np.random.default_rng(seed); q = k * k; o = (1 - jit) / 2; return cells(n, k, r.random(q), r.random(q), o + jit * r.random(q), o + jit * r.random(q), st)

def leather():
    """Old aniline hide, 0.3 m. r height of the pebbles, g wear on the high places, b creases, a slow stain."""
    N = 1024; wx, wy = (fbm(N, N, 5, 5, 4, 1) - .5) * 46, (fbm(N, N, 5, 5, 4, 9) - .5) * 46; a, b, c = cell(N, 46, 3); e = remap(b - a, wy, wx); c = remap(c, wy, wx); a2, b2, c2 = cell(N, 104, 5); e2 = remap(b2 - a2, wy, wx)
    peb = np.clip(e / .42, 0, 1) ** .55 * (.75 + .25 * c); fine = np.clip(e2 / .5, 0, 1) ** .6; h = peb * .72 + fine * .28
    cr = np.zeros((N, N), np.float32); r = np.random.default_rng(12)
    for k, (py, px, w, g) in enumerate(((4, 5, .016, 1.), (7, 6, .012, .8), (13, 11, .012, .5))): f = fbm(N, N, py, px, 4, 100 + k * 9, .5); m = np.clip(norm(fbm(N, N, 3, 3, 2, 140 + k)) * 1.7 - .55, 0, 1); cr = np.maximum(cr, np.exp(-((f - .5) / w) ** 2) * g * m)
    cr = blur(cr, .8); por = np.random.default_rng(2).random((N, N)).astype(np.float32) > .9975; por = blur(por.astype(np.float32), 1.0) * 5; h = h - cr * .95 - np.clip(por, 0, 1) * .4; st = norm(fbm(N, N, 3, 3, 6, 200)); wear = np.clip(norm(fbm(N, N, 4, 4, 5, 230)) * .6 + h * .45, 0, 1)
    save('cabin_leather', norm(h), wear, np.clip(cr, 0, 1), st); save('cabin_leather_n', normal(blur(h, .9), 1.5))

def weave():
    """Heavy wool upholstery, 0.2 m: thick and thin yarns in both ways, with knots. r height, g yarn colour, b fuzz, a slow."""
    N = 1024; K = 48; r = np.random.default_rng(8); Y, X = np.mgrid[0:N, 0:N].astype(np.float32); jx, jy = (fbm(N, N, 9, 9, 3, 1) - .5) * 9, (fbm(N, N, 9, 9, 3, 4) - .5) * 9; U, V = ((X + jx) / N * K) % K, ((Y + jy) / N * K) % K; iu, iv = U.astype(int) % K, V.astype(int) % K
    thick = lambda s, y, x: .80 + .42 * noise(N, N, y, x, s); warp = np.sqrt(np.clip(1 - ((U % 1 - .5) * 2 / thick(20, 26, K)) ** 2, 0, 1)); weft = np.sqrt(np.clip(1 - ((V % 1 - .5) * 2 / thick(30, K, 22)) ** 2, 0, 1)); ck = (iu + iv) % 2
    over = .5 + .5 * np.cos((np.where(ck > 0, V, U) % 1 - .5) * np.pi * 1.0); h = np.where(ck > 0, warp, weft) * (.45 + .55 * over); cu, cv = r.random(K), r.random(K); slub = lambda q, f: np.clip((q - .5) * 1.9 + .5, 0, 1); cw = slub(noise(N, N, 11, K, 40), 1) * .62 + slub(noise(N, N, 26, K * 2, 42), 1) * .38; cf = slub(noise(N, N, K, 9, 41), 1) * .62 + slub(noise(N, N, K * 2, 22, 43), 1) * .38; col = np.where(ck > 0, cw, cf).astype(np.float32)
    tw = np.where(ck > 0, np.sin((V * 3.2 + (U % 1) * 1.7) * 2 * np.pi), np.sin((U * 3.2 + (V % 1) * 1.7) * 2 * np.pi)).astype(np.float32) * .5 + .5; hair = np.zeros((N, N), np.uint8)
    for _ in range(5200):
        p = r.uniform(0, N, 2); a = r.uniform(0, 6.3); L = r.uniform(8, 34); q = np.array([p + [np.cos(a + c * .5) * L * t, np.sin(a + c * .5) * L * t] for t, c in ((0, 0), (.5, .3), (1, r.normal(0, 1)))])
        for ox in (0, -N, N):
            for oy in (0, -N, N):
                if (q + [ox, oy]).max() > 0 and (q + [ox, oy]).min() < N: cv2.polylines(hair, [np.round((q + [ox, oy]) * 8).astype(np.int32)], False, float(r.uniform(60, 230)), 1, cv2.LINE_AA, 3)
    hair = hair.astype(np.float32) / 255; h = blur((h * (.86 + .14 * tw)).astype(np.float32), .9) + hair * .10; save('cabin_weave', norm(h, .5, 99.5), col, hair, norm(fbm(N, N, 3, 3, 5, 70))); save('cabin_weave_n', normal(h, 4.2))

@njit(cache=True)
def loops(N, C, h, c, g):
    for i in range(len(C)):
        x0, y0, L, w, a, z, col = C[i]; ca, sa = np.cos(a), np.sin(a); R = int(max(L, w)) + 2
        for y in range(int(y0) - R, int(y0) + R + 1):
            for x in range(int(x0) - R, int(x0) + R + 1):
                dx, dy = x - x0, y - y0; u, v = (dx * ca + dy * sa) / L, (-dx * sa + dy * ca) / w; q = u ** 4 + v * v
                if q < 1:
                    t = z + np.sqrt(1 - q) * .55 - .10 * abs(np.sin((u * 2.6 + v * .9) * 3.1416)) * .5; yy, xx = y % N, x % N
                    if t > h[yy, xx]: h[yy, xx] = t; c[yy, xx] = col; g[yy, xx] = .5 + .5 * np.sin((u * 3.1 + v * .8) * 3.1416 * 2)
def rug():
    """The rug: fat loops of undyed wool, laid in rows that lean one way and then the other, 0.6 m. r height, g wool colour, b twist of the yarn, a slow wear."""
    N = 2048; r = np.random.default_rng(3); rows = 46; C = []; ry = N / rows
    for j in range(rows):
        k = 62; s = N / k; lean = (1 if j % 2 else -1) * .62
        for i in range(k): dark = r.random(); C.append(((i + .5 + r.normal(0, .10) + (j % 2) * .5) * s, (j + .5 + r.normal(0, .06)) * ry, r.uniform(27, 35), r.uniform(17, 22.5), lean + r.normal(0, .16), r.uniform(0, .42), np.clip(r.normal(.34, .13) if dark < .66 else r.normal(.64, .13), 0, 1)))
    C = np.array(C); C = C[r.permutation(len(C))]; h, c, g = (np.zeros((N, N), np.float32) for _ in range(3)); loops(N, C, h, c, g); sl = norm(fbm(N, N, 3, 3, 5, 5)); h += (fbm(N, N, 6, 6, 2, 8) - .5) * .12; h = blur(h, 1.3); save('cabin_rug', norm(h, .2, 99.8), blur(c, 1.), g, sl); save('cabin_rug_n', normal(h, 6.0))

def spines():
    """Backs of books, 8 by 4 designs. r gilding, g the darker label, b height (bands), a rub marks. No letters: only the feel of them."""
    TW, TH = 256, 512; r = np.random.default_rng(21); A = np.zeros((TH * 4, TW * 8, 4), np.float32); A[..., 2] = .3
    for t in range(32):
        T = np.zeros((TH, TW, 4), np.float32); T[..., 2] = .30; gl = np.zeros((TH, TW), np.uint8); lb = np.zeros((TH, TW), np.uint8); kind = t % 8; ln = lambda y, w=2, a=255, x0=0, x1=TW: cv2.rectangle(gl, (x0, int(y - w / 2)), (x1, int(y + max(1, w) / 2)), float(a), -1); n = int(r.integers(3, 7)); ys = np.linspace(.10, .90, n) * TH + r.normal(0, 3, n)
        if kind not in (4, 7):
            for y in ys: T[int(y) - 6:int(y) + 7, :, 2] += np.cos(np.linspace(-1.57, 1.57, 13))[:, None] * .62
        if kind in (0, 1, 3, 5):
            for y in ys: ln(y - 11, r.choice([1, 2, 3]), 235); ln(y + 11, r.choice([1, 2, 3]), 235)
        if kind in (2, 4): [ln(y * TH, w, 240) for y, w in ((.05, 5), (.07, 1), (.93, 1), (.95, 5))]
        i = int(r.integers(0, max(1, n - 2))); y0, y1 = (int(ys[i]) + 18, int(ys[i + 1]) - 18) if kind not in (4, 7) else (int(TH * r.uniform(.12, .22)), int(TH * r.uniform(.30, .42)))
        if y1 - y0 > 24 and kind != 6:
            if kind in (0, 2, 4, 7): cv2.rectangle(lb, (22, y0), (TW - 22, y1), 255, -1); [cv2.rectangle(gl, (26 + d, y0 + 4 + d), (TW - 26 - d, y1 - 4 - d), 200, 1 + (d == 0)) for d in (0, 6)] if kind != 7 else None
            m = max(1, (y1 - y0) // 22)
            for k in range(m):
                y = y0 + (k + .6) * (y1 - y0) / m; w = r.uniform(.25, .60) * TW; x = TW / 2 - w / 2
                while x < TW / 2 + w / 2 - 6: s = r.uniform(5, 13); hh = r.uniform(4, 9); cv2.rectangle(gl, (int(x), int(y - hh)), (int(x + r.uniform(1.6, 3.2)), int(y + hh)), 230, -1); cv2.line(gl, (int(x), int(y + r.choice([-hh, 0, hh]))), (int(x + s * .7), int(y + r.choice([-hh, 0, hh]))), 210, 2, cv2.LINE_AA); x += s
        if kind in (1, 3, 5):
            for q in range(n - 1):
                if q == i: continue
                c = (TW // 2, int((ys[q] + ys[q + 1]) / 2)); s = int((ys[q + 1] - ys[q]) * .20)
                if kind == 1: cv2.ellipse(gl, c, (s, s), 45, 0, 360, 215, 2, cv2.LINE_AA); cv2.ellipse(gl, c, (max(2, s // 3), s), 0, 0, 360, 215, 2, cv2.LINE_AA)
                elif kind == 3: [cv2.line(gl, (int(c[0] + np.cos(a) * s * .3), int(c[1] + np.sin(a) * s * .3)), (int(c[0] + np.cos(a) * s), int(c[1] + np.sin(a) * s)), 215, 2, cv2.LINE_AA) for a in np.arange(8) * np.pi / 4]
                else: cv2.polylines(gl, [np.array([[c[0], c[1] - s], [c[0] + s, c[1]], [c[0], c[1] + s], [c[0] - s, c[1]]])], True, 215, 2, cv2.LINE_AA)
        wear = norm(fbm(TH, TW, 8, 4, 5, 300 + t)); g = gl.astype(np.float32) / 255 * np.clip(1.55 - wear * 1.25, 0, 1); T[..., 0] = blur(g, .5); T[..., 1] = blur(lb.astype(np.float32) / 255, .6); T[..., 2] = np.clip(T[..., 2] + T[..., 1] * .10 - T[..., 0] * .08, 0, 1)
        e = np.minimum(np.arange(TW), np.arange(TW)[::-1])[None] / 26.; v = np.minimum(np.arange(TH), np.arange(TH)[::-1])[:, None] / 26.; T[..., 3] = np.clip(np.exp(-e) * .8 + np.exp(-v) * 1.1 + np.clip(T[..., 2] - .5, 0, 1) * .8 + wear * .30 - .18, 0, 1) * (.5 + .7 * norm(fbm(TH, TW, 24, 12, 4, 400 + t)))
        A[(t // 8) * TH:(t // 8 + 1) * TH, (t % 8) * TW:(t % 8 + 1) * TW] = T
    save('cabin_spines', A)

if __name__ == '__main__':
    J = dict(wood=wood, leather=leather, weave=weave, rug=rug, spines=spines)
    for n in sys.argv[1:] or J: J[n]()

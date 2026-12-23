"""Shared maths for the planet and sky maps: sphere noise, flow tracing, rivers.
Runs with the system python3 (numpy, numba, pillow), not Blender's.

Sphere convention, the same in every shader: p = (cos lat sin lon, sin lat, cos lat cos lon),
u = lon / 360 + 0.5, v = 0 at the north pole. Row 0 of a map is the north pole.
"""
import heapq, math, os
os.environ.setdefault("NUMBA_CACHE_DIR", "/tmp/numba-space")
import numpy as np
from numba import njit, prange
from PIL import Image

F = np.float32
PI = math.pi
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "textures", "space")


# ---------------------------------------------------------------- noise
@njit
def _hash(i, j, k, s):
    n = (i * 374761393 + j * 668265263 + k * 1274126177 + s * 1103515245) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n = ((n ^ (n >> 16)) * 2246822519) & 0xFFFFFFFF
    return (n ^ (n >> 15)) & 0xFFFFFFFF


@njit
def rnd(i, j, k, s):
    return _hash(i, j, k, s) / 4294967296.0


@njit
def _grad(h, x, y, z):
    h = h & 15
    u = x if h < 8 else y
    v = y if h < 4 else (x if (h == 12 or h == 14) else z)
    return (u if (h & 1) == 0 else -u) + (v if (h & 2) == 0 else -v)


@njit(fastmath=True)
def gn(x, y, z, s):
    """Gradient noise, about -1 to 1."""
    fx = math.floor(x); fy = math.floor(y); fz = math.floor(z)
    i = int(fx); j = int(fy); k = int(fz)
    x -= fx; y -= fy; z -= fz
    u = x * x * x * (x * (x * 6 - 15) + 10); v = y * y * y * (y * (y * 6 - 15) + 10); w = z * z * z * (z * (z * 6 - 15) + 10)
    a = _grad(_hash(i, j, k, s), x, y, z); b = _grad(_hash(i + 1, j, k, s), x - 1, y, z)
    c = _grad(_hash(i, j + 1, k, s), x, y - 1, z); d = _grad(_hash(i + 1, j + 1, k, s), x - 1, y - 1, z)
    e = _grad(_hash(i, j, k + 1, s), x, y, z - 1); f = _grad(_hash(i + 1, j, k + 1, s), x - 1, y, z - 1)
    g = _grad(_hash(i, j + 1, k + 1, s), x, y - 1, z - 1); h = _grad(_hash(i + 1, j + 1, k + 1, s), x - 1, y - 1, z - 1)
    a += u * (b - a); c += u * (d - c); e += u * (f - e); g += u * (h - g)
    a += v * (c - a); e += v * (g - e)
    return a + w * (e - a)


@njit(fastmath=True)
def fbm(x, y, z, octaves, s, gain=0.5):
    a = 1.0; t = 0.0; n = 0.0
    for o in range(octaves):
        t += a * gn(x, y, z, s + o * 17); n += a * a; a *= gain
        x = x * 2.03 + 11.3; y = y * 2.03 - 7.1; z = z * 2.03 + 3.7
    return t / math.sqrt(n)


@njit(fastmath=True)
def fbr(x, y, z, octaves, s, gain=0.5):
    """fbm with every octave turned a different way, so no grid can ever show. For patterns that are not stretched."""
    a = 1.0; t = 0.0; n = 0.0
    for o in range(octaves):
        t += a * gn(x, y, z, s + o * 17); n += a * a; a *= gain
        x, y, z = 2.03 * (0.80 * y + 0.60 * z) + 11.3, 2.03 * (-0.80 * x + 0.36 * y - 0.48 * z) - 7.1, 2.03 * (-0.60 * x - 0.48 * y + 0.64 * z) + 3.7
    return t / math.sqrt(n)


@njit(fastmath=True)
def ridged(x, y, z, octaves, s, gain=0.5):
    """Sharp crests, 0 to about 1."""
    a = 1.0; t = 0.0; n = 0.0; w = 1.0
    for o in range(octaves):
        r = 1.0 - abs(gn(x, y, z, s + o * 23)); r *= r
        t += a * r * w; n += a; w = min(1.0, max(0.0, r * 1.6)); a *= gain
        x, y, z = 2.07 * (0.80 * y + 0.60 * z) + 5.2, 2.07 * (-0.80 * x + 0.36 * y - 0.48 * z) + 1.3, 2.07 * (-0.60 * x - 0.48 * y + 0.64 * z) - 8.9
    return t / n


@njit(fastmath=True)
def cells(x, y, z, s):
    """Cell noise: nearest distance, second nearest, and the nearest cell's own random number."""
    i = int(math.floor(x)); j = int(math.floor(y)); k = int(math.floor(z))
    d1 = 9.0; d2 = 9.0; best = 0.0
    for a in range(-1, 2):
        for b in range(-1, 2):
            for c in range(-1, 2):
                ii = i + a; jj = j + b; kk = k + c
                px = ii + rnd(ii, jj, kk, s) - x; py = jj + rnd(ii, jj, kk, s + 1) - y; pz = kk + rnd(ii, jj, kk, s + 2) - z
                d = px * px + py * py + pz * pz
                if d < d1:
                    d2 = d1; d1 = d; best = rnd(ii, jj, kk, s + 3)
                elif d < d2:
                    d2 = d
    return math.sqrt(d1), math.sqrt(d2), best


@njit(fastmath=True)
def sstep(a, b, x):
    t = (x - a) / (b - a)
    t = 0.0 if t < 0 else (1.0 if t > 1 else t)
    return t * t * (3 - 2 * t)


@njit(fastmath=True)
def point(x, y, W, H):
    lon = (x + 0.5) / W * 2 * PI - PI; lat = PI / 2 - (y + 0.5) / H * PI
    c = math.cos(lat)
    return c * math.sin(lon), math.sin(lat), c * math.cos(lon)


def ll(lat, lon):
    a, o = math.radians(lat), math.radians(lon)
    return math.cos(a) * math.sin(o), math.sin(a), math.cos(a) * math.cos(o)


# ---------------------------------------------------------------- flow
@njit(parallel=True, fastmath=True, cache=True)
def flow(W, H, seed, freqs, amps, jets, vort):
    """Wind on the sphere: zonal jets (by latitude), swirling noise with no sources, and whirls.
    vort rows: x, y, z, radius, strength."""
    V = np.zeros((H, W, 3), F)
    e = 0.004
    for y in prange(H):
        for x in range(W):
            px, py, pz = point(x, y, W, H)
            gx = gy = gz = 0.0
            for k in range(len(freqs)):
                f = freqs[k]; a = amps[k] / f; s = seed + k * 101
                gx += a * (gn((px + e) * f, py * f, pz * f, s) - gn((px - e) * f, py * f, pz * f, s))
                gy += a * (gn(px * f, (py + e) * f, pz * f, s) - gn(px * f, (py - e) * f, pz * f, s))
                gz += a * (gn(px * f, py * f, (pz + e) * f, s) - gn(px * f, py * f, (pz - e) * f, s))
            gx /= 2 * e; gy /= 2 * e; gz /= 2 * e
            vx = py * gz - pz * gy; vy = pz * gx - px * gz; vz = px * gy - py * gx
            t = (0.5 - math.asin(max(-1.0, min(1.0, py))) / PI) * (len(jets) - 1)
            i = min(len(jets) - 2, int(t)); u = jets[i] + (jets[i + 1] - jets[i]) * (t - i)
            vx += u * pz; vz -= u * px
            for k in range(vort.shape[0]):
                cx, cy, cz, r, st = vort[k]
                d = (px - cx) ** 2 + (py - cy) ** 2 + (pz - cz) ** 2
                if d < 12 * r * r:
                    w = st * math.exp(-d / (r * r)) + st * 0.25 / (1 + d / (r * r) * 3) * math.exp(-d / (r * r * 5))
                    vx += w * (cy * pz - cz * py); vy += w * (cz * px - cx * pz); vz += w * (cx * py - cy * px)
            V[y, x, 0] = vx; V[y, x, 1] = vy; V[y, x, 2] = vz
    return V


@njit(fastmath=True)
def _samp(V, px, py, pz):
    H, W, _ = V.shape
    u = (math.atan2(px, pz) / (2 * PI) + 0.5) * W - 0.5; v = math.acos(max(-1.0, min(1.0, py))) / PI * H - 0.5
    x0 = int(math.floor(u)); y0 = int(math.floor(v)); fx = u - x0; fy = v - y0
    y1 = min(H - 1, y0 + 1); y0 = max(0, y0); x1 = (x0 + 1) % W; x0 = x0 % W
    a = (1 - fx) * (1 - fy); b = fx * (1 - fy); c = (1 - fx) * fy; d = fx * fy
    return (a * V[y0, x0, 0] + b * V[y0, x1, 0] + c * V[y1, x0, 0] + d * V[y1, x1, 0],
            a * V[y0, x0, 1] + b * V[y0, x1, 1] + c * V[y1, x0, 1] + d * V[y1, x1, 1],
            a * V[y0, x0, 2] + b * V[y0, x1, 2] + c * V[y1, x0, 2] + d * V[y1, x1, 2])


@njit(parallel=True, fastmath=True, cache=True)
def trace(W, H, V, steps, dt):
    """Follow the wind backwards from every pixel. Sampling noise where the air came from gives real filaments."""
    P = np.empty((H, W, 3), F)
    for y in prange(H):
        for x in range(W):
            px, py, pz = point(x, y, W, H)
            for _ in range(steps):
                vx, vy, vz = _samp(V, px, py, pz)
                px -= dt * vx; py -= dt * vy; pz -= dt * vz
                n = 1.0 / math.sqrt(px * px + py * py + pz * pz)
                px *= n; py *= n; pz *= n
            P[y, x, 0] = px; P[y, x, 1] = py; P[y, x, 2] = pz
    return P


@njit(parallel=True, fastmath=True, cache=True)
def traces(W, H, V, dt, marks):
    """The same walk upwind, noting the place at several ages. Big weather lives long and is drawn out;
    small puffs are young and keep their shape. Give each size of noise the place that fits its age."""
    P = np.empty((len(marks), H, W, 3), F)
    for y in prange(H):
        for x in range(W):
            px, py, pz = point(x, y, W, H); m = 0
            for i in range(marks[-1]):
                vx, vy, vz = _samp(V, px, py, pz)
                px -= dt * vx; py -= dt * vy; pz -= dt * vz
                n = 1.0 / math.sqrt(px * px + py * py + pz * pz)
                px *= n; py *= n; pz *= n
                if i + 1 == marks[m]:
                    P[m, y, x, 0] = px; P[m, y, x, 1] = py; P[m, y, x, 2] = pz; m += 1
    return P


# ---------------------------------------------------------------- rivers and erosion
NB = np.array([[-1, 0], [1, 0], [0, -1], [0, 1], [-1, -1], [-1, 1], [1, -1], [1, 1]], np.int64)


@njit(cache=True)
def fill(h, sea):
    """Raise every closed basin so water always finds the sea (priority flood)."""
    H, W = h.shape
    out = np.full((H, W), 1e9, np.float64)
    q = [(0.0, 0)]; q.pop()
    for y in range(H):
        for x in range(W):
            if h[y, x] <= sea or y == 0 or y == H - 1:
                out[y, x] = h[y, x]
    for y in range(H):
        for x in range(W):
            if out[y, x] < 1e8:
                edge = False
                for k in range(8):
                    yy = y + NB[k, 0]
                    if 0 <= yy < H and out[yy, (x + NB[k, 1]) % W] > 1e8: edge = True; break
                if edge: heapq.heappush(q, (out[y, x], y * W + x))
    while len(q) > 0:
        c, i = heapq.heappop(q); y = i // W; x = i % W
        for k in range(8):
            yy = y + NB[k, 0]; xx = (x + NB[k, 1]) % W
            if yy < 0 or yy >= H or out[yy, xx] < 1e8: continue
            v = max(h[yy, xx], c + 1e-6); out[yy, xx] = v
            heapq.heappush(q, (v, yy * W + xx))
    return out


@njit(parallel=True, cache=True)
def receivers(h, sea, coslat):
    H, W = h.shape
    r = np.empty(H * W, np.int32); L = np.empty(H * W, F)
    for y in prange(H):
        for x in range(W):
            i = y * W + x; r[i] = i; L[i] = 1
            if h[y, x] <= sea: continue
            best = 0.0
            for k in range(8):
                yy = y + NB[k, 0]
                if yy < 0 or yy >= H: continue
                xx = (x + NB[k, 1]) % W
                d = math.sqrt(NB[k, 0] ** 2 + (NB[k, 1] * coslat[y]) ** 2); s = (h[y, x] - h[yy, xx]) / d
                if s > best: best = s; r[i] = yy * W + xx; L[i] = d
    return r, L


@njit(cache=True)
def gather(order, r, rain):
    A = rain.copy()
    for n in range(len(order) - 1, -1, -1):
        i = order[n]
        if r[i] != i: A[r[i]] += A[i]
    return A


@njit(cache=True)
def carve(h, order, r, L, A, k, m, lift, cap):
    for n in range(len(order)):
        i = order[n]
        if r[i] == i: continue
        f = k * A[i] ** m / L[i]
        if f > cap: f = cap
        h[i] = (h[i] + lift + f * h[r[i]]) / (1 + f)


def erode(h, sea, steps, k, m=0.45, lift=0.0, refill=4, cap=6.0):
    H, W = h.shape
    lat = (0.5 - (np.arange(H) + 0.5) / H) * PI; c = np.maximum(np.cos(lat), 0.08).astype(F)
    rain = np.repeat(c[:, None], W, 1).astype(np.float64).ravel() * (4096.0 / W) ** 2
    A = r = None
    for s in range(steps):
        g = fill(h, sea) if s % refill == 0 else h
        r, L = receivers(g, sea, c); order = np.argsort(g.ravel(), kind="stable")
        A = gather(order, r, rain); hh = h.astype(np.float64).ravel(); carve(hh, order, r, L, A, k, m, lift, cap); h = hh.reshape(H, W)
    g = fill(h, sea); r, L = receivers(g, sea, c); A = gather(np.argsort(g.ravel(), kind="stable"), r, rain)
    return h.astype(F), A.reshape(H, W).astype(F), g.astype(F)


# ---------------------------------------------------------------- pictures
def srgb(x):
    x = np.clip(x, 0, 1); return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


def lin(hexes):
    v = np.array([int(hexes[i:i + 2], 16) / 255 for i in (1, 3, 5)]); return np.where(v <= 0.04045, v / 12.92, ((v + 0.055) / 1.055) ** 2.4)


def ramp(x, stops):
    """Colour ramp in linear light. stops: [(position, '#hex'), ...]"""
    p = np.array([s[0] for s in stops]); c = np.array([lin(s[1]) for s in stops])
    return np.stack([np.interp(x, p, c[:, i]) for i in range(3)], -1).astype(F)


def mix(a, b, t):
    return a + (b - a) * (t[..., None] if np.ndim(a) == 3 and np.ndim(t) == 2 else t)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def save(name, rgb, colour=True, q=91):
    """colour: linear colours stored as sRGB. Otherwise raw 0..1 data."""
    os.makedirs(OUT, exist_ok=True)
    a = srgb(rgb) if colour else np.clip(rgb, 0, 1)
    a = (a * 255 + np.random.default_rng(1).random(a.shape, F) * 0.999).astype(np.uint8)
    path = os.path.join(OUT, name); im = Image.fromarray(a)
    im.save(path) if name.endswith(".png") else im.save(path, quality=q, subsampling=0)
    print(f"{name} {a.shape[1]}x{a.shape[0]} {os.path.getsize(path) / 1e6:.1f} MB", flush=True)

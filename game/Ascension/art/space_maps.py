"""Paints every planet and sky map for SpaceView.
    python3 art/space_maps.py all 4096        (or: neptune living clouds ice ember giant bands detail rings)
Everything is made from flow, erosion and noise; nothing is a photograph.
"""
import json, sys, time
import numpy as np
from numba import njit, prange
import space_lib as S
from space_lib import F, PI, fbm, fbr, gn, ridged, cells, sstep, point, rnd, ramp, mix, smooth, save, ll


# ------------------------------------------------------------------ Neptune
@njit(parallel=True, fastmath=True)
def _neptune(PP, spots):
    _, H, W, _ = PP.shape; P = PP[2]
    out = np.empty((H, W, 3), F)
    for y in prange(H):
        for x in range(W):
            qx, qy, qz = point(x, y, W, H); px = P[y, x, 0]; py = P[y, x, 1]; pz = P[y, x, 2]
            lat = math_asin(qy); la = math_asin(py)
            # quiet haze bands, read from where the air came from so their edges curl
            tone = 0.5 + 0.17 * np.sin(la * 7.0 + 0.8) + 0.12 * np.sin(la * 17.0 + 1.9 * gn(px * 1.3, py * 1.3, pz * 1.3, 5))
            tone += 0.20 * fbm(px * 3.0, py * 15.0, pz * 3.0, 6, 11) + 0.10 * fbm(px * 14, py * 60, pz * 14, 4, 12)
            # high white cirrus: broad sheets first, then broken into fibres along the wind
            ax = PP[0, y, x, 0]; ay = PP[0, y, x, 1]; az = PP[0, y, x, 2]; bx = PP[1, y, x, 0]; by = PP[1, y, x, 1]; bz = PP[1, y, x, 2]
            sheet = fbm(px * 2.3 + 4, py * 7.5, pz * 2.3, 4, 21)
            belt = 0.55 * np.exp(-((lat + 0.52) / 0.20) ** 2) + 0.42 * np.exp(-((lat - 0.42) / 0.17) ** 2) + 0.30 * np.exp(-((lat + 0.05) / 0.10) ** 2) + 0.25 * np.exp(-((lat + 1.02) / 0.10) ** 2)
            fibre = 0.5 + 0.44 * fbm(bx * 7, by * 46, bz * 7, 4, 31, 0.62) + 0.36 * fbm(ax * 30, ay * 170, az * 30, 5, 33, 0.66)
            puff = fbm(ax * 40, ay * 96, az * 40, 5, 41, 0.66)
            c = sstep(0.06, 0.86, sheet * 1.20 + belt * 0.95 - 0.06 + 0.55 * (fibre - 0.5)) * (0.12 + 1.02 * sstep(0.22, 0.95, fibre + 0.12 * puff)) * (0.84 + 0.50 * puff)
            thin = sstep(0.42, 1.10, fibre + sheet * 0.50) * 0.22
            dark = 0.0
            for k in range(spots.shape[0]):
                cx, cy, cz, r, st = spots[k]
                d = np.sqrt((qx - cx) ** 2 + ((qy - cy) * 1.7) ** 2 + (qz - cz) ** 2) / r
                n = 0.16 * fbm(px * 6, py * 6, pz * 6, 3, 51)
                dark = max(dark, st * (1 - sstep(0.55, 1.12, d + n)))
                # bright companion hugging the poleward edge
                if qy < cy:
                    e = np.exp(-((d - 1.10) / 0.13) ** 2) * sstep(0.1, 0.9, (cy - qy) * 1.7 / r)
                    c = max(c, e * st * (0.35 + 0.8 * sstep(0.2, 1.0, fibre + 0.25 * puff)))
            c = c * (1 - 0.92 * dark)
            out[y, x, 0] = tone; out[y, x, 1] = max(c, 0.0) + thin * (1 - dark); out[y, x, 2] = dark
    return out


@njit(fastmath=True)
def math_asin(v):
    return np.arcsin(max(-1.0, min(1.0, v)))


def neptune(W):
    H = W // 2
    jets = np.array([0.0, 0.5, 0.95, 0.75, 0.1, -0.7, -1.15, -1.2, -0.75, 0.05, 0.75, 1.0, 0.55, 0.0]) * 0.55
    spots = np.array([[*ll(-21, 38), 0.22, 1.0], [*ll(-54, -60), 0.085, 0.8], [*ll(24, -118), 0.07, 0.55]])
    v = [[*ll(-21, 38), 0.21, -2.6], [*ll(-54, -60), 0.09, -2.6], [*ll(24, -118), 0.08, 2.4]]
    r = np.random.default_rng(8)
    for _ in range(26):
        la = r.uniform(-62, 62); v.append([*ll(la, r.uniform(-180, 180)), r.uniform(0.03, 0.075), np.sign(la) * r.uniform(1.0, 2.6)])
    V = S.flow(1536, 768, 77, np.array([2.5, 6.0, 13.0, 27.0]), np.array([0.09, 0.085, 0.075, 0.06]), jets, np.array(v))
    P = S.traces(W, H, V, 0.014, np.array([5, 26, 90]))
    save("neptune.jpg", _neptune(P, spots), colour=False, q=92)


# ------------------------------------------------------------------ the banded giant
@njit(parallel=True, fastmath=True)
def _giant(P, T):
    H, W, _ = P.shape
    out = np.empty((H, W, 2), F); n = len(T) - 1
    for y in prange(H):
        for x in range(W):
            px = P[y, x, 0]; py = P[y, x, 1]; pz = P[y, x, 2]
            la = math_asin(py) / PI + 0.5
            la += 0.0035 * fbm(px * 3, py * 9, pz * 3, 4, 3) + 0.0016 * fbm(px * 16, py * 60, pz * 16, 4, 4)
            t = max(0.0, min(0.99999, la)) * n; i = int(t); f = t - i
            v = T[i] + (T[i + 1] - T[i]) * f
            fine = fbm(px * 5, py * 95, pz * 5, 6, 7)
            out[y, x, 0] = v + 0.085 * fine
            out[y, x, 1] = 0.5 + 0.42 * fbm(px * 3, py * 48, pz * 3, 6, 9)
    return out


def giant(W):
    H = W // 2; r = np.random.default_rng(21)
    n = 34; j = r.uniform(-1, 1, n) * np.where(np.arange(n) % 2 == 0, 1, -1); j = np.abs(j) * np.where(np.arange(n) % 2 == 0, 1, -1); j[0] = j[-1] = 0
    j *= 0.95 * np.sin(np.linspace(0, PI, n)) ** 0.5
    v = [[*ll(-19, -30), 0.15, 3.2], [*ll(31, 80), 0.07, -3.0], [*ll(-37, 120), 0.06, 3.0], [*ll(-37, 138), 0.05, 3.0], [*ll(-38, 158), 0.055, 3.0]]
    for _ in range(90):
        la = r.uniform(-72, 72); v.append([*ll(la, r.uniform(-180, 180)), r.uniform(0.010, 0.032), r.choice([-1, 1]) * r.uniform(1.2, 3.4)])
    V = S.flow(2048, 1024, 91, np.array([3.0, 8.0, 19.0, 41.0]), np.array([0.030, 0.045, 0.070, 0.070]), j, np.array(v))
    P = S.trace(W, H, V, 110, 0.014)
    m = 96; q = np.linspace(0, 1, m); T = np.zeros(m)
    for f, a in ((5, 0.30), (11, 0.26), (23, 0.16), (41, 0.10)): T += a * np.sin(q * f * PI + r.uniform(0, 6))
    T = (T - T.min()) / (T.max() - T.min())
    k = _giant(P, T); t = np.clip(k[..., 0], 0, 1); d = k[..., 1]
    col = ramp(t, [(0, "#4a382f"), (0.16, "#7a5640"), (0.32, "#a98363"), (0.46, "#cdb08a"), (0.60, "#e6d6b8"), (0.72, "#d9b894"), (0.86, "#b7886a"), (1, "#8a6555")])
    lat = np.abs(np.linspace(1, -1, H))[:, None]
    pole = ramp(np.clip(t * 0.8 + 0.1, 0, 1), [(0, "#2f3a44"), (0.5, "#6b7a80"), (1, "#a3aca6")])
    col = mix(col, pole, np.repeat(S.smooth(0.52, 0.92, lat), W, 1).astype(F) * 0.85)
    col *= (0.72 + 0.56 * d)[..., None]
    # the great storm keeps a warmer heart
    g = np.exp(-(_dist(W, H, ll(-19, -30)) / 0.135) ** 4).astype(F); col = mix(col, col * np.array([1.12, 0.66, 0.46], F), g * 0.75)
    save("giant.jpg", col, q=91)


@njit(parallel=True, fastmath=True)
def _dist(W, H, c):
    out = np.empty((H, W), F)
    for y in prange(H):
        for x in range(W):
            a, b, d = point(x, y, W, H); out[y, x] = np.sqrt((a - c[0]) ** 2 + ((b - c[1]) * 1.5) ** 2 + (d - c[2]) ** 2)
    return out


# ------------------------------------------------------------------ the living world: land, rivers, sea
@njit(parallel=True, fastmath=True)
def _land(W, H):
    out = np.empty((H, W), F)
    for y in prange(H):
        for x in range(W):
            p0, p1, p2 = point(x, y, W, H)
            wx = 0.42 * fbr(p0 * 1.6, p1 * 1.6, p2 * 1.6, 5, 401); wy = 0.42 * fbr(p0 * 1.6 + 9, p1 * 1.6, p2 * 1.6, 5, 402); wz = 0.42 * fbr(p0 * 1.6, p1 * 1.6 + 9, p2 * 1.6, 5, 403)
            a = p0 + wx; b = p1 + wy; c = p2 + wz
            cont = fbr(a * 1.25 + 2.1, b * 1.25, c * 1.25 - 1.0, 7, 410, 0.52)
            # mountain chains follow the seams between plates
            d1, d2, _ = cells(a * 1.7 + 3, b * 1.7, c * 1.7, 420); seam = np.exp(-((d2 - d1) / 0.13) ** 2)
            m = ridged(a * 4.2, b * 4.2, c * 4.2, 7, 430)
            h = cont * 0.62 - 0.045 + seam * (0.05 + 0.30 * m) * sstep(-0.25, 0.2, cont) + 0.075 * m * sstep(-0.05, 0.35, cont)
            h += 0.030 * fbr(p0 * 22, p1 * 22, p2 * 22, 6, 440)
            # island arcs out at sea
            h += 0.16 * seam * ridged(p0 * 9, p1 * 9, p2 * 9, 5, 450) * (1 - sstep(-0.3, 0.05, cont))
            out[y, x] = h
    return out


def up2(a):
    """Twice the size, smooth, wrapping round the globe."""
    from PIL import Image
    H, W = a.shape; e = np.concatenate([a[:, -8:], a, a[:, :8]], 1).astype(F)
    b = np.asarray(Image.fromarray(e, "F").resize((e.shape[1] * 2, H * 2), Image.BICUBIC)); return b[:, 16:-16].copy()


def blur(a, n):
    """Quick soft blur: shrink and grow. Wraps round the globe."""
    from PIL import Image
    H, W = a.shape; e = np.concatenate([a[:, -4 * n:], a, a[:, :4 * n]], 1).astype(F)
    s = Image.fromarray(e, "F").resize((e.shape[1] // n, H // n), Image.BOX).resize((e.shape[1], H), Image.BICUBIC)
    return np.asarray(s)[:, 4 * n:-4 * n].copy()


@njit(parallel=True, fastmath=True)
def _n(W, H, f, fy, o, s):
    out = np.empty((H, W), F)
    for y in prange(H):
        for x in range(W):
            a, b, c = point(x, y, W, H); out[y, x] = fbr(a * f, b * f, c * f, o, s) if f == fy else fbm(a * f, b * fy, c * f, o, s)
    return out


def living(W):
    H = W // 2; t = time.time()
    h = _land(W // 2, H // 2); h, A, g = S.erode(h, 0.0, 14, 0.020, lift=0.0009, refill=5)
    print("  rivers", round(time.time() - t), "s", flush=True)
    h = up2(h) + 0.0045 * _n(W, H, 90, 90, 5, 460) * smooth(0.0, 0.1, up2(h)); h, A, g = S.erode(h, 0.0, 3, 0.022, refill=9)
    print("  fine rivers", round(time.time() - t), "s", flush=True)
    land = h > 0; coast = blur(land.astype(F), 16); near = blur(land.astype(F), 6)
    la = np.log10(np.maximum(A, 1)); river = smooth(2.35, 4.0, la) * land; wet = blur(smooth(1.6, 3.6, la) * land, 5); wet2 = blur(smooth(2.4, 4.2, la) * land, 14)
    lat = np.linspace(PI / 2, -PI / 2, H)[:, None]; n1 = _n(W, H, 5, 5, 6, 470); n2 = _n(W, H, 40, 40, 5, 471); n3 = _n(W, H, 150, 150, 4, 472)
    alt = np.clip(h, 0, 1); gy, gx = np.gradient(h); steep = np.clip(np.hypot(gx, gy) * (W / 4096.0) * 95, 0, 1); val = smooth(0.7, 2.6, la) * land; dune = _n(W, H, 300, 300, 3, 473)
    # rain: wet belt on the equator, dry belts, wetter near coasts and rivers, dry behind high ground
    rain = 0.12 + 0.62 * np.exp(-(lat / 0.24) ** 2) + 0.46 * np.exp(-((np.abs(lat) - 0.86) / 0.28) ** 2) + 0.55 * (1 - smooth(0.5, 1.0, coast)) + 1.15 * wet + 1.0 * wet2 + 0.28 * n1 - 0.9 * alt
    dry = ramp(np.clip(0.5 + 0.8 * n1 + 0.35 * n2, 0, 1), [(0, "#57402f"), (0.25, "#7d5a42"), (0.5, "#a37e5c"), (0.75, "#c4a47e"), (1, "#e0caa6")])
    mid = ramp(np.clip(0.5 + 0.9 * n2 + 0.4 * n1, 0, 1), [(0, "#4a3524"), (0.5, "#725839"), (1, "#957a4f")])
    lush = ramp(np.clip(0.5 + 0.8 * n2 + 0.5 * n3, 0, 1), [(0, "#22300f"), (0.4, "#3f561c"), (0.75, "#64802f"), (1, "#93a352")])
    col = mix(dry, mid, smooth(0.20, 0.50, rain + 0.12 * n2)); col = mix(col, lush, smooth(0.40, 0.80, rain + 0.30 * n2 + 0.16 * n3 + 0.12 * val))
    col = col * (1 + 0.22 * n3 + 0.15 * dune - 0.26 * val + 0.55 * np.clip((h - blur(h, 6)) * 26, -0.5, 0.6))[..., None]
    rock = ramp(np.clip(0.5 + n3 + 0.5 * n2, 0, 1), [(0, "#2e2622"), (0.6, "#5b4a40"), (1, "#83705f")]); col = mix(col, rock, np.clip(smooth(0.20, 0.42, alt + 0.05 * n2) + 0.75 * smooth(0.25, 0.9, steep), 0, 1))
    # sea: deep teal, brighter over the shelves, silt fans at the river mouths
    dep = np.clip(-h, 0, 1); shelf = (np.exp(-dep / 0.020) * 0.62 + near * 0.16) * np.clip(0.62 + 1.1 * n1 + 0.5 * n2, 0.12, 1.25)
    sea = ramp(np.clip(shelf + 0.10 * n1, 0, 1), [(0, "#021a22"), (0.22, "#052a33"), (0.5, "#0a434a"), (0.78, "#166664"), (1, "#38877a")])
    mouth = blur(np.where(~land, 0, smooth(3.0, 4.6, la)), 10) * 3.2; silt = np.clip(mouth * (0.55 + 0.9 * _n(W, H, 60, 60, 5, 480)), 0, 1) * np.exp(-dep / 0.05)
    sea = mix(sea, np.broadcast_to(S.lin("#8a7a45").astype(F), sea.shape) * 0.55 + sea * 0.45, np.clip(silt, 0, 0.8))
    col = np.where(land[..., None], col, sea)
    col = mix(col, np.broadcast_to(S.lin("#0b3d44").astype(F), col.shape), np.clip(river * 0.85, 0, 1))
    # polar ice and high snow
    ice = smooth(1.16, 1.30, np.abs(lat) + 0.12 * n1 + 0.05 * n2); snow = smooth(0.47, 0.60, alt + 0.24 * smooth(0.6, 1.2, np.abs(lat)) + 0.07 * n2 + 0.05 * n3) * land
    white = ramp(np.clip(0.6 + 0.5 * n2, 0, 1), [(0, "#9fb0b6"), (0.6, "#d6dcdc"), (1, "#f2f0ea")]); col = mix(col, white, np.clip(ice + snow, 0, 1))
    save("living.jpg", col, q=90)
    hh = np.where(land, np.clip(alt, 0, 0.62) / 0.62, 0) ** 0.75
    water = np.clip((~land) * 1.0 + river * 0.8, 0, 1) * (1 - ice); life = np.clip(smooth(0.45, 0.95, rain + 0.15 * n2) * land + 0.9 * np.exp(-((dep - 0.006) / 0.010) ** 2) * ~land * near * 1.4, 0, 1) * (1 - ice)
    save("living_data.jpg", np.stack([hh, water, life], -1), colour=False, q=88)
    # useful places for the survey: big river mouths, on the coast
    out = []; k = np.where((~land) & (np.abs(lat) < 1.0), np.maximum(blur(np.where(land, A, 0), 4), 0), 0)
    for _ in range(14):
        i = int(np.argmax(k)); y, x = divmod(i, W)
        if k[y, x] <= 0: break
        out.append({"kind": "delta", "lat": round(90 - (y + .5) / H * 180, 2), "lon": round((x + .5) / W * 360 - 180, 2)})
        yy, xx = np.ogrid[:H, :W]; k = np.where((yy - y) ** 2 + np.minimum(abs(xx - x), W - abs(xx - x)) ** 2 < (W / 22) ** 2, 0, k)
    json.dump(out, open(S.OUT + "/living_places.json", "w"), indent=0); print("  deltas", out[:4])


# ------------------------------------------------------------------ the living world: clouds
@njit(parallel=True, fastmath=True)
def _clouds(P, storms):
    _, H, W, _ = P.shape
    out = np.empty((H, W, 3), F)
    for y in prange(H):
        for x in range(W):
            qx, qy, qz = point(x, y, W, H)
            a, b, c = P[0, y, x, 0], P[0, y, x, 1], P[0, y, x, 2]             # just formed
            d, e, f = P[1, y, x, 0], P[1, y, x, 1], P[1, y, x, 2]             # hours
            g, h, i = P[2, y, x, 0], P[2, y, x, 1], P[2, y, x, 2]             # a day
            j, k, l = P[3, y, x, 0], P[3, y, x, 1], P[3, y, x, 2]             # days
            lat = math_asin(qy); al = abs(lat)
            wet = 0.30 * np.exp(-((lat - 0.05) / 0.15) ** 2) - 0.34 * np.exp(-((al - 0.42) / 0.16) ** 2) + 0.26 * np.exp(-((al - 0.88) / 0.26) ** 2) - 0.10
            big = fbr(j * 1.9, k * 1.9, l * 1.9, 3, 601, 0.60); mid = fbr(g * 7.0, h * 7.0, i * 7.0, 3, 611, 0.62)
            small = fbr(d * 30, e * 30, f * 30, 3, 621, 0.64); tiny = fbr(a * 120, b * 120, c * 120, 4, 631, 0.66)
            rough = 0.50 * mid + 0.30 * small + 0.21 * tiny
            m = 0.92 * big + rough + wet
            low = sstep(-0.02, 0.80, m)
            # fields of small cumulus and broken decks over open sea, thinning at their edges
            reg = sstep(-0.10, 0.45, fbr(g * 2.6 + 7, h * 2.6, i * 2.6, 4, 641)); d1, d2, r = cells(d * 66, e * 66, f * 66, 651); d3, d4, r2 = cells(a * 150 + 3, b * 150, c * 150, 661)
            puff = sstep(0.30, 0.85, 1.04 - d1 * 1.12 + 0.30 * tiny + 0.35 * mid) * 0.62 + sstep(0.40, 0.90, 1.0 - d3 * 1.1 + 0.25 * mid) * 0.30
            cu = puff * reg * (1 - sstep(0.35, 0.8, low)) * (0.55 + 0.45 * r)
            # high ice cloud blown into long streaks
            streak = 0.7 * fbm(g * 9, h * 34, i * 9, 5, 671, 0.62) + 0.4 * fbr(g * 26, h * 26, i * 26, 4, 675, 0.62); cir = sstep(0.05, 0.95, streak + 0.60 * big + 0.10) * 0.55
            storm = 0.0; eye = 1.0
            for n in range(storms.shape[0]):
                cx, cy, cz, rr, st = storms[n]; dd = np.sqrt((qx - cx) ** 2 + (qy - cy) ** 2 + (qz - cz) ** 2) / rr
                if dd < 3.0:
                    ex = cz; ez = -cx; el = np.sqrt(ex * ex + ez * ez); ex /= el; ez /= el; nx = cy * ez; ny = cz * ex - cx * ez; nz = -cy * ex
                    th = np.arctan2((qx - cx) * nx + (qy - cy) * ny + (qz - cz) * nz, (qx - cx) * ex + (qz - cz) * ez); sg = 1.0 if cy > 0 else -1.0
                    turn = th * sg + 3.4 * np.log(dd + 0.10) + 0.9 * mid                      # rain bands winding in
                    arm = 0.50 + 0.26 * np.cos(2 * turn + 0.6) + 0.20 * np.cos(3 * turn + 2.1 + n) + 0.12 * np.cos(7 * turn + 1.0) + 0.34 * mid + 0.30 * small + 0.20 * tiny
                    ey = 1 - np.exp(-(dd / 0.055) ** 4); wall = np.exp(-((dd - 0.16) / 0.15) ** 2) * (0.90 + 0.16 * small)
                    disc = np.exp(-(dd / (0.50 + 0.72 * max(0.0, arm))) ** 2.6); storm = max(storm, max(wall, disc * (0.10 + 1.0 * sstep(0.14 - 0.25 * np.exp(-dd * 3), 0.86, arm))) * ey * st)
                    low = low * (1 - 0.72 * np.exp(-((dd - 1.45) / 0.45) ** 2)); cir = max(cir * (1 - 0.8 * np.exp(-(dd / 1.1) ** 4)), 0.62 * np.exp(-((dd - 0.95) / 0.55) ** 2) * sstep(0.1, 0.9, arm) * st); eye = min(eye, ey if dd < 0.3 else 1.0)
            den = max(low * (0.80 + 0.34 * small + 0.26 * tiny) * eye, max(cu * eye, storm))
            out[y, x, 0] = min(1.0, max(0.0, den)); out[y, x, 1] = min(1.0, max(0.0, cir * eye)); out[y, x, 2] = min(1.0, max(0.0, low * sstep(0.2, 0.9, m) * 0.75 + storm * 0.85))
    return out


STORMS = [(17, -34, 0.20, 1.0), (-15, 62, 0.15, 0.95), (21, 118, 0.17, 1.0), (-18, -118, 0.14, 0.9), (13, -158, 0.10, 0.8)]


def clouds(W):
    H = W // 2; r = np.random.default_rng(5); v = []; st = []
    for la, lo, rr, s in STORMS:
        v.append([*ll(la, lo), rr * 0.60, np.sign(la) * 7.5]); st.append([*ll(la, lo), rr, s])
    for _ in range(22):                                                     # travelling lows in the stormy belts
        sg = r.choice([-1, 1]); v.append([*ll(sg * r.uniform(36, 66), r.uniform(-180, 180)), r.uniform(0.09, 0.20), sg * r.uniform(2.4, 4.8)])
    jets = np.array([0, 0.2, 0.7, 0.95, 0.5, -0.25, -0.55, -0.55, -0.25, 0.5, 0.95, 0.7, 0.2, 0]) * 0.45
    fr = np.array([2.2, 5.0, 11.0, 24.0])
    V = S.flow(1536, 768, 33, fr, np.array([0.15, 0.20, 0.15, 0.09]), jets, np.array(v)); P = S.traces(W, H, V, 0.013, np.array([3, 9, 24, 74]))
    save("living_clouds.jpg", _clouds(P, np.array(st)), colour=False, q=90)


# ------------------------------------------------------------------ the ice moon
@njit(parallel=True, fastmath=True)
def _ice(W, H, L):
    out = np.empty((H, W, 4), F)
    for y in prange(H):
        for x in range(W):
            a, b, c = point(x, y, W, H)
            wx = fbm(a * 3, b * 3, c * 3, 5, 701); wy = fbm(a * 3 + 7, b * 3, c * 3, 5, 702); wz = fbm(a * 3, b * 3 + 7, c * 3, 5, 703)
            p = a + 0.055 * wx; q = b + 0.055 * wy; s = c + 0.055 * wz
            h = 0.5 + 0.075 * fbm(a * 5, b * 5, c * 5, 6, 710, 0.45); rust = 0.0; blue = 0.0
            jit = 0.006 * fbm(a * 40, b * 40, c * 40, 4, 720)
            for k in range(L.shape[0]):                                      # long cracks: circles cut across the globe
                nx, ny, nz, off, w, dep, kind, m0x, m0y, m0z, ext = L[k]
                along = p * m0x + q * m0y + s * m0z
                if along < ext: continue
                fade = sstep(ext, ext + 0.12, along)
                d = abs(p * nx + q * ny + s * nz - off + jit) / w
                if d > 9: continue
                ridge = np.exp(-((d - 1.0) / 0.42) ** 2); cut = np.exp(-(d / 0.5) ** 2)     # double ridge with a trough
                h += dep * fade * (0.55 * ridge - 0.85 * cut)
                stain = np.exp(-(d / 2.4) ** 1.3) * fade * (0.80 + 0.45 * fbm(a * 7, b * 7, c * 7, 4, 730 + k % 5))
                if kind > 0.5: rust = max(rust, stain * min(1.0, dep * 9))
                else: blue = max(blue, stain * min(1.0, dep * 9))
            for k in range(3):                                               # plates broken again and again
                f = (5.5, 15.0, 38.0)[k]; g = (0.05, 0.030, 0.018)[k]
                d1, d2, r = cells(p * f + 0.25 * wx, q * f + 0.25 * wy, s * f + 0.25 * wz, 740 + k * 7); e = d2 - d1; cr = np.exp(-(e / (0.05 + 0.02 * k)) ** 2)
                h -= g * 1.6 * cr; h += g * (r - 0.5) * 0.7; blue = max(blue, cr * (0.50 - 0.12 * k) * sstep(-0.3, 0.3, wx)); rust = max(rust, cr * 0.42 * sstep(0.0, 0.45, wy + 0.2 * r))
            ch = sstep(0.16, 0.42, fbm(a * 2.3 + 5, b * 2.3, c * 2.3, 5, 760))    # places where the ice melted and froze again
            d1, d2, r = cells(a * 60, b * 60, c * 60, 770); h += ch * 0.055 * ((r - 0.5) * sstep(0.02, 0.25, d2 - d1) - 0.3 + 0.5 * fbm(a * 90, b * 90, c * 90, 4, 780)); rust = max(rust, ch * 0.30 * (0.5 + 0.9 * r))
            for k in range(2):                                                # a few bright young craters
                f = (7.0, 19.0)[k]; d1, d2, r = cells(a * f, b * f, c * f, 790 + k)
                if r > 0.93 - 0.02 * k:
                    d = d1 / (0.10 + 0.10 * (r - 0.9) * 10)
                    if d < 4: h += (0.05, 0.03)[k] * (np.exp(-((d - 1) / 0.25) ** 2) - 1.1 * np.exp(-(d / 0.8) ** 4)); blue *= 1 - 0.7 * np.exp(-d * 0.7); rust *= 1 - 0.8 * np.exp(-d * 0.6)
            h += 0.010 * fbm(a * 70, b * 70, c * 70, 5, 795)
            out[y, x, 0] = h; out[y, x, 1] = rust; out[y, x, 2] = blue; out[y, x, 3] = fbm(a * 4, b * 4, c * 4, 6, 799)
    return out


def ice(W):
    H = W // 2; r = np.random.default_rng(12); L = []
    for k in range(230):
        n = r.normal(size=3); n /= np.linalg.norm(n); off = r.uniform(-0.75, 0.75) if k > 40 else r.uniform(-0.25, 0.25)
        m = r.normal(size=3); m -= n * (m @ n); m /= np.linalg.norm(m); big = k < 46
        L.append([*n, off, r.uniform(0.0026, 0.0060) if big else r.uniform(0.0009, 0.0024), r.uniform(0.06, 0.12) if big else r.uniform(0.02, 0.06), float(r.random() < 0.62), *m, r.uniform(-1.0, 0.25) if big else r.uniform(-0.1, 0.8)])
    k = _ice(W, H, np.array(L)); h, ru, bl, n = (k[..., i] for i in range(4))
    base = ramp(np.clip(0.5 + 0.55 * n + 1.1 * (h - 0.5), 0, 1), [(0, "#9fb4c4"), (0.35, "#c6d4dc"), (0.7, "#e4eaec"), (1, "#fbfaf6")])
    col = mix(base, ramp(np.clip(bl, 0, 1), [(0, "#b9cdd8"), (0.5, "#6f9fba"), (1, "#2f6487")]), np.clip(bl * 1.15, 0, 0.92))
    col = mix(col, ramp(np.clip(ru, 0, 1), [(0, "#c9a88c"), (0.45, "#a06a47"), (1, "#5e2f1c")]), np.clip(ru * 1.05, 0, 0.92))
    save("ice.jpg", col, q=90); save("ice_height.png" if False else "ice_height.jpg", np.repeat(np.clip((h - 0.2) / 0.6, 0, 1)[..., None], 3, 2), colour=False, q=90)


# ------------------------------------------------------------------ the ember world
@njit(parallel=True, fastmath=True)
def _ember(W, H, vol):
    out = np.empty((H, W, 3), F)
    for y in prange(H):
        for x in range(W):
            a, b, c = point(x, y, W, H)
            wx = fbr(a * 2.2, b * 2.2, c * 2.2, 5, 801); wy = fbr(a * 2.2 + 5, b * 2.2, c * 2.2, 5, 802); wz = fbr(a * 2.2, b * 2.2 + 5, c * 2.2, 5, 803)
            p = a + 0.13 * wx; q = b + 0.13 * wy; s = c + 0.13 * wz
            h = 0.30 + 0.20 * fbr(p * 1.7, q * 1.7, s * 1.7, 7, 810) + 0.12 * ridged(p * 5, q * 5, s * 5, 7, 820) + 0.02 * fbr(a * 60, b * 60, c * 60, 4, 825)
            crack = 0.0
            for k in range(3):
                f = (3.4, 8.5, 21.0)[k]; d1, d2, r = cells(p * f + 0.4 * wx, q * f + 0.4 * wy, s * f + 0.4 * wz, 830 + k * 5); e = np.exp(-((d2 - d1) / (0.030, 0.034, 0.05)[k]) ** 2)
                on = sstep((0.02, 0.10, 0.12)[k], (0.35, 0.42, 0.5)[k], fbr(a * 2.6, b * 2.6, c * 2.6, 4, 840 + k)); crack = max(crack, e * on * (1.0, 0.8, 0.55)[k]); h -= 0.05 * e
            vent = 0.0
            for k in range(vol.shape[0]):
                vx, vy, vz, rr, st = vol[k]; d = np.sqrt((a - vx) ** 2 + (b - vy) ** 2 + (c - vz) ** 2) / rr
                if d < 5: h += st * (np.exp(-d * 1.5) * 0.30 - 0.22 * np.exp(-(d / 0.16) ** 2)); vent = max(vent, np.exp(-(d / 0.13) ** 2)); crack = max(crack, 0.0)
            out[y, x, 0] = h; out[y, x, 1] = crack; out[y, x, 2] = vent
    return out


@njit(parallel=True, fastmath=True)
def _lobes(W, H):
    """Old lava flows lying over one another."""
    out = np.empty((H, W), F)
    for y in prange(H):
        for x in range(W):
            a, b, c = point(x, y, W, H); t = 0.0
            for k in range(3):
                f = (6.0, 14.0, 33.0)[k]; wx = fbr(a * f * 0.7, b * f * 0.7, c * f * 0.7, 4, 870 + k); wy = fbr(a * f * 0.7 + 4, b * f * 0.7, c * f * 0.7, 4, 880 + k)
                d1, d2, r = cells(a * f + wx * 1.1, b * f + wy * 1.1, c * f - wx * 1.1, 890 + k * 5); t += (0.45, 0.33, 0.22)[k] * (r * 0.72 + 0.28 * sstep(0.0, 0.30, d2 - d1))
            out[y, x] = t
    return out


@njit(parallel=True, fastmath=True)
def wander(a, amp):
    """Shift a picture about by a few pixels of noise so ruler-straight steps turn into natural bends."""
    H, W = a.shape; out = np.empty((H, W), F)
    for y in prange(H):
        for x in range(W):
            p, q, r = point(x, y, W, H); f = W / 26.0; u = x + amp * fbm(p * f, q * f, r * f, 3, 861); v = y + amp * fbm(p * f + 5, q * f, r * f, 3, 862)
            x0 = int(np.floor(u)); y0 = int(np.floor(v)); fx = u - x0; fy = v - y0; y1 = min(H - 1, max(0, y0 + 1)); y0 = min(H - 1, max(0, y0))
            out[y, x] = (a[y0, x0 % W] * (1 - fx) + a[y0, (x0 + 1) % W] * fx) * (1 - fy) + (a[y1, x0 % W] * (1 - fx) + a[y1, (x0 + 1) % W] * fx) * fy
    return out


def ember(W):
    H = W // 2; r = np.random.default_rng(31); vol = np.array([[*ll(np.degrees(np.arcsin(r.uniform(-0.9, 0.9))), r.uniform(-180, 180)), r.uniform(0.05, 0.17), r.uniform(0.5, 1.2)] for _ in range(34)])
    k = _ember(W // 2, H // 2, vol); h = k[..., 0]; h, A, g = S.erode(h, 0.235, 5, 0.012, refill=5)
    k = _ember(W, H, vol); hh = up2(h) * 0.6 + k[..., 0] * 0.4
    # lava runs downhill from the vents: feed the river maths with vents instead of rain
    lat = (0.5 - (np.arange(H // 2) + 0.5) / (H // 2)) * PI; cl = np.maximum(np.cos(lat), 0.08).astype(F)
    rain = np.zeros(H * W // 4); vs = np.maximum(k[::2, ::2, 2], 0); rain[:] = (vs * 14).ravel(); rain += (k[::2, ::2, 1].ravel() > 0.75) * 0.05
    rc, _ = S.receivers(g.astype(np.float64), 0.235, cl); flow = S.gather(np.argsort(g.ravel(), kind="stable"), rc, rain).reshape(H // 2, W // 2).astype(F)
    fl = np.clip(wander(blur(up2(np.clip(np.log10(np.maximum(flow, 1e-3)) / 2.6, 0, 1).astype(F)), 2), 3.2), 0, 1); wide = blur(fl, 4)
    pool = smooth(0.250, 0.225, hh) * smooth(-0.02, 0.35, _n(W, H, 5, 5, 6, 850) + 0.1); n2 = _n(W, H, 30, 30, 6, 851); crust = np.clip(1 - np.abs(_n(W, H, 46, 46, 5, 852)) * 5.0, 0, 1)
    heat = np.clip(np.maximum.reduce([k[..., 1] * (0.55 + 0.7 * n2), k[..., 2] * 1.2, fl * 0.95, wide * 0.5, pool * (0.16 + 0.84 * crust)]), 0, 1)
    n1 = _n(W, H, 3, 3, 6, 853); n3 = _n(W, H, 110, 110, 5, 854)
    lobes = _lobes(W, H); col = ramp(np.clip(0.36 + 0.34 * n2 + 0.30 * n3 + 0.9 * (lobes - 0.45) + 0.5 * (hh - 0.32), 0, 1), [(0, "#080707"), (0.35, "#191413"), (0.7, "#352a22"), (1, "#5a4838")])
    av = np.clip(k[..., 2] * 3, 0, 1); ash = sum(np.roll(blur(av, 10 + 8 * q), 26 * q * W // 4096, 1) * (2.6 - 0.28 * q) for q in range(7)) + blur(np.clip(k[..., 1], 0, 1), 12) * 0.9; ash *= smooth(-0.25, 0.45, _n(W, H, 16, 16, 7, 856) + 0.5 * n3)
    col = mix(col, ramp(np.clip(0.5 + 0.8 * n3 + 0.5 * n2, 0, 1), [(0, "#6b4a1c"), (0.5, "#a07a2e"), (1, "#d3b560")]), np.clip(ash * (0.55 + 0.8 * n1), 0, 0.62))
    col = mix(col, ramp(np.clip(0.5 + n2, 0, 1), [(0, "#3a1610"), (1, "#7a3420")]), smooth(0.05, 0.5, n1 + 0.2 * n2) * 0.62)
    haze = _n(W, H, 3, 12, 6, 855)
    save("ember.jpg", col, q=90); save("ember_data.jpg", np.stack([np.clip((hh - 0.12) / 0.62, 0, 1), heat, np.clip(0.5 + 0.7 * haze, 0, 1)], -1), colour=False, q=89)


# ------------------------------------------------------------------ the two skies
@njit(parallel=True, fastmath=True)
def _band(W, H, far):
    out = np.empty((H, W, 4), F)
    for y in prange(H):
        b = (0.5 - (y + 0.5) / H) * (PI / 2)                                  # latitude, -45 to 45 degrees only
        for x in range(W):
            l = (x + 0.5) / W * 2 * PI - PI; cb = np.cos(b)
            px = cb * np.sin(l); py = np.sin(b); pz = cb * np.cos(l); s = 1900 if far else 900
            w1 = fbm(px * 2.6, py * 2.6, pz * 2.6, 5, s); w2 = fbm(px * 2.6 + 9, py * 2.6, pz * 2.6, 5, s + 1)
            bb = b + 0.075 * w1 + (0.05 * np.sin(l * 2 + 1) if far else 0.02 * np.sin(l + 2))
            core = np.exp(-(l / (0.75 if far else 0.55)) ** 2)
            width = (0.12 if far else 0.085) * (1 + 1.1 * core) * (1 + 0.35 * np.sin(l * 3 + 1.3) * 0.6)
            glow = np.exp(-(abs(bb) / width) ** 1.35) * (0.42 + 0.95 * core + 0.25 * np.sin(l * 1.0 + (2.2 if far else 0.4)))
            wide = np.exp(-(abs(b) / 0.26) ** 1.3) * (0.035 + 0.10 * core)
            star = 0.72 + 0.75 * fbm(px * 9, py * 13, pz * 9, 7, s + 10, 0.6)
            # dust: long dark lanes with torn edges, thickest along the middle
            d = ridged(px * 3.1 + 0.6 * w1, py * 7.0 + 0.6 * w2, pz * 3.1, 8, s + 20, 0.56); d2 = ridged(px * 10 + w2, py * 17, pz * 10 + w1, 6, s + 30, 0.6)
            lane = np.exp(-((bb + 0.010 + 0.02 * w2) / (width * 0.62)) ** 2); dust = sstep(0.34, 0.86, d * 0.74 + d2 * 0.34) * (0.35 + 0.65 * lane) + lane * 0.34 * sstep(-0.1, 0.5, w2 + 0.3)
            t = np.exp(-dust * (3.4 if far else 3.0))
            grain = 1.0 + 0.55 * gn(px * 170, py * 170, pz * 170, s + 40) + 0.35 * gn(px * 330, py * 330, pz * 330, s + 41)
            # glowing gas, kept small
            n = sstep(0.18, 0.75, fbm(px * 4.3 + 3, py * 6, pz * 4.3, 7, s + 50, 0.6)) * np.exp(-(b / (0.30 if far else 0.12)) ** 2)
            fil = ridged(px * 8 + 0.8 * w1, py * 8 + 0.8 * w2, pz * 8, 7, s + 60, 0.62)
            out[y, x, 0] = (glow * star * grain + wide * (0.92 + 0.10 * star)) * t; out[y, x, 1] = 1 - t; out[y, x, 2] = n * fil * (0.35 + 0.65 * t); out[y, x, 3] = core
    return out


def bands(W):
    for far in (False, True):
        k = _band(W, W // 4, far); g, d, n, core = (np.maximum(k[..., i], 0) for i in range(4))
        if far: tint = mix(ramp(np.clip(core, 0, 1), [(0, "#cfd3e6"), (1, "#ffd9a8")]), np.broadcast_to(S.lin("#c96f45").astype(F), (*g.shape, 3)), np.clip(d * 0.85, 0, 1))
        else: tint = mix(ramp(np.clip(core, 0, 1), [(0, "#c9d4ee"), (1, "#ffe6c4")]), np.broadcast_to(S.lin("#a87552").astype(F), (*g.shape, 3)), np.clip(d * 0.7, 0, 1))
        gas = np.array([0.95, 0.30, 0.34] if not far else [0.35, 0.62, 0.80], F) * (0.5 if not far else 0.9)
        col = tint * g[..., None] + gas * (n ** 1.5)[..., None]; col /= np.percentile(col.max(-1), 99.9)
        save("band_far.jpg" if far else "band_home.jpg", col, q=92)


# ------------------------------------------------------------------ a repeating tile of fine structure
@njit(fastmath=True)
def pn(x, y, n, s):
    """2D gradient noise repeating every n cells."""
    i = int(np.floor(x)); j = int(np.floor(y)); x -= i; y -= j
    u = x * x * x * (x * (x * 6 - 15) + 10); v = y * y * y * (y * (y * 6 - 15) + 10); r = np.empty(4)
    for k in range(4):
        a = k & 1; b = k >> 1; t = rnd((i + a) % n, (j + b) % n, 7, s) * 2 * PI; r[k] = np.cos(t) * (x - a) + np.sin(t) * (y - b)
    p = r[0] + u * (r[1] - r[0]); q = r[2] + u * (r[3] - r[2]); return (p + v * (q - p)) * 1.5


@njit(fastmath=True)
def pf(x, y, n, o, s, g=0.55):
    a = 1.0; t = 0.0; m = 0.0
    for k in range(o): t += a * pn(x * n, y * n, n, s + k); m += a * a; a *= g; n *= 2
    return t / np.sqrt(m)


@njit(parallel=True, fastmath=True)
def _detail(W):
    out = np.empty((W, W, 3), F); e = 0.0007
    for y in prange(W):
        for x in range(W):
            u = (x + .5) / W; v = (y + .5) / W; a = u; b = v
            for _ in range(20):                                               # stir, mostly along x
                vx = (pf(a, b + e, 5, 3, 5) - pf(a, b - e, 5, 3, 5)) / (2 * e); vy = -(pf(a + e, b, 5, 3, 5) - pf(a - e, b, 5, 3, 5)) / (2 * e); a -= vx * 0.00046; b -= vy * 0.00016
            f = 1 - abs(pf(a, b, 14, 5, 41, 0.62)) * 1.5; w = pf(a, b, 7, 7, 31, 0.66)
            d1 = 9.0; n = 40                                                  # puffs
            for i in range(-1, 2):
                for j in range(-1, 2):
                    ci = int(np.floor(a * n)) + i; cj = int(np.floor(b * n)) + j; px = ci + rnd(ci % n, cj % n, 1, 61) - a * n; py = cj + rnd(ci % n, cj % n, 2, 61) - b * n; d1 = min(d1, px * px + py * py)
            r = 0.0; amp = 1.0; m = 0.0; k = 6
            for o in range(6): t = 1 - abs(pn(u * k, v * k, k, 71 + o)); r += amp * t * t; m += amp; amp *= 0.55; k *= 2
            out[y, x, 0] = min(1.0, max(0.0, 0.5 + 0.62 * w)); out[y, x, 1] = min(1.0, max(0.0, (1 - np.sqrt(d1)) * 0.75 + 0.35 * w + 0.12)); out[y, x, 2] = min(1.0, max(0.0, (r / m - 0.35) * 1.5))
    return out


def detail(W):
    save("detail.jpg", _detail(min(W, 2048)), colour=False, q=90)


def rings(W):
    """Ring profile across the giant's rings: colour and thickness, inner edge to outer edge."""
    r = np.random.default_rng(3); n = 2048; x = np.linspace(0, 1, n); t = np.zeros(n)
    for f, a in ((3, .5), (9, .35), (27, .25), (81, .18), (230, .14), (600, .10)): t += a * np.interp(x * f, np.arange(f + 2), r.uniform(-1, 1, f + 2))
    t = np.clip(0.55 + 0.55 * t, 0, 1); t *= smooth(0, 0.05, x) * (1 - smooth(0.965, 1, x)); t *= np.interp(x, [0, .16, .20, .62, .64, .69, .71, 1], [.22, .35, 1, 1, .03, .03, .62, .5])
    for c, w in ((0.86, .004), (0.335, .003), (0.52, .002), (0.93, .003)): t *= 1 - np.exp(-((x - c) / w) ** 2)
    c = ramp(np.clip(0.4 + 0.5 * np.interp(x * 40, np.arange(42), r.uniform(-1, 1, 42)) + 0.3 * x, 0, 1), [(0, "#8a6f58"), (0.5, "#c4a98a"), (1, "#e8dcc6")])
    a = np.concatenate([S.srgb(c), t[:, None]], 1); a = np.repeat((np.clip(a, 0, 1) * 255).astype(np.uint8)[None], 4, 0)
    from PIL import Image; Image.fromarray(a, "RGBA").save(S.OUT + "/rings.png"); print("rings.png")


ALL = dict(detail=detail, rings=rings, bands=bands, neptune=neptune, clouds=clouds, living=living, ice=ice, ember=ember, giant=giant)
if __name__ == "__main__":
    a = sys.argv[1:] or ["all"]; W = next((int(v) for v in a if v.isdigit()), 1024); names = [v for v in a if v in ALL] or list(ALL)
    for n in names:
        t = time.time(); ALL[n](W); print(f"{n} {time.time() - t:.0f} s", flush=True)

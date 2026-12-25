"""The shadow theatre: everything stands between us and one warm light behind smoke. Turns what draw() gives into that picture."""
import numpy as np, cv2
from sand import F32, ss, lerp, srgb
INK = np.array([.0095, .0068, .0050], F32)                       # what is black here: a very dark brown
RAMP = np.array([[0, .0016, .0011, .0008], [.10, .012, .0065, .0033], [.25, .055, .027, .0115], [.45, .20, .098, .040], [.65, .50, .275, .118], [.82, .98, .64, .32], [1.0, 1.75, 1.36, .84], [1.35, 2.9, 2.55, 1.95]], F32)   # smoke, from unlit to the flame
def ramp(v): return np.stack([np.interp(v, RAMP[:, 0], RAMP[:, i]) for i in (1, 2, 3)], -1).astype(F32)
_n = {}
def field(k, size=512, beta=1.9):
    """A soft cloud that repeats at its edges."""
    if k not in _n:
        r = np.random.default_rng(k); f = np.fft.fftfreq(size); q = np.hypot(f[:, None], f[None]); q[0, 0] = 1; s = np.fft.fft2(r.normal(size=(size, size))) * q ** -beta; s[0, 0] = 0; s[q > .16] = 0; x = np.fft.ifft2(s).real; _n[k] = (x / x.std()).astype(F32)
    return _n[k]
def pick(im, x, y): h, w = im.shape; return cv2.remap(np.pad(im, ((0, 2), (0, 2)), 'wrap'), np.mod(x, w).astype(F32), np.mod(y, h).astype(F32), cv2.INTER_LINEAR)
def smoke(W, H, t, scale=1., drift=(6, -2), silk=.5, seed=1):
    """Folds of smoke that hang like cloth: clouds pushed about by other clouds, drawn out along their own flow. About -1..1"""
    w, h = W // 4, H // 4; Y, X = np.mgrid[0:h, 0:w].astype(F32); k = 480. / w * scale; X, Y = X * k, Y * k; dx, dy = drift
    a = pick(field(seed), X * .32 + t * dx * .5, Y * .5 + t * dy * .5); b = pick(field(seed + 1), X * .32 - t * dx * .3 + 90, Y * .5 + t * dy * .7 + 40); u, v = X * .8 + a * 34 + t * dx, Y * .8 + b * 34 + t * dy; n = pick(field(seed + 2), u, v); c = pick(field(seed + 3), u * 2.3 + b * 20, v * .9 + a * 26)
    folds = 1 - np.abs(np.sin(c * 1.5 + n * .8)) * 2 ** .5; return n * .5, folds * silk
_paper = {}
def paper(W, H):
    if (W, H) not in _paper:
        r = np.random.default_rng(4); f = r.normal(size=(H, W)).astype(F32); a = cv2.GaussianBlur(f, (0, 0), 7, sigmaY=.8) * 7 + cv2.GaussianBlur(r.normal(size=(H, W)).astype(F32), (0, 0), .8, sigmaY=6) * 6; b = cv2.resize(field(11), (W, H), interpolation=cv2.INTER_CUBIC); c = cv2.GaussianBlur(f, (0, 0), 1.2) * 2.2; _paper[(W, H)] = 1 + .020 * a / a.std() + .035 * b + .018 * c / c.std()
    return _paper[(W, H)]
def rays(o, L, reach=.75, n=6):
    """Shafts: the open light smeared away from the lamp."""
    h, w = o.shape[:2]; x = o.copy(); s = reach / 2 ** n
    for i in range(n): k = 1 - s * 2 ** i; M = np.array([[k, 0, L[0] * w * (1 - k)], [0, k, L[1] * h * (1 - k)]], F32); x = (x + .97 * cv2.warpAffine(x, M, (w, h), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REPLICATE)) / 1.97
    return x
def show(acc, cov, zav, t, lamp=(.5, .45), size=.42, power=1., near=2., thick=9., edge=.9, silk=.42, shafts=.55, drift=(6, -2), seed=1, base=.16, lift=0., scale=1.):
    """acc, cov, zav: from draw(). lamp: where the light is, in the picture. size: how far it carries. near, thick: where the smoke begins and how soon it swallows things."""
    H, W = cov.shape; Y, X = np.mgrid[0:H // 4, 0:W // 4].astype(F32); a = W / H; h, w = H // 4, W // 4; r = np.hypot((X / w - lamp[0]) * a, (Y / h - lamp[1]) * 1.12) / size; n, f = smoke(W, H, t, scale, drift, silk, seed); fl = 1 + .035 * np.sin(t * 23.1) * np.sin(t * 7.7 + 1) + .02 * np.sin(t * 41)
    v = (.40 * np.exp(-(r / .50) ** 2) + .86 * np.exp(-r * .92) + base) * power * fl; v = v * (1 + .30 * n + .30 * f) + lift; v = np.maximum(v, 0)
    c4 = cv2.resize(cov, (w, h), interpolation=cv2.INTER_AREA); z4 = cv2.resize(np.where(cov > .02, zav, 0) * cov, (w, h), interpolation=cv2.INTER_AREA) / np.maximum(c4, 1e-4); fog4 = 1 - np.exp(-np.maximum(z4 - near, 0) / thick); op = 1 - c4 * (1 - fog4 * .8)
    ry = rays(v * op, lamp); v2 = v * (1 - shafts) + shafts * ry * 1.25; edge_ = 1 - edge * np.clip(((X / w - .5) * 1.9) ** 2 * .75 + ((Y / h - .5) * 1.7) ** 2 * .55, 0, 1) ** 1.25; v2 = v2 * edge_; bg = ramp(cv2.resize(v2, (W, H), interpolation=cv2.INTER_LINEAR))
    z = np.where(cov > .003, zav, 0); fog = (1 - np.exp(-np.maximum(z - near, 0) / thick))[..., None]; fogc = ramp(cv2.resize(cv2.GaussianBlur(v2, (0, 0), w / 40) * .80, (W, H), interpolation=cv2.INTER_LINEAR)); c = cov[..., None]; body = acc + INK * c; x = bg * (1 - c) + body * (1 - fog) + fogc * c * fog; veil = ramp(cv2.resize(ry * edge_ * .30, (W, H), interpolation=cv2.INTER_LINEAR)); return (x + veil * c * (1 - fog) * .8) * paper(W, H)[..., None]

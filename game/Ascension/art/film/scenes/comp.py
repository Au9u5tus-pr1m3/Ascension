"""Turns the still poses into moving pictures: one camera, one lookup, clean dark shapes in front of light."""
import cv2, numpy as np, subprocess, os, time, sys
from scipy.interpolate import PchipInterpolator, CubicSpline
F32 = np.float32; K = '/home/claude/work/keys/'; P = '/home/claude/gpt/game/ProloguePreview/film/'; FPS = 24
LUM = np.array([.0722, .7152, .2126], F32)
def ss(a, b, x): p = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return p * p * (3 - 2 * p)
def lerp(a, b, k): return a + (b - a) * k
class Path:
    def __init__(s, *k, soft=False): t = np.array([q[0] for q in k], float); v = np.array([np.atleast_1d(np.asarray(q[1], float)) for q in k]); s.t = t; s.f = (CubicSpline(t, v, bc_type='clamped') if soft else PchipInterpolator(t, v))
    def __call__(s, t): x = s.f(np.clip(t, s.t[0], s.t[-1])); return x if len(x) > 1 else float(x[0])
_k, _f = {}, {}
def key(n, i=None):
    q = (n, i)
    if q not in _k:
        if len(_k) > 26: _k.pop(next(iter(_k)))
        _k[q] = cv2.imread(P + n + '.png') if i is None else cv2.imread(f'{K}{n}_{i}.png'); assert _k[q] is not None, q
    return _k[q]
TS = np.arange(1, 8) / 8
def flows(n, i, t):
    """Lookup from the moment t between pose i and i + 1 into either of them, and the share of the first. Small."""
    if (n, i) not in _f:
        if len(_f) > 5: _f.pop(next(iter(_f)))
        d = np.load(f'{K}flow_{n}_{i}.npz'); F, G, M = (d[k].astype(F32) for k in 'FGM'); _f[(n, i)] = (F / TS[:, None, None, None].astype(F32), G / (1 - TS)[:, None, None, None].astype(F32), M)
    F, G, M = _f[(n, i)]; x = np.clip(t * 8 - 1, 0, 6); a = min(int(x), 5); k = float(x - a); mix = lambda Q: Q[a] * (1 - k) + Q[a + 1] * k; m = mix(M)
    if t < 1 / 8: m = lerp(np.ones_like(m), m, t * 8)
    if t > 7 / 8: m = lerp(m, np.zeros_like(m), t * 8 - 7)
    return mix(F) * F32(t), mix(G) * F32(1 - t), m
_g = {}
def view(W, H, w, h, cx, cy, wide, roll=0., bend=None):
    """Where each point of the picture lies in a source of w x h: centre cx, cy (0..1), wide = share of the source's width that is seen."""
    if (W, H) not in _g: Y, X = np.mgrid[0:H, 0:W].astype(F32); _g[(W, H)] = (X + .5 - W / 2, Y + .5 - H / 2)
    X, Y = _g[(W, H)]; k = wide * w / W; c, s = np.cos(np.radians(roll)) * k, np.sin(np.radians(roll)) * k; return X * F32(c) - Y * F32(s) + F32(cx * w), X * F32(s) + Y * F32(c) + F32(cy * h)
def look(im, x, y, how=cv2.INTER_CUBIC): return cv2.remap(im, x, y, how, borderMode=cv2.BORDER_REFLECT_101)
def pose(n, u, x, y, extra=None):
    """The picture between two poses, looked at through the camera's x, y (in the units of the large pictures). extra: pictures of masks per pose that go along."""
    i = int(np.floor(u + 1e-6)); t = float(u - i); a = key(n, i); h, w = a.shape[:2]; E = lambda j: None if extra is None else extra[j]
    if t < .012: return look(a, x, y), None if extra is None else look(E(i), x, y, cv2.INTER_LINEAR)
    F, G, m = flows(n, i, t); s = w / F.shape[1]; sx, sy = (x + .5) / F32(s) - F32(.5), (y + .5) / F32(s) - F32(.5); l = lambda q: cv2.remap(q, sx, sy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    f, g, m = l(F) * F32(s), l(G) * F32(s), l(m); b = key(n, i + 1); A = look(a, x + f[..., 0], y + f[..., 1]); B = look(b, x + g[..., 0], y + g[..., 1]); o = cv2.blendLinear(A, B, m, 1 - m)
    if extra is None: return o, None
    A = look(E(i), x + f[..., 0], y + f[..., 1], cv2.INTER_LINEAR); B = look(E(i + 1), x + g[..., 0], y + g[..., 1], cv2.INTER_LINEAR); return o, cv2.blendLinear(A, B, m, 1 - m)
def lin(x): x = x.astype(F32) * F32(1 / 255); return x * x * (x * F32(.305) + F32(.695))          # close enough to sRGB and quick
def out(x):
    """Light to picture, 0..1, with a soft shoulder."""
    x = np.maximum(x, 0); x = np.where(x > .7, .7 + .3 * (1 - np.exp(-(x - .7) / .3)), x); return np.sqrt(np.clip(x, 0, 1)) * (F32(1.04) - F32(.04) * np.clip(x, 0, 1))
def blur(x, s):
    """A wide soft blur, made small first."""
    k = max(1, int(s // 3)); h, w = x.shape[:2]; y = cv2.resize(x, (max(w // k, 8), max(h // k, 8)), interpolation=cv2.INTER_AREA) if k > 1 else x; y = cv2.GaussianBlur(y, (0, 0), s / k); return cv2.resize(y, (w, h), interpolation=cv2.INTER_LINEAR) if k > 1 else y
def cloud(seed, size=256, beta=2.0):
    q = ('c', seed)
    if q not in _g:
        r = np.random.default_rng(seed); f = np.fft.fftfreq(size); q2 = np.hypot(f[:, None], f[None]); q2[0, 0] = 1; s = np.fft.fft2(r.normal(size=(size, size))) * q2 ** -beta; s[0, 0] = 0; x = np.fft.ifft2(s).real; _g[q] = (x / x.std()).astype(F32)
    return _g[q]
def drift(W, H, x0, y0, scale, seed=5):
    """A cloud that repeats, seen from x0, y0; about -1..1."""
    c = np.pad(cloud(seed), ((0, 2), (0, 2)), 'wrap'); w, h = W // 8, H // 8; Y, X = np.mgrid[0:h, 0:w].astype(F32); return cv2.resize(cv2.remap(c, np.mod(X * F32(scale * 8 * 2560 / W / 8) + F32(x0), 256), np.mod(Y * F32(scale * 8 * 2560 / W / 8) + F32(y0), 256), cv2.INTER_LINEAR), (W, H), interpolation=cv2.INTER_LINEAR) * F32(.6)
class Film:
    """Pictures 0..1 (BGR floats) into one file, 10 bit, without grain."""
    def __init__(s, f, W, H, crf=13): s.f = f; s.tmp = f.replace('.mp4', '.part.mp4'); s.p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb48le', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-', '-vf', 'scale=out_color_matrix=bt709:out_range=tv', '-c:v', 'libx264', '-preset', 'faster', '-crf', str(crf), '-g', '12', '-pix_fmt', 'yuv420p10le', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709', s.tmp], stdin=subprocess.PIPE)
    def add(s, x): s.p.stdin.write((np.clip(x[..., ::-1], 0, 1) * 65535 + .5).astype(np.uint16).tobytes())
    def end(s): s.p.stdin.close(); assert s.p.wait() == 0; os.replace(s.tmp, s.f)
def run(name, frame, t0, t1, W=2560, H=1072):
    """python3 X.py sheet 15.4 16 ...  |  python3 X.py film out.mp4 [t0 t1]"""
    if sys.argv[1] == 'sheet':
        big = '--big' in sys.argv; ts = [float(a) for a in sys.argv[2:] if a[0] != '-']; w, h, cols = (1920, 804, 1) if big else (960, 402, 2); o = []
        for t in ts: a = time.time(); x = (np.clip(frame(t, w, h), 0, 1) * 255 + .5).astype(np.uint8); print(f'{t:.2f} {time.time() - a:.2f}s', flush=True); cv2.putText(x, f'{t:.2f}', (8, 18), 0, .5, (200, 200, 200), 1, 16); o.append(x)
        while len(o) % cols: o.append(np.zeros_like(o[0]))
        cv2.imwrite(f'/home/claude/work/{name}.jpg', np.vstack([np.hstack(o[i:i + cols]) for i in range(0, len(o), cols)]), [1, 91]); return
    a, b = (float(sys.argv[3]), float(sys.argv[4])) if len(sys.argv) > 4 else (t0, t1); i0, i1 = int(np.ceil(a * FPS - 1e-6)), int(np.ceil(b * FPS - 1e-6)); f = Film(sys.argv[2], W, H); T = time.time()
    for i in range(i0, i1):
        f.add(frame((i + .5) / FPS, W, H))
        if i % 48 == 0: print(f'{i / FPS:.1f}s {(time.time() - T) / (i - i0 + 1):.2f} each', flush=True)
    f.end(); print('done', i1 - i0, round(time.time() - T), 's', flush=True)

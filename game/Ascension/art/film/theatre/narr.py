"""73.1 - 120.4  The whole narration: which scene stands before the lamp at which moment, and how one gives way to the next.
A picture leaves the way a puppet does: it is drawn back from the screen, so its shadow goes soft and pale while the next one is pressed against it.
python3 narr.py sheet 74 75.5 ...      python3 narr.py film 1920 out.mp4 t0 t1"""
import sys, os, time, subprocess, importlib, numpy as np, cv2
from sand import ss, lerp, film, F32
import lantern as LA
T0, T1, FPS = 73.1, 120.4, 24
D = dict(size=.42, power=1., near=2., thick=9., base=.16)
# scene, comes (from, to), goes (from, to), the lamp for it
SC = [('n1', 'Head', (73.0, 73.1), (83.45, 84.05), lambda t: dict(lamp=(.56, .38), size=.74, power=.80, near=8.0, thick=16)),
      ('n2', 'Arms', (83.25, 83.95), (90.30, 90.90), lambda t: dict(lamp=(.50, .40), size=.70, power=.72, near=3.0, thick=16)),
      ('n3', 'Tower', (90.35, 90.95), (94.10, 94.75), lambda t: dict(lamp=(.62, .30), size=.74, power=.76, near=5.5, thick=17)),
      ('n4', 'Glass', (94.00, 94.70), (99.35, 100.0), lambda t: dict(lamp=(.52, .36), size=.80, power=lerp(.80, .60, float(ss(96.5, 99.2, t))), near=3.4, thick=26)),
      ('n5', 'Threads', (99.40, 100.05), (106.65, 107.25), lambda t: dict(lamp=(.46, .52), size=.84, power=.74, near=4.2, thick=9)),
      ('n6', 'March', (106.65, 107.25), (112.05, 112.70), lambda t: dict(lamp=(lerp(.56, .28, float(ss(107.4, 110, t))), .46), size=.66, power=.70, near=3.6, thick=9)),
      ('n7', 'Sea', (112.05, 112.75), (116.70, 117.35), lambda t: (lambda k: dict(lamp=(.36, lerp(.40, .36, k)), size=lerp(1.06, .90, k), power=lerp(.92, .80, k), near=lerp(2.5, 3.3, k), thick=lerp(4.2, 5.6, k)))(float(ss(113.4, 115.2, t)))),
      ('n8', 'Last', (116.75, 117.40), (120.4, 120.5), lambda t: dict(lamp=(.56, .38), size=.74, power=.80, near=8.0, thick=16))]
def dies(t): return float((1 - ss(119.55, 120.10, t)) * (1 - .38 * ss(118.7, 119.0, t) * (.5 + .5 * np.sin(t * 37) * np.sin(t * 23))))
def lights(t):
    """It is lit at the start: a spark, a stumble, then it burns."""
    return float(np.interp(t, [73.1, 73.42, 73.50, 73.58, 73.70, 73.80, 74.6], [0, 0, .42, .16, .62, .46, .84]) * (1 + .19 * ss(75.6, 77.4, t)) * (1 + .10 * np.sin(t * 47) * (1 - ss(74, 75, t))))
_s = {}
def scene(m, c, keep):
    for k in list(_s):
        if k not in keep: del _s[k]
    if m not in _s: _s[m] = getattr(importlib.import_module(m), c)()
    return _s[m]
def soft(x, s):
    """Out of focus by s pixels, cheaply."""
    if s < .6: return x
    h, w = x.shape[:2]; k = 1 if s < 4 else 4; y = cv2.resize(x, (w // k, h // k), interpolation=cv2.INTER_AREA) if k > 1 else x; y = cv2.GaussianBlur(y, (0, 0), s / k); return cv2.resize(y, (w, h), interpolation=cv2.INTER_LINEAR) if k > 1 else y
def frame(t, W, H, S, seed=None, raw=False):
    on = [q for q in SC if q[2][0] < t < q[3][1]]; keep = [q[0] for q in SC if q[2][0] - .2 < t < q[3][1]]; A = C = Z = None; L = []; O = []
    for m, c, a, b, look in on:
        f = float(ss(*a, t) * (1 - ss(*b, t))); r, cov, z = scene(m, c, keep).layers(t, W, H, S); lk = {**D, **look(t)}; fz = np.maximum(np.where(cov > .003, z, 0) - lk['near'], 0) / lk['thick']; go = (1 - f) ** 1.3 * W * .016; r, cov, fz = soft(r, go), soft(cov, go), soft(fz * cov, go) / np.maximum(soft(cov, go), 1e-4); k = f ** .8; L.append((f, lk))
        if A is None: A, C, Z = r * k, cov * k, fz * cov * k
        else: q = 1 - C; A = A + r * k * q[..., None]; Z = Z + fz * cov * k * q; C = C + cov * k * q
    w = sum(f for f, _ in L) or 1.; lamp = tuple(sum(f * lk['lamp'][i] for f, lk in L) / w for i in (0, 1)); g = {k: sum(f * lk[k] for f, lk in L) / w for k in ('size', 'power', 'base')}; d = dies(t) * lights(t); g['power'] *= d; g['base'] *= d
    Z = Z / np.maximum(C, 1e-4); x = LA.show(A.astype(F32), C.astype(F32), np.where(C > .003, Z, 1e9).astype(F32), t, lamp=lamp, near=0., thick=1., **g); return film(x, glow=.28, expo=1., sat=1., vign=0, seed=int(round(t * FPS)) if seed is None else seed, raw=raw)
def write(out, t0, t1, W, S=12, crf=12):
    H = {1920: 804, 2560: 1072, 960: 402}[W]; tmp = out.replace('.mp4', '.part.mp4'); p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', str(crf), '-pix_fmt', 'yuv420p', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709', '-vf', 'scale=out_color_matrix=bt709:out_range=tv', tmp], stdin=subprocess.PIPE)
    i0, i1 = int(np.ceil(t0 * FPS - 1e-6)), int(np.ceil(t1 * FPS - 1e-6)); a = time.time()
    for i in range(i0, i1):
        p.stdin.write(cv2.cvtColor(frame((i + .5) / FPS, W, H, S), cv2.COLOR_BGR2RGB).tobytes())
        if i % 24 == 0: print(f'{i / FPS:.1f}s  {(time.time() - a) / (i - i0 + 1):.2f} s each', flush=True)
    p.stdin.close(); assert p.wait() == 0; os.replace(tmp, out); print(out, i1 - i0, 'frames', round(time.time() - a), 's', flush=True)
if __name__ == '__main__':
    if sys.argv[1] == 'sheet':
        big = '--big' in sys.argv; ts = [float(a) for a in sys.argv[2:] if a[0] != '-']; W, H, S, cols = (1920, 804, 12, 1) if big else (960, 402, 8, 2); o = []
        for t in ts: a = time.time(); x = frame(t, W, H, S); print(f'{t:.2f} {time.time() - a:.1f}s', flush=True); cv2.putText(x, f'{t:.2f}', (8, 18), 0, .5, (200, 200, 200), 1, 16); o.append(x)
        while len(o) % cols: o.append(np.zeros_like(o[0]))
        cv2.imwrite('/home/claude/work/narr.jpg', np.vstack([np.hstack(o[i:i + cols]) for i in range(0, len(o), cols)]), [1, 91])
    else: write(sys.argv[3], float(sys.argv[4]), float(sys.argv[5]), int(sys.argv[2]))

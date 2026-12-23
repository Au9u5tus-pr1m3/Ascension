"""
Ascension sound kit: the building blocks every cue is made from. numpy, scipy, soundfile.

Nothing here is a synth oscillator with an envelope. Sounds come from modelled causes:
  bank / plate / beam / shell   struck and rubbed metal and glass as banks of decaying modes
  pulse / train / slips         contact forces, swarms of small events, stick-slip friction
  paint / cnoise                air, gas, fluid and fire as noise shaped in time and frequency
  space                         generated rooms (image sources early, frequency-dependent tail late)
Loops are built on a circle: noise, modulation, filters and rooms are all periodic over the
loop length, so there is no join to hide.
"""
import os, zlib
for k in ("OPENBLAS_NUM_THREADS", "OMP_NUM_THREADS", "MKL_NUM_THREADS"): os.environ.setdefault(k, "1")
import numpy as np, soundfile as sf
from scipy import signal as sg, fft as ft
from scipy.ndimage import maximum_filter1d

SR = 48000
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "assets", "audio"))
PARTS = os.path.join(HERE, "out", "parts")      # pieces that are only ever heard joined to others: they are kept here and never reach the game
TAU = 2 * np.pi

# ------------------------------------------------------------------ registry
CUES = {}
def cue(name, role, lufs, ch=1, loop=False, db=0, note="", peak=-1.5, win=.1, q=.55, takes=1, more=0, part=False):
    """Register a cue. lufs is the target: whole-file loudness for loops and music, loudest `win` seconds for one-shots."""
    def deco(fn):
        for i in range(1, takes + more + 1):      # `more` adds name_2, name_3 beside the plain file; the game picks among them
            key = name if takes == 1 and i == 1 else f"{name}_{i}"
            CUES[key] = dict(fn=fn, name=key, base=name, take=i, takes=takes + more, role=role, lufs=lufs, ch=ch, loop=loop,
                             db=db, note=note, peak=peak, win=win, q=q, part=part)
        return fn
    return deco

# ------------------------------------------------------------------ small helpers
def rng(*key): return np.random.default_rng(zlib.crc32(repr(key).encode()))
def ns(s): return int(round(s * SR))
def tt(n): return np.arange(n) / SR
def dbg(x): return 10 ** (np.asarray(x) / 20)
def rms(x): return float(np.sqrt(np.mean(np.square(x))) + 1e-15)
def unit(x): return x / rms(x)
def top(x): return x / (np.max(np.abs(x)) + 1e-15)
def ramp(n, *pts):
    """Straight lines through (seconds, value) points."""
    p = np.array(pts, float); return np.interp(np.arange(n) / SR, p[:, 0], p[:, 1])
def rampdb(n, *pts): return dbg(ramp(n, *pts))
def smooth(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def swell(n, a, b, c, d, p=2.):
    """0 before a, rises to 1 at b, holds to c, falls to 0 at d (seconds)."""
    t = tt(n); return smooth((t - a) / max(b - a, 1e-6)) ** (p / 2) * (1 - smooth((t - c) / max(d - c, 1e-6))) ** (p / 2)
def decay(n, t60, at=0., attack=.001):
    t = tt(n) - at; e = np.where(t >= 0, np.exp(-6.9078 * np.maximum(t, 0) / t60), 0.)
    return e * np.clip(t / attack, 0, 1) if attack else e
def stereo(x): return x if x.ndim == 2 else np.vstack([x, x])
def pan(x, p):
    a = (p + 1) * np.pi / 4; return np.vstack([x * np.cos(a), x * np.sin(a)]) * 1.4142
def add(buf, x, at=0., g=1.):
    """Mix x into buf at a time in seconds, cropping at the end."""
    i = ns(at); m = min(x.shape[-1], buf.shape[-1] - i)
    if i < 0: x = x[..., -i:]; m = min(x.shape[-1], buf.shape[-1]); i = 0
    if m > 0: buf[..., i:i + m] += g * x[..., :m]
    return buf
def addc(buf, x, at=0., g=1.):
    """Mix into a loop, wrapping round the end."""
    n = buf.shape[-1]; i = ns(at) % n
    if x.shape[-1] > n: x = foldc(x, n)
    m = min(x.shape[-1], n - i); buf[..., i:i + m] += g * x[..., :m]
    if m < x.shape[-1]: buf[..., :x.shape[-1] - m] += g * x[..., m:]
    return buf
def foldc(x, n):
    k = -(-x.shape[-1] // n); pad = np.zeros(x.shape[:-1] + (k * n,)); pad[..., :x.shape[-1]] = x
    return pad.reshape(x.shape[:-1] + (k, n)).sum(-2)
def pad(x, s): return np.concatenate([x, np.zeros(x.shape[:-1] + (ns(s),))], -1)

# ------------------------------------------------------------------ spectra and filters
def curve(f, pts):
    p = np.array(pts, float); x = np.log2(p[:, 0]); y = p[:, 1]; q = np.log2(np.maximum(f, 1.))
    d = np.interp(q, x, y)          # past the last point the slope carries on, so no spectrum ends in a shelf of hiss
    if len(x) > 1: d = d + np.maximum(q - x[-1], 0) * min(0., (y[-1] - y[-2]) / (x[-1] - x[-2])) - np.maximum(x[0] - q, 0) * max(0., (y[1] - y[0]) / (x[1] - x[0]))
    return 10 ** (np.maximum(d, -160) / 20)
def cnoise(n, pts, r, ch=1):
    """Periodic noise whose spectrum follows (Hz, dB) points. Unit rms."""
    f = ft.rfftfreq(n, 1 / SR); g = curve(f, pts); g[0] = 0
    z = (r.standard_normal((ch, len(f))) + 1j * r.standard_normal((ch, len(f)))) * g
    x = ft.irfft(z, n, axis=-1); x /= np.sqrt(np.mean(x ** 2, -1, keepdims=True)) + 1e-15
    return x[0] if ch == 1 else x
def wander(n, lo, hi, r, ch=1, sharp=1.):
    """Slow random movement, periodic over n. About -1..1."""
    dur = n / SR; a = max(1, int(np.floor(lo * dur))); b = max(a + 1, int(np.ceil(hi * dur)))
    if b * 24 < n // 8:     # slow movement: work it out coarsely and draw a line through it
        m = max(64, b * 24); z = np.zeros((ch, m // 2 + 1), complex); z[:, a:b + 1] = r.standard_normal((ch, b - a + 1)) + 1j * r.standard_normal((ch, b - a + 1))
        q = ft.irfft(z, m, axis=-1); q /= np.max(np.abs(q), -1, keepdims=True)
        if sharp != 1.: q = np.sign(q) * np.abs(q) ** sharp
        g = np.arange(n) * (m / n); x = np.stack([np.interp(g, np.arange(m + 1), np.append(c, c[0])) for c in q]); return x[0] if ch == 1 else x
    z = np.zeros((ch, n // 2 + 1), complex)
    z[:, a:b + 1] = r.standard_normal((ch, b - a + 1)) + 1j * r.standard_normal((ch, b - a + 1))
    x = ft.irfft(z, n, axis=-1); x /= np.max(np.abs(x), -1, keepdims=True)
    if sharp != 1.: x = np.sign(x) * np.abs(x) ** sharp
    return x[0] if ch == 1 else x
def eq(x, pts, circ=False):
    """Zero-phase tone shaping by (Hz, dB) points."""
    n = x.shape[-1]; m = n if circ else ft.next_fast_len(n + ns(.25))
    X = ft.rfft(x, m, axis=-1) * curve(ft.rfftfreq(m, 1 / SR), pts)
    return ft.irfft(X, m, axis=-1)[..., :n]
def tone(x, pts, amt=.8, lim=9., circ=False):
    """Mastering EQ that listens first: measures third-octave balance and leans it towards a target curve (Hz, dB)."""
    n = x.shape[-1]; m = n if circ else ft.next_fast_len(n + ns(.25)); X = ft.rfft(x, m, axis=-1); f = ft.rfftfreq(m, 1 / SR)
    P = np.cumsum(np.sum(np.abs(np.atleast_2d(X)) ** 2, 0)); g = np.geomspace(28, 18000, 56); at = lambda h: np.interp(h, f, P)
    E = 10 * np.log10(at(g * 2 ** (1 / 6)) - at(g * 2 ** (-1 / 6)) + 1e-18); p = np.array(pts, float); W = np.interp(np.log2(g), np.log2(p[:, 0]), p[:, 1])
    D = W - E; w = 10 ** (W / 20); D = D - np.sum(D * w) / w.sum(); D = np.clip(amt * np.convolve(np.pad(D, 2, mode="edge"), [.1, .2, .4, .2, .1], "valid"), -lim, lim)
    return ft.irfft(X * 10 ** (np.interp(np.log2(np.maximum(f, 1)), np.log2(g), D) / 20), m, axis=-1)[..., :n]
def but(x, kind, fc, order=2, zero=False):
    s = sg.butter(order, fc, kind, fs=SR, output="sos"); return (sg.sosfiltfilt if zero else sg.sosfilt)(s, x, axis=-1)
def lp(x, fc, order=2): return but(x, "lp", fc, order)
def hp(x, fc, order=2): return but(x, "hp", fc, order)
def bp(x, a, b, order=2): return but(x, "bp", (a, b), order)
def conv(x, ir, keep=True):
    """Linear convolution, tail kept unless keep=False. Mono in, ir channels out."""
    x2, h = np.atleast_2d(x), np.atleast_2d(ir); n = x2.shape[-1] + h.shape[-1] - 1; m = ft.next_fast_len(n)
    y = ft.irfft(ft.rfft(x2, m, axis=-1) * ft.rfft(h, m, axis=-1), m, axis=-1)[..., :n]
    if not keep: y = y[..., :x2.shape[-1]]
    return y[0] if y.shape[0] == 1 and x.ndim == 1 and ir.ndim == 1 else y
def cconv(x, ir):
    """Convolution on the loop."""
    n = x.shape[-1]; h = foldc(ir, n) if ir.shape[-1] > n else ir
    y = ft.irfft(ft.rfft(np.atleast_2d(x), n, axis=-1) * ft.rfft(np.atleast_2d(h), n, axis=-1), n, axis=-1)
    return y[0] if y.shape[0] == 1 and x.ndim == 1 and ir.ndim == 1 else y
def sat(x, d=1.5, asym=0.):
    y = np.tanh(d * x + asym) - np.tanh(asym); return y / np.tanh(d)
def cbut(x, kind, fc, order=2):
    """The same filters on the loop: no start-up, no join."""
    n = x.shape[-1]; b, a = sg.butter(order, fc, kind, fs=SR); _, h = sg.freqz(b, a, worN=ft.rfftfreq(n, 1 / SR), fs=SR) if order < 3 and np.min(fc) > 200 else sg.sosfreqz(sg.butter(order, fc, kind, fs=SR, output="sos"), worN=ft.rfftfreq(n, 1 / SR), fs=SR)
    return ft.irfft(ft.rfft(x, axis=-1) * h, n, axis=-1)
def weight(x, fc=130., d=2.5, mix=.5, circ=False):
    """Harmonics grown from the low end only, so weight survives small speakers."""
    F = cbut if circ else but; lo = F(x, "lp", fc, 2); pk = np.max(np.abs(lo)) + 1e-12
    h = np.tanh(d * lo / pk + .25) - np.tanh(.25); h = F(h, "bp", (fc * .9, fc * 6), 1)
    return x + mix * pk * h

def loopn(s): return int(round(s * SR / 4096)) * 4096
def snap(f, n): return np.maximum(1, np.round(np.asarray(f, float) * n / SR)) * SR / n
def harm(n, f0, dbs, r, move=.18, drift=.0006, rate=(.05, .6)):
    """A hum: harmonics that each breathe on their own, on a slightly restless pitch. Periodic over n."""
    ph = TAU * float(snap(f0, n)) * tt(n) + TAU * f0 * drift * n / SR * .08 * wander(n, .1, .7, r); y = np.zeros(n)
    for h, d in enumerate(dbs, 1):
        if d is None or d < -70: continue
        y += dbg(d) * (1 + move * wander(n, *rate, r)) * np.sin(h * ph + r.uniform(0, TAU))
    return y
def drone(n, modes, r, ch=1, exc=((20, 0), (20000, 0)), together=.4):
    """Structure sounding because something always moves in it: noise through long modes, periodic."""
    f, d, a = modes; h = bank(f, d, a, min(12., float(np.max(d)) * 1.1), r.uniform(0, TAU, len(np.atleast_1d(f))))
    e = cnoise(n, exc, r, ch); 
    if ch == 2: m = cnoise(n, exc, r); e = np.sqrt(1 - together) * e + np.sqrt(together) * m
    y = cconv(e, h); return unit(y)
def swarm(n, r, runs, count, gap, amp=.8, jit=.04, dens=None):
    """Ticks in runs, the way mechanisms seek: each run keeps its own rhythm and loudness. Periodic."""
    T_, A_ = [], []; dur = n / SR
    for _ in range(runs):
        t0 = r.uniform(0, dur)
        if dens is not None and r.random() > dens[int(t0 * SR) % n]: continue
        k = max(1, int(r.geometric(1 / count))); g = np.exp(r.uniform(np.log(gap[0]), np.log(gap[1]))); d = np.arange(k) * g * (1 + jit * r.standard_normal(k))
        T_.append(t0 + d); A_.append(np.exp(amp * r.standard_normal()) * r.uniform(.6, 1.1, k) * np.linspace(1, r.uniform(.4, 1.1), k))
    return train(n, np.concatenate(T_), np.concatenate(A_), True) if T_ else np.zeros(n)

# ------------------------------------------------------------------ noise painted in time and frequency
def _ola(frames, hop, n, circ):
    F, W = frames.shape[-2:]; k = W // hop; L = (F + k) * hop
    out = np.zeros(frames.shape[:-2] + (L,))
    for i in range(k):
        s = frames[..., i::k, :]; m = s.shape[-2]; out[..., i * hop:i * hop + m * W] += s.reshape(s.shape[:-2] + (m * W,))
    if circ: y = out[..., :n].copy(); y[..., :L - n] += out[..., n:]; return y
    return out[..., W - hop:W - hop + n]
def paint(n, fn, r, ch=1, win=1024, circ=False):
    """Noise with gain fn(t[:,None], f[None,:]) : gas, wind, fire, water, rubble."""
    hop = win // 4; F = n // hop if circ else n // hop + 5
    if circ: assert n % win == 0, "loop length must suit the frames"
    t = (np.arange(F) * hop + (win / 2 if circ else hop - win / 2)) / SR; f = ft.rfftfreq(win, 1 / SR)
    G = np.broadcast_to(fn(np.maximum(t, 0)[:, None], np.maximum(f, 1.)[None, :]), (F, len(f)))
    z = (r.standard_normal((ch, F, len(f))) + 1j * r.standard_normal((ch, F, len(f)))) * G; z[..., 0] = 0
    w = np.sin(np.pi * (np.arange(win) + .5) / win); fr = ft.irfft(z, win, axis=-1) * w * np.sqrt(win / 4)
    y = _ola(fr, hop, n, circ); return y[0] if ch == 1 else y
def tvf(x, fn, win=1024, circ=False):
    """A filter that moves: gain fn(t[:,None], f[None,:]) applied to x."""
    hop = win // 4; y = np.atleast_2d(x); n = y.shape[-1]; w = np.sin(np.pi * (np.arange(win) + .5) / win)
    if circ: assert n % win == 0; p = np.concatenate([y, y[:, :win]], -1); F = n // hop
    else: p = np.pad(y, ((0, 0), (win - hop, win * 2))); F = n // hop + 5
    fr = np.lib.stride_tricks.sliding_window_view(p, win, -1)[:, ::hop][:, :F] * w
    t = np.maximum(np.arange(F) * hop + (win / 2 if circ else hop - win / 2), 0) / SR; f = np.maximum(ft.rfftfreq(win, 1 / SR), 1.)
    out = ft.irfft(ft.rfft(fr, axis=-1) * fn(t[:, None], f[None, :]), win, axis=-1) * w / 2
    o = _ola(out, hop, n, circ); return o[0] if x.ndim == 1 else o
def hump(f, fc, oct_, p=2.): return np.exp(-np.abs(np.log2(f / fc) / oct_) ** p)
def lowp(f, fc, slope=12.): return 1 / np.sqrt(1 + (f / fc) ** (slope / 3.01))
def highp(f, fc, slope=12.): return 1 / np.sqrt(1 + (fc / f) ** (slope / 3.01))

# ------------------------------------------------------------------ modes: metal, glass, stone
def bank(freq, t60, amp, dur, phase=None):
    """Sum of decaying modes. Fast: a matrix product, not a loop."""
    freq = np.atleast_1d(np.asarray(freq, float)); t60 = np.broadcast_to(np.asarray(t60, float), freq.shape); amp = np.broadcast_to(np.asarray(amp, float), freq.shape)
    ok = freq < SR * .46; freq, t60, amp = freq[ok], t60[ok], amp[ok]
    n = ns(dur); B = 1024; J = -(-n // B); s = -6.9078 / t60 + 1j * TAU * freq
    a = amp * (np.exp(1j * phase[ok]) if phase is not None else 1.)
    return ((np.exp(np.outer(np.arange(J) * B / SR, s)) * a) @ np.exp(np.outer(s, np.arange(B) / SR))).imag.ravel()[:n]
def plate(a, b, h, r, fmax=9000, loss=(9., .0045), c=5300., at=None, mic=None, wob=.015):
    """Modes of a rectangular plate (metres), hit at one place and heard from another. loss = (per second, per Hz)."""
    k = np.pi / 2 * c * h / np.sqrt(12); M = int(a * np.sqrt(fmax / k)) + 1; N = int(b * np.sqrt(fmax / k)) + 1
    m, n = np.meshgrid(np.arange(1, M + 1), np.arange(1, N + 1)); m, n = m.ravel(), n.ravel()
    f = k * ((m / a) ** 2 + (n / b) ** 2); ok = f < fmax; f, m, n = f[ok], m[ok], n[ok]
    x, y = at if at is not None else r.uniform(.12, .88, 2); u, v = mic if mic is not None else r.uniform(.1, .9, 2)
    A = np.sin(m * np.pi * x) * np.sin(n * np.pi * y) * np.sin(m * np.pi * u) * np.sin(n * np.pi * v)
    f = f * (1 + wob * r.standard_normal(len(f))); t60 = 6.9078 / (loss[0] + loss[1] * f) * r.uniform(.7, 1.3, len(f))
    if len(f) > 420: i = np.argsort(-np.abs(A) * t60 ** .3)[:420]; f, t60, A = f[i], t60[i], A[i]
    return f, t60, A
def beam(f0, r, k=9, t60=.5, tilt=.6, wob=.01, kind="free"):
    """A bar or lever: bending modes plus a little twist."""
    q = np.array([1, 2.756, 5.404, 8.933, 13.34, 18.64, 24.81, 31.87, 39.81][:k]) if kind == "free" else np.array([1, 6.267, 17.55, 34.39, 56.84, 84.9][:k])
    f = np.concatenate([f0 * q, f0 * np.array([1.9, 3.83, 5.7, 7.9])]); a = np.concatenate([np.arange(1, len(q) + 1) ** -tilt, .3 * np.arange(1, 5) ** -tilt])
    f = f * (1 + wob * r.standard_normal(len(f))); return f, t60 * (f / f0) ** -.55 * r.uniform(.7, 1.3, len(f)), a * r.uniform(.5, 1.2, len(f)) * r.choice([-1, 1], len(f))
def shell(d, h, r, L=2., fmax=7000, loss=(5., .003), c=5300.):
    """A pipe, tank or drum: ring modes split along its length."""
    n = np.arange(2, 26); ring = c * h / np.sqrt(12) / (TAU * (d / 2) ** 2) * n * (n * n - 1) / np.sqrt(n * n + 1)
    f = np.concatenate([np.sqrt(ring ** 2 + (c * .25 / L * j) ** 2 * (1 / n) ** 2) for j in range(1, 7)]); f = f[f < fmax]
    f = np.concatenate([f * (1 + .012 * r.standard_normal(len(f))), f * (1 + .012 * r.standard_normal(len(f)))])
    return f, 6.9078 / (loss[0] + loss[1] * f) * r.uniform(.6, 1.4, len(f)), r.standard_normal(len(f)) * .6
def join(*sets):
    """Join mode sets, each (f, t60, a) or (f, t60, a, gain)."""
    return tuple(np.concatenate([np.broadcast_to(np.asarray(s[i], float), np.shape(s[0])) * (s[3] if i == 2 and len(s) > 3 else 1.) for s in sets]) for i in range(3))
def ring(modes, dur, force=None):
    y = bank(*modes, dur); return y if force is None else conv(force, y)[:len(y)]

# ------------------------------------------------------------------ forces
def pulse(tau, p=1.5):
    n = max(3, ns(tau)); x = np.sin(np.pi * (np.arange(n) + .5) / n) ** p; return x / x.sum()
def contact(r, load=.005, hard=.0007, spread=.010, k=14, g=.12):
    """One real contact: the load arrives smoothly while the surfaces meet at many small points."""
    f = np.zeros(ns(load + spread * 5 + .005)); add(f, pulse(load))
    for t, a in zip(np.minimum(np.sort(r.exponential(spread, k)) * (np.arange(k) > 0), spread * 4.5), r.uniform(.25, 1, k) ** 2): add(f, pulse(hard * r.uniform(.5, 1.9)), t, g * a)
    return f
def train(n, times, amps, circ=False):
    """Points in time with sub-sample placement."""
    x = np.zeros(n + 2); p = np.asarray(times) * SR
    if circ: p = p % n
    ok = (p >= 0) & (p < n); p, a = p[ok], np.asarray(amps)[ok]; i = p.astype(int); f = p - i
    np.add.at(x, i, a * (1 - f)); np.add.at(x, i + 1, a * f)
    if circ: x[0] += x[n]
    return x[:n]
def bounces(t0, first, ratio, k, r, g=.55):
    """Something settling: gaps shrink, hits weaken."""
    d = first * ratio ** np.arange(k) * r.uniform(.8, 1.2, k); return t0 + np.concatenate([[0], np.cumsum(d)]), np.concatenate([[1], g ** np.arange(1, k + 1) * r.uniform(.6, 1.2, k)])
def slips(n, rate, r, jit=.18):
    """Stick-slip: the surface grips, loads, lets go. rate is a curve in Hz. Longer grips let go harder."""
    ph = np.cumsum(np.maximum(rate, 0)) / SR; k = int(ph[-1])
    if k < 2: return np.zeros(n)
    marks = np.arange(1, k) + jit * r.standard_normal(k - 1); t = np.interp(np.sort(marks), ph, np.arange(n) / SR)
    gap = np.diff(t, prepend=t[0] - .02); return train(n, t, (gap / np.median(gap)) ** .7 * r.uniform(.6, 1.2, len(t)))
def dust(n, rate, r, circ=False, spread=1.2):
    """Crackle: random points, sizes over a wide range. rate per second, number or curve."""
    if np.ndim(rate): p = np.cumsum(rate) / SR; k = r.poisson(p[-1]); t = np.interp(np.sort(r.uniform(0, p[-1], k)), p, np.arange(n) / SR)
    else: k = r.poisson(rate * n / SR); t = r.uniform(0, n / SR, k)
    return train(n, t, np.exp(spread * r.standard_normal(k)) * r.choice([-1, 1], k), circ)
def motor(n, speed, r, teeth=(1, 9, 27), amps=(1, .6, .3), rough=.02, harm=4, body=None):
    """A geared motor: tones locked to shaft speed (Hz curve), uneven like real gears."""
    jit = 1 + rough * wander(n, 3, 40, r); ph = TAU * np.cumsum(speed * jit) / SR; y = np.zeros(n)
    wob = 1 + .35 * np.sin(ph + r.uniform(0, 6))
    for z, a in zip(teeth, amps):
        for h in range(1, harm + 1):
            y += a / h ** 1.4 * np.sin(z * h * ph + r.uniform(0, 6)) * (wob if z > 1 else 1) * ((speed * z * h) < 14000)
    return y if body is None else conv(y, body)[:n]
def bubbles(n, rate, r, lo=300, hi=2500, circ=False, rise=.12, big=.0):
    """Minnaert bubbles: each one a short rising tone. Water, fluid in pipes."""
    k = r.poisson(rate * n / SR) if np.ndim(rate) == 0 else None
    if k is None: p = np.cumsum(rate) / SR; k = r.poisson(p[-1]); at = np.interp(r.uniform(0, p[-1], k), p, np.arange(n) / SR)
    else: at = r.uniform(0, n / SR, k)
    f = np.exp(r.uniform(np.log(lo), np.log(hi), k)); y = np.zeros(n)
    for b in range(0, k, 1):
        d = 0.13 * f[b] + .0072 * f[b] ** 1.5; m = min(ns(6.9 / d) + 32, ns(.25)); t = np.arange(m) / SR
        g = np.sin(TAU * f[b] * (t + rise * r.uniform(.2, 1.6) * d * .5 * t * t)) * np.exp(-d * t) * np.minimum(t * f[b] * 1.2, 1) * (lo / f[b]) ** (.4 + big) * r.uniform(.15, 1) ** 2
        (addc if circ else add)(y, g, at[b])
    return y

# ------------------------------------------------------------------ rooms
_rooms = {}
ROOMS = {  # size (m), wall reflection, high cut per bounce, tail RT60 by Hz, tail length, tail level, early level
    "tube":  ((2.8, 2.7, 15), .84, 5200, [(50, .9), (200, .95), (800, .8), (2500, .55), (8000, .25)], 1.2, .55, 1.),
    "deep":  ((6, 9, 22), .82, 3600, [(40, 2.8), (150, 2.4), (600, 1.7), (2500, .9), (8000, .35)], 3.2, .8, .8),
    "hall":  ((30, 18, 28), .86, 4200, [(40, 4.6), (150, 4.2), (600, 3.2), (2500, 1.7), (8000, .6)], 5.2, .9, .6),
    "vast":  ((60, 40, 180), .8, 2400, [(30, 9), (120, 7.5), (500, 5), (2000, 2.2), (8000, .6)], 9.5, 1., .15),
    "pad":   ((6, 7, 2.6), .45, 2200, [(60, .35), (250, .26), (1000, .2), (4000, .13), (9000, .08)], .45, .5, 1.),
    "pod":   ((.85, .8, 2.1), .62, 3000, [(80, .28), (250, .2), (1000, .12), (4000, .07), (9000, .05)], .35, .35, 1.),
    "glass": ((15, 5.5, 28), .8, 6500, [(50, 1.4), (200, 1.7), (800, 1.9), (3000, 1.4), (9000, .6)], 2.6, .7, .8),
    "lab":   ((4, 3, 7), .7, 5500, [(60, .5), (250, .55), (1000, .5), (4000, .35), (9000, .2)], .8, .5, 1.),
    "gate":  ((90, 90, 300), .7, 3000, [(30, 12), (120, 11), (500, 9), (2000, 5), (6000, 2.4), (12000, 1)], 13., 1., 0.),
    "score": ((34, 16, 50), .75, 4500, [(40, 3.6), (150, 3.8), (500, 3.5), (2000, 2.6), (6000, 1.5), (12000, .7)], 5.5, 1., .5),
}
def space(kind, ch=1, seed=0):
    """Impulse response of a room without the direct sound. Unit energy."""
    key = (kind, ch, seed)
    if key in _rooms: return _rooms[key]
    L, refl, hf, rt, dur, late, early = ROOMS[kind]; r = rng("room", kind, seed); n = ns(dur); L = np.array(L, float)
    out = np.zeros((ch, n))
    if early > 0:
        src = L * np.array([.42, .4, .3]) + r.uniform(-.05, .05, 3) * L; mic0 = L * np.array([.55, .55, .62])
        rmax = min(dur, .28) * 343; K = np.minimum(np.ceil(rmax / (2 * L)).astype(int), 9)
        g = np.stack(np.meshgrid(*[np.arange(-k, k + 1) for k in K], indexing="ij"), -1).reshape(-1, 3)
        for c in range(ch):
            mic = mic0 + (np.array([.18, 0, .05]) * (1 if c else -1) if ch > 1 else 0)
            for flip in range(8):
                s = np.array([(flip >> i) & 1 for i in range(3)]); img = 2 * g * L + np.where(s, -src, src); o = np.abs(2 * g - s).sum(1)
                d = np.linalg.norm(img - mic, axis=1); ok = (d < rmax) & (o > 0) & (o < 26);
                for lo, hi in ((1, 2), (3, 4), (5, 7), (8, 11), (12, 26)):
                    k = ok & (o >= lo) & (o <= hi)
                    if not k.any(): continue
                    side = 1 + (.45 if ch > 1 else 0) * np.sign(img[k, 0] - mic[0]) * (1 if c else -1)
                    tr = train(n, d[k] / 343 * (1 + .004 * r.standard_normal(k.sum())), refl ** o[k] / np.maximum(d[k], 1) * side * r.choice([1, 1, 1, -1], k.sum()))
                    out[c] += lp(tr, max(700, hf * 2.2 / lo ** .7), 1)
        out /= np.sqrt(np.mean(np.sum(out ** 2, -1))) + 1e-12; out *= early
    p = np.array(rt, float)
    def tail(t, f): return 10 ** (-3 * t / np.interp(np.log2(f), np.log2(p[:, 0]), p[:, 1])) * lowp(f, hf * 1.6, 6)
    on = min(.25, .012 + .16 * (L.prod() ** (1 / 3)) / 343 * 2); tl = paint(n, tail, r, ch, 512 if dur < 1 else 1024)
    tl = np.atleast_2d(tl) * smooth(tt(n) / on); tl /= np.sqrt(np.mean(np.sum(tl ** 2, -1))); out += late * tl
    out = hp(out, 25, 1); out[..., -ns(dur * .1):] *= np.linspace(1, 0, ns(dur * .1)); out /= np.sqrt(np.mean(np.sum(out ** 2, -1)))
    _rooms[key] = out[0] if ch == 1 else out
    return _rooms[key]
def inroom(x, kind, wet=-12., ch=1, seed=0, tail=None, pre=0.):
    """Dry sound plus the room it is in. wet in dB against the dry energy."""
    h = space(kind, ch, seed); w = conv(x, h); n = w.shape[-1] if tail is None else min(w.shape[-1], x.shape[-1] + ns(tail))
    y = np.zeros(((ch,) if ch > 1 else ()) + (n + ns(pre),)); y[..., :x.shape[-1]] += x
    y[..., ns(pre):ns(pre) + n] += dbg(wet) * w[..., :n]; return y
def inroomc(x, kind, wet=-6., ch=2, seed=0, dry=1.):
    return dry * (stereo(x) if ch > 1 else x) + dbg(wet) * cconv(x, space(kind, ch, seed))

# ------------------------------------------------------------------ loudness and mastering
_K1 = np.array([[1.53512485958697, -2.69169618940638, 1.19839281085285, 1., -1.69065929318241, .73248077421585], [1., -2., 1., 1., -1.99004745483398, .99007225036621]])
def kpow(x, circ=False):
    """K-weighted power in 10 ms blocks, a mono file counted as playing from both speakers."""
    y = np.atleast_2d(x);
    if circ: y = np.concatenate([y[:, -ns(1.):], y], -1)
    y = sg.sosfilt(_K1, y, axis=-1);
    if circ: y = y[:, ns(1.):]
    b = ns(.01); m = y.shape[-1] // b; p = np.square(y[:, :m * b]).reshape(y.shape[0], m, b).mean(-1).sum(0)
    return p * (2. if y.shape[0] == 1 else 1.)
def loud(x, win=None, circ=False):
    """LUFS: gated whole-file loudness, or the loudest window of `win` seconds."""
    p = kpow(x, circ)
    if win: k = max(1, int(win * 100)); p = np.concatenate([p, np.zeros(k)]); q = np.convolve(p, np.ones(k) / k, "valid"); return float(-.691 + 10 * np.log10(q.max() + 1e-15))
    if len(p) < 45: return float(-.691 + 10 * np.log10(p.mean() + 1e-15))
    q = np.convolve(p, np.ones(40) / 40, "valid")[::10]; l = -.691 + 10 * np.log10(q + 1e-15); g = q[l > -70]
    if not len(g): return -99.
    th = -.691 + 10 * np.log10(g.mean()) - 10; g = g[-.691 + 10 * np.log10(g) > th]; return float(-.691 + 10 * np.log10(g.mean()))
def limit(x, ceil=-1.5, circ=False, look=.004):
    """Look-ahead limiter: turns peaks down smoothly, never clips."""
    c = dbg(ceil); m = np.max(np.abs(np.atleast_2d(x)), 0)
    if m.max() <= c: return x
    k = ns(look) | 1; g = np.minimum(1, c / np.maximum(maximum_filter1d(m, 2 * k + 1, mode="wrap" if circ else "nearest"), 1e-9))
    w = np.hanning(2 * k + 3)[1:-1]; w /= w.sum(); g = np.convolve(np.pad(g, k, mode="wrap" if circ else "edge"), w, "valid"); return x * g
def centre_bass(x, fc=95., circ=False):
    """Below fc both speakers push together; width lives above it."""
    m, d = (x[0] + x[1]) / 2, (x[0] - x[1]) / 2; d = cbut(d, "hp", fc, 2) if circ else sg.sosfiltfilt(sg.butter(1, fc, "hp", fs=SR, output="sos"), d); return np.stack([m + d, m - d])
def master(x, c):
    """Level, headroom, clean edges. Returns the finished signal."""
    circ = c["loop"]; x = np.asarray(x, float)
    if c.get("raw"): return limit(x, c["peak"])      # already levelled against another file it has to join
    if c["ch"] == 1 and x.ndim == 2: x = x.mean(0)
    if c["ch"] == 2: x = centre_bass(stereo(x), circ=circ)
    if circ:
        x = eq(x, [(6, -60), (14, -18), (21, -2), (28, 0), (20000, 0), (23000, -20)], True); x = x - x.mean(-1, keepdims=True)
    else:
        x = hp(np.asarray(x), 17, 2)
        a = ns(.0006); x[..., :a] *= np.linspace(0, 1, a)
        e = np.max(np.abs(np.atleast_2d(x)), 0); e = maximum_filter1d(e, ns(.02)); live = np.nonzero(e > e.max() * dbg(-66))[0]
        if c["role"] != "music" and len(live) and not c.get("exact"): x = x[..., :min(x.shape[-1], live[-1] + ns(.03))]
        L = x.shape[-1] / SR; f = min(ns(.03 if L < 1 else .12 if L < 3 else min(1.4, .2 * L)), x.shape[-1] // 4)      # long rooms are let go of slowly
        if not c.get("exact"): x[..., -f:] *= np.cos(np.linspace(0, np.pi / 2, f)) ** 2
    for _ in range(3):
        now = loud(x, None if circ or c["role"] == "music" else c["win"], circ); x = x * dbg(c["lufs"] - now); x = limit(x, c["peak"], circ)
        if abs(loud(x, None if circ or c["role"] == "music" else c["win"], circ) - c["lufs"]) < .15: break
    if circ and c["role"] != "music":   # start the file where the wave is quiet and level, so the codec has the least to do at the join
        m = np.atleast_2d(x); s = np.sum(m ** 2, 0) + 40 * np.sum(np.diff(m, axis=-1, append=m[:, :1]) ** 2, 0)
        w = ns(.004); q = np.convolve(np.concatenate([s[-w:], s, s[:w]]), np.ones(2 * w + 1), "valid") / (2 * w) + 3 * s
        x = np.roll(x, -int(np.argmin(q)), -1)
    return x
def write(name, x, q=.55):
    """Ogg Vorbis, written in blocks (one big write can overflow libsndfile's stack)."""
    d = PARTS if CUES.get(name, {}).get("part") else OUT; os.makedirs(d, exist_ok=True); p = os.path.join(d, name + ".ogg"); y = np.atleast_2d(x).T.astype(np.float32)
    with sf.SoundFile(p, "w", SR, y.shape[1], format="OGG", subtype="VORBIS", compression_level=1 - q) as f:
        for i in range(0, len(y), 16384): f.write(y[i:i + 16384])
    return p

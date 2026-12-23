"""Instruments and the mixing desk for the tonal cues. Bowed, blown, struck and sung, all modelled:
players drift, bows scrape, glass beats against itself, and everything sits in one hall."""
from audio_lib import *

_S = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
def hz(s):
    """'D2', 'Bb3', 'F#4' to Hz."""
    if not isinstance(s, str): return float(s)
    k = _S[s[0]] + s.count("#") - s[1:].count("b"); return 440. * 2 ** ((k + 12 * (int(s[-1]) + 1) - 69) / 12)

def _tab(f, amp, r, top_=11000, N=8192):
    k = max(1, int(min(top_ / f, 400))); n = np.arange(1, k + 1); a = amp(n, n * f); z = np.zeros(N // 2 + 1, complex); m = min(k, N // 2 - 1); z[1:m + 1] = a[:m] * np.exp(1j * r.uniform(0, TAU, m))
    y = ft.irfft(z, N) * N; y /= np.sqrt(np.mean(y ** 2)) + 1e-12; return np.append(y, y[0])
def _osc(tab, ph): p = (ph % 1.) * (len(tab) - 1); i = p.astype(np.int32); f = p - i; return tab[i] * (1 - f) + tab[i + 1] * f
def _env(n, att, dur, rel, pw=1.): t = tt(n); return (smooth(t / max(att, .002)) * (1 - smooth((t - dur) / max(rel, .01)))) ** pw
def _curve(n, pts): p = np.array(pts, float); return np.interp(tt(n), p[:, 0], p[:, 1])

def _body(seed, pts):
    r = rng("body", seed); g = np.geomspace(60, 9000, 40); b = np.interp(np.log2(g), np.log2([p[0] for p in pts]), [p[1] for p in pts]) + r.normal(0, 1.9, 40); return list(zip(g, b))
CELLO = [(50, -12), (75, -5), (110, 0), (190, 1), (300, -1), (430, 1), (650, -3), (1000, -4), (1500, -7), (2400, -10), (3300, -15), (5000, -25), (9000, -42)]
VIOLA = [(90, -14), (160, -4), (230, 1), (380, 0), (600, 1), (900, -2), (1300, -3), (2000, -6), (3000, -10), (4500, -19), (9000, -38)]
CR = 48; _FR = np.arange(CR) / CR                      # slow movement is worked out a thousand times a second, then drawn smooth
def _cw(m, lo, hi, r): return wander(m, lo * CR, hi * CR, r)
def _up(x, n): return (x[:-1, None] + np.diff(x)[:, None] * _FR).ravel()[:n]
def _phase(f, cents, n, r): return (((np.cumsum(_up(f * 2 ** (cents / 1200), n)) / SR + r.random()) % 1.) * 32768).astype(np.int32)
_tabs = {}
def _tabset(key, f, amps, r, top_, count=4):
    """A few different instruments per note, kept so they need not be built twice."""
    k = (key, round(f, 2), r.integers(count))
    if k not in _tabs: _tabs[k] = [_tab(f, a, r, top_, 32768) for a in amps]
    return _tabs[k]
def strings(f, dur, r, dyn=.6, att=1.3, rel=1.8, players=7, vib=1., spread=.7, shape=None, mute=1., body="cello", pos=0.):
    """A desk of bowed strings holding one note."""
    f = hz(f); n = ns(dur + rel + .3); m = n // CR + 3; tc = np.arange(m) * CR / SR; out = np.zeros((2, n)); hold = smooth(tc / max(att, .002)) * (1 - smooth((tc - dur) / max(rel, .01))); e = hold ** 1.3 if shape is None else np.interp(tc, *np.array(shape, float).T) * smooth(tc / .02) * (1 - smooth((tc - dur) / max(rel, .01)))
    for p in range(players):
        b0 = r.uniform(.09, .16); dark, bri = _tabset(("str", round(mute, 1)), f, [lambda k, h: k ** -(1.75 + .35 * mute) * (.25 + np.abs(np.sin(np.pi * k * b0))), lambda k, h: k ** -(1.02 + .3 * mute) * (.2 + np.abs(np.sin(np.pi * k * b0)))], r, 11000)
        rate = r.uniform(4.4, 5.7) * (1 + .08 * _cw(m, .2, 1, r)); c = 5.5 * r.standard_normal() + 4.5 * _cw(m, .1, .9, r) + 2.2 * _cw(m, 5, 24, r) + vib * r.uniform(5, 11) * smooth((tc - .4) / 1.4) * np.sin(TAU * np.cumsum(rate) * CR / SR + r.uniform(0, 6))
        lag = r.uniform(0, min(.14, att * .35)); bw = np.ones(m); tb = r.uniform(1.8, 5.)
        while tb < dur - .5: w = r.uniform(.08, .15); bw -= r.uniform(.22, .5) * np.exp(-((tc - tb) / w) ** 2 * 2.5); tb += r.uniform(2.8, 5.8)      # the bow has to turn round
        q = np.interp(tc - lag, tc, e, left=0.) * bw * (1 + .13 * _cw(m, .3, 3, r)); k = np.clip(.75 * dyn * q, 0, 1); i = _phase(f, c, n, r)
        out += pan(_up(q * (1 - k), n) * dark[i] + _up(q * k, n) * bri[i], pos + spread * (2 * (p + .5) / players - 1) * r.uniform(.7, 1))
    bow = cnoise(n, [(300, -20), (900, -6), (2300, 0), (4200, -5), (8000, -18)], r, 2) * _up(e * (.8 + .3 * _cw(m, 3, 14, r)), n); return dyn ** .7 * (eq(out / np.sqrt(players), _body(body, CELLO if body == "cello" else VIOLA)) * .8 + .016 * bow)
_BRASS = [lambda k, h: np.exp(-k / 1.7), lambda k, h: np.exp(-k / 4.2) * (1 + 1.2 * np.exp(-((h - 480) / 260) ** 2)), lambda k, h: k ** -.62 * np.exp(-h / 2600) * (1 + 1. * np.exp(-((h - 620) / 380) ** 2))]
def horn(f, dur, r, dyn=.6, att=.45, rel=.9, players=4, growl=0., shape=None, spread=.45, pos=0.):
    """Low brass: brightness opens with loudness, the way lips do it."""
    f = hz(f); n = ns(dur + rel + .2); m = n // CR + 3; tc = np.arange(m) * CR / SR; out = np.zeros((2, n)); e = (smooth(tc / max(att, .002)) * (1 - smooth((tc - dur) / rel))) ** 1.2 if shape is None else np.interp(tc, *np.array(shape, float).T) * smooth(tc / .02) * (1 - smooth((tc - dur) / rel))
    for p in range(players):
        T3 = _tabset("horn", f, _BRASS, r, 9000); lag = r.uniform(0, .05); q = np.interp(tc - lag, tc, e, left=0.) * (1 + .07 * _cw(m, .5, 5, r)); c = 4 * r.standard_normal() + 3 * _cw(m, .2, 1.5, r) + 3 * _cw(m, 4, 14, r) - 38 * np.exp(-np.maximum(tc - lag, 0) / .045)
        b = np.clip(dyn * q * 1.15, 0, 1); w0, w2 = np.clip(1 - 2 * b, 0, 1), np.clip(2 * b - 1, 0, 1)
        if growl: q = q * (1 + growl * (.5 * np.sin(TAU * np.cumsum(27 * (1 + .2 * _cw(m, .5, 6, r))) * CR / SR) + .5 * _cw(m, 14, 45, r)) * b)
        i = _phase(f, c, n, r); out += pan(_up(q * w0, n) * T3[0][i] + _up(q * (1 - w0 - w2), n) * T3[1][i] + _up(q * w2, n) * T3[2][i], pos + spread * (2 * (p + .5) / players - 1))
    y = out / np.sqrt(players); return dyn ** .8 * (sat(y * .7, 1 + 1.5 * growl) if growl else y * .8)
def glass(f, dur, r, att=1.6, rel=3., amp=1., pos=0., air_=.25):
    """Bowed glass: each mode is a pair that beats."""
    f = hz(f); n = ns(dur + rel); e = _env(n, att, dur, rel, 1.4); t = tt(n); y = np.zeros((2, n))
    for q, a in ((1, 1), (2.32, .11), (4.25, .03)):
        for s in (-1, 1): g = f * q + s * r.uniform(.08, .45); y += pan(a * np.sin(TAU * g * t + 1.4 * wander(n, .1, 1.2, r) + r.uniform(0, 6)) * (1 + .3 * wander(n, .2, 2.5, r)), pos + s * .35)
    return amp * .5 * e * (y + air_ * .3 * np.stack([drone(n, (f * np.array([.996, 1, 1.004]), .35, np.ones(3)), r) for _ in range(2)]))
def chime(f, r, vel=.6, t60=3.2, pos=0., wood=.0):
    """Struck glass with a felt tip."""
    f = hz(f); q = np.array([1, 2.32, 4.25, 6.63, 9.4]); fr = np.concatenate([f * q * (1 + s) for s in (-.0006, .0007)]); a = np.tile(q ** -1.1 * np.exp(-f * q / (2600 + 3000 * vel)), 2); d = np.tile(t60 * q ** -.75, 2)
    y = conv(pulse(.0007), bank(fr, d, a, t60 * 1.1, r.uniform(0, .4, 10))); y[:ns(.002)] *= np.linspace(0, 1, ns(.002)); return vel * .55 * pan(y, pos)
def felt(f, r, vel=.5, dur=7., pos=0.):
    """A soft piano with felt on the strings: three strings a note, two-stage decay, the action just audible."""
    f = hz(f); K = int(min(4600 / f, 40)); k = np.arange(1, K + 1); B = 1.6e-4 * (f / 220) ** 1.2; fk = k * f * np.sqrt(1 + B * k * k); a = (.12 + np.abs(np.sin(np.pi * k * .118))) * np.exp(-fk / (520 + 1500 * vel)) * k ** -.45; T1 = 10 * (165 / f) ** .5 / (1 + .3 * (k - 1)); y = np.zeros((2, ns(dur)))
    for c, p in ((-.45, -.25), (.05, 0), (.5, .25)):
        g = fk * 2 ** (c * r.uniform(.6, 1.3) / 1200); s = bank(np.concatenate([g, g * 1.00008]), np.concatenate([T1 * .22, T1]), np.concatenate([a, .33 * a]), dur, r.uniform(-.2, .2, 2 * K)); y += pan(s, pos + p)
    y = conv(y, pulse(.0011))[:, :ns(dur)]; m = ns(.16); th = paint(m, lambda t, h: np.exp(-t / .03) * hump(h, 210, 1.1) + .22 * np.exp(-t / .012) * hump(h, 1500, 1.2), r, 1, 512); add(y, stereo(unit(th)), 0, .018 + .03 * vel); y[:, :ns(.0015)] *= np.linspace(0, 1, ns(.0015)); y[:, -ns(.8):] *= np.linspace(1, 0, ns(.8)) ** 2; return vel * .34 * y
def drum(r, f=46, t60=1.5, hard=.35, dur=3.2, pos=0.):
    """A drum as wide as a table: skin modes that sag, stick, shell."""
    q = np.array([1, 1.59, 2.14, 2.30, 2.65, 2.92, 3.16, 3.5, 3.6, 4.06, 4.6, 5.13]); n = ns(dur); t = tt(n); y = np.zeros(n)
    for i, m in enumerate(q): y += (1 if i == 0 else .62 * m ** -.9) * r.uniform(.7, 1.1) * np.sin(TAU * np.cumsum(f * m * (1 + .16 * np.exp(-t / .05))) / SR + r.uniform(0, .5)) * np.exp(-6.9 * t / (t60 * m ** -1.05))
    y = conv(y, pulse(.007 - .005 * hard))[:n]; s = paint(ns(.2), lambda q_, h: np.exp(-q_ / .014) * (hump(h, 900, 1.6) + .5 * hump(h, 260, .8)), r, 1, 256); a = ns(.0008 + .005 * (1 - hard) ** 2); s[:a] *= smooth(np.arange(a) / a); add(y, unit(s), 0, .10 + .3 * hard); return pan(top(sat(y, 1.2)), pos)
def _line(notes, n, r, glide):
    """Pitch, time since the note began, and loudness of a phrase: notes are leaned into from below and separated by a breath of a dip."""
    t = tt(n); lf = np.full(n, np.log2(hz(notes[0][1]))); on = np.zeros(n); p = np.array([(a[0], a[2]) for a in notes]); w = np.hanning(ns(.18)); lev = sg.fftconvolve(np.interp(t, p[:, 0], p[:, 1]), w / w.sum(), "same"); sc = np.zeros(n)
    for a, b in zip(notes, notes[1:]): s = smooth((t - b[0] + glide * .5) / glide); lf = lf + s * (np.log2(hz(b[1])) - np.log2(hz(a[1])))
    for i, a in enumerate(notes):
        k = t >= a[0]; on = np.where(k, t - a[0], on)
        if a[2] > 0 or i == 0: sc -= (r.uniform(35, 70) if i == 0 or notes[i - 1][2] == 0 else r.uniform(8, 26)) * np.where(k, np.exp(-np.maximum(t - a[0], 0) / .085), 0); lev = lev * (1 - .20 * np.exp(-((t - a[0]) / .055) ** 2))
    return lf + sc / 1200, on, np.maximum(lev, 0)
def reed(notes, dur, r, pos=0., vib=1., breath=.05, glide=.13):
    """A double reed in a wooden tube: hollow, close to speech, bending into its notes."""
    n = ns(dur); t = tt(n); lf, on, lev = _line(notes, n, r, glide); v = smooth((on - .30) / .9) * np.sin(TAU * np.cumsum(4.7 * (1 + .12 * wander(n, .2, 1.4, r))) / SR); c = vib * 21 * v + 8 * wander(n, .3, 2, r) + 4 * wander(n, 5, 26, r); ph = np.cumsum(2 ** (lf + c / 1200)) / SR; f0 = hz(notes[0][1])
    odd = lambda k: np.where(k % 2 == 1, 1., .42); a = _tab(f0, lambda k, h: odd(k) * k ** -1.7, r, 6000); b = _tab(f0, lambda k, h: odd(k) * k ** -.95 * np.exp(-h / 3200), r, 9000); q = np.clip(lev * .85, 0, 1); src = ((1 - q) * _osc(a, ph) + q * _osc(b, ph)) * (1 + .09 * v + .05 * wander(n, 9, 38, r)) + breath * 1.8 * r.standard_normal(n) * (.6 + .4 * np.sin(TAU * ph))
    y = eq(src, [(120, -14), (230, -3), (430, 1), (620, 0), (900, 1), (1300, -3), (1900, -5), (2700, -11), (4000, -20), (8000, -38)]); return pan(unit(y) * lev * .5, pos)
def voice(notes, dur, r, breath=.10, vib=1., tract=1., pos=0., glide=.22, dark=.5):
    """One long wordless line. notes: (seconds, note, level). The mouth moves between 'oo', 'oh' and 'ah'."""
    n = ns(dur); t = tt(n); lf, on, lev = _line(notes, n, r, glide); c = vib * 24 * smooth((on - .45) / 1.1) * np.sin(TAU * np.cumsum(5.1 * (1 + .09 * wander(n, .2, 1.4, r))) / SR) + 9 * wander(n, .3, 2, r) + 5 * wander(n, 6, 30, r)
    ph = np.cumsum(2 ** (lf + c / 1200)) / SR; f0 = hz(notes[0][1]); soft = _tab(f0, lambda k, h: k ** -2.1, r, 6000); full = _tab(f0, lambda k, h: k ** -1.25, r, 9000); b = np.clip(lev * (1 - dark * .6), 0, 1); src = (1 - b) * _osc(soft, ph) + b * _osc(full, ph)
    src = src * (1 + .06 * wander(n, 8, 40, r)) + breath * r.standard_normal(n) * (.45 + .55 * np.sin(np.pi * (ph % 1)) ** 2) * 1.6; o = .5 + .5 * wander(n, .08, .5, r); w = lambda q: np.clip(np.interp(q, t, o) * .6 + np.interp(q, t, lev) * .5, 0, 1)
    F = lambda q, f: hump(f, tract * (360 + 380 * w(q)), .30) + .62 * hump(f, tract * (780 + 420 * w(q)), .20) + .16 * hump(f, tract * 2550, .16) + .10 * hump(f, tract * 3350, .16) + .012; return pan(unit(tvf(src, F)) * lev * .5, pos)
def throat(f, dur, r, path, shape, rough=.3, q=.09, spread=.3):
    """A deep held note whose overtones are picked out one after another. path: (seconds, Hz) of the bright one."""
    f = hz(f); n = ns(dur); t = tt(n); out = np.zeros((2, n)); lp_ = np.interp(t, [p[0] for p in path], np.log2([p[1] for p in path])); e = _curve(n, shape)
    for s in (-1, 1):
        c = 5 * wander(n, .1, .8, r) + 3 * wander(n, 4, 16, r) + s * 3; ph = np.cumsum(f * 2 ** (c / 1200)) / SR; x = _osc(_tab(f, lambda k, h: k ** -.8 * np.exp(-h / 3000), r, 5000), ph) * (1 + rough * np.sin(TAU * ph * .5) + .3 * rough * wander(n, 18, 60, r))
        y = tvf(x, lambda z, h: .30 * lowp(h, 190, 14) + hump(h, 2 ** np.interp(z, t, lp_), q) + .35 * hump(h, 2 ** np.interp(z, t, lp_) * 2.02, q) + .10 * hump(h, 520, .5)); out += pan(unit(y), s * spread)
    return .45 * out * e
def pad_air(fs, dur, r, att=3., rel=4., q=.55, amp=1., shape=None, tilt=.8):
    """Air that has a chord in it."""
    n = ns(dur + rel); fs = np.array([hz(f) for f in fs]); f = np.concatenate([fs * 2 ** (c / 1200) for c in (-7, 0, 6)]); a = (fs[0] / f) ** tilt * r.uniform(.7, 1.2, len(f)); e = _env(n, att, dur, rel, 1.3) if shape is None else _curve(n, shape); h = bank(f, q * r.uniform(.7, 1.4, len(f)), a, min(4, q * 2.4), r.uniform(0, TAU, len(f)))
    x = cnoise(n, [(20, 0), (20000, -6)], r, 2); y = np.stack([conv(x[i], h)[:n] for i in range(2)]); return .5 * amp * y / rms(y) * e * (1 + .2 * wander(n, .1, .7, r, 2))
def sub(f, dur, r, att=2., rel=3., amp=1., shape=None):
    """Weight under everything: the ground note with just enough overtone to be heard on small speakers."""
    f = hz(f); n = ns(dur + rel); e = _env(n, att, dur, rel, 1.2) if shape is None else _curve(n, shape); ph = TAU * np.cumsum(f * (1 + .0009 * wander(n, .1, .7, r))) / SR; y = np.sin(ph) + .42 * np.sin(2 * ph + 1) + .24 * np.sin(3 * ph + 2) + .10 * np.sin(4 * ph) + .05 * np.sin(6 * ph + 1)
    return stereo(.55 * amp * y * e * (1 + .12 * wander(n, .2, 2, r)))
def pluck(f, r, vel=.5, t60=1.1, pos=0., glassy=.3):
    """Fingertip on a thick string or a wooden bar: short, round, close."""
    f = hz(f); k = np.arange(1, 15); a = np.abs(np.sin(np.pi * k * .21)) * np.exp(-k * f / (700 + 1700 * vel)) * k ** -.5; y = bank(np.concatenate([k * f * (1 + 1.2e-4 * k * k), [f * 3.93, f * 9.2]]), np.concatenate([t60 / (1 + .5 * (k - 1)), [t60 * .3, t60 * .12]]), np.concatenate([a, [glassy * .5, glassy * .22]]), t60 * 1.3)
    y = conv(pulse(.0009), y); z = unit(paint(ns(.05), lambda t, h: np.exp(-t / .006) * hump(h, 1100, 1.5), r, 1, 256)); a = ns(.0012); z[:a] *= smooth(np.arange(a) / a); add(y, z, 0, .03 + .05 * vel); return vel * .5 * pan(y, pos)

_kept = {}
def _keep(fn, key, r, takes=3):
    k = key + (int(r.integers(takes)),)
    if k not in _kept: _kept[k] = fn()
    return _kept[k]
def _seat(y, p): a = (p + 1) * np.pi / 4; return y * (np.array([[np.cos(a)], [np.sin(a)]]) * 1.4142)
_felt, _chime, _drum, _pluck = felt, chime, drum, pluck
def felt(f, r, vel=.5, dur=7., pos=0.): v = max(.1, round(vel * 8) / 8); return _seat(_keep(lambda: _felt(f, r, v, dur), ("felt", hz(f), v, dur), r), pos) * vel / v
def chime(f, r, vel=.6, t60=3.2, pos=0., wood=0.): v = max(.2, round(vel * 5) / 5); return _seat(_keep(lambda: _chime(f, r, v, t60), ("chime", hz(f), v, t60), r), pos) * vel / v
def pluck(f, r, vel=.5, t60=1.1, pos=0., glassy=.3): v = max(.1, round(vel * 8) / 8); return _seat(_keep(lambda: _pluck(f, r, v, t60, 0., glassy), ("pluck", hz(f), v, t60, glassy), r), pos) * vel / v
def drum(r, f=46, t60=1.5, hard=.35, dur=3.2, pos=0.): h = round(hard * 10) / 10; q = round(f); return _seat(_keep(lambda: _drum(r, q, t60, h, dur), ("drum", q, t60, h, dur), r, 4), pos)

class Desk:
    """Dry, hall and far-hall busses. ring=True closes the piece into a circle so it can repeat for ever."""
    def __init__(s, dur, ring=False): s.n = loopn(dur) if ring else ns(dur); s.ring = ring; s.dry, s.hall, s.far = (np.zeros((2, s.n), np.float32) for _ in range(3))
    def put(s, x, at, g=1., hall=.5, far=0.):
        x = stereo(x); f = addc if s.ring else add
        if g: f(s.dry, x, at, g)
        if hall: f(s.hall, x, at, hall * (g or 1.))
        if far: f(s.far, x, at, far * (g or 1.))
    def mix(s, room="score", big="gate", hall=1., far=1.):
        y = s.dry.copy()
        for b, k, g in ((s.hall, room, hall), (s.far, big, far)):
            if np.any(b): h = space(k, 2).astype(np.float32); y += g * (np.stack([cconv(b[i], h[i]) for i in range(2)]) if s.ring else np.stack([conv(b[i], h[i])[:s.n] for i in range(2)]))
        return y
def glue(y, circ=False, amt=.35, win=.35):
    """Slow, gentle bus compression: the mix leans into its own weight."""
    p = np.sqrt(np.mean(y ** 2, 0)); k = ns(win) | 1; w = np.hanning(k); w /= w.sum(); m = ft.next_fast_len(len(p) + k); q = np.maximum(ft.irfft(ft.rfft(np.pad(p, (k // 2, k // 2), mode="wrap" if circ else "edge"), m) * ft.rfft(w, m), m)[k - 1:k - 1 + len(p)], 1e-6); return y * (np.percentile(q, 80) / np.maximum(q, np.percentile(q, 20))) ** amt
SCORE = [(28, -8), (40, -2), (60, 0), (110, 0), (220, -3), (450, -7), (900, -13), (1800, -20), (3200, -27), (6000, -37), (12000, -50)]

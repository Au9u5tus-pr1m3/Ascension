"""Mechanisms the hand-made cues are assembled from: parts meeting, gas leaving, wheels on rails, motors under load."""
from audio_lib import *

def _ends(y, a=.0015, b=.006):
    """No sound starts or stops between two samples."""
    i, j = ns(a), ns(b); y[:i] *= np.linspace(0, 1, i); y[-j:] *= np.linspace(1, 0, j) ** 1.5; return y
def boom(r, f=62, t60=.35, dur=1.1, sag=.25, tau=.009):
    """Mass arriving in a structure."""
    n = ns(dur); t = tt(n); y = np.zeros(n)
    for q, a, d in ((1, 1, 1), (1.37, .6, .85), (1.94, .4, .65), (2.71, .25, .5), (3.6, .16, .4)): y += a * np.sin(TAU * np.cumsum(f * q * r.uniform(.96, 1.04) * (1 + sag * np.exp(-t / .035))) / SR) * np.exp(-6.9 * t / (t60 * d))
    return top(conv(y, pulse(tau))[:n])
def clunk(r, size=1., hard=.0008, load=.004, ringt=.16, dur=.7, low=.5, k=14, g=.16, bright=0.):
    """A machined part meeting another. size .3 = switch, 1 = lever, 3 = latch, 8 = hatch."""
    f0 = 330 / size ** .75; q = size ** .45
    m = join(beam(f0 * r.uniform(.9, 1.1), r, 8, ringt, .45), beam(f0 * 1.62 * r.uniform(.94, 1.06), r, 7, ringt * .8, .5), plate(.42 * q, .3 * q, .0085 * size ** .35, r, 7500, (6.9 / ringt * .55, .013)) + (.7,))
    y = top(conv(contact(r, load, hard, .0035 * size ** .5, k, g), bank(*m, dur))[:ns(dur)])
    if low: add(y, boom(r, 112 / size ** .35, .12 * size ** .4, min(dur, .9)), 0, low)
    n = ns(.05); add(y, top(paint(n, lambda t, f: np.exp(-t / .006) * highp(f, 1400, 12) * lowp(f, 7000, 12), r, 1, 256)), 0, .10 + bright)
    return top(y)
def gas(r, dur, t60, fc=2600, wide=1.5, body=(), whoomp=0., on=.004, rough=.35, sweep=0.):
    """Pressure leaving: turbulence whose pitch falls with the pressure."""
    n = ns(dur); y = paint(n, lambda t, f: 10 ** (-3 * t / t60) * hump(f, fc * 2 ** (sweep * np.minimum(t / dur, 1)), wide, 2) + .25 * 10 ** (-3 * t / (t60 * .6)) * hump(f, fc * .22, 1.2), r, 1, 512)
    y = unit(y) * (1 + rough * wander(n, 12, 70, r)) * np.clip(tt(n) / on, 0, 1)
    for f, q in body: y += .5 * unit(conv(y, bank([f], [q], [1], q))[:n])
    y = _ends(top(y))
    if whoomp: add(y, boom(r, 70, .2, .5), 0, whoomp)
    return y
def whine(r, dur, pts, teeth=(1, 9, 23), amps=(.3, 1, .35), band=(180, 4200), rough=.025, t60=.03, k=24):
    """Geared motor heard through its casing. pts: (seconds, rev/s)."""
    n = ns(dur); b = bank(np.sort(np.exp(r.uniform(np.log(band[0]), np.log(band[1]), k))), r.uniform(.5, 1.6, k) * t60, r.standard_normal(k), t60 * 2)
    s = ramp(n, *pts); y = motor(n, s, r, teeth, amps, rough, 4, b); return _ends(top(bp(y, band[0] * .8, band[1])) * np.clip(s / (s.max() * .35), 0, 1) ** .7, .004, .012)
def rail(r, dur, pts, joint=.9, lo=70, body=None, grit=.3):
    """Something heavy on rollers. pts: (seconds, m/s). Rumble, roller beat and joints all follow speed."""
    n = ns(dur); v = ramp(n, *pts); x = np.cumsum(v) / SR; t = tt(n); vm = v.max() + 1e-9
    y = tvf(cnoise(n, [(25, -8), (60, 0), (160, -2), (420, -9), (1200, -19), (4000, -33), (10000, -50)], r), lambda q, f: lowp(f, 260 * 2 ** (2.2 * np.interp(q, t, v) / vm), 9) * (np.interp(q, t, v) / vm) ** 1.1)
    y = unit(y) * (1 + .3 * np.sin(TAU * x / .19) + .15 * np.sin(TAU * x / .31 + 1)); body = body or join(plate(1.6, .8, .02, r, 2600, (12, .014)), (np.array([lo, lo * 1.5, lo * 2.3]), np.array([.3, .25, .2]), np.array([3, 2, 1.4])))
    y = .55 * y + .45 * unit(conv(y, bank(*body, .5))[:n]); k = int(x[-1] / joint)
    if k: 
        at = np.interp((np.arange(k) + .5) * joint, x, t); w = np.interp(at, t, v) / vm; h = conv(contact(r, .005, .0012, .006, 10, .14), bank(*body, .6)); y += .55 * unit(conv(train(n, np.concatenate([at, at + .035 / np.maximum(w, .3)]), np.concatenate([w, .6 * w])), h)[:n]) * (v > 0)
    g = paint(n, lambda q, f: hump(f, 2100, 1.2) * (np.interp(q, t, v) / vm) ** 1.5, r, 1, 512) * (1 + .5 * wander(n, 6, 40, r)); return top(y + grit * .3 * unit(g))
def creak(r, dur, pts, modes, tau=.0012, jit=.14, dist=0.):
    n = ns(dur); f = slips(n, ramp(n, *pts) * (1 + .08 * wander(n, 1.5, 9, r)), r, jit) * np.sin(np.pi * np.clip(tt(n) / dur, 0, 1)) ** .7; y = conv(conv(f, pulse(tau)), bank(*modes, 1.2))
    return top(sat(top(y), 1 + dist) if dist else y)
def seq(dur, *parts):
    """Lay parts on a line: (time, gain, sound)."""
    y = np.zeros(ns(dur))
    for t0, g, x in parts: add(y, x, t0, g)
    return y
FULL = [(35, -10), (60, -2), (100, 0), (220, -2), (450, -4), (900, -7), (1800, -10), (3200, -14), (6000, -20), (11000, -29), (17000, -42)]     # a heavy close recording
SMALL = [(60, -22), (110, -9), (220, -2), (450, 0), (900, -1), (1800, -3), (3200, -7), (6000, -13), (11000, -22), (17000, -35)]             # a hand-sized one
TINY = [(120, -24), (250, -11), (500, -4), (1000, 0), (2000, -1), (3300, -5), (6000, -10), (11000, -19), (17000, -32)]                       # finger-sized
def finish(y, room="tube", wet=-12., pts=FULL, amt=.6, ch=1, seed=0, w=.3, tail=None, lim=9):
    y = inroom(weight(top(y), 110, 2.3, w) if w else top(y), room, wet, ch, seed, tail); return tone(y, pts, amt, lim)

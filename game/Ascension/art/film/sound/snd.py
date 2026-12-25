"""The sound of the narration, 73.1 - 120.4, made new for the shadow theatre: same music, same voice, but lamp, clockwork, paper, sand, threads, a paper sea. Then nothing, and the hit."""
import sys; sys.argv = ['x']
from kit import *
MINE = sf.read('/home/claude/work/sound/mine.wav')[0].astype('float32'); T_ = lambda d: t(d); E = np.exp; dst[:] = 0
def damp(d, k, a=.002): u = T_(d); return np.minimum(u / a, 1) * E(-k * u)
def tick(s, f, db, pan=0, k=95, click=.5):
    """A small piece of wood or brass against another."""
    u = T_(.14); x = (np.sin(tau * f * u) + .5 * np.sin(tau * 2.76 * f * u) * E(-60 * u) + .25 * np.sin(tau * 5.4 * f * u) * E(-140 * u)) * E(-k * u); x = x / (np.mean(x ** 2) ** .5) + click * noise(.14, 1500, 7000) * E(-420 * u) * 3; put(s, fade(gain(x, db), .0008, .03), pan)
def clack(s, f, db, pan=0): u = T_(.22); x = sum(a * np.sin(tau * f * r * u + p) * E(-k * u) for r, a, k, p in ((1, 1, 42, 0), (1.58, .6, 60, 1), (2.41, .4, 90, 2), (3.9, .25, 130, 3))); x = x / np.mean(x ** 2) ** .5 + .9 * noise(.22, 300, 3200) * E(-150 * u); put(s, fade(gain(x, db), .001, .05), pan)
def pluck(s, f, db, pan=0, dec=2.2, bright=1.):
    """A thread under tension, struck."""
    d = 2.6; u = T_(d); x = sum(np.sin(tau * f * k * (1 + .0004 * k * k) * u + k) * E(-(dec + 1.5 * k * k) * u) * bright ** (k - 1) / k for k in range(1, 7)); x = x * np.minimum(u / .0015, 1) + .05 * noise(d, 2500, 9000) * E(-90 * u); put(s, fade(gain(x, db), .0008, .4), pan); room(s, gain(x, db)[:int(.8 * R)], .30, 1.3)
def air(s, d, lo, hi, db, peak=.5, sharp=2.2, pan=0): u = T_(d) / d; e = np.where(u < peak, (u / peak) ** sharp, np.maximum((1 - u) / (1 - peak), 0) ** (sharp * .8)); put(s, fade(gain(noise(d, lo, hi) * e, db), .01, .05), pan)
def grains(s, d, rate, lo, hi, db, ln=(.004, .02), seed=1):
    """Many tiny things: sand, paper, rubble. rate(t) per second, db(t)."""
    g = np.random.default_rng(seed); n = int(R * d); L_, R_ = np.zeros(n + R), np.zeros(n + R); q = 0.; bank = [fade(noise(ln[1], lo, hi), .0006, ln[1] * .7) for _ in range(24)]
    while q < d:
        r = max(rate(s + q), .5); q += g.exponential(1 / r)
        if q >= d: break
        b = bank[g.integers(24)]; m = int(g.uniform(*ln) * R); b = b[:m] * np.linspace(1, 0, m) ** 1.5; v = 10 ** (db(s + q) / 20) * g.uniform(.3, 1.4); p = g.uniform(-.8, .8); i = int(q * R); L_[i:i + m] += b * v * np.sqrt(1 - p); R_[i:i + m] += b * v * np.sqrt(1 + p)
    i = round(s * R); dst[i:i + n, 0] += L_[:n]; dst[i:i + n, 1] += R_[:n]
def curve_(*k): a, b = zip(*k); return lambda x: float(np.interp(x, a, b))
def bed(s, d, lo, hi, pts, wob=0., rate=7., seed=0):
    g = np.random.default_rng(seed); u = T_(d) + s
    for pan in (-.7, .7):
        x = noise(d, lo, hi)
        if wob: m = filt(g.normal(size=len(x)), .4, rate) ; x = x * np.clip(1 + wob * m / (np.std(m) + 1e-9), 0, 3)
        put(s, x * 10 ** (np.interp(u, *zip(*pts)) / 20), pan)
# ---- voice and music exactly as before, but the last line comes a quarter of a second sooner, so that it is quiet before the cut ----
LAST = 117.10
layer('p4_horizon', 73.20, 59.20, -21.2, .32, .34, 0, [(73.2, -1), (74.37, 2.6), (75.12, -2.8), (79.2, -2.7), (83., -1.7), (90.5, -2.9), (93.14, -2.9), (93.65, .1), (94.25, -3.5), (95.70, -3.45), (96.1, -2.1), (96.52, -3.2), (98.93, -3.47), (99.6, -3.55), (110.62, -3.72), (111.57, 2.15), (112.13, 2.1), (112.94, -4.05), (114.26, -4.05), (114.95, -4.4), (116.36, -4.68), (117.10, -5.3), (119.5, -5.6), (119.80, -12), (119.99, -40), (120.05, -90), (133, -90)], True)
for ts, n, db in [(75.27, 1, -21.7), (94.30, '1B', -22.42), (99.60, 2, -21.5), (112.95, '2B', -22.54), (LAST, 3, -22.6)]: speak(ts, n, 0, db, 'narrator')
voice_music = dst.copy(); dst[:] = 0
# ---- the lamp ----
for s, db in ((73.47, -45), (73.66, -40)): u = T_(.09); put(s, fade(gain(noise(.09, 1600, 9000) * E(-55 * u), db), .001, .02), -.1)
u = T_(1.1); put(73.74, fade(gain(noise(1.1, 55, 800) * np.minimum(u / .05, 1) * E(-4.6 * u), -38), .004, .2), .05)
bed(73.75, 46.3, 70, 620, [(73.75, -54), (74.5, -58), (118.6, -58), (119.6, -52), (119.95, -62), (120.05, -90)], .55, 9)
# ---- smoke becomes a head ----
air(73.95, 2.6, 120, 900, -41, .62, 2.0, -.35); air(74.15, 2.5, 300, 2600, -46, .66, 2.4, .35); air(74.0, 2.9, 32, 110, -35, .7, 1.6)
# ---- clockwork ----
s, i = 75.95, 0
while s < 83.35: lv = np.interp(s, [75.9, 77, 80.3, 82.4, 83.0, 83.4], [-52, -45, -43.5, -36, -36, -46]); tick(s, (930, 760)[i % 2] * (1 - .12 * np.clip((s - 80.5) / 2, 0, 1)), lv, (-.22, .16)[i % 2]); (i % 4 == 0) and clack(s + .012, 205, lv + 1.5, .05); s += .17; i += 1
bed(76.1, 7.6, 45, 170, [(76.1, -62), (78, -49), (81, -46), (82.8, -39), (83.5, -60)], .5, 3)
air(82.0, 2.05, 240, 3400, -37.5, .60, 2.6, -.15); air(82.1, 1.9, 40, 160, -34, .6, 2)
# ---- the arms ----
T = [83.95, 85.10]; q = 85.85; gap = .52
while q < 90.5: T.append(q); q += gap; gap = max(gap * .90, .055)
g = np.random.default_rng(5); lastc = 0
for i, q in enumerate(T):
    d = max(.55, 1.5 - .055 * i * 1.6); side = 1 if i % 2 else -1; hit = q + d * .42
    if hit - lastc < .085 or hit > 90.45: continue
    lastc = hit; lv = np.interp(hit, [84, 86.5, 89, 90.5], [-38.5, -40, -42, -45]); air(q, d * .55, 350, 2400, lv - 4.5, .7, 2, .5 * side); clack(hit, g.uniform(330, 560), lv, .45 * side)
grains(86.0, 4.75, curve_((86, 5), (87.5, 16), (89, 60), (90.3, 110), (90.75, 60)), 1100, 7800, curve_((86, -39), (88, -36.5), (90.2, -35), (90.55, -42), (90.75, -60)), (.02, .085), 3)
air(88.1, 2.75, 220, 1700, -40, .82, 1.8)
# ---- the tower ----
s = 90.55; g = np.random.default_rng(9)
while s < 93.6: clack(s, g.choice([150, 178, 212, 236]) * g.uniform(.97, 1.03), np.interp(s, [90.5, 91, 93.4, 93.6], [-46, -40, -37.5, -44]), g.uniform(-.6, .6)); s += np.interp(s, [90.5, 93.6], [.24, .085]) * g.uniform(.75, 1.25)
bed(90.5, 3.2, 38, 130, [(90.5, -60), (92, -44), (93.6, -38)], .4, 4)
u = T_(1.9); put(93.52, fade(gain(noise(1.9, 28, 190) * np.minimum(u / .22, 1) * E(-2.4 * np.maximum(u - .3, 0)), -29.5), .02, .5)); grains(93.55, 1.6, curve_((93.5, 60), (94, 160), (95.1, 10)), 240, 3000, curve_((93.5, -40), (94, -35), (94.6, -41), (95.1, -58)), (.01, .05), 4)
# ---- sand in the glass ----
grains(94.7, 5.2, curve_((94.7, 60), (96.4, 240), (98.6, 420), (99.4, 300), (99.9, 60)), 2600, 9800, curve_((94.7, -60), (96.0, -51), (97.4, -45.5), (98.9, -45), (99.5, -52), (99.9, -70)), (.002, .009), 5)
for f, db in ((932.33, -50), (1396.9, -53), (2349.3, -58)): pluck(94.62, f, db, .1, .9, .3)
grains(96.9, 1.9, curve_((96.9, 20), (97.8, 120), (98.8, 10)), 300, 2600, curve_((96.9, -52), (97.7, -42), (98.8, -58)), (.01, .04), 6)
# ---- threads ----
near = [101.35, 102.55, 103.05, 103.45, 103.8, 104.1, 104.35, 104.6, 104.8, 105.0, 105.2]; SC = [587.33, 880., 698.46, 1174.66, 932.33, 1396.91, 1760., 1174.66, 2349.32, 1864.66, 1396.91]
for i, q in enumerate(near): pluck(q, SC[i], np.interp(q, [101, 103, 105.2], [-36, -41, -46]), (-.1, -.3, .15, -.45, .3, -.5, .5, -.2, .4, -.6, .6)[i], 1.7, .62); air(q - .42, .5, 1800, 7000, -52, .92, 3)
g = np.random.default_rng(12); far = np.sort(103.6 + 2.7 * g.random(46) ** .8)
for q in far: pluck(q, g.choice([1174.66, 1396.91, 1760., 1864.66, 2349.32, 2793.83]), np.interp(q, [103.6, 106.3], [-49, -53]), g.uniform(-.8, .8), 3.4, .4)
s = 101.5
while s < 106.9: f = 1.1 + 6.5 * np.clip((s - 102.5) / 4, 0, 1) ** 1.4; u = T_(.16); put(s, fade(gain(np.sin(tau * 73.42 * u) * E(-22 * u), np.interp(s, [101.5, 103, 106.4, 106.9], [-49, -41, -37.5, -48])), .006, .05)); s += 1 / f
air(105.2, 1.75, 300, 5200, -42, .86, 2.4)
# ---- the march ----
for i in range(4):
    for k in range(-3, 12):
        q = 106 + ((k + .5) * np.pi - i * 1.9) / 4.6
        if 106.85 < q < 108.9: clack(q, (170, 205, 236, 262)[i], -44 - 2.2 * max(q - 107.9, 0) * 3, (-.6, -.35, -.1, .15)[i])
for k in range(0, 4): q = 106.5 + (k * np.pi - .4) / 4.4; (106.8 < q < 108.1) and clack(q, 330, -40, .3)
air(107.35, .95, 700, 8800, -40, .94, 2.6, .25)      # and the step that makes no sound of wood
for f, db in ((587.33, -39), (880., -42), (1174.66, -42), (1760., -46), (2349.32, -50)): pluck(108.27, f, db, .3, .62, .35)
grains(109.7, 2.0, curve_((109.7, 20), (110.4, 160), (111.6, 12)), 500, 5200, curve_((109.7, -56), (110.4, -46), (111.7, -62)), (.004, .02), 7)
g = np.random.default_rng(21)
for q in np.sort(110.0 + 2.0 * g.random(26)): pluck(q, g.choice([2349.32, 2793.83, 3520., 3729.3, 4698.6]), -54, g.uniform(-.1, .9), 5, .25)
# ---- the paper sea ----
for side in (-.8, .8):
    d = 4.1; u = T_(d) + 111.95; w = .42 + .58 * np.sin(1.25 * u + side) ** 2; e = np.interp(u, [111.95, 112.6, 113.5, 115.2, 116.05], [0, 1, 1, .25, 0]); x = noise(d, 60, 260) * .7 + noise(d, 300, 1400) * .55 * w + noise(d, 1500, 5200) * .32 * w ** 2.2; put(111.95, fade(gain(x * w * e, -38.5), .1, .3), side)
def creak(s, d, f0, f1, db, pan=0): u = T_(d); f = f0 + (f1 - f0) * u / d; j = np.cumsum(tau * f / R * (1 + .02 * np.sin(tau * 5.3 * u))); r = np.maximum(np.sin(tau * np.cumsum(18 + 9 * np.sin(tau * 1.3 * u)) / R), 0) ** 6; x = (np.sin(j) + .5 * np.sin(2.02 * j) + .3 * np.sin(3.1 * j)) * r; put(s, fade(gain(filt(x + .15 * noise(d, 200, 2200) * r, 120, 2600), db), .04, .12), pan)
creak(112.55, .75, 262, 228, -47, .15); creak(113.45, .6, 240, 276, -48, .1); creak(114.32, 1.15, 196, 132, -41, .12)
for lo, hi, c, w, db in ((1700, 4200, 113.75, .45, -43), (800, 1900, 114.15, .5, -41), (320, 820, 114.65, .55, -40), (110, 330, 115.15, .6, -38)): u = T_(2.6) + 113.2; put(113.2, fade(gain(noise(2.6, lo, hi) * E(-((u - c) / w) ** 2), db), .05, .1))
g = np.random.default_rng(3)
for q in np.sort(113.9 + 1.7 * g.random(20)): d = g.uniform(.04, .09); u = T_(d); f = g.uniform(160, 420); put(q, fade(gain(np.sin(tau * np.cumsum(f * (1 + 1.4 * u / d)) / R), -50), .004, .02), g.uniform(-.6, .6))
u = T_(.5); put(114.31, fade(gain(noise(.5, 45, 260) * E(-11 * u) + .8 * np.sin(tau * 68 * u) * E(-9 * u), -34), .002, .1), .08); clack(114.33, 142, -39, .1); clack(114.86, 176, -42, .25)
layer('p4e_desert_earth', 114.3, 4.6, -41.5, 1.1, 1.4, 3.)
# ---- the last picture ----
bed(116.9, 3.05, 34, 95, [(116.9, -58), (117.8, -42), (119.0, -38), (119.75, -36), (119.95, -90)], .3, 3)
s, i, st = 117.0, 0, .34
while s < 119.5: tick(s, (640, 540)[i % 2], np.interp(s, [117, 117.8, 119.4], [-52, -43, -44]), (-.35, -.2)[i % 2], 70); clack(s + .01, 190, -46, -.28); st = .34 if s < 118.6 else st * 1.42; s += st; i += 1
g = np.random.default_rng(31)
for q in np.sort(np.minimum(118.66 + .82 * g.random(34) ** 1.2, 119.5)): u = T_(.12); x = noise(.12, 1800, 9000) * E(-260 * u) + .7 * np.sin(tau * np.cumsum(240 + 900 * E(-60 * u)) / R) * E(-45 * u); put(q, fade(gain(x, -44), .0006, .03), g.uniform(-.85, .85))
for q in np.sort(119.15 + .72 * g.random(26) ** .9): clack(q, g.uniform(260, 620), -47, g.uniform(-.8, .8))
u = T_(.92); put(119.08, fade(gain(noise(.92, 30, 230) * (u / .92) ** 1.1, -32), .02, .06)); grains(119.1, .88, curve_((119.1, 30), (119.6, 260), (119.95, 300)), 260, 4200, curve_((119.1, -50), (119.6, -40), (119.93, -38), (119.98, -80)), (.006, .03), 8)
u = T_(.20); put(119.96, fade(gain(noise(.20, 90, 1100) * E(-26 * u), -42), .002, .05))
fx = dst.copy() * .74; dst[:] = 0
i0, i1 = round(73.1 * R), round(120.4 * R); sec = .925 * np.tanh((voice_music + fx)[i0:i1] * 1.14); out = MINE.copy(); n = round(.02 * R); w = np.linspace(0, 1, n)[:, None]; sec[:n] = sec[:n] * w + MINE[i0:i0 + n] * (1 - w); sec[-round(.004 * R):] *= np.linspace(1, 0, round(.004 * R))[:, None]; out[i0:i1] = sec
# ---- the picture falls into a line (72.8) ----
dst[:] = 0; tick(72.83, 118, -36, 0, 30, .3); u = T_(.42); put(72.80, fade(gain(np.sin(tau * np.cumsum(2300 * E(-7 * u) + 60) / R) * E(-5 * u), -47), .004, .1)); out += dst
# ---- the hit ----
dst[:] = 0; u = T_(4.2); sub = np.sin(tau * np.cumsum(33 + 40 * E(-9 * u)) / R) * E(-1.25 * u) * np.minimum(u / .003, 1); put(120.4, (sub * .42).astype('float32')); u = T_(1.6); put(120.4, noise(1.6, 45, 420) * E(-8.5 * u) * .25); put(120.4, noise(1.6, 500, 6500) * E(-34 * u) * .12, -.15); put(120.402, noise(1.6, 900, 9000) * E(-42 * u) * .10, .3)
u = T_(3.6); br = sum(np.sin(tau * f * k * u + k) / k ** 1.25 * E(-(1.1 + .55 * k) * u) for f in (58.27, 58.62, 116.54, 87.31) for k in range(1, 9)); br = br * np.minimum(u / .012, 1); br = br / np.abs(br).max(); put(120.4, br * .16); h = noise(1.2, 60, 1600) * E(-7 * T_(1.2)); room(120.41, h * .5, .55, 3.6)
hit = dst.copy(); a = round(120.4 * R); m = out[a:] + hit[a:len(out)]; out[a:] = np.where(np.abs(m) > .7, np.sign(m) * (.7 + .27 * np.tanh((np.abs(m) - .7) / .27)), m)
sf.write('/home/claude/work/sound/new.wav', out, R); print('peak', np.abs(out).max(), 'len', len(out) / R)
db = lambda q: 20 * np.log10(np.sqrt((q ** 2).mean()) + 1e-9)
print('fx against music and voice'); 
for a in range(73, 121): i, j = round(a * R), round((a + 1) * R); print(f'{a}: {db(fx[i:j]):.0f}/{db(voice_music[i:j]):.0f}', end='  ')
print(); print(' '.join(f'{a:.1f}:{db(out[round(a * R):round((a + .1) * R)]):.0f}' for a in np.arange(119, 122.4, .1)))

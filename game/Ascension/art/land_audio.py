"""Every sound of the landings: open air, water, weather, what lives there, his feet, his tools, the lander.
  python3 art/land_audio.py               all of them        python3 art/land_audio.py 0/4   a quarter of the work
  python3 art/land_audio.py step_ land_hit   only those that start so"""
from audio_flight import *; from audio_flight import _roar
MINE = {}
def snd(name, role, lufs, **k):
    def deco(fn): cue(name, role, lufs, **k)(fn); MINE.update({n: c for n, c in CUES.items() if c["base"] == name}); return fn
    return deco
OPEN = [(35, -9), (60, -2), (110, 0), (240, -1), (500, -3), (1000, -5), (2000, -8), (4000, -13), (8000, -21), (14000, -33)]
SOFT = [(40, -10), (80, -1), (150, 0), (320, -2), (700, -6), (1500, -11), (3000, -18), (6000, -28), (12000, -42)]
CLOSE = [(50, -14), (100, -4), (200, 0), (450, -1), (900, -2), (1800, -4), (3500, -7), (7000, -13), (12000, -22), (17000, -34)]
def air(y, wet=-20, pts=OPEN, amt=.5, ch=1, seed=0, room="vast", w=.25): return finish(y, room, wet, pts, amt, ch, seed, w)
def circ(t, a, D): return (t - a + D / 2) % D - D / 2                       # seconds from a, the short way round the loop
def glassy(r, f0, ratios, t60, dur, amps=None): f = np.array([f0 * q * r.uniform(.997, 1.003) for q in ratios]); return bank(f, np.array([t60 / (1 + .35 * i) for i in range(len(f))]), np.array(amps or [1 / (1 + .8 * i) for i in range(len(f))]), dur)
def grains(r, dur, rate, lo, hi, t60=.006, spread=1.3): n = ns(dur); d = dust(n, rate, r, False, spread); k = 26; b = bank(np.exp(r.uniform(np.log(lo), np.log(hi), k)), r.uniform(.5, 1.6, k) * t60, r.standard_normal(k), t60 * 3); return conv(d, b)[:n]

# ------------------------------------------------------------------ the first look
@snd("mus_land", "music", -19.5, ch=2, db=-4, note="80 s, plays once, the first time a ramp goes down on a world. The tune opens at once in the major, broad and slow, and then leaves him alone with the wind.", q=.6)
def mus_land(c):
    from audio_music import _chord, _stars, WIDE
    import audio_play as AP; strings, horn, glass, felt, drum, voice, pad_air, sub, Desk, glue, hz = AP.strings, AP.horn, AP.glass, AP.felt, AP.drum, AP.voice, AP.pad_air, AP.sub, AP.Desk, AP.glue, AP.hz
    r = rng("mus_land"); D = Desk(84.); D.put(sub("D1", 12, r, 2.0, 5), 0, .17, 0); D.put(pad_air(["D3", "A3", "E4"], 14, r, 2.2, 5, .6), 0, .16, .7, .6)
    prog = [(2.0, 9.2, ["D1", "D2", "A2", "E3", "F#3"], .62), (11.0, 8.2, ["G1", "D2", "B2", "F#3", "A3"], .74), (19.0, 7.8, ["B1", "F#2", "D3", "A3"], .64), (26.6, 7.8, ["E1", "B1", "G2", "D3", "F#3"], .60), (34.2, 7.4, ["G1", "D2", "B2", "E3", "A3"], .80), (41.4, 6.6, ["A1", "E2", "D3", "E3", "B3"], .88), (47.8, 10., ["D1", "D2", "A2", "F#3", "A3", "E4"], .96), (57.4, 8.6, ["G1", "D2", "B2", "F#3"], .54), (65.6, 12., ["D1", "A1", "D2", "A2", "E3"], .34)]
    for a, d, n_, v in prog: _chord(D, n_, a, d, r, v, .145, 2.4 if v < .85 else 1.5, 3.8, 5 if v < .85 else 6, 1.15 - .4 * v, .8, .3, .8, .07); h = hz(n_[0]); D.put(sub(h if h < 60 else h / 2, d - 1.5, r, 1.6, 3.), a, .08 + .17 * v, 0); D.put(pad_air([f for f in n_ if hz(f) > 140][-3:] + ["A4"], d - .5, r, 2.8, 4., .6), a, .07 + .10 * v, .7, .5)
    for a, d, f, v in ((4.4, 1.8, "D3", .60), (5.9, 1.9, "E3", .66), (7.5, 4.0, "A3", .86), (11.1, 4.0, "F#3", .78), (15.2, 1.7, "D3", .64), (16.6, 1.8, "E3", .70), (18.1, 4.4, "B3", .90), (22.3, 4.6, "A3", .76), (48.0, 7.0, "D3", .80), (48.1, 6.8, "A2", .74), (57.6, 6.0, "G2", .52)): D.put(horn(f, d, r, v, .9, 2.4, 5), a, .20, .85, .4)
    for a, d, f, v in ((26.8, 1.7, "D4", .5), (28.4, 1.7, "E4", .55), (30.0, 4.4, "A4", .72), (34.3, 3.4, "F#4", .66), (37.8, 1.5, "D5", .74), (39.2, 1.7, "E5", .80), (40.9, 4.6, "B5", .96), (45.4, 2.6, "A5", .92), (48.0, 7.2, "F#5", .86), (56.2, 1.8, "E5", .5), (58.2, 5.0, "D5", .46)): D.put(strings(f, d, r, v, .7, 2.4, 8, body="viola", mute=.9), a, .20, .9, .35); (v > .7 and D.put(strings(hz(f) / 2, d, r, v, .7, 2.2, 6, body="viola", mute=.8), a, .13, .9, .3))
    D.put(voice([(0, "A4", 0), (1.4, "A4", .45), (4.6, "D5", .62), (7.6, "E5", .75), (10., "F#5", .9), (15., "A5", .95), (19., "F#5", .75), (22., "E5", .55), (25., "D5", .4), (29., "A4", 0)], 29.6, r, .20, .95, 1.1), 33.2, .15, .85, .9)
    for a, d, n_, v in prog:
        for j in range(5): D.put(felt(n_[-1 - (j * 2) % 3], r, (.20 + .10 * v) * r.uniform(.7, 1.1), 6., r.uniform(-.5, .5)), a + .8 + j * (d - 1.5) / 5 + r.uniform(-.25, .25), 1.2, .55, .4)
    for a, f, v in ((66.6, "D4", .34), (68.3, "E4", .34), (70.0, "A4", .44), (72.8, "F#4", .38)): D.put(felt(f, r, v, 8.), a, 1.8, .55, .35)
    for a, f, p_ in ((1.6, "A5", -.4), (9.6, "E6", .5), (24.8, "D6", -.3), (38.8, "B5", .4), (53.4, "E6", -.5), (75.4, "A5", .3)): D.put(glass(f, 4., r, 2.2, 5., .15, p_), a, .24, .8, 1.)
    for a, g in ((2.0, .20), (11.0, .22), (34.2, .24), (47.8, .36)): D.put(drum(r, 38, 2., .12, 3.6), a, g, .9, .4)
    _stars(D, r, 3, 62, 26, ["A5", "D6", "E6", "F#6", "B5"], .17, 4.5); y = glue(D.mix(hall=.62, far=.44), amt=.10); y = tone(y, WIDE, .35); y[:, -ns(6.):] *= np.linspace(1, 0, ns(6.)) ** 1.4; return y[:, :ns(82.)]

# ------------------------------------------------------------------ beds
@snd("land_sea", "bed", -27, ch=2, loop=True, note="Surf on a shallow shore: swells that stand up, fall over and drain back through gravel.", q=.5)
def land_sea(c):
    r = rng("sea"); n = loopn(38); D = n / SR; W = [(i * D / 6 + r.uniform(-1.4, 1.4), r.uniform(.55, 1.), r.uniform(-.7, .7)) for i in range(6)]; y = np.zeros((2, n))
    for a, g, p in W:
        def f_(t, f, a=a): d = circ(t, a, D); up = smooth((d + 4.2) / 4.2) ** 2; e = np.where(d < 0, up, np.exp(-np.maximum(d, 0) / 1.9)); fc = np.where(d < 0, 190 * 2 ** (1.6 * up), 1500 * 2 ** (-.55 * np.maximum(d, 0))); wash = np.exp(-((d - 3.6) / 1.7) ** 2) * .16; return e * (hump(f, fc, 1.5) + .5 * hump(f, 95, .9)) + wash * hump(f, 3300, .8)
        x = paint(n, f_, r, 2, 2048, True); y += g * (x if p == 0 else np.stack([x[0] * (1 - max(p, 0) * .5), x[1] * (1 + min(p, 0) * .5)]))
    y += .10 * unit(cnoise(n, [(40, -4), (90, 0), (300, -8), (900, -20), (4000, -40)], r, 2)) * rms(y); return tone(y, OPEN, .35, circ=True)
@snd("land_wind", "bed", -30, ch=2, loop=True, note="Moving air over stone and grass. Loudness follows the weather.")
def land_wind(c):
    r = rng("wind"); n = loopn(30); t = tt(n); g = wander(n, .06, .5, r); h = wander(n, .1, .9, r); I = lambda q, v: np.interp(q, t, v)
    y = paint(n, lambda q, f: (1 + .75 * I(q, g)) ** 2 * (hump(f, 230 * 2 ** (.7 * I(q, g)), 1.1) + .28 * hump(f, 760 * 2 ** (.8 * I(q, h)), .55) + .05 * hump(f, 3000, 1.2)), r, 2, 2048, True); return tone(y, SOFT, .3, circ=True)
@snd("land_rain", "bed", -26, ch=2, loop=True, note="Rain on wet ground and on him.")
def land_rain(c):
    r = rng("rain"); n = loopn(17); hiss = unit(cnoise(n, [(200, -22), (700, -10), (1800, -2), (3600, 0), (7000, -4), (13000, -16)], r, 2) * (1 + .22 * wander(n, .1, .7, r, 2))); y = .55 * hiss
    for ch_ in range(2): d = dust(n, 260, r, True, 1.5); b = bank(np.exp(r.uniform(np.log(900), np.log(6500), 30)), r.uniform(.3, 1.4, 30) * .006, r.standard_normal(30), .02); y[ch_] += .75 * unit(cconv(d, b)); d = dust(n, 24, r, True, 1.2); b = bank(np.exp(r.uniform(np.log(260), np.log(900), 16)), r.uniform(.4, 1.3, 16) * .02, r.standard_normal(16), .06); y[ch_] += .5 * unit(cconv(d, b))
    return tone(y, [(60, -16), (150, -8), (400, -4), (1000, -3), (2400, 0), (5000, -3), (9000, -10), (15000, -24)], .4, circ=True)
@snd("land_storm", "bed", -25, ch=2, loop=True, note="The storm itself: a low body of wind with gusts that shove.")
def land_storm(c):
    r = rng("storm"); n = loopn(32); t = tt(n); g = wander(n, .08, .8, r); I = lambda q, v: np.interp(q, t, v)
    y = paint(n, lambda q, f: (1 + .85 * I(q, g)) ** 2.4 * (hump(f, 130 * 2 ** (.8 * I(q, g)), 1.25) + .45 * hump(f, 420 * 2 ** (1.0 * I(q, g)), .8) + .10 * hump(f, 1700 * 2 ** (.6 * I(q, g)), .9)), r, 2, 2048, True); y += .5 * rms(y) * unit(cnoise(n, [(24, -6), (40, 0), (70, -3), (130, -16), (400, -40)], r, 2) * (1 + .5 * wander(n, .2, 2, r))); return tone(y, OPEN, .3, circ=True)
@snd("land_drone", "bed", -31, ch=2, loop=True, note="The scout drone from inside: four small rotors a little out of step, and the air they push.")
def land_drone(c):
    r = rng("drone"); n = loopn(14); t = tt(n); D = n / SR; y = np.zeros((2, n))
    for i in range(4):
        f = 84 + 5.3 * i + r.uniform(-1.5, 1.5); q = f * (1 + .022 * wander(n, .15, 1.6, r)); q *= round(q.sum() / SR) / (q.sum() / SR); ph = np.cumsum(q) / SR; p = (-.7, .7, -.35, .35)[i]; s = sum(np.sin(2 * np.pi * (k * ph + r.random())) * k ** -.8 * np.exp(-((np.log2(f * k / 250)) / 1.3) ** 2) * (1 + .5 * wander(n, .4, 5, r)) for k in range(1, 13)); y += np.stack([s * (1 - max(p, 0) * .6), s * (1 + min(p, 0) * .6)])
    a = unit(cnoise(n, [(200, -30), (600, -12), (1400, -3), (2600, 0), (5000, -8), (9000, -22)], r, 2)); return tone(.62 * unit(y) + .42 * a * (1 + .2 * np.sin(2 * np.pi * round(177 * D) / D * t)), SOFT, .35, circ=True)
@snd("land_life", "bed", -35, ch=2, loop=True, note="Small life close by: wet ticks, slow bubbles, a glassy breath now and then.")
def land_life(c):
    r = rng("life"); n = loopn(34); y = np.zeros((2, n))
    for ch_ in range(2): y[ch_] += .7 * unit(bubbles(n, 3.2, r, 420, 2600, True, .2)); s = swarm(n, r, 15, 8, (.09, .24)); b = bank(np.exp(r.uniform(np.log(1500), np.log(5200), 14)), r.uniform(.4, 1.4, 14) * .008, r.standard_normal(14), .03); y[ch_] += .55 * unit(cconv(s, b))
    for i in range(7): f = r.choice([392, 440, 523.25, 587.3, 659.3]); x = glassy(r, f, (1, 2.01, 3.03, 4.9), 2.6, 4.2); e = swell(len(x), 0, 1.5, 1.7, 4.1); addc(y, pan(x * e, r.uniform(-.8, .8)), r.uniform(0, n / SR), .05 / rms(x))
    return tone(y, [(120, -18), (260, -8), (520, -3), (1100, 0), (2300, -2), (4600, -8), (9000, -18), (15000, -32)], .35, circ=True)
@snd("land_engine", "flight", -18, ch=2, loop=True, note="The lander's four engines from inside its cabin.")
def land_engine(c):
    r = rng("lander"); n = loopn(14); y = _roar(n, r, True, [(24, -8), (40, 0), (66, -1), (120, -6), (260, -20), (900, -46)], [(80, -12), (160, -2), (330, 0), (700, -3), (1500, -9), (3000, -18), (7000, -33)], .45, .22, ((61.7, [-2, 0, -5, -7, -9, -12, -14], .34), (92.5, [-3, -1, -6, -10], .18))); return tone(weight(sat(y * .42, 1.3), 90, 2.6, .5, True), [(28, -6), (45, 0), (80, 0), (150, -1), (300, -4), (600, -8), (1200, -13), (2400, -20), (4500, -29), (9000, -42)], .6, circ=True)
@snd("land_rush", "flight", -20, ch=2, loop=True, note="Air tearing past the glass on the way down.")
def land_rush(c):
    r = rng("rush"); n = loopn(14); t = tt(n); g = wander(n, .4, 3, r); I = lambda q, v: np.interp(q, t, v); y = paint(n, lambda q, f: (1 + .35 * I(q, g)) * (hump(f, 420 * 2 ** (.35 * I(q, g)), 1.3) + .5 * hump(f, 1500 * 2 ** (.4 * I(q, g)), .9) + .5 * hump(f, 70, .8)), r, 2, 1024, True) * (1 + .3 * wander(n, 8, 30, r, 2)); return tone(y, [(30, -6), (55, 0), (110, -1), (260, -2), (600, -4), (1300, -8), (2600, -15), (5200, -25), (10000, -38)], .45, circ=True)
@snd("land_scan_hum", "tool", -34, loop=True, note="The scanner reading: a dish turning, a glass tone that tightens.")
def land_scan_hum(c):
    r = rng("hum"); n = loopn(5); y = harm(n, 311, [-3, 0, -8, -12, -20], r, .3, .001, (.4, 3)) + .5 * harm(n, 466.5, [-4, -6, -14], r, .4, .001, (.5, 4)); y = unit(y) + .35 * unit(cconv(swarm(n, r, 5, 18, (.05, .07)), bank(np.exp(r.uniform(np.log(1800), np.log(4200), 10)), r.uniform(.5, 1.5, 10) * .008, r.standard_normal(10), .03))); return tone(y, SMALL, .4, circ=True)
@snd("land_drill", "machine", -22, loop=True, note="The team's drill turning in rock.")
def land_drill(c):
    r = rng("drill"); n = loopn(6); s = 21 * (1 + .05 * wander(n, .5, 4, r)); m = motor(n, s, r, (1, 7, 19), (1, .7, .3), .04); g = unit(cconv(dust(n, 420, r, True, 1.4), bank(np.exp(r.uniform(np.log(300), np.log(3800), 34)), r.uniform(.4, 1.5, 34) * .009, r.standard_normal(34), .04))) * (1 + .5 * wander(n, 3, 14, r)); lo = unit(cnoise(n, [(40, -6), (80, 0), (170, -4), (500, -18), (2000, -40)], r)) * (1 + .4 * np.sin(TAU * snap(21, n) * tt(n))); return tone(.6 * unit(m) + .7 * g + .7 * lo, CLOSE, .5, circ=True)

# ------------------------------------------------------------------ tools and hands
@snd("land_scan_up", "tool", -26, win=.2, note="The scanner comes up and its dish opens.")
def scan_up(c): r = rng("su"); return finish(seq(.8, (0, .5, top(paint(ns(.25), lambda t, f: np.sin(np.pi * np.clip(t / .25, 0, 1)) * hump(f, 700, 1.2), r, 1, 512))), (.10, .5, clunk(r, .35, .0004, .002, .05, .3, low=.1)), (.14, .34, whine(r, .34, [(0, 4), (.15, 50), (.34, 36)], band=(700, 5200))), (.44, .4, top(glassy(r, 622, (1, 2.0, 3.01), .22, .34)))), "tube", -24, SMALL)
@snd("land_scan_down", "tool", -29, win=.2, note="And folds away.")
def scan_down(c): r = rng("sd"); return finish(seq(.6, (0, .3, whine(r, .26, [(0, 40), (.2, 14), (.26, 2)], band=(600, 4600))), (.24, .6, clunk(r, .4, .0005, .002, .05, .3, low=.15))), "tube", -24, SMALL)
@snd("land_ping", "tool", -24, win=.3, note="The scanner calls: a struck note that runs out over the ground.")
def ping(c):
    r = rng("ping"); x = glassy(r, 493.9, (1, 1.503, 2.01, 3.02, 4.2), 1.1, 1.9, [1, .5, .35, .18, .08]); n = len(x); y = top(x) * np.clip(tt(n) / .006, 0, 1); a = top(paint(n, lambda t, f: np.exp(-t / .5) * smooth(t / .05) * hump(f, 1200 * 2 ** (1.1 * np.minimum(t, 1.4)), .5), r, 1, 1024)); return air(y + .16 * a, -13, SMALL, .35)
@snd("land_answer", "tool", -25, win=.3, takes=3, note="Something worth a look answers.")
def answer(c):
    r = rng(c["name"]); f = [659.3, 740, 587.3][c["take"] - 1]; y = seq(1.5, (0, .8, top(glassy(r, f, (1, 2.0, 2.98), .5, 1.1))), (.13, 1, top(glassy(r, f * 1.335, (1, 2.0, 2.98, 5.1), .8, 1.3)))); return air(y, -12, SMALL, .3)
@snd("land_read", "tool", -24, win=.3, note="A thing has been read.")
def read(c): r = rng("read"); return finish(seq(1.3, (0, .35, clunk(r, .22, .0003, .001, .03, .2, low=0)), (.05, .7, top(glassy(r, 587.3, (1, 2.0, 3.0), .5, 1.0))), (.15, .8, top(glassy(r, 880, (1, 2.0, 3.0), .7, 1.1)))), "tube", -20, SMALL, .3)
@snd("land_no", "tool", -27, win=.2, note="Not possible.")
def no(c): r = rng("no"); return finish(seq(.5, (0, 1, clunk(r, .9, .001, .004, .08, .3, low=.5)), (.11, .7, clunk(r, 1.1, .001, .004, .08, .3, low=.5))), "tube", -22, SMALL, .4)
@snd("land_kneel", "body", -29, win=.3, takes=3, note="He goes down on one knee.")
def kneel(c): r = rng(c["name"]); return finish(seq(.9, (0, .4, creak(r, .3, [(0, 40), (.15, 90), (.3, 50)], beam(240, r, 6, .06), .001)), (.08, .4, top(paint(ns(.4), lambda t, f: np.sin(np.pi * np.clip(t / .4, 0, 1)) ** 2 * hump(f, 420, 1.4), r, 1, 512))), (.36, .9, boom(r, 84, .10, .3)), (.37, .35, top(grains(r, .22, 500, 500, 3200) * decay(ns(.22), .12)))), "tube", -30, CLOSE, .4)
@snd("land_take", "body", -24, win=.2, takes=3, note="Something living comes away from the ground: a slow stretch, a wet let-go.")
def take_(c): r = rng(c["name"]); st = creak(r, .42, [(0, 24), (.3, 70), (.42, 140)], join(beam(170, r, 6, .05), beam(390, r, 5, .03)), .0024, .3); return finish(seq(1.0, (0, .45, st), (.05, .35, top(bubbles(ns(.5), 60, r, 260, 1500))), (.42, 1., boom(r, 150, .06, .2, tau=.004)), (.425, .5, top(paint(ns(.3), lambda t, f: np.exp(-t / .05) * hump(f, 1400, 1.4), r, 1, 256))), (.46, .3, top(bubbles(ns(.35), 45, r, 500, 2600)))), "tube", -28, CLOSE, .45)
@snd("land_stow", "tool", -25, win=.2, takes=2, note="Into a carrier: a cap turned and a small seal.")
def stow(c): r = rng(c["name"]); return finish(seq(.9, (0, .5, clunk(r, .5, .0005, .002, .06, .3, low=.2)), (.12, .25, rail(r, .22, [(0, .2), (.1, .8), (.22, .1)], .05, 240)), (.35, .9, clunk(r, .8, .0006, .003, .08, .3, low=.3)), (.38, .22, gas(r, .4, .22, 3200, 1.3)), (.47, .35, top(glassy(r, 698, (1, 2.0, 3.01), .25, .4)))), "tube", -24, SMALL, .4)
@snd("land_drop", "tool", -26, win=.2, note="A carrier opened and emptied on the ground.")
def drop_(c): r = rng("drop"); return finish(seq(.8, (0, .5, clunk(r, .6, .0005, .002, .06, .3, low=.2)), (.06, .3, gas(r, .3, .16, 2600, 1.3)), (.34, .9, boom(r, 120, .07, .25, tau=.005)), (.35, .4, top(grains(r, .2, 700, 400, 2600) * decay(ns(.2), .12)))), "tube", -28, CLOSE, .4)
@snd("land_hand", "tool", -24, win=.3, note="Everything he carries goes into the machine's rack.")
def hand_(c): r = rng("hand"); return finish(seq(1.5, *[(.0 + .17 * i, .7, clunk(r, .8 + .1 * i, .0006, .003, .08, .3, low=.3)) for i in range(4)], (.80, .5, whine(r, .4, [(0, 3), (.15, 34), (.4, 4)], band=(300, 3200))), (1.16, .9, clunk(r, 1.6, .0008, .004, .12, .3, low=.5))), "tube", -24, CLOSE, .4)
@snd("land_flinch", "life", -23, win=.2, takes=2, note="It starts under his fingers.")
def flinch(c): r = rng(c["name"]); return finish(seq(.6, (0, .8, creak(r, .16, [(0, 220), (.06, 420), (.16, 160)], join(beam(520, r, 6, .04), beam(1300, r, 5, .02)), .0006)), (.03, .5, top(paint(ns(.35), lambda t, f: np.exp(-t / .07) * hump(f, 2300, 1.1), r, 1, 256))), (.12, .3, top(bubbles(ns(.3), 60, r, 700, 3200)))), "tube", -30, CLOSE, .4)
@snd("land_call", "machine", -23, win=.3, takes=2, note="One of the team calls: a run of servo notes, asking.")
def call_(c):
    r = rng(c["name"]); y = np.zeros(ns(1.5)); f = 540 if c["take"] == 1 else 600
    for i, (t0, a, b, d) in enumerate(((0, 1, 1.12, .12), (.17, 1.12, 1.26, .12), (.40, 1.0, 1.52, .26), (.78, 1.26, 1.9, .30))): n = ns(d); ph = np.cumsum(f * np.linspace(a, b, n) * (1 + .01 * np.sin(TAU * 31 * tt(n)))) / SR; x = sum(g * np.sin(TAU * k * ph) for k, g in ((1, 1), (2, .5), (3, .28), (5, .1))) * np.sin(np.pi * np.linspace(0, 1, n)) ** .6; add(y, conv(x, bank(np.array([620, 1180, 2100, 3300.]), np.array([.02, .016, .01, .008]), np.array([1, .8, .5, .3]), .05))[:n], t0)
    return air(top(y), -14, SMALL, .3)
@snd("land_freed", "machine", -23, win=.3, note="A stone lifts and a steel leg comes out from under it.")
def freed(c): r = rng("freed"); return air(seq(1.7, (0, .7, rail(r, .5, [(0, .1), (.35, .7), (.5, .2)], .3, 60, grit=1.2)), (.42, 1, boom(r, 70, .2, .6)), (.44, .7, top(grains(r, .5, 260, 250, 1900, .012) * decay(ns(.5), .3))), (.70, .7, whine(r, .5, [(0, 4), (.2, 30), (.5, 6)], band=(240, 2600))), (1.18, .8, clunk(r, 1.6, .001, .004, .12, .4, low=.6))), -24, CLOSE)
@snd("land_mech_step", "machine", -27, win=.1, takes=4, note="A foot of the team's machines on soil.")
def mech_step(c): r = rng(c["name"]); return finish(seq(.4, (0, .8, boom(r, 92, .08, .25, tau=.004)), (0, .5, clunk(r, .9, .0016, .004, .05, .25, low=.1)), (.01, .4, top(grains(r, .14, 600, 500, 3000) * decay(ns(.14), .08))), (.10, .2, whine(r, .16, [(0, 20), (.08, 44), (.16, 8)], band=(500, 3600)))), "tube", -34, CLOSE, .4)
@snd("land_place", "music", -27, ch=2, note="He has come to somewhere: a slow breath of glass and brass.")
def place_(c):
    r = rng("place"); n = ns(6); y = np.zeros((2, n))
    for i, (f, g, p) in enumerate(((146.8, .8, 0), (220, .7, -.4), (293.7, .6, .4), (369.99, .42, -.6), (440, .34, .6), (659.3, .16, 0))): x = glassy(r, f, (1, 2.0, 3.0, 4.01), 4.5, 6); add(y, pan(top(x) * swell(len(x), .02 * i, 1.1 + .12 * i, 1.6, 5.9), p), 0, g)
    return tone(inroom(y, "vast", -7, 2), [(60, -12), (120, -2), (250, 0), (500, -3), (1000, -8), (2000, -15), (4000, -26), (9000, -44)], .35)
@snd("land_warn", "tool", -21, win=.4, note="The lander's warning in his ear: two struck brass notes, falling.")
def warn_(c): r = rng("warn"); b = lambda f: top(bank(np.array([f, f * 2.0, f * 2.98, f * 4.1, f * 5.4]), np.array([.6, .45, .3, .2, .12]), np.array([1, .8, .55, .3, .2]), .9)); return finish(seq(2.0, (0, 1, b(392)), (.30, 1, b(293.7)), (.92, .8, b(392)), (1.22, .8, b(293.7))), "tube", -16, SMALL, .35)

# ------------------------------------------------------------------ his body
@snd("land_jet", "body", -19, win=.2, takes=3, note="The jets in his calves: a hard short push.")
def jet_(c): r = rng(c["name"]); n = ns(.95); e = np.interp(tt(n), [0, .02, .10, .60, .75, .95], [0, 1.2, 1, .85, .2, 0]); y = top(paint(n, lambda t, f: hump(f, 620 * 2 ** (.5 * np.minimum(t, .6)), 1.5) + .5 * hump(f, 2600, .9) + .7 * hump(f, 90, .8), r, 1, 512) * (1 + .4 * wander(n, 20, 90, r))) * e; add(y, boom(r, 66, .16, .5), 0, .7); add(y, clunk(r, .5, .0005, .002, .05, .2, low=0), 0, .25); return finish(y, "tube", -26, CLOSE, .4)
@snd("land_jet_empty", "body", -27, win=.2, note="Nothing left in them yet.")
def jet_empty(c): r = rng("je"); return finish(seq(.7, (0, .5, clunk(r, .4, .0005, .002, .05, .2, low=.1)), (.05, .5, gas(r, .5, .2, 1900, 1.2)), (.22, .3, clunk(r, .3, .0004, .002, .04, .2, low=0))), "tube", -28, SMALL, .4)
@snd("land_thud", "body", -20, win=.2, takes=3, note="Both feet after a long way down.")
def thud(c): r = rng(c["name"]); return finish(seq(.9, (0, 1, boom(r, 58, .2, .6)), (.0, .5, clunk(r, 2.2, .002, .008, .10, .4, low=.6)), (.01, .6, top(grains(r, .3, 900, 260, 2600, .008) * decay(ns(.3), .2))), (.05, .3, creak(r, .28, [(0, 70), (.1, 110), (.28, 40)], beam(210, r, 6, .06), .0012))), "tube", -30, FULL, .45)
@snd("land_hurt", "body", -18, win=.2, takes=3, note="Something gets through the shell: a blow, a crack in glass, a tear in his hearing.")
def hurt(c): r = rng(c["name"]); y = seq(1.3, (0, 1, boom(r, 72, .16, .5)), (0, .7, clunk(r, 1.8, .0006, .004, .12, .5, low=.4)), (.01, .55, top(conv(train(ns(.4), .004 + np.sort(r.uniform(0, .10, 9)), r.uniform(.3, 1, 9)), glassy(r, 1850, (1, 1.47, 2.2, 2.9, 3.7), .07, .3))[:ns(.7)]))); n = ns(1.0); add(y, top(paint(n, lambda t, f: np.exp(-t / .22) * hump(f, 1700 * 2 ** (-1.2 * t), .4), r, 1, 512) * (1 + wander(n, 18, 60, r))), .04, .30); return finish(y, "tube", -22, FULL, .4)
def _strain(r, k): return seq(2.6, (0, .8, creak(r, 1.1, [(0, 12), (.6, 30 + 14 * k), (1.1, 16)], join(beam(120, r, 8, .4), plate(.6, .4, .008, r, 3000, (18, .02))), .0016, .2 + .3 * k)), (.35, .4 + .2 * k, creak(r, .8, [(0, 40), (.5, 90), (.8, 30)], beam(320, r, 7, .2), .0009)), *[(.5 + .33 * i, .4 + .1 * k, clunk(r, .5, .0005, .002, .08, .3, low=.1)) for i in range(k + 1)], (.2, .3 * k, top(paint(ns(1.8), lambda t, f: np.sin(np.pi * np.clip(t / 1.8, 0, 1)) * hump(f, 900, .5), r, 1, 512) * (1 + wander(ns(1.8), 9, 44, r)))))
for k in (1, 2, 3): snd(f"land_body_{k}", "body", -23 + 1.5 * k, win=.4, note=f"His body, stage {k}: seams under load.")(lambda c, k=k: finish(_strain(rng("body", k), k), "tube", -20, FULL, .4))
@snd("land_fall", "body", -18, ch=2, win=.4, note="He goes down: motors run out, hearing narrows to a tone, and that stops.")
def fall_(c):
    r = rng("fall"); n = ns(4.2); y = np.zeros(n); add(y, thud(dict(name="f0")), 0, .9); add(y, whine(r, 2.2, [(0, 40), (.6, 24), (2.2, 1)], (1, 7, 15), (.6, 1, .4), (90, 1500)), .15, .55); add(y, _strain(r, 3), .1, .6); add(y, boom(r, 48, .3, .9), .62, .9); t = tt(n); y += .12 * np.sin(TAU * 1240 * t) * np.interp(t, [0, .9, 1.7, 3.1, 3.16, 4.2], [0, .1, 1, .8, 0, 0]); y = tvf(y, lambda q, f: lowp(f, 9000 * 2 ** (-4.2 * np.clip(q / 2.4, 0, 1)), 12) + .8 * hump(f, 1240, .08)); return finish(y, "tube", -18, FULL, .25, 2)

# ------------------------------------------------------------------ weather that strikes
def _crack(r, k=26): n = ns(.5); at = np.sort(np.abs(r.normal(0, .022, k))); return top(conv(train(n, at, r.uniform(.2, 1, k) * np.where(at < .004, 2, 1)), np.r_[np.linspace(0, 1, 6), np.linspace(1, -1, 26), np.linspace(-1, 0, 10)])[:n])
def _rumble(r, dur, f0=95, tail=1.6): n = ns(dur); t = tt(n); e = np.zeros(n); [np.add(e, r.uniform(.3, 1) * np.exp(-np.maximum(t - a, 0) / r.uniform(.25, .8)) * smooth((t - a) / .06) * np.exp(-a / tail), out=e) for a in np.sort(r.uniform(0, dur * .7, int(9 * dur)))]; return top(paint(n, lambda q, f: np.interp(q, t, e) * (hump(f, f0 * 2 ** (-.7 * np.clip(q / dur, 0, 1)), 1.2) + .30 * hump(f, 340 * 2 ** (-1.4 * np.clip(q / dur, 0, 1)), 1.)), r, 1, 2048))
@snd("land_hit_bolt", "weather", -11, win=.3, takes=2, note="Lightning beside him: the air splits, then the whole sky follows.", q=.6)
def hit_bolt(c): r = rng(c["name"]); return tone(weight(seq(6.0, (0, 1.2, _crack(r, 44)), (.015, .8, _crack(r, 30)), (.05, .6, _crack(r, 18)), (0, .8, boom(r, 46, .5, 1.3)), (.03, 1.0, _rumble(r, 5.8, 120, 1.2))), 90, 2.4, .4), [(28, -4), (50, 0), (100, 0), (220, -2), (500, -4), (1100, -6), (2400, -9), (5000, -14), (10000, -24)], .35)
@snd("land_thunder_far", "weather", -21, ch=2, win=.6, takes=3, note="Thunder a long way out.")
def far_(c): r = rng(c["name"]); return tone(inroom(_rumble(r, r.uniform(6.5, 9), r.uniform(58, 80), 3.4), "vast", -6, 2), [(28, -4), (48, 0), (90, -1), (180, -6), (360, -14), (800, -26), (2000, -44)], .35)
@snd("land_warn_bolt", "weather", -21, win=.4, takes=2, note="The ground prickles: a static crawl that thickens.")
def warn_bolt(c): r = rng(c["name"]); n = ns(2.1); rate = ramp(n, (0, 12), (1.2, 90), (2.0, 700)); d = conv(dust(n, rate, r, False, 1.5), bank(np.exp(r.uniform(np.log(1400), np.log(7800), 26)), r.uniform(.3, 1.3, 26) * .005, r.standard_normal(26), .02))[:n]; h = harm(n, 118, [0, -3, -4, -8, -10, -14, -18], r, .3, .001, (1, 6)) * ramp(n, (0, .02), (1.4, .3), (2.05, 1)); return air((top(d) + .35 * top(h)) * ramp(n, (0, .25), (2.0, 1), (2.1, .6)), -26, CLOSE, .35)
@snd("land_warn_vent", "weather", -20, win=.4, note="Pressure finds a crack.")
def warn_vent(c): r = rng("wv"); n = ns(2.4); return air(top(paint(n, lambda t, f: (t / 2.4) ** 1.5 * (hump(f, 700 * 2 ** (1.2 * t / 2.4), .9) + .9 * hump(f, 60 * 2 ** (.8 * t / 2.4), .8)), r, 1, 1024) * (1 + .5 * wander(n, 4, 26, r))) + .3 * top(grains(r, 2.4, 60, 250, 1800, .012)), -22)
@snd("land_hit_vent", "weather", -14, win=.4, takes=2, note="Steam and stones, straight up.")
def hit_vent(c): r = rng(c["name"]); return air(seq(4.0, (0, 1, boom(r, 52, .45, 1.2)), (0, .5, _crack(r, 16)), (.01, 1, gas(r, 3.6, 2.6, 1000, 2.0, whoomp=.4, on=.02, rough=.5, sweep=-.5)), (.05, .5, gas(r, 3.0, 1.8, 3600, 1.1, on=.05, sweep=-.8)), (.9, .4, top(grains(r, 2.2, 34, 240, 1500, .02) * decay(ns(2.2), 2.)))), -18)
@snd("land_warn_cloud", "weather", -26, win=.5, note="A soft many-mouthed breath from the ground.")
def warn_cloud(c): r = rng("wc"); n = ns(3.4); e = sum(np.exp(-((tt(n) - a) / .22) ** 2) for a in (.3, .75, 1.1, 1.6, 2.2, 2.7)); return air(top(paint(n, lambda t, f: np.interp(t, tt(n), e) * (hump(f, 900, 1.0) + .4 * hump(f, 260, .7)), r, 1, 1024)), -18, SOFT)
@snd("land_hit_cloud", "weather", -27, win=.5, note="It thickens.")
def hit_cloud(c): r = rng("hc"); n = ns(3.0); return air(top(paint(n, lambda t, f: np.sin(np.pi * np.clip(t / 3, 0, 1)) * hump(f, 420, 1.2), r, 1, 1024)) + .35 * top(grains(r, 3.0, 90, 1500, 5000, .004)), -18, SOFT)
def _throat(r, dur, pts, size=1.): f = np.array([95, 190, 410, 760, 1250.]) / size; return creak(r, dur, pts, (f, np.array([.09, .08, .05, .03, .02]), np.array([1, .9, .7, .4, .2])), .0034, .5)
@snd("land_warn_beast", "life", -19, win=.5, takes=2, note="Clicks that quicken, and under them a throat that is much too large.")
def warn_beast(c): r = rng(c["name"]); n = ns(3.2); at = np.cumsum(np.interp(np.arange(60) / 60, [0, 1], [.26, .035])); at = at[at < 3.0]; k = conv(train(n, at, np.linspace(.4, 1, len(at))), bank(np.array([430, 980, 1650, 2700.]), np.array([.02, .014, .01, .006]), np.array([1, .9, .6, .4]), .06))[:n]; return air(.7 * top(k) + seq(3.2, (.7, .9, _throat(r, 2.2, [(0, 16), (1.2, 26), (2.2, 48)], 1.5))), -12, OPEN, .35)
@snd("land_hit_beast", "life", -15, win=.4, takes=2, note="It goes through where he was.")
def hit_beast(c): r = rng(c["name"]); n = ns(1.9); return air(seq(2.2, (0, .9, _throat(r, 1.3, [(0, 60), (.3, 88), (1.3, 26)], 1.3)), (.12, .8, boom(r, 60, .2, .6)), (.30, .8, boom(r, 66, .18, .6)), (0, .7, top(paint(n, lambda t, f: np.exp(-((t - .3) / .22) ** 2) * hump(f, 700 * 2 ** (-1.2 * t), 1.4), r, 1, 512))), (.15, .5, top(grains(r, .7, 500, 260, 2600, .01) * decay(ns(.7), .5)))), -16, OPEN, .35)
@snd("land_beast_step", "life", -24, win=.1, takes=4, note="One long leg put down.")
def beast_step(c): r = rng(c["name"]); return finish(seq(.4, (0, 1, boom(r, 74, .10, .3, tau=.005)), (.0, .4, clunk(r, .7, .001, .003, .04, .2, low=0)), (.01, .3, top(grains(r, .16, 500, 400, 2400) * decay(ns(.16), .1)))), "vast", -26, FULL, .4)
@snd("land_warn_fall", "weather", -20, win=.4, note="The ground shivers. Small stones notice first.")
def warn_fall(c): r = rng("wf"); n = ns(2.0); return air(top(cnoise(n, [(22, -4), (36, 0), (70, -3), (150, -16), (500, -40)], r)) * ramp(n, (0, .1), (1.9, 1), (2, .8)) + .4 * top(grains(r, 2.0, 70, 500, 3000, .012)) * ramp(n, (0, .2), (1.9, 1), (2, .5)), -22)
@snd("land_hit_fall", "weather", -14, win=.4, takes=2, note="The ground jumps.")
def hit_fall(c): r = rng(c["name"]); return air(seq(3.4, (0, 1.1, boom(r, 40, .6, 1.5)), (0, .5, _crack(r, 12)), (.02, .7, _rumble(r, 2.4, 70, 1.)), (.1, .7, top(grains(r, 2.6, 120, 200, 1700, .02) * decay(ns(2.6), 1.9))), *[(r.uniform(.3, 1.5), .4, clunk(r, r.uniform(2, 5), .002, .006, .05, .4, low=.6)) for _ in range(7)]), -18)
def _zing(r, f1=7000, f0=170, d=.16): n = ns(d + .1); t = tt(n); f = f0 + (f1 - f0) * np.exp(-t / (d * .22)); return top(np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t / (d * .5)) * np.clip(t / .001, 0, 1))      # ice carries high notes faster than low ones
@snd("land_warn_crack", "weather", -20, win=.4, takes=2, note="Ice taking up a load: groans, and notes that fly away under it.")
def warn_crack(c): r = rng(c["name"]); return air(seq(2.2, (0, .7, creak(r, 1.6, [(0, 14), (1., 34), (1.6, 60)], plate(3, 2, .12, r, 1800, (5, .014)), .002, .3)), *[(a, g, _zing(r, r.uniform(4500, 8000), r.uniform(120, 260), r.uniform(.1, .26))) for a, g in ((.12, .4), (.7, .6), (1.05, .5), (1.38, .8), (1.6, .9), (1.75, 1.))]), -10, OPEN, .3)
@snd("land_hit_crack", "weather", -13, win=.4, takes=2, note="A plate lets go and brine comes up.")
def hit_crack(c): r = rng(c["name"]); return air(seq(3.6, (0, 1, _crack(r, 22)), (0, 1, boom(r, 44, .5, 1.3)), (.01, .8, _zing(r, 9000, 90, .5)), (.12, .6, _zing(r, 7000, 140, .34)), (.18, .7, top(paint(ns(2.4), lambda t, f: smooth(t / .15) * np.exp(-t / .6) * (hump(f, 900, 1.6) + .6 * hump(f, 3200, 1.)), r, 1, 1024))), (.25, .6, top(bubbles(ns(2.4), 70, r, 180, 1500, big=.5) * decay(ns(2.4), 1.8)))), -12)

# ------------------------------------------------------------------ the lander
@snd("land_belt", "tool", -24, win=.3, note="Belts run over the shoulders and lock.")
def belt(c): r = rng("belt"); return finish(seq(1.6, (0, .5, rail(r, .7, [(0, .2), (.4, 1.2), (.7, .3)], .06, 260)), (.72, .9, clunk(r, 1.2, .0006, .003, .1, .4, low=.4)), (.92, 1, clunk(r, 1.4, .0006, .003, .1, .4, low=.4)), (1.05, .25, whine(r, .35, [(0, 3), (.15, 26), (.35, 2)], band=(300, 2600)))), "tube", -16, CLOSE, .4)
@snd("land_ramp", "door", -18, win=.5, note="4.4 s. Bolts, hydraulics, the ramp goes down and its toe folds out onto the ground.")
def ramp_(c): r = rng("ramp"); return finish(seq(5.4, (0, .8, clunk(r, 4, .001, .008, .2, .7, low=.9)), (.10, .5, gas(r, 1.4, .9, 1500, 1.6, whoomp=.5, sweep=-.6)), (.30, .35, whine(r, 3.6, [(0, 2), (.5, 22), (3.0, 24), (3.6, 2)], (1, 7, 13), (.5, 1, .3), (110, 1700), .03)), (.30, .55, rail(r, 3.6, [(0, 0), (.6, .7), (3.0, .8), (3.6, 0)], 3, 50, grit=.15)), (2.5, .4, creak(r, .8, [(0, 20), (.4, 52), (.8, 24)], beam(140, r, 8, .4), .0012)), (3.95, 1.2, clunk(r, 7, .002, .012, .2, 1.0, low=1.3)), (4.35, .8, clunk(r, 3.4, .0012, .007, .14, .6, low=.6)), (4.45, .4, top(grains(r, .3, 700, 300, 2400) * decay(ns(.3), .2)))), "tube", -14, FULL, .45)
@snd("land_touch", "flight", -19, win=.5, note="Four legs take the weight: a long soft blow, then everything settling.")
def touch(c): r = rng("touch"); return finish(seq(5.0, (0, 1.3, boom(r, 38, .7, 1.8)), (.02, .8, clunk(r, 8, .003, .018, .3, 1.4, low=1.4)), (.05, .6, gas(r, 2.0, 1.3, 800, 1.7, whoomp=.4, on=.05, sweep=-.6)), (.30, .6, creak(r, 1.2, [(0, 30), (.4, 18), (1.2, 8)], join(plate(2.4, 1.6, .03, r, 2200, (6, .012)), beam(90, r, 8, .7)), .002)), (.55, .5, clunk(r, 4, .002, .008, .2, .7, low=.8)), (1.5, .3, clunk(r, 1.6, .001, .004, .14, .5, low=.3)), (2.3, .22, clunk(r, 1.1, .001, .004, .12, .4, low=.2)), (3.2, .2, creak(r, .6, [(0, 12), (.6, 5)], beam(150, r, 7, .5), .002))), "tube", -14, FULL, .45)
@snd("land_entry", "flight", -14, ch=2, win=.6, note="9 s. The first air: a hiss, a roar, and the frame taking it up.", q=.6)
def entry(c):
    r = rng("entry"); n = ns(11); t = tt(n); e = np.interp(t, [0, 2, 5, 8, 11], [0, .12, .55, 1, .9]); y = paint(n, lambda q, f: np.interp(q, t, e) * (hump(f, 300 * 2 ** (1.4 * np.clip(q / 8, 0, 1)), 1.5) + .5 * hump(f, 1800 * 2 ** (.6 * q / 11), .9) + .9 * hump(f, 48, .8)), r, 2, 1024) * (1 + .35 * wander(n, 7, 34, r, 2)); y = y / rms(y)
    for a in (4.6, 6.1, 7.0, 7.9, 8.6, 9.3): add(y, pan(clunk(r, r.uniform(3, 7), .0014, .008, .2, .8, low=1.) * 2.2, r.uniform(-.6, .6)), a)
    return tone(weight(sat(y * .3, 1.3), 90, 2.4, .4), [(28, -4), (48, 0), (95, 0), (200, -2), (450, -5), (1000, -9), (2200, -15), (4500, -24), (9000, -36)], .4)

# ------------------------------------------------------------------ his feet
def _step(r, parts, room=-34, pts=CLOSE): return finish(seq(.55, *parts), "tube", room, pts, .4)
@snd("step_sand", "step", -24, win=.1, takes=6, db=-6, note="Wet sand: a press and a crunch.")
def step_sand(c): r = rng(c["name"]); d = r.uniform(.09, .13); return _step(r, [(0, .8, boom(r, 82, .06, .2, tau=.007)), (0, .8, top(grains(r, .13, 2600, 500, 4200, .003) * decay(ns(.13), .07, attack=.012))), (d, .7, top(grains(r, .18, 2200, 700, 5200, .003) * np.sin(np.pi * np.linspace(0, 1, ns(.18))) ** 1.5))])
@snd("step_stone", "step", -23, win=.1, takes=6, db=-6, note="Bare rock with a little grit on it.")
def step_stone(c): r = rng(c["name"]); d = r.uniform(.08, .12); return _step(r, [(0, .8, boom(r, 104, .05, .16, tau=.004)), (0, .6, clunk(r, 1.1, .0016, .003, .03, .2, low=.2)), (.004, .35, top(grains(r, .07, 900, 1200, 6000, .003) * decay(ns(.07), .05))), (d, .4, top(paint(ns(.12), lambda t, f: np.sin(np.pi * np.clip(t / .12, 0, 1)) * hump(f, 2100, 1.1), r, 1, 256))), (d + .05, .3, clunk(r, .6, .001, .002, .03, .15, low=.1))])
@snd("step_moss", "step", -26, win=.1, takes=6, db=-6, note="Living ground: deep, soft, a little wet.")
def step_moss(c): r = rng(c["name"]); d = r.uniform(.09, .13); return _step(r, [(0, 1, boom(r, 70, .08, .24, tau=.010)), (.0, .4, top(paint(ns(.16), lambda t, f: np.exp(-t / .05) * hump(f, 480, 1.4), r, 1, 512))), (d, .35, top(paint(ns(.2), lambda t, f: np.sin(np.pi * np.clip(t / .2, 0, 1)) * hump(f, 1500, 1.3), r, 1, 512))), (d + .03, .18, top(bubbles(ns(.2), 50, r, 400, 1800)))], pts=SOFT)
@snd("step_water", "step", -22, win=.15, takes=6, db=-6, note="A foot put through shallow water.")
def step_water(c): r = rng(c["name"]); return finish(seq(.9, (0, .7, boom(r, 88, .06, .2, tau=.008)), (0, .8, top(paint(ns(.3), lambda t, f: smooth(t / .012) * np.exp(-t / .06) * (hump(f, 900, 1.5) + .5 * hump(f, 3600, 1.)), r, 1, 512))), (.04, .7, top(bubbles(ns(.5), 90, r, 260, 1900, rise=.2, big=.3) * decay(ns(.5), .4))), (.20, .4, top(paint(ns(.4), lambda t, f: np.exp(-((t - .14) / .08) ** 2) * hump(f, 2600, 1.1), r, 1, 512))), (.24, .3, top(bubbles(ns(.5), 60, r, 700, 3200) * decay(ns(.5), .4)))), "tube", -30, CLOSE, .4)
@snd("step_ice", "step", -24, win=.1, takes=6, db=-6, note="Old snow over blue ice: it squeaks, and rings underneath.")
def step_ice(c): r = rng(c["name"]); d = r.uniform(.08, .12); return _step(r, [(0, .8, boom(r, 96, .06, .2, tau=.005)), (0, .7, creak(r, .14, [(0, 160), (.07, 320), (.14, 200)], join(beam(900, r, 7, .02), beam(2100, r, 6, .012)), .0005)), (d, .6, creak(r, .16, [(0, 200), (.16, 380)], join(beam(1100, r, 7, .02), beam(2600, r, 6, .012)), .0005)), (.01, .25, _zing(r, 5200, 300, .08))])
@snd("step_ash", "step", -24, win=.1, takes=6, db=-6, note="Ash over volcanic glass: a hush, then small breakages.")
def step_ash(c): r = rng(c["name"]); d = r.uniform(.08, .12); g = lambda k, dur: top(conv(train(ns(dur), np.sort(r.uniform(0, dur * .8, k)), r.uniform(.2, 1, k)), glassy(r, r.uniform(2300, 3200), (1, 1.43, 1.9, 2.7), .03, .12))[:ns(dur)]); return _step(r, [(0, .9, boom(r, 78, .07, .2, tau=.009)), (0, .5, top(paint(ns(.2), lambda t, f: np.exp(-t / .05) * hump(f, 700, 1.5), r, 1, 512))), (.01, .35, g(5, .09)), (d, .5, g(8, .16)), (d, .3, top(grains(r, .16, 1200, 900, 4800, .004)))])

# ------------------------------------------------------------------ the ice moon: hardly any air, so what he hears comes up through his boots
UNDER = [(30, -7), (55, 0), (110, 0), (220, -2), (480, -6), (1000, -10), (2200, -17), (4500, -27), (9000, -42)]
@snd("land_ice", "weather", -21, win=.5, takes=5, note="The plain talks: something gives a long way off, and the ice carries it - high notes first, low ones after.")
def land_ice(c):
    r = rng(c["name"]); k = r.integers(1, 4); parts = [(0, .8, boom(r, r.uniform(34, 52), .7, 1.9)), (0, .35, _crack(r, 7)), (.03, .5, _rumble(r, 3.4, r.uniform(55, 85), 1.4))]
    for i in range(k + 1): d = r.uniform(.35, 1.1); parts.append((r.uniform(0, .5) * i, r.uniform(.5, 1.) / (1 + .4 * i), _zing(r, r.uniform(3200, 7600), r.uniform(48, 120), d)))
    if r.random() < .6: parts.append((.3, .5, creak(r, 2.2, [(0, 7), (1.1, 19), (2.2, 9)], plate(4, 3, .3, r, 1400, (6, .02)), .003, .35)))
    return tone(inroom(seq(5.6, *parts), "vast", -5, 1), OPEN, .3)
@snd("land_hush", "bed", -36, ch=2, loop=True, note="No air to carry anything: his own suit, and the slow strain of the moon coming up through his boots.")
def land_hush(c):
    r = rng("hush"); n = loopn(30); g = wander(n, .04, .3, r); t = tt(n); I = lambda q: np.interp(q, t, g); y = paint(n, lambda q, f: (1 + .5 * I(q)) ** 2 * hump(f, 52 * 2 ** (.3 * I(q)), .7) + .20 * hump(f, 190, .5) + .008 * hump(f, 1100, .6), r, 2, 4096, True); return tone(y, UNDER, .3, circ=True)
@snd("land_breath", "bed", -24, loop=True, note="The great vent, between its breaths: a throat of ice with a gale in it.")
def land_breath(c):
    r = rng("breath"); n = loopn(18); t = tt(n); g = wander(n, .1, .9, r); I = lambda q, v: np.interp(q, t, v); y = paint(n, lambda q, f: (1 + .5 * I(q, g)) ** 2 * (hump(f, 88, .8) + .75 * hump(f, 240 * 2 ** (.4 * I(q, g)), .7) + .30 * hump(f, 900 * 2 ** (.5 * I(q, g)), 1.0) + .10 * hump(f, 3600, 1.2)), r, 1, 2048, True)
    return tone(y * (1 + .18 * wander(n, 3, 17, r)), OPEN, .25, circ=True)
@snd("land_surge", "weather", -15, win=.8, takes=2, note="It breathes in, and out: the ground hums, then a column of sea goes up.")
def land_surge(c):
    r = rng(c["name"]); n = ns(9.5); t = tt(n); e = np.interp(t, [0, .8, 1.5, 3.0, 5.5, 9.5], [0, .16, .75, 1, .45, 0]); y = paint(n, lambda q, f: np.interp(q, t, e) * (1.2 * hump(f, 46, .8) + hump(f, 150 * 2 ** (.5 * np.interp(q, t, e)), .9) + .55 * hump(f, 620 * 2 ** (1.1 * np.interp(q, t, e)), 1.1) + .22 * hump(f, 3400, 1.2)), r, 1, 1024) * (1 + .3 * wander(n, 5, 26, r))
    return air(top(y) + seq(9.5, (.95, .55, boom(r, 38, .9, 2.4)), (1.0, .25, _crack(r, 12)), (3.4, .22, top(grains(r, 5.4, 60, 900, 6500, .012) * decay(ns(5.4), 4.)))), -16)
@snd("land_choir", "bed", -25, loop=True, note="Crystals that hum to one another, very slightly out of tune. Wide, slow, never the same twice.")
def land_choir(c):
    r = rng("choir"); n = loopn(32); t = tt(n); D = n / SR; y = np.zeros(n); q = lambda f: round(f * D) / D
    for f, g in ((146.83, .9), (220., .8), (293.66, .6), (329.63, .55), (440., .5), (493.88, .34), (587.33, .32), (739.99, .22), (880., .16), (1174.7, .09)):
        for d in (-.0035, .0, .0042): k = int(r.integers(1, 5)); e = .5 + .5 * np.sin(TAU * (k * t / D + r.random())); y += g * (e ** 1.6) * np.sin(TAU * q(f * (1 + d * r.uniform(.6, 1.4))) * t + r.random() * TAU + .8 * np.sin(TAU * q(f * 2.76) * t) * .05)
    y = unit(y); b = unit(paint(n, lambda q_, f: hump(f, 440, .25) + hump(f, 293.7, .2) + .7 * hump(f, 880, .2), r, 1, 4096, True)); s = np.zeros(n); [addc(s[None], (glassy(r, r.choice([587.33, 659.26, 880., 987.8, 1174.7]), (1, 2.76, 5.4), 3.2, 5.) * .5)[None], r.uniform(0, D), 1.) for _ in range(9)]
    return tone(inroomc(y + .22 * b + .25 * s / (rms(s) + 1e-9) * .4, "vast", -7, 1), [(60, -20), (140, -3), (300, 0), (700, -3), (1500, -8), (3200, -15), (7000, -28)], .3, circ=True)
@snd("land_deep", "life", -17, win=1., takes=2, note="Something very large under the ice, calling once, to nobody he will ever meet.")
def land_deep(c):
    r = rng(c["name"]); n = ns(9.); t = tt(n); hi = r.uniform(.9, 1.1); f = np.interp(t, [0, .7, 2.1, 3.4, 5.2, 7.2, 9], np.array([74, 98, 146, 131, 87, 61, 55]) * hi); f = f * (1 + .006 * np.sin(TAU * 4.6 * t)); ph = np.cumsum(f) / SR; e = np.interp(t, [0, .5, 1.6, 3.2, 4.4, 5.4, 7.4, 9], [0, .5, 1, .7, .35, .8, .3, 0]); y = np.zeros(n)
    for k, g in enumerate((1, .62, .40, .20, .13, .07, .04), 1): y += g * np.sin(TAU * k * ph + r.random() * 6) * (1 + .2 * wander(n, .5, 3, r))
    return tone(inroom(top(y * e) + .10 * top(paint(n, lambda q, f_: np.interp(q, t, e) * hump(f_, 330, .8), r, 1, 2048)), "vast", -2, 1, tail=6), UNDER, .3)

# ------------------------------------------------------------------ the ember world
@snd("land_lava", "bed", -24, loop=True, note="Rock running slowly: a low body, a skin that creaks and breaks, gas that finds its way out.")
def land_lava(c):
    r = rng("lava"); n = loopn(24); D = n / SR; g = wander(n, .1, .8, r); t = tt(n); I = lambda q: np.interp(q, t, g); y = paint(n, lambda q, f: (1 + .45 * I(q)) ** 2 * (hump(f, 58, .8) + .55 * hump(f, 150 * 2 ** (.4 * I(q)), .7) + .10 * hump(f, 620, 1.0)), r, 1, 2048, True)
    y = unit(y); pops = np.zeros(n)
    for _ in range(46): x = seq(.9, (0, 1, top(bubbles(ns(.5), 14, r, 70, 420, big=.7) * decay(ns(.5), .35))), (r.uniform(.0, .1), .5, top(grains(r, .4, 160, 300, 2600, .010) * decay(ns(.4), .3)))); addc(pops[None], (x * r.uniform(.2, 1))[None], r.uniform(0, D), 1.)
    cr = np.zeros(n)
    for _ in range(14): x = creak(r, r.uniform(.4, 1.1), [(0, 20), (.3, 60), (.9, 18)], join(beam(r.uniform(420, 900), r, 7, .03), beam(r.uniform(1300, 2400), r, 6, .016)), .0012, .3); addc(cr[None], (x * r.uniform(.3, 1))[None], r.uniform(0, D), 1.)
    return tone(y + .55 * pops / (rms(pops) + 1e-9) * .8 + .16 * cr / (rms(cr) + 1e-9), OPEN, .3, circ=True)
@snd("land_spit", "weather", -17, win=.5, takes=3, note="A chimney clears its throat: a cough of gas, then small hot stones coming down on glass.")
def land_spit(c):
    r = rng(c["name"]); return air(seq(4.4, (0, 1, boom(r, r.uniform(48, 66), .3, .9)), (.02, .9, gas(r, 1.5, .8, 620, 1.9, whoomp=.7, on=.03, rough=.6, sweep=-.4)), (.05, .35, _crack(r, 8)), *[(r.uniform(.9, 3.4), r.uniform(.15, .5), top(glassy(r, r.uniform(1500, 3600), (1, 1.43, 1.9, 2.7), .06, .25))) for _ in range(13)], (1.0, .25, top(grains(r, 2.4, 46, 900, 5200, .012) * decay(ns(2.4), 1.8)))), -16)
@snd("land_under", "weather", -23, win=.7, takes=4, note="Something large shifts a long way down.")
def land_under(c):
    r = rng(c["name"]); return tone(inroom(seq(5.5, (0, 1, boom(r, r.uniform(27, 38), 1.1, 2.8)), (.05, .8, _rumble(r, 4.4, r.uniform(42, 60), 1.8)), (.4, .3, creak(r, 2.6, [(0, 6), (1.2, 14), (2.6, 7)], plate(5, 4, .6, r, 900, (7, .02)), .004, .35))), "vast", -4, 1), [(26, -3), (46, 0), (90, -1), (180, -6), (360, -14), (800, -26), (2000, -42)], .3)

# ------------------------------------------------------------------ nothing down there may come round within a minute (third pass, `ear`)
# He is out for a quarter of an hour, and a wind of thirty seconds is known by heart after three. Every loop above is made several times over from other throws of the same dice and laid round one long circle.
from audio_calm import long_
def _throws(fn):
    """The functions above name their own seeds, so the number of the throw is added to every one of them."""
    def again(q):
        k = q["name"].split("~")[1] if "~" in q["name"] else ""
        if not k: return fn(q)
        G = fn.__globals__; was = G["rng"]; G["rng"] = lambda *key: was(*key, "throw", k)
        try: return fn(q)
        finally: G["rng"] = was
    return again
for n_, takes_, valley_, cross_ in (("land_sea", 3, -3, 7.), ("land_wind", 4, -5, 6.), ("land_rain", 5, -2, 5.), ("land_storm", 3, -3, 6.), ("land_life", 3, -5, 6.), ("land_hush", 4, -4, 6.), ("land_breath", 5, -3, 4.), ("land_choir", 3, -4, 8.), ("land_lava", 4, -3, 5.), ("land_drone", 5, -2, 3.), ("land_engine", 5, -1, 3.), ("land_rush", 5, -2, 3.), ("land_scan_hum", 8, -2, 1.2), ("land_drill", 7, -2, 1.5)):
    if n_ in MINE: MINE[n_].update(fn=lambda q, f=_throws(MINE[n_]["fn"]), t=takes_, v=valley_, x=cross_: long_(f, q, t, v, 0, (), x))

if __name__ == "__main__":
    import sys, time; a = sys.argv[1:]; part = None
    if a and "/" in a[0]: i, k = map(int, a.pop(0).split("/")); part = (i, k)
    todo = [c for n, c in MINE.items() if not a or any(n.startswith(p) for p in a)]; todo = todo[part[0]::part[1]] if part else todo; t0 = time.time()
    for c in todo:
        s = time.time()
        try: x = master(c["fn"](c), c); write(c["name"], x, c["q"])
        except Exception as e: print("FAILED", c["name"], repr(e)[:200]); continue
        print(f"{c['name']:20s} {x.shape[-1]/SR:6.2f}s pk {20*np.log10(np.abs(x).max()+1e-9):6.1f} {loud(x, None if c['loop'] or c['role']=='music' else c['win'], c['loop']):6.1f} LU ({time.time()-s:.1f}s)", flush=True)
    print(f"{len(todo)} of {len(MINE)} cues in {time.time()-t0:.0f}s")

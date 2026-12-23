"""The flight, heard from inside. There is no air outside: everything arrives through the hull."""
from audio_mech import *
from audio_beds import _calls

def finished(name):
    """The finished loop as the game will hear it, so starts and stops can join it exactly."""
    p = os.path.join(PARTS, name + ".ogg")
    if not os.path.exists(p): p = os.path.join(OUT, name + ".ogg")
    if not os.path.exists(p): c = CUES[name]; write(name, master(c["fn"](c), c), c["q"])
    return sf.read(p, always_2d=True)[0].T
HULLF = [(28, -4), (42, -1), (75, 0), (140, -1), (280, -4), (560, -8), (1100, -15), (2200, -23), (4500, -33), (9000, -46), (16000, -60)]
def _roar(n, r, circ, lows, mids, flutter, rattle, tones):
    F = cbut if circ else but; am = 1 + flutter * (.6 * wander(n, 2.5, 9, r) + .4 * wander(n, .15, .9, r)); lo = cnoise(n, lows, r, 2); lo = .6 * lo + .55 * lo.mean(0); lo = unit(lo * am); md = unit(cnoise(n, mids, r, 2) * (1 + flutter * wander(n, 4, 22, r, 2)) * am)
    push = np.abs(F(lo.mean(0), "lp", 95, 2)); push /= np.percentile(push, 97); rt = np.maximum(push - .55, 0) ** 1.4      # panels only buzz when the push is hard enough to lift them
    pn = [bank(*join(plate(r.uniform(.6, 1.4), r.uniform(.4, .9), .004, r, 3600, (22, .014)), beam(r.uniform(180, 420), r, 7, .1)), .4) for _ in range(2)]; ex = cnoise(n, [(200, -12), (800, 0), (2400, -5), (7000, -26)], r, 2) * rt; C = cconv if circ else (lambda a, b: conv(a, b)[:n]); bz = np.stack([unit(C(ex[i], pn[i])) for i in range(2)])
    y = lo + .62 * md + rattle * bz
    for f, dbs, g in tones: y += g * unit(harm(n, f, dbs, r, .35, .0012, (.1, 2.5)))
    return y
def _engine(n, r, circ=True):
    y = _roar(n, r, circ, [(18, -10), (30, -1), (44, 0), (78, -3), (130, -10), (260, -24), (900, -48)], [(60, -14), (110, -2), (190, 0), (380, -4), (800, -11), (1800, -21), (5000, -38)], .42, .30, ((36.7, [-3, 0, -4, -6, -7, -10, -12, -15, -17, -20], .50), (55, [0, -5, -8, -12, -15], .28), (293.7, [0, -8, -15], .035)))
    ck = dust(n, 26, r, circ, 1.); h = conv(pulse(.0016), bank(*plate(3, 2, .02, r, 1800, (9, .012)), .7)); y += .16 * unit((cconv if circ else lambda a, b: conv(a, b)[:n])(ck, h)); return weight(sat(y * .42, 1.3), 80, 2.8, .7, circ)
@cue("engine_loop", "flight", -18, 2, True, note="Main engines at burn, felt through the hull. The loop engine_ignite ends in.", q=.6, part=True)
def engine_loop(c): r = rng("engine", 1); n = loopn(76); y = _engine(n, r); return tone(y + dbg(-9) * cconv(y.mean(0), space("deep", 2)), HULLF, .6, circ=True)
@cue("brake_loop", "flight", -17.5, 2, True, note="Forward jets tearing past the glass. Rougher and brighter than the main engines.", q=.6, part=True)
def brake_loop(c):
    r = rng("brake", 1); n = loopn(70); y = _roar(n, r, True, [(20, -10), (34, -2), (52, 0), (90, -2), (160, -8), (320, -22), (900, -46)], [(80, -12), (150, -2), (290, 0), (620, -3), (1300, -8), (2600, -15), (5000, -23), (10000, -36)], .60, .42, ((49, [-4, 0, -5, -5, -8, -10, -14, -17], .30), (196, [0, -6, -12], .05)))
    t = tt(n); jet = cnoise(n, [(200, -14), (520, 0), (1100, -2), (2400, -8), (5200, -17), (12000, -36)], r, 2) * (1 + .7 * wander(n, 7, 31, r, 2)) ** 1.5; y += .40 * unit(jet); y = weight(sat(y * .42, 1.4), 90, 2.6, .45, True); g = bank(*join((np.array([188., 412, 655, 1040, 1490]), .25, np.array([1, .8, .5, .3, .2]))), .6); y += .10 * np.stack([unit(cconv(y[i], g)) for i in range(2)]) * rms(y)
    return tone(y + dbg(-10) * cconv(y.mean(0), space("glass", 2)), [(28, -6), (45, 0), (80, 0), (150, -1), (300, -3), (600, -6), (1200, -10), (2400, -16), (4500, -24), (9000, -36), (16000, -52)], .6, circ=True)

def _into(name, y, secs, a, b):
    """End a start-up inside its loop: the last seconds are the loop's own, so it can simply begin when this ends."""
    L = finished(name); n = y.shape[-1]; m = ns(secs); w = smooth(ramp(m, (0, 0), (a, 0), (b, 1), (secs + 1, 1))); tail = np.take(L, np.arange(-m, 0), axis=1, mode="wrap"); z = y.copy(); z[:, n - m:] = z[:, n - m:] * np.sqrt(1 - w) + tail * np.sqrt(w); return z
@cue("engine_ignite", "flight", -14, 2, win=.4, note="12.00 s. Pumps, spool, igniters, a held breath, light. engine_loop follows without a join.", q=.6, part=True)
def engine_ignite(c):
    r = rng("ignite"); D = 12.; n = ns(D); t = tt(n); c["raw"] = c["exact"] = True; L = finished("engine_loop"); lev = rms(L); y = np.zeros((2, n))
    for t0, s, g, p in ((.02, 5, .9, -.3), (.34, 6.5, 1., .3), (.62, 3, .5, 0)): add(y, pan(inroom(clunk(r, s, .0011, .008, .22, low=1.2), "deep", -8), p), t0, .30 * g)
    for t0, tq, top_, p, g in ((.7, (1, 7, 15), 62, -.45, .13), (1.25, (1, 6, 17), 70, .45, .12)):      # two turbopumps, never quite together
        d = D - t0; s = [(0, 0), (1.6, top_ * .22), (4.2, top_ * .62), (7.6, top_), (8.7, top_ * 1.06), (d, top_ * 1.02)]; w = whine(r, d, s, tq, (.5, 1, .35), (150, 2600), .012, .03); add(y, pan(w * _curve2(len(w), [(0, 0), (1.5, .4), (5, .9), (8.5, 1.1), (9.6 - t0, .5), (d, .1)]), p), t0, g * 1.5)
    fl = paint(n, lambda q, f: (hump(f, 170 * 2 ** (2.3 * smooth(q / 8.5)), .9) + .4 * hump(f, 900 * 2 ** (1. * smooth(q / 8.)), .8)) * np.interp(q, [0, .9, 2., 5, 9.2, 9.36, 9.5, 12], [0, 0, .35, .7, 1.5, .12, 0, 0]), r, 2, 1024); y += .055 * fl / 1.
    f0 = 14 * 2 ** (1.55 * smooth((t - 3.2) / 6.2)); ph = np.cumsum(f0 * (1 + .01 * wander(n, .5, 6, r))) / SR; gr = sum(a * np.sin(TAU * k * ph + r.uniform(0, 6)) for k, a in ((1, .5), (2, 1), (3, .8), (4, .7), (5, .5), (6, .42), (8, .3), (10, .22), (13, .15))); y += stereo(sat(gr * .5, 1.6) * np.interp(t, [0, 3., 6, 9.2, 9.36, 9.5], [0, 0, .35, 1., .12, 0])) * .20
    shake = _roar(n, r, False, [(18, -8), (32, 0), (60, -2), (130, -12), (400, -34)], [(80, -10), (170, 0), (420, -6), (1200, -20), (4000, -42)], .5, .5, ()); y += .85 * lev * shake / rms(shake) * np.interp(t, [0, 3.5, 6.5, 9.2, 9.36, 9.5], [0, 0, .28, .95, .10, 0])
    ti = 8.05 + 1.25 * (1 - (1 - np.arange(17) / 17) ** 1.7)
    for i, a in enumerate(ti): add(y, pan(clunk(r, .8, .0003, .0016, .05, .2, low=.4), .5 * (-1) ** i), a, .10 + .006 * i)
    T0 = 9.52; m = n - ns(T0); q = tt(m); bang = boom(r, 34, 1.6, 2.4, .5, .012); add(y, stereo(bang), T0, .33); add(y, np.stack([boom(r, 47, 1.1, 2., .3, .008) for _ in range(2)]), T0 + .02, .15); add(y, inroom(clunk(r, 14, .0009, .012, .5, 1.6, low=1.), "vast", -3, 2), T0, .15)
    bl = paint(m, lambda z, f: (lowp(f, 160 + 3600 * np.exp(-z / .35), 9) * highp(f, 30, 12)) * (.5 + 1.1 * np.exp(-z / .6)) * np.clip(z / .012, 0, 1), r, 2, 1024) * (1 + .4 * wander(m, 6, 26, r, 2)); bl = tone(bl, [(30, 0), (60, 0), (150, -1), (400, -5), (1000, -12), (2500, -20), (6000, -31), (12000, -45)], .7); add(y, bl / rms(bl) * lev * .40, T0)
    y = sat(y * .9, 1.15) / .9; return _into("engine_loop", hp(y, 18, 2), D - T0 - .25, .15, 1.6)
def _curve2(n, pts): p = np.array(pts, float); return np.interp(tt(n), p[:, 0], p[:, 1])
@cue("engine_cut", "flight", -18, 2, win=.4, note="4 s. The burn stops: pitch and weight fall away, then only metal cooling.", q=.6)
def engine_cut(c):
    r = rng("cut"); n = ns(4.6); t = tt(n); c["raw"] = True; L = finished("engine_loop"); sp = np.interp(t, [0, .10, .8, 2.2, 5], [1, 1, .72, .34, .2]); w = np.cumsum(sp); y = np.stack([np.interp(w, np.arange(L.shape[1]), L[i]) for i in range(2)]); y = tvf(y, lambda q, f: lowp(f, 40 + 9000 * np.exp(-q / .28) + 420 * np.exp(-q / .9), 16)) * np.interp(t, [0, .06, .30, 1.0, 2.0, 2.9, 5], [1, 1, .62, .26, .07, 0, 0])
    y *= np.minimum(1, t / .02); add(y, stereo(boom(r, 30, 1.3, 2., .3, .03)), .05, .30); add(y, inroom(clunk(r, 7, .0014, .01, .3, 1., low=1.), "vast", -2, 2), .12, .16)
    tk = conv(pulse(.0007), bank(*join(plate(1.8, 1.2, .02, r, 4200, (9, .011)), shell(1.6, .03, r, 3, 2000, (6, .01))), 1.)); tk /= np.abs(tk).max(); at = .8 + np.cumsum(r.exponential(1, 13) * np.linspace(.10, .42, 13))
    for i, a in enumerate(at): add(y, pan(tk * (1 if i % 2 else -1), r.uniform(-.8, .8)), a, .055 * r.uniform(.35, 1) * np.linspace(1, .5, 13)[i])
    add(y, dbg(-6) * conv(y.mean(0) * np.clip((t - .5) / .5, 0, 1), space("vast", 2))[:, :n], 0); y[:, -ns(1.):] *= np.linspace(1, 0, ns(1.)) ** 1.5; return y
@cue("brake_start", "flight", -15, 2, win=.4, note="3.00 s. Forward valves, a shove against the straps, fire over the glass. brake_loop follows without a join.", q=.6, part=True)
def brake_start(c):
    r = rng("brkst"); n = ns(3.); t = tt(n); c["raw"] = c["exact"] = True; lev = rms(finished("brake_loop")); y = np.zeros((2, n))
    for t0, p in ((.02, -.6), (.10, .6), (.21, 0)): add(y, pan(inroom(clunk(r, 4.5, .001, .007, .18, low=1.), "deep", -9), p), t0, .24)
    add(y, stereo(gas(r, .55, 1.6, 900, 1.6, on=.3, sweep=1.3)), .15, .08); T0 = .62; add(y, stereo(boom(r, 38, 1.1, 1.8, .4, .010)), T0, .30); m = n - ns(T0); b = paint(m, lambda z, f: lowp(f, 420 + 4200 * np.exp(-z / .3), 9) * highp(f, 40, 12) * (.6 + .8 * np.exp(-z / .45)) * np.clip(z / .02, 0, 1), r, 2, 1024) * (1 + .5 * wander(m, 8, 30, r, 2)); b = tone(b, [(30, -2), (60, 0), (150, -1), (400, -4), (1000, -10), (2500, -17), (6000, -28), (12000, -42)], .7); add(y, b / rms(b) * lev * .42, T0); add(y, inroom(clunk(r, 9, .001, .012, .4, 1.2, low=.8), "vast", -3, 2), T0, .12); return _into("brake_loop", hp(sat(y * .9, 1.1) / .9, 18, 2), 2.1, .1, 1.5)
@cue("brake_end", "flight", -17.5, 2, win=.4, note="The jets stop; the glass lets go of the load and ticks.", q=.6)
def brake_end(c):
    r = rng("brkend"); n = ns(4.4); t = tt(n); c["raw"] = True; L = finished("brake_loop")[:, :n]; y = tvf(L, lambda q, f: lowp(f, 60 + 11000 * np.exp(-q / .16) + 700 * np.exp(-q / .5), 15)) * np.interp(t, [0, .05, .2, .7, 1.5, 5], [1, 1, .5, .16, 0, 0]) * np.minimum(1, t / .02)
    add(y, stereo(gas(r, 1.6, 1.3, 1500, 1.6, sweep=-1.4)), .1, .07); add(y, inroom(clunk(r, 6, .0012, .009, .25, 1., low=1.2), "deep", -5, 2), .16, .20); g = conv(pulse(.0006), bank(*plate(2.6, 1.7, .05, r, 5200, (10, .012), c=5500), .9)); g /= np.abs(g).max()
    for i, a in enumerate(.7 + np.cumsum(r.exponential(1, 9) * np.linspace(.14, .45, 9))): add(y, pan(g, r.uniform(-.8, .8)), a, .05 * r.uniform(.3, 1))
    add(y, dbg(-8) * conv(y.mean(0), space("glass", 2))[:, :n], 0); y[:, -ns(.8):] *= np.linspace(1, 0, ns(.8)) ** 1.5; return y

@cue("hull_groan", "flight", -18, 2, takes=5, win=.4, note="Kilometres of structure taking load. Use rarely.")
def hull_groan(c):
    r = rng(c["name"]); k = c["take"]; d = (4.2, 3.2, 5.2, 3.6, 4.6)[k - 1]; big = join(shell(5.5 + k * .4, .05, r, 14, 1100, (1.3, .010)), plate(7, 4.5, .07, r, 1300, (1.6, .012)), (np.array([31, 43, 58, 79, 104.]), np.array([1.8, 1.6, 1.4, 1.1, .9]), np.array([5, 5, 4, 3, 2.]))); y = np.zeros(ns(d + 3.2))
    path = ([(0, 14), (1.6, 41), (2.8, 30), (4.2, 11)], [(0, 46), (1., 27), (2.2, 19), (3.2, 34)], [(0, 9), (1.4, 22), (3., 57), (4.4, 38), (5.2, 16)], [(0, 30), (.9, 62), (2., 44), (3.6, 21)], [(0, 21), (2., 15), (3.4, 36), (4.6, 24)])[k - 1]
    n = ns(d); base = ramp(n, *path) * (1 + .06 * wander(n, 1, 7, r)); f = slips(n, base, r, .10) * swell(n, 0, d * .25, d * .6, d, 1.4); g = conv(f, pulse(.0011)); add(y, top(conv(g, bank(*big, 2.4))), 0, 1.)
    ph = np.cumsum(base * 2.02) / SR; moan = sum(a * np.sin(TAU * h * ph) * (1 + .3 * wander(n, .5, 6, r)) for h, a in ((1, .5), (2, .9), (3, 1.), (4, .8), (5, .7), (6, .5), (7, .45), (9, .3), (11, .22), (14, .14))) * swell(n, .2, d * .4, d * .55, d, 2.); moan = conv(sat(moan * .35, 1.8), bank(*plate(5, 3, .05, r, 2200, (5, .012)), 1.2)); add(y, top(moan), 0, .75)
    for a in r.uniform(.3, d * .8, 3): add(y, top(conv(pulse(.0014), bank(*big, 1.6))), a, r.uniform(.10, .3))
    y[-ns(1.2):] *= np.linspace(1, 0, ns(1.2)) ** 2; y = weight(top(y), 85, 2.6, .5); y = .8 * stereo(pad(y, 1.6)) + dbg(-1) * conv(y, space("vast", 2))[:, :len(y) + ns(1.6)]; return tone(y, [(28, -10), (45, -3), (85, 0), (170, 0), (340, -1), (680, -4), (1300, -10), (2600, -19), (5000, -32), (10000, -48)], .6, 12)
@cue("hull_tick", "flight", -24, takes=6, win=.1, db=-2, note="One tick of metal finding its size.")
def hull_tick(c):
    r = rng(c["name"]); m = join(plate(r.uniform(.9, 2.2), r.uniform(.6, 1.4), r.uniform(.01, .022), r, 5200, (8, .011)), beam(r.uniform(170, 520), r, 8, .35)); y = seq(1.2, (.002, 1., top(conv(contact(r, .0016, .0006, .002, 4, .3), bank(*m, 1.)))), (.002 + r.uniform(.05, .3), r.choice([0, .35]), top(conv(pulse(.0008), bank(*m, .7))))); y = inroom(y, "deep", -4, seed=c["take"] % 3); return tone(y, [(70, -14), (140, -4), (300, 0), (650, -1), (1300, -4), (2600, -9), (5000, -18), (10000, -32)], .4)
@cue("launch_clamps", "flight", -15, 2, win=.4, note="Six clamps the size of houses let go, stern to bow, and the ship is held by nothing.")
def launch_clamps(c):
    r = rng(c["name"]); y = np.zeros((2, ns(6.5)))
    for i, t0 in enumerate((.05, .62, 1.10, 1.50, 1.84, 2.30)):
        p = .75 * (-1) ** i; g = .7 + .06 * i; h = clunk(r, 9 + r.uniform(0, 4), .0010, .012, .38, 1.6, low=1.3, k=24); lat = clunk(r, 3.5, .0008, .005, .16, low=.4); add(y, pan(h, p), t0, g); add(y, pan(lat, p), t0 - .07 if i else 0, .28 * g); add(y, pan(gas(r, .9, .7, 1300, 1.6, whoomp=.4, sweep=-1.), p), t0 + .05, .12); add(y, stereo(boom(r, 34 + i, .7, 1.6, .3, .014)), t0, .55 * g)
    add(y, stereo(boom(r, 27, 2.2, 3.2, .4, .05)), 2.62, .8); d = 2.4; n = ns(d); f = slips(n, ramp(n, (0, 12), (1.2, 38), (2.4, 14)), r, .12) * np.sin(np.pi * tt(n) / d); big = shell(6, .05, r, 14, 900, (1.4, .010)); add(y, stereo(top(conv(conv(f, pulse(.003)), bank(*big, 2.)))), 2.7, .36)
    y = weight(y, 80, 2.4, .4); y = pad(y, 2.); y += dbg(-4) * conv(y.mean(0), space("vast", 2))[:, :y.shape[1]]; return tone(y, [(28, -4), (42, 0), (80, 0), (170, -2), (380, -5), (800, -9), (1600, -14), (3000, -20), (6000, -29), (12000, -42)], .5)
@cue("rcs_puff", "flight", -20.5, takes=4, win=.2, note="A steering thruster coughs on the far side of the hull.")
def rcs_puff(c):
    r = rng(c["name"]); d = r.uniform(.16, .38); y = seq(1.1, (0, .35, clunk(r, 1.6, .0007, .003, .08, .3, low=.4)), (.025, .9, boom(r, r.uniform(52, 66), .22, .7)), (.025, .8, top(paint(ns(d + .35), lambda t, f: (t < d) * np.minimum(t / .008, 1) * (hump(f, 420, 1.5) + .5 * hump(f, 1500, 1.1)) + (t >= d) * np.exp(-(t - d) / .05) * hump(f, 360, 1.3), r, 1, 512))), (.025 + d, .4, clunk(r, 1.3, .0007, .003, .07, .3, low=.5)))
    return tone(inroom(lp(y, 3400, 1), "deep", -9), [(40, -9), (70, 0), (150, 0), (320, -2), (700, -5), (1400, -10), (2800, -17), (5500, -28), (11000, -44)], .5)

# What the game plays: opening and burn in one file, so that there is no join for the engine to make. Flight.cs lets it go round from the end of the opening. (Two players in a row
# left a hole of a few samples between them, whatever was done: every one of them starts from nothing.)
@cue("engine_burn", "flight", -14, 2, win=.4, note="Ignition (12.00 s; the light at 9.52 s) and the burn. Goes round from 12.00 s: `Sfx.I.On(\"engine_burn\", 12)`. End it with `engine_cut`.", q=.6)
def engine_burn(c): c["raw"] = c["exact"] = True; return np.concatenate([finished("engine_ignite"), finished("engine_loop")], 1)
@cue("brake_burn", "flight", -15, 2, win=.4, note="Forward jets: valves, fire at 0.62 s, and the burn. Goes round from 3.00 s. End it with `brake_end`.", q=.6)
def brake_burn(c): c["raw"] = c["exact"] = True; return np.concatenate([finished("brake_start"), finished("brake_loop")], 1)

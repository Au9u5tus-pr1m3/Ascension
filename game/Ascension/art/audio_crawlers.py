"""The crawlers and the arms: small working machines with habits."""
from audio_mech import *
from audio_controls import _ir

@cue("crawl_step", "crawler", -18, takes=8, win=.05, db=-8, note="One small metal foot: magnet, tap, a hint of plate.")
def crawl_step(c):
    r = rng(c["name"]); foot = join(beam(r.uniform(850, 1500), r, 6, .045), plate(.35, .28, .006, r, 6000, (40, .02), at=r.uniform(.2, .8, 2)) + (.8,)); y = seq(.22, (.002, 1., top(conv(contact(r, .0011, .00028, .0018, 6, .3), bank(*foot, .16)))), (.002, .35, boom(r, 170, .05, .15)), (.002 + r.uniform(.011, .02), .22, top(conv(pulse(.0004), bank(*foot, .1)))))
    if r.random() < .5: add(y, whine(r, .07, [(0, 20), (.03, 80), (.07, 20)], band=(700, 4200)), .02, .05)
    return finish(y, "tube", -15, [(90, -22), (180, -8), (400, -3), (800, 0), (1600, 0), (3000, -5), (6000, -11), (11000, -20), (17000, -33)], .5, w=0, tail=.25)
@cue("crawl_servo", "crawler", -17, takes=5, win=.1, db=-10, note="A leg joint: quick, thin, slightly dry.")
def crawl_servo(c):
    r = rng(c["name"]); d = r.uniform(.16, .42); s = r.uniform(60, 105); y = seq(d + .1, (0, 1., whine(r, d, [(0, 3), (d * .25, s), (d * .6, s * r.uniform(.6, 1.3)), (d, 4)], (1, 8, 21), (.25, 1, .4), (520, 5200), .05, .015)), (d - .01, .3, clunk(r, .22, .0003, .0009, .02, .08, low=0))); return finish(y, "tube", -14, [(200, -24), (450, -6), (900, 0), (1800, -1), (3200, -6), (6000, -13), (11000, -24)], .45, w=0, tail=.2)
@cue("crawl_chirp", "crawler", -17, takes=6, win=.1, db=-8, note="How crawlers talk: short rough calls through a small hard throat. Busy, not cute.")
def crawl_chirp(c):
    r = rng(c["name"]); y = np.zeros(ns(.7)); at = 0.; f0 = r.uniform(150, 260)
    for _ in range(r.integers(2, 5)):
        d = r.uniform(.035, .12); n = ns(d); t = tt(n); g = f0 * 2 ** (r.uniform(-.45, .75) * t / d + .06 * wander(n, 10, 60, r)); ph = np.cumsum(g) / SR; rough = 1 + .7 * np.sin(TAU * ph * .5 + r.uniform(0, 6)); src = (2 * (ph % 1) - 1) * rough + .5 * r.standard_normal(n)
        f1, f2, f3 = r.uniform(620, 1100), r.uniform(1300, 2100), r.uniform(2500, 3300); u = 2 ** r.uniform(-.4, .5); v = tvf(src, lambda q, f: hump(f, f1 * u ** (q / d), .28) + .7 * hump(f, f2 * u ** (-q / d), .2) + .22 * hump(f, f3, .22), 256); v = top(v) * np.sin(np.pi * (np.arange(n) + .5) / n) ** .45; add(y, v, at, r.uniform(.5, 1)); add(y, top(conv(pulse(.0004), _ir(r, 900, 4000, 8, .006))), at, .16); at += d + r.uniform(.015, .07)
    return finish(y[:ns(at + .02)], "tube", -13, [(200, -20), (450, -5), (900, 0), (1700, -1), (3000, -6), (6000, -15), (11000, -27)], .45, w=0, tail=.35)

WELD = [(50, -13), (100, -3), (200, 0), (420, -2), (900, -3), (1800, -5), (3200, -8), (6000, -13), (11000, -21), (17000, -32)]
def _weld(n, r, circ=False):
    t = tt(n); rate = 92 * (1 + .22 * wander(n, .6, 9, r)); ph = np.cumsum(rate) / SR; ph *= round(ph[-1]) / ph[-1] if circ else 1; k = int(round(ph[-1])) if circ else int(ph[-1]); at = np.interp(np.arange(k) + .5 + r.normal(0, .16, k), ph, t); sh = train(n, at, np.exp(.55 * r.standard_normal(k)), circ)
    C = cconv if circ else (lambda a, b: conv(a, b)[:n]); pop = C(sh, conv(pulse(.0004), _ir(r, 260, 5200, 40, .006))); body = C(sh, bank([104, 208, 316, 512], [.03, .02, .015, .01], [1, .8, .6, .4], .1)); env = np.maximum(C(sh, np.exp(-tt(ns(.02)) / .0035)), 0); env = env / (np.mean(env) + 1e-9)
    air = cnoise(n, [(300, -16), (900, -4), (2200, 0), (4200, -3), (9000, -13), (16000, -27)], r) * (.3 + env ** .7); spit = C(dust(n, 90, r, circ, 1.3), conv(pulse(.00014), _ir(r, 1800, 8000, 16, .006))); return .62 * unit(pop) + .42 * unit(body) + .38 * unit(air) + .30 * unit(spit) + .12 * unit(harm(n, 100, [0, -3, -6, -8, -12, -14], r, .3, .001))
@cue("weld_loop", "crawler", -26, loop=True, note="Arc welding on hull plate: uneven short circuits, spit, hiss.")
def weld_loop(c): r = rng("weld", 1); n = loopn(12); return tone(inroomc(sat(_weld(n, r, True), .5), "tube", -12, 1), WELD, .5, circ=True)
@cue("weld_start", "crawler", -24, win=.2, note="Strike, stutter, catch.")
def weld_start(c):
    r = rng("weld", 2); n = ns(.9); w = _weld(n, r) * ramp(n, (0, 0), (.02, 1.1), (.07, .1), (.13, .9), (.17, .15), (.26, 1.), (.9, 1)); add(w, clunk(r, .4, .0003, .001, .04, .2), 0, 3.); y = sat(w, .5); y[-ns(.12):] *= np.cos(np.linspace(0, np.pi / 2, ns(.12))); return tone(inroom(y, "tube", -12, tail=.1), WELD, .4)
@cue("weld_stop", "crawler", -25, win=.2, note="The arc lets go; the seam ticks as it cools.")
def weld_stop(c):
    r = rng("weld", 3); n = ns(1.8); w = _weld(n, r) * ramp(n, (0, 1), (.12, 1), (.16, 1.6), (.18, 0), (1.8, 0)); siz = paint(n, lambda t, f: np.clip((t - .15) * 60, 0, 1) * np.exp(-np.maximum(t - .17, 0) / .28) * hump(f, 3800, 1.1), r, 1, 512); w += .35 * unit(siz); pl = conv(pulse(.0004), bank(*plate(.5, .4, .008, r, 6000, (30, .018)), .2)); tk = .3 + np.cumsum(r.exponential(.14, 9)); w += .9 * conv(train(n, tk, np.linspace(1, .2, 9) * r.uniform(.4, 1, 9)), top(pl))[:n]; return tone(inroom(sat(w, .5), "tube", -12), WELD, .4)
@cue("spark", "crawler", -26, takes=4, win=.1, db=-3, note="A handful of sparks: burst, then beads skipping on the deck.")
def spark(c):
    r = rng(c["name"]); d = r.uniform(.5, .9); n = ns(d); t = tt(n); y = .7 * top(conv(dust(n, 1300 * np.exp(-t / .035) + 60 * np.exp(-t / .2), r, spread=1.1), conv(pulse(.00013), _ir(r, 1300, 7500, 22, .006)))[:n]); y += .35 * top(paint(n, lambda q, f: np.exp(-q / .05) * hump(f, 3400, 1.4), r, 1, 256))
    for _ in range(r.integers(3, 6)): tb, ab = bounces(r.uniform(.08, .25), r.uniform(.05, .12), .68, 6, r, .7); y += .22 * top(conv(train(n, tb, ab), conv(pulse(.00025), _ir(r, 1700, 6500, 9, .018, .08)))[:n]) * r.uniform(.4, 1)
    return finish(y, "tube", -13, [(150, -20), (350, -9), (800, -3), (1700, 0), (3200, -3), (6000, -7), (11000, -15), (17000, -27)], .45, w=0, tail=.3)
@cue("drill", "crawler", -25, takes=3, win=.3, db=-2, note="Small drill bites, labours, breaks through.")
def drill(c):
    r = rng(c["name"]); d = r.uniform(1.1, 1.7); s = r.uniform(62, 78); a, b = d * .22, d * .78; pts = [(0, 3), (a * .7, s), (a, s * .99), (a + .06, s * .74), (b, s * .70), (b + .05, s * 1.05), (d, 5)]; n = ns(d); t = tt(n); load = swell(n, a, a + .08, b - .02, b + .02)
    m = whine(r, d, pts, (1, 6, 19), (.4, 1, .5), (240, 4200), .03, .012); pl = plate(.7, .5, .007, r, 5200, (22, .014)); ch = conv(slips(n, ramp(n, *pts) * 2, r, .22) * load, conv(pulse(.0006), bank(*pl, .35)))[:n]; sw = paint(n, lambda q, f: hump(f, 3000, 1.2) * np.interp(q, t, load), r, 1, 512)
    y = m * (1 + .3 * load) + .75 * top(ch) + .14 * unit(sw); add(y, clunk(r, .6, .0004, .0015, .06, .3), b + .01, .5); return finish(y, "tube", -13, SMALL, .5, tail=.35)
@cue("tray_slide", "crawler", -21, takes=3, win=.2, db=-6, note="A data tray runs home in its slot.")
def tray_slide(c):
    r = rng(c["name"]); d = r.uniform(.35, .55); y = seq(d + .4, (0, .8, rail(r, d, [(0, .2), (d * .3, 1.5), (d * .85, 1.3), (d, .3)], .12, 190, join(plate(.45, .3, .003, r, 4200, (30, .018)), beam(330, r, 6, .09)), .8)), (d - .005, 1., clunk(r, .9, .0006, .0025, .07, .35, low=.35)), (d + .035, .35, clunk(r, .4, .0004, .0012, .04, .2, low=0))); return finish(y, "tube", -13, SMALL, .5, tail=.35)
@cue("arm_move", "crawler", -16.5, takes=4, win=.3, db=-7, note="A ceiling arm repositions: shoulder, elbow, wrist, each with its own motor.")
def arm_move(c):
    r = rng(c["name"]); d = r.uniform(.9, 1.8); p = []
    for lo, hi, s, g, tth in ((120, 1500, r.uniform(20, 26), 1., (1, 7, 17)), (240, 2600, r.uniform(30, 40), .55, (1, 9, 21)), (420, 4200, r.uniform(48, 64), .28, (1, 11, 27))):
        a = r.uniform(0, d * .3); q = r.uniform(.5, .7) * d; p.append((a, g, whine(r, q, [(0, 2), (q * .25, s), (q * .7, s * r.uniform(.8, 1.1)), (q, 2)], tth, (.4, 1, .3), (lo, hi), .025))); p.append((a + q - .01, .45 * g, clunk(r, 1.4 * g + .3, .0009, .004, .08, .35, low=.5)))
    return finish(seq(d + .5, *p), "tube", -11, SMALL, .45, tail=.5)

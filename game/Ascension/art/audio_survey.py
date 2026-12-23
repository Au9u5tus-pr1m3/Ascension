"""Landing craft, teams on the ground, and the lab bench."""
from audio_mech import *
from audio_play import *
from audio_controls import _ir, _glass
from audio_ui import _tick, _amber, _slapped

def _radio(y, r, drive=2.2, noise=.02, lo=320, hi=3000):
    """Through a small transmitter and a long way of nothing."""
    n = y.shape[-1]; z = sat(top(bp(y, lo, hi, 2)) * .9, drive); return bp(z + noise * cnoise(n, [(300, -4), (1200, 0), (3000, -3), (8000, -20)], r) * (1 + .5 * wander(n, 2, 30, r)), lo, hi, 2)
@cue("craft_launch", "survey", -19, 2, win=.4, more=1, note="A landing craft is thrown off its rail and is gone.")
def craft_launch(c):
    r = rng(c["name"]); y = np.zeros((2, ns(5.2)))
    for t0, s, g, p in ((.02, 4.2, .6, -.4), (.30, 4.6, .7, .4)): add(y, pan(clunk(r, s, .001, .007, .18, low=1.), p), t0, g)
    add(y, stereo(rail(r, 1.15, [(0, .1), (.5, 1.2), (1.12, 4.2), (1.15, 4.)], .62, 52, grit=.4)), .62, .8); add(y, stereo(whine(r, 1.15, [(0, 6), (1.1, 58), (1.15, 40)], (1, 7, 17), (.6, 1, .3), (140, 2400), .015)), .62, .30); T0 = 1.75; add(y, stereo(boom(r, 44, .9, 1.7, .35, .012)), T0, .9); n = ns(3.4)
    b = paint(n, lambda q, f: hump(f, 420 * 2 ** (-1.7 * np.minimum(q / 2.6, 1)), 1.5) * np.clip(q / .03, 0, 1) * np.exp(-q / .85) + .5 * lowp(f, 160, 12) * np.exp(-q / 1.2), r, 2, 1024) * (1 + .4 * wander(n, 6, 24, r, 2)); m = np.interp(tt(n), [0, .4, 2.6], [0, .15, .75]); add(y, np.stack([top(b[0]) * (1 - m * .75), top(b[1]) * (1 + m * .1)]), T0, .8); add(y, stereo(clunk(r, 7, .0018, .012, .25, 1.2, low=1.2)), 3.55, .35)
    y = weight(y, 90, 2.3, .35); y = pad(y, 1.3); y += dbg(-9) * conv(y.mean(0), space("hall", 2))[:, :y.shape[1]]; return tone(y, FULL, .5)
@cue("craft_entry", "survey", -20, 2, win=.4, more=1, note="Relayed from the craft: thin air begins to scream, buffets, then burns.")
def craft_entry(c):
    r = rng(c["name"]); n = ns(7.); t = tt(n); e = np.interp(t, [0, 1.2, 3.6, 5.2, 6.4, 7], [0, .22, .85, 1., .35, 0]); fl = 1 + .55 * wander(n, 5, 17, r) * e; rm = paint(n, lambda q, f: np.interp(q, t, e) * hump(f, 260 * 2 ** (1.7 * np.interp(q, t, e)), 1.4), r, 1, 1024) * fl; bf = conv(slips(n, 5 + 9 * e, r, .35) * e ** 1.5, boom(r, 58, .16, .4))[:n]; ck = conv(dust(n, 10 + 260 * e ** 3, r), conv(pulse(.0004), _ir(r, 500, 3600, 18, .012)))[:n]
    raw = unit(rm) + .5 * unit(bf) + .22 * unit(ck) + .16 * unit(harm(n, 587, [0, -8, -14], r, .5, .004, (.5, 5)) * e ** 2); tx = _radio(raw, r, 2.4, .05); gap = np.ones(n)
    for a, d in ((2.55, .06), (3.9, .11), (4.12, .04), (5.0, .16)): gap[ns(a):ns(a + d)] = .06
    low = unit(cnoise(n, [(22, -6), (40, 0), (90, -4), (220, -16), (700, -36)], r) * e * fl); y = .62 * stereo(unit(tx * np.convolve(gap, np.ones(96) / 96, "same"))) + .55 * stereo(low) + .22 * np.stack([unit(rm), unit(np.roll(rm, 311))]) * rms(e); y = np.concatenate([y, np.zeros((2, ns(.8)))], 1); y += dbg(-12) * conv(y.mean(0), space("glass", 2))[:, :y.shape[1]]
    return tone(y, [(35, -8), (60, -1), (110, 0), (240, -1), (500, -2), (1000, -4), (2000, -8), (3300, -14), (6000, -26), (12000, -44)], .5)
@cue("craft_return", "survey", -20, 2, win=.4, more=1, note="It comes home: jets, a bump, clamps, air.")
def craft_return(c):
    r = rng(c["name"]); y = np.zeros((2, ns(5.6))); n = ns(2.5); e = lambda q: np.clip(q / 1.7, 0, 1) ** 1.8 * (q < 2.32) + (q >= 2.32) * np.exp(-(q - 2.32) / .05); b = paint(n, lambda q, f: e(q) * (hump(f, 150 * 2 ** (1.5 * np.clip(q / 2.1, 0, 1)), 1.5) + .4 * hump(f, 1100, 1.2) * np.clip(q / 2.2, 0, 1) ** 2), r, 2, 1024) * (1 + .5 * wander(n, 5, 22, r, 2)); add(y, b / np.abs(b).max(), 0, .8)
    for a in (.55, 1.05, 1.5, 1.95): add(y, pan(top(paint(ns(.22), lambda q, f: np.minimum(q / .01, 1) * np.exp(-q / .06) * hump(f, 700, 1.4), r, 1, 512)), r.choice([-.7, .7])), a, .28)
    add(y, stereo(clunk(r, 8, .0030, .018, .3, 1.4, low=1.5)), 2.40, 1.); add(y, stereo(boom(r, 40, .9, 1.6, .3, .02)), 2.40, .7); add(y, pan(clunk(r, 4.4, .0009, .006, .18, low=.9), -.4), 2.98, .65); add(y, pan(clunk(r, 4.6, .0009, .006, .18, low=.9), .4), 3.17, .65); add(y, stereo(gas(r, 1.6, 1.2, 1500, 1.7, whoomp=.4, sweep=-1.)), 3.45, .26)
    y = weight(y, 90, 2.3, .35); y = pad(y, 1.); y += dbg(-9) * conv(y.mean(0), space("hall", 2))[:, :y.shape[1]]; return tone(y, FULL, .5)
@cue("team_call", "survey", -23.5, 2, win=.2, db=-2, more=2, note="A team on the ground opens the channel.")
def team_call(c):
    r = rng(c["name"]); n = ns(1.5); t = tt(n); y = np.zeros(n); add(y, top(paint(ns(.09), lambda q, f: np.exp(-q / .03) * hump(f, 1700, 1.4), r, 1, 256)), .0, .5)
    for a, f, d in (((.10, 880, .085), (.21, 1174.7, .085), (.32, 880, .05), (.38, 1318.5, .14)), ((.10, 1174.7, .06), (.18, 880, .06), (.26, 1174.7, .06), (.36, 1568, .15)), ((.10, 880, .12), (.25, 1318.5, .05), (.32, 1318.5, .05), (.40, 1046.5, .14)))[c["take"] - 1]: m = ns(d + .03); q = tt(m); add(y, (np.sin(TAU * f * q) + .25 * np.sin(TAU * 2 * f * q)) * np.clip(q / .005, 0, 1) * np.clip((d + .02 - q) / .02, 0, 1) * (1 + .1 * wander(m, 20, 60, r)), a, .42)
    car = cnoise(n, [(300, -6), (900, 0), (2600, -2), (6000, -18)], r) * np.interp(t, [0, .02, .5, .7, 1.28, 1.3, 1.5], [0, .05, .05, .09, .07, 0, 0]) * (1 + .5 * wander(n, 3, 25, r)); y += car
    for i in range(6): add(y, _tick(r, 900, 2400, .0036, .001, .4, (1046.5, 1174.7)[i % 2]), .66 + i * .083 + r.uniform(0, .01), .10)
    add(y, top(paint(ns(.06), lambda q, f: np.exp(-q / .012) * hump(f, 1500, 1.3), r, 1, 256)), 1.285, .32); z = _radio(y, r, 1.6, .004); return eq(inroom(z, "glass", -19, 2, tail=.6), [(200, -20), (400, -2), (900, 0), (1800, -1), (3000, -7), (6000, -24)])
@cue("team_lost", "survey", -23.5, 2, win=.4, note="The channel tears, one last fragment, then the carrier goes and the ship is very quiet.")
def team_lost(c):
    r = rng(c["name"]); n = ns(2.6); t = tt(n); brk = np.convolve((r.random(int(2.6 * 22)) < np.interp(np.arange(int(2.6 * 22)) / 22, [0, .4, 1.9], [1, .75, .12])).repeat(n // int(2.6 * 22) + 1)[:n].astype(float), np.ones(120) / 120, "same"); f = 880 * 2 ** (-.10 * smooth(t / 2.) + .012 * wander(n, 3, 18, r)); car = (np.sin(TAU * np.cumsum(f) / SR) + .3 * np.sin(2 * TAU * np.cumsum(f) / SR)) * np.interp(t, [0, 1.6, 2.1], [.4, .3, 0]) * brk; st = cnoise(n, [(300, -8), (1000, 0), (2600, -2), (7000, -20)], r) * np.interp(t, [0, .5, 1.7, 2.12, 2.14, 2.6], [.10, .45, .80, .95, 0, 0]) * (.35 + .65 * (1 - brk)) * (1 + .6 * wander(n, 6, 40, r)); pop = conv(dust(n, 90 * np.interp(t, [0, 2.1, 2.12], [.2, 1, 0]) + .01, r, spread=1.1), conv(pulse(.0004), _ir(r, 500, 3000, 14, .008)))[:n]
    x = _radio(car + st + .4 * top(pop), r, 2.6, 0.); y = np.zeros((2, ns(6.4))); add(y, stereo(x), 0, .55); add(y, stereo(_tick(r, 500, 1900, .009, .0006)), 2.13, .30); add(y, stereo(boom(r, 46, .9, 1.8, .35, .02)), 2.14, .55); add(y, glass("A4", .5, r, .02, 2.8, .32), 2.12); add(y, glass("G#4", 1.2, r, .5, 2.2, .20), 2.5); add(y, sub("D1", 1., r, .2, 2.4), 2.14, .30)
    y += dbg(-12) * conv(y.mean(0), space("score", 2))[:, :y.shape[1]]; return tone(y, [(35, -9), (60, -2), (110, -1), (220, -2), (440, 0), (900, -1), (1800, -4), (3000, -10), (6000, -24), (12000, -42)], .4)

LAB = [(80, -16), (150, -5), (300, 0), (650, -1), (1300, -3), (2600, -7), (5000, -13), (9000, -22), (16000, -36)]
@cue("sample_drop", "lab", -24.5, takes=3, win=.1, db=-3, note="A sample lands in its cradle: stone, metal, glass.")
def sample_drop(c):
    r = rng(c["name"]); k = c["take"]; M = [join((np.exp(r.uniform(np.log(700), np.log(5200), 26)), r.uniform(.008, .03, 26), r.standard_normal(26))), join(beam(1180, r, 7, .22), plate(.09, .07, .004, r, 8000, (30, .010))), _glass(r, 1460, 7, .28)][k - 1]; h = top(conv(pulse((.0006, .0004, .0003)[k - 1]), bank(*M, .5))); tb, ab = bounces(.004, r.uniform(.045, .075), .66, 6, r, .52); y = np.zeros(ns(.8))
    for a, g in zip(tb, ab): add(y, h, a, g * r.uniform(.8, 1)); 
    tray = bank(*plate(.3, .22, .003, r, 4200, (26, .016)), .3); y += .5 * top(conv(train(len(y), tb, ab), conv(pulse(.0012), tray)))[:len(y)]; return finish(y, "lab", -12, LAB, .45, w=0)
@cue("sample_heat", "lab", -24.5, win=.4, db=-2, more=2, note="The heater comes up under a sample; it ticks and spits.")
def sample_heat(c):
    r = rng(c["name"]); n = ns(3.4); t = tt(n); e = swell(n, 0, .8, 2.4, 3.4); y = .5 * unit(harm(n, 100, [-4, 0, -5, -6, -10, -12, -16, -18], r, .35, .001, (.3, 4))) * e + .55 * unit(paint(n, lambda q, f: hump(f, 380 * 2 ** (1.1 * np.clip(q / 1.4, 0, 1)), 1.4) * np.interp(q, t, e), r, 1, 1024)) * 1. + .30 * unit(conv(dust(n, 34 * e ** 2 + .3, r, spread=1.2), conv(pulse(.0004), _ir(r, 700, 5200, 22, .012)))[:n]); y += .10 * unit(paint(n, lambda q, f: np.interp(q, t, e) ** 3 * hump(f, 3600, 1.), r, 1, 512)); add(y, clunk(r, .6, .0005, .0018, .05, .2, low=.2), 0, 1.6); add(y, clunk(r, .6, .0005, .0018, .05, .2, low=.2), 2.45, 1.2); return finish(y, "lab", -13, LAB, .4, w=.2)
@cue("sample_light", "lab", -26, win=.3, db=-3, more=2, note="The scanning lamp: a click, a tube that finds its note, light through glass.")
def sample_light(c):
    r = rng(c["name"]); n = ns(2.6); t = tt(n); st = np.interp(t, [0, .05, .09, .14, .2, .26, .34, 1.8, 2.05, 2.6], [0, .8, .1, .7, .15, .9, 1, 1, 0, 0]); y = .42 * unit(harm(n, 100, [-8, 0, -6, -2, -9, -6, -11, -9, -14, -14, -18, -18], r, .3, .0006, (.2, 6))) * st; y += .20 * unit(cnoise(n, [(600, -18), (1900, 0), (3300, -4), (7000, -20)], r) * np.abs(np.sin(TAU * 50 * t)) ** 4) * st; g = sum(a * bank(*_glass(r, f, 5, 1.6), 2.2) for f, a in ((880, 1), (882.2, .8), (1318.5, .5))); add(y, top(g) * np.clip(tt(len(g)) / .12, 0, 1), .32, .42); add(y, clunk(r, .4, .0004, .0012, .04, .2, low=.1), 0, .8); add(y, clunk(r, .4, .0004, .0012, .04, .2, low=.1), 1.82, .6); return finish(y, "lab", -12, LAB, .35, w=0)
@cue("sample_dark", "lab", -29, win=.4, db=-3, takes=3, note="The lamp is put out: the tube lets go of its note, and the cell is left with itself.")
def sample_dark(c):
    r = rng(c["name"]); n = ns(2.6); t = tt(n); st = np.interp(t, [0, .10, .16, .20, .26, 2.6], [1, .9, .3, .55, 0, 0]); y = .34 * unit(harm(n, 100, [-8, 0, -6, -2, -9, -6, -11, -9, -14], r, .3, .0006, (.2, 6)) * np.maximum(st, 1e-4)); g = sum(a * bank(*_glass(r, f, 4, 1.7), 2.4) for f, a in ((440, 1), (441.3, .8), (329.6, .5))); add(y, top(g) * smooth(tt(len(g)) / .10), .16, .55); add(y, clunk(r, .4, .0006, .0016, .04, .2, low=.2), .14, .55); add(y, boom(r, 73.4, .6, 1.2, .05, .03), .2, .35); return finish(y, "lab", -11, LAB, .3, w=0)
@cue("sample_press", "lab", -24, takes=3, win=.3, db=-2, note="The press closes on a sample until it gives.")
def sample_press(c):
    r = rng(c["name"]); d = r.uniform(.45, .65); y = np.zeros(ns(d + 1.2)); add(y, whine(r, d, [(0, 2), (d * .2, 30), (d * .7, 24), (d, 9)], (1, 9, 21), (.4, 1, .3), (220, 2800), .03), 0, .45); n = ns(.55); t = tt(n); cr = conv(dust(n, 900 * np.exp(-((t - .11) / .07) ** 2) + 160 * np.exp(-t / .16), r, spread=1.3), conv(pulse(.0005), _ir(r, 380, 4800, 34, .014)))[:n]; add(y, top(cr), d - .10, .9)
    for a in np.sort(r.uniform(0, .30, r.integers(2, 5))): add(y, top(conv(pulse(.0008), _ir(r, 260, 3200, 20, .03, .15))), d - .10 + a, r.uniform(.3, .9))
    add(y, clunk(r, 2., .0012, .006, .1, .4, low=.9), d + .24, .7); add(y, gas(r, .35, .22, 1900, 1.4), d + .30, .16); return finish(y, "lab", -13, LAB, .4, w=.3)
@cue("sample_alive", "lab", -24.5, takes=3, win=.3, db=-3, note="Something in the cradle answers. Small, wet, deliberate.")
def sample_alive(c):
    r = rng(c["name"]); k = c["take"]; n = ns(1.9); t = tt(n); y = np.zeros(n); wet = [(0, .10), (.17, .34), (.29, .22), (.52, .5)][:3 + (k > 1)]; base = (196, 247, 165)[k - 1]
    for i, (a, d) in enumerate(((.03, .14), (.24, .12), (.42, .34))): m = ns(d + .06); q = tt(m); f = base * (1, 1.12, 1.5)[i] * 2 ** (.18 * np.sin(np.pi * q / d) + .02 * wander(m, 8, 40, r)); ph = np.cumsum(f) / SR; v = (np.sin(TAU * ph) + .5 * np.sin(2 * TAU * ph) + .22 * np.sin(3 * TAU * ph + 1) + .5 * r.standard_normal(m) * .3) * (1 + .5 * np.sin(TAU * np.cumsum(34 * (1 + .2 * wander(m, 3, 20, r))) / SR)); v = tvf(v, lambda z, h: hump(h, (520, 640, 460)[k - 1] * 2 ** (.7 * np.sin(np.pi * np.clip(z / d, 0, 1))), .5) + .3 * hump(h, 1500, .4) + .05, 512); add(y, top(v) * np.sin(np.pi * np.clip(q / (d + .06), 0, 1)) ** .8, a, (.5, .55, .9)[i])
    b = bubbles(n, 46 * np.exp(-((t - .5) / .35) ** 2) + 3 * np.exp(-t), r, 380, 2600, False, .22); y += .55 * top(b); cl = conv(dust(n, 60 * np.exp(-((t - .35) / .3) ** 2) + .1, r), conv(pulse(.0009), _ir(r, 500, 2400, 12, .01)))[:n]; y += .28 * top(cl); return finish(y, "lab", -12, LAB, .4, w=0, tail=.5)
@cue("cradle_seal", "lab", -20, win=.3, note="Danger found: shutters slam round the lab, bolts, purge.")
def cradle_seal(c):
    r = rng(c["name"]); y = seq(2.6, (0, .4, rail(r, .16, [(0, .5), (.14, 3.), (.16, 2.)], .1, 90)), (.15, 1., clunk(r, 4.4, .0007, .006, .2, low=1.1)), (.24, .4, rail(r, .14, [(0, .5), (.12, 3.), (.14, 2.)], .1, 90)), (.37, 1.05, clunk(r, 4.9, .0007, .006, .22, low=1.2)), (.55, .5, clunk(r, 2.2, .0007, .004, .12, low=.5)), (.63, .5, clunk(r, 2.3, .0007, .004, .12, low=.5)), (.71, .55, clunk(r, 2.4, .0007, .004, .12, low=.5)), (.86, .5, gas(r, 1.5, 1.1, 2400, 1.7, whoomp=.6, sweep=-1.2))); return finish(y, "lab", -9, FULL, .5)
@cue("cradle_clear", "lab", -23.5, 1, win=.3, db=-2, note="Safe. The cradle lets go and the light softens.")
def cradle_clear(c):
    r = rng(c["name"]); y = seq(2.4, (0, .7, clunk(r, 1.5, .0008, .003, .09, .5, low=.5)), (.09, .28, gas(r, .6, .4, 1500, 1.5)), (.12, .3, whine(r, .7, [(0, 2), (.2, 26), (.5, 24), (.7, 2)], (1, 9, 21), (.4, 1, .3), (240, 2600), .02)), (.82, .4, clunk(r, 1.1, .0009, .003, .08, .4, low=.4)), (.30, .30, _amber("D4", 1.4, r, .02, .9)), (.42, .26, _amber("A4", 1.4, r, .02, 1.))); return finish(y, "lab", -12, LAB, .35, w=.2)
@cue("furnace", "lab", -19.5, win=.4, note="What cannot be kept is burned. Door, whoomp, roar, and it is over.")
def furnace(c):
    r = rng(c["name"]); n = ns(4.); t = tt(n); e = np.interp(t, [0, .05, .3, 2.5, 3.3, 4], [0, 1., .72, .62, .10, 0]); f1 = paint(n, lambda q, f: np.interp(q, t, e) * (lowp(f, 260 + 1500 * np.exp(-q / .22), 9) * highp(f, 45, 12) + .10 * hump(f, 2300, 1.2)), r, 1, 1024) * (1 + .55 * wander(n, 4, 15, r)); ck = conv(dust(n, 70 * e + .1, r, spread=1.3), conv(pulse(.0004), _ir(r, 500, 5200, 24, .01)))[:n]; y = np.zeros(ns(5.4)); add(y, clunk(r, 3.6, .0009, .006, .18, low=.9), 0, .7); add(y, clunk(r, .5, .0003, .001, .05), .38, .3); add(y, boom(r, 52, .5, 1.2, .5, .02), .50, 1.1); add(y, top(f1), .50, 1.); add(y, top(ck), .50, .30); add(y, clunk(r, 4.2, .0012, .008, .2, low=1.), 4.25, .65); return finish(y, "tube", -11, FULL, .5)

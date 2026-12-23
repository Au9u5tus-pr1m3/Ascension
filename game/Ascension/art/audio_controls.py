"""Things Noah's hands do: guards, breakers, valves, levers, knobs, fibre."""
from audio_mech import *

@cue("switch_guard", "control", -24, win=.2, db=-2, note="Sprung cover lifts off the launch switch.")
def switch_guard(c):
    r = rng(c["name"]); y = seq(.6, (.0, .35, clunk(r, .35, .0004, .0012, .03, .2, low=.05)), (.012, .45, creak(r, .13, [(0, 160), (.13, 420)], beam(980, r, 6, .05), .0004, .3)), (.15, 1., clunk(r, .55, .0005, .0018, .07, .4, low=.2)), (.187, .28, clunk(r, .4, .0004, .0012, .05, .3, low=0)), (.215, .12, clunk(r, .4, .0004, .0012, .05, .3, low=0)))
    return finish(y, "glass", -17, SMALL, .55, w=0, tail=.6)
@cue("switch_throw", "control", -19.5, win=.2, note="The guarded switch goes over. Something large answers far below.")
def switch_throw(c):
    r = rng(c["name"]); near = seq(1.0, (.0, .3, clunk(r, .5, .0004, .0015, .04, .2, low=.05)), (.045, 1., clunk(r, 1.5, .0005, .003, .1, .6, low=.7)), (.058, .35, clunk(r, .5, .0003, .001, .05, .3, low=0)))
    far = seq(1.2, (.21, 1., clunk(r, 9, .0030, .018, .4, 1., low=1.6))); y = inroom(near, "glass", -14); f = inroom(lp(far, 700, 1), "vast", 2); m = np.zeros(max(len(y), len(f))); m[:len(y)] += y; m[:len(f)] += .75 * f
    return tone(weight(top(m), 90, 2.4, .4), FULL, .45)[:ns(6.4)]
@cue("breaker_throw", "control", -16.5, takes=3, win=.2, note="Knife breaker the length of a forearm: ratchet, slam, spring, and the bus takes load.")
def breaker_throw(c):
    r = rng(c["name"]); t1 = r.uniform(.17, .23); p = [(i * (t1 / 4) * r.uniform(.9, 1.1), .16 + .05 * i, clunk(r, .7, .0005, .0018, .05, .2, low=.05)) for i in range(4)]
    spring = beam(r.uniform(150, 190), r, 9, .7, .25); hum = harm(ns(.9), 100, [0, -2, -6, -6, -9, -10, -14, -16], r, .4, .001, (2, 9)) * decay(ns(.9), .75, 0, .004)
    p += [(t1, 1., clunk(r, 5, .0006, .006, .2, 1., low=1.1, k=20)), (t1 + .021, .5, clunk(r, 2., .0005, .003, .12, .6, low=.3)), (t1 + .004, .16, top(conv(contact(r, .002, .0006, .003, 6), bank(*spring, 1.)))), (t1 + .055, .22, clunk(r, 1., .0005, .002, .08, .4, low=0)), (t1 + .01, .20, top(hum))]
    return finish(seq(1.5, *p), "tube", -11, w=.5)
@cue("breaker_arc", "control", -18.5, win=.2, note="Contacts part under load: a tearing blue arc, dying into crackle.")
def breaker_arc(c):
    r = rng(c["name"]); n = ns(1.5); t = tt(n); hz = np.abs(np.sin(TAU * 50 * t + .5 * wander(n, 2, 12, r))); e = np.exp(-t / .22) * (1 + .5 * wander(n, 6, 40, r)); y = paint(n, lambda q, f: hump(f, 2600 * 2 ** (-1.2 * np.minimum(q, 1.2)), 1.9) + .8 * hump(f, 420, 1.), r, 1, 256)
    y = sat(unit(y) * (.25 + hz ** 3) * e * 1.6, 1.8); cr = conv(dust(n, 700 * np.exp(-t / .33) + 14 * np.exp(-t / .7), r, spread=1.3), conv(pulse(.00012), _ir(r, 1200, 7000, 22, .008)))[:n]; b = harm(n, 100, [-2, 0, -4, -2, -7, -5, -9, -8, -12, -12], r, .5, .003, (3, 20)) * e
    y = .8 * y + .55 * top(cr) + .30 * unit(b); add(y, boom(r, 74, .22, .6), .0, .9); add(y, clunk(r, 1.4, .0004, .002, .08), 0, .6); return finish(y, "tube", -11, [(40, -10), (80, -3), (150, 0), (350, -1), (800, -2), (1700, -3), (3200, -6), (6000, -11), (11000, -19), (17000, -31)], .5)
def _ir(r, lo, hi, k, t60, dur=.08): f = np.exp(r.uniform(np.log(lo), np.log(hi), k)); return bank(f, t60 * r.uniform(.5, 1.7, k), r.standard_normal(k), dur)
@cue("valve_turn", "control", -23, takes=3, win=.3, db=-2, note="A hand wheel gives a quarter turn; the pipe's voice changes.")
def valve_turn(c):
    r = rng(c["name"]); d = r.uniform(.75, 1.05); stem = join(shell(.22, .012, r, 1.6, 3600, (16, .012)), beam(r.uniform(230, 300), r, 8, .18)); a = r.uniform(26, 38); u = r.choice([-1, 1]) * .5; n = ns(d + .5); t = tt(n)
    flow = paint(n, lambda q, f: (hump(f, 640 * 2 ** (u * np.clip(q / d, 0, 1)), .9) + .4 * hump(f, 2300 * 2 ** (u * np.clip(q / d, 0, 1)), .8)) * swell_t(q, d + .5), r, 1, 512); y = .30 * unit(flow)
    add(y, creak(r, d * .52, [(0, a * .6), (d * .3, a * 1.9), (d * .52, a)], stem, .0009, .25, .5), .03, .75); add(y, creak(r, d * .42, [(0, a), (d * .2, a * 2.5), (d * .42, a * .8)], stem, .0008, .25, .5), .03 + d * .52, .6); add(y, clunk(r, 1.1, .0010, .004, .09, .4, low=.3), 0, .35); add(y, clunk(r, 1.3, .0012, .004, .1, .4, low=.4), d - .03, .5)
    return finish(y, "tube", -12, FULL, .5)
def swell_t(q, d): return np.sin(np.pi * np.clip(q / d, 0, 1)) ** .6
@cue("valve_seat", "control", -22, win=.3, note="The valve bottoms out and the flow behind it stops.")
def valve_seat(c):
    r = rng(c["name"]); n = ns(.45); flow = paint(n, lambda q, f: hump(f, 760 * 2 ** (1.7 * q / .33), .8) * np.clip(1 - q / .36, 0, 1) ** .7, r, 1, 512); pipe = shell(.3, .014, r, 4, 2600, (6, .008))
    y = seq(1.6, (0, .45, top(flow)), (.34, 1., clunk(r, 3, .0011, .007, .16, low=1.)), (.35, .45, top(conv(contact(r, .004, .001, .004, 8), bank(*pipe, 1.2)))), (.51, .16, top(conv(contact(r, .004, .001, .004, 8), bank(*pipe, 1.0)))), (.64, .07, top(conv(pulse(.003), bank(*pipe, .8))))); return finish(y, "tube", -11)
@cue("lever", "control", -21, takes=3, win=.2, db=-2, note="Hand lever through its detents to a firm stop.")
def lever(c):
    r = rng(c["name"]); k = r.integers(3, 6); d = r.uniform(.2, .3); y = seq(.9, *[(i * d / k * r.uniform(.92, 1.08), r.uniform(.14, .26), clunk(r, .6, .0005, .0016, .05, .2, low=.1)) for i in range(k)], (.0, .12, rail(r, d, [(0, .1), (d * .6, 1.), (d, .8)], 9, 140)), (d, 1., clunk(r, r.uniform(1.6, 2.3), .0008, .004, .11, .6, low=.7)), (d + .03, .2, clunk(r, .7, .0005, .002, .06, .3, low=0)))
    return finish(y, "tube", -13, FULL, .5)
@cue("knob", "control", -26, takes=4, win=.1, db=-5, note="Machined knob, two or three soft detents.")
def knob(c):
    r = rng(c["name"]); k = r.integers(2, 4); g = r.uniform(.035, .055); y = seq(.35, *[(.004 + i * g * r.uniform(.9, 1.1), r.uniform(.6, 1), clunk(r, r.uniform(.24, .32), .0004, .0011, .022, .12, low=.12, k=6)) for i in range(k)], (0, .05, top(paint(ns(k * g + .02), lambda t, f: hump(f, 1500, 1.2), r, 1, 256)))); return finish(y, "lab", -14, TINY, .5, w=0)
@cue("dial_tick", "control", -27, takes=4, win=.1, db=-6, note="One tick of a fine dial.")
def dial_tick(c):
    r = rng(c["name"]); y = seq(.16, (.002, 1., clunk(r, r.uniform(.19, .24), .00028, .0008, .016, .08, low=.08, k=5, g=.22)), (.002 + r.uniform(.006, .010), .25, clunk(r, .2, .0003, .0007, .012, .06, low=0, k=3))); return finish(y, "lab", -15, TINY, .5, w=0)
@cue("clamp", "control", -21, takes=3, win=.2, db=-1, note="Air-driven clamp bites.")
def clamp(c):
    r = rng(c["name"]); y = seq(1.0, (0, .28, gas(r, .16, .5, 2200, 1.4, on=.01)), (.075, 1., clunk(r, r.uniform(1.7, 2.4), .0007, .0035, .12, .6, low=.8)), (.093, .3, clunk(r, .9, .0005, .002, .07, .3, low=0)), (.13, .26, gas(r, .6, r.uniform(.22, .36), 3000, 1.4, sweep=-.8))); return finish(y, "tube", -12.5, FULL, .5)
def _glass(r, f0, k=7, t60=.35): q = np.array([1, 2.32, 4.25, 6.63, 9.38, 12.2, 15.6][:k]); return f0 * q * (1 + .01 * r.standard_normal(k)), t60 * q ** -.6, q ** -.7 * r.choice([-1, 1], k)
@cue("fibre_pick", "control", -26, takes=3, win=.2, db=-4, note="Lifting one glass strand out of a thousand.")
def fibre_pick(c):
    r = rng(c["name"]); n = ns(.55); y = .10 * top(paint(n, lambda t, f: hump(f, 3000 * 2 ** (.5 * np.sin(9 * t)), .8) * np.sin(np.pi * np.clip(t / .4, 0, 1)) ** 2, r, 1, 512))
    for i in range(r.integers(4, 8)): add(y, top(conv(pulse(.0003), bank(*_glass(r, r.uniform(780, 1500), 6, r.uniform(.08, .3)), .4))), r.uniform(.01, .33), r.uniform(.15, 1) ** 1.5)
    return finish(y, "tube", -13, [(200, -26), (450, -9), (900, 0), (1800, -1), (3200, -5), (6000, -11), (11000, -20), (17000, -33)], .45, w=0, tail=.5)
@cue("fibre_join", "control", -23.5, win=.3, db=-2, note="Fusion splice: a hair of arc, then the glass settles on one note.")
def fibre_join(c):
    r = rng(c["name"]); n = ns(.55); t = tt(n); arc = paint(n, lambda q, f: hump(f, 2700, 1.) + .35 * hump(f, 900, .8), r, 1, 256) * (.35 + np.abs(np.sin(TAU * 100 * t)) ** 4) * swell(n, 0, .02, .42, .52); y = seq(2.3, (0, .5, clunk(r, .3, .0003, .001, .03, .15, low=.1)), (.12, .32, top(arc)), (.63, .5, clunk(r, .35, .0004, .001, .03, .15, low=.2)))
    g = sum(a * bank(*_glass(r, f, 5, 1.3), 1.6) for f, a in ((587.3, 1), (588.6, .8), (880, .6))); n2 = len(g); add(y, top(g) * np.clip(tt(n2) / .05, 0, 1), .60, .55); return finish(y, "tube", -11, SMALL, .35, w=0)
@cue("fibre_live", "control", -23.5, 2, win=.4, note="Light runs the length of the arch: glass wakes in order, data starts to whisper.")
def fibre_live(c):
    r = rng(c["name"]); n = ns(3.4); y = np.zeros((2, n)); notes = np.array([146.8, 220, 293.7, 440, 587.3, 659.3, 880, 1174.7, 1318.5, 1760])
    for i, f in enumerate(notes):
        for k in range(4): m = _glass(r, f * (1 + .002 * r.standard_normal()), 4, 1.5); add(y, pan(top(bank(*m, 1.8)) * np.clip(tt(ns(1.8)) / .03, 0, 1), r.uniform(-.7, .7)), .10 + i * .085 + r.uniform(0, .12), .30 * (293 / f) ** .35)
    sh = paint(n, lambda t, f: hump(f, 700 * 2 ** (2.2 * smooth(t / 1.1)), .8) * swell_t(np.minimum(t, 2.6), 2.6) ** 1.5, r, 2, 1024) * (1 + .5 * wander(n, 9, 34, r, 2)); y += .22 * unit(sh); k = conv(dust(n, 150 * swell(n, .3, 1.1, 1.6, 3.1) + 1, r), conv(pulse(.0003), _ir(r, 1200, 4600, 16, .01)))[:n]; y += .10 * pan(unit(k), .1)
    add(y, stereo(boom(r, 73.4, .9, 1.6, .02, .03)), .85, .8); y = y + dbg(-9) * conv(y.mean(0), space("hall", 2))[:, :n]; return tone(y, [(50, -10), (75, -1), (150, 0), (300, -1), (600, -2), (1200, -4), (2400, -9), (4500, -15), (9000, -25), (16000, -40)], .4)

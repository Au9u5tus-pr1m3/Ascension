"""Doors, hatches, the pod, the chair, the lift and the sled."""
from audio_mech import *

@cue("door_open", "door", -20, win=.4, more=2, db=-3, note="Cabin and lab doors: magnetic latch lets go, a breath of pressure, a heavy panel runs aside.")
def door_open(c):
    r = rng(c["name"]); y = seq(2.1, (.005, .8, clunk(r, 2.2, .0007, .004, .12)), (.045, .4, clunk(r, .8, .0005, .002, .08, low=.2)), (.06, .34, gas(r, .75, .55, 2100, 1.6, whoomp=.5, sweep=-.8)),
        (.16, .8, rail(r, 1.15, [(0, 0), (.3, 1.7), (.8, 1.6), (1.13, .1), (1.15, 0)], .55, 66)), (.16, .20, whine(r, 1.15, [(0, 2), (.28, 44), (.85, 40), (1.15, 4)], band=(220, 2600))), (1.27, .85, clunk(r, 4, .0014, .009, .2, low=1.)), (1.33, .25, clunk(r, 1.2, .0009, .003, .1, low=.2)))
    return finish(y, "tube", -11)
@cue("door_close", "door", -19.5, win=.4, more=2, db=-3, note="The same panel coming home and sealing.")
def door_close(c):
    r = rng(c["name"]); y = seq(2.0, (.005, .4, clunk(r, 1.2, .0007, .003, .1, low=.3)), (.04, .75, rail(r, 1.0, [(0, 0), (.22, 1.5), (.75, 1.9), (.99, 1.2), (1., 0)], .55, 66)), (.04, .18, whine(r, 1.0, [(0, 2), (.25, 40), (.85, 46), (1., 6)], band=(220, 2600))),
        (1.03, 1.1, clunk(r, 5.5, .0012, .010, .22, low=1.2)), (1.075, .45, clunk(r, 1.6, .0006, .003, .1, low=.3)), (1.13, .18, gas(r, .4, .28, 1700, 1.5)), (1.21, .4, clunk(r, 2., .0007, .003, .12, low=.4)))
    return finish(y, "tube", -11)
@cue("hatch_unlock", "door", -19.5, win=.4, note="Four bolts the size of an arm draw back, one after another, then pressure.")
def hatch_unlock(c):
    r = rng(c["name"]); p = [(0, .22, whine(r, .5, [(0, 2), (.2, 30), (.5, 5)], (1, 8, 19), band=(160, 1900)))]
    for i, t0 in enumerate((.22, .53, .80, 1.16)): p += [(t0 - .10, .30, top(rail(r, .12, [(0, .2), (.09, 1.3), (.12, .6)], .3, 90))), (t0, r.uniform(.75, 1), clunk(r, 5 + i * .3, .0010, .007, .24, low=.9)), (t0 + r.uniform(.05, .08), .25, clunk(r, 1.6, .0008, .003, .12, low=.2))]
    p += [(1.32, .42, gas(r, 1.1, .9, 1900, 1.7, whoomp=.8, sweep=-1.))]; return finish(seq(2.9, *p), "deep", -11.5)
@cue("hatch_open", "door", -19, win=.4, note="A thick hatch swings out: hydraulics, an old hinge, air finding a new level.")
def hatch_open(c):
    r = rng(c["name"]); hinge = join(plate(2.2, 1.7, .05, r, 2600, (7, .012)), beam(128, r, 9, .6))
    y = seq(3.9, (0, .75, clunk(r, 5, .0016, .010, .2, low=1.)), (.05, .30, gas(r, 1.6, 1.3, 900, 1.6, whoomp=.6, sweep=.5)), (.25, .55, creak(r, 1.5, [(0, 16), (.7, 58), (1.2, 40), (1.5, 21)], hinge, .0014)), (1.5, .34, creak(r, .9, [(0, 24), (.4, 66), (.9, 30)], hinge, .0010)),
        (.1, .28, whine(r, 2.6, [(0, 2), (.5, 23), (2., 26), (2.6, 2)], (1, 7, 13), (.5, 1, .3), (110, 1500), .035)), (.15, .5, rail(r, 2.5, [(0, 0), (.7, .8), (1.9, .9), (2.5, 0)], 9, 48, grit=.1)), (2.72, .9, clunk(r, 7, .0025, .014, .24, low=1.2)))
    return finish(y, "deep", -10.5)
@cue("hatch_close", "door", -17.5, win=.4, note="It swings home, lands, and the bolts go back in.")
def hatch_close(c):
    r = rng(c["name"]); hinge = join(plate(2.2, 1.7, .05, r, 2600, (7, .012)), beam(128, r, 9, .6))
    y = seq(4.1, (.0, .30, creak(r, 1.2, [(0, 22), (.7, 52), (1.2, 70)], hinge, .0012)), (0, .26, whine(r, 1.5, [(0, 2), (.4, 24), (1.3, 27), (1.5, 3)], (1, 7, 13), (.5, 1, .3), (110, 1500), .035)), (0, .4, rail(r, 1.5, [(0, 0), (.6, .8), (1.45, 1.3), (1.5, 0)], 9, 48, grit=.1)),
        (1.52, 1.5, clunk(r, 9, .0014, .013, .34, 1.4, low=1.5, k=22)), (1.60, .4, clunk(r, 3, .0009, .005, .15, low=.4)), (1.95, .65, clunk(r, 4.6, .0009, .006, .2, low=.8)), (2.17, .65, clunk(r, 4.9, .0009, .006, .2, low=.8)), (2.40, .8, clunk(r, 5.3, .0009, .006, .22, low=.9)), (2.5, .16, gas(r, .6, .45, 1500, 1.5)))
    return finish(y, "deep", -10.5)
@cue("pod_release", "door", -18.5, win=.4, note="Heard from inside: three latches, the seal tears, cold gas rolls out.")
def pod_release(c):
    r = rng(c["name"]); seal = creak(r, .34, [(0, 60), (.2, 190), (.34, 320)], join(plate(.9, .6, .01, r, 3000, (26, .02)), beam(210, r, 5, .08)), .0009, .3)
    a = seq(4.2, (.02, .7, clunk(r, 3, .0009, .005, .12, low=.7)), (.36, .7, clunk(r, 3.2, .0009, .005, .12, low=.7)), (.66, .9, clunk(r, 3.6, .0009, .006, .14, low=.9)), (.80, .30, seal))
    g = seq(4.2, (1.06, 1., gas(r, 3.0, 2.0, 2500, 1.7, whoomp=.9, on=.012, sweep=-1.3)), (1.08, .5, gas(r, 2.4, 1.5, 620, 1.2, on=.05, sweep=-.6)), (2.75, .3, clunk(r, 1.8, .0012, .004, .1, low=.4)), (3.02, .16, gas(r, .5, .3, 3000, 1.2)))
    y = inroom(top(a) + .8 * g, "pod", -6); y = inroom(y, "tube", -15); return tone(weight(top(y), 100, 2.2, .3), [(35, -9), (60, -2), (110, 0), (240, -2), (500, -4), (1000, -6), (2000, -8), (3300, -11), (6000, -17), (11000, -26), (17000, -40)], .55)
@cue("pod_open", "door", -20, win=.4, note="The front lifts away and the small shell around you becomes a room.")
def pod_open(c):
    r = rng(c["name"]); dry = seq(3.4, (0, .5, clunk(r, 2.6, .001, .005, .12, low=.6)), (.12, .55, whine(r, 2.3, [(0, 1), (.6, 27), (1.7, 30), (2.3, 2)], (1, 8, 17), (.5, 1, .35), (140, 2300), .02)), (.1, .7, rail(r, 2.35, [(0, 0), (.7, .9), (1.7, 1.), (2.35, 0)], .8, 58, grit=.2)),
        (.2, .30, gas(r, 1.9, 1.6, 780, 1.4, on=.25, sweep=.9)), (2.42, .9, clunk(r, 4.4, .0016, .009, .2, low=1.)), (2.5, .22, clunk(r, 1., .0008, .003, .1, low=.2)))
    n = len(dry); m = ramp(n, (0, 0), (.25, .05), (1.6, 1), (4, 1)); inside = inroom(lp(dry, 1500, 1) * (1 - m), "pod", -2); outside = inroom(dry * (.25 + .75 * m), "tube", -9); L = max(len(inside), len(outside)); y = np.zeros(L); y[:len(inside)] += inside; y[:len(outside)] += outside
    return tone(weight(top(y), 100, 2.2, .3), FULL, .5)

@cue("frost_wipe", "detail", -23, takes=3, win=.2, db=-2, note="A palm clears frost from glass: crystals breaking, then a dull squeak.")
def frost_wipe(c):
    r = rng(c["name"]); d = r.uniform(.75, 1.05); n = ns(d); t = tt(n); v = np.sin(np.pi * np.clip(t / d, 0, 1)) ** .8 * (1 + .35 * wander(n, 2, 8, r)); ice = bank(np.exp(r.uniform(np.log(1500), np.log(7500), 40)), r.uniform(.004, .018, 40), r.standard_normal(40), .05)
    y = .8 * unit(conv(dust(n, 1500 * v ** 2 + 5, r, spread=1.1), conv(pulse(.00018), ice))[:n]); sc = paint(n, lambda q, f: (hump(f, 2300 * (.7 + .5 * np.interp(q, t, v)), 1.1) + .5 * hump(f, 420, 1.)) * np.interp(q, t, v) ** 1.3, r, 1, 512); y += .7 * unit(sc) * (.6 + .4 * np.abs(wander(n, 14, 60, r)))
    m = ns(d * .45); pane = join(plate(.9, .5, .012, r, 4200, (30, .012), c=5500), (np.array([510., 1020, 1540]) * r.uniform(.9, 1.15), np.array([.05, .04, .03]), np.array([4, 2, 1.])))
    sq = creak(r, d * .45, [(0, r.uniform(240, 300)), (d * .2, r.uniform(330, 420)), (d * .45, r.uniform(200, 260))], pane, .0007, .05); add(y, sq * np.sin(np.pi * np.arange(len(sq)) / len(sq)) ** 2, d * r.uniform(.3, .5), 1.1)
    return finish(y, "pod", -9, [(80, -18), (160, -7), (350, -3), (700, 0), (1400, -1), (2600, -3), (4500, -8), (8000, -15), (14000, -28)], .6, w=0)

@cue("chair_sit", "chair", -22.5, win=.3, note="A heavy body lowers itself: frame takes the load, padding breathes out, a buckle.")
def chair_sit(c):
    r = rng(c["name"]); n = ns(.55); pad_ = paint(n, lambda t, f: (np.exp(-((t - .12) / .09) ** 2) + .4 * np.exp(-((t - .33) / .1) ** 2)) * (hump(f, 420, 1.3) + .35 * hump(f, 1700, 1.)), r, 1, 512)
    y = seq(1.7, (.03, 1., boom(r, 58, .22, .6, tau=.02)), (.02, .6, top(pad_)), (.05, .35, creak(r, .5, [(0, 30), (.2, 70), (.5, 26)], join(beam(205, r, 8, .12), plate(.8, .6, .012, r, 3000, (24, .02))), .001)), (.17, .4, clunk(r, 2.6, .0016, .008, .1, low=.6)), (.62, .3, clunk(r, .6, .0005, .002, .06, low=.1)), (.70, .22, clunk(r, .45, .0004, .0015, .05, low=.05)), (.92, .15, clunk(r, 1.2, .001, .004, .1, low=.3)))
    return finish(y, "glass", -15, tail=.8)
@cue("chair_turn", "chair", -23.5, win=.4, note="The chair rotates on a great bearing.")
def chair_turn(c):
    r = rng(c["name"]); y = seq(3.1, (0, .5, clunk(r, 2.2, .001, .005, .1, low=.6)), (.08, .8, rail(r, 2.3, [(0, 0), (.6, .7), (1.6, .75), (2.3, 0)], .33, 54, grit=.12)), (.05, .42, whine(r, 2.4, [(0, 1), (.55, 25), (1.6, 27), (2.4, 1)], (1, 7, 17), (.5, 1, .3), (120, 1900), .02)), (2.36, .5, clunk(r, 3.2, .0022, .010, .12, low=.9)))
    return finish(y, "glass", -14, tail=1.)
@cue("chair_lock", "chair", -20, win=.3, note="Two pins go home. You are part of the ship now.")
def chair_lock(c):
    r = rng(c["name"]); y = seq(1.6, (.0, .14, whine(r, .16, [(0, 10), (.1, 50), (.16, 30)])), (.13, .8, clunk(r, 3.6, .0008, .006, .16, low=1.)), (.255, 1., clunk(r, 4.4, .0008, .007, .2, low=1.3)), (.32, .3, clunk(r, 1., .0006, .002, .08, low=.1)), (.36, .12, gas(r, .4, .25, 1900, 1.4)))
    return finish(y, "glass", -13.5, tail=1.3)
@cue("chair_glide", "chair", -22, win=.4, note="Four seconds along the rail to the front glass: weight, rollers, a slow stop.")
def chair_glide(c):
    r = rng(c["name"]); v = [(0, 0), (.25, .15), (1.2, 2.), (2.7, 2.1), (3.75, .25), (4., 0)]
    y = seq(4.05, (0, 1., rail(r, 4., v, .75, 46, grit=.22)), (0, .30, whine(r, 4., [(0, 1), (1.2, 33), (2.7, 35), (3.8, 5), (4., 1)], (1, 6, 19), (.6, 1, .25), (90, 1700), .018)), (0, .4, conv(cnoise(ns(3.9), [(20, -6), (40, 0), (90, -4), (300, -24)], r), pulse(.004)) * swell(ns(3.9) + ns(.004) - 1, 0, 1.2, 2.7, 3.9) * .35))
    return finish(y, "glass", -13, w=.4, tail=1.)
@cue("chair_arms", "chair", -23.5, win=.3, note="Controls swing in from both sides and settle.")
def chair_arms(c):
    r = rng(c["name"]); p = []
    for t0, s in ((0, 1.), (.17, 1.12)): p += [(t0, .5, whine(r, 1.25, [(0, 2), (.3, 38 * s), (.85, 36 * s), (1.25, 3)], (1, 9, 22), band=(230, 3000), rough=.02)), (t0, .22, rail(r, 1.25, [(0, 0), (.4, 1), (1.25, 0)], 9, 120, grit=.3)), (t0 + 1.27, .75, clunk(r, 1.5 / s, .0008, .003, .1, low=.4)), (t0 + 1.36, .28, clunk(r, .5, .0004, .0015, .05, low=.05))]
    return finish(seq(2.2, *p), "glass", -14, SMALL, .5, tail=.9)
@cue("chair_stop", "chair", -22, win=.3, note="Arrival at the glass: brake, coupling, a last settle.")
def chair_stop(c):
    r = rng(c["name"]); y = seq(1.9, (0, .3, gas(r, .5, .35, 1300, 1.5)), (0, .4, rail(r, .35, [(0, .7), (.2, .3), (.35, 0)], .2, 50)), (.33, 1., clunk(r, 5, .0016, .010, .2, low=1.2)), (.47, .5, clunk(r, 2.4, .0008, .004, .12, low=.4)), (.80, .16, creak(r, .4, [(0, 20), (.4, 9)], beam(150, r, 8, .3), .0014)))
    return finish(y, "glass", -13, tail=1.3)

# lift and sled: start, loop and stop share one machine, so they join in the middle of the motion
def _lift(r, dur, pts, circ=False, mull=1.):
    n = ns(dur) if not circ else loopn(dur); t = tt(n); v = ramp(n, *pts) if not circ else np.ones(n); L = lambda f: float(snap(f, n)) if circ else f; ph = np.cumsum(v) / SR
    y = np.zeros(n)
    for f, a in ((49, .8), (98, 1.), (147, .55), (196, .6), (294, .4), (441, .3), (588, .22), (882, .12), (1176, .07)): y += a * np.sin(TAU * L(f * mull) * ph + r.uniform(0, 6)) * (1 + .22 * wander(n, .3, 6, r))
    nz = [(28, -10), (60, 0), (150, -3), (420, -8), (1100, -14), (3000, -25), (9000, -45)]; z = cnoise(n, nz, r) * (1 + .25 * np.sin(TAU * L(7.4) * ph)); f2 = lambda q, f: lowp(f, 300 * 2 ** (2. * np.interp(q, t, v)), 9) * np.interp(q, t, v); z = z if circ else tvf(z, f2)
    return .62 * unit(y * v ** .6) + .42 * z / (rms(z) + 1e-9) * (rms(v) if not circ else 1)
def _join(name, kind, dur, c, room, wet, mull, pts, extra=()):
    r = rng(name, kind); y = _lift(r, dur, pts, kind == "loop", mull)
    for t0, g, x in extra: y = pad(y, max(0, t0 + len(x) / SR - len(y) / SR)); add(y, x, t0, g)
    return y
LIFT = [(35, -8), (60, -1), (110, 0), (240, -3), (500, -7), (1000, -11), (2000, -17), (4000, -25), (8000, -37), (15000, -52)]
@cue("lift_start", "lift", -23, win=.4, note="Contactor, motor takes the load. Ends at the loop's speed.")
def lift_start(c):
    r = rng("lift", 1); y = _join("lift", "start", 1.5, c, "tube", -12, 1, [(0, 0), (.18, 0), (.5, .35), (1.3, 1), (1.5, 1)], [(.0, 3., clunk(r, 1.6, .0006, .003, .1, low=.4)), (.14, 4.4, clunk(r, 3.6, .0014, .008, .16, low=1.))]); y = y[:ns(1.5)]; c["exact"] = 1
    y = tone(inroom(y, "tube", -12)[:len(y)], LIFT, .5); y[-ns(.12):] *= np.cos(np.linspace(0, np.pi / 2, ns(.12))); return y
@cue("lift_loop", "lift", -26, loop=True, note="Lift platform moving.")
def lift_loop(c): return tone(inroomc(_join("lift", "loop", 12, c, "", 0, 1, ()), "tube", -12, 1), LIFT, .5, circ=True)
@cue("lift_stop", "lift", -23, win=.4, note="Brake, pads meet, the cable lets out its breath.")
def lift_stop(c):
    r = rng("lift", 2); y = _join("lift", "stop", 1.0, c, "tube", -12, 1, [(0, 1), (.12, 1), (.75, .25), (.9, 0), (1., 0)], [(.86, 4.6, clunk(r, 4.2, .0016, .010, .18, low=1.2)), (.98, 1.8, clunk(r, 1.6, .0008, .003, .1, low=.3)), (1.0, .8, gas(r, .5, .3, 1300, 1.5))]); a = ns(.06); y[:a] *= np.sin(np.linspace(0, np.pi / 2, a)); return tone(inroom(y, "tube", -12), LIFT, .4)
SLED = [(35, -6), (60, 0), (110, 0), (240, -3), (500, -6), (1000, -9), (2000, -14), (4000, -21), (8000, -32), (15000, -47)]
def _sled(r, n, v, circ):
    t = tt(n); L = lambda f: float(snap(f, n)) if circ else f; ph = np.cumsum(v) / SR; w = (lambda q: np.interp(q, t, v)); jl = float(snap(4.0, n)) if circ else 4.
    z = cnoise(n, [(28, -8), (55, 0), (130, -2), (350, -6), (900, -10), (2200, -17), (6000, -30), (12000, -46)], r) * (1 + .22 * np.sin(TAU * L(11.) * ph)); z = tvf(z, lambda q, f: lowp(f, 240 * 2 ** (3. * w(q)), 9) * w(q), circ=circ); y = .55 * z / (rms(z) + 1e-9) * rms(v)
    wind = tvf(cnoise(n, [(200, -10), (700, 0), (1600, -5), (5000, -20)], r) * (1 + .3 * wander(n, .3, 3, r)), lambda q, f: hump(f, 800 * 2 ** (w(q) - 1), 1.2) * w(q) ** 2, circ=circ); y += .22 * wind / (rms(wind) + 1e-9) * rms(v)
    mag = sum(a * np.sin(TAU * L(f) * ph + r.uniform(0, 6)) * (1 + .3 * wander(n, .3, 5, r)) for f, a in ((73.4, 1), (146.8, .7), (220.2, .4), (440.4, .35), (660.6, .2), (1174.4, .1))); y += .5 * unit(mag * v)
    marks = np.arange(int(ph[-1] * jl + .5)) / jl; at = np.interp(marks + .02, ph, t); h = conv(contact(r, .005, .0012, .006, 10, .14), bank(*join(plate(1.6, .8, .02, r, 2600, (14, .016)), beam(150, r, 7, .2)), .5)); k = train(n, np.concatenate([at, at + .045]), np.concatenate([np.interp(at, t, v), .55 * np.interp(at, t, v)]), circ); k = cconv(k, h) if circ else conv(k, h)[:n]; return y + .72 * unit(k) * (1 if circ else np.sqrt(v + 1e-9))
@cue("sled_start", "lift", -21.5, win=.4, note="The service sled lifts and pulls away. Ends at the loop's speed.")
def sled_start(c):
    r = rng("sled", 1); n = ns(2.2); y = _sled(r, n, ramp(n, (0, 0), (.3, .02), (1.9, 1), (2.2, 1)), False); add(y, clunk(r, 3.4, .0009, .006, .16, low=1.), 0., 2.6); add(y, gas(r, .5, .35, 1500, 1.5), .06, .7); c["exact"] = 1
    y = tone(inroom(y, "tube", -12)[:n], SLED, .5); y[-ns(.12):] *= np.cos(np.linspace(0, np.pi / 2, ns(.12))); return y
@cue("sled_loop", "lift", -23, loop=True, note="Sled at speed: joints, magnets, air.")
def sled_loop(c): r = rng("sled", 2); n = loopn(14); return tone(inroomc(_sled(r, n, np.ones(n), True), "tube", -12, 1), SLED, .5, circ=True)
@cue("sled_stop", "lift", -21.5, win=.4, note="Magnets drag it down; it sets on its rests.")
def sled_stop(c):
    r = rng("sled", 3); n = ns(1.9); y = _sled(r, n, ramp(n, (0, 1), (.15, 1), (1.4, .12), (1.65, 0), (1.9, 0)), False); y = pad(y, .8); add(y, clunk(r, 4.4, .0014, .010, .18, low=1.2), 1.62, 3.2); add(y, gas(r, .7, .5, 1200, 1.5, whoomp=.4), 1.70, .8); add(y, clunk(r, 1.4, .0008, .003, .1, low=.3), 1.86, 1.1)
    a = ns(.06); y[:a] *= np.sin(np.linspace(0, np.pi / 2, a)); return tone(inroom(y, "tube", -12), SLED, .4)

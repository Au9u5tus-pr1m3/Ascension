"""Doors, hatches, the pod, the chair, the lift and the sled."""
from audio_mech import *

# The ship's doors (src/Ship/Door.cs): two leaves run 0.89 m apart in 0.60 s, softly away and softly home, after two pins have drawn back; shut they come together in 0.84 s
# and the pins go in until 0.95. The sound keeps those times: it used to end half a second after the leaves had stopped. It is heard a hundred times in an evening, so it is
# short, low and felted, without a hiss, and there are six of each, with other motors, other air and another weight. Door.cs gives every door a height of its own.
DOOR = [(35, -9), (60, -1), (100, 0), (220, -2), (450, -5), (900, -9), (1800, -14), (3200, -21), (6000, -31), (11000, -44), (17000, -56)]
@cue("door_open", "door", -23, win=.4, more=5, db=-3, note="The ship's doors: pins draw back, thick air gives way, two heavy leaves run apart and are caught in felt. As long as the leaves take: 0.60 s.")
def door_open(c):
    r = rng(c["name"], "b"); k = r.uniform(.80, 1.22); y = seq(1.3, (.003, r.uniform(.35, .55), clunk(r, r.uniform(1.3, 2.1), .0018, .005, .08, low=.5)), (.055, r.uniform(.12, .3), clunk(r, r.uniform(.7, 1.1), .0014, .003, .06, low=.2)),
        (.03, r.uniform(.10, .20), gas(r, .45, .32, r.uniform(520, 820), 1.4, whoomp=.5, on=.02, sweep=-.8)), (.07, .85, rail(r, .55, [(0, 0), (.10, .5), (.20, 1.7), (.27, 2.1), (.36, 1.6), (.46, .4), (.55, 0)], r.uniform(.40, .62), r.uniform(56, 74), grit=.08)),
        (.07, r.uniform(.03, .08), whine(r, .55, [(0, 2), (.20, 30 * k), (.27, 35 * k), (.46, 9), (.55, 2)], (1, r.choice([7, 8, 9]), 19), band=(150, 1300))), (.575 + r.uniform(-.01, .02), r.uniform(.6, .85), clunk(r, r.uniform(2.4, 3.8), .0040, .012, .10, low=1.1)))
    return finish(y, "tube", -13, DOOR)
@cue("door_close", "door", -23, win=.4, more=5, db=-3, note="The leaves come together, felt on felt, and the pins go in: 0.95 s.")
def door_close(c):
    r = rng(c["name"], "b"); k = r.uniform(.80, 1.22); y = seq(1.7, (.0, .75, rail(r, .84, [(0, 0), (.16, .45), (.32, 1.6), (.42, 1.9), (.54, 1.5), (.70, .5), (.84, 0)], r.uniform(.40, .62), r.uniform(56, 74), grit=.08)),
        (.0, r.uniform(.03, .08), whine(r, .84, [(0, 2), (.32, 26 * k), (.42, 31 * k), (.70, 8), (.84, 2)], (1, r.choice([7, 8, 9]), 19), band=(150, 1300))), (.62, r.uniform(.06, .13), gas(r, .34, .24, r.uniform(480, 760), 1.3, on=.05)),
        (.825, 1.0, clunk(r, r.uniform(3.6, 5.2), .0036, .012, .12, low=1.25)), (.905 + r.uniform(-.015, .015), r.uniform(.22, .42), clunk(r, r.uniform(1.2, 2.), .0018, .004, .08, low=.4)))
    return finish(y, "tube", -13, DOOR)
@cue("grove_door_open", "door", -23, win=.4, more=2, db=-3, note="The hollow's own leaves, twice the weight: 1.5 s, slowly away, and a stop you feel in the floor. Grove.cs.")
def grove_door_open(c):
    r = rng(c["name"]); y = seq(2.6, (.004, .5, clunk(r, 3.2, .0024, .007, .12, low=.8)), (.05, .2, gas(r, .9, .7, r.uniform(420, 640), 1.4, whoomp=.6, on=.06, sweep=-.6)), (.06, .85, rail(r, 1.42, [(0, 0), (.3, .35), (.62, 1.2), (.85, 1.6), (1.1, 1.1), (1.3, .3), (1.42, 0)], r.uniform(.5, .8), r.uniform(44, 56), grit=.07)),
        (1.47, .9, clunk(r, 5.5, .0048, .016, .14, low=1.3)))
    return finish(y, "deep", -13, DOOR)
@cue("grove_door_close", "door", -23, win=.4, more=2, db=-3, note="They come together behind him: 2.2 s.")
def grove_door_close(c):
    r = rng(c["name"]); y = seq(3.4, (0, .8, rail(r, 2.12, [(0, 0), (.3, .5), (.75, 1.3), (1.15, 1.5), (1.6, .8), (1.95, .2), (2.12, 0)], r.uniform(.5, .8), r.uniform(44, 56), grit=.07)), (1.5, .12, gas(r, .7, .5, r.uniform(420, 600), 1.3, on=.2)),
        (2.13, 1.0, clunk(r, 6.5, .0046, .016, .15, low=1.4)), (2.26, .3, clunk(r, 2.2, .0022, .005, .1, low=.5)))
    return finish(y, "deep", -13, DOOR)
# the door of the launch bay (src/Ship/Modules/Hangar.cs: pins 1.15 s, leaves 5.2 s). He hears it through the hull and his own craft: the air in the bay is already gone
@cue("bay_unlock", "door", -18.5, win=.4, note="The launch bay: three pins as long as a man draw back, one after another. 1.15 s. Hangar.cs.")
def bay_unlock(c):
    r = rng(c["name"]); p = [(0, .30, whine(r, 1.0, [(0, 2), (.30, 21), (.85, 17), (1.0, 3)], (1, 7, 13), band=(70, 700))), (.05, .40, gas(r, 1.5, 1.1, 460, 1.4, whoomp=.8, on=.03, sweep=-.8))]
    for i, t0 in enumerate((.16, .50, .84)): p += [(t0 - .10, .34, rail(r, .14, [(0, .2), (.10, 1.2), (.14, .5)], .5, 60)), (t0, r.uniform(.85, 1), clunk(r, 9 + i * .8, .0030, .014, .30, 1.2, low=1.4))]
    return finish(seq(3.0, *p), "deep", -11)
@cue("bay_open", "door", -18, win=.4, note="Two leaves as thick as a wall run seven metres apart: 5.2 s, slowly away, a long roll on rails, and caught at the end. Hangar.cs.")
def bay_open(c):
    r = rng(c["name"]); D = 5.2; run = [(0, 0), (.5, .18), (1.3, .70), (2.6, 1.0), (3.9, .72), (4.7, .20), (D, 0)]; hinge = join(plate(3.4, 2.6, .10, r, 1500, (8, .010)), beam(74, r, 9, .8))
    y = seq(7.4, (0, .8, clunk(r, 8, .0032, .014, .22, 1.1, low=1.2)), (.05, .85, rail(r, D, run, 1.1, 38, grit=.12)), (.05, .5, rail(r, D, [(t, v * .7) for t, v in run], .7, 47, grit=.06)), (.05, .22, whine(r, D, [(0, 1), (1.3, 15), (2.6, 19), (3.9, 14), (D, 1)], (1, 7, 11), (.6, 1, .3), (60, 620))),
        (.35, .22, creak(r, 1.8, [(0, 9), (.8, 26), (1.8, 12)], hinge, .0020)), (3.3, .14, creak(r, 1.4, [(0, 12), (.6, 30), (1.4, 10)], hinge, .0020)), (.2, .22, gas(r, 2.4, 1.9, 380, 1.3, on=.2, sweep=-.5)), (D - .04, 1.0, clunk(r, 13, .0052, .022, .34, 1.7, low=1.7)), (D + .12, .35, clunk(r, 4, .0026, .008, .16, low=.6)))
    return finish(y, "deep", -10)
@cue("bay_shut", "door", -18, win=.4, note="They come together behind a craft, and the pins go in: 5.2 s and a little more. Hangar.cs.")
def bay_shut(c):
    r = rng(c["name"]); D = 5.2; run = [(0, 0), (.6, .22), (1.4, .72), (2.6, 1.0), (3.9, .74), (4.8, .30), (D, .10)]
    y = seq(8.4, (0, .5, clunk(r, 6, .0032, .012, .2, low=.9)), (.02, .85, rail(r, D, run, 1.1, 38, grit=.12)), (.02, .20, whine(r, D, [(0, 1), (1.4, 15), (2.6, 18), (3.9, 14), (D, 2)], (1, 7, 11), (.6, 1, .3), (60, 620))), (D, 1.5, clunk(r, 16, .0044, .024, .42, 2.0, low=2.0, k=20)),
        *[(D + .30 + i * .30, .8, clunk(r, 8 + i, .0026, .012, .24, 1.0, low=1.2)) for i in range(3)], (D + .9, .3, gas(r, 1.5, 1.1, 520, 1.4, on=.05, sweep=.5)))
    return finish(y, "deep", -10)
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

# The great chair. Its sounds keep the times of src/Stations/Helm.cs: 3.4 s to come round, 4.6 s along the rail (played at 0.82 it is the 5.6 s of the way to the glass).
# They used to be as loud as the engines and the turn fell silent a second before the chair stood still; now the ship is quieter than the chair and the engines are louder than both.
CHAIR = [(35, -10), (60, -2), (100, 0), (220, -2), (450, -4), (900, -8), (1800, -12), (3200, -18), (6000, -28), (11000, -40), (17000, -52)]
def _ease(d, peak, least=0.): return [(d * q, least + peak * 16 * q * q * (1 - q) ** 2) for q in np.linspace(0, 1, 15)]
@cue("chair_sit", "chair", -27, win=.3, note="A heavy body lowers itself: frame takes the load, padding breathes out, a buckle.")
def chair_sit(c):
    r = rng(c["name"]); n = ns(.55); pad_ = paint(n, lambda t, f: (np.exp(-((t - .12) / .09) ** 2) + .4 * np.exp(-((t - .33) / .1) ** 2)) * (hump(f, 420, 1.3) + .35 * hump(f, 1700, 1.)), r, 1, 512)
    y = seq(1.7, (.03, 1., boom(r, 58, .22, .6, tau=.02)), (.02, .6, top(pad_)), (.05, .35, creak(r, .5, [(0, 30), (.2, 70), (.5, 26)], join(beam(205, r, 8, .12), plate(.8, .6, .012, r, 3000, (24, .02))), .001)), (.17, .4, clunk(r, 2.6, .0016, .008, .1, low=.6)), (.62, .3, clunk(r, .6, .0005, .002, .06, low=.1)), (.70, .22, clunk(r, .45, .0004, .0015, .05, low=.05)), (.92, .15, clunk(r, 1.2, .001, .004, .1, low=.3)))
    return finish(y, "glass", -15, CHAIR, tail=.8)
@cue("chair_turn", "chair", -28.5, win=.4, note="The chair comes round on a great bearing: 3.4 s, slow away and slow home.")
def chair_turn(c):
    r = rng(c["name"]); y = seq(3.9, (0, .4, clunk(r, 2.2, .0016, .006, .1, low=.6)), (.04, .8, rail(r, 3.34, _ease(3.34, .8), .33, 54, grit=.10)), (.04, .30, whine(r, 3.34, _ease(3.34, 26, 1.), (1, 7, 17), (.5, 1, .3), (120, 1700), .02)), (3.3, .25, clunk(r, 2.6, .0040, .012, .12, low=.8)))
    return finish(y, "glass", -14, CHAIR, tail=1.)
@cue("chair_lock", "chair", -25, win=.3, note="Two pins go home. You are part of the ship now.")
def chair_lock(c):
    r = rng(c["name"]); y = seq(1.6, (.0, .14, whine(r, .16, [(0, 10), (.1, 50), (.16, 30)])), (.13, .8, clunk(r, 3.6, .0008, .006, .16, low=1.)), (.255, 1., clunk(r, 4.4, .0008, .007, .2, low=1.3)), (.32, .3, clunk(r, 1., .0006, .002, .08, low=.1)), (.36, .10, gas(r, .4, .25, 900, 1.4)))
    return finish(y, "glass", -13.5, CHAIR, tail=1.3)
@cue("chair_glide", "chair", -27.5, win=.4, note="4.6 s along the rail to the front glass: weight, rollers, a slow stop.")
def chair_glide(c):
    r = rng(c["name"]); y = seq(4.7, (0, 1., rail(r, 4.6, _ease(4.6, 2.2), .75, 46, grit=.12)), (0, .22, whine(r, 4.6, _ease(4.6, 34, 1.), (1, 6, 19), (.6, 1, .25), (90, 1500), .018)), (0, .4, conv(cnoise(ns(4.5), [(20, -6), (40, 0), (90, -4), (300, -24)], r), pulse(.004)) * swell(ns(4.5) + ns(.004) - 1, 0, 1.4, 3.1, 4.5) * .35))
    return finish(y, "glass", -13, CHAIR, w=.4, tail=1.)
@cue("chair_arms", "chair", -29, win=.3, note="Controls swing in from both sides and settle.")
def chair_arms(c):
    r = rng(c["name"]); p = []
    for t0, s in ((0, 1.), (.17, 1.12)): p += [(t0, .4, whine(r, 1.25, [(0, 2), (.3, 38 * s), (.85, 36 * s), (1.25, 3)], (1, 9, 22), band=(230, 2600), rough=.02)), (t0, .16, rail(r, 1.25, [(0, 0), (.4, 1), (1.25, 0)], 9, 120, grit=.2)), (t0 + 1.27, .75, clunk(r, 1.5 / s, .0008, .003, .1, low=.4)), (t0 + 1.36, .28, clunk(r, .5, .0004, .0015, .05, low=.05))]
    return finish(seq(2.2, *p), "glass", -14, SMALL, .5, tail=.9)
@cue("chair_stop", "chair", -27, win=.3, note="Arrival at the glass: brake, coupling, a last settle.")
def chair_stop(c):
    r = rng(c["name"]); y = seq(1.9, (0, .2, gas(r, .5, .35, 800, 1.4)), (0, .3, rail(r, .35, [(0, .5), (.2, .25), (.35, 0)], .2, 50, grit=.1)), (.22, 1., clunk(r, 5, .0020, .010, .2, low=1.2)), (.38, .5, clunk(r, 2.4, .0008, .004, .12, low=.4)), (.72, .16, creak(r, .4, [(0, 20), (.4, 9)], beam(150, r, 8, .3), .0014)))
    return finish(y, "glass", -13, CHAIR, tail=1.3)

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

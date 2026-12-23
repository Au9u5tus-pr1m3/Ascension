"""Noah's body: steps, hands, cloth. A synthetic body with real mass on four kinds of floor."""
from audio_lib import *

def _thump(r, f, t60, g=1., tau=.007, dur=.5):
    """The structure under the floor taking the weight: a few low modes that sag in pitch as they load."""
    n = ns(dur); t = tt(n); y = np.zeros(n)
    for q, a, d in ((1, 1, 1), (1.43, .55, .8), (2.12, .33, .6), (3.05, .2, .45)):
        fq = f * q * r.uniform(.96, 1.04) * (1 + .22 * np.exp(-t / .028)); y += a * np.sin(TAU * np.cumsum(fq) / SR) * np.exp(-6.9 * t / (t60 * d))
    return g * conv(y, pulse(tau))[:n]
def _grit(r, lo, hi, t60, dur=.12):
    return paint(ns(dur), lambda t, f: 10 ** (-3 * t / (t60 * (lo * 2 / np.maximum(f, lo)) ** .4)) * highp(f, lo, 18) * lowp(f, hi, 18), r, 1, 256)
def _joint(r, dur=.2, top_=62, g=1.):
    """The leg's own actuator, only just there."""
    n = ns(dur); s = ramp(n, (0, 4), (dur * .3, top_), (dur * .55, top_ * .8), (dur, 6)); b = bank(r.uniform(600, 4200, 14), r.uniform(.01, .03, 14), r.standard_normal(14), .04)
    y = motor(n, s, r, (1, 9, 23), (.2, 1, .35), .04, 3, b); return g * top(hp(y, 420)) * np.sin(np.pi * np.arange(n) / n) ** .7

# No two plates of a deck are the same: each take has a plate of its own, so that a long walk is not one note struck three hundred times (it was, at 186 Hz).
@cue("step_metal", "step", -18.5, takes=12, win=.1, db=-9, note="Solid deck plate on a frame.")
def step_metal(c):
    r = rng(c["name"]); n = ns(.95); y = np.zeros(n); gap = r.uniform(.072, .104); at = r.uniform(.25, .75, 2); mic = r.uniform(.2, .8, 2); w, h, d = 1.35 * r.uniform(.78, 1.22), .78 * r.uniform(.8, 1.2), .011 * r.uniform(.84, 1.2)
    for k, (t0, g) in enumerate(((.004, 1.), (.004 + gap, r.uniform(.42, .62)))):
        p = plate(w, h, d, r, 7000, (20, .0125), at=np.clip(at + k * np.array([.12, .02]), .1, .9), mic=mic)
        f = contact(r, .0048 if k == 0 else .0034, .0007, .006 if k == 0 else .010, 16, .11)
        add(y, .46 * unit(ring(p, .75, f)) * .17, t0, g)
        add(y, _thump(r, r.uniform(51, 69), .26 if k == 0 else .16), t0, .27 * g)
        add(y, unit(_grit(r, 350, 1500, .035)) * .035 * np.exp(-tt(ns(.12)) / .012), t0, g)
        add(y, unit(_grit(r, 1900, 7500, .028)) * .018, t0 + r.uniform(0, .002), g)
    if r.random() < .6:     # the plate settles back on its frame
        tb, ab = bounces(gap + r.uniform(.03, .05), .021, .7, 3, r); m = beam(r.uniform(310, 420), r, 6, .1)
        add(y, conv(train(ns(.3), tb, ab), conv(pulse(.0011), bank(*m, .2)))[:ns(.4)], 0, .016)
    add(y, _joint(r, r.uniform(.16, .22), r.uniform(50, 70)), gap * .7, .006)
    y = inroom(weight(sat(y * 2.2, 1.1), 110, 2.5, .35), "tube", -12, tail=.45)
    return tone(y, [(30, -13), (55, -4), (95, 0), (200, -3), (450, -6), (1000, -9), (2000, -12), (4000, -17), (8000, -24), (15000, -36)], .75)

@cue("step_grate", "step", -19, takes=10, win=.1, db=-9, note="Grating over deep machinery: bars, rattle, a drop below.")
def step_grate(c):
    r = rng(c["name"]); n = ns(1.0); y = np.zeros(n); gap = r.uniform(.07, .1)
    own = r.uniform(.82, 1.2); frame = [beam(own * q * r.uniform(.94, 1.06), r, 7, r.uniform(.14, .26), .35) for q in (92, 137, 171, 218, 263, 317, 405)]
    bars = (np.sort(r.uniform(680, 3900, 46)), None, None); bars = (bars[0], .085 * (1200 / bars[0]) ** .5 * r.uniform(.6, 1.5, 46), r.standard_normal(46) * (900 / bars[0]) ** .55)
    IRb = bank(*bars, .3); IRf = bank(*join(*frame), .6)
    for k, (t0, g) in enumerate(((.004, 1.), (.004 + gap, r.uniform(.45, .65)))):
        f = contact(r, .004, .0006, .007, 18, .13)
        add(y, unit(conv(f, IRf)) * .075, t0, g); add(y, unit(hp(conv(f, IRb), 500)) * .062, t0 + .0008, g)
        add(y, _thump(r, r.uniform(66, 74), .2 if k == 0 else .13), t0, .2 * g)
        add(y, unit(_grit(r, 1500, 7000, .03)) * .009, t0, g)
    tb, ab = bounces(.012, r.uniform(.026, .04), .8, 11, r, .74); tb2, ab2 = bounces(gap + .01, r.uniform(.02, .035), .8, 9, r, .72)
    rat = train(n, np.concatenate([tb, tb2]), np.concatenate([ab, .8 * ab2])); q = bank(r.uniform(900, 3600, 18), r.uniform(.03, .07, 18), r.standard_normal(18), .12)
    y += unit(conv(rat, conv(pulse(.0005), q))[:n]) * .02
    add(y, _joint(r, .18, r.uniform(50, 70)), gap * .7, .005)
    y = inroom(weight(sat(y * 2.2, 1.1), 110, 2.4, .3), "deep", -12.5, seed=c["take"] % 3, tail=1.2)
    return tone(y, [(30, -16), (60, -6), (110, -1), (250, 0), (600, -3), (1200, -5), (2400, -9), (4500, -15), (8000, -22), (15000, -34)], .75)

@cue("step_glass", "step", -21, takes=8, win=.1, db=-9, note="Thick laminated glass over open space. Clean, exposed, a little frightening.")
def step_glass(c):
    r = rng(c["name"]); n = ns(.9); y = np.zeros(n); gap = r.uniform(.08, .112); at = r.uniform(.25, .75, 2); w, h = 2.3 * r.uniform(.82, 1.18), 1.5 * r.uniform(.82, 1.18)
    for k, (t0, g) in enumerate(((.004, 1.), (.004 + gap, r.uniform(.38, .55)))):
        p = plate(w, h, .052, r, 9000, (26, .013), c=5500, at=np.clip(at + k * .06, .1, .9))
        f = contact(r, .0032, .0005, .004 if k == 0 else .008, 12, .12)
        add(y, unit(ring(p, .5, f)) * .075, t0, g); add(y, _thump(r, r.uniform(74, 84), .17, tau=.006), t0, .2 * g)
        tick = bank(r.uniform(2100, 6800, 22), r.uniform(.008, .03, 22), r.standard_normal(22), .06); add(y, unit(conv(pulse(.00025), tick)) * .008, t0 + .0005, g)
        add(y, unit(_grit(r, 700, 3800, .02)) * .009, t0, g)
    add(y, _joint(r, .18, r.uniform(48, 62)), gap * .7, .005)
    y = inroom(weight(y * 1.6, 120, 2, .25), "glass", -14, seed=c["take"] % 3, tail=1.4)
    return tone(y, [(30, -18), (65, -6), (110, 0), (250, -4), (600, -7), (1300, -9), (2600, -12), (4500, -16), (8000, -23), (15000, -34)], .7)

@cue("step_soft", "step", -23, takes=8, win=.1, db=-6, note="Cabin floor and padding: weight without ring.")
def step_soft(c):
    r = rng(c["name"]); n = ns(.6); y = np.zeros(n); gap = r.uniform(.085, .12)
    for k, (t0, g) in enumerate(((.006, 1.), (.006 + gap, r.uniform(.45, .6)))):
        add(y, _thump(r, r.uniform(62, 72), .13, tau=.014), t0, .25 * g)
        press = paint(ns(.16), lambda t, f: np.exp(-((t - .022) / .024) ** 2) * hump(f, 420, 1.5) + .25 * np.exp(-((t - .05) / .035) ** 2) * hump(f, 1500, 1.1), r, 1, 512)
        add(y, unit(press) * .032, t0, g); add(y, unit(ring(plate(1.1, .8, .03, r, 900, (60, .06), c=3200), .2, pulse(.009))) * .03, t0, g)
    y = weight(y, 120, 2, .25); return inroom(lp(y, 5200, 1), "pad", -12)

def _fingers(r, lo, hi):
    """When the palm lands and when the fingers follow, and how hard each of them does."""
    k = r.integers(lo, hi); t = np.sort(r.uniform(.014, .085, k)); return [(.010, 1.)] + [(.010 + a, r.uniform(.12, .42)) for a in t]
@cue("palm_rubber", "detail", -26, takes=7, win=.1, db=-9, note="His palm closes round a rubber grip: a dull pat, the fingers after it, the rubber giving a little.")
def palm_rubber(c):
    from audio_mech import creak
    r = rng(c["name"]); n = ns(.40); y = np.zeros(n); own = r.uniform(.86, 1.18)
    for t0, g in _fingers(r, 2, 5): add(y, top(conv(contact(r, r.uniform(.0034, .0058), .0014, .006, 9, .13), bank(own * np.array([128, 226, 378, 640.]) * r.uniform(.94, 1.06, 4), np.array([.055, .040, .026, .016]), np.array([.62, .80, .62, .34]), .14))), t0, .8 * g)
    rub = paint(ns(.17), lambda t, f: np.exp(-((t - .05) / .032) ** 2) * hump(f, 720 * own, 1.0), r, 1, 512) * (1 + .5 * wander(ns(.17), 20, 90, r)); add(y, top(rub), r.uniform(.015, .04), r.uniform(.05, .13))
    z = creak(r, .11, [(0, r.uniform(30, 50)), (.05, r.uniform(70, 110)), (.11, 30)], (own * np.array([310., 520, 880]), np.array([.02, .015, .01]), np.array([1, .6, .3])), .0018, .3)[:ns(.11)]
    if r.random() < .6: add(y, top(z) * np.sin(np.pi * np.arange(len(z)) / len(z)), r.uniform(.05, .09), r.uniform(.02, .06))      # rubber gives
    return inroom(lp(y, 2400, 1), "tube", -15, tail=.25)
@cue("palm_steel", "detail", -26, takes=9, win=.1, db=-13, note="His palm lets go of a steel rim and takes a new hold: a soft tap, one finger after another, the rim ringing under his hand and stopped by it.")
def palm_steel(c):
    r = rng(c["name"]); n = ns(.40); y = np.zeros(n); own = r.uniform(.82, 1.22); m = own * np.array([172, 655, 1130, 1760, 2590, 3700.]) * r.uniform(.96, 1.04, 6)
    for t0, g in _fingers(r, 2, 5): add(y, top(conv(contact(r, r.uniform(.0014, .0027), .0006, .005, 9, .14), bank(m * r.uniform(.995, 1.005, 6), np.array([.050, .060, .048, .036, .026, .018]) * r.uniform(.7, 1.3), np.array([.42, .60, .55, .36, .20, .10]) * r.uniform(.5, 1.3, 6), .16))), t0, .8 * g)
    slip = paint(ns(.12), lambda t, f: np.exp(-((t - .03) / .02) ** 2) * hump(f, 1500 * own, .9), r, 1, 256); add(y, top(slip), r.uniform(.0, .02), r.uniform(.03, .08))
    return inroom(lp(y, 5200, 1), "tube", -14, tail=.25)

@cue("servo_hand", "detail", -17, takes=5, db=-12, note="Fingers and wrist: several tiny motors that start and stop at different moments.")
def servo_hand(c):
    r = rng(c["name"]); dur = r.uniform(.32, .62); n = ns(dur + .12); y = np.zeros(n)
    for k in range(r.integers(2, 5)):
        a = r.uniform(0, dur * .45); d = r.uniform(.12, dur - a) if dur - a > .14 else .12; m = ns(d); sp = r.uniform(38, 74)
        s = ramp(m, (0, 3), (d * .22, sp), (d * .7, sp * r.uniform(.75, 1.15)), (d, 2)); b = bank(np.sort(r.uniform(480, 5200, 20)), r.uniform(.008, .03, 20), r.standard_normal(20), .04)
        z = motor(m, s, r, (1, 11, 29), (.25, 1, .28), .05, 3, b); z = top(bp(z, 380, 5200)) * np.sin(np.pi * (np.arange(m) + .5) / m) ** .5; add(y, z, a, r.uniform(.35, 1))
        cl = bank(r.uniform(1300, 5200, 10), r.uniform(.006, .02, 10), r.standard_normal(10), .04); add(y, top(conv(pulse(.0004), cl)), a + d - .004, r.uniform(.15, .4))
    slide = paint(n, lambda t, f: hump(f, 2300, 1.2) * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 2, r, 1, 512) * (1 + .6 * wander(n, 8, 50, r)); y += .07 * unit(slide)
    return inroom(eq(y, [(200, -20), (500, -2), (1200, 0), (2600, -4), (5000, -8), (10000, -20)]), "lab", -13)

@cue("cloth", "detail", -25, takes=3, db=-8, note="Sleeve and suit moving.")
def cloth(c):
    r = rng(c["name"]); dur = r.uniform(.45, .7); n = ns(dur); k = r.uniform(.3, .55); a = np.exp(-((tt(n) - dur * k) / (dur * .2)) ** 2) + .55 * np.exp(-((tt(n) - dur * r.uniform(.65, .8)) / (dur * .12)) ** 2)
    fc = lambda t: 640 * 2 ** (1.3 * np.exp(-((t - dur * k) / (dur * .25)) ** 2)); y = paint(n, lambda t, f: hump(f, fc(t), 1.4) + .06 * hump(f, 4600, .9), r, 1, 512)
    crumple = lp(np.abs(dust(n, 260, r)), 90, 1); y = y * (.35 + crumple / (np.percentile(crumple, 97) + 1e-9)) * a
    return eq(inroom(y, "lab", -15), [(100, -30), (300, -3), (900, 0), (2200, -3), (4500, -7), (9000, -15), (16000, -30)])

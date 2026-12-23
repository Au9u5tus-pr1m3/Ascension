"""The lift to the crown, and the lids of the crawlers' ports. The lift's ride is one piece, cut to the very motion of the pad in Lift.cs, so nothing loops and nothing is joined."""
from audio_mech import *
from audio_doors import _lift, LIFT
RIDE, A, B = 5.7, .28, .36                     # seconds, and the parts of them it takes to gather and to lose speed: Lift.cs, Along()
def _speed(t): x = np.clip(np.asarray(t, float) / RIDE, 0, 1); return smooth(np.minimum(np.where(x < A, x / A, 1), np.where(x > 1 - B, (1 - x) / B, 1)))
def _ride(name, mull, purr, hush):
    """A motor that takes the weight, a pinion that walks up its rack, and the shaft that hums along. Loud only as far as it moves."""
    r = rng(name, 2); n = ns(RIDE); t = tt(n); v = _speed(t); k = np.linspace(0, RIDE, 58); y = _lift(r, RIDE, [(a, float(b)) for a, b in zip(k, _speed(k))], False, mull); y = y[:n] * v ** .35
    y = lp(y, 1500, 2) * .8 + .2 * y; ph = np.cumsum(v) / SR * 1.333 / .068; at = np.interp(np.arange(1, int(ph[-1])), ph, t); at = at + r.normal(0, .0012, len(at)); h = conv(contact(r, .006, .0022, .008, 8, .1), bank(*join(beam(118, r, 6, .10), plate(.5, .3, .02, r, 1500, (16, .02)))[:3], .3)); g = train(n, at, np.interp(at, t, v) ** .8 * r.uniform(.75, 1.1, len(at))); y = unit(y) + purr * unit(conv(g, h)[:n])
    air = tvf(cnoise(n, [(60, -6), (140, 0), (320, -6), (700, -20), (2000, -44)], r), lambda q, f: lowp(f, 180 + 260 * np.interp(q, t, v), 12) * np.interp(q, t, v)); y = y + hush * unit(air); return y * smooth(t / .12) * smooth((RIDE - t) / .30)
@cue("lift_up", "lift", -26, win=2., db=0, note="The whole ride up to the crown in one piece: it takes his weight, runs evenly, and lets go again. 5.7 s, the pad's own motion.")
def lift_up(c): return tone(inroom(_ride("lift_up", 1., .42, .5), "tube", -13, tail=.8), LIFT, .5)
@cue("lift_down", "lift", -26.5, win=2., db=0, note="The same way down, a shade lower.")
def lift_down(c): return tone(inroom(_ride("lift_down", .90, .38, .5), "tube", -13, tail=.8), LIFT, .5)
@cue("lift_rail", "lift", -26, win=.3, db=0, note="The rail comes up round him in three stages and locks.")
def lift_rail(c):
    r = rng(c["name"]); return finish(seq(1.3, (0, .55, clunk(r, .9, .0010, .003, .08, low=.3)), (.03, .34, whine(r, .95, [(0, 2), (.16, 40), (.72, 38), (.95, 5)], (1, 7, 18), (.6, 1, .22), (180, 1700), .018)), (.31, .22, clunk(r, .5, .0007, .002, .06, low=.1)), (.60, .24, clunk(r, .5, .0007, .002, .06, low=.1)), (.90, .8, clunk(r, 1.6, .0010, .004, .11, low=.5)), (.955, .22, clunk(r, .5, .0006, .002, .05, low=.1))), "tube", -13, tail=.6)
@cue("lift_rail_down", "lift", -27, win=.3, db=0, note="It sinks back and lies flush.")
def lift_rail_down(c):
    r = rng(c["name"]); return finish(seq(1.3, (0, .45, clunk(r, .7, .0008, .003, .07, low=.2)), (.03, .32, whine(r, .92, [(0, 3), (.2, 34), (.7, 30), (.92, 3)], (1, 7, 18), (.6, 1, .2), (160, 1500), .018)), (.34, .2, clunk(r, .5, .0007, .002, .06, low=.1)), (.62, .2, clunk(r, .5, .0007, .002, .06, low=.1)), (.91, .75, clunk(r, 2.6, .0026, .010, .10, low=.9))), "tube", -13, tail=.6)
@cue("lift_seat", "lift", -23.5, win=.35, db=0, note="The pad sits down on its locks: something heavy, set down with care.")
def lift_seat(c):
    r = rng(c["name"]); return finish(seq(1.1, (0, 1., clunk(r, 6, .0030, .016, .20, low=1.5)), (.11, .30, clunk(r, 1.5, .0009, .003, .09, low=.3)), (.18, .24, clunk(r, 1.2, .0008, .003, .08, low=.25)), (.22, .09, gas(r, .4, .28, 850, 1.4))), "tube", -12, w=.5, tail=.9)
@cue("lift_iris", "lift", -29, win=.4, db=0, note="Ten thin blades slide over one another, open or shut, in the crown's floor.")
def lift_iris(c):
    r = rng(c["name"]); n = ns(1.42); t = tt(n); e = smooth(t / .22) * smooth((1.38 - t) / .3); z = tvf(cnoise(n, [(300, -30), (900, -9), (2100, 0), (4300, -5), (8000, -20)], r), lambda q, f: hump(f, 1250 * 2 ** (1.0 * np.interp(q, t, e)), .85)); y = .5 * unit(z) * e * (1 + .35 * wander(n, 3, 14, r))
    p = conv(contact(r, .003, .0008, .004, 8, .1), bank(*plate(.45, .30, .003, r, 6500, (26, .010))[:3], .25)); k = np.sort(r.uniform(.14, 1.22, 20)); y = y + .55 * unit(conv(train(n, k, r.uniform(.2, 1, 20) * np.interp(k, t, e)), p)[:n]); y = pad(y, .25); add(y, top(clunk(r, 1.1, .0007, .003, .08, low=.3)), 1.33, 2.4); return finish(y, "tube", -13, tail=.7)
@cue("port_open", "crawler", -26, win=.25, db=0, more=1, note="The lid of a crawl port lets go of its seal and swings up on a small motor.")
def port_open(c):
    r = rng(c["name"]); return finish(seq(1.35, (0, .5, clunk(r, .8, .0012, .004, .07, low=.3)), (.02, .30, gas(r, .30, .20, 1100, 1.4, whoomp=.3)), (.07, .30, whine(r, 1.05, [(0, 1), (.28, 36), (.80, 33), (1.05, 3)], (1, 8, 19), (.6, 1, .2), (220, 1900), .02)), (1.12, .3, clunk(r, .7, .0014, .004, .06, low=.3))), "tube", -14, tail=.4)
@cue("port_shut", "crawler", -27, win=.25, db=0, more=1, note="And comes down on a soft edge.")
def port_shut(c):
    r = rng(c["name"]); return finish(seq(.7, (.01, 1., clunk(r, 1.9, .0030, .012, .09, low=.9)), (.085, .22, clunk(r, .5, .0007, .002, .05, low=.1))), "tube", -14, tail=.4)

"""
The survey table in the lab (third pass, 23 Dec 2026): brass, ground glass, felt, and a world that hangs over them in thick air.

Praj hated a sound that came round again while he surveyed. So nothing here does:
  - what goes on (the table awake, a ring under his hand, the days running, the scout) are loops of 67 to 97 seconds without a single event in them,
    started somewhere in the middle, and heard only while the thing moves (src/Stations/Survey/TableVoice.cs);
  - what happens once is made several times over, each time a little different, and the game never plays the same one twice running;
  - there is no blowing air in any of it. The wind he heard was a scan.
All of it lies well below a voice: -30 LUFS at his ear at most, the glass filling with life a little more.
"""
from audio_mech import *
from audio_play import *
from audio_controls import _ir, _glass
from audio_ui import _tick, _amber

BRASS = 3480.                                                                                                                                              # speed of sound in a thin brass bar, m/s
WARM = [(60, -20), (110, -8), (220, -1), (450, 0), (900, -1), (1700, -4), (3000, -9), (5500, -18), (11000, -33)]                                             # close and soft
FINE = [(110, -26), (250, -12), (500, -4), (1000, 0), (2000, -2), (3300, -7), (6000, -15), (11000, -27)]                                                     # finger-sized
DEEP = [(38, -8), (60, -1), (95, 0), (190, -2), (380, -7), (760, -14), (1500, -23), (3000, -34), (8000, -52)]                                                # heard through a hull
def _hoop(r, R, d, t60, lo=60, hi=4200, damp=.55, tilt=.5):
    """A round bar bent into a hoop of radius R: its modes come in pairs, and the higher ones are gone sooner."""
    k = np.arange(2, 120.); f = BRASS * d / 4 / (TAU * R * R) * k * (k * k - 1) / np.sqrt(k * k + 1); f = f[(f > lo) & (f < hi)]
    f = np.concatenate([f * (1 + .0035 * r.standard_normal(len(f))) for _ in range(2)]); return f, t60 * (f / 400) ** -damp * r.uniform(.7, 1.3, len(f)), r.standard_normal(len(f)) * (f / 400) ** -tilt
def _soft(r, modes, load=.006, hard=.003, dur=.8, spread=.005, k=7, g=.10):
    """Something set down on felt, or felt on something."""
    y = conv(contact(r, load, hard, spread, k, g), bank(*modes, dur))[:ns(dur)]; j = len(y) // 3; y[-j:] *= np.cos(np.linspace(0, np.pi / 2, j)) ** 2; return top(y)
def _pad(r, f=150, dur=.22): return top(paint(ns(dur), lambda t, h: np.minimum(t / .006, 1) * np.exp(-t / .034) * (hump(h, f, .9) + .22 * hump(h, f * 4.6, 1.1)), r, 1, 512))      # the felt itself
def _fade(y, a=.002, b=.05): i, j = ns(a), ns(b); y[..., :i] *= np.linspace(0, 1, i); y[..., -j:] *= np.cos(np.linspace(0, np.pi / 2, j)) ** 2; return y
def _round(y, over=11., win=.02):
    """Points that stick out of a sound are pressed back into it, softly: a felt edge instead of a needle. over: dB that a peak may stand above the loudest twenty milliseconds."""
    k = ns(win); e = np.sqrt(np.max(np.convolve(np.square(y), np.ones(k) / k, "same")) + 1e-18) * dbg(over); return e * np.tanh(y / e) if np.max(np.abs(y)) > e * .5 else y
def _hall(y, wet=-15, tail=1.2, pts=WARM, amt=.35, room="lab"): return _round(tone(inroom(_round(top(y)), room, wet, 1, tail=tail), pts, amt), 10)
def _bowl(n, r, notes, rough=.09, ring_=False):
    """Brass that is made to sing by a fingertip going round it: a few clear tones in pairs that beat slowly, each with the odd partials of a bar far above it, and the finger's skin. Never noise: noise that swells is wind."""
    t = tt(n); y = np.zeros(n)
    for f, a in notes:
        for q, b in ((1, 1.), (2.756, .16), (5.404, .035)):
            g = f * q; d = r.uniform(.22, .60)
            if g < 3200: p1, p2 = (float(snap(g - d, n)), float(snap(g + d, n))) if ring_ else (g - d, g + d); y += a * b * (1 + .30 * wander(n, .25, 1.7, r)) * (np.sin(TAU * p1 * t + r.uniform(0, 6)) + .55 * np.sin(TAU * p2 * t + r.uniform(0, 6)))
    return unit(y * (1 + rough * wander(n, 13, 36, r)))
def _pawl(n, r, rate, circ=False, v=None):
    """The ring's little wheels: soft clicks that keep no count."""
    at = np.cumsum(r.gamma(5., 1 / (5. * rate), int(rate * n / SR * 1.5))); at = at[at < n / SR - .05]; g = r.uniform(.25, 1, len(at)) ** 1.5 * (1 if v is None else np.interp(at, tt(n), v)); h = conv(contact(r, .0022, .0011, .002, 4, .1), bank(*beam(r.uniform(620, 760), r, 5, .035, .8), .12)); x = train(n, at, g, circ); return unit(cconv(x, h) if circ else conv(x, h)[:n])

# ------------------------------------------------------------------ what goes on for as long as something moves
@cue("table_hum", "table", -37, loop=True, note="The table awake: a low, warm pressure under the world, and glass that nearly sings. Nothing happens in it.")
def table_hum(c):
    r = rng(c["name"]); n = loopn(97); f = np.array([55, 73.4, 110, 146.8, 220, 293.7, 330]); a = np.array([.8, 1, .8, .55, .30, .14, .08])
    y = drone(n, (np.concatenate([f * .9982, f * 1.0021]), np.tile(6 * (55 / f) ** .4, 2), np.tile(a, 2)), r) * (1 + .16 * wander(n, .015, .09, r))
    y += .30 * unit(cnoise(n, [(40, -14), (75, -3), (130, 0), (230, -5), (420, -17), (900, -38), (3000, -70)], r) * (1 + .22 * wander(n, .02, .11, r)))
    for f0, g in ((587.3, .055), (880, .034)): y += g * drone(n, (f0 * np.array([1, 1.0014]), 5., np.array([1, .8])), r) * (.35 + .65 * np.clip(wander(n, .012, .05, r) + .3, 0, 1))
    return eq(weight(y, 110, 2.2, .5, True), [(20, -10), (45, 0), (700, 0), (1600, -8), (4000, -24)], True)
@cue("ring_sing", "table", -30, loop=True, note="The brass ring under his hand: a fingertip on the rim of a bowl a metre and a half across. Loudness and pitch follow the hand.")
def ring_sing(c):
    r = rng(c["name"]); n = loopn(67); y = _bowl(n, r, [(146.8, .55), (220, 1.), (293.7, .75), (440, .40), (659.3, .14)], .10, True) + .10 * _pawl(n, r, 6.5, True); return eq(y, [(80, -6), (160, 0), (700, 0), (1500, -4), (3000, -12), (7000, -30)], True)
@cue("globe_roll", "table", -32, loop=True, note="The world turned by hand: a ball of glass as heavy as he is, on a film of oil.")
def globe_roll(c):
    r = rng(c["name"]); n = loopn(73); f = np.array([82.4, 110, 146.8, 196, 246.9, 329.6, 440])
    y = unit(cconv(cnoise(n, [(50, -8), (95, 0), (200, -2), (420, -12), (1000, -32)], r) * (1 + .25 * wander(n, .3, 2.6, r)), bank(np.concatenate([f * .997, f * 1.004]), np.tile(.9 * (82 / f) ** .5, 2), np.tile([1, .9, .7, .5, .32, .2, .1], 2), 1.4, r.uniform(0, TAU, 14))))
    y += .08 * unit(drone(n, (np.array([220, 220.7, 293.7, 294.6]), 1.6, np.array([1, .8, .7, .6])), r)); return tone(y, [(50, -9), (90, 0), (180, -1), (360, -6), (720, -16), (1500, -30), (4000, -52)], .35, circ=True)
@cue("days_run", "table", -33, loop=True, note="The days running: the small wheels under the rim, and the arm that carries the little star. Heard when he lets time go.")
def days_run(c):
    r = rng(c["name"]); n = loopn(71); k = int(round(17.3 * n / SR)); at = (np.arange(k) + .20 * r.standard_normal(k)) * (n / SR / k); g = np.exp(.38 * r.standard_normal(k)) * (.75 + .25 * np.sin(TAU * np.arange(k) / 9.37))
    wheel = join(beam(1040, r, 6, .022, .5), beam(1530, r, 5, .018, .6), _hoop(r, .11, .006, .05, 300, 4200, .4, .5) + (.6,)); y = unit(cconv(train(n, at, g, True), conv(contact(r, .0016, .0008, .002, 4, .12), bank(*wheel, .12))))
    mesh = unit(harm(n, 97, [-6, -3, 0, -4, -7, -10, -13, -17], r, .35, .004, (.2, 2.4))); y += .34 * mesh + .30 * unit(cconv(cnoise(n, [(150, -8), (320, 0), (700, -5), (1600, -18), (5000, -44)], r), bank(*_hoop(r, .42, .012, .22, 150, 1600, .4, .8), .8)))
    y = tone(y * (1 + .18 * wander(n, .06, .5, r)), [(80, -12), (160, -3), (350, 0), (800, -1), (1600, -4), (2800, -11), (5500, -24), (11000, -42)], .5, circ=True); k = rms(y) * dbg(9.); return k * np.tanh(y / k)      # a purr, not a rattle
@cue("scout_hum", "table", -31, loop=True, note="The scout over the small ground: four rotors in brass rings, no bigger than a moth, never quite in step.")
def scout_hum(c):
    r = rng(c["name"]); n = loopn(71); y = np.zeros(n)
    for f0 in (172.0, 174.3, 177.9, 180.2):
        ph = TAU * float(snap(f0, n)) * tt(n) + TAU * f0 * .0035 * n / SR * .02 * wander(n, .08, .8, r)
        for k in range(1, 9): y += (.8 if k == 2 else 1.) * k ** -1.25 * np.exp(-f0 * k / 760) * (1 + .22 * wander(n, .15, 1.8, r)) * np.sin(k * ph + r.uniform(0, TAU))
    y = unit(y) + .20 * unit(cnoise(n, [(200, -18), (420, -4), (800, 0), (1500, -7), (3200, -24), (8000, -50)], r) * (1 + .30 * wander(n, 1.5, 9, r)))
    return tone(y * (1 + .12 * wander(n, .1, .9, r)), [(90, -18), (170, 0), (340, -1), (680, -7), (1300, -15), (2600, -28), (6000, -48)], .5, circ=True)

# ------------------------------------------------------------------ his hands on the table
@cue("table_take", "table", -27, takes=3, win=.2, db=-6, note="Both hands on the rim: palms, then a ring of brass as wide as the table takes a little of his weight.")
def table_take(c):
    r = rng(c["name"]); rim = _hoop(r, 1.24, .046, .42, 130, 1500, .30, .7); y = np.zeros(ns(1.4)); g = r.uniform(.07, .14)
    for t0, a in ((.01, 1.), (.01 + g, .75)): add(y, _soft(r, rim, .008, .0045, 1.1), t0, a); add(y, _pad(r, 150), t0, .75)
    add(y, clunk(r, .45, .0011, .003, .05, .25, low=.2), .01 + g + r.uniform(.12, .2), .16); return _hall(y, -15, .7)
@cue("table_leave", "table", -29, takes=3, win=.2, db=-8, note="And off again.")
def table_leave(c):
    r = rng(c["name"]); rim = _hoop(r, 1.24, .046, .30, 130, 1300, .30, .8); y = np.zeros(ns(1.0)); add(y, _soft(r, rim, .010, .006, .8), .01, .6); add(y, _pad(r, 120), .0, .6); add(y, _pad(r, 145), r.uniform(.07, .12), .4); return _hall(y, -15, .6)
@cue("table_wake", "table", -29, 2, win=.4, takes=2, db=-3, note="3.6 s. He has come near and the table wakes: a wheel takes up its slack, the stores fill, points of light run together into a world.")
def table_wake(c):
    r = rng(c["name"]); k = c["take"]; n = ns(4.6); y = np.zeros((2, n)); add(y, stereo(_soft(r, _hoop(r, 1.24, .046, .9, 80, 1200, .7, .9), .012, .006, 2.0)), .02, .55); add(y, stereo(clunk(r, .8, .0012, .004, .07, .4, low=.4)), .16, .22)
    add(y, pan(whine(r, 1.7, [(0, .6), (.5, 5.5), (1.2, 5.), (1.7, .5)], (1, 9, 22), (.5, 1, .25), (240, 1900), .03), -.2), .22, .16)
    q = np.array([587.3, 659.3, 880, 1174.7, 1318.5, 1760.])                                                                                               # each point of light is a grain of glass
    for t0 in np.sort(3.3 * r.beta(2.2, 1.7, 120)): f0 = q[min(5, int(r.integers(0, 3) + 3 * t0 / 3.3))] * (1 + .004 * r.standard_normal()); h = top(conv(pulse(.0009), bank(*_glass(r, f0, 3, r.uniform(.10, .35)), .5))); add(y, pan(h, r.uniform(-.8, .8)), .35 + t0 * .95, .020 + .050 * r.random() ** 2)
    low = ramp(n, (0, 0), (.5, .1), (3.1, 1), (3.5, .85), (4.6, 0)); y += .16 * low * np.stack([drone(n, (np.array([73.4, 110, 146.8, 220]) * s, 2.4, np.array([1, .8, .6, .35])), r) for s in (.999, 1.0015)])
    add(y, glass(("D4", "A4")[k - 1], 1.1, r, 1.2, 1.5, .20), 1.5); add(y, chime(("A4", "D5")[k - 1], r, .3, 1.6, .1), 3.42, .5); return tone(_fade(inroom(y.mean(0), "lab", -16, 2)[:, :n] * .5 + y, .002, .5), WARM, .3)
@cue("lens_take", "table", -29, takes=4, win=.15, db=-6, note="A lens out of its seat: a knurled edge, two small catches, the brass ring free in his fingers.")
def lens_take(c):
    r = rng(c["name"]); y = np.zeros(ns(.9)); add(y, _pad(r, 420, .09), 0, .20); t0 = r.uniform(.045, .075); add(y, clunk(r, r.uniform(.20, .27), .0007, .0016, .022, .12, low=.10, k=5), t0, .55); add(y, clunk(r, r.uniform(.24, .32), .0008, .0018, .026, .14, low=.12, k=5), t0 + r.uniform(.035, .06), .8)
    add(y, _soft(r, _hoop(r, .046, .0062, r.uniform(.16, .30), 700, 7000, .8, .9), .0030, .0014, .6), t0 + r.uniform(.07, .1), .34); return _hall(y, -15, .5, FINE, .45)
@cue("lens_back", "table", -30, takes=4, win=.15, db=-7, note="And home on its felt.")
def lens_back(c):
    r = rng(c["name"]); y = np.zeros(ns(.7)); add(y, clunk(r, r.uniform(.24, .30), .0008, .0020, .022, .12, low=.10, k=5), .004, .45); t0 = r.uniform(.05, .08); add(y, _soft(r, _hoop(r, .046, .0062, .07, 700, 5000, .8, 1.), .0045, .0024, .3), t0, .5); add(y, _pad(r, 210, .14), t0, .5); return _hall(y, -15, .45, FINE, .45)
def _piece(r, k=1.): return join(beam(r.uniform(430, 560) * k, r, 6, .10, .7), plate(.085, .05, .0035, r, 6000, (38, .012)) + (.5,), _hoop(r, .035, .005, .06, 600, 6000, .7, .9) + (.25,))
@cue("piece_take", "table", -29, takes=4, win=.15, db=-6, note="One of the four craft lifted out of its cradle: a small heavy thing, turned from metal, leaves its felt.")
def piece_take(c):
    r = rng(c["name"]); y = np.zeros(ns(.8)); P = _piece(r); add(y, _soft(r, P, .0040, .0018, .4), .006, .55); add(y, _pad(r, 190, .13), 0, .35); add(y, top(conv(contact(r, .0025, .0010, .012, 9, .30), bank(*P, .3))), r.uniform(.05, .08), .40); add(y, _pad(r, 330, .10), r.uniform(.06, .1), .14); return _hall(y, -15, .5, FINE, .4)
@cue("piece_back", "table", -29, takes=3, win=.15, db=-7, note="Back in its cradle.")
def piece_back(c):
    r = rng(c["name"]); y = np.zeros(ns(.8)); P = _piece(r, .94); add(y, _soft(r, P, .0055, .0028, .4), .004, .7); add(y, _pad(r, 160, .16), 0, .7); add(y, _soft(r, P, .0050, .0024, .3), r.uniform(.045, .07), .28); return _hall(y, -15, .5, FINE, .4)
@cue("piece_set", "table", -28, takes=4, win=.2, db=-5, note="She is set down on the world: three feet, one after another, and a very large glass ball that answers.")
def piece_set(c):
    r = rng(c["name"]); y = np.zeros(ns(1.7)); P = _piece(r); t0 = .004; ball = join(_glass(r, r.choice([293.7, 330, 440]) * r.uniform(.995, 1.005), 6, .70), _glass(r, 587.3 * r.uniform(.995, 1.005), 5, .45) + (.6,))
    for a in (1., .7, .5): add(y, _soft(r, P, .0020, .0009, .35), t0, .75 * a); add(y, _soft(r, ball, .0024, .0010, 1.2), t0, .42 * a); t0 += r.uniform(.016, .045)
    return _hall(y, -14, .8, WARM, .3)
@cue("card_open", "table", -31, takes=5, win=.15, db=-7, note="A card opens beside the globe: a thin plate slides out on felt and stops against it.")
def card_open(c):
    r = rng(c["name"]); d = r.uniform(.15, .21); n = ns(d + .02); t = tt(n); v = np.sin(np.pi * np.clip(t / d, 0, 1)) ** .7; leaf_ = plate(.19, .11, .0011, r, 5200, (26, .016)); y = np.zeros(ns(.8))
    s = paint(n, lambda q, f: np.interp(q, t, v) * (hump(f, 620 * 2 ** (.6 * np.clip(q / d, 0, 1)), 1.0) + .30 * hump(f, 1900, .8)), r, 1, 256); add(y, unit(s) * .5 + .35 * unit(conv(s, bank(*leaf_, .2))[:n]), .004, .34); add(y, _soft(r, leaf_, .0030, .0015, .35), d - .004, 1.2); add(y, _pad(r, 260, .11), d - .004, 1.0)
    add(y, top(bank(*_glass(r, r.choice([880, 987.8, 1174.7]), 3, .42), .5)) * np.clip(tt(ns(.5)) / .012, 0, 1), d + .008, .34); return _hall(y, -15, .5, FINE, .45)
@cue("card_shut", "table", -33, takes=4, win=.15, db=-8, note="The card slides back.")
def card_shut(c):
    r = rng(c["name"]); d = r.uniform(.12, .17); n = ns(d + .02); t = tt(n); v = np.sin(np.pi * np.clip(t / d, 0, 1)) ** .7; leaf_ = plate(.19, .11, .0011, r, 4200, (34, .018)); y = np.zeros(ns(.6)); s = paint(n, lambda q, f: np.interp(q, t, v) * (hump(f, 900 * 2 ** (-.7 * np.clip(q / d, 0, 1)), 1.0) + .22 * hump(f, 1900, .8)), r, 1, 256)
    add(y, unit(s) * .5 + .30 * unit(conv(s, bank(*leaf_, .2))[:n]), .004, .36); add(y, _soft(r, leaf_, .0045, .0024, .3), d, .7); add(y, _pad(r, 200, .12), d, 1.0); return _hall(y, -15, .45, FINE, .45)
@cue("store_sink", "table", -36, takes=4, win=.2, db=-8, note="Something is paid: the light in the glass tube sinks by a few drops.")
def store_sink(c):
    r = rng(c["name"]); y = np.zeros(ns(1.0)); k = int(r.integers(4, 7)); f = r.uniform(620, 720); t0 = .01; tube = _glass(r, 1180 * r.uniform(.97, 1.03), 4, .10)
    for i in range(k): m = ns(.13); q = tt(m); add(y, np.sin(TAU * f * (q + 1.5 * q * q)) * np.exp(-q * 44) * smooth(q / .004), t0, .9 * .84 ** i * r.uniform(.7, 1)); add(y, _soft(r, tube, .004, .002, .2), t0, .16 * .84 ** i); f *= r.uniform(.86, .94); t0 += r.uniform(.055, .10) * 1.12 ** i
    return _hall(y, -13, .5, WARM, .25)

# ------------------------------------------------------------------ the ring let go: it runs round the world and reads. Four lenses, four colours, 5.4 s each
def _run(c, r, notes, g=1.):
    """The brass ring itself: let go with a click, round once at an even pace, singing low, and brought to rest on felt."""
    n = ns(5.6); t = tt(n); v = smooth(t / .7) * smooth((5.15 - t) / .9); y = np.zeros(n); add(y, clunk(r, r.uniform(.28, .36), .0008, .0020, .03, .2, low=.15, k=5), .004, .36); y += .075 * g * _bowl(n, r, notes) * v + .014 * _pawl(n, r, 7., False, v); add(y, _soft(r, _hoop(r, .69, .0104, .30, 140, 1500, .4, .9), .008, .004, .45), 5.10, .12); add(y, _pad(r, 170, .14), 5.10, .08); return y, n, t, v
def _done(y): return tone(_fade(inroom(y, "lab", -14, 1, tail=.2)[:ns(5.9)], .001, .35), WARM, .2)
@cue("ring_air", "table", -30, takes=3, win=.4, db=-4, note="5.6 s. The pass for air: the ring sings, and three glass notes over it never quite settle.")
def ring_air(c):
    r = rng(c["name"]); k = c["take"] - 1; y, n, t, v = _run(c, r, (((146.8, .8), (220, 1.), (440, .3)), ((110, .7), (220, 1.), (329.6, .5)), ((146.8, .9), (196, .8), (293.7, .6)))[k], .8); ch = (("D4", "A4", "E5"), ("A3", "E4", "D5"), ("D4", "G4", "A4"))[k]
    for i, f in enumerate(ch): add(y, glass(f, 2.4 - .3 * i, r, 1.3, 1.6, .19 / (1 + .30 * i), 0, .45)[i % 2] * 1.4, .35 + i * r.uniform(.40, .65))
    return _done(y)
@cue("ring_heat", "table", -30, takes=3, win=.4, db=-4, note="5.6 s. The pass for heat: embers under it.")
def ring_heat(c):
    r = rng(c["name"]); k = c["take"] - 1; y, n, t, v = _run(c, r, (((110, 1.), (164.8, .8), (220, .5)), ((98, .8), (146.8, 1.), (220, .5)), ((110, .8), (146.8, 1.), (220, .4)))[k]); e = v * (.40 + .60 * np.clip(.5 + .8 * wander(n, .4, 1.6, r), 0, 1)); ir = conv(pulse(.0007), _ir(r, 300, 2100, 24, .010))
    y += .30 * _round(top(conv(dust(n, 13 * e + .02, r, spread=.8), ir)[:n]), 9, .01); y += .055 * unit(harm(n, hz(("D3", "A2", "D3")[k]), [0, -4, -7, -12, -17, -24], r, .5, .002, (.5, 3.5))) * v * (.6 + .4 * wander(n, .4, 1.6, r)); return _done(y)
@cue("ring_echo", "table", -30, takes=3, win=.4, db=-4, note="5.6 s. The pass for radio: a glass note sent down, and the ground's answers, later where it is deep.")
def ring_echo(c):
    r = rng(c["name"]); k = c["take"] - 1; y, n, t, v = _run(c, r, ((146.8, .7), (220, 1.), (293.7, .3)), .55); at = np.array([.55, 1.75, 2.95, 4.00]) + r.uniform(-.12, .12, 4); f0 = ((1174.7, 880, 1174.7, 1318.5), (880, 1174.7, 987.8, 880), (1318.5, 1174.7, 880, 1174.7))[k]; deep = r.permutation([.17, .30, .44, .62])
    for a, f, d in zip(at, f0, deep):
        h = chime(f, r, .4, .9)[0]; add(y, h, a, .85)
        for i, (g, lo) in enumerate(((.62, 1700), (.34, 1200), (.18, 850))): add(y, lp(h, lo, 2), a + d * (1 + i * r.uniform(.8, 1.05)), g)
        add(y, _soft(r, _glass(r, f / 4, 4, .5), .010, .005, .7), a + d, .12)
    return _done(y)
@cue("ring_night", "table", -30, takes=3, win=.4, db=-4, note="5.6 s. The pass over the night side: low bowed glass, and once or twice something a long way down that might be calling.")
def ring_night(c):
    r = rng(c["name"]); k = c["take"] - 1; y, n, t, v = _run(c, r, (((110, 1.), (164.8, .5)), ((98, .8), (146.8, 1.)), ((98, 1.), (146.8, .6)))[k], .6); a, b = (("A3", "E4"), ("D3", "A3"), ("G3", "D4"))[k]; add(y, glass(a, 3.0, r, 1.1, 1.7, .20, 0, .2)[0] * 1.4, .2); add(y, glass(b, 2.2, r, 1.2, 1.7, .12, 0, .2)[1] * 1.4, 1.0)
    for t0 in ((1.5, 3.3), (2.5,), (1.2, 2.9))[k]: f = r.uniform(180, 250); q = r.uniform(.55, .85); m = voice([(0, f, 0), (.12, f * r.uniform(1.02, 1.12), .6), (q * .6, f * r.uniform(.84, .96), .5), (q, f * .8, 0)], q, r, .08, .5, .8, 0., .2, .8)[0]; w = lp(conv(m, space("hall")), 1000, 1); add(y, w[:ns(2.2)] * np.linspace(1, 0, ns(2.2)), t0, .036 / (rms(w[:ns(1.)]) + 1e-9))
    return _done(y)

# ------------------------------------------------------------------ a craft on its way
def _engine(r, n, t, g, bend, y):
    """Her engine as the hull carries it: no air between, so nothing above a few hundred hertz, and the lab's tall panes sing along a little."""
    ph = np.cumsum(bend) / SR; fl = 1 + .20 * np.sin(TAU * 6.5 * t + 1) + .12 * np.sin(TAU * 10.7 * t) + .25 * wander(n, 3, 14, r); f0 = r.uniform(52, 58); hum = sum(q * np.sin(TAU * f0 * h * ph + r.uniform(0, 6)) * (1 + .3 * wander(n, .8, 6, r)) for h, q in ((1, 1), (2, .7), (3, .42), (4, .22), (6, .10)))
    body = cnoise(n, [(28, -8), (50, 0), (90, -1), (170, -5), (340, -12), (700, -22), (1500, -36), (5000, -70)], r); y += .27 * unit((.55 * unit(hum) + .9 * unit(body)) * fl * g); pane = np.array([131, 178, 233, 311, 402, 523, 640, 815]) * r.uniform(.98, 1.02)
    y += .085 * unit(conv(body * g ** 1.6, bank(pane, .7, 1 / np.arange(1, 9.) ** .7, 1.4))[:n]); return tone(_fade(inroom(weight(y, 90, 2.4, .5), "lab", -15, tail=.3)[:ns(7.6)], .004, .6), DEEP, .45)
WAY = ([0, .12, .28, .44, .56, .65, .74, .88, 1], [27, 29, 33, 46, 84, 170, 340, 800, 1700])                                                                 # how far off she is along her way: LanderPass, TableBits.cs
@cue("craft_drop", "table", -25, takes=3, win=.6, db=-3, note="7.4 s, cut to the craft that drops past the lab's windows. There is no air out there: what he hears is the rail letting go somewhere in the ship, and her engine in the glass.")
def craft_drop(c):
    r = rng(c["name"]); n = ns(7.4); t = tt(n); g = np.minimum(1, 30 / np.interp(t / 7.4, *WAY)) ** 1.15 * smooth(t / .45); y = np.zeros(n)
    for a, s, b in ((.0, 5.2, 1.5), (r.uniform(.16, .24), 5.8, 1.1)): add(y, top(lp(clunk(r, s, .003, .010, .20, 1.2, low=1.5), 480, 2)), a, b)
    return _engine(r, n, t, g, 2 ** np.interp(t, [0, 1.2, 3.8, 7.4], [.10, .06, -.09, -.12]), y)
@cue("craft_climb", "table", -26, takes=3, win=.6, db=-3, note="7 s, cut to the craft that comes home past the windows: nothing, a hum in the glass, near, and then her engine is cut.")
def craft_climb(c):
    r = rng(c["name"]); n = ns(7.4); t = tt(n); g = np.minimum(1, 30 / np.interp(1 - np.clip(t / 7.0, 0, 1), *WAY)) ** 1.15 * smooth((6.75 - t) / .45); return _engine(r, n, t, g, 2 ** np.interp(t, [0, 3.5, 5.6, 7.4], [.07, .05, -.05, -.16]), np.zeros(n))
@cue("craft_dock", "table", -26, takes=3, win=.3, db=-4, note="She is home: a long way off through the ship, a weight set down, two clamps, a breath let go.")
def craft_dock(c):
    r = rng(c["name"]); y = np.zeros(ns(3.4)); add(y, clunk(r, 9, .006, .020, .30, 1.4, low=1.7), .02, 1.); add(y, boom(r, 47, .7, 1.3, .2, .03), .02, .6); t0 = r.uniform(.55, .7); add(y, clunk(r, 4.8, .0022, .008, .16, .9, low=1.), t0, .5); add(y, clunk(r, 5.1, .0022, .008, .16, .9, low=1.), t0 + r.uniform(.16, .26), .45); y = lp(y, 520, 2)
    return tone(_fade(inroom(weight(y, 90, 2.4, .5), "deep", -6, tail=1.6)[:ns(4.2)], .003, .8), DEEP, .5)
@cue("globe_flare", "table", -38, takes=4, win=.2, db=-6, note="On the globe her light meets the air: a match struck in the next room.")
def globe_flare(c):
    r = rng(c["name"]); d = r.uniform(.8, 1.1); n = ns(d); t = tt(n); e = smooth(t / (d * .4)) * np.exp(-np.maximum(t - d * .42, 0) / (d * .17)); y = .55 * unit(paint(n, lambda q, f: np.interp(q, t, e) * (hump(f, 850, .9) + .25 * hump(f, 2100, .7)), r, 1, 512)) + .5 * unit(conv(dust(n, 60 * e ** 2 + .1, r, spread=1.), conv(pulse(.0004), _ir(r, 600, 2600, 18, .008)))[:n]); return _hall(_fade(y, .01, .15), -14, .4, FINE, .5)
@cue("globe_touch", "table", -34, takes=6, win=.1, db=-4, note="She is down: a tick, like the foot of a chess piece on glass.")
def globe_touch(c):
    r = rng(c["name"]); y = np.zeros(ns(1.1)); f = (880, 987.8, 1174.7, 880, 1318.5, 1174.7)[c["take"] - 1] * r.uniform(.995, 1.005); add(y, _soft(r, _piece(r, 1.5), .0016, .0007, .2), .003, .55); add(y, top(conv(pulse(.00045), bank(*_glass(r, f, 5, .32), .7))), .003, .8); add(y, _pad(r, 260, .08), .003, .28); return _hall(y, -13, .5, FINE, .3)
@cue("globe_leave", "table", -36, takes=5, win=.15, db=-5, note="And up again: the same glass, let go of.")
def globe_leave(c):
    r = rng(c["name"]); y = np.zeros(ns(1.3)); f = (880, 1174.7, 987.8, 1174.7, 880)[c["take"] - 1]
    for i, (q, a) in enumerate(((1, .5), (1.4983, .7))): h = top(bank(*_glass(r, f * q * r.uniform(.997, 1.003), 3, .6), .9)); add(y, h * smooth(tt(len(h)) / .018), .004 + i * r.uniform(.09, .13), a)
    return _hall(y, -12, .5, FINE, .3)

# ------------------------------------------------------------------ the small ground, the scout's light, the beetle
@cue("relief_rise", "table", -31, takes=3, win=.3, db=-5, note="1.6 s. The globe goes out and a piece of the ground itself stands up: glass sand running together from below.")
def relief_rise(c): return _relief(rng(c["name"]), 1.55, True)
@cue("relief_sink", "table", -33, takes=3, win=.3, db=-6, note="1.1 s. It runs down again.")
def relief_sink(c): return _relief(rng(c["name"]), 1.0, False)
def _relief(r, d, up):
    n = ns(d + .5); t = tt(n); e = smooth(t / (d * .55)) * smooth((d + .12 - t) / (d * .35)) if up else smooth(t / .06) * smooth((d + .1 - t) / (d * .85)); y = np.zeros(n); q = np.clip(t / d, 0, 1) if up else 1 - np.clip(t / d, 0, 1)
    for k in range(5): lo = 420 * 2 ** (.42 * k); y += conv(dust(n, 150 * e * np.exp(-((q - (k + .5) / 5) / .34) ** 2) * (e > .03) + 1e-6, r, spread=.9), conv(pulse(.0009), _ir(r, lo, lo * 2.2, 16, .010)))[:n]
    y = .62 * unit(y) + .5 * unit(cnoise(n, [(50, -8), (90, 0), (180, -3), (400, -16), (1000, -36)], r) * e); add(y, _soft(r, _glass(r, 220 if up else 165, 5, .7), .010, .005, .45), d - .03, 1.4 if up else .9); add(y, _pad(r, 120, .2), d - .03, 1.2); return _hall(_fade(y, .006, .25), -14, .6, WARM, .45)
@cue("scout_tick", "table", -33, takes=8, win=.05, db=-8, note="The light is near something: one small drop of glass. Pitch and pace tell how near.")
def scout_tick(c):
    r = rng(c["name"]); y = np.zeros(ns(.35)); f = 930 * r.uniform(.94, 1.06); add(y, top(conv(pulse(.0004), bank(*_glass(r, f, 4, r.uniform(.05, .09)), .25))), .002, .8); add(y, _tick(r, 700, 1900, .0030, .0010, .3, f), .002, .20); return _hall(y, -15, .25, FINE, .3)
@cue("find_light", "table", -28, takes=4, win=.2, db=-6, note="The light has found something worth having: two warm glasses, a fifth apart or a fourth.")
def find_light(c):
    r = rng(c["name"]); a, b = (("D5", "A5"), ("A4", "E5"), ("E5", "A5"), ("A4", "D5"))[c["take"] - 1]; y = np.zeros(ns(1.6)); add(y, chime(a, r, .5, 1.1).mean(0), .004, .8); add(y, chime(b, r, .5, 1.4).mean(0), r.uniform(.085, .115), .9); add(y, _amber(hz(a) / 2, .9, r, .012, .5), .01, .22); return _hall(y, -14, .6, WARM, .25)
@cue("danger_seen", "table", -28, takes=4, win=.2, db=-6, note="Or something to keep away from: two felted bars that do not agree.")
def danger_seen(c):
    r = rng(c["name"]); f = hz(("D3", "E3", "C3", "D3")[c["take"] - 1]); y = np.zeros(ns(1.5))
    for t0, q, a in ((.004, 1, 1.), (.150 + r.uniform(0, .03), 1.0595, .85)): add(y, _soft(r, beam(f * q * 2, r, 5, .55, 1.1, .002), .006, .0030, 1.1), t0, .8 * a); add(y, _amber(f * q, .8, r, .010, .42, .8), t0, .32 * a); add(y, _pad(r, 140, .15), t0, .30 * a)
    return _hall(y, -14, .6, WARM, .3)
@cue("beetle_step", "table", -33, takes=10, win=.05, db=-9, note="The crew's crawler, the size of a beetle: a few feet at a time on sand.")
def beetle_step(c):
    r = rng(c["name"]); y = np.zeros(ns(.22)); t0 = .002
    for _ in range(r.integers(2, 4)): add(y, top(conv(contact(r, .0010, .0005, .0016, 5, .25), _ir(r, 650, 3000, 16, .007))), t0, r.uniform(.4, 1.)); t0 += r.uniform(.014, .034)
    return _hall(y, -16, .2, FINE, .45)

@cue("thin_ice", "table", -33, takes=6, win=.1, db=-6, note="The ice under it: a crack no longer than a finger.")
def thin_ice(c):
    r = rng(c["name"]); y = np.zeros(ns(.5)); t0 = .003; m = _glass(r, r.uniform(520, 760), 6, .16)
    for i in range(r.integers(2, 6)): add(y, top(conv(pulse(r.uniform(.0003, .0008)), bank(m[0] * r.uniform(.9, 1.15), m[1], m[2], .35))), t0, r.uniform(.25, 1.) * .85 ** i); t0 += r.uniform(.006, .060)
    return _hall(y, -14, .4, FINE, .35)
@cue("beetle_hurt", "table", -30, takes=4, win=.15, db=-5, note="Something has it: a crunch of small metal in sand.")
def beetle_hurt(c):
    r = rng(c["name"]); n = ns(.5); t = tt(n); e = np.exp(-((t - .05) / .05) ** 2) + .7 * np.exp(-((t - r.uniform(.17, .24)) / .06) ** 2); y = _round(top(conv(dust(n, 520 * e + .01, r, spread=.9), conv(pulse(.0006), _ir(r, 320, 2600, 26, .012)))[:n]), 8, .02); add(y, clunk(r, .8, .0012, .004, .07, .4, low=.4), .03, .5); add(y, clunk(r, .6, .0012, .003, .05, .3, low=.3), r.uniform(.16, .22), .32); return _hall(y, -14, .4, WARM, .45)
@cue("ground_shake", "table", -32, loop=True, note="A quake, the size of a table: glass sand and small stones that will not lie still. As loud as it shakes.")
def ground_shake(c):
    r = rng(c["name"]); n = loopn(67); w = 1 + .45 * wander(n, .8, 7, r); y = .8 * unit(cnoise(n, [(34, -8), (58, 0), (110, -3), (210, -12), (480, -28), (1500, -50)], r) * w)
    y += .5 * unit(cconv(dust(n, 210, r, True, .7), conv(pulse(.0009), _ir(r, 360, 2300, 26, .009))) * w) + .3 * unit(cconv(dust(n, 24, r, True, .8), conv(pulse(.0018), _ir(r, 180, 900, 16, .02))) * w); y = tone(y, [(50, -6), (90, 0), (200, -2), (450, -4), (1000, -7), (2000, -13), (4000, -26), (9000, -44)], .4, circ=True); k = rms(y) * dbg(9.); return k * np.tanh(y / k)
@cue("passage", "table", -30, 2, takes=3, win=1., db=-4, note="7.5 s. The ship goes to another world: a long push, a long nothing, a long hand held against it. Felt through the floor.")
def passage(c):
    r = rng(c["name"]); n = ns(8.2); t = tt(n); a = smooth(t / 1.3) * smooth((3.3 - t) / 1.7); b = smooth((t - 4.4) / 1.4) * smooth((7.6 - t) / 1.5); g = a + .8 * b; f0 = r.uniform(43, 48); ph = np.cumsum(2 ** np.interp(t, [0, 2.4, 4.2, 6, 8.2], [-.05, .12, .14, .04, -.10])) / SR
    y = np.stack([.55 * unit(sum(q * np.sin(TAU * f0 * h * ph + r.uniform(0, 6)) * (1 + .3 * wander(n, .5, 5, r)) for h, q in ((1, 1), (2, .75), (3, .42), (4, .25), (6, .12), (8, .06)))) + .85 * unit(cnoise(n, [(26, -10), (48, 0), (90, -1), (180, -6), (380, -14), (800, -26), (2000, -46)], r)) * (1 + .22 * wander(n, 1, 9, r)) for _ in range(2)]) * g
    y += .10 * np.stack([unit(conv(cnoise(n, [(100, -6), (300, 0), (900, -14), (3000, -40)], r) * g ** 1.5, bank(np.array([146.8, 220, 293.7, 440]) * r.uniform(.997, 1.003), 1.6, [1, .8, .5, .25], 2.4))[:n]) for _ in range(2)]); return tone(_fade(weight(y, 90, 2.3, .45), .01, .8), DEEP, .4)

# ------------------------------------------------------------------ one of the five places fills
JAR = {1: ("D5", "A4"), 2: ("A5", "E5"), 3: ("E4", "A4"), 4: ("D4", "A3"), 5: ("A4", "D4")}         # water, light, heat, depth, dark: open fifths and fourths over D, so that five of them make one chord
def _beat(r, y, t0, g=1.):
    """Something small has a pulse."""
    for a, q in ((0, 1.), (.21, .55)): add(y, _soft(r, (np.array([68, 98, 141, 205.]), np.array([.16, .13, .10, .07]), np.array([1, .8, .4, .2])), .020, .010, .4), t0 + a, .42 * g * q)
@cue("jar_fill", "table", -26, takes=5, win=.4, db=-2, note="4.6 s, once for each of the five: water, light, heat, depth, dark. The glass fills from below, something in it has a pulse, and it finds its note.")
def jar_fill(c):
    r = rng(c["name"]); k = c["take"]; n = ns(4.8); t = tt(n); y = np.zeros(n); fill = smooth(t / 2.1); e = smooth(t / .25) * smooth((2.35 - t) / .8); hi, lo = JAR[k]
    air = 343 / (4 * (.150 - .105 * fill)); through = lambda x: tvf(x, lambda q, f: .16 + hump(f, np.interp(q, t, air), .40), 1024)      # drops heard through the column of air over them, which gets shorter. No breath in it
    wall = top(bank(*_glass(r, 1250, 5, .5), .7)); add(y, conv(contact(r, .010, .005, .006, 6, .1), wall)[:ns(.7)], .02, .16)
    if k == 1: y += .66 * _round(top(through(bubbles(n, 34 * e + .02, r, 480, 1900, False, .16))), 8, .03); add(y, top(bubbles(ns(1.2), 9, r, 700, 1500, False, .2)) * np.linspace(1, 0, ns(1.2)), 2.5, .10)
    if k == 2:
        for a in np.sort(2.3 * r.beta(1.6, 1.2, 44)): f = r.choice([880, 1318.5, 1760, 2349.3]) * (1 + .003 * r.standard_normal()); h = top(conv(pulse(.0008), bank(*_glass(r, f, 2, r.uniform(.15, .5)), .6))); add(y, h, a, .07 + .11 * r.random() ** 2)
    if k == 3: y += .36 * top(conv(dust(n, 16 * e + .02, r, spread=.9), conv(pulse(.0010), _ir(r, 240, 1300, 20, .012)))[:n]); y += .13 * unit(harm(n, hz("A2"), [0, -4, -9, -15, -22], r, .4, .002, (.4, 3))) * smooth(t / 1.6) * smooth((4.2 - t) / 1.8)
    if k == 4: y += .62 * top(bubbles(n, 6.5 * e + .01, r, 190, 520, False, .20, .2)) + .22 * _round(top(through(bubbles(n, 12 * e + .01, r, 520, 1500, False, .18))), 8, .03); y += .16 * unit(drone(n, (np.array([73.4, 110, 146.8]), 1.6, np.array([1, .7, .5])), r)) * smooth(t / 1.4) * smooth((4.3 - t) / 1.6)
    if k == 5:
        for i, a in enumerate((.35, 1.0, 1.62)): add(y, _soft(r, _glass(r, hz(("A3", "D4", "E4")[i]), 5, 1.6), .005, .0022, 1.9), a, .34 + .04 * i)
    _beat(r, y, 1.95, .8); _beat(r, y, 2.95, .6); _beat(r, y, 3.92, .35)
    v = voice([(0, hz(hi) * .97, 0), (.10, hz(hi), .55), (.80, hz(hi), .60), (1.35, hz(lo) if k in (3, 5) else hz(hi) * (1.1225 if k == 2 else 1.), .38), (1.9, hz(hi), 0)], 1.9, r, .12, .5, 1.6 if k in (1, 2) else 1.2, 0., .18, .75)[0]; add(y, v, 2.02, .060)
    add(y, glass(hi, 1.0, r, .5, 1.7, .22, 0, .2)[0] * 1.4, 1.75); add(y, glass(lo, 1.0, r, .7, 1.8, .17, 0, .2)[1] * 1.4, 1.95); add(y, chime(hi, r, .35, 1.9)[0], 2.0, .42); return tone(_fade(inroom(y, "lab", -14, tail=.4)[:ns(5.1)], .003, .9), WARM, .2)
@cue("jar_note", "table", -33, takes=5, win=.4, db=-5, note="When a place fills, those that live already answer, each with its own note.")
def jar_note(c):
    r = rng(c["name"]); hi, lo = JAR[c["take"]]; y = np.zeros(ns(3.2)); add(y, glass(hi, .5, r, .45, 1.8, .30, 0, .2)[0] * 1.4, 0); add(y, glass(lo, .4, r, .55, 1.6, .16, 0, .2)[1] * 1.4, .1); _beat(r, y, .35, .22); return _hall(_fade(y, .004, .8), -13, .4, WARM, .2)

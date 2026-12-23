"""The Grove. The four notes here, D E A F-sharp, are the tune the whole score has been trying to reach."""
from audio_mech import *
from audio_play import *

@cue("grove_open", "grove", -16.5, 2, win=1., note="15 s. A narrow path becomes a hollow thirty metres wide: seals, a wall of air, and then the size of it.", q=.6)
def grove_open(c):
    r = rng(c["name"]); D = Desk(16.); n = ns(16.); t = tt(n)
    for t0, s, p in ((.02, 5., -.5), (.42, 5.4, .5), (.80, 6.5, 0)): D.put(pan(clunk(r, s, .0011, .008, .24, low=1.1), p), t0, .34, .0, .35)
    D.put(stereo(creak(r, 2.4, [(0, 9), (1.2, 26), (2.4, 13)], join(shell(5, .05, r, 12, 1000, (1.6, .010)), plate(6, 4, .06, r, 1300, (2, .012))), .003)), .9, .22, 0, .5); D.put(stereo(rail(r, 4.2, [(0, 0), (1.4, .8), (3.2, .9), (4.2, 0)], 1.2, 36, grit=.12)), .9, .30, 0, .3); D.put(stereo(boom(r, 31, 1.8, 2.8, .3, .04)), 5.05, .5, 0, .6)
    inr = paint(n, lambda q, f: (hump(f, 160 * 2 ** (2.2 * smooth((q - 1.) / 3.)), 1.3) + .22 * hump(f, 1900, 1.1)) * smooth((q - .9) / 1.6) * np.exp(-np.maximum(q - 2.8, 0) / 1.9), r, 2, 1024) * (1 + .3 * wander(n, .6, 7, r, 2)); D.put(inr / np.abs(inr).max(), 0, .42, 0, .6)
    for f, a, g in (("D1", 2.2, .0), ("D2", 2.4, .34), ("A2", 2.9, .30), ("D3", 3.5, .26), ("A3", 4.2, .22), ("E4", 5.0, .17), ("A4", 5.8, .12)): 
        if g: D.put(strings(f, 6.5, r, .72, 2.2, 4.5, 6, body="cello" if hz(f) < 200 else "viola", mute=.9), a, g, .7, .5)
    D.put(sub("D1", 7.5, r, 2.4, 4.), 2., .42, 0); D.put(horn("D2", 5., r, .55, 1.8, 3.6, 4), 3.2, .20, .7, .5); D.put(pad_air(["A3", "D4", "E4", "A4", "E5"], 7., r, 2.8, 5., .8), 3., .26, .5, .8); y = D.mix(hall=.7, far=.75); y = glue(y, amt=.12); y = tone(y, [(28, -5), (40, 0), (65, 0), (130, -1), (260, -3), (520, -6), (1050, -10), (2100, -16), (4000, -24), (8000, -35), (15000, -48)], .4); y[:, -ns(3.):] *= np.linspace(1, 0, ns(3.)) ** 1.3; return y

def _small_voice(notes, dur, r, breath=.22):
    """Whatever it is, it is no bigger than a hand: a throat of glass and air."""
    v = pad(voice(notes, dur, r, breath, .55, 1.75, 0., .16, .7), 1.4); g = np.zeros_like(v)      # room for the glass to finish
    for a, b in zip(notes, notes[1:] + [(dur, notes[-1][1], 0)]):
        if a[2] <= 0: continue
        d = max(.12, b[0] - a[0]); add(g, glass(a[1], d, r, .06, .9, a[2] * .55, 0, .4), a[0]); add(g, glass(hz(a[1]) * 2, d * .7, r, .05, .6, a[2] * .10, 0, .3), a[0])
    return .62 * v + g
@cue("life_first", "grove", -19, 2, win=1., note="9.5 s. The first living thing: a rustle, a pulse, four notes from something very small, and the room answers in warmth.", q=.6)
def life_first(c):
    r = rng(c["name"]); D = Desk(10.6); D.put(pan(_leaf(r, .9), -.2), .02, .16, .4); D.put(pan(_leaf(r, .5), .3), 1.02, .08, .4)
    for t0, g in ((.35, .8), (.58, .4), (1.75, .9), (1.98, .45), (3.25, 1.), (3.50, .5), (4.9, .8), (5.15, .4), (6.7, .55), (6.95, .28)): D.put(stereo(boom(r, 73.4, .28, .8, .12, .04)), t0, .30 * g, .3)
    D.put(pad_air(["D4", "A4", "D5"], 2.6, r, 1.2, 2.5, .5), .4, .11, .7, .2)
    D.put(_small_voice([(0, "D5", 0), (.10, "D5", .55), (.62, "E5", .62), (1.12, "A5", .95), (2.05, "F#5", .80), (3.15, "F#5", 0)], 3.4, r), 1.55, .56, .55, .25); D.put(_small_voice([(0, "D5", 0), (.08, "D5", .42), (.52, "E5", .48), (.98, "B5", .72), (1.75, "A5", .62), (3.0, "A5", 0)], 3.2, r, .26), 5.15, .47, .7, .4)
    for f, a, g, b in (("D2", 3.0, .11, "cello"), ("A2", 3.1, .11, "cello"), ("F#3", 3.3, .13, "viola"), ("D4", 3.6, .10, "viola"), ("A3", 3.45, .12, "viola")): D.put(strings(f, 2.4, r, .58, 1.1, 3.4, 5, body=b, mute=1.1), a, g, .8, .2)
    D.put(strings("G2", 1.6, r, .45, .9, 2.4, 4), 5.5, .07, .8, .2); D.put(strings("B3", 1.5, r, .45, .9, 2.4, 4, body="viola"), 5.6, .07, .8, .2); D.put(sub("D1", 3.6, r, 1.2, 3.4), 3.0, .065, 0)
    for f, a, g in (("A5", 3.62, .30), ("D6", 3.95, .20), ("F#5", 4.45, .24), ("E6", 7.1, .14), ("A5", 7.5, .18), ("D6", 8.05, .15)): D.put(chime(f, r, .5, 3.6, r.uniform(-.7, .7)), a, g, .9, .6)
    y = D.mix(hall=.62, far=.35); y = tone(y, [(40, -12), (73, -3), (150, 0), (300, 0), (600, 0), (1200, -4), (2400, -11), (4800, -20), (9000, -30), (16000, -44)], .3); y[:, -ns(1.6):] *= np.linspace(1, 0, ns(1.6)) ** 1.3; return y

def _leaf(r, d, dens=1.):
    """Leaves are hundreds of small dry plates sliding over each other."""
    n = ns(d); t = tt(n); e = np.exp(-((t - d * .32) / (d * .17)) ** 2) + .6 * np.exp(-((t - d * .66) / (d * .14)) ** 2); y = np.zeros(n)
    for _ in range(4): f = np.exp(r.uniform(np.log(900), np.log(6500), 14)); y += conv(dust(n, 420 * dens * e ** 1.4 + .5, r, spread=.9), conv(pulse(r.uniform(.0003, .0008)), bank(f, r.uniform(.003, .012, 14), r.standard_normal(14), .04)))[:n]
    s = paint(n, lambda q, f: np.interp(q, t, e) ** 1.2 * (hump(f, 2300, 1.2) + .4 * hump(f, 900, .8)), r, 1, 512) * (1 + .5 * wander(n, 9, 45, r)); return top(.6 * unit(y) + .5 * unit(s))
@cue("leaf", "grove", -26, takes=3, win=.2, db=-4, note="A leaf brushed in passing.")
def leaf(c): r = rng(c["name"]); return tone(inroom(_leaf(r, r.uniform(.7, 1.3)), "hall", -19, tail=.6), [(200, -22), (450, -10), (900, -3), (1800, 0), (3200, -1), (6000, -6), (11000, -14), (17000, -27)], .5)
def _water(c, rate, lo, hi, flow, room, wet, drip):
    r = rng(c["name"]); n = loopn(68 if c["name"] == "water_1" else 75); t = tt(n); sw = 1 + .35 * wander(n, .15, 1.6, r); y = .9 * unit(bubbles(n, rate, r, lo, hi, True, .14)) * sw + .55 * unit(bubbles(n, rate * .22, r, lo * .5, lo * 1.5, True, .10)); y += flow * unit(cnoise(n, [(150, -18), (420, -4), (900, 0), (1900, -4), (3800, -10), (8000, -21)], r) * (1 + .35 * wander(n, 2, 14, r)) * sw)
    for a in r.uniform(0, n / SR, drip):
        m = ns(.12); q = tt(m); f = r.uniform(620, 1500); addc(y, np.sin(TAU * f * (q + 3.2 * q * q)) * np.exp(-q * 48) * np.minimum(q * 1200, 1), a, r.uniform(1.2, 3.2)); addc(y, top(conv(pulse(.0003), bank(r.uniform(1800, 5200, 8), .006, r.standard_normal(8), .02))), a - .004, .5)
    return tone(inroomc(y, room, wet, 1), [(90, -20), (200, -8), (420, -2), (850, 0), (1700, -2), (3200, -7), (6000, -14), (11000, -24), (17000, -38)], .5, circ=True)
@cue("water_1", "grove", -28, loop=True, note="Loop. A thread of water over stone.")
def water_1(c): return _water(c, 95, 480, 3000, .16, "hall", -12, 48)
@cue("water_2", "grove", -27, loop=True, note="Loop. A fuller run, lower and rounder.")
def water_2(c): return _water(c, 190, 260, 1900, .34, "hall", -13, 21)

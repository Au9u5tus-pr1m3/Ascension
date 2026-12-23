"""Underscore, only where the story has no track of its own. One tune runs through all of it: four notes that reach,
D E A F, then reach further, D E B-flat A. It stays minor all the way out and back, and turns major when something lives."""
from audio_mech import *
from audio_play import *
from audio_play import _seat
from audio_grove import _small_voice

WARM = [(32, -13), (55, -4), (100, 0), (220, 0), (450, -3), (900, -8), (1800, -15), (3600, -25), (8000, -39), (15000, -53)]
WIDE = [(27, -7), (38, -1), (58, 0), (110, -1), (220, -3), (450, -6), (900, -11), (1800, -18), (3600, -27), (8000, -41), (15000, -56)]
def _low(f): return "cello" if hz(f) < 190 else "viola"
def _chord(D, notes, at, d, r, dyn, g, att=2.6, rel=3.2, players=5, mute=1., hall=.75, far=.2, spread=.75, tilt=.12):
    for i, f in enumerate(notes): D.put(strings(f, d, r, dyn, att * r.uniform(.85, 1.2), rel, players, body=_low(f), mute=mute, spread=spread), at + r.uniform(0, .15), g / (1 + tilt * i), hall, far)
def _stars(D, r, t0, t1, count, pool, g, t60=4.5, far=1.1):
    for a in np.sort(r.uniform(t0, t1, count)): D.put(chime(pool[r.integers(len(pool))], r, r.uniform(.25, .6), t60, r.uniform(-.85, .85)), a, g * r.uniform(.5, 1), .7, far)

@cue("mus_waking", "music", -23, 2, db=-6, note="90 s, plays once. Waking and the first look round. Felt piano, muted low strings, glass.", q=.6)
def mus_waking(c):
    r = rng(c["name"]); D = Desk(92.); D.put(pad_air(["D3", "A3", "D4"], 26, r, 7, 8, .7), 0, .13, .7, .5); D.put(sub("D1", 9, r, 4, 6), 1.5, .10, 0); D.put(glass("A5", 7, r, 3.5, 5, .22, -.4), 1.0, .24, .8, .7)
    def say(seq, vel, g=1., p=0.):
        for a, f, v in seq: D.put(felt(f, r, vel * v, 8., p + r.uniform(-.12, .12)), a + r.uniform(-.03, .03), g * 1.9, .55, .25)
    say([(5.0, "D4", .8), (6.7, "E4", .75), (8.3, "A4", 1.), (10.9, "F4", .85), (10.95, "D3", .5)], .46); say([(16.6, "D4", .8), (18.1, "E4", .8), (19.6, "Bb4", 1.05), (22.3, "A4", .85), (22.35, "D3", .5)], .48)
    prog = [(12.5, 8.5, ["D2", "A2", "D3"], .34), (21., 8., ["Bb1", "F2", "D3"], .38), (29., 8., ["G2", "D3", "Bb3"], .40), (37., 8., ["A1", "E2", "D3", "A3"], .42), (45., 7.5, ["D2", "A2", "F3", "E4"], .52), (52.5, 7.5, ["F2", "C3", "A3", "G4"], .58), (60., 7.5, ["C2", "G2", "E3", "D4"], .60), (67.5, 7., ["Bb1", "F2", "D3", "A3"], .50), (74.5, 9., ["D2", "A2", "E3"], .34)]
    for a, d, ns_, v in prog: _chord(D, ns_, a, d, r, v, .17, 2.4, 3.6, 5, 1.25)
    say([(30.2, "D5", .6), (31.6, "A4", .6), (33.9, "G4", .7), (38.2, "E4", .7), (40.4, "D4", .7), (42.4, "E4", .55)], .44, .9, .15)
    for a, d, f, v in ((45.5, 2.4, "D4", .5), (48., 2.6, "E4", .55), (50.8, 4., "A4", .75), (55.2, 4.2, "F4", .62), (60.2, 2.2, "D4", .55), (62.6, 2.5, "E4", .6), (65.3, 4.2, "Bb4", .8), (69.9, 4.6, "A4", .6)): D.put(strings(f, d, r, v, .9, 2.4, 6, body="viola", mute=1.1), a, .19, .85, .3)
    D.put(voice([(0, "A4", 0), (1.2, "A4", .35), (4.4, "C5", .5), (7.0, "D5", .62), (10.0, "E5", .55), (12.6, "D5", .4), (15.5, "A4", .3), (18.5, "A4", 0)], 19., r, .24, .8, 1.1), 52.5, .13, .9, .9); D.put(sub("F1", 6, r, 2, 4), 52.3, .13, 0); D.put(sub("C1", 6, r, 2, 4), 60., .11, 0); D.put(sub("D1", 7, r, 2, 6), 74.3, .11, 0)
    say([(46.2, "A5", .5), (54.0, "E5", .55), (61.4, "G5", .5), (68.6, "F5", .5)], .4, .7, .3); say([(76.4, "D4", .8), (78.2, "E4", .75), (80.2, "A4", .95)], .42)
    for a, f, p in ((14., "E6", .5), (24.5, "A5", -.4), (35., "D6", .4), (43.6, "E6", -.5), (57., "C6", .4), (72., "A5", -.3), (81.6, "E6", .3)): D.put(glass(f, 4., r, 2.2, 5., .15, p), a, .26, .8, 1.); D.put(chime(f, r, .35, 4., -p), a + .9, .25, .8, .9)
    y = glue(D.mix(hall=.62, far=.42), amt=.12); y = tone(y, WARM, .4); y[:, -ns(5.):] *= np.linspace(1, 0, ns(5.)) ** 1.4; return y[:, :ns(91.)]

@cue("mus_walk", "music", -20.5, 2, True, db=-6, note="120 s, loops. The first walk to the bridge: wonder, taken slowly.", q=.6)
def mus_walk(c):
    r = rng(c["name"]); D = Desk(120., True); L = D.n / SR; S = L / 10
    ch = [(["D2", "A2", "E3"], ["D3", "A3", "E4", "A4", "D5"], .40), (["Bb1", "F2", "D3"], ["D3", "A3", "E4", "F4", "C5"], .44), (["G1", "D2", "B2", "F3"], ["D3", "B3", "E4", "F4", "A4"], .50), (["Bb1", "F2", "D3", "G3"], ["D3", "G3", "Bb3", "D4", "A4"], .56), (["F1", "C2", "A2", "E3"], ["C3", "A3", "E4", "G4", "C5"], .66), (["E2", "C3", "G3", "D4"], ["E3", "C4", "D4", "G4", "B4"], .72), (["Bb1", "F2", "D3", "A3", "C4"], ["F3", "A3", "D4", "E4", "A4"], .82), (["G1", "D2", "Bb2", "F3", "A3"], ["G3", "Bb3", "D4", "F4", "C5"], .86), (["A1", "E2", "D3", "G3"], ["E3", "A3", "D4", "E4", "B4"], .66), (["D1", "D2", "A2", "D3"], ["D3", "A3", "E4", "F4", "A4"], .46)]
    pat = [0, 1, 2, 3, 4, 3, 2, 3, 1, 2, 3, 4, 3, 2, 1, 2]
    for i, (low, arp, v) in enumerate(ch):
        t0 = i * S; _chord(D, low, t0 - .9, S - .2, r, v, .155, 2.8, 3.4, 5, 1.0); D.put(sub(hz(low[0]) if hz(low[0]) < 60 else hz(low[0]) / 2, S - 2.5, r, 2.2, 3.4), t0 - .4, .09 + .12 * v, 0)
        for j, k in enumerate(pat): D.put(felt(arp[k], r, (.24 + .22 * v) * (1.15 if j % 8 == 0 else r.uniform(.7, 1.)), 5.5, -.35 + .7 * k / 4), t0 + j * S / 16 + r.uniform(-.018, .018), 1.45, .5, .2)
        D.put(pad_air([arp[1], arp[2], arp[3]], S - 1., r, 3.4, 4., .6), t0 - .8, .06 + .09 * v, .7, .5)
    for a, d, f, v in ((2, 1.35, "D4", .5), (2.16, 1.5, "E4", .55), (2.34, 4.4, "A4", .72), (2.76, 3.0, "F4", .62), (3.1, 1.3, "D4", .55), (3.25, 1.6, "E4", .62), (3.44, 4.8, "Bb4", .82), (3.92, 5., "A4", .7), (6.02, 1.5, "D5", .75), (6.18, 1.6, "E5", .8), (6.36, 5., "A5", .95), (6.84, 3.4, "F5", .82), (7.2, 1.5, "D5", .75), (7.35, 1.6, "E5", .85), (7.53, 5.2, "Bb5", 1.), (8.02, 6.5, "A5", .74)): D.put(strings(f, d, r, v, .7, 2.4, 7, body="viola", mute=.95), a * S, .17, .9, .35)
    D.put(voice([(0, "A4", 0), (1.5, "A4", .4), (5, "G4", .55), (8.6, "C5", .72), (12.6, "B4", .6), (17.5, "D5", .82), (23.5, "E5", .72), (28.5, "D5", .58), (34.5, "C5", .42), (39.5, "A4", 0)], 41, r, .2, .9, 1.1), 4.1 * S, .12, .9, .9)
    for a, f, d, v in ((5.0, "G2", 7.5, .5), (6.0, "B2", 7.5, .6), (7.0, "G2", 8., .72), (7.05, "D3", 7.5, .66), (8.0, "A2", 8., .55), (8.05, "E3", 7., .5)): D.put(horn(f, d, r, v, 2.4, 2.8, 4), a * S + .3, .15, .85, .4)
    D.put(throat("D2", 26, r, [(0, 440), (6, 587), (11, 734), (17, 660), (26, 440)], [(0, 0), (5, .6), (18, .9), (26, 0)], .22), 4.6 * S, .075, .6, .6); _stars(D, r, 2., L - 3, 26, ["A5", "D6", "E6", "C6", "G5", "E5"], .20)
    for a in (5.0, 6.0, 7.0, 8.0): D.put(drum(r, 40, 1.8, .15, 3.4), a * S, .24, .9, .3)
    return tone(glue(D.mix(hall=.60, far=.40), True, .15), WIDE, .35, circ=True)

@cue("mus_cruise", "music", -21.5, 2, True, db=-6, note="180 s, loops. A hundred and thirty-six days: a slow pulse, enormous distance, one voice.", q=.6)
def mus_cruise(c):
    r = rng(c["name"]); D = Desk(180., True); L = D.n / SR; B = L / 60; S = L / 9
    ch = [["D2", "A2", "E3", "F3"], ["Bb1", "F2", "D3", "A3"], ["G1", "D2", "Bb2", "F3", "A3"], ["A1", "E2", "D3", "G3"], ["D2", "A2", "E3", "C4"], ["F1", "C2", "A2", "E3", "G3"], ["C2", "G2", "D3", "E3", "B3"], ["Bb1", "F2", "C3", "D3", "A3"], ["A1", "E2", "B2", "D3"]]; vol = [.42, .46, .54, .5, .56, .70, .74, .66, .46]
    for i, (n_, v) in enumerate(zip(ch, vol)):
        t0 = i * S; _chord(D, n_, t0 - 2., S - .5, r, v, .15, 5., 6., 5, 1.15, .8, .35); D.put(pad_air([f for f in n_ if hz(f) > 120][-3:] + ["A4" if i % 2 else "E4"], S - 2, r, 6., 7., .8), t0 - 2., .13 + .10 * v, .7, .7)
        root = hz(n_[0]); root = root / 2 if root > 60 else root; D.put(sub(root, S - 4, r, 4., 6.), t0 - .5, .19 + .10 * v, 0)
        if i in (2, 5, 6, 7): D.put(horn(n_[1], 9., r, .3 + .5 * v, 4., 5., 4, .12), t0 + 1.5, .20, .9, .6); D.put(horn(root, 8., r, .4 + .5 * v, 4., 5., 4, .3), t0 + 1.2, .20, .8, .5)
    for b in range(60):      # the pulse: a heart the size of a ship, not quite a metronome
        g = .55 + .35 * np.sin(np.pi * ((b / 60) % 1)) ** 2; D.put(drum(r, 36.7, 1.5, .06, 3.), b * B + r.uniform(-.012, .012), .44 * g, .5, .2); D.put(drum(r, 36.7, 1.1, .03, 2.6), b * B + .44, .15 * g, .5, .2)
        if b % 4 == 2: D.put(pluck(("A2", "D3", "E3", "A2")[(b // 4) % 4], r, .4, 1.8, r.uniform(-.5, .5), .1), b * B + B * .5, .70, .7, .7)
    D.put(throat("D2", 38, r, [(0, 294), (8, 440), (15, 587), (22, 514), (30, 660), (38, 440)], [(0, 0), (8, .7), (28, 1), (38, 0)], .35), .4 * S, .15, .6, .6); D.put(throat("D2", 40, r, [(0, 440), (10, 660), (18, 587), (26, 881), (40, 587)], [(0, 0), (9, .8), (28, 1), (40, 0)], .35), 4.7 * S, .15, .6, .6)
    D.put(voice([(0, "A4", 0), (2, "A4", .5), (5.5, "C5", .62), (8, "D5", .8), (12.5, "C5", .6), (15, "A4", .55), (19, "G4", .5), (22, "A4", .45), (26, "A4", 0)], 27, r, .22, 1., 1.02), 2.6 * S, .27, .8, 1.1); D.put(voice([(0, "D5", 0), (2, "D5", .55), (5, "E5", .7), (8.5, "A5", .95), (13.5, "G5", .75), (17, "D5", .6), (19.5, "E5", .66), (22.5, "C5", .55), (27, "D5", .45), (32, "D5", 0)], 33, r, .22, 1., 1.05), 5.9 * S, .27, .8, 1.1)
    for a, d, f, v in ((1.0, 5., "D4", .4), (1.25, 6., "E4", .45), (1.55, 9., "A4", .6), (2.0, 8., "F4", .5), (7.1, 5., "D4", .5), (7.35, 6., "E4", .5), (7.65, 9., "Bb4", .66), (8.15, 9., "A4", .5)): D.put(strings(f, d, r, v, 2., 4., 6, body="viola", mute=1.1), a * S, .15, .9, .5)
    _stars(D, r, 0, L - 1, 44, ["A5", "D6", "E6", "C6", "G5", "E5", "D5"], .17, 5.); wind = cnoise(D.n, [(90, -26), (240, -4), (500, 0), (1100, -6), (3000, -20)], r, 2) * np.clip(wander(D.n, .02, .09, r, 2) + .15, 0, 1); D.put(wind, 0, .035, .8, .5)
    return tone(glue(D.mix(hall=.60, far=.52), True, .15), WIDE, .35, circ=True)

@cue("mus_survey", "music", -21.5, 2, True, db=-6, note="180 s, loops. Three worlds and a clock: plucked fives, patient strings, a question that is nearly answered.", q=.6)
def mus_survey(c):
    r = rng(c["name"]); D = Desk(180., True); L = D.n / SR; bars = 50; W = L / bars; b = W / 5
    roots = ["D", "D", "Bb", "C", "D", "G", "Bb", "A", "F", "C"]; sc = dict(D=["D3", "A3", "E4", "F4", "C4"], Bb=["Bb2", "F3", "D4", "A4", "C4"], C=["C3", "G3", "E4", "D4", "B3"], G=["G2", "D3", "Bb3", "F4", "A3"], A=["A2", "E3", "D4", "G4", "B3"], F=["F2", "C3", "A3", "E4", "G4"]); bass = dict(D="D2", Bb="Bb1", C="C2", G="G1", A="A1", F="F1"); hold = dict(D=["D2", "A2", "E3"], Bb=["Bb1", "F2", "D3"], C=["C2", "G2", "E3"], G=["G1", "D2", "Bb2"], A=["A1", "E2", "D3"], F=["F1", "C2", "A2"])
    shape = lambda k: .55 + .45 * np.sin(np.pi * k / bars) ** 2; pat = [(0, 0), (1, 2), (1.5, 1), (2.5, 3), (3, 1), (4, 4), (4.5, 2)]
    for k in range(bars):
        R = roots[(k // 5) % 10]; v = shape(k); t0 = k * W; thin = (k % 10) in (4, 9)
        for q, (at, d) in enumerate(pat):
            if thin and q in (2, 3, 5) or r.random() < .10: continue
            D.put(pluck(sc[R][d], r, (.30 + .28 * v) * r.uniform(.72, 1.08) * (1.15 if at == 0 else 1), 1.2, -.55 + .27 * d, .35), t0 + at * b + r.uniform(-.012, .014), 1.7, .42, .22)
        D.put(pluck(bass[R], r, .55, 2.2, 0, .05), t0, .85, .4, .1)
        if k % 2: D.put(drum(r, 62, .5, .22, 1.4, .3), t0 + 2.5 * b, .13 * v, .6, .1)
        D.put(drum(r, 41, .9, .06, 2.2), t0, .16 * v, .5, .1)
        for i in range(5):
            if r.random() < .55: D.put(pan(top(conv(pulse(.0005), bank(r.uniform(900, 2600, 7), .012, r.standard_normal(7), .05))), r.uniform(-.8, .8)), t0 + i * b + r.choice([0, .5]) * b, .030 * v, .5, .4)
        if k % 5 == 0: _chord(D, hold[R], t0 - .8, W * 5 - 1., r, .36 + .32 * v, .105, 3.2, 4., 5, 1.15, .75, .25); h = hz(hold[R][0]); D.put(sub(h if h < 60 else h / 2, W * 5 - 3.5, r, 3., 4.), t0 - .2, .13, 0); D.put(pad_air([sc[R][1], sc[R][2], sc[R][3]], W * 5 - 2, r, 4., 5., .6), t0 - .6, .10, .7, .6)
    for t0, ns_, g in ((8.2, ("D4", "E4", "A4", "F4"), .5), (26.2, ("D4", "E4", "Bb4", "A4"), .58), (37.2, ("A4", "D5", "E5", "D5"), .58), (47.2, ("D4", "E4", "A4", "G4"), .5)):
        for i, f in enumerate(ns_): D.put(felt(f, r, g * (.8, .8, 1., .9)[i], 7., .15), (t0 + (0, .42, .82, 1.5)[i]) * W, 1.7, .55, .4)
    for t0, seq in ((13.2, (("D5", 3), ("C5", 3.4), ("A4", 6))), (21.3, (("F4", 3), ("G4", 3), ("A4", 3), ("D4", 7))), (33.2, (("D5", 3), ("E5", 3.4), ("A5", 5), ("E5", 7))), (43.4, (("C5", 3), ("B4", 3), ("A4", 8)))):
        a = t0 * W
        for f, d in seq: D.put(strings(f, d, r, .58, 1., 2.4, 6, body="viola", mute=1.05), a, .15, .9, .4); a += d * .96
    D.put(voice([(0, "A4", 0), (2, "A4", .45), (6, "G4", .5), (9.5, "A4", .55), (13, "D5", .7), (18, "B4", .55), (22, "A4", .4), (26, "A4", 0)], 27, r, .26, .9, 1.08), 30.4 * W, .10, .8, 1.); _stars(D, r, 0, L - 1, 30, ["A5", "D6", "E6", "C6", "F5"], .16, 4.)
    return tone(glue(D.mix(hall=.55, far=.42), True, .15), [(27, -9), (38, -3), (58, 0), (110, 0), (220, -2), (450, -4), (900, -9), (1800, -16), (3600, -25), (8000, -38), (15000, -52)], .35, circ=True)

@cue("mus_recall", "music", -17.5, 2, True, db=-3, note="90 s, loops. The gate is closing. Drums and low strings drive; the horns carry the tune with their heads up.", q=.6)
def mus_recall(c):
    r = rng(c["name"]); D = Desk(90., True); L = D.n / SR; bt = L / 144; bar = 4 * bt; cache = {}
    def spic(f, v):
        k = (f, r.integers(3))
        if k not in cache: cache[k] = strings(f, .13, r, .95, .018, .20, 5, 0, .6, body=_low(f), mute=.35)
        return cache[k] * v
    ch = ["D", "D", "Bb", "C", "D", "Bb", "G", "F", "Bb", "G", "F", "A", "D", "Bb", "G", "C", "Bb", "A"]; low = dict(D=("D2", "A2", "D3"), Bb=("Bb1", "F2", "Bb2"), C=("C2", "G2", "C3"), F=("F1", "C2", "F2"), G=("G1", "D2", "G2"), A=("A1", "E2", "A2")); up = dict(D=["A3", "D4", "F4"], Bb=["Bb3", "D4", "F4"], C=["G3", "C4", "E4"], F=["A3", "C4", "F4"], G=["G3", "Bb3", "D4"], A=["A3", "D4", "E4"]); E = [.42, .50, .60, .66, .74, .76, .80, .84, .84, .88, .92, .95, 1., 1., 1., 1., .80, .56]
    for u, (R, e) in enumerate(zip(ch, E)):
        t0 = u * 2 * bar
        for q in range(16):
            acc = 1. if q % 8 in (0, 3, 6) else .62; note = low[R][(0, 0, 1, 0, 0, 2, 0, 1)[q % 8]]; D.put(spic(note, (.55 + .5 * e) * acc), t0 + q * bt / 2 + r.uniform(-.008, .008), .78, .26, .03)
            if acc == 1.: D.put(sub((lambda h: h if h < 60 else h / 2)(hz(low[R][0])), .16, r, .02, .34), t0 + q * bt / 2, .30 + .26 * e, 0)
            if e > .7 and q % 2: D.put(spic(up[R][q // 2 % 3], .5 * e * acc), t0 + q * bt / 2 + r.uniform(-.008, .008), .42, .3, .05)
        D.put(sub((lambda h: h if h < 60 else h / 2)(hz(low[R][0])), 2 * bar - .6, r, .25, .7), t0, .07 + .04 * e, 0)
        hits = [(0, 1.), (1.5, .62), (3, .8), (4, .9), (5.5, .6), (6.5, .5), (7, .75)] if e > .55 else [(0, 1.), (3, .55), (4, .7)]
        for h, g in hits:
            for k in range(3 if g > .7 else 2): D.put(drum(r, r.uniform(40, 47) if g > .7 else r.uniform(58, 70), 1.2 if g > .7 else .7, .30 + .4 * e, 2.2, r.uniform(-.6, .6)), t0 + h * bt + r.uniform(0, .013), .36 * g * (.45 + .6 * e), .42, .08)
        if u in (3, 7, 11, 15):
            for i in range(8): D.put(drum(r, 64 - i * 1.5, .5, .5, 1.4, -.6 + .17 * i), t0 + (6 + i / 4) * bt, .10 + .025 * i, .7, .1)
        _chord(D, up[R], t0 - .1, 2 * bar - .1, r, .45 + .45 * e, .06 + .04 * e, .5, 1.2, 5, .8, .8, .15)
    mel = [(4, [("D3", 2), ("E3", 2), ("A3", 7), ("F3", 5)]), (6, [("D3", 2), ("E3", 2), ("Bb3", 7), ("A3", 5)]), (8, [("G3", 2), ("A3", 2), ("D4", 7), ("Bb3", 5)]), (10, [("A3", 3), ("C4", 3), ("E4", 5), ("D4", 5)]), (12, [("D4", 2), ("E4", 2), ("A4", 7), ("F4", 5)]), (14, [("D4", 2), ("E4", 2), ("Bb4", 6), ("A4", 6)])]
    for u, seq in mel:
        a = u * 2 * bar; e = E[u]
        for f, d in seq:
            D.put(horn(f, d * bt - .12, r, .66 + .32 * e, .09, .5, 5, .05, pos=.15), a, .30, .8, .2); D.put(horn(hz(f) / 2, d * bt - .12, r, .7 + .3 * e, .10, .5, 4, .22), a, .24, .7, .15)
            if u >= 12: D.put(strings(hz(f) * 2, d * bt - .1, r, .95, .16, .9, 8, body="viola", mute=.6), a, .22, .85, .25)
            a += d * bt
    D.put(voice([(0, "A4", 0), (.6, "A4", .7), (5, "D5", .9), (10, "F5", 1.), (14.8, "E5", .85), (19, "D5", .6), (22, "D5", 0)], 22.5, r, .14, 1., 1.1), 12 * 2 * bar, .14, .8, .8)
    for u in (4, 8, 12): D.put(horn("D1", 2.6, r, 1., .05, 1.8, 5, .7), u * 2 * bar, .30, .8, .4); D.put(stereo(boom(r, 33, 1.5, 2.4, .4, .012)), u * 2 * bar, .34, .5, .3)
    y = glue(D.mix(hall=.48, far=.30), True, .08, .25); y = sat(y / np.percentile(np.abs(y), 99.7) * .55, 1.0); return tone(y, [(27, -8), (38, -2), (60, 0), (110, 0), (220, -2), (450, -4), (900, -8), (1800, -14), (3600, -22), (8000, -35), (15000, -49)], .4, circ=True)

@cue("mus_grove", "music", -19, 2, db=-3, note="104 s, plays once. Home. The tune is tried in the minor, stops, and is answered; then it opens in the major and keeps opening.", q=.6)
def mus_grove(c):
    r = rng(c["name"]); D = Desk(106.); D.put(pad_air(["D3", "A3"], 20, r, 5, 7, .7), 0, .10, .7, .6); D.put(glass("A5", 6, r, 3, 5, .20, .3), 1.2, .24, .8, .8)
    for a, f, v in ((3.2, "D4", .36), (4.8, "E4", .36), (6.3, "A4", .46), (8.9, "F4", .40), (14.2, "D4", .36), (15.6, "E4", .38), (17.0, "Bb4", .48)): D.put(felt(f, r, v, 8.), a, 1.8, .55, .35)
    _chord(D, ["D2", "A2"], 6., 8., r, .32, .15, 3., 4., 5, 1.3); _chord(D, ["G1", "D2", "Bb2"], 14.5, 7., r, .36, .14, 3., 5., 5, 1.3)
    D.put(_small_voice([(0, "D5", 0), (.10, "D5", .5), (.75, "E5", .55), (1.4, "A5", .85), (2.8, "F#5", .75), (5.2, "F#5", 0)], 5.6, r), 24.6, .34, .6, .5)      # the answer
    prog = [(29.2, 7.5, ["D2", "A2", "F#3"], .40), (36.5, 7.2, ["B1", "F#2", "D3", "A3"], .46), (43.6, 7.0, ["G1", "D2", "B2", "F#3"], .54), (50.4, 6.6, ["A1", "E2", "D3", "B3", "E4"], .66), (57., 7.4, ["D1", "D2", "A2", "D3", "F#3", "A3", "E4"], .95), (64.2, 7.2, ["B1", "F#2", "B2", "D3", "A3", "F#4"], .95), (71.2, 7.2, ["G1", "D2", "G2", "B2", "F#3", "D4", "A4"], 1.), (78.2, 6.8, ["A1", "E2", "A2", "C#3", "E3", "B3"], .82), (84.8, 11., ["D1", "D2", "A2", "D3", "F#3", "A3"], .60)]
    for a, d, n_, v in prog: _chord(D, n_, a, d, r, v, .145, 2.2 if v < .9 else 1.4, 3.6, 5 if v < .9 else 6, 1.1 - .4 * v, .8, .3, .8, .07); h = hz(n_[0]); D.put(sub(h if h < 60 else h / 2, d - 1.5, r, 1.4, 3.), a, .08 + .19 * v, 0); D.put(pad_air([f for f in n_ if hz(f) > 140][-3:] + ["A4"], d - .5, r, 2.6, 4., .6), a, .07 + .10 * v, .7, .5)
    arp = [(29.5, ["D4", "A4", "D5", "F#5"]), (36.7, ["D4", "F#4", "B4", "D5"]), (43.8, ["D4", "G4", "B4", "F#5"]), (50.6, ["E4", "A4", "B4", "E5"]), (57.2, ["D4", "A4", "E5", "F#5"]), (64.4, ["D4", "A4", "D5", "F#5"]), (71.4, ["D4", "B4", "D5", "A5"]), (78.4, ["E4", "A4", "C#5", "B4"]), (85., ["D4", "A4", "D5", "F#5"])]
    for a, n_ in arp:
        for j in range(12): D.put(felt(n_[(0, 1, 2, 3, 2, 1, 2, 3, 1, 2, 3, 2)[j]], r, (.26 + .16 * np.exp(-((a - 68) / 18) ** 2)) * r.uniform(.75, 1.05), 5., r.uniform(-.4, .4)), a + j * .585 + r.uniform(-.015, .015), 1.3, .5, .3)
    line = [(36.8, 1.7, "D4", .5), (38.6, 1.8, "E4", .55), (40.5, 3.4, "A4", .7), (44., 4., "F#4", .6), (48.8, 1.5, "D4", .6), (50.4, 1.7, "E4", .7), (52.2, 4.4, "B4", .9), (57.0, 5.2, "A4", .85), (62.6, 1.3, "D5", .85), (64.0, 1.5, "E5", .9), (65.6, 4., "A5", 1.), (69.8, 3., "F#5", .9), (73.0, 1.4, "D5", .9), (74.5, 1.6, "E5", .95), (76.2, 4., "B5", 1.), (80.4, 5., "A5", .8), (86., 6., "F#5", .55)]
    for a, d, f, v in line: D.put(strings(f, d, r, v, .55, 2.2, 8, body="viola", mute=.9), a, .20, .9, .35); (v > .8 and D.put(strings(hz(f) / 2, d, r, v, .55, 2., 6, body="viola", mute=.8), a, .14, .9, .3))
    for a, d, f, v in ((57.0, 6.6, "D3", .74), (57.1, 6.5, "A2", .7), (64.2, 6.4, "F#3", .76), (71.2, 6.6, "G3", .82), (71.2, 6.6, "D3", .8), (78.2, 6., "E3", .66)): D.put(horn(f, d, r, v, 1.1, 2.4, 5), a, .19, .85, .4)
    D.put(voice([(0, "A4", 0), (1.4, "A4", .6), (5.4, "D5", .75), (7.4, "E5", .85), (9., "A5", 1.), (14., "F#5", .85), (17.2, "D5", .7), (19., "E5", .8), (21., "B4", .7), (25., "A4", .5), (29., "A4", 0)], 29.6, r, .18, .95, 1.1), 56.4, .16, .85, .9)
    for a, g in ((57., .36), (64.2, .26), (71.2, .30)): D.put(drum(r, 38, 2., .12, 3.6), a, g, .9, .4)
    D.put(_small_voice([(0, "D5", 0), (.10, "D5", .45), (.7, "E5", .5), (1.35, "B5", .72), (2.4, "A5", .66), (4.8, "A5", 0)], 5.2, r, .26), 92.0, .28, .6, .6); _stars(D, r, 56, 98, 30, ["A5", "D6", "E6", "F#6", "B5", "F#5"], .20, 4.5)
    y = glue(D.mix(hall=.60, far=.42), amt=.10); y = tone(y, WIDE, .35); y[:, -ns(5.):] *= np.linspace(1, 0, ns(5.)) ** 1.4; return y[:, :ns(105.)]


def _breath(D, r, at, g, up=True, d=1.5, pos=0.):
    """Breath used as percussion: a chest the size of a room."""
    n = ns(d); D.put(pan(unit(paint(n, lambda q, f: (np.clip(q / (.75 * d if up else .06), 0, 1) ** 1.5 * np.clip((d - q) / (.12 if up else .85 * d), 0, 1) ** 1.3) * (hump(f, 700 * 2 ** ((.7 if up else -.8) * q / d), .65) + .30 * hump(f, 2300 * 2 ** ((.4 if up else -.5) * q / d), .5)), r, 1, 1024)), pos), at, g, .7, .5)
def _frame(D, r, at, g, kind, pos=0.):
    """Frame drum: deep centre, dry edge."""
    if kind == "low": D.put(drum(r, 58, .75, .22, 1.6, pos), at, g, .55, .2)
    else: D.put(pan(top(conv(contact(r, .0012, .0004, .003, 8, .3), bank(np.array([372, 548, 790, 1130, 1610, 2240]) * r.uniform(.97, 1.03), np.array([.09, .07, .055, .04, .03, .02]), r.uniform(.5, 1, 6), .2))), pos), at, g * .42, .6, .25)

@cue("mus_cruise_2", "music", -21.5, 2, True, db=-6, note="168 s, loops. A second cruise: sand and distance. A huge drone, a reed, a voice, frame drums that walk rather than run. The tune in its oldest shape, with an E-flat.", q=.6)
def mus_cruise_2(c):
    r = rng(c["name"]); D = Desk(168., True); L = D.n / SR; bars = 48; W = L / bars; e6 = W / 6; sec = L / 6; en = lambda k: np.interp(k % 48, [0, 8, 16, 24, 31, 33, 40, 48], [.10, .42, .68, 1., 1., .55, .22, .10])
    for s_ in range(6):      # the drone breathes once a section and its bright overtone climbs
        D.put(throat("D2", sec + 8, r, [(0, 294), (sec * .35, 440), (sec * .6, 587 if s_ != 3 else 881), (sec * .8, 660), (sec + 8, 294)], [(0, 0), (7, .75), (sec - 4, .9), (sec + 8, 0)], .42), s_ * sec - 4, .17 + .05 * (s_ in (2, 3)), .6, .55); D.put(sub("D1", sec - 3, r, 5., 6.), s_ * sec - 1, .24 + .08 * (s_ == 3), 0)
    for k in range(bars):
        e = en(k); t0 = k * W; D.put(drum(r, 36.7, 1.6, .05, 3.2), t0 + r.uniform(-.01, .01), .34 + .16 * e, .5, .25)
        for q, kind, g in ((0, "low", .55), (2, "edge", .5), (3, "low", .36), (4.5, "edge", .34), (5, "edge", .55)):
            if e > .35 and (e > .6 or q in (0, 2, 5)) and r.random() > .06: _frame(D, r, t0 + q * e6 + r.uniform(-.013, .013), g * (.35 + .75 * e) * r.uniform(.8, 1.1), kind, (-.35, .4)[kind == "edge"])
        if k % 4 == 3: _breath(D, r, t0 + 3.4 * e6, .030 + .035 * e, True, 1.5, r.uniform(-.5, .5)); _breath(D, r, t0 + W, .026 + .035 * e, False, 1.8, r.uniform(-.5, .5))
    prog = [(0., 1.9, ["D2", "A2"], .34), (2., 1.45, ["Bb1", "F2", "D3", "A3"], .52), (2.5, .98, ["C2", "G2", "Eb3", "G3"], .60), (3., .98, ["G1", "D2", "Bb2", "D3", "A3"], .82), (3.34, .98, ["Bb1", "F2", "D3", "F3", "C4"], .88), (3.67, .98, ["Eb2", "Bb2", "G3", "D4"], .92), (4., 1.9, ["D2", "A2", "D3", "F3"], .60), (5., 1.6, ["D2", "A2", "D3"], .38)]
    for a, m, n_, v in prog: d = (sec * .5 if m < 1. and a >= 2.5 and a < 3 else sec * .33 if 3 <= a < 4 else sec) - .6; _chord(D, n_, a * sec - 1.2, d + .8, r, v, .13, 3. if v < .8 else 1.8, 4., 5, 1.1 - .3 * v, .8, .3)
    for a, f, v in ((2., "Bb1", .5), (3., "D1", .95), (3., "D2", .8), (3.34, "Bb1", .8), (3.67, "Eb2", .85), (4., "D1", .7)): D.put(horn(f, 5.2, r, v, 1.3 if v < .9 else .25, 4., 5, .5 if hz(f) < 60 else .2), a * sec, .20, .85, .55)
    a0 = sec + 1.5; D.put(reed([(0, "A4", 0), (.7, "A4", .62), (3.0, "Bb4", .75), (3.45, "A4", .72), (5.2, "G4", .62), (6.2, "F4", .60), (6.8, "G4", .62), (7.15, "F4", .60), (7.8, "Eb4", .62), (10.4, "D4", .60), (13.6, "D4", 0)], 14., r), a0, .20, .75, .9)
    D.put(reed([(0, "D4", 0), (.4, "D4", .55), (1.5, "Eb4", .62), (2.7, "A4", .82), (5.9, "F4", .70), (9.4, "F4", 0)], 10., r), a0 + 15., .20, .75, .9)
    D.put(voice([(0, "D5", 0), (1.2, "D5", .5), (4., "C5", .58), (6.2, "D5", .66), (8.6, "F5", .82), (11.6, "D5", .66), (14., "Eb5", .72), (17., "D5", .55), (20.5, "D5", 0)], 21., r, .20, 1.05, 1.04), 2 * sec + 4, .22, .8, 1.1)
    D.put(voice([(0, "D5", 0), (.6, "D5", .7), (2.2, "Eb5", .78), (4.0, "A5", 1.), (8.6, "G5", .85), (9.6, "F5", .82), (12.4, "Eb5", .72), (13.4, "F5", .76), (14.2, "D5", .7), (18.6, "Bb5", .98), (20.4, "A5", .9), (25., "A5", 0)], 25.6, r, .17, 1.15, 1.06), 3 * sec + .5, .25, .8, 1.1)
    D.put(reed([(0, "A4", 0), (.6, "A4", .6), (2.6, "C5", .7), (4.2, "A4", .62), (5.4, "G4", .56), (7., "A4", .6), (9.6, "F4", .58), (11.4, "Eb4", .56), (13.8, "D4", .52), (18., "D4", 0)], 18.6, r), 4 * sec + 4, .19, .75, 1.)
    wind = cnoise(D.n, [(90, -26), (260, -3), (560, 0), (1300, -5), (3600, -17), (9000, -34)], r, 2) * np.clip(wander(D.n, .02, .11, r, 2) + .25, 0, 1) ** 1.4; D.put(wind, 0, .048, .7, .5); _stars(D, r, 4 * sec, 6 * sec - 6, 9, ["A5", "D6", "Eb6", "F5"], .13, 5.)
    return tone(glue(D.mix(hall=.58, far=.50), True, .12), WIDE, .35, circ=True)

@cue("mus_cruise_3", "music", -23, 2, True, db=-6, note="150 s, loops. A third cruise, for the quiet hours: felt piano, bowed glass, a few low strings. Good over sleep and fast time.", q=.6)
def mus_cruise_3(c):
    r = rng(c["name"]); D = Desk(150., True); L = D.n / SR; S = L / 12
    ch = [(["D2", "A2"], ["D3", "A3", "E4", "F4"]), (["Bb1", "F2", "D3"], ["F3", "A3", "D4"]), (["F1", "C2", "A2"], ["A3", "C4", "G4"]), (["C2", "G2"], ["E3", "G3", "D4"]), (["G1", "D2", "Bb2"], ["Bb3", "D4", "A4"]), (["D2", "A2", "E3"], ["F3", "A3", "D4"]), (["Bb1", "F2"], ["D3", "A3", "C4", "F4"]), (["A1", "E2", "D3"], ["G3", "B3", "E4"]), (["F1", "C2", "G2"], ["A3", "E4", "G4"]), (["G1", "D2", "Bb2", "F3"], ["Bb3", "C4", "F4"]), (["Bb1", "F2", "D3"], ["A3", "D4", "E4"]), (["A1", "E2"], ["D3", "G3", "B3", "E4"])]
    for i, (lo, hi) in enumerate(ch):
        t0 = i * S; v = .30 + .22 * np.sin(np.pi * i / 12) ** 2; _chord(D, lo, t0 - 1., S - .3, r, v, .15, 3.6, 4.6, 5, 1.3, .8, .3); D.put(pad_air(hi[-3:], S, r, 4., 5., .8), t0 - 1.2, .075, .7, .7); h = hz(lo[0]); D.put(sub(h if h < 60 else h / 2, S - 3.5, r, 3., 4.5), t0, .13, 0)
        D.put(felt(lo[0] if hz(lo[0]) > 50 else hz(lo[0]) * 2, r, .30, 9., -.2), t0 + r.uniform(-.02, .02), .75, .5, .35)
        for j, f in enumerate(hi): D.put(felt(f, r, r.uniform(.20, .30), 8., -.1 + .15 * j), t0 + .10 + j * r.uniform(.09, .16), .72, .55, .4)
        for q in ((.42, hi[1 % len(hi)]), (.70, hi[-1])): 
            if r.random() < .75: D.put(felt(hz(q[1]) * (2 if r.random() < .4 else 1), r, r.uniform(.22, .32), 7., r.uniform(-.3, .4)), t0 + q[0] * S + r.uniform(-.04, .04), 1.05, .6, .5)
    for t0, seq in ((.25, (("D5", 0), ("E5", 2.1), ("A5", 4.0), ("F5", 7.6))), (4.25, (("D5", 0), ("E5", 2.1), ("Bb5", 4.0), ("A5", 7.4))), (8.3, (("A5", 0), ("G5", 2.6), ("E5", 4.6), ("F5", 9.2)))):
        for f, a in seq: D.put(felt(f, r, .40, 8., .2), t0 * S + a, 1.5, .6, .5); D.put(glass(f, 1.6, r, .9, 3.2, .12, -.2), t0 * S + a + .1, .5, .8, .8)
    for i, f in enumerate(("A5", "E6", "D6", "C6", "G5", "A5", "E6")): D.put(glass(f, 5., r, 2.8, 6., .11, .6 * (-1) ** i), (i + .5) * L / 7, .6, .7, 1.1)
    D.put(voice([(0, "F4", 0), (2.5, "F4", .3), (7, "G4", .38), (11, "A4", .45), (16, "C5", .5), (21, "A4", .4), (26, "A4", 0)], 27., r, .30, .8, 1.05), 5.2 * S, .15, .8, 1.2)
    return tone(glue(D.mix(hall=.58, far=.50), True, .10), WARM, .35, circ=True)

@cue("mus_survey_2", "music", -21.5, 2, True, db=-6, note="168 s, loops. A second survey: sevens instead of fives, lower and more wary, for when the clock starts to matter.", q=.6)
def mus_survey_2(c):
    r = rng(c["name"]); D = Desk(168., True); L = D.n / SR; bars = 80; W = L / bars; q = W / 7; kept = {}
    def spic(f, v, p=0.):
        k = (f, r.integers(3))
        if k not in kept: kept[k] = strings(f, .10, r, .8, .016, .18, 4, 0, .5, body=_low(f), mute=.6)
        return _seat(kept[k], p) * v
    root = ["D", "D", "F", "G", "Bb", "C", "D", "A", "Bb", "A"]; bass = dict(D="D2", F="F2", G="G1", Bb="Bb1", C="C2", A="A1"); mid = dict(D=["D3", "F3", "A3", "E4"], F=["C3", "F3", "A3", "G4"], G=["D3", "G3", "Bb3", "F4"], Bb=["D3", "F3", "Bb3", "A4"], C=["C3", "G3", "C4", "E4"], A=["E3", "A3", "D4", "G4"]); hold = dict(D=["D2", "A2", "F3"], F=["F1", "C2", "A2"], G=["G1", "D2", "Bb2"], Bb=["Bb1", "F2", "D3"], C=["C2", "G2", "E3"], A=["A1", "E2", "D3"]); E = lambda k: np.interp(k, [0, 8, 24, 40, 56, 64, 72, 80], [.35, .45, .62, .70, .95, 1., .6, .35])
    for k in range(bars):
        R = root[k // 8]; e = E(k); t0 = k * W
        for j, (g, n_) in enumerate(((1., bass[R]), (0, None), (.55, mid[R][0]), (.8, bass[R]), (.45, mid[R][1]), (.7, mid[R][0]), (.5, mid[R][2]))):
            if g and r.random() > .05: D.put(spic(n_, g * (.5 + .55 * e), -.25), t0 + j * q + r.uniform(-.007, .007), .62, .35, .08)
        for j, d in ((0, 1), (2.5, 3), (4, 2), (5.5, 3)) if k % 2 == 0 else ((1, 2), (3, 3), (6, 1)):
            if r.random() > .15: D.put(pluck(mid[R][d], r, (.30 + .22 * e) * r.uniform(.75, 1.05), 1., .3 + .15 * d - .3, .4), t0 + j * q + r.uniform(-.01, .01), 1.35, .45, .25)
        D.put(drum(r, 44, 1., .10, 2.2), t0, .22 + .16 * e, .5, .12)
        if e > .55: D.put(drum(r, 72, .4, .3, 1.2, .3), t0 + 3 * q, .10 * e, .5, .1); D.put(drum(r, 66, .4, .25, 1.2, .3), t0 + 5 * q, .08 * e, .5, .1)
        for j in range(7):
            if r.random() < .35: D.put(pan(top(conv(pulse(.0005), bank(r.uniform(900, 2400, 6), .010, r.standard_normal(6), .04))), r.uniform(-.8, .8)), t0 + j * q, .028 * e, .5, .4)
        if k % 8 == 0: _chord(D, hold[R], t0 - .7, 8 * W - .9, r, .34 + .36 * e, .10, 3., 3.8, 5, 1.05, .75, .25); h = hz(hold[R][0]); D.put(sub(h if h < 60 else h / 2, 8 * W - 3.5, r, 2.6, 3.8), t0, .11, 0); D.put(pad_air(mid[R][1:], 8 * W - 2, r, 4., 4.5, .6), t0 - .5, .075, .7, .6)
    b8 = 8 * W
    for t0, seq in ((1., (("D4", 1.9), ("E4", 1.9), ("A4", 5.), ("F4", 4.4))), (3., (("D4", 1.9), ("E4", 1.9), ("Bb4", 5.), ("A4", 4.4)))): 
        a = t0 * b8 + 2 * W; line = [(0, seq[0][0], 0)]; tt_ = .3
        for f, d in seq: line.append((tt_, f, .62)); tt_ += d
        line.append((tt_, seq[-1][0], 0)); D.put(reed(line, tt_ + .5, r), a, .15, .75, .7)
    for t0, seq in ((5., (("G4", 4.), ("A4", 4.), ("C5", 6.5))), (6., (("D5", 4.), ("E5", 4.), ("F5", 7.))), (7., (("E5", 5.), ("D5", 9.)))):
        a = t0 * b8 + .3
        for f, d in seq: D.put(strings(f, d, r, .72, .9, 2.4, 7, body="viola", mute=.85), a, .17, .9, .35); a += d
    for t0, f, v in ((6., "D2", .7), (7., "A1", .72), (8., "Bb1", .8), (9., "A1", .6)): D.put(horn(f, 6., r, v, 1.6, 4., 5, .25), t0 * b8, .17, .85, .4)
    D.put(voice([(0, "A4", 0), (1.5, "A4", .5), (5., "Bb4", .6), (8.5, "D5", .8), (13., "C5", .62), (16.8, "A4", .55), (22., "G4", .45), (26., "A4", .4), (30., "A4", 0)], 31., r, .24, .9, 1.06), 7.9 * b8, .13, .8, 1.)
    return tone(glue(D.mix(hall=.50, far=.40), True, .12), [(27, -9), (38, -3), (58, 0), (110, 0), (220, -2), (450, -4), (900, -9), (1800, -16), (3600, -25), (8000, -38), (15000, -52)], .35, circ=True)

@cue("mus_title", "music", -20.5, 2, True, db=-5, note="128 s, loops. For the title screen: the tune stated whole, low and slow, over a drone with a sky above it.", q=.6)
def mus_title(c):
    r = rng(c["name"]); D = Desk(128., True); L = D.n / SR
    for a, d, g, path in ((-4, 40, .17, [(0, 294), (14, 440), (26, 587), (40, 440)]), (30, 38, .19, [(0, 440), (12, 587), (24, 881), (38, 660)]), (62, 44, .24, [(0, 440), (16, 881), (28, 1175), (44, 587)]), (100, 30, .16, [(0, 440), (14, 330), (30, 294)])): D.put(throat("D2", d, r, path, [(0, 0), (d * .3, .8), (d * .7, 1.), (d, 0)], .40), a, g, .6, .6)
    for a, d, f, g in ((-5, 29, "D1", .24), (25, 17, "D1", .20), (43.5, 6, "G1", .16), (50.5, 6, "A1", .13), (58, 14, "D1", .30), (73.5, 7, "Bb1", .20), (81.5, 6, "G1", .20), (88.5, 7, "A1", .18), (96.5, 27.5, "D1", .30)): h = hz(f); D.put(sub(h if h < 60 else h / 2, d, r, 2.5, 4.), a, g, 0)
    ch = [(24, 9.5, ["D2", "A2", "E3"], .42), (34, 9., ["F2", "C3", "A3"], .50), (43.5, 7., ["G2", "D3", "Bb3"], .56), (50.8, 6.6, ["A1", "E2", "D3", "G3"], .56), (57.6, 9.4, ["D2", "A2", "F3", "E4"], .76), (67.2, 6.2, ["F1", "C2", "A2", "G3", "C4"], .84), (73.6, 7.6, ["Bb1", "F2", "D3", "A3", "D4"], .92), (81.4, 7., ["G1", "D2", "Bb2", "F3", "D4", "A4"], 1.), (88.6, 7.6, ["A1", "E2", "A2", "D3", "G3", "E4"], .92), (96.6, 15., ["D1", "D2", "A2", "D3", "A3"], .62), (112., 14., ["D2", "A2"], .40)]
    for a, d, n_, v in ch: _chord(D, n_, a - .6, d, r, v, .14, 2.6 if v < .7 else 1.5, 4.2, 5 if v < .8 else 6, 1.15 - .4 * v, .8, .35)
    for a, d, f, v in ((24.5, 3.2, "D3", .55), (28., 3.2, "E3", .58), (31.6, 7.2, "A3", .74), (39.6, 5.2, "F3", .62), (45.0, 2.6, "D3", .6), (47.8, 2.6, "E3", .62), (50.4, 3.2, "Bb3", .8), (53.8, 5.4, "A3", .66)):
        D.put(strings(f, d, r, v, .8, 2.6, 8, mute=.95), a, .24, .85, .35); D.put(strings(hz(f) / 2, d, r, v, .9, 2.4, 5, mute=1.1), a, .15, .8, .3); D.put(felt(hz(f) * 2, r, .34 * v + .1, 8., .2), a + .05, 1.3, .55, .45)
    D.put(voice([(0, "D5", 0), (.8, "D5", .58), (4.2, "E5", .68), (7.6, "A5", .95), (14.6, "F5", .80), (20.4, "D5", .62), (23., "E5", .74), (25.6, "Bb5", 1.), (31., "A5", .92), (38.6, "D5", .55), (43., "D5", 0)], 43.6, r, .18, 1.05, 1.06), 57.8, .24, .8, 1.05)
    for a, d, f, v in ((58., 8.6, "D3", .62), (67.2, 6., "C3", .72), (73.6, 7.2, "D3", .84), (81.4, 6.6, "D3", .94), (88.6, 7.2, "E3", .82), (65.4, 7.6, "A3", .66), (81.6, 6.4, "G3", .9), (88.6, 6.8, "A3", .84)): D.put(horn(f, d, r, v, 1.4, 3., 5, .06), a, .19, .85, .4)
    for a, f, v in ((3., "D2", .45), (15., "D2", .5), (57.6, "D2", .72), (73.6, "Bb1", .84), (81.4, "G1", .95), (96.6, "D1", 1.), (96.6, "D2", .9), (112., "D2", .5)): D.put(horn(f, 5.5, r, v, .4 if v > .9 else 2.2, 4.6, 5, .45 if hz(f) < 60 else .18), a, .22, .85, .6)
    for a, g in ((57.6, .30), (65.4, .18), (73.6, .36), (77.5, .16), (81.4, .42), (85.2, .20), (87.0, .22), (88.6, .36), (96.6, .52)): D.put(drum(r, 38, 2., .16, 3.6), a, g, .85, .45)
    for a, u in ((9., True), (21., True), (22.6, False), (54.6, True), (56.4, False), (104., False), (118., True)): _breath(D, r, a, .045, u, 1.8, r.uniform(-.5, .5))
    D.put(pad_air(["D3", "A3", "D4", "E4"], 26, r, 8., 9., .8), -3, .15, .7, .7); D.put(pad_air(["A3", "D4", "F4", "A4"], 34, r, 8., 9., .7), 60, .17, .7, .7); D.put(pad_air(["D3", "A3", "E4"], 24, r, 6., 9., .8), 102, .15, .7, .7)
    for i, f in enumerate(("A5", "E6", "D6", "A5", "F5", "E6", "A5")): D.put(glass(f, 4.5, r, 2.6, 5.5, .11, .6 * (-1) ** i), 6 + i * 17.3, .62, .7, 1.1)
    _stars(D, r, 58, 122, 22, ["A5", "D6", "E6", "C6", "F5"], .19, 5.); wind = cnoise(D.n, [(90, -26), (260, -3), (560, 0), (1300, -5), (3600, -17), (9000, -34)], r, 2) * np.clip(wander(D.n, .02, .1, r, 2) + .2, 0, 1); D.put(wind, 0, .045, .7, .5)
    return tone(glue(D.mix(hall=.60, far=.52), True, .13), WIDE, .35, circ=True)

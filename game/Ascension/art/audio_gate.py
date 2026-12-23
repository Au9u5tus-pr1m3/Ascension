"""The gate and the crossing. Built on a harmonic series: everything belongs together, and one voice in it does not."""
from audio_mech import *
from audio_play import *

def _series(n, r, f0, parts, slow=(.03, .16), pair=.12, ch=2):
    """Partials of one enormous thing, each a beating pair, surfacing and sinking. Periodic."""
    t = tt(n); y = np.zeros((ch, n))
    for k, a, bend in parts:
        w = np.clip(.45 + .7 * wander(n, *slow, r), .03, 1.2)
        for s in (-1, 1):
            f = float(snap(f0 * k + s * pair * r.uniform(.6, 1.3), n)); ph = TAU * f * t + r.uniform(0, 6) + .5 * wander(n, .1, .8, r)
            if bend: ph = ph + TAU * np.cumsum(f * (2 ** (bend * wander(n, .035, .12, r) / 1200) - 1)) / SR
            v = a * w * np.sin(ph); y += pan(v, s * r.uniform(.2, .75) * min(1., f / 260))
    return y
@cue("gate_far", "gate", -35, 2, True, note="Barely there: a low fifth that beats once every six seconds, and a thread of air.")
def gate_far(c):
    r = rng(c["name"]); n = loopn(101); t = tt(n); y = np.zeros((2, n))
    for f, a in ((36.7, 1.), (55., .9), (110., .30), (146.8, .22), (220., .12), (330.3, .05)):
        for s, p in ((-1, -.5), (1, .5)): g = float(snap(f + s * .0838, n)); y += pan(a * np.sin(TAU * g * t + r.uniform(0, 6)) * (1 + .25 * wander(n, .04, .3, r)), p * min(1., f / 260))
    air_ = np.stack([drone(n, (np.array([293.7, 440, 660.6, 880]) * q, 1.4, np.array([1, .8, .4, .2])), r) for q in (1, 1.002)]); y = unit(y) + .16 * air_ * (.4 + .6 * np.clip(wander(n, .04, .2, r) + .3, 0, 1)) + .20 * unit(cnoise(n, [(20, -10), (40, 0), (120, -6), (500, -22), (3000, -48)], r, 2)); y = y + .6 * np.stack([cconv(y[i], space("gate", 2)[i]) for i in range(2)]); return eq(y, [(20, 0), (424, 0), (434, -8), (446, -8), (456, 0), (20000, 0)], True)
@cue("gate_near", "gate", -19, 2, True, note="A ring a thousand kilometres wide. Huge, consonant, and one voice in it keeps leaning off the note.", q=.6)
def gate_near(c):
    r = rng(c["name"]); n = loopn(94); f0 = 18.354; P = [(2, 1.1, 0), (3, .95, 0), (4, .7, 0), (6, .5, 0), (8, .36, 0), (9, .30, 0), (12, .24, 0), (16, .15, 0), (18, .12, 0), (24, .07, 0), (27, .04, 0), (36, .025, 0)]; y = unit(_series(n, r, f0, P)); t = tt(n)
    for k, a, d in ((11, .30, 46), (22, .16, -38), (33, .07, 52)):      # the wrong voice: the eleventh partial, sliding
        w = wander(n, .03, .1, r); dev = f0 * k * (2 ** (d * w / 1200) - 1); dev -= dev.mean(); f = float(snap(f0 * k, n)); ph = TAU * (f * t + np.cumsum(dev) / SR); y += a * np.stack([np.sin(ph), np.sin(ph + .9)]) * np.clip(.35 + .8 * wander(n, .04, .15, r), 0, 1)
    ch = np.stack([drone(n, (f0 * np.array([8, 12, 16, 18, 24, 32, 36]) * q, .5, np.array([1, .9, .7, .45, .35, .15, .1])), r) for q in (1, 1.003)]); y += .34 * ch * (.35 + .65 * np.clip(.4 + wander(n, .04, .2, r), 0, 1)); from audio_beds import _breaths
    b = _breaths(n, r, 15, .55, 1.5, .28); y += .75 * unit(cnoise(n, [(18, -6), (30, 0), (60, -1), (130, -10), (400, -30)], r, 2) * (.25 + b)) + .20 * unit(tvf(cnoise(n, [(200, -4), (800, 0), (2400, -8), (7000, -26)], r, 2), lambda q, f: hump(f, 500 * 2 ** (1.5 * np.interp(q, t, b)), .8) * (.2 + np.interp(q, t, b)), circ=True))
    y = weight(sat(y * .5, 1.1), 90, 2.4, .4, True); y = .6 * y + .75 * np.stack([cconv(y[i], space("gate", 2)[i]) for i in range(2)]); return tone(y, [(26, -4), (37, 0), (55, 0), (110, -1), (220, -4), (440, -8), (880, -13), (1800, -20), (3600, -30), (8000, -44)], .4, circ=True)

def _shepard(n, r, rate, f0=27.5, oct_=8, centre=330., width=1.7, voices=((1., 1.), (1.5, .6))):
    """A chord that climbs for ever. rate: octaves per second, a curve."""
    pos = np.cumsum(rate) / SR; y = np.zeros((2, n))
    for q, a in voices:
        for k in range(oct_): 
            o = (k + pos) % oct_; f = f0 * q * 2 ** o; e = np.exp(-(np.log2(f / centre) / width) ** 2) * smooth(np.minimum(o, oct_ - o) * 2); ph = TAU * np.cumsum(f * (1 + .002 * wander(n, .3, 3, r))) / SR; v = a * e * (np.sin(ph) + .4 * np.sin(2 * ph + 1)); y += pan(v, .7 * np.sin(k * 2.4 + q))
    return y
def _backwards(y, rt, n):
    """A room heard before the sound that fills it."""
    h = space(rt, 2); w = conv(y[::-1] if y.ndim == 1 else y.mean(0)[::-1], h); return w[:, ::-1][:, -n:]
@cue("cross_enter", "gate", -13.5, 2, win=.4, note="10 s. The stars bend; the ship is drawn in. Swell to a single point at 8.7 s, then it swallows you.", q=.6)
def cross_enter(c):
    r = rng(c["name"]); n = ns(11.5); t = tt(n); T0 = 8.7; y = np.zeros((2, n)); up = np.clip(t / T0, 0, 1); gate_ = (t < T0) * 1.
    ch = np.zeros((2, n))
    for f, a, p in (("D1", .9, 0), ("A1", .8, 0), ("D2", .7, -.3), ("A2", .6, .3), ("E3", .42, -.5), ("A3", .36, .5), ("D4", .26, 0), ("F#4", .20, -.4), ("A4", .16, .4), ("E5", .09, 0)): f = hz(f); bend = 2 ** (.10 * up ** 5); ph = TAU * np.cumsum(f * bend * (1 + .0016 * wander(n, .3, 3, r))) / SR; ch += pan(a * (np.sin(ph) + .5 * np.sin(2 * ph + 1) * up + .3 * np.sin(3 * ph) * up ** 2) * (1 + .3 * wander(n, .4, 5, r)), p)
    y += .22 * ch * up ** 1.7 * gate_; y += .20 * _shepard(n, r, .02 + .55 * up ** 3) * up ** 2.4 * gate_
    ws = paint(n, lambda q, f: hump(f, 120 * 2 ** (4.2 * np.clip(q / T0, 0, 1) ** 1.6), 1.1) * np.clip(q / T0, 0, 1) ** 2.6 * (q < T0), r, 2, 1024) * (1 + .4 * wander(n, 3, 17, r, 2)); y += .34 * ws; hit = np.zeros(ns(3.)); hit[0] = 1.; imp = conv(hit, pulse(.004)); rv = _backwards(np.concatenate([imp, np.zeros(8)]), "gate", ns(6.)); add(y, rv / np.abs(rv).max() * np.linspace(0, 1, ns(6.)) ** .6, T0 - 6., .5)
    sh = cnoise(n, [(18, -6), (30, 0), (60, -1), (120, -10), (400, -32)], r, 2) * (1 + .5 * wander(n, 5, 13, r)); y += .22 * sh * up ** 3 * gate_
    for i in range(40): a = T0 * (1 - r.random() ** 2.2 * .55); add(y, pan(top(conv(pulse(.0004), bank(*plate(2.2, 1.4, .05, r, 5600, (12, .012), c=5500), .6))), r.uniform(-.8, .8)), a, .035 * (a / T0) ** 4)
    f = np.interp(t, [0, T0 - .05, T0, 20], [1, 1, 0, 0]); y *= f; B = np.zeros((2, n)); add(B, stereo(boom(r, 26, 2.2, 2.7, .9, .02)), T0 + .02, .95); im = paint(ns(1.2), lambda q, f: lowp(f, 90 + 3000 * np.exp(-q / .09), 12) * np.exp(-q / .22), r, 2, 1024); add(B, im, T0 + .01, .35); y += B
    return y + dbg(-11) * conv(y.mean(0), space("gate", 2))[:, :n] * np.interp(t, [0, 10.4, 11.5], [1, 1, 0])
@cue("cross_inside", "gate", -16, 2, win=3., note="30 s. The passage: weightless, then voices of light, then faster, then too bright to hear. It is cut off at its loudest.", q=.6)
def cross_inside(c):
    r = rng(c["name"]); D = 30.; n = ns(D); t = tt(n); c["exact"] = True; E = np.interp(t, [0, 2, 7, 14, 21, 26, 29.4, 30], [.30, .16, .26, .42, .60, .82, 1.15, 1.2]); y = np.zeros((2, n)); wet = np.zeros((2, n))
    chords = [(0., ["D2", "A2", "E3", "A3", "D4"]), (6.5, ["Bb1", "F2", "D3", "A3", "C4", "F4"]), (12.5, ["G1", "D2", "Bb2", "F3", "A3", "D4", "G4"]), (18., ["C2", "G2", "D3", "E3", "B3", "G4"]), (22.5, ["F1", "C2", "A2", "E3", "G3", "C4", "A4"]), (26., ["D1", "D2", "A2", "D3", "F#3", "A3", "E4", "A4", "D5"])]
    for i, (t0, ns_) in enumerate(chords):
        d = (chords[i + 1][0] if i + 1 < len(chords) else 30.2) - t0; g = np.interp(t0 + d / 2, t, E); s = .5 + .5 * g
        for j, f in enumerate(ns_): add(wet, strings(f, d + .2, r, s, 1.6, 2.2, 5, body="cello" if hz(f) < 180 else "viola", mute=.8), max(0, t0 - .6), .20 * g / (1 + .25 * j)); 
        add(wet, pad_air([f for f in ns_ if hz(f) > 120], d + .3, r, 1.8, 2.2), max(0, t0 - .5), .26 * g); add(y, sub(ns_[0], d, r, 1., 1.6), t0, .26 * g)
        if i > 1: add(wet, horn(ns_[1], d - .6, r, .35 + .6 * g, .9, 1.4, 4, .25 * g), t0, .26 * g)
    vl = [(1.5, "A4", 0), (3., "A4", .5), (5.6, "E5", .7), (8.6, "D5", .55), (10.6, "C5", .5), (12.6, "F5", .8), (15.6, "E5", .6), (18.2, "D5", .7), (20.2, "G5", .9), (22.6, "E5", .8), (24.8, "A5", 1.), (28.5, "B5", 1.), (29.9, "B5", .9)]; v = voice(vl, D, r, .16, 1., 1.15); add(wet, v, 0, .30); add(wet, np.stack([np.roll(v[0], ns(.031)), np.roll(v[1], ns(.047))])[::-1], 0, .12)
    y += .15 * _shepard(n, r, np.interp(t, [0, 6, 20, 30], [-.10, .03, .16, .75]), centre=520.) * E ** 1.3
    k = 2600; pr = np.cumsum(E ** 2.4); at = np.interp(r.uniform(0, pr[-1], k), pr, t); notes = np.array([587.3, 880, 1174.7, 1318.5, 1760, 1975.5, 2349.3]); st = np.zeros((2, n))
    for q, f in enumerate(notes): 
        for side in range(2): sel = at[(np.arange(k) % 14) == q * 2 + side]; tr = train(n, sel, np.exp(.6 * r.standard_normal(len(sel)))); st[side] += conv(tr, bank(f * np.array([.998, 1.002, 2.32]), [.5, .5, .2], [1, 1, .15], .6))[:n] * (587 / f) ** .5
    wet += .055 * st / (np.percentile(np.abs(st), 99.5) + 1e-9) * 1.6 * E
    fl = paint(n, lambda q, f: np.interp(q, t, E) ** 2 * (hump(f, 260 * 2 ** (2.6 * np.sin(TAU * .13 * q ** 1.35 / 3) ** 2), .5) + .30 * hump(f, 2200 * 2 ** (.7 * np.sin(q * 1.7)), .6)), r, 2, 1024) * (1 + .6 * wander(n, .5, 9, r, 2)); y += .20 * fl; y += .16 * cnoise(n, [(18, -6), (32, 0), (64, -1), (130, -11), (400, -34)], r, 2) * E * (1 + .5 * wander(n, .3, 4, r))
    pt = [6.5]
    while pt[-1] < 29.6: pt.append(pt[-1] + np.interp(pt[-1], [6, 18, 30], [2.0, 1.15, .42]))
    for a in pt[:-1]: add(y, stereo(boom(r, 36.7, .8, 1.4, .25, .02)), a, .16 + .30 * np.interp(a, t, E) ** 2)
    w = np.stack([conv(wet[i], space("gate", 2)[i])[:n] for i in range(2)]); y = y + .5 * wet + .72 * w; y = glue(y, amt=.2); y = tone(y, [(28, -5), (40, 0), (60, 0), (120, -1), (240, -3), (480, -5), (960, -8), (1900, -12), (3600, -19), (8000, -31), (15000, -46)], .45); y[:, -ns(.006):] *= np.linspace(1, 0, ns(.006)); y[:, :ns(.05)] *= np.linspace(0, 1, ns(.05)); return y
@cue("cross_silence", "gate", -46, 2, win=3., note="8 s. After the light: nothing. The ears ring, a heart that is not a heart, one breath.")
def cross_silence(c):
    r = rng(c["name"]); n = ns(8.); t = tt(n); y = np.zeros((2, n))
    for f, a in ((3135.96, .11), (3140.3, .07), (2093., .05)): y += pan(a * np.sin(TAU * f * t) * np.exp(-t / 1.7) * (1 + .2 * wander(n, .5, 3, r)), r.uniform(-.4, .4))
    for t0 in (1.3, 3.05, 4.9): add(y, stereo(boom(r, 41, .3, .7, .2, .04)), t0, .50); add(y, stereo(boom(r, 37, .24, .6, .2, .04)), t0 + .33, .30)
    y += .045 * cnoise(n, [(30, -4), (60, 0), (200, -8), (900, -20), (4000, -40)], r, 2) * np.interp(t, [0, 1, 7, 8], [0, 1, 1, .6]); br = paint(n, lambda q, f: (hump(f, 760, .7) + .4 * hump(f, 2100, .6)) * np.exp(-((q - 6.3) / .55) ** 2), r, 2, 1024); return y + .10 * br
@cue("cross_arrive", "gate", -14, 2, win=1., note="20 s. Release: another sun. The great chord opens from the ground up and is allowed to fade.", q=.6)
def cross_arrive(c):
    r = rng(c["name"]); D = Desk(21.); D.put(stereo(boom(r, 31, 2.6, 3.6, .7, .02)), .02, .9, .3); im = paint(ns(3.), lambda q, f: lowp(f, 200 + 7000 * np.exp(-q / .5), 9) * np.exp(-q / .8) * np.clip(q / .03, 0, 1), r, 2, 1024); D.put(im, 0, .16, .8)
    sh = lambda a, b, h, d: [(0, 0), (a, 1), (b, h), (d, 0)]
    for f, g, a, p in (("D1", .7, .25, 0), ("D2", .55, .3, -.3), ("A2", .45, .4, .3), ("D3", .40, .5, -.2), ("F#3", .30, .7, .25), ("A3", .28, .9, -.35)): D.put(horn(f, 9., r, .92, a, 5., 5, .22 if hz(f) < 90 else .08, sh(a + .5, 5., .55, 12.5)), .04, g * .62, .8, .3)
    for f, g, a in (("D2", .5, .5), ("A2", .45, .6), ("D3", .4, .8), ("A3", .4, 1.1), ("E4", .32, 1.6), ("F#4", .30, 2.1), ("A4", .26, 2.6), ("D5", .18, 3.2)): D.put(strings(f, 12., r, .85, a + .8, 6., 8, body="cello" if hz(f) < 200 else "viola", mute=.7), .1, g * .6, .8, .4)
    D.put(pad_air(["D3", "A3", "D4", "F#4", "A4", "E5"], 12, r, 1.6, 6., .7), .1, .34, .8, .5); D.put(voice([(1.2, "A4", 0), (2.4, "A4", .7), (4.2, "D5", .9), (6.2, "E5", .8), (8.2, "F#5", 1.), (10.6, "E5", .7), (12.6, "D5", .5), (15.5, "D5", 0)], 16., r, .14, 1., 1.12), .5, .30, .9, .8); D.put(sub("D1", 11, r, .4, 6.), 0, .50, 0)
    for i, (f, a) in enumerate((("D5", 1.0), ("A5", 1.9), ("E6", 2.9), ("F#6", 4.3), ("A6", 6.0), ("D6", 8.1), ("E6", 10.4), ("A5", 13.))): D.put(chime(f, r, .55, 4.5, .7 * np.sin(i * 2.1)), a, .42, .9, .9)
    y = glue(D.mix(hall=.75, far=.55), amt=.15); y = weight(y, 80, 2.2, .25); y = tone(y, [(28, -5), (38, 0), (60, 0), (120, -1), (240, -2), (480, -4), (960, -8), (1900, -13), (3600, -20), (8000, -32), (15000, -46)], .45); y[:, -ns(3.):] *= np.linspace(1, 0, ns(3.)) ** 1.4; return y

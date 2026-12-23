"""The jump, in five parts that butt against each other to the sample, and the side jets.

  jump_rise   9.00 s   the pull: everything climbs, the hull leans, no tail
  jump_go     2.00 s   the stretch: the floor drops away, light and pitch are drawn out, then a tenth of a second of nothing
  jump_tunnel 22.0 s   the blow it opens with, then the rush. Built for 16 s; the last 6 s hold at full height, so the stop may come late
  jump_stop   5.0 s    a wall. Then only ears and metal
  jump_arrive 17.0 s   another sun, softly

The chords walk D minor, B flat, G minor, A and stop there, unanswered. jump_arrive answers in D major.
"""
from audio_mech import *
from audio_play import *
from audio_gate import _shepard, _backwards
from audio_flight import finished

GROUND = [(24, -8), (34, -1), (52, 0), (90, 0), (170, -2), (340, -4), (680, -7), (1300, -11), (2600, -17), (5000, -26), (10000, -40), (17000, -56)]
def _cuts(y, a=.004, b=.004):
    """Straight edges that do not click, for parts that meet."""
    i, j = ns(a), ns(b); y[:, :i] *= np.linspace(0, 1, i); y[:, -j:] *= np.linspace(1, 0, j); return y
def _tones(n, freqs, amps, r, bend, rough=.0016, bright=None):
    """A stack of low tones on one moving pitch: bend is a curve that multiplies all of them."""
    y = np.zeros((2, n)); wob = 1 + rough * wander(n, .4, 4, r); base = np.cumsum(bend * wob) / SR
    for i, (f, a) in enumerate(zip(freqs, amps)):
        ph = TAU * f * base + r.uniform(0, 6); b = np.zeros(n) if bright is None else bright
        v = np.sin(ph) + .45 * np.sin(2 * ph + 1) * (.3 + .7 * b) + .32 * np.sin(3 * ph + 2) * b + .2 * np.sin(5 * ph + 1) * b ** 2; y += pan(a * v * (1 + .25 * wander(n, .4, 5, r)), (0 if f < 90 else .45) * (-1) ** i)
    return y
def _hull(n, r, load):
    """Great plates leaning on each other; load is a curve 0..1."""
    big = shell(6, .05, r, 14, 1200, (1.6, .010)); f = slips(n, 9 + 34 * load, r, .14) * np.maximum(load - .25, 0) ** 1.4; return unit(conv(conv(f, pulse(.0022)), bank(*big, 1.6))[:n])

@cue("jump_rise", "gate", -14.5, 2, win=.4, note="9.00 s exactly. The gate takes hold: a pull that climbs, a beat that gathers, the hull leaning in. Ends at full height with no tail; `jump_go` follows.", q=.6, part=True)
def jump_rise(c):
    r = rng(c["name"]); D = 9.; n = ns(D); t = tt(n); c["exact"] = True; u = t / D; E = .035 + .965 * u ** 2.3; y = np.zeros((2, n))
    y += .30 * _tones(n, [36.7, 55, 73.4, 110, 146.8, 220, 293.7], [1, .8, .75, .5, .4, .26, .16], r, 2 ** (.95 * u ** 2.1), bright=u ** 1.4) * E
    y += .26 * _shepard(n, r, .05 + .62 * u ** 2.6, centre=300.) * E ** 1.15
    # the beat: a slow stroke that gathers until it is a growl
    rate = .9 * 2 ** (3.55 * u ** 1.25); ph = np.cumsum(rate) / SR; k = int(ph[-1]); at = np.interp(np.arange(k) + .35, ph, t); amp = np.interp(at, t, .28 + .72 * u ** 1.2) * np.interp(at, [0, 7, 9], [1, .8, .42]); h = boom(r, 41, .34, .8, .3, .012); y += .52 * stereo(conv(train(n, at, amp), h)[:n])
    # what is drawn in with the ship: mid-weight air, never a hiss
    air = paint(n, lambda q, f: hump(f, 95 * 2 ** (3.3 * np.clip(q / D, 0, 1) ** 1.5), .95) * np.clip(q / D, 0, 1) ** 2.2, r, 2, 1024) * (1 + .45 * wander(n, 2.5, 15, r, 2)); y += .30 * air
    y += .10 * stereo(_hull(n, r, u ** 1.3)) * E ** .6
    pane = bank(*plate(2.4, 1.6, .05, r, 2600, (3, .006), c=5500), 1.6); sing = cnoise(n, [(150, -4), (600, 0), (2000, -8), (5000, -26)], r, 2) * u ** 3; y += .10 * np.stack([unit(conv(sing[i], pane)[:n]) for i in range(2)]) * u ** 2.5
    lo = cnoise(n, [(18, -7), (30, 0), (58, -1), (120, -11), (400, -34)], r, 2); y += .26 * (.5 * lo + .5 * lo.mean(0)) * E * (1 + .5 * wander(n, 4, 12, r))
    # the last three seconds are also heard backwards from the blow to come
    hit = conv(np.concatenate([[1.], np.zeros(ns(.6))]), pulse(.004)); rv = _backwards(np.concatenate([hit, np.zeros(8)]), "gate", ns(3.4)); add(y, rv / np.abs(rv).max() * np.linspace(0, 1, ns(3.4)) ** 1.3, D - 3.4, .34)
    y = weight(sat(y * .85, 1.25), 85, 2.4, .35); return _cuts(tone(y, GROUND, .35), .02, .003)

@cue("jump_go", "gate", -15.5, 2, win=.4, note="2.00 s exactly. The stretch: weight drops out from under it, everything is drawn upward and thin, then 0.10 s of nothing. Then `jump_tunnel`: the blow is its first sample.", q=.6, part=True)
def jump_go(c):
    r = rng(c["name"]); D = 2.; T1 = 1.90; n = ns(D); t = tt(n); c["exact"] = True; u = np.clip(t / T1, 0, 1); live = (t < T1) * 1.; y = np.zeros((2, n)); bend = 2 ** (.95 + 2.6 * u ** 2.6)
    fade = np.interp(t, [0, .45, 1.1, 1.80, 1.88, 1.90, 2], [1, .70, .62, 1.30, .9, 0, 0])
    y += .34 * _tones(n, [73.4, 110, 146.8, 220, 293.7], [.5, .6, .8, .6, .5], r, bend, .001, bright=.9 - .5 * u) * fade * np.interp(t, [0, .25, 2], [1, .85, .8])
    y += .30 * _tones(n, [36.7, 55], [1, .7], r, 2 ** (.95 - 1.1 * u), .001, bright=.3 * u) * np.interp(t, [0, .5, 1.1], [1, .25, 0])      # the floor
    ws = paint(n, lambda q, f: hump(f, 720 * 2 ** (2.0 * np.clip(q / T1, 0, 1) ** 2), .6) * np.interp(q, [0, .3, 1.2, 1.84, 1.9], [.35, .22, .5, 1.5, 0]), r, 2, 512); y += .22 * ws * (1 + .3 * wander(n, 6, 30, r, 2))
    # threads of light passing: fine glass tones that start together and are pulled apart
    for i in range(14): f = 440 * 2 ** (i / 7 + r.uniform(-.02, .02)); q = 2 ** (r.uniform(.6, 2.2) * u ** 2.2); ph = TAU * f * np.cumsum(q) / SR; y += pan(np.sin(ph) * (.10 / (1 + .18 * i)) * fade * smooth(t / .3), np.clip((i - 6.5) / 7, -1, 1))
    y += .12 * stereo(_hull(n, r, 1 - .6 * u)) * np.interp(t, [0, 1.2, 1.7], [1, .6, 0]); y *= live
    y[:, ns(T1 - .012):ns(T1)] *= np.linspace(1, 0, ns(T1) - ns(T1 - .012)); return _cuts(tone(y, [(30, -8), (60, -3), (120, 0), (400, 0), (900, -2), (1800, -5), (3600, -11), (7000, -22), (14000, -40)], .35), .003, .003)

def _streaks(n, r, dens, lo=170, hi=900):
    """Things that go by: each comes from ahead, falls in pitch as it passes and leaves to one side."""
    y = np.zeros((2, n)); T = n / SR; k = r.poisson(np.mean(dens) * T); p = np.cumsum(dens); at = np.interp(np.sort(r.uniform(0, p[-1], k)), p, tt(n))
    for a in at:
        d = r.uniform(.45, 1.25); m = ns(d); q = tt(m) / d; f0 = np.exp(r.uniform(np.log(lo), np.log(hi))); side = r.choice([-1, 1]); e = np.where(q < .55, (q / .55) ** 2.6, np.exp(-(q - .55) / .11)); dop = 2 ** (.42 * (1 - np.tanh((q - .55) / .10)) / 2 - .2)
        x = cnoise(m, [(40, 0), (12000, 0)], r); fr = tvf(x, lambda z, f, f0=f0, d=d: hump(f, f0 * 2 ** (.42 * (1 - np.tanh((np.clip(z / d, 0, 1) - .55) / .10)) / 2 - .2), .20), 512); fr = unit(fr) * .8 + .5 * np.sin(TAU * np.cumsum(f0 * dop) / SR)
        w = np.clip((q - .25) / .45, 0, 1) * side * r.uniform(.6, 1.); g = e * r.uniform(.35, 1.) * (300 / f0) ** .35; i = ns(a); j = min(m, n - i)
        if j > 8: y[0, i:i + j] += (fr * g * np.cos((w + 1) * np.pi / 4))[:j]; y[1, i:i + j] += (fr * g * np.sin((w + 1) * np.pi / 4))[:j]
    return y

@cue("jump_tunnel", "gate", -13.5, 2, win=3., note="22 s, built for 16. Opens with the blow, then a rush with weight that keeps gathering; from 16 s on it holds at full height, so the stop can come when the picture is ready. End it by playing `jump_stop` and fading this out in 0.05 s.", q=.6, part=True)
def jump_tunnel(c):
    r = rng(c["name"]); D = 22.; n = ns(D); t = tt(n); c["exact"] = True; E = np.interp(t, [0, .5, 2.2, 4.5, 8, 12, 15.4, 16.2, 22], [.62, .56, .36, .38, .54, .76, 1.0, 1.05, 1.05]); y = np.zeros((2, n)); wet = np.zeros((2, n)); B = np.zeros((2, n))
    # the blow
    add(B, stereo(boom(r, 27, 2.0, 2.8, .8, .014)), 0, 1.2); add(B, np.stack([boom(r, f, 1.1, 2., .5, .008) for f in (49, 52)]), .004, .75); add(B, inroom(clunk(r, 13, .0009, .012, .5, 1.6, low=1.), "vast", -3, 2)[:, :ns(6)], 0, .50)
    im = paint(ns(2.4), lambda q, f: lowp(f, 130 + 5200 * np.exp(-q / .16), 9) * highp(f, 34, 12) * (np.exp(-q / .30) + .25 * np.exp(-q / .9)), r, 2, 1024); add(B, im / np.abs(im).max(), 0, 1.15); B = weight(sat(B * .62, 1.15), 85, 2.4, .4)
    # the rush: low and wide, it flutters against the hull and never settles
    fl = 1 + .40 * wander(n, 2.2, 9, r) + .28 * wander(n, 7, 23, r); lo = cnoise(n, [(20, -9), (34, -1), (58, 0), (105, -2), (190, -8), (420, -22), (1100, -46)], r, 2); lo = .55 * lo + .6 * lo.mean(0); y += .36 * unit(lo * fl) * E
    mid = tvf(cnoise(n, [(70, -8), (160, 0), (420, -2), (1000, -8), (2400, -18), (6000, -36)], r, 2), lambda q, f: hump(f, 260 * 2 ** (.75 * np.sin(TAU * q / 5.3) + .35 * np.sin(TAU * q / 1.83 + 1)), 1.0) * .8 + .2, 1024) * (1 + .5 * wander(n, 3, 17, r, 2)); y += .22 * unit(mid) * E ** 1.2
    y += .24 * unit(_streaks(n, r, np.interp(t, [0, 1, 8, 16, 22], [2, 4, 5.5, 9, 9]))) * E ** 1.3
    am = np.sin(np.pi * np.cumsum(np.interp(t, [0, 16, 22], [5.4, 8.2, 8.2])) / SR) ** 2; y += .20 * _tones(n, [36.7, 73.4, 110], [1, .6, .35], r, np.interp(t, [0, 13, 16, 22], [1, 1, 1.0595, 1.0595]), .003, bright=.55 + .3 * wander(n, .1, .8, r)) * (.55 + .45 * am) * E
    # the chords, far inside it
    ch = [(0., ["D2", "A2", "D3", "F3", "A3"]), (4.6, ["Bb1", "F2", "D3", "F3", "Bb3"]), (8.6, ["G1", "D2", "Bb2", "G3", "D4"]), (12.2, ["A1", "E2", "A2", "D3", "E3", "A3", "E4"])]
    for i, (t0, f_) in enumerate(ch):
        d = (ch[i + 1][0] if i + 1 < len(ch) else D + .4) - t0; g = np.interp(t0 + d / 2, t, E)
        for j, f in enumerate(f_): add(wet, strings(f, d + .2, r, .55 + .4 * g, .9 if i else .25, 1.6, 6, body="cello" if hz(f) < 190 else "viola", mute=.7), max(0, t0 - .35), .22 * g / (1 + .22 * j))
        add(wet, horn(f_[0], d - .3, r, .5 + .4 * g, .5, 1.2, 4, .3), t0, .34 * g); add(wet, horn(f_[1], d - .3, r, .45 + .4 * g, .6, 1.2, 3, .2), t0, .22 * g); add(y, sub(f_[0], d, r, .5, 1.), t0, .22 * g)
    a = 2.6
    while a < 21.3: add(y, stereo(boom(r, r.uniform(36, 46), .7, 1.2, .3, .016)), a, r.uniform(.12, .36) * (.5 + .8 * np.interp(a, t, E) ** 2)); a += r.uniform(.45, 2.1) * np.interp(a, [0, 12, 16], [1.3, .9, .6])      # it strikes the hull, never in time
    pn = [bank(*plate(r.uniform(.6, 1.4), r.uniform(.4, .9), .004, r, 2600, (22, .014)), .4) for _ in range(2)]; ex = cnoise(n, [(200, -10), (700, 0), (1800, -9), (5000, -30)], r, 2) * np.maximum(fl - 1.2, 0) ** 1.3; y += .05 * np.stack([unit(conv(ex[i], pn[i])[:n]) for i in range(2)]) * E
    w = np.stack([conv(wet[i], space("gate", 2)[i])[:n] for i in range(2)]); y = y + .55 * wet + .50 * w; y = glue(weight(sat(y * .75, 1.15), 85, 2.4, .35), amt=.08); y = tone(y, GROUND, .45); y = y / rms(y[:, ns(13.):ns(16.)]) * .17 + B * .62; return _cuts(y, .0008, .004)

@cue("jump_pass", "gate", -13.5, 2, win=.4, note="The whole crossing in one file: the pull (to 9.00 s), the stretch (to 11.00 s), the blow and the tunnel, 22 s of it, built for 16. End it by playing `jump_stop` and fading this out in 0.05 s.", q=.6)
def jump_pass(c):
    c["raw"] = c["exact"] = True; a, b, d = (finished(k) for k in ("jump_rise", "jump_go", "jump_tunnel")); e, m = ns(.004), ns(.09); k = np.linspace(0, np.pi / 2, m); a = a[:, :-e]; b = np.concatenate([b, np.zeros((2, e))], 1)
    b[:, :m] = b[:, :m] * np.sin(k) ** 2 + a[:, -m:][:, ::-1] * np.cos(k) ** 2      # the pull lets go within a tenth of a second instead of breaking off: its own end, mirrored
    return np.concatenate([a, b, d], 1)

@cue("jump_stop", "gate", -12.5, 2, win=.4, note="5 s. A wall: the whole ship stops at once. Dead in a third of a second; after that a thin ring in the ears and three ticks of metal. Leave 2 to 3 s before `jump_arrive`.", q=.6)
def jump_stop(c):
    r = rng(c["name"]); n = ns(5.); t = tt(n); y = np.zeros((2, n)); add(y, stereo(boom(r, 25, .85, 1.6, .9, .012)), .012, 1.2); add(y, np.stack([boom(r, f, .5, 1., .5, .006) for f in (52, 55)]), .012, .6); add(y, stereo(clunk(r, 15, .0008, .010, .24, .9, low=.8)), .010, .55)
    im = paint(ns(.5), lambda q, f: lowp(f, 160 + 6500 * np.exp(-q / .035), 9) * np.exp(-q / .075), r, 2, 512); add(y, im / np.abs(im).max(), .008, .9)
    suck = paint(ns(.02), lambda q, f: hump(f, 300, 1.5), r, 2, 256); add(y, suck / np.abs(suck).max() * np.linspace(0, 1, ns(.02)) ** 2, 0, .25)
    gl = conv(pulse(.0005), bank(*plate(2.6, 1.7, .05, r, 4200, (11, .012), c=5500), .8)); add(y, stereo(top(gl)), .012, .22); y *= np.interp(t, [0, .30, .55, 5], [1, 1, .55, .55])
    for f, a in ((2637., .010), (2637.8, .007), (1975.5, .004)): y += pan(a * np.sin(TAU * f * t) * np.exp(-t / 1.15) * smooth((t - .15) / .4), r.uniform(-.4, .4))
    tk = conv(pulse(.0007), bank(*join(plate(1.8, 1.2, .02, r, 3800, (9, .011)), shell(1.6, .03, r, 3, 1800, (6, .01))), 1.)); tk = top(tk)
    for a, g, p in ((1.25, .030, -.5), (2.05, .020, .6), (3.35, .014, .1)): add(y, pan(tk, p), a, g)
    return hp(y, 20, 2)

@cue("jump_arrive", "gate", -17, 2, win=1., note="17 s. Another sun. A chord opens from the ground up in D major, the four notes answer in glass, and it lets go. Quiet enough to speak over from 8 s.", q=.6)
def jump_arrive(c):
    r = rng(c["name"]); D = Desk(18.); sh = lambda a, b, h, d: [(0, 0), (a, 1), (b, h), (d, 0)]
    for f, g, a in (("D2", .5, 1.6), ("A2", .46, 2.0), ("D3", .42, 2.6), ("F#3", .30, 3.2), ("A3", .36, 3.4), ("E4", .24, 4.2), ("F#4", .24, 4.6), ("A4", .18, 5.0)): D.put(strings(f, 9.5, r, .7, a, 5.5, 8, body="cello" if hz(f) < 200 else "viola", mute=.8), .05, g * .62, .8, .45)
    for f, g, a, p in (("D2", .5, .9, -.25), ("A2", .34, 1.3, .3), ("D3", .26, 1.8, 0)): D.put(horn(f, 7., r, .62, a, 5., 4, .06, sh(a + 1.2, 5.4, .5, 11.5)), .15, g * .55, .8, .4)
    D.put(pad_air(["D3", "A3", "D4", "F#4", "A4", "E5"], 10, r, 2.4, 6., .7), .1, .30, .8, .6); D.put(sub("D1", 8, r, 1.2, 6.), 0, .40, 0)
    for f, a, v, p in (("D5", 1.5, .55, -.35), ("E5", 2.35, .5, .3), ("A5", 3.2, .62, -.1), ("F#5", 4.35, .62, .2), ("A5", 7.4, .34, .5), ("D6", 8.5, .30, -.5), ("E6", 10.6, .22, .1)): D.put(chime(f, r, v, 4.8, p), a, .55, .9, .9)
    D.put(voice([(2.6, "A4", 0), (4., "A4", .5), (5.6, "F#5", .75), (8.2, "E5", .5), (10.2, "D5", .4), (13., "D5", 0)], 13.5, r, .14, 1., 1.05), .5, .20, .9, .9)
    y = glue(D.mix(hall=.8, far=.6), amt=.12); y = tone(y, [(30, -7), (42, -1), (75, 0), (150, -1), (300, -2), (600, -4), (1200, -8), (2400, -13), (4800, -22), (9000, -34), (16000, -50)], .4); y *= np.interp(tt(y.shape[1]), [0, 1.2, 3., 4.6, 6.2, 9., 12., 18.], [.16, .34, .74, 1., 1., .62, .40, .30]); y[:, -ns(4.):] *= np.linspace(1, 0, ns(4.)) ** 1.6; return y

@cue("jet_side", "flight", -17, 2, takes=3, win=.1, note="A side jet fires for a third of a second: valve, a dry thump in the hull, a hiss that is shut off. For turning the ship; leave 0.35 s or more between two, and pan or pitch them a little.")
def jet_side(c):
    r = rng(c["name"]); d = (.30, .22, .40)[c["take"] - 1]; p = (-.45, .45, .2)[c["take"] - 1]; y = np.zeros(ns(d + .75)); m = ns(d + .10)
    add(y, clunk(r, 1.8, .0006, .0025, .05, .22, low=.3), .0, .34); add(y, boom(r, r.uniform(50, 57), .20, .6, .35, .007), .018, 1.); add(y, boom(r, 96, .10, .3, .3, .004), .018, .35)
    fl = paint(m, lambda q, f: np.where(q < d, np.minimum(q / .006, 1) * (.75 + .6 * np.exp(-q / .05)), np.exp(-(q - d) / .022)) * (hump(f, 330, 1.2) + .62 * hump(f, 1250, 1.) + .26 * hump(f, 3200, .8)), r, 1, 256) * (1 + .35 * wander(m, 14, 60, r)); add(y, top(fl), .018, .60)
    add(y, clunk(r, 1.3, .0006, .002, .05, .2, low=.4), .018 + d, .30); y = weight(top(y), 90, 2.4, .35); y = tone(y, [(40, -7), (62, 0), (120, 0), (260, -3), (520, -5), (1100, -8), (2200, -12), (4200, -19), (8000, -31), (15000, -48)], .5)
    return pad(pan(y, p), .25) + dbg(-15) * conv(y, space("deep", 2))[:, :len(y) + ns(.25)]

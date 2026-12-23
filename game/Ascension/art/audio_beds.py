"""Beds: what each part of the ship sounds like when nothing happens. Stereo, 30 s, joined on a circle.
The structure's low modes lean towards D and A, so the ship and its music share one ground note."""
from audio_lib import *

DARK = [(30, -5), (45, -2), (75, 0), (130, -1), (260, -5), (550, -11), (1200, -19), (2500, -30), (5000, -41), (10000, -52), (17000, -64)]
def _hull(r, lo=1., t=1.):
    f = np.array([24.6, 31.2, 36.7, 43.9, 55, 61.8, 73.4, 84.1, 97, 110, 127, 146.8, 171, 196, 220, 262, 311, 367, 440]) * lo; f = f * (1 + .006 * r.standard_normal(len(f)))
    a = np.array([.5, .6, 1, .55, .95, .4, .8, .35, .4, .62, .3, .42, .2, .22, .3, .16, .12, .12, .1]); return f, t * 9 * (36 / f) ** .45, a
def _air(n, r, pts, move=.3, ch=2):
    g = 1 + move * wander(n, .05, .4, r, ch); return unit(cnoise(n, pts, r, ch) * g)
def _far(n, r, rate, lo, hi, room="hall", t60=.05, ch=2, spread=1.):
    """Small events a long way off, arriving only as room."""
    k = 5; y = np.zeros((ch, n))
    for i in range(k):
        h = bank(np.exp(r.uniform(np.log(lo), np.log(hi), 12)), t60 * r.uniform(.5, 1.6, 12), r.standard_normal(12), .3); dens = .5 + .5 * wander(n, .05, .3, r)
        tr = swarm(n, r, int(rate * n / SR / k / 5), 5, (.03, .3), spread, .25, dens); x = cconv(cconv(tr, h), pulse(.0008)); p = .8 * wander(n, .04, .2, r); y += np.vstack([x * np.sqrt(.5 - p / 2), x * np.sqrt(.5 + p / 2)])
    return unit(cconv(y, space(room, ch)))
def _calls(n, r, count, f=(74, 150), room="vast", ch=2):
    """Far machines shifting their load: low tones that lean up or down and are gone. Whole-ship distance."""
    y = np.zeros((ch, n)); at = (np.arange(count) + r.uniform(-.25, .25, count)) / count * n / SR
    for t0 in at:
        d = r.uniform(3, 5.5); m = ns(d); f0 = np.exp(r.uniform(*np.log(f))); g = 2 ** (r.uniform(.12, .42) * r.choice([-1, 1]) * smooth(tt(m) / d) + .01 * wander(m, .5, 3, r)); ph = TAU * np.cumsum(f0 * g) / SR
        v = sum(a * np.sin(h * ph + r.uniform(0, 6)) * (1 + .4 * wander(m, 2, 11, r)) for h, a in ((1, 1), (2, .5), (3, .34), (4, .15), (5, .1), (7, .05))) * np.sin(np.pi * tt(m) / d) ** 1.5; addc(y, pan(v, r.uniform(-.7, .7)), t0, r.uniform(.4, 1))
    return unit(cconv(y, space(room, ch)))
def _breaths(n, r, k, rise=.42, sharp=1.6, jit=.09):
    """k uneven breaths round the loop, 0..1."""
    e = np.sort(np.arange(k) + r.uniform(-jit, jit, k)) / k * n / SR; dur = n / SR; t = tt(n); y = np.zeros(n)
    for i in range(k):
        a = e[i]; L = (e[(i + 1) % k] - a) % dur; q = ((t - a) % dur) / L; w = np.where(q < rise, smooth(q / rise), smooth((1 - q) / (1 - rise))) * (q < 1); y = np.maximum(y, w ** sharp * r.uniform(.72, 1))
    return y

@cue("bed_spine", "bed", -27, 2, True, note="The middle of the ship. A town-sized machine thinking: deep structure, slow air, far-off work.")
def bed_spine(c):
    r = rng(c["name"]); n = loopn(29.8); b = _breaths(n, r, 4)
    y = drone(n, _hull(r), r, 2, ((20, 0), (400, -6))) * (1 + .22 * wander(n, .04, .25, r, 2))
    y += .42 * _air(n, r, [(20, -30), (60, -8), (160, 0), (420, -5), (1000, -13), (3000, -26), (9000, -44)], .28)
    y += .33 * unit(cnoise(n, [(20, -20), (36, 0), (90, -3), (200, -14), (360, -11), (700, -24), (4000, -60)], r, 2) * (.12 + b))
    y += .23 * _far(n, r, 60, 480, 2300) + .15 * _far(n, r, 5, 140, 700, "vast", .25) + .22 * _calls(n, r, 4)
    for f0, g in ((220, .06), (330, .034), (440, .026)):      # the air itself nearly on a note
        y += g * np.stack([drone(n, (f0 * q * np.array([.991, 1., 1.008]), .8, np.ones(3)), r) for q in (.998, 1.003)]) * (.25 + .75 * np.clip(wander(n, .04, .16, r) + .2, 0, 1))
    return tone(y, DARK, .55, circ=True)

@cue("bed_flank", "bed", -29, 2, True, note="Port and starboard paths. Nearer the hull: thinner, colder, moving air, space on the other side.")
def bed_flank(c):
    r = rng(c["name"]); n = loopn(29.8)
    y = .8 * drone(n, _hull(r, 1.09, .7), r, 2, ((20, 2), (400, -8)))
    y += .6 * _air(n, r, [(20, -30), (90, -8), (220, 0), (480, -2), (900, -9), (2500, -19), (7000, -34), (15000, -50)], .35)
    for f0, w in ((392, .10), (587, .055)):     # ducts that nearly sing
        y += w * np.stack([drone(n, (f0 * q * np.array([.988, 1.0, 1.011]), .5, np.ones(3)), r) for q in (1, 1.004)]) * (.35 + .65 * np.clip(wander(n, .05, .22, r), 0, 1))
    y += .075 * _far(n, r, 9, 900, 4200, "tube", .06) + .11 * _far(n, r, 3, 120, 520, "vast", .3) + .15 * _calls(n, r, 3, (110, 240))
    return tone(y, [(30, -7), (50, -3), (90, -1), (180, -1), (420, -6), (900, -13), (2000, -22), (5000, -34), (10000, -45), (17000, -58)], .7, circ=True)

@cue("bed_core", "bed", -25, 2, True, note="The crossings over the deep machinery. Something the size of a building turns below the grate.")
def bed_core(c):
    r = rng(c["name"]); n = loopn(29.8); b = _breaths(n, r, 5, .4, 1.5, .30); b2 = _breaths(n, r, 4, .55, 1.4, .25)
    y = drone(n, _hull(r, .97, 1.2), r, 2, ((20, 3), (300, -6)))
    y += .75 * unit(cnoise(n, [(20, -8), (34, 0), (80, -2), (170, -12), (500, -30), (4000, -70)], r, 2) * (.18 + b))
    turn = unit(cnoise(n, [(60, -30), (180, -4), (330, 0), (700, -8), (1800, -22), (6000, -50)], r) * np.roll(b, ns(.35)) ** 2); y += .22 * unit(cconv(turn, space("vast", 2)))
    y += .26 * unit(cconv(harm(n, 49, [-4, 0, -9, -12, -15, -18, -24], r, .3) * (.5 + .5 * b2), space("deep", 2)))
    h = conv(pulse(.006), bank(*join(shell(2.6, .02, r, 5, 900, (3, .008)), plate(3, 2, .03, r, 900, (4, .01))), 2.)); hits = train(n, (np.arange(5) + r.uniform(-.35, .35, 5)) / 5 * n / SR + .9, r.uniform(.2, 1, 5), True)
    y += .17 * unit(cconv(cconv(hits, h), space("vast", 2))) + .13 * _far(n, r, 40, 300, 1800, "deep") + .22 * _calls(n, r, 5, (48, 110))
    return tone(y, [(28, -3), (42, 0), (75, 0), (130, -1), (260, -5), (550, -10), (1200, -17), (2500, -27), (5000, -39), (10000, -51), (17000, -64)], .65, circ=True)

@cue("bed_bridge", "bed", -35, 2, True, note="Almost silence: still air, and glass that is touched by nothing and still sings a little.")
def bed_bridge(c):
    r = rng(c["name"]); n = loopn(29.8)
    y = .8 * _air(n, r, [(20, -14), (45, -4), (120, 0), (300, -4), (800, -10), (2500, -18), (6000, -27), (12000, -38), (18000, -55)], .22)
    y += .8 * drone(n, (np.array([36.7, 55, 73.4, 110]), 9., np.array([1, .7, .4, .15])), r, 2, together=.7)
    for f0, g in ((587.3, .26), (880, .22), (1318.5, .12), (1760, .07), (2349, .03)):
        pair = np.stack([drone(n, (f0 * np.array([1, 1.0011 + .0006 * k]) * (1 + .0007 * r.standard_normal()), 5., np.array([1, .8])), r) for k in range(2)]); y += g * pair * (.15 + .85 * np.clip(wander(n, .04, .14, r) + .25, 0, 1.2)) 
    return y

@cue("bed_cabin", "bed", -39, 2, True, note="Hush. The door shuts and the ship falls away; what is left comes through the floor.")
def bed_cabin(c):
    r = rng(c["name"]); n = loopn(29.8)
    y = drone(n, (np.array([36.7, 48.6, 55, 73.4, 91, 110, 146.8]), np.array([8, 6, 7, 5, 3, 4, 3.]), np.array([.8, .4, 1, .8, .25, .4, .16])), r, 2, together=.75) * (1 + .15 * wander(n, .05, .2, r))
    y += .3 * _air(n, r, [(20, -30), (70, -6), (160, 0), (320, -5), (700, -14), (2000, -26), (6000, -36), (14000, -46)], .16)
    return y

@cue("bed_grove_empty", "bed", -31, 2, True, note="A hollow thirty metres wide with nothing alive in it. Air, distance, a drip.")
def bed_grove_empty(c):
    r = rng(c["name"]); n = loopn(29.8); w = _breaths(n, r, 3, .5)
    y = .7 * drone(n, _hull(r, .92, .8), r, 2, ((20, 0), (300, -10)))
    air = cnoise(n, [(20, -20), (50, -4), (110, 0), (240, -4), (520, -8), (1200, -17), (3500, -32), (10000, -55)], r, 2) * (.55 + .45 * w); y += .8 * unit(air + .8 * unit(cconv(air.mean(0), space("hall", 2))))
    y += .08 * np.stack([drone(n, (np.array([146.8, 220, 293.7]) * q, 3., np.array([1, .6, .25])), r) for q in (1, 1.003)]) * (.3 + .7 * w)
    d = np.zeros(n)
    for t0, f0 in ((4.1, 910), (13.7, 740), (15.0, 1180), (24.6, 830)):
        m = ns(.09); t = tt(m); addc(d, np.sin(TAU * f0 * (t + 2.6 * t * t)) * np.exp(-t * 60) * np.minimum(t * 900, 1), t0 + r.uniform(-.4, .4), r.uniform(.4, 1))
    y += .11 * unit(cconv(d, space("hall", 2)) + .25 * d) ; return tone(y, [(30, -6), (50, -2), (90, 0), (180, -2), (400, -7), (900, -13), (2000, -21), (5000, -34), (10000, -47), (17000, -60)], .6, circ=True)

@cue("bed_grove_alive", "bed", -28, 2, True, note="The same hollow with leaves, water and small living things that answer each other.")
def bed_grove_alive(c):
    r = rng(c["name"]); n = loopn(29.8); gust = .28 + .72 * smooth(.5 + .55 * wander(n, .04, .22, r)) ; g2 = np.roll(gust, ns(1.3))
    y = .4 * drone(n, _hull(r, .92, .8), r, 2, ((20, 0), (300, -10)))
    y += .42 * unit(cnoise(n, [(20, -20), (70, -4), (150, 0), (350, -3), (800, -9), (2000, -20), (8000, -44)], r, 2) * np.stack([gust, g2]))
    flut = 1 + .5 * wander(n, 5, 19, r, 2); leaves = cnoise(n, [(300, -40), (900, -14), (2100, -2), (3600, 0), (6000, -4), (10000, -13), (16000, -30)], r, 2) * flut * np.stack([gust, g2]) ** 1.7
    k = int(260 * n / SR); hl = bank(r.uniform(1500, 6500, 16), r.uniform(.006, .02, 16), r.standard_normal(16), .04); pr = np.cumsum(gust ** 2); at = np.interp(r.uniform(0, pr[-1], k), pr, tt(n))
    tick = np.stack([cconv(train(n, at[i::2], np.exp(.8 * r.standard_normal(len(at[i::2]))), True), hl) for i in range(2)]); y += .115 * unit(leaves) + .06 * unit(tick)
    wat = bubbles(n, 85, r, 420, 2600, True) ; wat2 = bubbles(n, 60, r, 380, 2100, True); st = np.stack([wat + .4 * wat2, wat2 + .4 * wat]); y += .23 * unit(st + 1.1 * cconv(st, space("hall", 2)))
    life = np.zeros((2, n)); call = [(293.7, 3), (440, 2), (587.3, 4), (392, 2), (659.3, 3)]
    for i in range(17):      # small throats: a few soft pulses each, called and answered
        f0, kk = call[r.integers(0, 5)]; t0 = r.uniform(0, n / SR); p = r.uniform(-.8, .8); gap = r.uniform(.09, .17)
        for j in range(kk):
            m = ns(.11); t = tt(m); f = f0 * (1 + .05 * j) * (1 + .1 * np.exp(-t / .02)); v = (np.sin(TAU * np.cumsum(f) / SR) + .3 * np.sin(2 * TAU * np.cumsum(f) / SR) + .1 * np.sin(3 * TAU * np.cumsum(f) / SR)) * np.sin(np.pi * t / t[-1]) ** 1.6
            addc(life, pan(v, p), t0 + j * gap, r.uniform(.25, .8)); 
            if r.random() < .3: addc(life, pan(v, -p * .8), t0 + kk * gap + .5 + j * gap, .3)
    y += .17 * unit(.5 * life + 1.4 * cconv(life, space("hall", 2)))
    trill = cnoise(n, [(2500, -40), (3900, 0), (4300, 0), (6000, -40)], r, 2) * (np.maximum(0, np.sin(TAU * float(snap(27, n)) * tt(n))) ** 2 * np.clip(wander(n, .1, .5, r, 2) - .1, 0, 1)); y += .026 * unit(trill)
    return tone(y, [(30, -9), (60, -4), (110, -1), (220, 0), (450, -4), (900, -8), (1800, -12), (3200, -14), (5000, -19), (9000, -30), (16000, -46)], .5, circ=True)

@cue("bed_pod", "bed", -31, 2, True, note="Inside the pod: a small warm shell, a pump like a slow heart, ice moving on the glass.")
def bed_pod(c):
    r = rng(c["name"]); n = loopn(29.8); dur = n / SR; y = np.zeros(n)
    y += .5 * drone(n, (np.array([48, 73.4, 96, 110, 146.8, 205, 310]), 2.2, np.array([1, .9, .5, .5, .3, .14, .08])), r)
    beat = np.arange(26) * dur / 26 + r.uniform(-.02, .02, 26); th = conv(pulse(.03), bank([44, 61, 92, 137], [.22, .18, .12, .08], [1, .8, .4, .2], .5)); p1 = cconv(train(n, beat, r.uniform(.8, 1, 26), True), th) + .55 * cconv(train(n, beat + .27, r.uniform(.8, 1, 26), True), th)
    y += .5 * unit(p1); b = _breaths(n, r, 6, .38, 1.2); reg = cnoise(n, [(80, -30), (240, -6), (520, 0), (1100, -4), (2600, -15), (7000, -36)], r) * (.1 + b); y += .24 * unit(reg)
    vh = bank([420, 910, 1630, 2480], [.03, .02, .014, .01], [1, .7, .5, .3], .08); y += .05 * unit(cconv(train(n, beat + .24, r.uniform(.5, 1, 26), True), vh))
    ih = bank(np.exp(r.uniform(np.log(1900), np.log(7000), 20)), r.uniform(.01, .05, 20), r.standard_normal(20), .1); y += .035 * unit(cconv(swarm(n, r, 26, 3, (.008, .09), 1., .4), conv(pulse(.0002), ih)))
    y = stereo(y) + .55 * cconv(y, space("pod", 2)); return tone(y, [(30, -9), (48, -2), (80, 0), (150, -3), (320, -8), (700, -14), (1500, -21), (3000, -29), (6000, -39), (12000, -54)], .6, circ=True)

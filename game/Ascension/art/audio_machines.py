"""Machine loops, one per kind of stop. Mono, placed in the world, joined on a circle."""
from audio_lib import *
from audio_beds import _breaths

def _fan(n, r, blade, pts, buzz=.12):
    y = cnoise(n, pts, r) * (1 + .12 * wander(n, .1, .7, r)); return unit(y) + buzz * unit(harm(n, blade, [0, -7, -13, -18, -25], r, .35, .002))
def _at(n, r, k, jit=.4): return (np.arange(k) + r.uniform(-jit, jit, k)) / k * n / SR
def _put(n, times, amps, h): return cconv(train(n, times, amps, True), h)
def _box(r, lo, hi, k, t60, dur=.3, tilt=.5): f = np.exp(r.uniform(np.log(lo), np.log(hi), k)); return bank(f, t60 * r.uniform(.5, 1.6, k) * (lo / f) ** .3, r.standard_normal(k) * (lo / f) ** tilt, dur)

@cue("hum_archive", "machine", -27, 1, True, note="Mind archive: thousands of tiny reads, in runs, like a library being thumbed at speed.")
def hum_archive(c):
    r = rng(c["name"]); n = loopn(24); y = np.zeros(n); busy = .45 + .55 * wander(n, .08, .5, r)
    kinds = [(700, 1900, .02, (.012, .05), 26, .9), (1100, 3000, .012, (.006, .02), 40, .8), (1600, 4200, .008, (.004, .011), 60, .5), (420, 1200, .035, (.05, .16), 7, .8), (2200, 5200, .006, (.008, .03), 22, .32), (900, 2400, .016, (.018, .035), 18, .7)]
    for i, (lo, hi, t6, gap, count, g) in enumerate(kinds):
        h = conv(pulse(.0004), _box(r, lo, hi, 16, t6, .15)); y += g * unit(_put(n, *(lambda tr: (np.nonzero(tr)[0] / SR, tr[tr != 0]))(swarm(n, r, 95, count, gap, .75, .03, busy)), h))
    dustb = cconv(dust(n, 1500, r, True, .9), conv(pulse(.0003), _box(r, 900, 3600, 14, .006, .08))); y += .40 * unit(dustb * (.6 + .4 * busy))
    y = .42 * unit(y); seek = cnoise(n, [(150, -30), (500, -4), (900, 0), (2000, -10), (6000, -34)], r) * np.clip(wander(n, 1, 6, r), 0, 1) ** 2 * busy; y += .06 * unit(seek)
    th = conv(pulse(.004), bank([96, 141, 208, 333, 470], [.09, .08, .06, .05, .03], [1, .8, .6, .4, .2], .3)); y += .08 * unit(_put(n, _at(n, r, 9), r.uniform(.4, 1, 9), th))
    y += .17 * _fan(n, r, 147, [(30, -18), (70, -6), (150, 0), (400, -5), (900, -14), (3000, -32), (9000, -52)])
    y = inroomc(y, "tube", -13, 1); return tone(y, [(40, -14), (80, -6), (150, -2), (350, -3), (900, -3), (1800, -5), (3200, -10), (6000, -20), (12000, -36)], .6, circ=True)

@cue("hum_fibre", "machine", -29, 1, True, note="Fibre arch: light moving in glass. A warm core and a high, uneven shimmer.")
def hum_fibre(c):
    r = rng(c["name"]); n = loopn(24); f = 293.7 * np.array([2, 3, 4, 5, 6, 8, 9, 10, 12, 15, 16, 18]); f = np.concatenate([f * (1 + .003 * r.standard_normal(12)) for _ in range(4)])
    glass = bank(f, r.uniform(.3, 1.5, 48), r.standard_normal(48) * (700 / f) ** .9, 1.8); ph = dust(n, 46, r, True, 1.); flow = .35 + .65 * np.clip(.5 + .7 * wander(n, .08, .5, r), 0, 1)
    y = .5 * unit(cconv(cconv(ph * flow, pulse(.0006)), glass)); bed = drone(n, (f[:24], .8, (600 / f[:24]) ** 1.2), r); y += .28 * bed * flow
    y += .55 * unit(harm(n, 110, [-3, 0, -8, -10, -17, -20], r, .3) ) + .28 * unit(cnoise(n, [(40, -20), (90, 0), (220, -4), (700, -16), (3000, -40)], r))
    gate = cbut((r.random(int(n / SR * 24)) > .45).repeat(n // int(n / SR * 24) + 1)[:n].astype(float), 'lp', 60, 1); data = cnoise(n, [(700, -30), (1700, -2), (2600, 0), (4200, -12), (9000, -36)], r) * gate * flow; y += .05 * unit(data)
    return tone(inroomc(y, "tube", -10, 1), [(50, -16), (110, -3), (220, 0), (500, -8), (900, -8), (1800, -11), (3200, -15), (6000, -24), (12000, -38)], .5, circ=True)

@cue("hum_gyro", "machine", -24, 1, True, note="Gyroscope: three great rings on slow bearings, each on its own count.")
def hum_gyro(c):
    r = rng(c["name"]); n = loopn(24); t = tt(n); y = np.zeros(n)
    for k, (turns, lo, g) in enumerate(((8, 120, 1.), (5, 78, .9), (13, 210, .5))):
        ph = TAU * turns * t * SR / n + r.uniform(0, 6) + .12 * wander(n, .05, .3, r); near = .5 + .5 * np.sin(ph)
        y += g * .5 * unit(tvf(cnoise(n, [(25, -14), (60, 0), (200, -3), (900, -12), (4000, -38)], r), lambda tq, f, ph=ph, lo=lo: hump(f, lo * 2 ** (1.1 * np.interp(tq, t, near) ** 2), .75) * (.18 + np.interp(tq, t, near) ** 2.2), circ=True))
        rub = cnoise(n, [(300, -30), (700, 0), (1300, -4), (2600, -14), (7000, -40)], r) * np.clip(np.sin(ph + 1.1), 0, 1) ** 6; y += g * .055 * unit(rub)
        k2 = turns; h = conv(pulse(.007), bank(*join(shell(2.2 - .5 * k, .05, r, 1.5, 1100, (5, .012))), .9)); y += g * .11 * unit(_put(n, (np.arange(k2) + .25 + r.uniform(-.004, .004, k2)) / k2 * n / SR, r.uniform(.6, 1, k2), h))
    y += .55 * unit(harm(n, 36.7, [0, -2, -8, -8, -15, -16, -22, -24], r, .3, .001)) + .10 * unit(harm(n, 293, [0, -9, -20], r, .5, .0015, (.1, .9)))
    y = weight(y, 90, 2, .3, True); return tone(inroomc(y, "deep", -5, 1), [(30, -4), (50, 0), (90, 0), (180, -2), (400, -6), (900, -12), (2000, -21), (5000, -36), (12000, -54)], .55, circ=True)

@cue("hum_switchgear", "machine", -26, 1, True, note="Switchgear: transformers on the 50 Hz family, lamination buzz, a relay thinking about it.")
def hum_switchgear(c):
    r = rng(c["name"]); n = loopn(20); y = np.zeros(n)
    for g, tilt in ((1, 0), (.7, 2.), (.5, 4.)):
        y += g * unit(harm(n, 50, [-13, 0, -30, -5, -34, -8, -36, -7, -38, -13, -40, -11, None, -17, None, -16, None, -22, None, -21, None, -26, None, -27], r, .22, .0003, (.05, .8)))
    am = np.abs(np.sin(TAU * float(snap(50, n)) * tt(n) + .4)); buzz = cnoise(n, [(500, -20), (1100, -2), (1900, 0), (3000, -7), (6000, -22), (12000, -42)], r) * am ** 9 * (.5 + .5 * np.clip(.4 + wander(n, .1, 1.1, r), 0, 1)); y += .13 * unit(buzz)
    y += .33 * unit(cnoise(n, [(25, -10), (60, 0), (140, -4), (420, -12), (1200, -24), (5000, -46)], r)) + .22 * _fan(n, r, 186, [(60, -20), (180, 0), (600, -4), (1500, -14), (6000, -40)], .1)
    h = conv(pulse(.0009), bank(*join(beam(410, r, 7, .06), plate(.5, .4, .004, r, 4500, (40, .02))), .35)); tr = np.concatenate([[a, a + .011, a + .019] for a in (2.3, 7.9, 8.35, 15.1)]); y += .10 * unit(_put(n, tr, np.tile([1, .4, .2], 4), h))
    y = sat(y, .7); return tone(inroomc(y, "tube", -13, 1), [(40, -12), (60, -7), (100, 0), (200, -2), (400, -6), (800, -11), (1600, -16), (3000, -22), (6000, -33), (12000, -48)], .45, circ=True)

@cue("hum_coil", "machine", -25, 1, True, note="Magnetic spine: a field being wound and let go. The hum bends like a slow vowel.")
def hum_coil(c):
    r = rng(c["name"]); n = loopn(24); t = tt(n); f0 = float(snap(36.7, n)); ph = TAU * f0 * t + .9 * wander(n, .05, .5, r); c1 = 5.2 + 3.2 * wander(n, .04, .22, r); c2 = 13 + 5 * wander(n, .05, .3, r); y = np.zeros(n)
    for h in range(1, 34):
        a = np.exp(-((h - c1) / 2.3) ** 2) + .32 * np.exp(-((h - c2) / 3.2) ** 2) + .5 * np.exp(-h / 1.6); y += a * h ** -.35 * np.sin(h * ph + r.uniform(0, 6)) * (1 + .25 * wander(n, .5, 6, r))
    y = .8 * unit(y) * (1 + .16 * np.sin(TAU * float(snap(4.6, n)) * t + 1.5 * wander(n, .1, .6, r)))
    y += .55 * unit(cnoise(n, [(24, -6), (40, 0), (90, -5), (200, -14), (700, -30)], r) * (.4 + .6 * _breaths(n, r, 6, .5))) + .25 * unit(tvf(cnoise(n, [(200, -10), (600, 0), (1500, -6), (5000, -24)], r), lambda q, f: hump(f, 430 * 2 ** (.9 * np.interp(q, t, wander(n, .05, .4, rng("coilsweep")))), .35), circ=True))
    car = float(snap(1567, n)); y += .014 * np.sin(TAU * car * t + 2.5 * np.sin(TAU * float(snap(73.4, n)) * t)) * (1 + .5 * wander(n, .1, .9, r)); y = weight(sat(y, .6), 90, 2, .3, True)
    return tone(inroomc(y, "tube", -7, 1), [(30, -6), (45, -1), (80, 0), (160, -2), (330, -6), (700, -12), (1500, -19), (3000, -28), (6000, -40), (12000, -56)], .4, circ=True)

@cue("hum_reactor", "machine", -22, 1, True, note="Reactor shield: one deep breath every six seconds, felt before it is heard.")
def hum_reactor(c):
    r = rng(c["name"]); n = loopn(24); b = _breaths(n, r, 4, .4, 1.25, .24); b2 = np.roll(b, ns(1.1)); t = tt(n)
    y = .8 * drone(n, (np.array([27.5, 36.7, 41, 55, 61, 73.4, 82, 110, 146.8]), 4., np.array([.8, 1, .4, .9, .35, .6, .25, .3, .14])), r) * (.35 + .8 * b)
    y += .9 * unit(tvf(cnoise(n, [(20, -8), (40, 0), (110, -3), (300, -9), (900, -20), (4000, -46)], r), lambda q, f: lowp(f, 70 * 2 ** (1.9 * np.interp(q, t, b)), 15) * (.2 + np.interp(q, t, b)), circ=True))
    th = np.stack([drone(n, (f0 * np.array([.993, 1, 1.006]), 1.1, np.ones(3)), r) for f0 in (220, 293.7, 440, 660)]); y += .15 * unit((th * np.array([1, .7, .45, .2])[:, None]).sum(0) * b2 ** 2)
    ph = TAU * float(snap(55, n)) * t + .3 * wander(n, .1, 1, r); y += .3 * unit((np.sin(ph) + .6 * np.sin(2 * ph + 1) + .35 * np.sin(3 * ph) + .2 * np.sin(4 * ph + 2) + .12 * np.sin(6 * ph)) * (.25 + b))
    y += .05 * unit(cnoise(n, [(300, -26), (900, -4), (1700, 0), (3200, -10), (9000, -36)], r) * b2 ** 3); y = weight(sat(y, .7), 85, 2.8, .8, True)
    return tone(inroomc(y, "deep", -5, 1), [(28, -4), (40, 0), (65, 0), (110, -1), (220, -4), (450, -8), (1000, -17), (2200, -29), (5000, -42), (12000, -60)], .45, circ=True)

@cue("hum_heat", "machine", -27, 1, True, note="Heat exchange: heavy fluid pushed through old pipes; knocks, gurgles, a hiss at a joint.")
def hum_heat(c):
    r = rng(c["name"]); n = loopn(24); t = tt(n); push = _breaths(n, r, 5, .3, 1.); pipes = join(shell(.42, .012, r, 5, 2400, (9, .006)), shell(.22, .008, r, 3, 3600, (12, .006)) + (.6,), (np.array([57, 114, 171, 229, 286, 343, 400]), np.full(7, .5), np.array([.5, 1, .8, .7, .5, .4, .3]) * 3.5))
    flow = cnoise(n, [(30, -10), (80, 0), (250, -3), (700, -7), (1600, -13), (4000, -24), (10000, -44)], r) * (.55 + .45 * push); y = .55 * unit(cconv(flow, bank(*pipes, 1.))) + .30 * unit(flow)
    slug = tvf(cnoise(n, [(60, -6), (200, 0), (600, -3), (1500, -12), (5000, -34)], r), lambda q, f: hump(f, 260 * 2 ** (1.3 * np.interp(q, t, push) - .4), .5) * np.interp(q, t, push) ** 1.5, circ=True); y += .4 * unit(slug)
    b = bubbles(n, 34, r, 190, 1500, True, .1); y += .20 * unit(cconv(b, bank(*pipes, .6)) / 40 + b * (.3 + push))
    h = conv(pulse(.0022), bank(*pipes, 1.2)); y += .15 * unit(_put(n, np.concatenate([[a, a + .16, a + .29] for a in _at(n, r, 5)]), np.tile([1, .5, .22], 5) * np.repeat(r.uniform(.3, 1, 5), 3), h))
    y += .045 * unit(cnoise(n, [(900, -30), (2400, -4), (4200, 0), (7000, -5), (14000, -24)], r) * (.5 + .5 * np.clip(wander(n, .1, .6, r) + .3, 0, 1)))
    return tone(inroomc(y, "tube", -11, 1), [(35, -9), (60, -3), (110, 0), (240, -1), (500, -5), (1000, -10), (2000, -16), (4000, -23), (8000, -33), (15000, -46)], .5, circ=True)

@cue("hum_tanks", "machine", -28, 1, True, note="Fuel tanks: hollow giants cooling. Ticks, a long creak, something shifting inside.")
def hum_tanks(c):
    r = rng(c["name"]); n = loopn(28); tank = shell(4.2, .03, r, 9, 1500, (2.2, .009)); h = bank(*tank, 3.); y = np.zeros(n); t = tt(n)
    y += .75 * drone(n, (np.array([43, 58, 71, 87, 118, 163]), 2.6, np.array([.7, 1, .5, .4, .3, .15])), r) * (1 + .2 * wander(n, .05, .3, r))
    slosh = tvf(cnoise(n, [(40, -4), (110, 0), (300, -5), (900, -20), (3000, -44)], r), lambda q, f: hump(f, 120 * 2 ** (.8 * np.sin(TAU * 4 * q * SR / n)), .6), circ=True) * (.5 + .5 * np.sin(TAU * 4 * t * SR / n - 1)) ** 1.5; y += .3 * unit(slosh)
    k = 34; ti = _at(n, r, k, .5); th = conv(pulse(.0007), bank(*join(tank, plate(1.1, .8, .02, r, 5200, (14, .012)) + (2.,)), 1.4)); y += .30 * unit(_put(n, ti, np.exp(.8 * r.standard_normal(k)), th))
    fine = conv(pulse(.0003), _box(r, 1300, 4600, 14, .02, .15)); y += .05 * unit(cconv(swarm(n, r, 40, 3, (.02, .3), 1., .4), fine))
    for t0, d, a, b2 in ((5.2, 2.6, 13, 34), (14.6, 3.6, 27, 11), (22.3, 1.7, 18, 48)):
        m = ns(d); f = slips(m, ramp(m, (0, a), (d * .6, b2), (d, b2 * .7)) * (1 + .1 * wander(m, 1, 5, r)), r, .12) * np.sin(np.pi * tt(m) / d) ** .8; z = conv(conv(f, pulse(.0016)), h); addc(y, .34 * z / (np.abs(z).max() + 1e-9), t0)
    return tone(inroomc(y, "deep", -4, 1), [(32, -7), (55, 0), (110, -1), (240, -4), (500, -8), (1100, -13), (2200, -19), (4500, -28), (9000, -40), (15000, -52)], .45, circ=True)

@cue("hum_shredder", "machine", -23, 1, True, note="Scrap recovery: toothed drums eating metal, unevenly. The loudest neighbour on the ship.")
def hum_shredder(c):
    r = rng(c["name"]); n = loopn(22); t = tt(n); load = .3 + .7 * smooth(.45 + .75 * wander(n, .1, .7, r)); rate = 7.2 * (1 - .25 * load); ph = np.cumsum(rate) / SR; ph *= round(ph[-1]) / ph[-1]
    k = int(round(ph[-1])); at = np.interp(np.arange(k) + .5 + r.normal(0, .07, k), ph, t); amp = np.exp(.7 * r.standard_normal(k)) * np.interp(at, t, load); y = np.zeros(n)
    scraps = [conv(contact(r, .003, .0005, .014, 34, .3), bank(*join(plate(r.uniform(.4, 1.1), r.uniform(.3, .7), r.uniform(.002, .006), r, 5200, (18, .012)), beam(r.uniform(140, 420), r, 7, .2)), .8)) for _ in range(9)]
    pick = r.integers(0, 9, k)
    for i in range(9): y += unit(_put(n, at[pick == i], amp[pick == i], scraps[i])) * .5
    y = 1.1 * unit(y)
    for _ in range(22):
        d = r.uniform(.25, 1.1); m = ns(d); s = r.uniform(45, 170); f = slips(m, ramp(m, (0, s), (d * .7, s * r.uniform(.7, 1.7)), (d, s * .5)) * (1 + .2 * wander(m, 3, 20, r)), r, .3); z = conv(conv(f, pulse(.0006)), bank(*plate(r.uniform(.5, 1.2), .5, r.uniform(.002, .004), r, 4800, (24, .016)), .5)); z *= 1; addc(y, z / (np.abs(z).max() + 1e-9), r.uniform(0, n / SR), r.uniform(.5, 2.4))
    grind = cnoise(n, [(40, -8), (90, 0), (260, -2), (700, -5), (1600, -10), (3500, -19), (9000, -40)], r) * load * (1 + .5 * np.sin(TAU * ph) ** 3); y += 0.20 * unit(grind) + .22 * unit(harm(n, 49, [-3, 0, -5, -6, -10, -12, -16, -19, -24], r, .4, .004, (.2, 2)) * (.6 + .4 * load))
    th = conv(pulse(.008), bank([41, 63, 88, 131], [.4, .3, .2, .15], [1, .9, .5, .3], .6)); y += .3 * unit(_put(n, at, amp, th)); y = weight(sat(unit(y) * .6, 1.2), 100, 2.4, .3, True)
    return tone(inroomc(y, "deep", -12, 1), [(32, -7), (55, -1), (100, 0), (220, -2), (480, -3), (1000, -6), (2000, -9), (3600, -15), (7000, -25), (14000, -40)], .7, circ=True)

@cue("hum_fab", "machine", -26, 1, True, note="Fabrication: an arm travels, a press lands, a sinter beam hums. Two machines on different counts.")
def hum_fab(c):
    r = rng(c["name"]); n = loopn(24); L = n / SR; y = .16 * _fan(n, r, 121, [(40, -12), (100, 0), (300, -3), (800, -10), (2500, -26), (8000, -46)]); body = _box(r, 260, 3000, 26, .03, .12)
    for i in range(4):
        t0 = i * L / 4 + r.uniform(-.1, .1); 
        for a, d, s in ((0, .9, r.uniform(26, 34)), (1.15, .55, r.uniform(34, 44)), (4.0, 1.1, r.uniform(20, 28))):
            m = ns(d); z = top(motor(m, ramp(m, (0, 1), (d * .3, s), (d * .75, s * .92), (d, 1)), r, (1, 8, 21), (.3, 1, .4), .03, 4, body)); addc(y, lp(z, 3200, 1) * np.sin(np.pi * tt(m) / d) ** .4, t0 + a, .42)
        h = conv(contact(r, .009, .0014, .012, 12, .1), bank(*join(plate(1.4, 1.0, .05, r, 1800, (9, .02)), (np.array([47, 68, 96]), np.array([.35, .3, .2]), np.array([3, 2.5, 1.5]))), 1.)); addc(y, h / np.abs(h).max(), t0 + 1.95, 1.3)
        m = ns(.7); addc(y, paint(m, lambda t, f: np.exp(-t / .16) * hump(f, 2300, 1.3), r, 1, 512), t0 + 2.03, .17)
        m = ns(1.5); beamn = harm(m, 117.5, [-4, 0, -4, -6, -8, -12, -14, -16, -20], r, .5, .003, (3, 14)) + 1.2 * cnoise(m, [(300, -20), (900, 0), (2200, -6), (6000, -26)], r) * (.5 + .5 * np.abs(np.sin(TAU * 58.7 * tt(m)))); addc(y, unit(beamn) * swell(m, 0, .06, 1.35, 1.5), t0 + 2.55, .16)
    tick = conv(pulse(.0006), _box(r, 800, 3300, 14, .02, .12))
    for i in range(5): y += .055 * unit(_put(n, i * L / 5 + 1 + np.arange(9) * .083 + r.normal(0, .002, 9), r.uniform(.5, 1, 9), tick))
    return tone(inroomc(y, "deep", -12, 1), [(35, -9), (60, -2), (110, 0), (240, -2), (500, -5), (1000, -9), (2000, -14), (4000, -21), (8000, -32), (15000, -46)], .5, circ=True)

@cue("hum_crawler_bay", "machine", -27, 1, True, note="Crawler bay: docks charging, small feet settling, a joint flexing in its sleep.")
def hum_crawler_bay(c):
    r = rng(c["name"]); n = loopn(24); L = n / SR; y = .12 * unit(harm(n, 100, [-4, -3, -7, -9, -14, -16, -22], r, .3)) + .07 * unit(harm(n, 146.8, [0, -8, -16], r, .5, .001)) + .13 * _fan(n, r, 163, [(40, -10), (90, 0), (250, -5), (800, -15), (3000, -36)])
    foot = [conv(contact(r, .0009, .0003, .002, 5, .3), bank(*join(beam(r.uniform(900, 1700), r, 6, .05), plate(.35, .3, .006, r, 5000, (40, .02))), .25)) for _ in range(4)]
    for _ in range(17):
        t0 = r.uniform(0, L); k = r.integers(3, 14); g = r.uniform(.35, 1.5); gap = r.uniform(.05, .12)
        for j in range(k): f = foot[r.integers(0, 4)]; addc(y, f / np.abs(f).max(), t0 + j * gap * r.uniform(.8, 1.2), g * r.uniform(.5, 1))
    b = _box(r, 700, 4200, 18, .02, .08)
    for _ in range(16):
        d = r.uniform(.12, .4); m = ns(d); s = r.uniform(50, 95); z = top(motor(m, ramp(m, (0, 3), (d * .3, s), (d * .7, s * r.uniform(.7, 1.2)), (d, 3)), r, (1, 9, 22), (.2, 1, .3), .04, 3, b)); addc(y, bp(z, 500, 4000) * np.sin(np.pi * tt(m) / d) ** .6, r.uniform(0, L), r.uniform(.15, .5))
    h = conv(contact(r, .003, .0008, .004, 8, .2), bank(*join(beam(260, r, 7, .12), plate(.6, .5, .01, r, 3800, (24, .015))), .5))
    for a in (3.7, 11.9, 12.4, 19.2): addc(y, h / np.abs(h).max(), a, r.uniform(1., 1.8))
    return tone(inroomc(y, "tube", -13, 1), [(40, -9), (70, -3), (110, 0), (220, -2), (480, -6), (1000, -9), (2000, -13), (4000, -20), (8000, -31), (15000, -45)], .5, circ=True)

@cue("hum_vault", "machine", -27, 1, True, note="Seed vault: a compressor holding back the warmth, cold air falling, frost.")
def hum_vault(c):
    r = rng(c["name"]); n = loopn(20); t = tt(n); f0 = float(snap(24.5, n)); ph = TAU * f0 * t + .35 * wander(n, .1, 2, r); y = .7 * unit(harm(n, 24.5, [-9, -1, -5, 0, -7, -5, -10, -8, -14, -13, -18, -17, -22, -24], r, .35, .0012, (.1, 1.4)))
    k = int(round(n / SR * f0)); at = np.arange(k) / f0 + r.normal(0, .0009, k); knock = conv(pulse(.0018), bank(*join(shell(.34, .012, r, .6, 2600, (26, .014)), beam(188, r, 6, .06)), .3)); y += .32 * unit(_put(n, at, 1 + .3 * r.standard_normal(k), knock))
    rat = conv(pulse(.0004), _box(r, 1400, 4200, 12, .014, .1)); y += .06 * unit(_put(n, at + .009, np.clip(r.normal(.5, .5, k), 0, 2) * np.clip(.5 + np.interp(at, t, wander(n, .1, .5, r)), 0, 2), rat))
    y += .33 * unit(cnoise(n, [(60, -14), (200, -2), (500, 0), (1300, -5), (3000, -9), (6000, -15), (12000, -30)], r) * (1 + .15 * wander(n, .1, .5, r))) + .09 * unit(bubbles(n, 20, r, 320, 1500, True, .1))
    ice = conv(pulse(.0002), _box(r, 2300, 6800, 14, .03, .15)); y += .03 * unit(cconv(swarm(n, r, 22, 3, (.01, .15), 1., .4), ice)); y += .3 * unit(harm(n, 98, [0, -7, -12, -20], r, .2))
    return tone(inroomc(y, "tube", -11, 1), [(35, -12), (50, -5), (98, 0), (200, -3), (420, -6), (900, -9), (1800, -13), (3500, -18), (7000, -27), (14000, -40)], .5, circ=True)

@cue("hum_hangar", "machine", -28, 1, True, note="Hangar: a very large cold room. Far fans, a hook turning on its cable.")
def hum_hangar(c):
    r = rng(c["name"]); n = loopn(28); L = n / SR; dry = np.zeros(n); y = .8 * unit(cnoise(n, [(22, -8), (45, 0), (110, -1), (260, -7), (700, -15), (2000, -27), (6000, -46)], r) * (1 + .2 * wander(n, .05, .4, r))) + .4 * drone(n, (np.array([33, 49, 55, 82, 110]), 4., np.array([.6, 1, .8, .5, .3])), r)
    hk = bank(*join(beam(310, r, 8, .5), beam(535, r, 6, .35)), 1.2)
    for a, g in ((2.2, .5), (6.9, .8), (7.35, .35), (12.4, .6), (17.8, .45), (23.1, .7), (23.6, .3)): z = conv(contact(r, .0016, .0005, .003, 6, .25), hk); addc(dry, z / np.abs(z).max(), a + r.uniform(-.2, .2), g)
    cable = beam(96, r, 9, .8)
    for a in (4.4, 15.2, 20.5):
        d = r.uniform(1.2, 2.2); m = ns(d); f = slips(m, ramp(m, (0, 9), (d * .5, 26), (d, 12)), r, .2) * np.sin(np.pi * tt(m) / d); z = conv(conv(f, pulse(.001)), bank(*cable, .9)); addc(dry, z / np.abs(z).max(), a, .5)
    d = 1.6; m = ns(d); z = top(motor(m, ramp(m, (0, 1), (.5, 22), (1.2, 20), (d, 1)), r, (1, 7, 19), (.4, 1, .3), .02, 4, _box(r, 200, 1800, 20, .04, .15))); addc(dry, z * np.sin(np.pi * tt(m) / d) ** .5, 9.6, .35)
    y += .62 * unit(cconv(dry, space("hall", 1)) + .5 * dry); y = inroomc(y, "hall", -7, 1)
    return tone(y, [(30, -5), (50, 0), (100, 0), (220, -4), (480, -9), (1000, -13), (2000, -19), (4000, -28), (8000, -41), (15000, -56)], .45, circ=True)

@cue("hum_lab", "machine", -30, 1, True, note="Lab windows: clean air, a slow pump, glassware ringing just under hearing.")
def hum_lab(c):
    r = rng(c["name"]); n = loopn(20); L = n / SR; y = .45 * _fan(n, r, 233, [(50, -14), (120, -3), (300, 0), (700, -5), (1600, -11), (4000, -20), (10000, -36)], .1) + .4 * unit(harm(n, 100, [0, -6, -14, -18, -24], r, .2))
    k = 25; at = np.arange(k) * L / k; pm = conv(pulse(.012), bank([118, 176, 260, 420], [.07, .06, .04, .03], [1, .7, .4, .2], .2)); y += .30 * unit(_put(n, at + r.normal(0, .003, k), r.uniform(.8, 1, k), pm)); sip = cnoise(n, [(300, -20), (800, 0), (1700, -4), (4000, -20)], r) * np.convolve(np.maximum(0, np.sin(TAU * k / L * tt(n) - 1.2)) ** 3, [1.]); y += .07 * unit(sip)
    y += .10 * drone(n, (np.array([880, 1174.7, 1318.5, 1760, 2637]) * (1 + .002 * r.standard_normal(5)), 2.2, np.array([1, .8, .5, .35, .12])), r) * (.4 + .6 * np.clip(.4 + wander(n, .06, .3, r), 0, 1)) + .05 * unit(bubbles(n, 7, r, 500, 1700, True, .12))
    rel = conv(pulse(.0007), _box(r, 900, 3400, 10, .02, .1)); y += .05 * unit(_put(n, np.array([3.1, 3.13, 9.4, 13.9, 13.93, 17.2]), np.array([1, .5, .8, 1, .4, .6]), rel))
    return tone(inroomc(y, "lab", -10, 1), [(45, -14), (90, -4), (160, 0), (350, -2), (800, -6), (1600, -10), (3200, -16), (6500, -25), (13000, -38)], .5, circ=True)

# ---- heard only while the thing itself moves: the game leads them (Sfx.I.Led)
@cue("crane_run", "machine", -33, 1, True, note="The travelling bridge of the hangar through thick glass: wheels on a long rail, a slow motor. Only while it goes.")
def crane_run(c):
    r = rng(c["name"]); n = loopn(71); T = n / SR; y = unit(cnoise(n, [(28, -9), (52, 0), (110, -2), (240, -10), (520, -24), (1400, -48)], r) * (1 + .28 * wander(n, .5, 4, r))); k = int(round(T / 1.27)); at = (np.arange(k) + .22 * r.standard_normal(k)) * (T / k); g = np.exp(.5 * r.standard_normal(k))
    joint = conv(contact(r, .007, .003, .008, 9, .10), bank(*join(beam(74, r, 8, .22, .4), plate(2.2, 1.1, .04, r, 900, (10, .02))), .6)); y += .42 * unit(cconv(train(n, np.concatenate([at, at + .11]) % T, np.concatenate([g, .6 * g]), True), joint)) + .20 * unit(harm(n, 58, [-4, 0, -3, -7, -10, -14], r, .4, .006, (.1, 1.2)))
    return tone(y, [(40, -6), (70, 0), (140, -1), (280, -6), (560, -16), (1100, -30), (2600, -50)], .4, circ=True)
@cue("lung_air", "machine", -36, 1, True, note="Leather bellows as tall as he is, filling and emptying: low air and old hide. As loud as they move.")
def lung_air(c):
    r = rng(c["name"]); n = loopn(63); y = unit(cnoise(n, [(55, -12), (110, -1), (190, 0), (330, -7), (600, -20), (1500, -42)], r) * (1 + .22 * wander(n, .4, 3, r))); hide = bank(np.sort(np.exp(r.uniform(np.log(150), np.log(820), 14))), r.uniform(.012, .04, 14), r.standard_normal(14), .1)
    y += .26 * unit(cconv(dust(n, 7, r, True, 1.1), conv(pulse(.0022), hide)) * (1 + .6 * wander(n, .3, 2, r))); y = tone(y, [(60, -8), (120, 0), (240, -1), (480, -7), (960, -17), (2000, -32), (5000, -54)], .4, circ=True); k = rms(y) * dbg(10.); return k * np.tanh(y / k)
@cue("cart_roll", "machine", -36, 1, True, note="The low runner with its trays: rubber on deck plates, glass that only just touches glass. As loud as it rolls.")
def cart_roll(c):
    r = rng(c["name"]); n = loopn(61); T = n / SR; y = unit(cnoise(n, [(70, -10), (150, 0), (300, -2), (650, -10), (1500, -24), (4000, -46)], r) * (1 + .3 * wander(n, 2, 11, r))); k = int(round(T / 1.41)); at = (np.arange(k) + .16 * r.standard_normal(k)) * (T / k); g = np.exp(.45 * r.standard_normal(k))
    seam = conv(contact(r, .005, .002, .004, 6, .1), bank(*plate(1.3, .8, .012, r, 1500, (12, .02)), .3)); y += .22 * unit(cconv(train(n, np.concatenate([at, at + .23]) % T, np.concatenate([g, .7 * g]), True), seam))
    y += .06 * unit(cconv(dust(n, 6, r, True, .6), conv(pulse(.0004), bank(np.sort(r.uniform(1700, 4300, 12)), r.uniform(.02, .07, 12), r.standard_normal(12), .12)))); y = tone(y, [(80, -8), (160, 0), (320, -1), (640, -5), (1300, -11), (2600, -18), (5000, -30), (10000, -46)], .4, circ=True); k = rms(y) * dbg(9.); return k * np.tanh(y / k)      # nothing in it stands out, or it would be known again

@cue("hum_lamp", "machine", -27, 1, True, note="A floor lamp: warm filament and an old ballast, heard only beside it.")
def hum_lamp(c):
    r = rng(c["name"]); n = loopn(12); y = unit(harm(n, 100, [-6, 0, -3, -2, -6, -5, -9, -11, -12, -16, -18, -22, -24, -27, -30, -34], r, .3, .0003, (.1, 2)))
    am = np.abs(np.sin(TAU * float(snap(50, n)) * tt(n))) ** 7; y += .16 * unit(cnoise(n, [(700, -14), (1500, 0), (2600, -4), (5000, -16), (12000, -38)], r) * am * (.6 + .4 * wander(n, .3, 5, r))) + .2 * unit(cnoise(n, [(80, -10), (200, 0), (700, -12), (3000, -34)], r))
    return tone(inroomc(y, "lab", -10, 1), [(60, -16), (100, -5), (200, 0), (400, -1), (800, -4), (1600, -10), (3000, -17), (6000, -28), (12000, -42)], .5, circ=True)

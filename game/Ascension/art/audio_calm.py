"""
The second pass over everything that runs all the time (23 Dec 2026, after Praj heard a "weird wind sound looping"). Imported last by audio_build.py.

A bed or a machine used to be one circle of 20 to 30 seconds: long enough to pass a test, short enough to be learnt by ear. Here each of them is made
three or four times from different throws of the same dice and laid round one long circle, so it is a minute and a half before anything comes back. Slow
swells take it down almost to nothing in between, the hiss is taken out from 2.5 kHz up, notes that stood still are pressed into the rest, and all of
it is 6 to 10 dB quieter than it was. The ship should be felt, not heard; what is heard should be small things that happen.
"""
from audio_lib import *
from audio_beds import _hull, _far, _calls, _breaths
from audio_mech import clunk, creak, finish, seq

def long_(fn, c, takes, valley, hiss, press=(), cross=4., air=None):
    """Several throws of one loop round one long circle."""
    parts = [np.atleast_2d(fn(dict(c, name=f"{c['name']}~{k}" if k else c["name"]))) for k in range(takes)]; n = parts[0].shape[1]; N = n * takes; y = np.zeros((parts[0].shape[0], N)); t = np.arange(N) / SR; T = N / SR; r = rng(c["name"], "long")
    for k, p in enumerate(parts):
        m = (k + .5) * n / SR; d = np.abs((t - m + T / 2) % T - T / 2); w = np.sin(np.pi / 2 * smooth((n / SR / 2 + cross / 2 - d) / cross)); y += w * unit(p)[:, np.arange(N) % n]
    g = valley * smooth(.5 + .62 * wander(N, .010, .045, r)); y = y * dbg(g); pts = [(20, 0), (1800, 0), (2600, -hiss * .45), (4200, -hiss), (18000, -hiss * 1.25)]
    if air: a, d = air; pts = [(20, 0), (a * .6, 0), (a * 1.5, -d * .8), (3000, -d), (4200, -max(d, hiss)), (18000, -max(d, hiss) * 1.25)]      # noise that swells between 500 Hz and 3 kHz is wind, whatever it is meant to be
    lf, lv = np.log2([max(p[0], 1) for p in pts]), [p[1] for p in pts]; base = lambda f: float(np.interp(np.log2(f), lf, lv))
    for f, d in press: pts = pts + [(f * .965, base(f * .965)), (f * .985, base(f) - d), (f * 1.015, base(f) - d), (f * 1.035, base(f * 1.035))]
    y = eq(y, sorted(pts), True); k = rms(y) * dbg(15.); y = y / (1 + np.abs(y / k) ** 3) ** (1 / 3)       # a thump may stand out, but not make him look round
    return y[0 if y.shape[0] == 1 else slice(None)]
def calm(name, lufs, takes=3, valley=-9, hiss=9, press=(), air=None):
    c = CUES.get(name)
    if c is None: return
    fn = c["fn"]; c.update(lufs=lufs, fn=lambda q, fn=fn: long_(fn, q, takes, valley, hiss, press, air=air))
# ---- beds: what is under everything
calm("bed_spine", -35, 3, -10, 10); calm("bed_flank", -38, 3, -11, 14, ((392, 5), (587, 6))); calm("bed_core", -34, 3, -9, 8, ((2244, 8),)); calm("bed_bridge", -45, 3, -9, 15, ((588, 9), (880, 8)), (700, 6)); calm("bed_cabin", -46, 2, -8, 14)
calm("bed_grove_empty", -37, 3, -9, 8); calm("bed_grove_alive", -32, 3, -5, 4); calm("bed_pod", -36, 2, -6, 8, ((4588, 9),))
# ---- machines: heard beside them, and not all the time
calm("hum_archive", -34, 3, -7, 12, (), (700, 14)); calm("hum_fibre", -36, 3, -10, 10, ((331, 12), (589, 16), (885, 17), (1178, 14), (1470, 15), (1762, 20), (2350, 20), (2643, 18), (2940, 18), (3524, 18), (4405, 16), (4699, 16), (5286, 16))); calm("hum_gyro", -31, 3, -8, 6); calm("hum_switchgear", -34, 3, -8, 8, ((299.5, 10), (400, 6), (500, 6), (601, 14), (700, 8), (800, 11), (900, 8))); calm("hum_coil", -32, 3, -10, 6, ((185, 6), (331, 7)))
calm("hum_reactor", -29, 3, -7, 6, ((665, 6),)); calm("hum_heat", -33, 3, -9, 7, ((1008, 7),)); calm("hum_tanks", -34, 3, -9, 6, ((539, 9), (958, 8))); calm("hum_shredder", -35, 4, -7, 10, ((1421, 5),), (900, 5)); calm("hum_fab", -33, 3, -7, 10, (), (800, 8)); calm("hum_crawler_bay", -35, 3, -8, 10, (), (1000, 6))
calm("hum_vault", -35, 4, -7, 12, ((196, 6),), (650, 9)); calm("hum_hangar", -34, 3, -8, 6, ((861, 6),)); calm("hum_lab", -41, 4, -5, 12, ((199, 6),), (450, 11)); calm("hum_lamp", -40, 6, -6, 12, ((200, 3), (300, 9), (400, 10), (500, 12), (601, 18), (700, 14), (800, 14), (900, 15), (1002, 17), (1100, 15), (1200, 15), (1300, 14), (1400, 14), (1500, 14), (1600, 14)))

@cue("bed_stacks", "bed", -42, 2, True, note="The Stacks: a canyon of memory. Almost nothing, very large and very low; now and then a relay far down, or metal finding its place.")
def bed_stacks(c):
    r = rng(c["name"]); n = loopn(112); f, t6, a = _hull(r, .80, 1.5); y = drone(n, (f[:11], t6[:11], a[:11]), r, 2, ((20, 4), (160, -8)), together=.6) * dbg(-11 * smooth(.5 + .62 * wander(n, .010, .04, r)))
    y += .16 * unit(cnoise(n, [(20, -8), (32, 0), (60, -6), (140, -20), (600, -50)], r, 2) * (.25 + .75 * np.clip(wander(n, .012, .05, r), 0, 1))) + .20 * _calls(n, r, 4, (42, 84))
    far = np.zeros((2, n)); at = np.cumsum(r.uniform(5.5, 21, 14)); at = at[at < n / SR - 4]                                                                        # relays: one, or a pair, never on a count
    for t0 in at: s = top(clunk(r, r.uniform(.4, 1.1), .0006, .002, .06, low=.1)); addc(far, pan(s, r.uniform(-.9, .9)), t0, r.uniform(.3, 1)); (addc(far, pan(s, r.uniform(-.9, .9)), t0 + r.uniform(.07, .5), r.uniform(.2, .6)) if r.random() < .45 else None)
    for t0, f0 in ((17., 62), (58., 47), (91., 71)): m = 3.4; v = creak(r, m, [(0, r.uniform(9, 14)), (m * .5, r.uniform(5, 8)), (m, r.uniform(2, 4))], beam(f0, r, 9, .7), .0028, .2); v = top(v) * smooth(np.arange(len(v)) / len(v) * 6) * smooth((1 - np.arange(len(v)) / len(v)) * 3); addc(far, pan(v, r.uniform(-.6, .6)), t0 + r.uniform(-3, 3), .18)
    y += .13 * unit(cconv(far, space("vast", 2)));      # small enough not to be waited for when they come again
    return eq(y, [(20, 0), (500, 0), (1500, -5), (4000, -13), (16000, -26)], True)

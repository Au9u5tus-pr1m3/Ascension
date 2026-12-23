"""Interface: amber, close, small. The same dry tick and 37 ms slap as the date in the prologue runs through all of it."""
from audio_mech import *
from audio_play import *
from audio_controls import _ir

SLAP = .0372
def _slapped(y, g=-16.): n = y.shape[-1]; z = pad(y, .055); add(z, lp(y, 2300, 1), SLAP, dbg(g)); return z
def _tick(r, lo=880, hi=2750, tau=.0042, on=.0013, tone_=0., f=1250, dur=.034):
    """The prologue's date tick: ten milliseconds of narrow noise, soft at both ends."""
    n = ns(dur); t = tt(n); x = r.standard_normal(n + 512); x = sg.sosfilt(sg.butter(3, (lo, hi), "bp", fs=SR, output="sos"), x)[512:]; e = np.minimum(t / on, 1) ** 1.5 * np.exp(-t / tau); y = unit(x) * e
    if tone_: y = (1 - tone_) * y + tone_ * 1.6 * (np.sin(TAU * f * t) + .45 * np.sin(TAU * f * 1.5 * t + 1)) * np.minimum(t / .002, 1) * np.exp(-t / (tau * 1.5))
    return y
def _amber(f, dur, r, att=.004, t60=.5, warm=1.):
    """A soft reed behind glass: odd partials, a felt edge, a small loudspeaker's body."""
    f = hz(f); k = np.array([1, 2, 3, 4, 5, 7]); a = np.array([1, .28, .34, .08, .12, .04]) * np.exp(-k * f / (1500 * warm)); y = bank(np.concatenate([f * k, f * k * 1.0016]), np.tile(t60 * k ** -.7, 2), np.tile(a, 2), dur, r.uniform(0, .5, 12)); n = len(y); return y * smooth(tt(n) / att) * (1 + .05 * wander(n, 3, 14, r))
def _small(y, wet=-15, w=2.): return inroom(y, "lab", wet, 2, tail=w * .5)
UI = [(90, -26), (180, -12), (330, -3), (600, 0), (1200, 0), (2100, -2), (3300, -8), (6000, -18), (12000, -34)]

@cue("ui_type", "ui", -25, takes=4, win=.05, db=-5, note="The thinkers' chirp. One per letter, 60 to 120 ms apart. Same shape as the prologue date tick, with a little more voice.")
def ui_type(c):
    r = rng(c["name"]); f = (1174.7, 1318.5, 1046.5, 1396.9)[c["take"] - 1]; y = _tick(r, f * .72, f * 2.15, .0040, .0013, .38, f); return eq(_slapped(y), [(400, -24), (850, -2), (1300, 0), (2300, 0), (3200, -9), (5000, -20), (9000, -34)])
@cue("ui_tick", "ui", -24, win=.05, db=-7, more=5, note="Counting, scrolling, small steps.")
def ui_tick(c): r = rng(c["name"]); y = _tick(r, 1100, 3000, .0026, .0008); add(y, top(conv(pulse(.0003), _ir(r, 900, 2600, 8, .010, .03))), 0, .7); y = eq(_slapped(y, -19), [(500, -18), (1100, 0), (2400, 0), (4000, -10), (9000, -28)]); k = np.max(np.abs(y)) * .5; return k * np.tanh(y / k)      # no needle
@cue("ui_move", "ui", -23, win=.05, db=-5, more=3, note="Focus moves from one thing to the next.")
def ui_move(c): r = rng(c["name"]); y = pad(_tick(r, 620, 1700, .0050, .0016, .4, 880), .05); add(y, _tick(r, 800, 2100, .0036, .0012, .3, 1174.7), .031, .6); return eq(_slapped(y, -18), [(300, -18), (650, -1), (1400, 0), (2600, -6), (5000, -20), (9000, -34)])
@cue("ui_select", "ui", -20.5, 2, win=.1, db=-5, more=3, note="Yes. A relay closes behind the glass and a low fifth warms.")
def ui_select(c):
    r = rng(c["name"]); y = np.zeros(ns(.9)); add(y, _tick(r, 800, 2500, .0045, .001), 0, .55); add(y, clunk(r, .34, .0004, .0014, .03, .12, low=.2), .003, .8); add(y, _amber("D4", .7, r, .006, .42), .010, .50); add(y, _amber("A4", .7, r, .006, .5), .052, .46); return tone(_small(_slapped(y, -18)), UI, .35)
@cue("ui_back", "ui", -22, 2, win=.1, db=-5, more=2, note="Away. The same fifth, falling and shorter.")
def ui_back(c):
    r = rng(c["name"]); y = np.zeros(ns(.7)); add(y, _tick(r, 700, 2000, .0045, .001), 0, .5); add(y, _amber("A4", .4, r, .005, .22), .004, .42); add(y, _amber("D4", .6, r, .006, .34), .058, .50); add(y, clunk(r, .4, .0005, .0015, .03, .12, low=.2), .06, .3); return tone(_small(_slapped(y, -18)), UI, .35)
@cue("ui_objective", "ui", -19, 2, win=.4, db=-5, more=2, note="Somewhere new to go. Low glass swells, two notes open upward.")
def ui_objective(c):
    r = rng(c["name"]); y = np.zeros((2, ns(3.6))); add(y, glass("D3", .9, r, .35, 1.6, .34), 0); add(y, glass("A3", .8, r, .45, 1.8, .30), .08); add(y, stereo(_amber("A3", 1.6, r, .03, 1.1)), .30, .16); a, b = (("E5", "A5"), ("D5", "A5"), ("A4", "E5"))[c["take"] - 1]; add(y, chime(a, r, .6, 2.2, -.3), .34, .55); add(y, chime(b, r, .5, 2.6, .3), .62, .62)
    for i, q in enumerate((.30, .37, .44)): add(y, pan(_tick(r, 900, 2500, .004), (-.3, 0, .3)[i]), q, .05)
    return tone(inroom(y.mean(0), "glass", -30, 2) + pad(y, 2.6)[:, :len(inroom(y.mean(0), "glass", -30, 2)[0])] + dbg(-13) * inroom(y.mean(0), "score", 0, 2)[:, :len(inroom(y.mean(0), "glass", -30, 2)[0])], [(100, -15), (147, -5), (220, -1), (440, 0), (900, 0), (1800, -4), (3500, -14), (8000, -30)], .5)
@cue("ui_alert", "ui", -20, 2, win=.2, db=-3, note="Look here. Two close notes, twice, never a siren.")
def ui_alert(c):
    r = rng(c["name"]); y = np.zeros(ns(1.5))
    for i, t0 in enumerate((0, .235)): add(y, _tick(r, 800, 2400, .005, .001), t0, .4); add(y, _amber("A4", .5, r, .006, .30, 1.3), t0 + .002, .55); add(y, _amber("Bb4", .5, r, .006, .22, 1.3), t0 + .002, .26); add(y, _amber("D3", .5, r, .008, .34), t0 + .002, .5)
    return tone(_small(_slapped(y, -18), -14), UI, .3)
@cue("ui_warning", "ui", -17.5, 2, win=.3, note="Danger to the ship: a low horn inside the hull, struck three times, with a grinding semitone.")
def ui_warning(c):
    r = rng(c["name"]); y = np.zeros((2, ns(3.4)))
    for i, t0 in enumerate((0, .46, .92)): d = .20 if i < 2 else .55; add(y, horn("D3", d, r, .72, .03, .22, 3, .25), t0, .5); add(y, horn("Eb3", d, r, .55, .04, .2, 2, .2, spread=.6), t0, .28); add(y, stereo(boom(r, 58, .3, .8)), t0, .5); add(y, stereo(_tick(r, 700, 2200, .006, .001)), t0, .12)
    w = inroom(y.mean(0), "deep", 0, 2, tail=1.6)[:, :ns(4.2)]; z = np.zeros((2, ns(4.2))); add(z, y); add(z, w, 0, dbg(-12)); return tone(z, [(45, -8), (70, 0), (147, 0), (300, -1), (620, -3), (1200, -7), (2400, -14), (4500, -24), (9000, -38)], .4)
@cue("ui_complete", "ui", -19, 2, win=.4, db=-3, more=2, note="Done, and it mattered. Three struck glasses over a warm floor.")
def ui_complete(c):
    r = rng(c["name"]); y = np.zeros((2, ns(4.2))); add(y, stereo(boom(r, 73.4, .7, 1.4, .03, .02)), .27, .42); add(y, strings("D3", .5, r, .5, .3, 1.7, 4), .05, .26); add(y, strings("A3", .5, r, .5, .3, 1.7, 4, body="viola"), .10, .20)
    for t0, f, g, p in (((.0, "A4", .55, -.35), (.13, "D5", .62, .0), (.27, "F#5", .60, .3), (.27, "A5", .34, .1)), ((.0, "D5", .55, .3), (.15, "F#5", .58, .0), (.30, "A5", .60, -.3), (.30, "D5", .30, -.1)), ((.0, "F#4", .50, -.2), (.12, "A4", .58, .3), (.26, "D5", .62, .0), (.26, "F#5", .36, -.3)))[c["take"] - 1]: add(y, chime(f, r, .62, 2.8, p), t0, g * 1.5); add(y, pan(_tick(r, 900, 2500, .0035), p), t0, .06)
    z = pad(y, 1.4); add(z, inroom(y.mean(0), "score", 0, 2), 0, dbg(-13)); return tone(z, [(50, -10), (75, -2), (147, 0), (300, -1), (600, -2), (1100, -4), (2200, -11), (4500, -21), (9000, -34)], .3)
@cue("ui_lock", "ui", -19.5, 2, win=.1, db=-4, more=2, note="A reading or a course locks: ticks crowd together and close.")
def ui_lock(c):
    r = rng(c["name"]); y = np.zeros(ns(1.1)); at = .30 * (1 - (1 - np.arange(9) / 8.) ** 2.2)
    for i, a in enumerate(at): add(y, _tick(r, 900 + 40 * i, 2300 + 60 * i, .0034, .001, .3, 880 + 36 * i), a, .22 + .04 * i)
    add(y, clunk(r, .7, .0005, .002, .06, .3, low=.5), .335, .9); add(y, _amber("A4", .6, r, .005, .5), .337, .34); add(y, _amber("D4", .6, r, .005, .5), .337, .34); return tone(_small(_slapped(y, -18)), UI, .35)
@cue("ui_scan", "ui", -21, 2, win=.2, db=-10, note="A scan begins: the lens turns, a low note opens and is gone. The scan itself is silent; `ui_scan_done` ends it.")
def ui_scan(c):
    r = rng(c["name"]); y = np.zeros((2, ns(2.2)))
    for i, a in enumerate((0, .07, .13)): add(y, pan(_tick(r, 900, 2300, .0036, .001, .3, (880, 988, 1174.7)[i]), (-.3, 0, .3)[i]), a, .14 + .05 * i)
    add(y, stereo(_amber("D3", 1.4, r, .05, 1.1)), .12, .42); add(y, stereo(_amber("A3", 1.4, r, .09, 1.2)), .16, .30); add(y, chime("D5", r, .4, 1.4, .1), .18, .35)
    z = pad(y, .8); add(z, inroom(y.mean(0), "glass", 0, 2), 0, dbg(-15)); return tone(z, UI, .3)
@cue("ui_scan_loop", "ui", -25, 2, True, db=-7, note="Holding on to something faint: a warm open fifth that breathes unevenly and a few dry ticks. No air in it, and nothing that comes round.")
def ui_scan_loop(c):
    r = rng(c["name"], 2); n = loopn(79); y = drone(n, (np.array([146.8, 147.25, 220, 220.6, 293.7, 440.4]), 3.2, np.array([1, .8, .7, .5, .35, .10])), r, 2, together=.6) * (1 + .3 * wander(n, .05, .3, r, 2)); h = [_slapped(_tick(r, 950, 2300, .0032, .001, .4, f)) for f in (880, 1174.7)]
    return y + .040 * np.stack([unit(cconv(swarm(n, r, 26, 3, (.11, .5), .22, .3), h[0])), unit(cconv(swarm(n, r, 22, 3, (.13, .6), .22, .3), h[1]))])
@cue("ui_scan_done", "ui", -19, 2, win=.2, db=-4, more=3, note="The scan resolves.")
def ui_scan_done(c):
    r = rng(c["name"]); y = np.zeros((2, ns(2.2)))
    for i in range(7): add(y, pan(_tick(r, 900, 2400, .0034, .001, .35, 1046.5), r.uniform(-.6, .6)), .02 + .026 * i, .20)
    for t0, f, g, p in (((.19, "D5", .6, -.2), (.19, "A4", .5, .2), (.31, "E5", .62, .1)), ((.19, "A4", .6, .2), (.19, "E4", .5, -.2), (.33, "D5", .62, -.1)), ((.19, "E5", .55, -.2), (.19, "A4", .5, .2), (.30, "A5", .5, .1)), ((.19, "D5", .6, .2), (.19, "G4", .45, -.2), (.32, "A5", .5, 0)))[c["take"] - 1]: add(y, chime(f, r, .6, 1.7, p), t0, g * 1.4)
    add(y, stereo(_amber("D4", .9, r, .02, .7)), .19, .26); z = pad(y, .8); add(z, inroom(y.mean(0), "glass", 0, 2), 0, dbg(-14)); return tone(z, UI, .25)
@cue("ui_launch_ready", "ui", -17.5, 2, win=.4, db=-2, note="Everything is waiting for one switch: three steps up, then a held breath of low brass and glass.")
def ui_launch_ready(c):
    r = rng(c["name"]); y = np.zeros((2, ns(6.)))
    for i, (t0, f) in enumerate(((0, "D3"), (.42, "A3"), (.84, "D4"))): add(y, stereo(_amber(f, 1.6, r, .008, .9)), t0, .42); add(y, stereo(clunk(r, 1.6 + i * .8, .0007, .004, .1, .5, low=.8)), t0, .30); add(y, chime(("D5", "A5", "D6")[i], r, .5, 2., (-.3, 0, .3)[i]), t0, .5)
    add(y, horn("D2", 1.5, r, .62, .5, 1.6, 4), 1.05, .55); add(y, horn("A2", 1.4, r, .5, .55, 1.6, 3), 1.05, .38); add(y, glass("E5", 1.5, r, .7, 1.7, .16), 1.0); add(y, sub("D1", 1.6, r, .5, 1.6), 1.0, .55); add(y, stereo(clunk(r, 5, .001, .008, .2, low=1.2)), 1.04, .6)
    z = pad(y, 1.); add(z, inroom(y.mean(0), "score", 0, 2), 0, dbg(-11)); return tone(z, [(32, -8), (55, -1), (75, 0), (147, 0), (300, -2), (620, -5), (1200, -10), (2400, -17), (5000, -28), (10000, -42)], .35)
@cue("ui_deny", "ui", -17, win=.1, db=-10, note="Not now, or not for you. A dead relay and a low note with no answer. Mira's shelf.")
def ui_deny(c):
    r = rng(c["name"]); y = np.zeros(ns(.8)); add(y, clunk(r, .55, .0007, .002, .022, .14, low=.35), 0, .8); add(y, _tick(r, 520, 1500, .0055, .0014), .002, .4); add(y, _amber("D3", .5, r, .008, .20, .7), .012, .62); add(y, _amber("Eb3", .5, r, .010, .15, .7), .014, .22); add(y, clunk(r, .7, .0009, .003, .02, .14, low=.3), .115, .42); return tone(inroom(_slapped(y, -20), "lab", -15, tail=.4), [(70, -20), (140, -5), (260, 0), (600, -1), (1200, -5), (2200, -11), (4000, -21), (8000, -36)], .4)
